import { useState, type FormEvent } from 'react'
import { Navigate, useLocation } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'

export function LoginPage() {
  const { user, login } = useAuth()
  const location = useLocation()
  //po zalogowaniu wraca tam, skąd RequireAuth przekierował
  const from = (location.state as { from?: string } | null)?.from ?? '/players'

  const [userName, setUserName] = useState('')
  const [password, setPassword] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)

  if (user) return <Navigate to={from} replace />

  async function submit(e: FormEvent) {
    e.preventDefault()
    setBusy(true)
    setError(null)
    try {
      await login(userName, password)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Nie udało się zalogować')
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="auth-page">
      <form className="card auth-card" onSubmit={submit}>
        <div className="auth-brand">ScoutApp</div>
        <h1>Logowanie</h1>

        {error && <div className="state error">{error}</div>}

        <label className="field">
          <span className="field-label">Login</span>
          <input value={userName} onChange={(e) => setUserName(e.target.value)} autoCapitalize="none" spellCheck={false}
            autoComplete="username" autoFocus required />
        </label>
        <label className="field">
          <span className="field-label">Hasło</span>
          <input type="password" value={password} onChange={(e) => setPassword(e.target.value)}
            autoComplete="current-password" required />
        </label>

        <button type="submit" className="btn primary auth-submit" disabled={busy}>
          {busy ? 'Logowanie…' : 'Zaloguj się'}
        </button>
      </form>
    </div>
  )
}