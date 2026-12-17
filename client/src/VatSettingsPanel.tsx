import { useEffect, useState, type FormEvent } from 'react'
import { api, type Organization } from './api'

export default function VatSettingsPanel() {
  const [organization, setOrganization] = useState<Organization | null>(null)
  const [error, setError] = useState('')
  const [saved, setSaved] = useState(false)

  useEffect(() => {
    api<Organization>('/api/organization')
      .then(setOrganization)
      .catch(reason => setError(reason instanceof Error ? reason.message : 'Cilësimet e DDV-së nuk u ngarkuan.'))
  }, [])

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!organization) return
    const form = new FormData(event.currentTarget)
    setError('')
    setSaved(false)
    try {
      setOrganization(await api<Organization>('/api/organization', {
        method: 'PUT',
        body: JSON.stringify({
          name: organization.name,
          address: organization.address,
          logoUrl: organization.logoUrl,
          vatRatePercent: Number(form.get('vatRatePercent')),
        }),
      }))
      setSaved(true)
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Norma e DDV-së nuk u ruajt.')
    }
  }

  return <section className="card settings-card">
    <div className="settings-title"><div className="table-icon">%</div><div><h2>DDV / TVSH</h2><p>Shitjet e reja ruajnë ndarjen e bazës dhe tatimit.</p></div></div>
    {error && <div className="error-banner" role="alert">{error}</div>}
    {organization && <form className="settings-form" onSubmit={save}>
      <label>Norma standarde (%)<input name="vatRatePercent" type="number" min="0" max="100" step="0.01" defaultValue={organization.vatRatePercent} required /></label>
      <p className="form-hint">Supozimi: çmimet e regjistruara janë përfundimtare dhe përfshijnë DDV-në. Vendosni 0 nëse nuk e aplikoni. Normat e reduktuara dhe përjashtimet për kategori nuk janë ndarë.</p>
      <button className="button button-dark">Ruaj normën</button>
      {saved && <span className="save-confirmation" role="status">Norma u ruajt.</span>}
    </form>}
  </section>
}
