import { useCallback, useEffect, useMemo, useState, type FormEvent, type ReactNode } from 'react'
import {
  CalendarDays, ChartNoAxesCombined, Check, ChevronDown, Clock3, CreditCard, Percent,
  LayoutDashboard, LifeBuoy, LogOut, Menu, Plus, Scissors, Search, Settings, ShieldCheck,
  Package2, Sparkles, Truck, Users, Wallet, X,
} from 'lucide-react'
import { api, json, type AdminAuditLog, type Appointment, type AppointmentWaitlistEntry, type Barber, type BarberTimeOff, type BarberWorkingHour, type BusinessHour, type CashRegister, type Customer, type Dashboard, type Expense, type Organization, type OrganizationBranch, type Product, type ProductPurchase, type Promotion, type PublicBookingCatalog, type PublicBookingSlot, type RevenueReport, type Sale, type Service, type ServicePackage, type StaffAccount, type StockMovement, type Supplier, type User } from './api'
import PlatformAdminPage from './PlatformAdminPage'
import SupportRequestsPanel from './SupportRequestsPanel'
import VatSettingsPanel from './VatSettingsPanel'
import CommissionSettingsPage from './CommissionSettingsPage'

type View = 'Përmbledhje' | 'Kalendari' | 'Shërbimet' | 'Ekipi' | 'Klientët' | 'Lista e pritjes' | 'Stoku' | 'Furnizimet' | 'Shitjet' | 'Raportet' | 'Cilësimet' | 'Komisionet' | 'Mbështetja' | 'Administrimi'
type FormType = 'appointment' | 'service' | 'barber' | 'staff' | 'customer' | 'product' | 'sale' | 'refund' | 'expense' | 'register-open' | 'register-close'
type CalendarMode = 'day' | 'week' | 'month'
const publicBookingOrganizationId = window.location.pathname.match(/^\/book\/([0-9a-f-]{36})\/?$/i)?.[1] ?? null
const weekDays = ['E diel', 'E hënë', 'E martë', 'E mërkurë', 'E enjte', 'E premte', 'E shtunë']
const nav: { name: View; icon: typeof LayoutDashboard }[] = [
  { name: 'Përmbledhje', icon: LayoutDashboard },
  { name: 'Kalendari', icon: CalendarDays },
  { name: 'Shërbimet', icon: Scissors },
  { name: 'Ekipi', icon: Users },
  { name: 'Klientët', icon: Sparkles },
  { name: 'Lista e pritjes', icon: Clock3 },
  { name: 'Stoku', icon: Package2 },
  { name: 'Furnizimet', icon: Truck },
  { name: 'Shitjet', icon: Wallet },
  { name: 'Raportet', icon: ChartNoAxesCombined },
  { name: 'Cilësimet', icon: Settings },
  { name: 'Komisionet', icon: Percent },
  { name: 'Mbështetja', icon: LifeBuoy },
  { name: 'Administrimi', icon: ShieldCheck },
]

function money(value: number, currency: string) {
  return new Intl.NumberFormat('sq-XK', { style: 'currency', currency, maximumFractionDigits: 0 }).format(value)
}

function dateLabel(date: Date, options: Intl.DateTimeFormatOptions = { weekday: 'long', day: 'numeric', month: 'long' }) {
  return new Intl.DateTimeFormat('sq-XK', options).format(date)
}

function dateInputValue(date: Date) {
  const local = new Date(date.getTime() - date.getTimezoneOffset() * 60_000)
  return local.toISOString().slice(0, 10)
}

function dateTimeInputValue(date: Date) {
  const local = new Date(date.getTime() - date.getTimezoneOffset() * 60_000)
  return local.toISOString().slice(0, 16)
}

function App() {
  const [user, setUser] = useState<User | null>(null)
  const [checking, setChecking] = useState(true)
  const [view, setView] = useState<View>('Përmbledhje')
  const [dashboard, setDashboard] = useState<Dashboard | null>(null)
  const [appointments, setAppointments] = useState<Appointment[]>([])
  const [services, setServices] = useState<Service[]>([])
  const [barbers, setBarbers] = useState<Barber[]>([])
  const [staffAccounts, setStaffAccounts] = useState<StaffAccount[]>([])
  const [customers, setCustomers] = useState<Customer[]>([])
  const [sales, setSales] = useState<Sale[]>([])
  const [expenses, setExpenses] = useState<Expense[]>([])
  const [cashRegister, setCashRegister] = useState<CashRegister | null>(null)
  const [products, setProducts] = useState<Product[]>([])
  const [servicePackages, setServicePackages] = useState<ServicePackage[]>([])
  const [promotions, setPromotions] = useState<Promotion[]>([])
  const [modal, setModal] = useState<FormType | null>(null)
  const [editingAppointment, setEditingAppointment] = useState<Appointment | null>(null)
  const [refundingSale, setRefundingSale] = useState<Sale | null>(null)
  const [search, setSearch] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const [mobileNav, setMobileNav] = useState(false)
  const [companyName, setCompanyName] = useState('AmBerTech')

  const loadData = useCallback(async () => {
    if (!user) return
    setError('')
    try {
      const start = new Date()
      start.setHours(0, 0, 0, 0)
      const end = new Date(start)
      end.setDate(end.getDate() + 7)
      const [bookingData, serviceData, barberData, customerData, productData, packageData] = await Promise.all([
        api<Appointment[]>(`/api/appointments?from=${encodeURIComponent(start.toISOString())}&to=${encodeURIComponent(end.toISOString())}`),
        api<Service[]>('/api/services'),
        api<Barber[]>('/api/barbers'),
        api<Customer[]>('/api/customers'),
        api<Product[]>('/api/products'),
        api<ServicePackage[]>('/api/service-packages'),
      ])
      setAppointments(bookingData)
      setServices(serviceData)
      setBarbers(barberData)
      setCustomers(customerData)
      setProducts(productData)
      setServicePackages(packageData)
      const organizationProfile = await api<Organization>('/api/organization')
      setCompanyName(organizationProfile.companyName || 'AmBerTech')
      if (user.role === 'Barber') {
        setDashboard(null)
        setSales([])
        setExpenses([])
        setCashRegister(null)
        setStaffAccounts([])
        setPromotions([])
      } else {
        const summary = await api<Dashboard>('/api/dashboard')
        const [saleData, accountData, expenseData, registerData, promotionData] = await Promise.all([
          api<Sale[]>('/api/sales'),
          api<StaffAccount[]>('/api/team/accounts'),
          api<Expense[]>('/api/expenses'),
          api<CashRegister>('/api/cash-register'),
          api<Promotion[]>('/api/promotions'),
        ])
        setDashboard(summary)
        setSales(saleData)
        setExpenses(expenseData)
        setCashRegister(registerData)
        setStaffAccounts(accountData)
        setPromotions(promotionData)
      }
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Të dhënat nuk mund të ngarkoheshin.')
    }
  }, [user])

  useEffect(() => {
    if (publicBookingOrganizationId) {
      setChecking(false)
      return
    }
    api<User>('/api/auth/me').then(account => {
      setUser(account)
      if (account.role === 'Barber') setView('Kalendari')
    }).catch(() => setUser(null)).finally(() => setChecking(false))
  }, [])

  useEffect(() => { void loadData() }, [loadData])

  const visibleCustomers = useMemo(() => customers.filter(customer =>
    `${customer.name} ${customer.phone}`.toLowerCase().includes(search.toLowerCase())), [customers, search])

  async function submitAuth(event: FormEvent<HTMLFormElement>, mode: 'login' | 'register') {
    event.preventDefault()
    setBusy(true)
    setError('')
    const form = new FormData(event.currentTarget)
    const body = mode === 'login'
      ? { email: form.get('email'), password: form.get('password') }
      : {
          organizationName: form.get('organizationName'), name: form.get('name'),
          email: form.get('email'), password: form.get('password'),
          country: form.get('country'), currency: form.get('currency'),
        }
    try {
      const account = await api<User>(`/api/auth/${mode}`, json(body))
      setUser(account)
      if (account.role === 'Barber') setView('Kalendari')
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Nuk mund të kyçesh.')
    } finally { setBusy(false) }
  }

  async function submitForm(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!modal) return
    setBusy(true)
    setError('')
    const form = new FormData(event.currentTarget)
    let path = ''
    let body: Record<string, unknown> = {}
    if (modal === 'refund') {
      if (!refundingSale) {
        setError('Shitja për rimbursim nuk u gjet. Rifreskoni të dhënat.')
        setBusy(false)
        return
      }
      path = `/api/sales/${refundingSale.id}/refund`
      body = { reason: form.get('reason') }
    } else if (modal === 'appointment') {
      const walkIn = form.get('walkIn') === 'on' && !editingAppointment
      path = editingAppointment
        ? `/api/appointments/${editingAppointment.id}`
        : walkIn ? '/api/appointments/walk-in' : '/api/appointments'
      body = walkIn
        ? {
            customerName: form.get('customerName'), customerPhone: form.get('customerPhone'),
            serviceId: form.get('serviceId'), barberId: form.get('barberId'),
            startsAtUtc: new Date(String(form.get('startsAt'))).toISOString(),
          }
        : {
            customerId: form.get('customerId'), serviceId: form.get('serviceId'),
            barberId: form.get('barberId'), startsAtUtc: new Date(String(form.get('startsAt'))).toISOString(),
          }
    } else if (modal === 'service') {
      path = '/api/services'
      body = { name: form.get('name'), durationMinutes: Number(form.get('durationMinutes')), price: Number(form.get('price')) }
    } else if (modal === 'barber') {
      path = '/api/barbers'
      body = { name: form.get('name'), email: form.get('email') || null, specialties: form.get('specialties') || null }
    } else if (modal === 'staff') {
      path = '/api/team/accounts'
      body = { name: form.get('name'), email: form.get('email'), password: form.get('password'), role: form.get('role') }
    } else if (modal === 'customer') {
      path = '/api/customers'
      body = { name: form.get('name'), phone: form.get('phone'), email: form.get('email') || null, marketingConsent: form.get('marketingConsent') === 'on' }
    } else if (modal === 'product') {
      path = '/api/products'
      body = {
        name: form.get('name'), sku: form.get('sku') || null,
        price: Number(form.get('price')), stockQuantity: Number(form.get('stockQuantity')),
        lowStockThreshold: Number(form.get('lowStockThreshold')),
      }
    } else if (modal === 'expense') {
      path = '/api/expenses'
      body = {
        amount: Number(form.get('amount')), paymentMethod: form.get('paymentMethod'),
        category: form.get('category'), notes: form.get('notes') || null,
      }
    } else if (modal === 'register-open') {
      path = '/api/cash-register/open'
      body = { openingCash: Number(form.get('openingCash')) }
    } else if (modal === 'register-close') {
      path = '/api/cash-register/close'
      body = { closingCash: Number(form.get('closingCash')) }
    } else {
      path = '/api/sales'
      const selectedItem = String(form.get('itemId') ?? '')
      const [itemType, itemId] = selectedItem.split(':', 2)
      const productId = itemType === 'product' ? itemId : null
      const serviceId = itemType === 'service' ? itemId : null
      const packageId = itemType === 'package' ? itemId : null
      const promotionId = form.get('promotionId') || null
      const paymentMethod = String(form.get('paymentMethod'))
      body = {
        customerId: form.get('customerId') || null, barberId: form.get('barberId') || null,
        serviceId, productId, packageId, promotionId, quantity: productId ? Number(form.get('quantity')) : 1,
        amount: Number(form.get('amount')), paymentMethod,
        tipAmount: Number(form.get('tipAmount') || 0), tipBarberId: form.get('barberId') || null,
        cashAmount: paymentMethod === 'Split' ? Number(form.get('cashAmount')) : null,
        cardAmount: paymentMethod === 'Split' ? Number(form.get('cardAmount')) : null,
        receiptReference: form.get('receiptReference') || null,
      }
    }
    try {
      await api(path, { ...json(body), ...(modal === 'appointment' && editingAppointment ? { method: 'PUT' } : {}) })
      setModal(null)
      setEditingAppointment(null)
      setRefundingSale(null)
      await loadData()
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Veprimi nuk u krye.')
    } finally { setBusy(false) }
  }

  async function logout() {
    await api('/api/auth/logout', { method: 'POST' })
    setUser(null)
    setView('Përmbledhje')
  }

  async function changeAppointmentStatus(id: string, status: string) {
    try {
      await api(`/api/appointments/${id}/status`, {
        method: 'PATCH',
        body: JSON.stringify({ status }),
        headers: { 'Content-Type': 'application/json' },
      })
      await loadData()
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Statusi nuk u ndryshua.')
    }
  }

  async function changeServiceStatus(service: Service) {
    try {
      await api(`/api/services/${service.id}/active`, {
        method: 'PATCH',
        body: JSON.stringify(!service.isActive),
        headers: { 'Content-Type': 'application/json' },
      })
      await loadData()
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Statusi i shërbimit nuk u ndryshua.')
    }
  }

  async function changeBarberStatus(barber: Barber) {
    try {
      await api(`/api/barbers/${barber.id}/active`, {
        method: 'PATCH',
        body: JSON.stringify(!barber.isActive),
        headers: { 'Content-Type': 'application/json' },
      })
      await loadData()
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Statusi i berberit nuk u ndryshua.')
    }
  }

  if (publicBookingOrganizationId) return <PublicBookingPage organizationId={publicBookingOrganizationId} />
  if (checking) return <div className="boot-screen"><div className="brand-mark"><Scissors size={19} /></div><span>BarberOS</span></div>
  if (!user) return <AuthPage onSubmit={submitAuth} error={error} busy={busy} />

  const isManager = user.role !== 'Barber'
  const activeServices = services.filter(service => service.isActive)

  return (
    <div className="app-shell">
      {mobileNav && <button className="nav-scrim" aria-label="Mbyll menynë" onClick={() => setMobileNav(false)} />}
      <aside className={`sidebar ${mobileNav ? 'sidebar-open' : ''}`}>
        <div className="brand"><div className="brand-mark"><Scissors size={19} /></div><span>Barber<span className="brand-light">OS</span></span></div>
        <div className="shop-chip"><div className="shop-avatar">{user.organizationName.slice(0, 1).toUpperCase()}</div><div className="shop-name"><b>{user.organizationName}</b><span>Hapësira e punës</span></div><ChevronDown size={15} /></div>
        <div className="nav-label">MENYJA</div>
        <nav className="nav-list" aria-label="Menyja kryesore">
          {nav.map(({ name, icon: Icon }) => {
            if (name === 'Administrimi' && !user.isPlatformAdmin) return null
            if (name === 'Mbështetja' && !isManager) return null
            if (name === 'Komisionet' && user.role !== 'Owner') return null
            if (!isManager && name !== 'Administrimi' && (name === 'Përmbledhje' || name === 'Shërbimet' || name === 'Ekipi' || name === 'Lista e pritjes' || name === 'Raportet' || name === 'Cilësimet' || name === 'Shitjet' || name === 'Furnizimet')) return null
            return <button key={name} className={`nav-item ${view === name ? 'nav-active' : ''}`} onClick={() => { setView(name); setMobileNav(false) }}><Icon size={18} strokeWidth={1.8} /><span>{name}</span>{name === 'Kalendari' && appointments.filter(item => new Date(item.startsAtUtc).toDateString() === new Date().toDateString()).length > 0 && <span className="nav-count">{appointments.filter(item => new Date(item.startsAtUtc).toDateString() === new Date().toDateString()).length}</span>}</button>
          })}
        </nav>
        <div className="sidebar-bottom">
          <div className="privacy-note"><ShieldCheck size={17} /><span>Të dhënat e biznesit tuaj janë të izoluara dhe të mbrojtura.</span></div>
          <div className="vendor-signature"><span>NDËRTUAR NGA</span><b>{companyName}</b></div>
          <button className="profile-button" onClick={logout}><div className="profile-avatar">{user.name.split(' ').map(part => part[0]).slice(0, 2).join('').toUpperCase()}</div><div className="profile-info"><b>{user.name}</b><span>{user.role === 'Owner' ? 'Pronari' : user.role === 'Manager' ? 'Menaxheri' : 'Berberi'}</span></div><LogOut size={17} /></button>
        </div>
      </aside>
      <main className="main-area">
        <header className="topbar"><button className="mobile-menu" aria-label="Hap menynë" onClick={() => setMobileNav(true)}><Menu size={21} /></button><div className="breadcrumbs">BarberOS <span>/</span> <b>{view}</b></div><div className="topbar-right"><span className="today-label">{dateLabel(new Date())}</span><div className="topbar-avatar">{user.name.slice(0, 1).toUpperCase()}</div></div></header>
        <div className="page-content">
          {error && <div className="error-banner" role="alert">{error}<button onClick={() => setError('')} aria-label="Mbyll"><X size={15} /></button></div>}
          {view === 'Përmbledhje' && <DashboardPage user={user} dashboard={dashboard} appointments={appointments} currency={user.currency} openForm={setModal} />}
          {view === 'Kalendari' && <CalendarPage onNew={() => { setEditingAppointment(null); setModal('appointment') }} onEdit={appointment => { setEditingAppointment(appointment); setModal('appointment') }} onStatus={changeAppointmentStatus} />}
          {view === 'Shërbimet' && <ServicesPage services={services} barbers={barbers.filter(barber => barber.isActive)} currency={user.currency} onNew={() => setModal('service')} onToggle={changeServiceStatus} onRefresh={loadData} />}
          {view === 'Ekipi' && <TeamPage barbers={barbers} accounts={staffAccounts} onNew={() => setModal('barber')} onNewAccount={() => setModal('staff')} onToggle={changeBarberStatus} onRefresh={loadData} isOwner={user.role === 'Owner'} />}
          {view === 'Klientët' && <CustomersPage customers={visibleCustomers} barbers={barbers} search={search} setSearch={setSearch} onNew={() => setModal('customer')} onRefresh={loadData} />}
          {view === 'Lista e pritjes' && <WaitlistPage customers={customers} services={activeServices} barbers={barbers.filter(barber => barber.isActive)} />}
          {view === 'Stoku' && <ProductsPage products={products} currency={user.currency} canManage={isManager} onNew={() => setModal('product')} onRefresh={loadData} />}
          {view === 'Furnizimet' && <PurchasesPage products={products} currency={user.currency} onRefresh={loadData} />}
          {view === 'Shitjet' && <SalesPage sales={sales} expenses={expenses} cashRegister={cashRegister} todayRevenue={dashboard?.todayRevenue ?? 0} currency={user.currency} products={products} services={activeServices} packages={servicePackages.filter(item => item.isActive)} onNew={() => setModal('sale')} onRefund={sale => { setRefundingSale(sale); setModal('refund') }} onNewExpense={() => setModal('expense')} onOpenRegister={() => setModal('register-open')} onCloseRegister={() => setModal('register-close')} />}
          {view === 'Raportet' && <ReportsPage currency={user.currency} />}
          {view === 'Komisionet' && user.role === 'Owner' && <CommissionSettingsPage barbers={barbers} currency={user.currency} />}
          {view === 'Cilësimet' && <><SettingsPage user={user} onOrganizationUpdated={name => setUser(current => current ? { ...current, organizationName: name } : current)} onCompanyNameUpdated={setCompanyName} />{user.role === 'Owner' && <VatSettingsPanel />}</>}
          {view === 'Mbështetja' && isManager && <SupportRequestsPanel />}
          {view === 'Administrimi' && user.isPlatformAdmin && <PlatformAdminPage />}
        </div>
      </main>
      {modal && <FormModal type={modal} services={editingAppointment ? services : activeServices} barbers={editingAppointment ? barbers : barbers.filter(barber => barber.isActive)} customers={customers} products={products.filter(product => product.isActive)} packages={servicePackages.filter(item => item.isActive)} promotions={promotions.filter(item => item.isActive)} currency={user.currency} appointment={editingAppointment} refundSale={refundingSale} onClose={() => { setModal(null); setEditingAppointment(null); setRefundingSale(null) }} onSubmit={submitForm} busy={busy} />}
    </div>
  )
}

function AuthPage({ onSubmit, error, busy }: { onSubmit: (event: FormEvent<HTMLFormElement>, mode: 'login' | 'register') => void; error: string; busy: boolean }) {
  const [mode, setMode] = useState<'login' | 'register'>('register')
  return <div className="auth-page"><div className="auth-decoration"><div className="auth-quote"><Scissors size={24} /><p>Një vend për çdo detaj të berberhanes suaj.</p><span>Menaxho me qetësi. Prit me stil.</span></div><div className="auth-ornament">B<span>.</span></div></div><div className="auth-panel"><div className="auth-form-wrap"><div className="brand auth-brand"><div className="brand-mark"><Scissors size={19} /></div><span>barber<span className="brand-light">OS</span></span></div><div className="auth-heading"><p className="eyebrow">{mode === 'register' ? 'FILLONI KËTU' : 'MIRË SE U KTHYET'}</p><h1>{mode === 'register' ? 'Hapësira juaj, gati.' : 'Mirë se u kthyet.'}</h1><p>{mode === 'register' ? 'Krijoni llogarinë e berberhanes për të filluar.' : 'Kyçuni në hapësirën tuaj të punës.'}</p></div>
      {error && <div className="error-banner">{error}</div>}
      <form className="auth-form" onSubmit={event => onSubmit(event, mode)}>
        {mode === 'register' && <><label>Emri i berberhanes<input name="organizationName" placeholder="p.sh. Studio 21" required /></label><label>Emri juaj<input name="name" placeholder="Emri dhe mbiemri" required /></label></>}
        <label>Email-i<input name="email" type="email" placeholder="ju@berberhane.com" required /></label>
        <label>Fjalëkalimi<input name="password" type="password" minLength={10} placeholder="Të paktën 10 karaktere" required /></label>
        {mode === 'register' && <div className="form-grid"><label>Shteti<select name="country"><option value="Kosovo">Kosovë</option><option value="Albania">Shqipëri</option><option value="North Macedonia">Maqedoni e Veriut</option></select></label><label>Monedha<select name="currency"><option value="EUR">EUR — Euro</option><option value="ALL">ALL — Lek</option><option value="MKD">MKD — Denar</option></select></label></div>}
        <button className="button button-dark auth-submit" disabled={busy}>{busy ? 'Duke u lidhur…' : mode === 'register' ? 'Krijo hapësirën' : 'Kyçu'}<span>→</span></button>
      </form><p className="auth-switch">{mode === 'register' ? 'Keni llogari tashmë?' : 'Nuk keni llogari?'} <button onClick={() => setMode(mode === 'register' ? 'login' : 'register')}>{mode === 'register' ? 'Kyçuni' : 'Krijoni llogari'}</button></p><p className="auth-legal">Duke vazhduar, pranoni kushtet e përdorimit dhe politikën e privatësisë.</p>
      <div className="auth-vendor">BarberOS <span>·</span> nga <b>AmBerTech</b></div>
    </div></div></div>
}

function PageHeader({ eyebrow, title, description, action }: { eyebrow: string; title: string; description: string; action?: ReactNode }) {
  return <div className="page-heading"><div><p className="eyebrow">{eyebrow}</p><h1>{title}</h1><p className="page-description">{description}</p></div>{action}</div>
}

function DashboardPage({ user, dashboard, appointments, currency, openForm }: { user: User; dashboard: Dashboard | null; appointments: Appointment[]; currency: string; openForm: (type: FormType) => void }) {
  const dayAppointments = appointments.filter(item => new Date(item.startsAtUtc).toDateString() === new Date().toDateString())
  const maxRevenue = Math.max(...(dashboard?.weeklyRevenue.map(day => day.amount) ?? [0]), 1)
  return <><PageHeader eyebrow={new Intl.DateTimeFormat('sq-XK', { weekday: 'long', day: 'numeric', month: 'long' }).format(new Date()).toUpperCase()} title={`Mirëdita, ${user.name.split(' ')[0]}.`} description="Ja çfarë po ndodh sot në berberhanen tuaj." action={<button className="button button-dark" onClick={() => openForm('appointment')}><Plus size={17} /> Rezervim i ri</button>} />
    <div className="metric-grid"><Metric label="Të ardhurat sot" value={money(dashboard?.todayRevenue ?? 0, currency)} note="Nga shitjet e regjistruara" icon={<Wallet />} /><Metric label="Terminet sot" value={String(dashboard?.todayAppointments ?? 0)} note="Termine të planifikuara" icon={<CalendarDays />} /><Metric label="Shërbimet aktive" value={String(dashboard?.activeServices ?? 0)} note="Në listën e çmimeve" icon={<Scissors />} /><Metric label="Berberë aktivë" value={String(dashboard?.activeBarbers ?? 0)} note="Në ekipin tuaj" icon={<Users />} /></div>
    <div className="dashboard-grid"><section className="card revenue-card"><div className="section-title"><div><h2>Të ardhurat</h2><p>7 ditët e fundit</p></div><span className="period-pill"><ChartNoAxesCombined size={14} /> Java</span></div><div className="chart-total">{money(dashboard?.weeklyRevenue.reduce((sum, day) => sum + day.amount, 0) ?? 0, currency)}<span> kjo javë</span></div><div className="bar-chart">{dashboard?.weeklyRevenue.map((day, index) => <div className="chart-column" key={day.date}><span className="bar-value">{day.amount > 0 ? Math.round(day.amount) : ''}</span><div className={`chart-bar ${index === 6 ? 'chart-bar-current' : ''}`} style={{ height: `${Math.max(4, day.amount / maxRevenue * 100)}%` }} /><span className="chart-day">{new Intl.DateTimeFormat('sq-XK', { weekday: 'short' }).format(new Date(`${day.date}T12:00:00`))}</span></div>)}</div></section>
      <section className="card today-card"><div className="section-title"><div><h2>Terminet e sotme</h2><p>{dateLabel(new Date(), { day: 'numeric', month: 'long' })}</p></div><button className="text-button" onClick={() => openForm('appointment')}>Shto <Plus size={14} /></button></div>{dayAppointments.length ? <div className="appointment-list">{dayAppointments.map(item => <AppointmentRow key={item.id} item={item} />)}</div> : <EmptyState icon={<CalendarDays />} title="Dita është e lirë" copy="Regjistro rezervimin e parë për sot." />}</section></div>
    <section className="card upcoming-card"><div className="section-title"><div><h2>Rezervimet e ardhshme</h2><p>Terminet e ardhshme në kalendar</p></div><span className="muted-count">{appointments.length} termine</span></div>{appointments.slice(0, 5).map(item => <AppointmentRow key={item.id} item={item} />)}{appointments.length === 0 && <EmptyState icon={<Clock3 />} title="Asnjë rezervim ende" copy="Përdor kalendarin për të caktuar terminin e parë." />}</section>
  </>
}

function Metric({ label, value, note, icon }: { label: string; value: string; note: string; icon: ReactNode }) {
  return <div className="card metric-card"><div className="metric-top"><span>{label}</span><div className="metric-icon">{icon}</div></div><strong>{value}</strong><small>{note}</small></div>
}

function AppointmentRow({ item }: { item: Appointment }) {
  return <div className="appointment-row"><div className="appointment-time">{new Intl.DateTimeFormat('sq-XK', { hour: '2-digit', minute: '2-digit' }).format(new Date(item.startsAtUtc))}</div><div className="appointment-person"><div className="person-avatar">{item.customerName.slice(0, 1).toUpperCase()}</div><div><b>{item.customerName}</b><span>{item.serviceName} · {item.barberName}</span></div></div><span className={`status-pill status-${item.status.toLowerCase()}`}>{item.status === 'Confirmed' ? 'Konfirmuar' : item.status === 'Completed' ? 'Përfunduar' : item.status === 'Pending' ? 'Në pritje' : item.status === 'NoShow' ? 'Mungesë' : 'Anuluar'}</span></div>
}

function EmptyState({ icon, title, copy }: { icon: ReactNode; title: string; copy: string }) {
  return <div className="empty-state"><div>{icon}</div><b>{title}</b><span>{copy}</span></div>
}

function CalendarPage({ onNew, onEdit, onStatus }: { onNew: () => void; onEdit: (appointment: Appointment) => void; onStatus: (id: string, status: string) => Promise<void> }) {
  const [mode, setMode] = useState<CalendarMode>('week')
  const [selectedDate, setSelectedDate] = useState(() => dateInputValue(new Date()))
  const [appointments, setAppointments] = useState<Appointment[]>([])
  const [loading, setLoading] = useState(false)
  const [refresh, setRefresh] = useState(0)
  const [loadError, setLoadError] = useState('')
  const range = useMemo(() => {
    const selected = new Date(`${selectedDate}T00:00:00`)
    const start = new Date(selected)
    const end = new Date(selected)
    if (mode === 'week') {
      start.setDate(start.getDate() - ((start.getDay() + 6) % 7))
      end.setTime(start.getTime())
      end.setDate(end.getDate() + 7)
    } else if (mode === 'month') {
      start.setDate(1)
      end.setTime(start.getTime())
      end.setMonth(end.getMonth() + 1)
    } else {
      end.setDate(end.getDate() + 1)
    }
    return { start, end }
  }, [mode, selectedDate])

  useEffect(() => {
    let active = true
    setLoading(true)
    setLoadError('')
    api<Appointment[]>(`/api/appointments?from=${encodeURIComponent(range.start.toISOString())}&to=${encodeURIComponent(range.end.toISOString())}`)
      .then(items => { if (active) setAppointments(items) })
      .catch(reason => { if (active) setLoadError(reason instanceof Error ? reason.message : 'Kalendari nuk mund të ngarkohej.') })
      .finally(() => { if (active) setLoading(false) })
    return () => { active = false }
  }, [range, refresh])

  function moveRange(direction: -1 | 1) {
    const next = new Date(`${selectedDate}T00:00:00`)
    if (mode === 'day') next.setDate(next.getDate() + direction)
    else if (mode === 'week') next.setDate(next.getDate() + direction * 7)
    else next.setMonth(next.getMonth() + direction)
    setSelectedDate(dateInputValue(next))
  }

  const rangeTitle = mode === 'day'
    ? dateLabel(range.start)
    : mode === 'week'
      ? `${dateLabel(range.start, { day: 'numeric', month: 'short' })} – ${dateLabel(new Date(range.end.getTime() - 86400000), { day: 'numeric', month: 'long', year: 'numeric' })}`
      : dateLabel(range.start, { month: 'long', year: 'numeric' })
  const statusLabel: Record<string, string> = { Confirmed: 'Konfirmuar', Completed: 'Përfunduar', Pending: 'Në pritje', Cancelled: 'Anuluar', NoShow: 'Mungesë' }

  async function updateStatus(id: string, status: string) {
    await onStatus(id, status)
    setRefresh(value => value + 1)
  }

  return <><PageHeader eyebrow="ORGANIZIMI" title="Kalendari" description="Menaxhoni terminet ditore, javore dhe mujore." action={<button className="button button-dark" onClick={onNew}><Plus size={17} /> Rezervim i ri</button>} /><section className="card content-card"><div className="calendar-toolbar"><div className="calendar-navigation"><button className="icon-button" aria-label="Periudha e mëparshme" onClick={() => moveRange(-1)}>‹</button><button className="icon-button" aria-label="Periudha e ardhshme" onClick={() => moveRange(1)}>›</button><b>{rangeTitle}</b><button className="button button-quiet calendar-today" onClick={() => setSelectedDate(dateInputValue(new Date()))}>Sot</button></div><div className="calendar-filters"><input aria-label="Zgjidh datën" type="date" value={selectedDate} onChange={event => setSelectedDate(event.target.value)} /><div className="calendar-modes" role="group" aria-label="Pamja e kalendarit">{(['day', 'week', 'month'] as const).map(item => <button key={item} className={mode === item ? 'calendar-mode-active' : ''} onClick={() => setMode(item)}>{item === 'day' ? 'Ditë' : item === 'week' ? 'Javë' : 'Muaj'}</button>)}</div></div></div>{loadError && <div className="error-banner" role="alert">{loadError}</div>}{loading && <p className="calendar-loading">Duke ngarkuar kalendarin…</p>}{appointments.map(item => <div className="calendar-entry" key={item.id}><div className="calendar-date"><b>{new Intl.DateTimeFormat('sq-XK', { day: '2-digit' }).format(new Date(item.startsAtUtc))}</b><span>{new Intl.DateTimeFormat('sq-XK', { month: 'short' }).format(new Date(item.startsAtUtc))}</span></div><div className="calendar-time">{new Intl.DateTimeFormat('sq-XK', { hour: '2-digit', minute: '2-digit' }).format(new Date(item.startsAtUtc))}</div><div className="appointment-person"><div className="person-avatar">{item.customerName.slice(0, 1)}</div><div><b>{item.customerName}</b><span>{item.serviceName} · {item.barberName}</span></div></div><span className={`status-pill status-${item.status.toLowerCase()}`}>{statusLabel[item.status] ?? item.status}</span><div className="calendar-actions"><button className="calendar-edit" disabled={item.status === 'Completed'} onClick={() => onEdit(item)}>Ndrysho</button>{item.status !== 'Completed' && item.status !== 'Cancelled' && <select className="status-select" aria-label={`Ndrysho statusin për ${item.customerName}`} value={item.status} onChange={event => void updateStatus(item.id, event.target.value)}><option value="Confirmed">Konfirmuar</option><option value="Completed">Përfunduar</option><option value="Cancelled">Anuluar</option><option value="NoShow">Mungesë</option></select>}</div></div>)}{!loading && appointments.length === 0 && <EmptyState icon={<CalendarDays />} title="Nuk ka termine në këtë periudhë" copy="Ndryshoni datën ose shtoni një rezervim të ri." />}</section></>
}

function ServicesPage({ services, barbers, currency, onNew, onToggle, onRefresh }: { services: Service[]; barbers: Barber[]; currency: string; onNew: () => void; onToggle: (service: Service) => void; onRefresh: () => Promise<void> }) {
  const [packages, setPackages] = useState<ServicePackage[]>([])
  const [promotions, setPromotions] = useState<Promotion[]>([])
  const [error, setError] = useState('')
  const [saving, setSaving] = useState(false)

  useEffect(() => {
    Promise.all([
      api<ServicePackage[]>('/api/service-packages'),
      api<Promotion[]>('/api/promotions'),
    ]).then(([packageData, promotionData]) => {
      setPackages(packageData)
      setPromotions(promotionData)
    }).catch(reason => setError(reason instanceof Error ? reason.message : 'Paketat dhe promocionet nuk u ngarkuan.'))
  }, [])

  async function saveBarberPrice(event: FormEvent<HTMLFormElement>, serviceId: string) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    setError('')
    try {
      await api(`/api/services/${serviceId}/barber-prices`, {
        method: 'PUT',
        body: JSON.stringify({ barberId: form.get('barberId'), price: Number(form.get('price')) }),
      })
      await onRefresh()
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Çmimi sipas berberit nuk u ruajt.')
    }
  }

  async function removeBarberPrice(serviceId: string, barberId: string) {
    setError('')
    try {
      await api(`/api/services/${serviceId}/barber-prices/${barberId}`, { method: 'DELETE' })
      await onRefresh()
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Çmimi individual nuk u hoq.')
    }
  }

  async function createPackage(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const formElement = event.currentTarget
    const form = new FormData(formElement)
    setError('')
    setSaving(true)
    try {
      const created = await api<ServicePackage>('/api/service-packages', {
        method: 'POST',
        body: JSON.stringify({
          name: form.get('packageName'),
          price: Number(form.get('packagePrice')),
          serviceIds: form.getAll('serviceIds'),
        }),
      })
      setPackages(current => [...current, created].sort((a, b) => a.name.localeCompare(b.name)))
      formElement.reset()
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Paketa nuk u ruajt.')
    } finally {
      setSaving(false)
    }
  }

  async function createPromotion(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const formElement = event.currentTarget
    const form = new FormData(formElement)
    setError('')
    setSaving(true)
    try {
      const created = await api<Promotion>('/api/promotions', {
        method: 'POST',
        body: JSON.stringify({
          serviceId: form.get('serviceId'),
          name: form.get('promotionName'),
          discountType: form.get('discountType'),
          discountValue: Number(form.get('discountValue')),
          startsAtUtc: new Date(String(form.get('startsAt'))).toISOString(),
          endsAtUtc: new Date(String(form.get('endsAt'))).toISOString(),
        }),
      })
      setPromotions(current => [...current, created].sort((a, b) => a.startsAtUtc.localeCompare(b.startsAtUtc)))
      formElement.reset()
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Promocioni nuk u ruajt.')
    } finally {
      setSaving(false)
    }
  }

  async function setActive(path: string, isActive: boolean) {
    setError('')
    try {
      await api(path, { method: 'PATCH', body: JSON.stringify(isActive) })
      const [packageData, promotionData] = await Promise.all([
        api<ServicePackage[]>('/api/service-packages'),
        api<Promotion[]>('/api/promotions'),
      ])
      setPackages(packageData)
      setPromotions(promotionData)
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Statusi nuk u ndryshua.')
    }
  }

  return <>
    <PageHeader eyebrow="MENAXHIMI" title="Shërbimet" description="Shërbimet, çmimet sipas berberit, paketat dhe promocionet." action={<button className="button button-dark" onClick={onNew}><Plus size={17} /> Shto shërbim</button>} />
    {error && <div className="error-banner" role="alert">{error}</div>}
    <section className="card content-card"><div className="section-title"><div><h2>Lista e çmimeve</h2><p>{services.length} shërbime gjithsej</p></div></div><div className="data-table table-services"><div className="table-head"><span>SHËRBIMI</span><span>KOHËZGJATJA</span><span>ÇMIMI</span><span>STATUSI</span><span></span></div>{services.map(service => <div className="table-row" key={service.id}><div className="table-primary"><div className="table-icon"><Scissors size={16} /></div><b>{service.name}</b></div><span>{service.durationMinutes} min</span><b>{money(service.price, currency)}</b><span className={`status-pill ${service.isActive ? 'status-confirmed' : 'status-cancelled'}`}>{service.isActive ? 'Aktiv' : 'Joaktiv'}</span><button className="service-toggle" onClick={() => onToggle(service)}>{service.isActive ? 'Çaktivizo' : 'Aktivizo'}</button><details className="service-prices"><summary>Çmimet sipas berberit</summary>{service.barberPrices.map(item => <div className="settings-row" key={item.barberId}><span>{item.barberName}: {money(item.price, currency)}</span><button type="button" className="service-toggle" onClick={() => void removeBarberPrice(service.id, item.barberId)}>Përdor çmimin bazë</button></div>)}<form className="settings-form" onSubmit={event => void saveBarberPrice(event, service.id)}><label>Berberi<select name="barberId" required defaultValue=""><option value="" disabled>Zgjidh berberin</option>{barbers.map(barber => <option value={barber.id} key={barber.id}>{barber.name}</option>)}</select></label><label>Çmimi ({currency})<input name="price" type="number" min="0" step="0.01" required /></label><button className="button button-quiet" disabled={!barbers.length}>Ruaj çmimin</button></form></details></div>)}{!services.length && <EmptyState icon={<Scissors />} title="Shtoni shërbimin e parë" copy="Krijoni listën e shërbimeve dhe çmimeve." />}</div></section>
    <section className="card content-card"><div className="section-title"><div><h2>Paketat e shërbimeve</h2><p>Paketa përfshin të paktën dy shërbime dhe çmimin e saj të veçantë.</p></div></div><form className="settings-form" onSubmit={event => void createPackage(event)}><label>Emri i paketës<input name="packageName" maxLength={120} required /></label><label>Çmimi i paketës ({currency})<input name="packagePrice" type="number" min="0.01" step="0.01" required /></label><fieldset className="package-service-list"><legend>Shërbimet në paketë</legend>{services.filter(service => service.isActive).map(service => <label className="checkbox-label" key={service.id}><input type="checkbox" name="serviceIds" value={service.id} />{service.name} · {service.durationMinutes} min</label>)}</fieldset><button className="button button-dark" disabled={saving || services.filter(service => service.isActive).length < 2}>Krijo paketën</button></form>{packages.map(item => <div className="settings-row" key={item.id}><span><b>{item.name}</b> · {item.serviceNames.join(' + ')} · {money(item.price, currency)}</span><button className="service-toggle" onClick={() => void setActive(`/api/service-packages/${item.id}/active`, !item.isActive)}>{item.isActive ? 'Çaktivizo' : 'Aktivizo'}</button></div>)}</section>
    <section className="card content-card"><div className="section-title"><div><h2>Promocione dhe zbritje</h2><p>Zbritja shfaqet në rezervimin publik vetëm gjatë periudhës aktive.</p></div></div><form className="settings-form" onSubmit={event => void createPromotion(event)}><label>Emri i promocionit<input name="promotionName" maxLength={120} required /></label><label>Shërbimi<select name="serviceId" required defaultValue=""><option value="" disabled>Zgjidh shërbimin</option>{services.filter(service => service.isActive).map(service => <option key={service.id} value={service.id}>{service.name}</option>)}</select></label><div className="form-grid"><label>Lloji i zbritjes<select name="discountType"><option value="Percent">Përqindje</option><option value="Amount">Shumë fikse</option></select></label><label>Vlera<input name="discountValue" type="number" min="0.01" step="0.01" required /></label></div><div className="form-grid"><label>Fillon<input name="startsAt" type="datetime-local" defaultValue={dateTimeInputValue(new Date())} required /></label><label>Përfundon<input name="endsAt" type="datetime-local" defaultValue={dateTimeInputValue(new Date(Date.now() + 7 * 86_400_000))} required /></label></div><button className="button button-dark" disabled={saving || !services.some(service => service.isActive)}>Ruaj promocionin</button></form>{promotions.map(item => <div className="settings-row" key={item.id}><span><b>{item.name}</b> · {item.serviceName} · {item.discountType === 'Percent' ? `${item.discountValue}%` : money(item.discountValue, currency)} · {new Date(item.startsAtUtc).toLocaleDateString('sq-XK')}–{new Date(item.endsAtUtc).toLocaleDateString('sq-XK')}</span><button className="service-toggle" onClick={() => void setActive(`/api/promotions/${item.id}/active`, !item.isActive)}>{item.isActive ? 'Çaktivizo' : 'Aktivizo'}</button></div>)}</section>
  </>
}

function TeamPage({ barbers, accounts, onNew, onNewAccount, onToggle, onRefresh, isOwner }: { barbers: Barber[]; accounts: StaffAccount[]; onNew: () => void; onNewAccount: () => void; onToggle: (barber: Barber) => void; onRefresh: () => Promise<void>; isOwner: boolean }) {
  const [accountError, setAccountError] = useState('')
  const [accountNotice, setAccountNotice] = useState('')
  const [scheduleBarber, setScheduleBarber] = useState<Barber | null>(null)
  const [schedule, setSchedule] = useState<BarberWorkingHour[]>([])
  const [timeOff, setTimeOff] = useState<BarberTimeOff[]>([])
  const [scheduleError, setScheduleError] = useState('')
  const [savingSchedule, setSavingSchedule] = useState(false)
  const [resettingAccountId, setResettingAccountId] = useState<string | null>(null)

  async function editSchedule(barber: Barber) {
    setScheduleBarber(barber)
    setScheduleError('')
    try {
      const [hours, leave] = await Promise.all([
        api<BarberWorkingHour[]>(`/api/barbers/${barber.id}/schedule`),
        api<BarberTimeOff[]>(`/api/barbers/${barber.id}/time-off`),
      ])
      setSchedule(hours)
      setTimeOff(leave)
    } catch (reason) {
      setScheduleError(reason instanceof Error ? reason.message : 'Orari i berberit nuk u ngarkua.')
    }
  }

  async function saveSchedule(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!scheduleBarber) return
    const form = new FormData(event.currentTarget)
    const value = schedule.map(hour => ({
      ...hour,
      isClosed: form.get(`barber-closed-${hour.dayOfWeek}`) === 'on',
      opensAt: String(form.get(`barber-opens-${hour.dayOfWeek}`)),
      closesAt: String(form.get(`barber-closes-${hour.dayOfWeek}`)),
    }))
    setSavingSchedule(true)
    setScheduleError('')
    try {
      setSchedule(await api<BarberWorkingHour[]>(`/api/barbers/${scheduleBarber.id}/schedule`, {
        method: 'PUT', body: JSON.stringify(value),
      }))
    } catch (reason) {
      setScheduleError(reason instanceof Error ? reason.message : 'Orari nuk u ruajt.')
    } finally { setSavingSchedule(false) }
  }

  async function addTimeOff(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!scheduleBarber) return
    const formElement = event.currentTarget
    const form = new FormData(formElement)
    setScheduleError('')
    try {
      await api(`/api/barbers/${scheduleBarber.id}/time-off`, json({
        startsAtUtc: new Date(String(form.get('startsAt'))).toISOString(),
        endsAtUtc: new Date(String(form.get('endsAt'))).toISOString(),
        reason: form.get('reason') || null,
      }))
      setTimeOff(await api<BarberTimeOff[]>(`/api/barbers/${scheduleBarber.id}/time-off`))
      formElement.reset()
    } catch (reason) {
      setScheduleError(reason instanceof Error ? reason.message : 'Pushimi nuk u regjistrua.')
    }
  }

  async function removeTimeOff(id: string) {
    if (!scheduleBarber) return
    try {
      await api(`/api/barbers/${scheduleBarber.id}/time-off/${id}`, { method: 'DELETE' })
      setTimeOff(current => current.filter(item => item.id !== id))
    } catch (reason) {
      setScheduleError(reason instanceof Error ? reason.message : 'Pushimi nuk u hoq.')
    }
  }

  async function toggleAccount(account: StaffAccount) {
    setAccountError('')
    try {
      await api(`/api/team/accounts/${account.id}/active`, {
        method: 'PATCH',
        body: JSON.stringify(!account.isActive),
      })
      await onRefresh()
    } catch (reason) {
      setAccountError(reason instanceof Error ? reason.message : 'Llogaria nuk mund të ndryshohej.')
    }
  }

  async function resetAccountPassword(event: FormEvent<HTMLFormElement>, account: StaffAccount) {
    event.preventDefault()
    const formElement = event.currentTarget
    const form = new FormData(formElement)
    setAccountError('')
    setAccountNotice('')
    const newPassword = String(form.get('newPassword'))
    if (newPassword !== form.get('confirmPassword')) {
      setAccountError('Fjalëkalimet nuk përputhen.')
      return
    }
    try {
      await api(`/api/team/accounts/${account.id}/password`, { ...json({ newPassword }), method: 'PUT' })
      setResettingAccountId(null)
      formElement.reset()
      setAccountNotice('Fjalëkalimi u rivendos. Jepjani përdoruesit privatisht; sesionet e tij të mëparshme u mbyllën.')
    } catch (reason) {
      setAccountError(reason instanceof Error ? reason.message : 'Fjalëkalimi nuk u rivendos.')
    }
  }

  return <><PageHeader eyebrow="MENAXHIMI" title="Ekipi" description="Berberët dhe llogaritë e hyrjes në hapësirën tuaj." action={<div className="header-actions"><button className="button button-quiet" onClick={onNew}><Plus size={16} /> Shto berber</button>{isOwner && <button className="button button-dark" onClick={onNewAccount}><Plus size={16} /> Llogari stafi</button>}</div>} /><section className="card content-card"><div className="section-title"><div><h2>Anëtarët e ekipit</h2><p>{barbers.filter(barber => barber.isActive).length} berberë aktivë · {accounts.length} llogari hyrjeje</p></div></div>{accountError && <div className="error-banner" role="alert">{accountError}</div>}{accountNotice && <div className="success-banner" role="status">{accountNotice}</div>}<div className="team-grid">{barbers.map(barber => <div className="team-card" key={barber.id}><div className="team-avatar">{barber.name.split(' ').map(part => part[0]).slice(0, 2).join('').toUpperCase()}</div><div><b>{barber.name}</b><span>{barber.specialties || barber.email || 'Berber'}</span></div><span className={`status-pill ${barber.isActive ? 'status-confirmed' : 'status-cancelled'}`}>{barber.isActive ? 'Aktiv' : 'Joaktiv'}</span><button className="service-toggle" onClick={() => onToggle(barber)}>{barber.isActive ? 'Çaktivizo' : 'Aktivizo'}</button>{isOwner && <button className="history-toggle" onClick={() => void editSchedule(barber)}>Orari / pushimet</button>}</div>)}</div><div className="account-list">{accounts.filter(account => account.role !== 'Owner').map(account => <div className="account-row account-row-reset" key={account.id}><div><b>{account.name}</b><span>{account.email}</span></div><span className={`status-pill ${account.isActive ? 'status-pending' : 'status-cancelled'}`}>{!account.isActive ? 'Çaktivizuar' : account.role === 'Manager' ? 'Menaxher' : 'Berber'}</span>{isOwner && <><button className="service-toggle" onClick={() => void toggleAccount(account)}>{account.isActive ? 'Çaktivizo' : 'Aktivizo'}</button><button className="history-toggle" onClick={() => setResettingAccountId(current => current === account.id ? null : account.id)}>Rivendos fjalëkalimin</button>{resettingAccountId === account.id && <form className="password-reset-form" onSubmit={event => void resetAccountPassword(event, account)}><label>Fjalëkalim i ri<input name="newPassword" type="password" minLength={10} autoComplete="new-password" required /></label><label>Konfirmo fjalëkalimin<input name="confirmPassword" type="password" minLength={10} autoComplete="new-password" required /></label><button className="button button-quiet">Ruaj fjalëkalimin</button></form>}</>}</div>)}</div>{scheduleBarber && <div className="card content-card"><div className="section-title"><div><h2>Orari individual · {scheduleBarber.name}</h2><p>Orari i berberit kufizohet edhe nga orari i berberhanes.</p></div><button className="history-toggle" onClick={() => setScheduleBarber(null)}>Mbyll</button></div>{scheduleError && <div className="error-banner" role="alert">{scheduleError}</div>}{schedule.length === 7 && <form className="business-hours-form" onSubmit={saveSchedule}>{[...schedule].sort((a, b) => a.dayOfWeek - b.dayOfWeek).map(hour => <div className="business-hour-row" key={hour.dayOfWeek}><b>{weekDays[hour.dayOfWeek]}</b><label className="business-closed"><input type="checkbox" name={`barber-closed-${hour.dayOfWeek}`} defaultChecked={hour.isClosed} /> Pushim</label><label>Hapet<input type="time" name={`barber-opens-${hour.dayOfWeek}`} defaultValue={hour.opensAt} /></label><label>Mbyllet<input type="time" name={`barber-closes-${hour.dayOfWeek}`} defaultValue={hour.closesAt} /></label></div>)}<button className="button button-dark" disabled={savingSchedule}>{savingSchedule ? 'Duke ruajtur…' : 'Ruaj orarin individual'}</button></form>}<form className="settings-form" onSubmit={addTimeOff}><label>Pushimi fillon<input name="startsAt" type="datetime-local" required /></label><label>Pushimi mbaron<input name="endsAt" type="datetime-local" required /></label><label>Arsyeja<input name="reason" maxLength={200} /></label><button className="button button-quiet">Regjistro pushimin</button></form><div className="account-list">{timeOff.map(item => <div className="account-row" key={item.id}><div><b>{new Date(item.startsAtUtc).toLocaleString('sq-XK')}</b><span>{new Date(item.endsAtUtc).toLocaleString('sq-XK')} · {item.reason || 'Pushim'}</span></div><button className="history-toggle" onClick={() => void removeTimeOff(item.id)}>Hiq</button></div>)}{!timeOff.length && <p className="form-hint">Nuk ka pushime të planifikuara.</p>}</div></div>}{!barbers.length && !accounts.some(account => account.role !== 'Owner') && <EmptyState icon={<Users />} title="Ekipi juaj fillon këtu" copy="Shtoni berberët dhe llogaritë që të planifikoni punën." />}</section></>
}

function CustomersPage({ customers, barbers, search, setSearch, onNew, onRefresh }: { customers: Customer[]; barbers: Barber[]; search: string; setSearch: (value: string) => void; onNew: () => void; onRefresh: () => Promise<void> }) {
  const [selectedId, setSelectedId] = useState<string | null>(null)
  const [visits, setVisits] = useState<Appointment[]>([])
  const [loadingVisits, setLoadingVisits] = useState(false)
  const [historyError, setHistoryError] = useState('')
  const [profileCustomer, setProfileCustomer] = useState<Customer | null>(null)
  const [profileError, setProfileError] = useState('')

  async function toggleHistory(customer: Customer) {
    if (selectedId === customer.id) {
      setSelectedId(null)
      return
    }
    setSelectedId(customer.id)
    setVisits([])
    setHistoryError('')
    setLoadingVisits(true)
    try {
      setVisits(await api<Appointment[]>(`/api/customers/${customer.id}/visits`))
    } catch (reason) {
      setHistoryError(reason instanceof Error ? reason.message : 'Historia e vizitave nuk mund të ngarkohej.')
    } finally {
      setLoadingVisits(false)
    }
  }

  async function saveProfile(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!profileCustomer) return
    const form = new FormData(event.currentTarget)
    setProfileError('')
    try {
      await api(`/api/customers/${profileCustomer.id}/profile`, {
        method: 'PATCH',
        body: JSON.stringify({ notes: form.get('notes'), favoriteBarberId: form.get('favoriteBarberId') || null }),
      })
      setProfileCustomer(null)
      await onRefresh()
    } catch (reason) {
      setProfileError(reason instanceof Error ? reason.message : 'Profili nuk mund të ruhej.')
    }
  }

  return <><PageHeader eyebrow="MARRËDHËNIET" title="Klientët" description="Profili, kontaktet dhe historia e vizitave." action={<button className="button button-dark" onClick={onNew}><Plus size={17} /> Shto klient</button>} /><section className="card content-card"><div className="section-title"><div><h2>Libri i klientëve</h2><p>{customers.length} klientë të shfaqur</p></div><label className="search-box"><Search size={16} /><input value={search} onChange={event => setSearch(event.target.value)} placeholder="Kërko emër ose telefon" /></label></div><div className="data-table"><div className="table-head table-clients"><span>KLIENTI</span><span>TELEFONI</span><span>EMAIL</span><span>MARKETINGU</span><span></span></div>{customers.map(customer => <div className="customer-record" key={customer.id}><div className="table-row table-clients"><div className="appointment-person"><div className="person-avatar">{customer.name.slice(0, 1)}</div><b>{customer.name}</b></div><span>{customer.phone}</span><span>{customer.email || '—'}</span><span className="consent">{customer.marketingConsent ? <><Check size={14} /> Po</> : 'Jo'}</span><div className="customer-actions"><button className="history-toggle" aria-expanded={selectedId === customer.id} onClick={() => void toggleHistory(customer)}>{selectedId === customer.id ? 'Mbyll' : 'Vizitat'}</button><button className="history-toggle" onClick={() => {setProfileCustomer(customer); setProfileError('')}}>Profili</button></div></div>{selectedId === customer.id && <div className="customer-history"><h3>Historia e vizitave</h3>{loadingVisits && <p>Duke ngarkuar…</p>}{historyError && <p className="history-error" role="alert">{historyError}</p>}{!loadingVisits && !historyError && (visits.length ? visits.map(visit => <div className="history-visit" key={visit.id}><span>{new Intl.DateTimeFormat('sq-XK', { day: 'numeric', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit' }).format(new Date(visit.startsAtUtc))}</span><b>{visit.serviceName}</b><span>{visit.barberName}</span><span className={`status-pill status-${visit.status.toLowerCase()}`}>{visit.status === 'Confirmed' ? 'Konfirmuar' : visit.status === 'Completed' ? 'Përfunduar' : visit.status === 'Cancelled' ? 'Anuluar' : visit.status}</span></div>) : <p>Ky klient nuk ka ende vizita të regjistruara.</p>)}</div>}{profileCustomer?.id === customer.id && <form className="customer-profile-form" onSubmit={saveProfile}><label>Shënime private<input name="notes" maxLength={1000} defaultValue={customer.notes ?? ''} placeholder="Preferencat e klientit" /></label><label>Berberi i preferuar<select name="favoriteBarberId" defaultValue={customer.favoriteBarberId ?? ''}><option value="">Pa preferencë</option>{barbers.filter(barber => barber.isActive).map(barber => <option key={barber.id} value={barber.id}>{barber.name}</option>)}</select></label><button className="button button-dark">Ruaj profilin</button>{profileError && <span className="history-error" role="alert">{profileError}</span>}</form>}</div>)}{!customers.length && <EmptyState icon={<Users />} title="Nuk u gjet asnjë klient" copy="Klientët tuaj do të shfaqen këtu." />}</div></section></>
}

function WaitlistPage({ customers, services, barbers }: { customers: Customer[]; services: Service[]; barbers: Barber[] }) {
  const [entries, setEntries] = useState<AppointmentWaitlistEntry[]>([])
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)

  const refresh = useCallback(async () => {
    setEntries(await api<AppointmentWaitlistEntry[]>('/api/waitlist'))
  }, [])

  useEffect(() => {
    refresh()
      .catch(reason => setError(reason instanceof Error ? reason.message : 'Lista e pritjes nuk u ngarkua.'))
      .finally(() => setLoading(false))
  }, [refresh])

  async function addEntry(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const formElement = event.currentTarget
    const form = new FormData(formElement)
    setError('')
    setSaving(true)
    try {
      await api('/api/waitlist', json({
        customerId: form.get('customerId'),
        serviceId: form.get('serviceId'),
        barberId: form.get('barberId') || null,
      }))
      formElement.reset()
      await refresh()
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Klienti nuk u shtua në listën e pritjes.')
    } finally { setSaving(false) }
  }

  async function removeEntry(id: string) {
    setError('')
    try {
      await api(`/api/waitlist/${id}`, { method: 'DELETE' })
      await refresh()
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Klienti nuk u hoq nga lista e pritjes.')
    }
  }

  return <><PageHeader eyebrow="REZERVIMET" title="Lista e pritjes" description="Mbani radhën e klientëve që presin të caktojnë termin." /><section className="card content-card"><div className="section-title"><div><h2>Shto klient në radhë</h2><p>Zgjidhni klientin, shërbimin dhe berberin e preferuar nëse dihet.</p></div></div>{error && <div className="error-banner" role="alert">{error}</div>}<form className="settings-form" onSubmit={addEntry}><label>Klienti<select name="customerId" required defaultValue=""><option value="" disabled>Zgjidh klientin</option>{customers.map(customer => <option key={customer.id} value={customer.id}>{customer.name} · {customer.phone}</option>)}</select></label><label>Shërbimi<select name="serviceId" required defaultValue=""><option value="" disabled>Zgjidh shërbimin</option>{services.map(service => <option key={service.id} value={service.id}>{service.name}</option>)}</select></label><label>Berberi i preferuar<select name="barberId" defaultValue=""><option value="">Pa preferencë</option>{barbers.map(barber => <option key={barber.id} value={barber.id}>{barber.name}</option>)}</select></label><button className="button button-dark" disabled={saving || !customers.length || !services.length}>{saving ? 'Duke ruajtur…' : 'Shto në listën e pritjes'}</button>{(!customers.length || !services.length) && <p className="form-hint">Shtoni së pari klientë dhe shërbime aktive.</p>}</form></section><section className="card content-card"><div className="section-title"><div><h2>Klientët në radhë</h2><p>{entries.length} kërkesa · sipas radhës së regjistrimit</p></div></div>{loading && <p className="calendar-loading">Duke ngarkuar listën…</p>}{entries.map(entry => <div className="account-row" key={entry.id}><div><b>{entry.customerName} · {entry.customerPhone}</b><span>{entry.serviceName} · {entry.barberName ?? 'Çdo berber'} · {new Intl.DateTimeFormat('sq-XK', { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(entry.createdAtUtc))}</span></div><button className="history-toggle" onClick={() => void removeEntry(entry.id)}>Hiq nga radha</button></div>)}{!loading && entries.length === 0 && <EmptyState icon={<Clock3 />} title="Lista e pritjes është bosh" copy="Klientët që presin termin do të shfaqen këtu." />}</section></>
}

function ProductsPage({ products, currency, canManage, onNew, onRefresh }: { products: Product[]; currency: string; canManage: boolean; onNew: () => void; onRefresh: () => Promise<void> }) {
  const [adjusting, setAdjusting] = useState<Product | null>(null)
  const [adjustError, setAdjustError] = useState('')
  const [historyProduct, setHistoryProduct] = useState<Product | null>(null)
  const [movements, setMovements] = useState<StockMovement[]>([])
  const [historyError, setHistoryError] = useState('')

  async function adjustStock(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!adjusting) return
    const form = new FormData(event.currentTarget)
    setAdjustError('')
    try {
      await api(`/api/products/${adjusting.id}/adjust-stock`, {
        method: 'POST',
        body: JSON.stringify({ quantity: Number(form.get('quantity')), reason: form.get('reason') }),
      })
      setAdjusting(null)
      await onRefresh()
    } catch (reason) {
      setAdjustError(reason instanceof Error ? reason.message : 'Stoku nuk mund të ndryshohej.')
    }
  }

  async function toggleActive(product: Product) {
    try {
      await api(`/api/products/${product.id}/active`, { method: 'PATCH', body: JSON.stringify(!product.isActive) })
      await onRefresh()
    } catch (reason) {
      setAdjustError(reason instanceof Error ? reason.message : 'Statusi i produktit nuk u ndryshua.')
    }
  }

  async function showMovements(product: Product) {
    setHistoryProduct(product)
    setHistoryError('')
    try {
      setMovements(await api<StockMovement[]>(`/api/products/${product.id}/movements`))
    } catch (reason) {
      setHistoryError(reason instanceof Error ? reason.message : 'Historiku i stokut nuk u ngarkua.')
    }
  }

  return <><PageHeader eyebrow="MAGAZINA" title="Stoku" description="Produktet për shitje dhe sasitë në dispozicion." action={canManage ? <button className="button button-dark" onClick={onNew}><Plus size={17} /> Shto produkt</button> : undefined} /><section className="card content-card"><div className="section-title"><div><h2>Katalogu i produkteve</h2><p>{products.length} produkte gjithsej · {products.filter(product => product.stockQuantity <= product.lowStockThreshold && product.isActive).length} me stok të ulët</p></div></div>{adjustError && <div className="error-banner" role="alert">{adjustError}</div>}<div className="data-table"><div className="table-head table-products"><span>PRODUKTI</span><span>SKU</span><span>ÇMIMI</span><span>STOKU</span><span></span></div>{products.map(product => <div className="table-row table-products" key={product.id}><div className="table-primary"><div className="table-icon"><Package2 size={16} /></div><b>{product.name}</b>{!product.isActive && <span className="inactive-label">Joaktiv</span>}</div><span>{product.sku || '—'}</span><span>{money(product.price, currency)}</span><span className={product.stockQuantity <= product.lowStockThreshold ? 'stock-low' : ''}>{product.stockQuantity}{product.stockQuantity <= product.lowStockThreshold ? ' · I ulët' : ''}</span><div className="product-actions"><button className="history-toggle" onClick={() => void showMovements(product)}>Historiku</button>{canManage && <><button className="history-toggle" onClick={() => {setAdjusting(product);setAdjustError('')}}>Korrigjo stokun</button><button className="service-toggle" onClick={() => void toggleActive(product)}>{product.isActive ? 'Çaktivizo' : 'Aktivizo'}</button></>}</div></div>)}{!products.length && <EmptyState icon={<Package2 />} title="Katalogu është bosh" copy={canManage ? "Shtoni produkte për t'i shitur dhe ndjekur stokun." : 'Produktet e berberhanes do të shfaqen këtu.'} />}</div></section>{adjusting && <div className="modal-backdrop" onMouseDown={event => {if(event.target === event.currentTarget) setAdjusting(null)}}><section className="modal-card" role="dialog" aria-modal="true" aria-labelledby="stock-title"><div className="modal-header"><div><p className="eyebrow">STOKU · {adjusting.stockQuantity} NË DISPOZICION</p><h2 id="stock-title">{adjusting.name}</h2></div><button className="icon-button" onClick={() => setAdjusting(null)} aria-label="Mbyll"><X size={19} /></button></div><form className="modal-form" onSubmit={adjustStock}><label>Ndryshimi i sasisë (+ ose −)<input name="quantity" type="number" min="-100000" max="100000" defaultValue="1" required /></label><label>Arsyeja<input name="reason" maxLength={120} placeholder="p.sh. Numërim fizik" required /></label>{adjustError && <div className="error-banner" role="alert">{adjustError}</div>}<div className="modal-actions"><button type="button" className="button button-quiet" onClick={() => setAdjusting(null)}>Anulo</button><button className="button button-dark">Ruaj ndryshimin</button></div></form></section></div>}{historyProduct && <div className="modal-backdrop" onMouseDown={event => {if(event.target === event.currentTarget) setHistoryProduct(null)}}><section className="modal-card" role="dialog" aria-modal="true" aria-labelledby="history-title"><div className="modal-header"><div><p className="eyebrow">LËVIZJET E STOKUT</p><h2 id="history-title">{historyProduct.name}</h2></div><button className="icon-button" onClick={() => setHistoryProduct(null)} aria-label="Mbyll"><X size={19} /></button></div>{historyError && <div className="error-banner" role="alert">{historyError}</div>}{!historyError && movements.map(movement => <div className="stock-movement" key={movement.id}><span>{new Intl.DateTimeFormat('sq-XK', {day:'2-digit', month:'short', year:'numeric'}).format(new Date(movement.createdAtUtc))}</span><b className={movement.quantityDelta < 0 ? 'stock-low' : ''}>{movement.quantityDelta > 0 ? '+' : ''}{movement.quantityDelta}</b><span>{movement.reason === 'Sale' ? 'Shitje' : movement.reason === 'InitialStock' ? 'Stok fillestar' : movement.reason}</span></div>)}{!historyError && !movements.length && <p className="form-hint">Nuk ka ende lëvizje stoku për këtë produkt.</p>}</section></div>}</>
}

function PurchasesPage({ products, currency, onRefresh }: { products: Product[]; currency: string; onRefresh: () => Promise<void> }) {
  const [suppliers, setSuppliers] = useState<Supplier[]>([])
  const [purchases, setPurchases] = useState<ProductPurchase[]>([])
  const [error, setError] = useState('')
  const [saving, setSaving] = useState(false)

  const refresh = useCallback(async () => {
    const [supplierRows, purchaseRows] = await Promise.all([
      api<Supplier[]>('/api/suppliers'),
      api<ProductPurchase[]>('/api/suppliers/purchases'),
    ])
    setSuppliers(supplierRows)
    setPurchases(purchaseRows)
  }, [])

  useEffect(() => {
    refresh().catch(reason => setError(reason instanceof Error ? reason.message : 'Furnizimet nuk u ngarkuan.'))
  }, [refresh])

  async function createSupplier(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const formElement = event.currentTarget
    setSaving(true)
    setError('')
    const form = new FormData(formElement)
    try {
      await api('/api/suppliers', json({
        name: form.get('name'), contactName: form.get('contactName') || null,
        phone: form.get('phone') || null, email: form.get('email') || null,
      }))
      formElement.reset()
      await refresh()
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Furnitori nuk u ruajt.')
    } finally { setSaving(false) }
  }

  async function recordPurchase(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const formElement = event.currentTarget
    setSaving(true)
    setError('')
    const form = new FormData(formElement)
    try {
      await api('/api/suppliers/purchases', json({
        supplierId: form.get('supplierId'), productId: form.get('productId'),
        quantity: Number(form.get('quantity')), unitCost: Number(form.get('unitCost')),
      }))
      formElement.reset()
      await Promise.all([refresh(), onRefresh()])
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Furnizimi nuk u regjistrua.')
    } finally { setSaving(false) }
  }

  return <><PageHeader eyebrow="MAGAZINA" title="Furnizimet" description="Menaxhoni furnitorët dhe pranimin e produkteve në stok." /><section className="card content-card"><div className="section-title"><div><h2>Furnitori i ri</h2><p>Ruani kontaktet për porositë e produkteve.</p></div></div>{error && <div className="error-banner" role="alert">{error}</div>}<form className="settings-form" onSubmit={createSupplier}><label>Emri i furnitorit<input name="name" maxLength={160} required /></label><label>Personi kontaktues<input name="contactName" maxLength={120} /></label><label>Telefoni<input name="phone" maxLength={32} /></label><label>Email<input name="email" type="email" maxLength={254} /></label><button className="button button-dark" disabled={saving}>Ruaj furnitorin</button></form><div className="account-list">{suppliers.map(supplier => <div className="account-row" key={supplier.id}><div><b>{supplier.name}</b><span>{[supplier.contactName, supplier.phone, supplier.email].filter(Boolean).join(' · ') || 'Pa të dhëna kontakti'}</span></div></div>)}{!suppliers.length && <p className="form-hint">Shtoni furnitorin e parë për të regjistruar blerje.</p>}</div></section><section className="card content-card"><div className="section-title"><div><h2>Regjistro furnizim</h2><p>Sasia dhe kostoja ruhen bashkë me lëvizjen e stokut.</p></div></div><form className="settings-form" onSubmit={recordPurchase}><label>Furnitori<select name="supplierId" required defaultValue=""><option value="" disabled>Zgjidh furnitorin</option>{suppliers.filter(item => item.isActive).map(item => <option key={item.id} value={item.id}>{item.name}</option>)}</select></label><label>Produkti<select name="productId" required defaultValue=""><option value="" disabled>Zgjidh produktin</option>{products.map(item => <option key={item.id} value={item.id}>{item.name} · stok {item.stockQuantity}</option>)}</select></label><label>Sasia<input name="quantity" type="number" min="1" max="100000" required /></label><label>Kostoja për njësi<input name="unitCost" type="number" min="0" step="0.01" required /></label><button className="button button-dark" disabled={saving || !suppliers.length || !products.length}>Regjistro dhe shto në stok</button></form></section><section className="card content-card"><div className="section-title"><div><h2>Historiku i furnizimeve</h2><p>{purchases.length} blerje të fundit · vlera sipas kostos së regjistruar</p></div></div>{purchases.map(item => <div className="report-row" key={item.id}><span>{new Date(item.purchasedAtUtc).toLocaleDateString('sq-XK')} · {item.supplierName}</span><div className="report-track"><i style={{ width: `${Math.min(100, item.quantity * item.unitCost / Math.max(...purchases.map(row => row.quantity * row.unitCost), 1) * 100)}%` }} /></div><b>{item.productName} × {item.quantity} · {money(item.quantity * item.unitCost, currency)}</b></div>)}{!purchases.length && <p className="form-hint">Nuk ka ende furnizime të regjistruara.</p>}</section></>
}

function SalesPage({ sales, expenses, cashRegister, todayRevenue, currency, products, services, packages, onNew, onRefund, onNewExpense, onOpenRegister, onCloseRegister }: { sales: Sale[]; expenses: Expense[]; cashRegister: CashRegister | null; todayRevenue: number; currency: string; products: Product[]; services: Service[]; packages: ServicePackage[]; onNew: () => void; onRefund: (sale: Sale) => void; onNewExpense: () => void; onOpenRegister: () => void; onCloseRegister: () => void }) {
  function itemLabel(sale: Sale) {
    const product = sale.productId ? products.find(item => item.id === sale.productId) : null
    const service = sale.serviceId ? services.find(item => item.id === sale.serviceId) : null
    const servicePackage = sale.packageId ? packages.find(item => item.id === sale.packageId) : null
    return product ? `${product.name} × ${sale.quantity}` : servicePackage?.name ?? service?.name ?? 'Shitje manuale'
  }
  return <>
    <PageHeader eyebrow="ARKA" title="Shitjet" description="Regjistroni shitjet, shpenzimet dhe gjendjen e arkës." action={<div className="calendar-filters"><button className="button button-quiet" onClick={onNewExpense}>Regjistro shpenzim</button><button className="button button-dark" onClick={onNew}><Plus size={17} /> Regjistro shitje</button></div>} />
    <div className="metric-grid sales-metric">
      <Metric label="Të ardhurat sot" value={money(todayRevenue, currency)} note="Pas rimbursimeve të regjistruara" icon={<Wallet />} />
      <Metric label="Transaksionet" value={String(sales.length)} note="100 transaksionet e fundit" icon={<CreditCard />} />
      <Metric label="Arka" value={cashRegister?.isOpen ? 'E hapur' : 'E mbyllur'} note={cashRegister?.isOpen ? `Gjendja e pritur: ${money(cashRegister.expectedCash ?? 0, currency)}` : 'Nisni turnin e arkës'} icon={<Wallet />} />
    </div>
    <section className="card content-card">
      <div className="section-title"><div><h2>Arka ditore</h2><p>{cashRegister?.isOpen ? `Hapur ${cashRegister.openedAtUtc ? new Date(cashRegister.openedAtUtc).toLocaleString('sq-XK') : ''} · ${money(cashRegister.cashSales, currency)} cash · ${money(cashRegister.cashExpenses, currency)} shpenzime` : 'Hapni arkën me gjendjen fillestare për të nisur turnin.'}</p></div><button className={cashRegister?.isOpen ? 'button button-quiet' : 'button button-dark'} onClick={cashRegister?.isOpen ? onCloseRegister : onOpenRegister}>{cashRegister?.isOpen ? 'Mbyll arkën' : 'Hap arkën'}</button></div>
      {!cashRegister?.isOpen && <p className="form-hint">Shitjet mund të regjistrohen edhe pa sesion arke; ato nuk do të përfshihen në rakordimin e arkës.</p>}
    </section>
    <section className="card content-card">
      <div className="section-title"><div><h2>Transaksionet e fundit</h2><p>Pagesat në arkë</p></div></div>
      <div className="data-table"><div className="table-head table-sales"><span>DATA</span><span>ARTIKULLI</span><span>MËNYRA E PAGESËS</span><span>SHUMA</span></div>
        {sales.map(sale => <div className="table-row table-sales" key={sale.id}><span>{new Intl.DateTimeFormat('sq-XK', { day: '2-digit', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit' }).format(new Date(sale.createdAtUtc))}</span><span>{itemLabel(sale)}</span><span className="payment-label"><CreditCard size={15} />{sale.paymentMethod === 'Cash' ? 'Para në dorë' : sale.paymentMethod === 'Card' ? 'Kartelë' : `Ndarë · ${money(sale.cashAmount, currency)} cash + ${money(sale.cardAmount, currency)} kartelë`}</span><b>{money(sale.amount, currency)}<small className="form-hint"> Përfshirë DDV {sale.vatRatePercent}%: {money(sale.vatAmount, currency)}</small>{sale.discountAmount > 0 && <small className="form-hint"> Zbritje: {money(sale.discountAmount, currency)}</small>}{sale.isRefunded ? <small className="form-hint"> Rimbursuar{sale.refundedAtUtc ? ` më ${new Date(sale.refundedAtUtc).toLocaleDateString('sq-XK')}` : ''}</small> : sale.paymentMethod === 'Cash' && <button className="button button-quiet" onClick={() => onRefund(sale)} disabled={!cashRegister?.isOpen}>Rimburso cash</button>}</b></div>)}
        {!sales.length && <EmptyState icon={<Wallet />} title="Asnjë shitje e regjistruar" copy="Regjistroni pagesën e parë në arkë." />}
      </div>
    </section>
    <section className="card content-card">
      <div className="section-title"><div><h2>Shpenzimet e fundit</h2><p>100 shpenzimet e fundit të organizatës</p></div></div>
      <div className="data-table">{expenses.map(expense => <div className="table-row table-sales" key={expense.id}><span>{new Intl.DateTimeFormat('sq-XK', { day: '2-digit', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit' }).format(new Date(expense.createdAtUtc))}</span><span>{expense.category}{expense.notes ? ` · ${expense.notes}` : ''}</span><span className="payment-label"><CreditCard size={15} />{expense.paymentMethod === 'Cash' ? 'Para në dorë' : 'Kartelë'}</span><b>{money(expense.amount, currency)}</b></div>)}{!expenses.length && <p className="form-hint">Nuk ka shpenzime të regjistruara.</p>}</div>
    </section>
  </>
}

function ReportsPage({ currency }: { currency: string }) {
  const [mode, setMode] = useState<CalendarMode>('month')
  const [selectedDate, setSelectedDate] = useState(() => dateInputValue(new Date()))
  const [report, setReport] = useState<RevenueReport | null>(null)
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState('')
  const range = useMemo(() => {
    const selected = new Date(`${selectedDate}T00:00:00`)
    const from = new Date(selected)
    const to = new Date(selected)
    if (mode === 'week') {
      from.setDate(from.getDate() - ((from.getDay() + 6) % 7))
      to.setTime(from.getTime())
      to.setDate(to.getDate() + 6)
    } else if (mode === 'month') {
      from.setDate(1)
      to.setTime(from.getTime())
      to.setMonth(to.getMonth() + 1)
      to.setDate(0)
    }
    return { from, to }
  }, [mode, selectedDate])

  useEffect(() => {
    let active = true
    setLoading(true)
    setError('')
    api<RevenueReport>(`/api/reports/revenue?from=${dateInputValue(range.from)}&to=${dateInputValue(range.to)}`)
      .then(data => { if (active) setReport(data) })
      .catch(reason => { if (active) setError(reason instanceof Error ? reason.message : 'Raporti nuk mund të ngarkohej.') })
      .finally(() => { if (active) setLoading(false) })
    return () => { active = false }
  }, [range])

  function moveRange(direction: -1 | 1) {
    const next = new Date(`${selectedDate}T00:00:00`)
    if (mode === 'day') next.setDate(next.getDate() + direction)
    else if (mode === 'week') next.setDate(next.getDate() + direction * 7)
    else next.setMonth(next.getMonth() + direction)
    setSelectedDate(dateInputValue(next))
  }

  function exportCsv() {
    if (!report) return
    const rows = [
      ['Lloji', 'Data / mënyra', `Të ardhurat (${currency})`],
      ['Përmbledhje', 'Qarkullimi neto', report.total.toFixed(2)],
      ['Përmbledhje', 'Rimbursime cash', report.refunds.toFixed(2)],
      ['Përmbledhje', 'Shpenzime të regjistruara', (report.recordedExpenses).toFixed(2)],
      ['Përmbledhje', 'Blerje inventari', (report.inventoryPurchases).toFixed(2)],
      ['Përmbledhje', 'Fitim i vlerësuar (bazë cash)', (report.estimatedProfit).toFixed(2)],
      ...report.dailyRevenue.map(day => [
        'Ditore',
        dateLabel(new Date(`${day.date}T12:00:00`), { year: 'numeric', month: '2-digit', day: '2-digit' }),
        day.amount.toFixed(2),
      ]),
      ...report.paymentMethods.map(item => ['Sipas pagesës', item.paymentMethod === 'Cash' ? 'Para në dorë' : 'Kartelë', item.amount.toFixed(2)]),
    ]
    const csv = rows.map(row => row.map(value => `"${value.replaceAll('"', '""')}"`).join(';')).join('\r\n')
    const link = document.createElement('a')
    const url = URL.createObjectURL(new Blob([`\uFEFF${csv}`], { type: 'text/csv;charset=utf-8' }))
    link.href = url
    link.download = `barberos-raporti-${new Date().toISOString().slice(0, 10)}.csv`
    link.click()
    window.setTimeout(() => URL.revokeObjectURL(url), 1000)
  }
  const periodLabel = mode === 'day'
    ? dateLabel(range.from)
    : mode === 'week'
      ? `${dateLabel(range.from, { day: 'numeric', month: 'short' })} – ${dateLabel(range.to, { day: 'numeric', month: 'long', year: 'numeric' })}`
      : dateLabel(range.from, { month: 'long', year: 'numeric' })
  const maxDaily = Math.max(...(report?.dailyRevenue.map(day => day.amount) ?? [0]), 1)
  const comparison = (report?.total ?? 0) - (report?.previousPeriodTotal ?? 0)
  return <>
    <PageHeader eyebrow="ANALIZA" title="Raportet" description="Qarkullimi sipas periudhës, shërbimit dhe berberit." action={<button className="button button-quiet" onClick={exportCsv} disabled={!report}>Eksporto CSV</button>} />
    <section className="card content-card report-controls">
      <div className="calendar-navigation">
        <button className="icon-button" aria-label="Periudha e mëparshme" onClick={() => moveRange(-1)}>‹</button>
        <button className="icon-button" aria-label="Periudha e ardhshme" onClick={() => moveRange(1)}>›</button>
        <b>{periodLabel}</b>
        <button className="button button-quiet calendar-today" onClick={() => setSelectedDate(dateInputValue(new Date()))}>Sot</button>
      </div>
      <div className="calendar-filters">
        <input aria-label="Zgjidh datën e raportit" type="date" value={selectedDate} onChange={event => setSelectedDate(event.target.value)} />
        <div className="calendar-modes" role="group" aria-label="Periudha e raportit">
          {(['day', 'week', 'month'] as const).map(item => <button key={item} className={mode === item ? 'calendar-mode-active' : ''} onClick={() => setMode(item)}>{item === 'day' ? 'Ditë' : item === 'week' ? 'Javë' : 'Muaj'}</button>)}
        </div>
      </div>
    </section>
    {error && <div className="error-banner" role="alert">{error}</div>}
    <div className="metric-grid report-metrics">
      <Metric label="Qarkullimi në periudhë" value={money(report?.total ?? 0, currency)} note={loading ? 'Duke përditësuar…' : `${report?.dailyRevenue.length ?? 0} ditë në raport`} icon={<ChartNoAxesCombined />} />
      <Metric label="Shpenzime të regjistruara" value={money(report?.recordedExpenses ?? 0, currency)} note="Shpenzime operative të regjistruara" icon={<Wallet />} />
      <Metric label="Blerje inventari" value={money(report?.inventoryPurchases ?? 0, currency)} note="Sasia × kostoja e furnizimit" icon={<Package2 />} />
      <Metric label="Fitim i vlerësuar" value={money(report?.estimatedProfit ?? 0, currency)} note="Qarkullim − rimbursime − shpenzime − blerje inventari" icon={<ChartNoAxesCombined />} />
    </div>
    <div className="metric-grid report-metrics">
      <Metric label="Pagesa me para në dorë" value={money(report?.paymentMethods.find(item => item.paymentMethod === 'Cash')?.amount ?? 0, currency)} note="Neto pas rimbursimeve" icon={<Wallet />} />
      <Metric label="Pagesa me kartelë" value={money(report?.paymentMethods.find(item => item.paymentMethod === 'Card')?.amount ?? 0, currency)} note="Nga transaksionet e regjistruara" icon={<CreditCard />} />
      <Metric label="Rimbursime cash" value={money(report?.refunds ?? 0, currency)} note="Të zbritura nga qarkullimi neto" icon={<Wallet />} />
      <Metric label="Ndryshimi ndaj periudhës paraardhëse" value={money(comparison, currency)} note={`Periudha paraardhëse: ${money(report?.previousPeriodTotal ?? 0, currency)}`} icon={<ChartNoAxesCombined />} />
    </div>
    <section className="card content-card">
      <div className="section-title"><div><h2>Të ardhurat ditore</h2><p>{periodLabel} · shitjet minus rimbursimet e ditës</p></div></div>
      {report?.dailyRevenue.map(day => <div className="report-row" key={day.date}>
        <span>{dateLabel(new Date(`${day.date}T12:00:00`), { weekday: 'long', day: 'numeric', month: 'long' })}</span>
        <div className="report-track"><i style={{ width: `${Math.max(day.amount > 0 ? 2 : 0, day.amount / maxDaily * 100)}%` }} /></div>
        <b>{money(day.amount, currency)}</b>
      </div>)}
    </section>
    <div className="dashboard-grid">
      <section className="card content-card">
        <div className="section-title"><div><h2>Të ardhurat sipas shërbimit</h2><p>Shitjet neto të shërbimeve në periudhën e zgjedhur</p></div></div>
        {report?.serviceRevenue.map(item => <div className="report-row" key={item.serviceName}>
          <span>{item.serviceName}</span>
          <div className="report-track"><i style={{ width: `${Math.max(item.amount > 0 ? 2 : 0, item.amount / Math.max(...report.serviceRevenue.map(entry => entry.amount), 1) * 100)}%` }} /></div>
          <b>{money(item.amount, currency)} · {item.salesCount}</b>
        </div>)}
        {!report?.serviceRevenue.length && <p className="form-hint">Nuk ka shitje shërbimesh në këtë periudhë.</p>}
      </section>
      <section className="card content-card">
        <div className="section-title"><div><h2>Performanca e ekipit</h2><p>Të ardhurat, komisioni i fituar dhe terminët e përfunduar</p></div></div>
        {report?.barberPerformance.map(item => <div className="report-row" key={item.barberName}>
          <span>{item.barberName}</span>
          <div className="report-track"><i style={{ width: `${Math.max(item.revenue > 0 ? 2 : 0, item.revenue / Math.max(...report.barberPerformance.map(entry => entry.revenue), 1) * 100)}%` }} /></div>
          <b>{money(item.revenue, currency)} · komision {money(item.commissionAmount, currency)} · bakshish {money(item.tipAmount, currency)} · {item.completedAppointments} termine</b>
        </div>)}
        {!report?.barberPerformance.length && <p className="form-hint">Nuk ka të dhëna stafi në këtë periudhë.</p>}
      </section>
    </div>
    <section className="card content-card">
      <div className="section-title"><div><h2>Produktet më të shitura</h2><p>Sasia dhe të ardhurat pas rimbursimeve të periudhës</p></div></div>
      {report?.topProducts.map(item => <div className="report-row" key={item.productName}>
        <span>{item.productName}</span>
        <div className="report-track"><i style={{ width: `${Math.max(item.quantitySold > 0 ? 2 : 0, item.quantitySold / Math.max(...report.topProducts.map(entry => entry.quantitySold), 1) * 100)}%` }} /></div>
        <b>{item.quantitySold} copë · {money(item.revenue, currency)}</b>
      </div>)}
      {!report?.topProducts.length && <p className="form-hint">Nuk ka shitje produktesh në këtë periudhë.</p>}
    </section>
  </>
}

function SettingsPage({ user, onOrganizationUpdated, onCompanyNameUpdated }: { user: User; onOrganizationUpdated: (name: string) => void; onCompanyNameUpdated: (name: string) => void }) {
  const [organization, setOrganization] = useState<Organization | null>(null)
  const [branches, setBranches] = useState<OrganizationBranch[]>([])
  const [auditLogs, setAuditLogs] = useState<AdminAuditLog[]>([])
  const [businessHours, setBusinessHours] = useState<BusinessHour[]>([])
  const [bufferMinutes, setBufferMinutes] = useState(0)
  const [settingsError, setSettingsError] = useState('')
  const [saved, setSaved] = useState(false)
  const [savingHours, setSavingHours] = useState(false)
  const [exporting, setExporting] = useState(false)
  useEffect(() => {
    api<Organization>('/api/organization')
      .then(setOrganization)
      .catch(reason => setSettingsError(reason instanceof Error ? reason.message : 'Cilësimet nuk u ngarkuan.'))
    api<BusinessHour[]>('/api/organization/business-hours')
      .then(setBusinessHours)
      .catch(reason => setSettingsError(reason instanceof Error ? reason.message : 'Orari i punës nuk u ngarkua.'))
    api<{ bufferMinutes: number }>('/api/organization/booking-settings')
      .then(settings => setBufferMinutes(settings.bufferMinutes))
      .catch(reason => setSettingsError(reason instanceof Error ? reason.message : 'Cilësimet e rezervimit nuk u ngarkuan.'))
    if (user.role === 'Owner') {
      api<OrganizationBranch[]>('/api/organization/branches')
        .then(setBranches)
        .catch(reason => setSettingsError(reason instanceof Error ? reason.message : 'Degët nuk u ngarkuan.'))
    }
    if (user.role === 'Owner' || user.role === 'Manager') {
      api<AdminAuditLog[]>('/api/admin-audit')
        .then(setAuditLogs)
        .catch(reason => setSettingsError(reason instanceof Error ? reason.message : 'Regjistri i veprimeve nuk u ngarkua.'))
    }
  }, [])

  async function saveOrganization(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!organization) return
    const form = new FormData(event.currentTarget)
    setSettingsError('')
    setSaved(false)
    try {
      const updated = await api<Organization>('/api/organization', {
        method: 'PUT',
        body: JSON.stringify({ name: form.get('name'), companyName: form.get('companyName'), address: form.get('address') || null, logoUrl: form.get('logoUrl') || null }),
      })
      setOrganization(updated)
      onOrganizationUpdated(updated.name)
      onCompanyNameUpdated(updated.companyName)
      setSaved(true)
    } catch (reason) {
      setSettingsError(reason instanceof Error ? reason.message : 'Cilësimet nuk u ruajtën.')
    }
  }

  async function saveBusinessHours(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setSettingsError('')
    setSavingHours(true)
    const form = new FormData(event.currentTarget)
    const hours = businessHours.map(hour => ({
      ...hour,
      isClosed: form.get(`closed-${hour.dayOfWeek}`) === 'on',
      opensAt: String(form.get(`opens-${hour.dayOfWeek}`)),
      closesAt: String(form.get(`closes-${hour.dayOfWeek}`)),
    }))
    try {
      setBusinessHours(await api<BusinessHour[]>('/api/organization/business-hours', {
        method: 'PUT',
        body: JSON.stringify(hours),
      }))
    } catch (reason) {
      setSettingsError(reason instanceof Error ? reason.message : 'Orari nuk u ruajt.')
    } finally {
      setSavingHours(false)
    }
  }

  async function saveBookingSettings(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setSettingsError('')
    const form = new FormData(event.currentTarget)
    try {
      const settings = await api<{ bufferMinutes: number }>('/api/organization/booking-settings', {
        method: 'PUT',
        body: JSON.stringify({ bufferMinutes: Number(form.get('bufferMinutes')) }),
      })
      setBufferMinutes(settings.bufferMinutes)
      setSaved(true)
    } catch (reason) {
      setSettingsError(reason instanceof Error ? reason.message : 'Koha shtesë nuk u ruajt.')
    }
  }

  async function exportData() {
    setSettingsError('')
    setExporting(true)
    try {
      const response = await fetch('/api/organization/export', { credentials: 'include' })
      if (!response.ok) throw new Error('Eksportimi nuk u krye. Kontrolloni autorizimin dhe provoni përsëri.')
      const blob = await response.blob()
      const url = URL.createObjectURL(blob)
      const link = document.createElement('a')
      link.href = url
      link.download = `barberos-export-${dateInputValue(new Date())}.zip`
      link.click()
      URL.revokeObjectURL(url)
    } catch (reason) {
      setSettingsError(reason instanceof Error ? reason.message : 'Të dhënat nuk mund të eksportoheshin.')
    } finally {
      setExporting(false)
    }
  }

  async function createBranch(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const formElement = event.currentTarget
    const form = new FormData(formElement)
    setSettingsError('')
    try {
      const branch = await api<OrganizationBranch>('/api/organization/branches', {
        method: 'POST',
        body: JSON.stringify({
          name: form.get('branchName'),
          address: form.get('branchAddress') || null,
          country: form.get('branchCountry'),
          currency: form.get('branchCurrency'),
        }),
      })
      setBranches(current => [...current, branch].sort((a, b) => a.name.localeCompare(b.name)))
      formElement.reset()
    } catch (reason) {
      setSettingsError(reason instanceof Error ? reason.message : 'Dega nuk u krijua.')
    }
  }

  async function switchBranch(organizationId: string) {
    setSettingsError('')
    try {
      await api<User>('/api/organization/active-branch', {
        method: 'POST',
        body: JSON.stringify({ organizationId }),
      })
      window.location.reload()
    } catch (reason) {
      setSettingsError(reason instanceof Error ? reason.message : 'Dega nuk u aktivizua.')
    }
  }

  return <><PageHeader eyebrow="PREFERENCAT" title="Cilësimet" description="Informacioni bazë i hapësirës suaj." /><section className="card settings-card"><div className="settings-title"><div className="table-icon"><Settings size={17} /></div><div><h2>Hapësira e punës</h2><p>Detajet e organizatës</p></div></div>{settingsError && <div className="error-banner" role="alert">{settingsError}</div>}{organization && user.role === 'Owner' && <form className="settings-form" onSubmit={saveOrganization}><label>Emri i berberhanes<input name="name" maxLength={120} defaultValue={organization.name} required /></label><label>Kompania pronare / zhvilluese<input name="companyName" maxLength={120} defaultValue={organization.companyName || 'AmBerTech'} placeholder="AmBerTech" required /><small>Shfaqet në fund të menusë së aplikacionit dhe ndahet mes degëve të kompanisë.</small></label><label>Adresa<input name="address" maxLength={240} defaultValue={organization.address ?? ''} /></label><label>Logoja (URL HTTP/HTTPS)<input name="logoUrl" type="url" maxLength={1000} defaultValue={organization.logoUrl ?? ''} placeholder="https://…" /></label><button className="button button-dark">Ruaj profilin e organizatës</button>{saved && <span className="save-confirmation" role="status">Cilësimet u ruajtën.</span>}</form>}{user.role === 'Owner' && <section className="business-hours-form"><div><h3>Degët e kompanisë</h3><p>Degët kanë klientë, termine, staf dhe raporte të ndara. Pronari mund të kalojë nga një degë në tjetrën.</p></div>{branches.map(branch => <div className="settings-row" key={branch.id}><span>{branch.name} · {branch.address || branch.country}</span>{branch.id === user.organizationId ? <b>Dega aktive</b> : <button className="button button-quiet" onClick={() => void switchBranch(branch.id)}>Hap degën</button>}</div>)}<form className="settings-form" onSubmit={createBranch}><label>Emri i degës<input name="branchName" maxLength={120} required /></label><label>Adresa<input name="branchAddress" maxLength={240} /></label><div className="form-grid"><label>Shteti<select name="branchCountry" defaultValue="Kosovo"><option value="Kosovo">Kosovë</option><option value="Albania">Shqipëri</option><option value="North Macedonia">Maqedoni e Veriut</option></select></label><label>Monedha<select name="branchCurrency" defaultValue="EUR"><option value="EUR">EUR</option><option value="ALL">ALL</option><option value="MKD">MKD</option></select></label></div><button className="button button-dark">Shto degë</button></form></section>}{user.role === 'Owner' && <button className="button button-quiet" onClick={exportData} disabled={exporting}>{exporting ? 'Duke përgatitur eksportin…' : 'Eksporto të dhënat e organizatës'}</button>}{organization && user.role === 'Owner' && businessHours.length === 7 && <form className="business-hours-form" onSubmit={saveBusinessHours}><div><h3>Orari i punës</h3><p>Përcaktoni kur klientët mund të kërkojnë termine online.</p></div>{[...businessHours].sort((a, b) => a.dayOfWeek - b.dayOfWeek).map(hour => <div className="business-hour-row" key={hour.dayOfWeek}><b>{weekDays[hour.dayOfWeek]}</b><label className="business-closed"><input type="checkbox" name={`closed-${hour.dayOfWeek}`} defaultChecked={hour.isClosed} /> Mbyllur</label><label>Hapet<input type="time" name={`opens-${hour.dayOfWeek}`} defaultValue={hour.opensAt} /></label><label>Mbyllet<input type="time" name={`closes-${hour.dayOfWeek}`} defaultValue={hour.closesAt} /></label></div>)}<button className="button button-dark" disabled={savingHours}>{savingHours ? 'Duke ruajtur…' : 'Ruaj orarin'}</button></form>}{organization && user.role === 'Owner' && <form className="settings-form" onSubmit={saveBookingSettings}><label>Koha shtesë mes termineve<input name="bufferMinutes" type="number" min="0" max="120" step="5" value={bufferMinutes} onChange={event => setBufferMinutes(Number(event.target.value))} /><small>0–120 minuta; zbatohet edhe për rezervimet publike.</small></label><button className="button button-quiet">Ruaj rregullin e intervalit</button></form>}{organization && user.role === 'Owner' && <div className="public-booking-link"><span>Linku publik për rezervime</span><a href={`/book/${user.organizationId}`} target="_blank" rel="noreferrer">{window.location.origin}/book/{user.organizationId}</a></div>}{organization && <><div className="settings-row"><span>Monedha</span><b>{organization.currency}</b></div><div className="settings-row"><span>Shteti</span><b>{organization.country}</b></div></>}<div className="settings-row"><span>Llogaria juaj</span><b>{user.name} · {user.email}</b></div><div className="settings-row"><span>Roli</span><b>{user.role === 'Owner' ? 'Pronar' : user.role === 'Manager' ? 'Menaxher' : 'Berberi'}</b></div><section className="business-hours-form admin-audit-section"><div><h3>Regjistri i veprimeve administrative</h3><p>100 ndryshimet e fundit në këtë degë. Ruhet veprimi dhe ID-ja e objektit, jo të dhënat private të formularëve.</p></div>{auditLogs.length ? auditLogs.map(item => <div className="audit-log-row" key={item.id}><span>{new Date(item.occurredAtUtc).toLocaleString('sq-XK')}</span><b>{item.action === 'Created' ? 'Krijoi' : item.action === 'Updated' ? 'Përditësoi' : 'Fshiu'} {item.entityType}</b><span>ID {item.entityId}</span><small>Përdorues {item.actorUserId.slice(0, 8)}</small></div>) : <p className="form-hint">Nuk ka ende veprime administrative të regjistruara.</p>}</section><div className="notice-box"><ShieldCheck size={18} /><p>Fiskalizimi nuk është aktivizuar. Përpara lançimit fiskal nevojitet verifikim i ofruesit të autorizuar për shtetin tuaj.</p></div></section></>
}

function PublicBookingPage({ organizationId }: { organizationId: string }) {
  const [catalog, setCatalog] = useState<PublicBookingCatalog | null>(null)
  const [serviceId, setServiceId] = useState('')
  const [barberId, setBarberId] = useState('')
  const [date, setDate] = useState(dateInputValue(new Date()))
  const [slots, setSlots] = useState<PublicBookingSlot[]>([])
  const [selectedSlot, setSelectedSlot] = useState('')
  const [loading, setLoading] = useState(true)
  const [loadingSlots, setLoadingSlots] = useState(false)
  const [error, setError] = useState('')
  const [success, setSuccess] = useState('')

  useEffect(() => {
    api<PublicBookingCatalog>(`/api/public/booking/${organizationId}`)
      .then(setCatalog)
      .catch(reason => setError(reason instanceof Error ? reason.message : 'Berberhane nuk u gjet.'))
      .finally(() => setLoading(false))
  }, [organizationId])

  useEffect(() => {
    if (!serviceId || !barberId || !date) {
      setSlots([])
      setSelectedSlot('')
      return
    }
    let active = true
    setLoadingSlots(true)
    setSelectedSlot('')
    api<PublicBookingSlot[]>(`/api/public/booking/${organizationId}/slots?serviceId=${serviceId}&barberId=${barberId}&date=${date}`)
      .then(result => { if (active) setSlots(result) })
      .catch(reason => { if (active) setError(reason instanceof Error ? reason.message : 'Oraret e lira nuk u ngarkuan.') })
      .finally(() => { if (active) setLoadingSlots(false) })
    return () => { active = false }
  }, [organizationId, serviceId, barberId, date])

  async function submitBooking(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!selectedSlot) return
    setError('')
    setSuccess('')
    const form = new FormData(event.currentTarget)
    try {
      await api(`/api/public/booking/${organizationId}`, {
        method: 'POST',
        body: JSON.stringify({
          serviceId,
          barberId,
          startsAtUtc: selectedSlot,
          customerName: form.get('customerName'),
          customerPhone: form.get('customerPhone'),
        }),
      })
      setSuccess('Kërkesa për rezervim u dërgua. Berberhaneja do ta konfirmojë terminin.')
      setSelectedSlot('')
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Rezervimi nuk u dërgua.')
    }
  }

  function publicServicePrice(service: PublicBookingCatalog['services'][number]) {
    const regularPrice = service.barberPrices.find(item => item.barberId === barberId)?.price ?? service.price
    if (!service.promotionName || !service.promotionDiscountType || service.promotionDiscount === null)
      return money(regularPrice, catalog?.currency ?? 'EUR')
    const discount = service.promotionDiscountType === 'Percent'
      ? regularPrice * service.promotionDiscount / 100
      : service.promotionDiscount
    return `${money(regularPrice, catalog?.currency ?? 'EUR')} → ${money(Math.max(0, regularPrice - discount), catalog?.currency ?? 'EUR')} · ${service.promotionName}`
  }

  const today = dateInputValue(new Date())
  const maxDate = dateInputValue(new Date(Date.now() + 90 * 86_400_000))
  if (loading) return <div className="public-booking-page"><div className="boot-screen">Duke ngarkuar…</div></div>
  return <main className="public-booking-page"><section className="public-booking-card"><div className="public-booking-brand"><div className="brand-mark"><Scissors size={19} /></div><span>Barber<span className="brand-light">OS</span></span></div><p className="eyebrow">REZERVIM ONLINE</p><h1>{catalog?.organizationName ?? 'Berberhane'}</h1><p className="public-booking-intro">Zgjidhni shërbimin, berberin dhe një orar të lirë.</p>{error && <div className="error-banner" role="alert">{error}</div>}{success && <div className="booking-success" role="status">{success}</div>}{catalog && <form className="public-booking-form" onSubmit={submitBooking}><label>Shërbimi<select value={serviceId} onChange={event => setServiceId(event.target.value)} required><option value="" disabled>Zgjidhni shërbimin</option>{catalog.services.map(service => <option key={service.id} value={service.id}>{service.name} · {service.durationMinutes} min · {publicServicePrice(service)}</option>)}</select></label><label>Berberi<select value={barberId} onChange={event => setBarberId(event.target.value)} required><option value="" disabled>Zgjidhni berberin</option>{catalog.barbers.map(barber => <option key={barber.id} value={barber.id}>{barber.name}{barber.specialties ? ` · ${barber.specialties}` : ''}</option>)}</select></label><label>Data<input type="date" min={today} max={maxDate} value={date} onChange={event => setDate(event.target.value)} required /></label><label>Orari i lirë<select value={selectedSlot} onChange={event => setSelectedSlot(event.target.value)} required disabled={loadingSlots || !serviceId || !barberId}><option value="">{loadingSlots ? 'Duke kërkuar…' : slots.length ? 'Zgjidhni orarin' : 'Nuk ka orare të lira'}</option>{slots.map(slot => <option key={slot.startsAtUtc} value={slot.startsAtUtc}>{slot.localTime}</option>)}</select></label><div className="public-customer-fields"><label>Emri<input name="customerName" maxLength={120} autoComplete="name" required /></label><label>Telefoni<input name="customerPhone" type="tel" maxLength={32} autoComplete="tel" required /></label></div><button className="button button-dark public-booking-submit" disabled={!selectedSlot}>Kërko rezervimin</button><p className="form-hint">Rezervimi mbetet në pritje derisa berberhaneja ta konfirmojë. Dërgimi nuk jep pëlqim për njoftime promocionale.</p></form>}{catalog && (!catalog.services.length || !catalog.barbers.length) && <div className="notice-box"><p>Rezervimi online nuk është ende i disponueshëm. Kontaktoni berberhanen.</p></div>}<a className="public-booking-back" href="/">BarberOS · AmBerTech</a></section></main>
}

function FormModal({ type, services, barbers, customers, products, packages, promotions, currency, appointment, refundSale, onClose, onSubmit, busy }: { type: FormType; services: Service[]; barbers: Barber[]; customers: Customer[]; products: Product[]; packages: ServicePackage[]; promotions: Promotion[]; currency: string; appointment: Appointment | null; refundSale: Sale | null; onClose: () => void; onSubmit: (event: FormEvent<HTMLFormElement>) => void; busy: boolean }) {
  const [walkIn, setWalkIn] = useState(false)
  const [paymentMethod, setPaymentMethod] = useState('Cash')
  const [saleItem, setSaleItem] = useState('')
  const [saleAmount, setSaleAmount] = useState('')
  const [saleBarberId, setSaleBarberId] = useState('')
  const [salePromotionId, setSalePromotionId] = useState('')
  function selectSaleItem(value: string) {
    setSaleItem(value)
    const [itemType, itemId] = value.split(':', 2)
    const service = itemType === 'service' ? services.find(item => item.id === itemId) : null
    const product = itemType === 'product' ? products.find(item => item.id === itemId) : null
    const servicePackage = itemType === 'package' ? packages.find(item => item.id === itemId) : null
    setSaleAmount(String(service
      ? service.barberPrices.find(item => item.barberId === saleBarberId)?.price ?? service.price
      : product?.price ?? servicePackage?.price ?? ''))
    setSalePromotionId('')
  }
  function selectSaleBarber(barberId: string) {
    setSaleBarberId(barberId)
    if (!saleItem.startsWith('service:')) return
    const service = services.find(item => item.id === saleItem.slice('service:'.length))
    if (service)
      setSaleAmount(String(service.barberPrices.find(item => item.barberId === barberId)?.price ?? service.price))
  }
  const activePromotion = promotions.find(item => item.id === salePromotionId &&
    Date.parse(item.startsAtUtc) <= Date.now() && Date.parse(item.endsAtUtc) > Date.now())
  const grossAmount = Number(saleAmount)
  const discountAmount = activePromotion
    ? Math.round(Math.min(Math.max(0, grossAmount - 0.01), activePromotion.discountType === 'Percent'
      ? grossAmount * activePromotion.discountValue / 100
      : activePromotion.discountValue) * 100) / 100
    : 0
  const title = { appointment: appointment ? 'Ndrysho rezervimin' : 'Rezervim i ri', service: 'Shërbim i ri', barber: 'Shto berber', staff: 'Llogari e re e stafit', customer: 'Klient i ri', product: 'Produkt i ri', sale: 'Regjistro shitjen', refund: 'Rimburso shitjen', expense: 'Regjistro shpenzim', 'register-open': 'Hap arkën', 'register-close': 'Mbyll arkën' }[type]
  return <div className="modal-backdrop" onMouseDown={event => { if (event.target === event.currentTarget) onClose() }}><section className="modal-card" role="dialog" aria-modal="true" aria-labelledby="modal-title"><div className="modal-header"><div><p className="eyebrow">BARBEROS</p><h2 id="modal-title">{title}</h2></div><button className="icon-button" onClick={onClose} aria-label="Mbyll"><X size={19} /></button></div><form className="modal-form" onSubmit={onSubmit}>
    {type === 'appointment' && <>{!appointment && <label className="checkbox-label"><input name="walkIn" type="checkbox" checked={walkIn} onChange={event => setWalkIn(event.target.checked)} /> Klient pa rezervim paraprak</label>}{walkIn && !appointment ? <><label>Emri i klientit<input name="customerName" maxLength={120} required /></label><label>Telefoni<input name="customerPhone" type="tel" maxLength={32} required /></label></> : <label>Klienti<select name="customerId" required defaultValue={appointment?.customerId ?? ''}><option value="" disabled>Zgjidh klientin</option>{customers.map(customer => <option value={customer.id} key={customer.id}>{customer.name} · {customer.phone}</option>)}</select></label>}<label>Shërbimi<select name="serviceId" required defaultValue={appointment?.serviceId ?? ''}><option value="" disabled>Zgjidh shërbimin</option>{services.map(service => <option value={service.id} key={service.id}>{service.name} · {service.durationMinutes} min</option>)}</select></label><label>Berberi<select name="barberId" required defaultValue={appointment?.barberId ?? ''}><option value="" disabled>Zgjidh berberin</option>{barbers.map(barber => <option value={barber.id} key={barber.id}>{barber.name}</option>)}</select></label><label>Data dhe ora<input name="startsAt" type="datetime-local" defaultValue={appointment ? dateTimeInputValue(new Date(appointment.startsAtUtc)) : undefined} required /></label>{(!customers.length && !walkIn || !services.length || !barbers.length) && <p className="form-hint">Për rezervim nevojiten klient, shërbim dhe berber aktiv.</p>}{walkIn && !appointment && <p className="form-hint">Klienti regjistrohet bashkë me terminin dhe nuk pajtohet automatikisht për njoftime promocionale.</p>}</>}
    {type === 'service' && <><label>Emri i shërbimit<input name="name" placeholder="p.sh. Prerje flokësh" required maxLength={100} /></label><div className="form-grid"><label>Kohëzgjatja (min)<input name="durationMinutes" type="number" min="5" max="480" defaultValue="30" required /></label><label>Çmimi ({currency})<input name="price" type="number" min="0" step="0.01" placeholder="0.00" required /></label></div></>}
    {type === 'barber' && <><label>Emri dhe mbiemri<input name="name" placeholder="p.sh. Arben Krasniqi" required /></label><label>Email-i (opsional)<input name="email" type="email" placeholder="berberi@berberhane.com" /></label><label>Specialitetet<input name="specialties" maxLength={500} placeholder="Prerje moderne, mjekër, fade" /></label></>}
    {type === 'staff' && <><label>Emri dhe mbiemri<input name="name" required /></label><label>Email-i i hyrjes<input name="email" type="email" autoComplete="email" required /></label><div className="form-grid"><label>Roli<select name="role"><option value="Barber">Berber</option><option value="Manager">Menaxher</option></select></label><label>Fjalëkalimi fillestar<input name="password" type="password" minLength={10} required /></label></div><p className="form-hint">Përdoruesi do të mund të kyçet me email dhe fjalëkalimin e dhënë.</p></>}
    {type === 'customer' && <><label>Emri i klientit<input name="name" required /></label><div className="form-grid"><label>Telefoni<input name="phone" type="tel" required /></label><label>Email-i (opsional)<input name="email" type="email" /></label></div><label className="checkbox-label"><input name="marketingConsent" type="checkbox" /> Klienti pranon komunikime promocionale</label></>}
    {type === 'product' && <><label>Emri i produktit<input name="name" maxLength={120} required /></label><div className="form-grid"><label>SKU (opsionale)<input name="sku" maxLength={80} /></label><label>Çmimi ({currency})<input name="price" type="number" min="0" step="0.01" required /></label></div><div className="form-grid"><label>Sasia fillestare<input name="stockQuantity" type="number" min="0" max="1000000" defaultValue="0" required /></label><label>Njofto kur stoku arrin<input name="lowStockThreshold" type="number" min="0" max="1000000" defaultValue="5" required /></label></div></>}
    {type === 'sale' && <>
      <label>Produkti, shërbimi ose paketa<select name="itemId" value={saleItem} onChange={event => selectSaleItem(event.target.value)} required><option value="" disabled>Zgjidh artikullin</option><optgroup label="Shërbimet">{services.map(service => <option value={`service:${service.id}`} key={service.id}>Shërbim · {service.name} ({money(service.price, currency)})</option>)}</optgroup><optgroup label="Paketat">{packages.map(servicePackage => <option value={`package:${servicePackage.id}`} key={servicePackage.id}>Paketë · {servicePackage.name} ({money(servicePackage.price, currency)})</option>)}</optgroup><optgroup label="Produktet">{products.map(product => <option value={`product:${product.id}`} key={product.id} disabled={product.stockQuantity < 1}>Produkt · {product.name} · Stok: {product.stockQuantity} ({money(product.price, currency)})</option>)}</optgroup></select></label>
      {saleItem.startsWith('service:') && <>
        <label>Promocioni<select name="promotionId" value={salePromotionId} onChange={event => setSalePromotionId(event.target.value)}><option value="">Pa promocion</option>{promotions.filter(item => item.serviceId === saleItem.slice('service:'.length) && Date.parse(item.startsAtUtc) <= Date.now() && Date.parse(item.endsAtUtc) > Date.now()).map(item => <option key={item.id} value={item.id}>{item.name} · {item.discountType === 'Percent' ? `${item.discountValue}%` : money(item.discountValue, currency)}</option>)}</select></label>
        {activePromotion && <p className="form-hint">Zbritje: {money(discountAmount, currency)} · Totali pas zbritjes: {money(Math.max(0.01, grossAmount - discountAmount), currency)}.</p>}
      </>}
      <div className="form-grid">{saleItem.startsWith('product:') && <label>Sasia<input name="quantity" type="number" min="1" max="1000" defaultValue="1" required /></label>}<label>Shuma para zbritjes ({currency})<input name="amount" type="number" min="0.01" step="0.01" value={saleAmount} onChange={event => setSaleAmount(event.target.value)} required /></label></div>
      {saleItem.startsWith('package:') && <p className="form-hint">Shitja e paketës regjistrohet me çmimin e saj të caktuar.</p>}
      <label>Mënyra e pagesës<select name="paymentMethod" value={paymentMethod} onChange={event => setPaymentMethod(event.target.value)}><option value="Cash">Para në dorë</option><option value="Card">Kartelë</option><option value="Split">E ndarë: para në dorë + kartelë</option></select></label>
      {paymentMethod === 'Split' && <><div className="form-grid"><label>Pjesa cash ({currency})<input name="cashAmount" type="number" min="0" step="0.01" required /></label><label>Pjesa kartelë ({currency})<input name="cardAmount" type="number" min="0" step="0.01" required /></label></div><p className="form-hint">Shuma e dy pjesëve duhet të jetë e barabartë me totalin pas zbritjes.</p></>}
      <div className="form-grid"><label>Klienti (opsional)<select name="customerId" defaultValue=""><option value="">Pa klient</option>{customers.map(customer => <option value={customer.id} key={customer.id}>{customer.name}</option>)}</select></label><label>Berberi (opsional)<select name="barberId" value={saleBarberId} onChange={event => selectSaleBarber(event.target.value)}><option value="">Pa berber</option>{barbers.map(barber => <option value={barber.id} key={barber.id}>{barber.name}</option>)}</select></label></div>
      <label>Bakshishi për berberin ({currency}, opsional)<input name="tipAmount" type="number" min="0" step="0.01" defaultValue="0" /></label><p className="form-hint">Bakshishi regjistrohet veçmas, nuk përfshihet në shitje/DDV/arkë dhe i atribuohet berberit të zgjedhur.</p>
      <label>Referenca e faturës (opsionale)<input name="receiptReference" /></label><p className="form-hint">Ky regjistrim është evidencë e brendshme, jo faturë fiskale.</p>
    </>}
    {type === 'refund' && <><p className="notice-box">Do të kthehet e gjithë shuma <b>{money(refundSale?.amount ?? 0, currency)}</b> në para në dorë dhe do të regjistrohet si dalje nga arka. Rimbursimi nuk e rikthen automatikisht produktin në stok; nëse produkti u kthye fizikisht, regjistroni veçmas rregullimin e stokut.</p><label>Arsyeja e rimbursimit<textarea name="reason" maxLength={500} rows={3} required /></label></>}
    {type === 'expense' && <><div className="form-grid"><label>Shuma ({currency})<input name="amount" type="number" min="0.01" step="0.01" required /></label><label>Mënyra e pagesës<select name="paymentMethod"><option value="Cash">Para në dorë</option><option value="Card">Kartelë</option></select></label></div><label>Kategoria<input name="category" maxLength={80} placeholder="p.sh. furnizime, qira" required /></label><label>Shënime (opsionale)<textarea name="notes" maxLength={500} rows={3} /></label><p className="form-hint">Shpenzimet cash lidhen me arkën e hapur dhe ndikojnë në gjendjen e pritur.</p></>}
    {type === 'register-open' && <><label>Gjendja fillestare cash ({currency})<input name="openingCash" type="number" min="0" step="0.01" defaultValue="0" required /></label><p className="form-hint">Shitjet cash dhe shpenzimet cash do të rakordohen në mbyllje.</p></>}
    {type === 'register-close' && <><label>Gjendja cash e numëruar ({currency})<input name="closingCash" type="number" min="0" step="0.01" required /></label><p className="form-hint">Sistemi do ta krahasojë shumën e numëruar me pritjen e llogaritur.</p></>}
    <div className="modal-actions"><button type="button" className="button button-quiet" onClick={onClose}>Anulo</button><button className="button button-dark" disabled={busy}>{busy ? 'Duke ruajtur…' : type === 'appointment' ? appointment ? 'Ruaj ndryshimet' : 'Krijo rezervimin' : type === 'sale' ? 'Regjistro pagesën' : type === 'refund' ? 'Konfirmo rimbursimin' : type === 'register-open' ? 'Hap arkën' : type === 'register-close' ? 'Mbyll arkën' : 'Ruaj'}</button></div>
  </form></section></div>
}

export default App
