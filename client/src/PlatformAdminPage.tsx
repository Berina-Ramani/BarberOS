import { useState, type FormEvent } from 'react'
import { api, json, type PlatformOrganization } from './api'
import PlatformSupportQueue from './PlatformSupportQueue'
import { Building2, Scissors, Users } from 'lucide-react'

export default function PlatformAdminPage() {
  const [key, setKey] = useState('')
  const [organizations, setOrganizations] = useState<PlatformOrganization[]>([])
  const [verifiedKey, setVerifiedKey] = useState('')
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const [busy, setBusy] = useState(false)

  async function load(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setBusy(true)
    setError('')
    try {
      const result = await api<PlatformOrganization[]>('/api/platform-admin/organizations', {
        headers: { 'X-Platform-Admin-Key': key },
      })
      setOrganizations(result)
      setVerifiedKey(key)
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Paneli nuk u hap.')
    } finally { setBusy(false) }
  }

  async function update(event: FormEvent<HTMLFormElement>, organization: PlatformOrganization) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    setBusy(true)
    setError('')
    try {
      await api(`/api/platform-admin/organizations/${organization.id}`, {
        ...json({
          isActive: form.get('isActive') === 'on',
          accessUntilUtc: form.get('accessUntilUtc')
            ? new Date(String(form.get('accessUntilUtc'))).toISOString()
            : null,
        }),
        method: 'PUT',
        headers: { 'X-Platform-Admin-Key': key },
      })
      setOrganizations(await api<PlatformOrganization[]>('/api/platform-admin/organizations', {
        headers: { 'X-Platform-Admin-Key': key },
      }))
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Ndryshimi nuk u ruajt.')
    } finally { setBusy(false) }
  }

  async function resetOwnerPassword(event: FormEvent<HTMLFormElement>, organization: PlatformOrganization) {
    event.preventDefault()
    const formElement = event.currentTarget
    const form = new FormData(formElement)
    setBusy(true)
    setError('')
    setNotice('')
    if (form.get('newPassword') !== form.get('confirmPassword')) {
      setError('Fjalëkalimet nuk përputhen.')
      setBusy(false)
      return
    }
    try {
      await api(`/api/platform-admin/organizations/${organization.id}/owner-password`, {
        ...json({ newPassword: form.get('newPassword') }),
        method: 'PUT',
        headers: { 'X-Platform-Admin-Key': verifiedKey },
      })
      formElement.reset()
      setNotice(`Fjalëkalimi i pronarit për ${organization.name} u rivendos. Jepjani privatisht; sesionet e tij të mëparshme u mbyllën.`)
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Fjalëkalimi i pronarit nuk u rivendos.')
    } finally { setBusy(false) }
  }

  return <>
    <header className="page-header"><div><p className="eyebrow">AMBERTECH · MENAXHIMI I PLATFORMËS</p><h1>Administrimi i organizatave</h1><p>Kontrolloni numrin e berberëve dhe llogarive, aktivizoni qasjen ose caktoni datën e skadimit. Qarkullimi i berberhaneve shihet vetëm nga organizata përkatëse; pagesat për BarberOS regjistrohen manualisht jashtë panelit.</p></div></header>
    <section className="card content-card">
      <form className="settings-form" onSubmit={load}>
        <label>Çelësi administrativ lokal<input type="password" value={key} onChange={event => setKey(event.target.value)} autoComplete="off" required /></label>
        <button className="button button-dark" disabled={busy}>{busy ? 'Duke verifikuar…' : 'Hap panelin'}</button>
      </form>
      {error && <div className="error-banner" role="alert">{error}</div>}
      {notice && <div className="success-banner" role="status">{notice}</div>}
      {verifiedKey && <div className="metric-grid platform-metrics">
        <div className="metric-card card"><div className="metric-top">Berberhane aktive <span className="metric-icon"><Building2 size={16} /></span></div><strong>{organizations.filter(item => item.isActive).length}</strong><small>nga {organizations.length} organizata</small></div>
        <div className="metric-card card"><div className="metric-top">Berberë të regjistruar <span className="metric-icon"><Scissors size={16} /></span></div><strong>{organizations.reduce((total, item) => total + item.barberCount, 0)}</strong><small>të gjitha organizatat</small></div>
        <div className="metric-card card"><div className="metric-top">Llogari përdoruesish <span className="metric-icon"><Users size={16} /></span></div><strong>{organizations.reduce((total, item) => total + item.userCount, 0)}</strong><small>pronarë, menaxherë dhe berberë</small></div>
      </div>}
      {organizations.map(organization => <div className="platform-organization" key={organization.id}>
        <form className="account-row" onSubmit={event => void update(event, organization)}>
          <div><b>{organization.name}</b><span>{organization.ownerEmail} · {organization.country} · {organization.currency} · {organization.barberCount} berberë · {organization.userCount} përdorues</span></div>
          <label className="checkbox-label"><input type="checkbox" name="isActive" defaultChecked={organization.isActive} /> Aktive</label>
          <label>Qasje deri më<input type="datetime-local" name="accessUntilUtc" defaultValue={organization.accessUntilUtc ? new Date(new Date(organization.accessUntilUtc).getTime() - new Date(organization.accessUntilUtc).getTimezoneOffset() * 60_000).toISOString().slice(0, 16) : ''} /></label>
          <button className="button button-quiet" disabled={busy}>Ruaj</button>
        </form>
        <form className="password-reset-form platform-password-reset" onSubmit={event => void resetOwnerPassword(event, organization)}>
          <span>Rivendos qasjen e pronarit · {organization.ownerEmail}</span>
          <label>Fjalëkalim i ri<input name="newPassword" type="password" minLength={10} autoComplete="new-password" required /></label>
          <label>Konfirmo fjalëkalimin<input name="confirmPassword" type="password" minLength={10} autoComplete="new-password" required /></label>
          <button className="button button-quiet" disabled={busy}>Rivendos fjalëkalimin</button>
        </form>
      </div>)}
      {!organizations.length && <p className="form-hint">Verifikoni çelësin administrativ për të parë organizatat.</p>}
    </section>
    {verifiedKey && <PlatformSupportQueue adminKey={verifiedKey} />}
  </>
}
