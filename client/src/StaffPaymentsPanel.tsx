import { useEffect, useState, type FormEvent } from 'react'
import { api, type Barber } from './api'

type StaffPayment = {
  id: string
  barberId: string
  barberName: string
  amount: number
  paymentMethod: 'Cash' | 'Card'
  notes: string | null
  createdAtUtc: string
}

export default function StaffPaymentsPanel({ barbers, currency }: { barbers: Barber[]; currency: string }) {
  const [payments, setPayments] = useState<StaffPayment[]>([])
  const [error, setError] = useState('')

  async function load() {
    try {
      setPayments(await api<StaffPayment[]>('/api/staff-payments'))
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Pagesat për stafin nuk u ngarkuan.')
    }
  }

  useEffect(() => { void load() }, [])

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const formElement = event.currentTarget
    const form = new FormData(formElement)
    setError('')
    try {
      await api('/api/staff-payments', {
        method: 'POST',
        body: JSON.stringify({
          barberId: form.get('barberId'),
          amount: Number(form.get('amount')),
          paymentMethod: form.get('paymentMethod'),
          notes: form.get('notes') || null,
        }),
      })
      formElement.reset()
      await load()
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Pagesa nuk u regjistrua.')
    }
  }

  return <section className="card content-card">
    <div className="section-title"><div><h2>Pagesat ndaj stafit</h2><p>Pagesat cash regjistrohen edhe si dalje nga arka.</p></div></div>
    {error && <div className="error-banner" role="alert">{error}</div>}
    <form className="settings-form" onSubmit={submit}>
      <label>Berberi<select name="barberId" required defaultValue=""><option value="" disabled>Zgjidh berberin</option>{barbers.map(barber => <option value={barber.id} key={barber.id}>{barber.name}</option>)}</select></label>
      <div className="form-grid"><label>Shuma ({currency})<input name="amount" type="number" min="0.01" step="0.01" required /></label><label>Mënyra<select name="paymentMethod"><option value="Cash">Para në dorë</option><option value="Card">Kartelë</option></select></label></div>
      <label>Shënime<input name="notes" maxLength={500} placeholder="p.sh. pagesë komisioni / paradhënie" /></label>
      <button className="button button-dark">Regjistro pagesën</button>
    </form>
    {payments.map(payment => <div className="account-row" key={payment.id}>
      <div><b>{payment.barberName} · {payment.amount.toFixed(2)} {currency}</b><span>{new Date(payment.createdAtUtc).toLocaleString('sq-XK')} · {payment.paymentMethod === 'Cash' ? 'Para në dorë' : 'Kartelë'}{payment.notes ? ` · ${payment.notes}` : ''}</span></div>
    </div>)}
  </section>
}
