import { useEffect, useState, type FormEvent } from 'react'
import { api, type SupportRequest } from './api'

export default function SupportRequestsPanel() {
  const [requests, setRequests] = useState<SupportRequest[]>([])
  const [error, setError] = useState('')

  async function load() {
    try {
      setRequests(await api<SupportRequest[]>('/api/support/requests'))
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Kërkesat për mbështetje nuk u ngarkuan.')
    }
  }

  useEffect(() => { void load() }, [])

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const formElement = event.currentTarget
    const form = new FormData(formElement)
    setError('')
    try {
      await api('/api/support/requests', {
        method: 'POST',
        body: JSON.stringify({ subject: form.get('subject'), description: form.get('description') }),
      })
      formElement.reset()
      await load()
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Kërkesa për mbështetje nuk u dërgua.')
    }
  }

  return <section className="business-hours-form">
    <div><h3>Kërkesat për mbështetje</h3><p>Dërgoni kërkesën tuaj te administratori dhe ndiqni statusin ose përgjigjen.</p></div>
    {error && <div className="error-banner" role="alert">{error}</div>}
    <form className="settings-form" onSubmit={submit}>
      <label>Tema<input name="subject" maxLength={120} required /></label>
      <label>Përshkrimi<textarea name="description" maxLength={2000} rows={4} required /></label>
      <button className="button button-dark">Dërgo kërkesën</button>
    </form>
    {requests.map(request => <div className="audit-log-row" key={request.id}>
      <b>{request.subject}</b>
      <span>{request.status === 'Open' ? 'E hapur' : request.status === 'InProgress' ? 'Në proces' : 'E zgjidhur'}</span>
      <p>{request.description}</p>
      {request.response && <p>Përgjigjja: {request.response}</p>}
      <small>{new Date(request.updatedAtUtc).toLocaleString('sq-XK')}</small>
    </div>)}
  </section>
}
