import { useState, type FormEvent } from 'react'
import { api, type Barber } from './api'
import StaffPaymentsPanel from './StaffPaymentsPanel'

export default function CommissionSettingsPage({ barbers, currency }: { barbers: Barber[]; currency: string }) {
  const [message, setMessage] = useState('')
  const [error, setError] = useState('')

  async function save(event: FormEvent<HTMLFormElement>, barber: Barber) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    setError('')
    setMessage('')
    try {
      await api(`/api/barbers/${barber.id}/commission`, {
        method: 'PATCH',
        body: JSON.stringify(Number(form.get('commissionRatePercent'))),
      })
      setMessage(`Komisioni për ${barber.name} u ruajt; zbatohet për shitjet e reja.`)
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Komisioni nuk u ruajt.')
    }
  }

  return <>
    <header className="page-header"><div><p className="eyebrow">EKIPI</p><h1>Komisionet</h1><p>Llogariten mbi bazën neto të shërbimit/paketës pas zbritjes, para DDV-së. Norma fiksohet në shitje.</p></div></header>
    {error && <div className="error-banner" role="alert">{error}</div>}
    {message && <p className="save-confirmation" role="status">{message}</p>}
    <section className="card content-card">
      {barbers.map(barber => <form className="account-row" key={barber.id} onSubmit={event => void save(event, barber)}>
        <div><b>{barber.name}</b><span>Shitjet e ardhshme · komisioni aktual {barber.commissionRatePercent}%</span></div>
        <label>Komisioni (%)<input name="commissionRatePercent" type="number" min="0" max="100" step="0.01" defaultValue={barber.commissionRatePercent} required /></label>
        <button className="button button-quiet">Ruaj normën</button>
      </form>)}
      {!barbers.length && <p className="form-hint">Shtoni berberë para se të konfiguroni komisionet.</p>}
    </section>
    <StaffPaymentsPanel barbers={barbers} currency={currency} />
  </>
}
