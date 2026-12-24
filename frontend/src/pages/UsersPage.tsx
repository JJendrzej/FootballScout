import { useEffect, useState, type FormEvent, type ReactNode } from 'react'
import { api, ApiError } from '../api'
import { useAuth } from '../auth/AuthContext'
import { ErrorBox, Loading } from '../components/Common'
import { formatDate } from '../format'
import type { Role, User, UserCreate } from '../types'

const EMPTY: UserCreate = { displayName: '', userName: '', password: '' }
const ROLE_LABELS: Record<Role, string> = { Admin: 'Administrator', Scout: 'Skaut' }

/**zarządzanie kontami przez admina*/
export function UsersPage() {
  const { user: me } = useAuth()
  const [users, setUsers] = useState<User[] | null>(null)
  const [error, setError] = useState<string | null>(null)

  const [form, setForm] = useState<UserCreate>(EMPTY)
  const [saving, setSaving] = useState(false)
  const [formError, setFormError] = useState<string | null>(null)
  const [fieldErrors, setFieldErrors] = useState<Record<string, string[]>>({})
  const [message, setMessage] = useState<string | null>(null)

  const [passwordFor, setPasswordFor] = useState<number | null>(null)

  useEffect(() => {
    api.users().then(setUsers).catch((e: Error) => setError(e.message))
  }, [])

  async function toggleBlocked(u: User) {
    const blocked = !u.isBlocked
    if (blocked && !confirm(`Zablokować konto ${u.userName}? Skaut nie będzie mógł się zalogować.`)) return
    try {
      await api.setUserBlocked(u.id, blocked)
      setUsers((list) => list?.map((x) => (x.id === u.id ? { ...x, isBlocked: blocked } : x)) ?? null)
      setMessage(`${blocked ? 'Zablokowano' : 'Odblokowano'} konto ${u.userName}.`)
    } catch (err) {
      setMessage(err instanceof Error ? err.message : 'Nie udało się zmienić blokady')
    }
  }

  //błędy pól przychodzą jako "userName" lub "UserName", sprawdzam oba
  const errorFor = (field: string) =>
    (fieldErrors[field] ?? fieldErrors[field[0].toUpperCase() + field.slice(1)] ?? []).join(' ')

  async function create(e: FormEvent) {
    e.preventDefault()
    setSaving(true)
    setFormError(null)
    setFieldErrors({})
    setMessage(null)
    try {
      const created = await api.createUser(form)
      setUsers((list) => [...(list ?? []), created].sort((a, b) => a.displayName.localeCompare(b.displayName, 'pl')))
      setForm(EMPTY)
      setMessage(`Dodano konto ${created.userName}. Przekaż skautowi hasło startowe.`)
    } catch (err) {
      if (err instanceof ApiError) {
        setFormError(err.message)
        setFieldErrors(err.fieldErrors)
      } else setFormError('Nie udało się dodać konta')
    } finally {
      setSaving(false)
    }
  }

  if (error) return <ErrorBox message={error} />
  if (!users) return <Loading />

  return (
    <div className="users-page">
      <div className="page-head">
        <div>
          <h1>Użytkownicy</h1>
          <p className="muted">Konta skautów. Dane w aplikacji są wspólne dla wszystkich kont.</p>
        </div>
      </div>

      {message && <div className="info">{message}</div>}

      <div className="users-layout">
        <div className="card table-wrap">
          <table className="users">
            <thead>
              <tr><th>Nazwa</th><th>Login</th><th>Rola</th><th>Status</th><th>Utworzono</th><th></th></tr>
            </thead>
            <tbody>
              {users.map((u) => (
                <tr key={u.id} className={u.isBlocked ? 'blocked' : ''}>
                  <td>{u.displayName}</td>
                  <td>{u.userName}</td>
                  <td>{u.roles.map((r) => ROLE_LABELS[r] ?? r).join(', ')}</td>
                  <td>{u.isBlocked ? <span className="status-blocked">Zablokowane</span> : 'Aktywne'}</td>
                  <td>{formatDate(u.createdAt)}</td>
                  <td className="actions">
                    {passwordFor === u.id
                      ? <SetPasswordForm user={u} onDone={(text) => { setPasswordFor(null); if (text) setMessage(text) }} />
                      : <>
                          <button type="button" className="btn ghost small" onClick={() => setPasswordFor(u.id)}>Ustaw hasło</button>
                          {u.id !== me?.id && (
                            <button type="button" className={`btn ghost small ${u.isBlocked ? '' : 'danger'}`}
                              onClick={() => toggleBlocked(u)}>{u.isBlocked ? 'Odblokuj' : 'Zablokuj'}</button>
                          )}
                        </>}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        <form className="card users-form" onSubmit={create}>
          <h2>Dodaj konto</h2>
          {formError && Object.keys(fieldErrors).length === 0 && <div className="state error">{formError}</div>}
          <Field label="Nazwa wyświetlana" error={errorFor('displayName')}>
            <input value={form.displayName} onChange={(e) => setForm({ ...form, displayName: e.target.value })} required />
          </Field>
          <Field label="Login" error={errorFor('userName')}>
            <input value={form.userName} onChange={(e) => setForm({ ...form, userName: e.target.value })}
              autoCapitalize="none" spellCheck={false} placeholder="np. pkowalski" required />
          </Field>
          <Field label="Hasło startowe" error={errorFor('password')}>
            <input type="text" value={form.password} onChange={(e) => setForm({ ...form, password: e.target.value })}
              autoComplete="off" placeholder="np. Skaut2026!" required />
          </Field>
          <button type="submit" className="btn primary" disabled={saving}>{saving ? 'Dodaję…' : 'Dodaj konto'}</button>
          <p className="sub users-hint">Hasło: min. 8 znaków, w tym wielka litera, cyfra i znak specjalny. Login: litery bez polskich znaków, cyfry oraz . _ -</p>
        </form>
      </div>
    </div>
  )
}

function SetPasswordForm({ user, onDone }: { user: User; onDone: (message: string | null) => void }) {
  const [password, setPassword] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)

  async function submit(e: FormEvent) {
    e.preventDefault()
    setBusy(true)
    setError(null)
    try {
      await api.setUserPassword(user.id, password)
      onDone(`Ustawiono nowe hasło dla ${user.userName}.`)
    } catch (err) {
      const fields = err instanceof ApiError ? Object.values(err.fieldErrors).flat() : []
      setError(fields.length ? fields.join(' ') : err instanceof Error ? err.message : 'Nie udało się zmienić hasła')
      setBusy(false)
    }
  }

  return (
    <form className="inline-password" onSubmit={submit}>
      <input type="text" placeholder="Nowe hasło" value={password} onChange={(e) => setPassword(e.target.value)}
        autoComplete="off" autoFocus required />
      <button type="submit" className="btn primary small" disabled={busy}>Zapisz</button>
      <button type="button" className="btn ghost small" onClick={() => onDone(null)}>Anuluj</button>
      {error && <span className="field-error">{error}</span>}
    </form>
  )
}

function Field({ label, error, hint, children }: { label: string; error?: string; hint?: string; children: ReactNode }) {
  return (
    <label className={`field ${error ? 'has-error' : ''}`}>
      <span className="field-label">{label}</span>
      {children}
      {hint && !error && <span className="field-hint">{hint}</span>}
      {error && <span className="field-error">{error}</span>}
    </label>
  )
}