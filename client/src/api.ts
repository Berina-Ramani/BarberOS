export type User = {
  id: string
  name: string
  email: string
  role: 'Owner' | 'Manager' | 'Barber'
  organizationName: string
  currency: string
  organizationId: string
  isPlatformAdmin: boolean
}
export type PlatformOrganization = {
  id: string
  name: string
  ownerEmail: string
  country: string
  currency: string
  isActive: boolean
  accessUntilUtc: string | null
  createdAtUtc: string
  barberCount: number
  userCount: number
}
export type SupportRequest = {
  id: string
  organizationId: string
  organizationName: string
  submittedByEmail: string
  subject: string
  description: string
  status: 'Open' | 'InProgress' | 'Resolved'
  response: string | null
  createdAtUtc: string
  updatedAtUtc: string
}

export type Service = {
  id: string
  name: string
  durationMinutes: number
  price: number
  isActive: boolean
  barberPrices: { barberId: string; barberName: string; price: number }[]
}
export type ServicePackage = { id: string; name: string; price: number; isActive: boolean; serviceNames: string[] }
export type Promotion = {
  id: string
  serviceId: string
  serviceName: string
  name: string
  discountType: 'Percent' | 'Amount'
  discountValue: number
  startsAtUtc: string
  endsAtUtc: string
  isActive: boolean
}

export type Barber = { id: string; name: string; email?: string | null; specialties?: string | null; commissionRatePercent: number; isActive: boolean }
export type BarberWorkingHour = { dayOfWeek: number; isClosed: boolean; opensAt: string; closesAt: string }
export type BarberTimeOff = { id: string; startsAtUtc: string; endsAtUtc: string; reason?: string | null }
export type StaffAccount = { id: string; name: string; email: string; role: string; isActive: boolean }
export type Product = { id: string; name: string; sku?: string | null; price: number; stockQuantity: number; lowStockThreshold: number; isActive: boolean }
export type StockMovement = { id: string; productName: string; quantityDelta: number; reason: string; createdAtUtc: string }
export type Supplier = { id: string; name: string; contactName?: string | null; phone?: string | null; email?: string | null; isActive: boolean }
export type ProductPurchase = { id: string; supplierName: string; productName: string; quantity: number; unitCost: number; purchasedAtUtc: string }
export type Organization = { name: string; companyName: string; address: string | null; logoUrl: string | null; currency: string; country: string; vatRatePercent: number }
export type OrganizationBranch = { id: string; name: string; address: string | null; country: string; currency: string }
export type AdminAuditLog = {
  id: string
  actorUserId: string
  action: 'Created' | 'Updated' | 'Deleted'
  entityType: string
  entityId: string
  occurredAtUtc: string
}
export type BusinessHour = { dayOfWeek: number; isClosed: boolean; opensAt: string; closesAt: string }
export type PublicBookingCatalog = {
  organizationName: string
  currency: string
  businessHours: BusinessHour[]
  services: {
    id: string
    name: string
    durationMinutes: number
    price: number
    barberPrices: { barberId: string; barberName: string; price: number }[]
    promotionName: string | null
    promotionDiscountType: 'Percent' | 'Amount' | null
    promotionDiscount: number | null
  }[]
  barbers: Pick<Barber, 'id' | 'name' | 'specialties'>[]
}
export type PublicBookingSlot = { startsAtUtc: string; localTime: string }
export type Customer = {
  id: string
  name: string
  phone: string
  email?: string | null
  marketingConsent: boolean
  notes?: string | null
  favoriteBarberId?: string | null
  createdAtUtc: string
}
export type Appointment = {
  id: string
  customerId: string
  serviceId: string
  barberId: string
  customerName: string
  customerPhone: string
  serviceName: string
  barberName: string
  startsAtUtc: string
  endsAtUtc: string
  status: string
}
export type AppointmentWaitlistEntry = {
  id: string
  customerId: string
  serviceId: string
  barberId: string | null
  customerName: string
  customerPhone: string
  serviceName: string
  barberName: string | null
  createdAtUtc: string
}
export type Sale = {
  id: string
  amount: number
  vatRatePercent: number
  vatAmount: number
  netAmount: number
  commissionRatePercent: number
  commissionAmount: number
  tipAmount: number
  tipBarberId?: string | null
  paymentMethod: string
  cashAmount: number
  cardAmount: number
  serviceId?: string | null
  productId?: string | null
  packageId?: string | null
  promotionId?: string | null
  discountAmount: number
  cashRegisterSessionId?: string | null
  quantity: number
  isRefunded: boolean
  refundedAtUtc?: string | null
  receiptReference?: string | null
  createdAtUtc: string
}
export type Expense = {
  id: string
  amount: number
  paymentMethod: string
  category: string
  notes?: string | null
  createdAtUtc: string
}
export type CashRegister = {
  id: string | null
  isOpen: boolean
  openedAtUtc: string | null
  openingCash: number | null
  cashSales: number
  cashExpenses: number
  expectedCash: number | null
  closedAtUtc: string | null
  closingCash: number | null
  difference: number | null
}
export type Dashboard = {
  todayRevenue: number
  todayAppointments: number
  activeServices: number
  activeBarbers: number
  weeklyRevenue: { date: string; amount: number }[]
  upcomingAppointments: Appointment[]
}

export type RevenueReport = {
  from: string
  to: string
  total: number
  dailyRevenue: { date: string; amount: number }[]
  paymentMethods: { paymentMethod: string; amount: number }[]
  previousPeriodTotal: number
  serviceRevenue: { serviceName: string; amount: number; salesCount: number }[]
  barberPerformance: { barberName: string; revenue: number; completedAppointments: number; commissionAmount: number; tipAmount: number }[]
  topProducts: { productName: string; quantitySold: number; revenue: number }[]
  recordedExpenses: number
  refunds: number
  inventoryPurchases: number
  estimatedProfit: number
}

export async function api<T>(path: string, init?: RequestInit): Promise<T> {
  const method = (init?.method ?? 'GET').toUpperCase()
  let csrfToken: string | null = null
  if (method !== 'GET') {
    const tokenResponse = await fetch('/api/auth/csrf', { credentials: 'include' })
    if (!tokenResponse.ok) throw new Error('Nuk mund të sigurohej token-i i kërkesës.')
    const tokenBody = await tokenResponse.json() as { token: string }
    csrfToken = tokenBody.token
  }
  const response = await fetch(path, {
    ...init,
    credentials: 'include',
    headers: {
      ...(init?.body ? { 'Content-Type': 'application/json' } : {}),
      ...(method !== 'GET' ? { 'X-CSRF-TOKEN': csrfToken ?? '' } : {}),
      ...init?.headers,
    },
  })
  if (!response.ok) {
    const body = await response.json().catch(() => null) as { message?: string } | null
    throw new Error(body?.message ?? `Gabim gjatë kërkesës (${response.status}).`)
  }
  if (response.status === 204) return undefined as T
  return response.json() as Promise<T>
}

export const json = (body: unknown): RequestInit => ({
  method: 'POST',
  body: JSON.stringify(body),
})
