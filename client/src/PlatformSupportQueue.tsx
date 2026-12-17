import { useEffect, useState } from 'react'
import { api, json, type SupportRequest } from './api'

export default function PlatformSupportQueue({ adminKey }: { adminKey: string }) {
  const [requests, setRequests] = useState<SupportRequest[]>([])
  const [error, setError] = useState('')

  async function load() {
    try {
      setRequests(await api<SupportRequest[]>('/api/platform-admin/support', {
        headers: { 'X-Platform-Admin-Key': adminKey },
      }))
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Kërkesat e mbështetjes nuk u ngarkuan.')
    }
  }

  useEffect(() => { void load() }, [adminKey])

  async function save(request: SupportRequest, form: HTMLFormElement) {
    const values = new FormData(form)
    setError('')
    try {
      await api(`/api/platform-admin/support/${request.id}`, {
        ...json({ status: values.get('status'), response: values.get('response') || null }),
        method: 'PUT',
        headers: { 'X-Platform-Admin-Key': adminKey },
      })
      await load()
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Përgjigjja nuk u ruajt.')
    }
  }

  return <section className="card content-card">
    <header className="page-header"><div><p className="eyebrow">MBËSHTETJA</p><h2>Kërkesat teknike</h2></div></header>
    {error && <div className="error-banner" role="alert">{error}</div>}
    {requests.map(request => <form className="account-row" key={request.id} onSubmit={event => {
      event.preventDefault()
      void save(request, event.currentTarget)
    }}>
      <div>
        <b>{request.subject}</b>
        <span>{request.organizationName} · {request.submittedByEmail} · {new Date(request.createdAtUtc).toLocaleString('sq-XK')}</span>
        <p>{request.description}</p>
      </div>
      <label>Statusi<select name="status" defaultValue={request.status}>
        <option value="Open">E hapur</option><option value="InProgress">Në proces</option><option value="Resolved">E zgjidhur</option>
      </select></label>
      <label>Përgjigjja<textarea name="response" rows={3} maxLength={2000} defaultValue={request.response ?? ''} /></label>
      <button className="button button-quiet">Ruaj përgjigjen</button>
    </form>)}
    {!requests.length && !error && <p className="form-hint">Nuk ka kërkesa për mbështetje.</p>}
  </section>
}
