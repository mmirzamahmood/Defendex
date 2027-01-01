import { useState } from 'react'
import type { FormEvent } from 'react'
import { Navigate, useNavigate } from 'react-router-dom'
import { useAuth } from '../../app/auth'
import { ApiError } from '../../services/api'
import { btnCls, inputCls, labelCls } from '../../components/ui'

/** Synthetic demo accounts seeded by the backend in demo mode only. */
export const DEMO_ACCOUNTS = [
  { label: 'Administrator', email: 'admin@defendex.local', password: 'Admin!234' },
  { label: 'Security Lead', email: 'lead@defendex.local', password: 'Lead!2345' },
  { label: 'Security Analyst', email: 'analyst@defendex.local', password: 'Analyst!234' },
  { label: 'Auditor', email: 'auditor@defendex.local', password: 'Auditor!234' },
  { label: 'Management Viewer', email: 'viewer@defendex.local', password: 'Viewer!234' },
]

export default function LoginPage() {
  const { user, login } = useAuth()
  const navigate = useNavigate()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  if (user) return <Navigate to="/" replace />

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    setError(null)
    setBusy(true)
    try {
      await login(email.trim(), password)
      navigate('/')
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Sign-in failed. Please try again.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <main className="flex min-h-screen items-center justify-center p-4">
      <div className="w-full max-w-md rounded-xl border border-soc-border bg-soc-panel p-6 shadow-lg">
        <h1 className="text-2xl font-bold tracking-wide">DEFENDEX</h1>
        <p className="mt-1 text-sm text-soc-muted">
          Defensive cybersecurity monitoring &amp; security operations dashboard.
        </p>

        <form onSubmit={onSubmit} className="mt-6 space-y-4">
          <div>
            <label htmlFor="email" className={labelCls}>Email</label>
            <input
              id="email" type="email" required autoComplete="username"
              className={inputCls} value={email}
              onChange={(e) => setEmail(e.target.value)}
              placeholder="analyst@defendex.local"
            />
          </div>
          <div>
            <label htmlFor="password" className={labelCls}>Password</label>
            <input
              id="password" type="password" required autoComplete="current-password"
              className={inputCls} value={password}
              onChange={(e) => setPassword(e.target.value)}
            />
          </div>
          {error && (
            <p role="alert" className="rounded-md border border-red-500/40 bg-red-500/10 p-3 text-sm text-red-200">
              {error}
            </p>
          )}
          <button type="submit" className={`${btnCls} w-full`} disabled={busy}>
            {busy ? 'Signing in…' : 'Sign in'}
          </button>
        </form>

        <div className="mt-6 border-t border-soc-border pt-4">
          <h2 className="text-xs font-semibold uppercase tracking-wide text-soc-muted">
            Demo accounts (synthetic data only)
          </h2>
          <p className="mt-1 text-xs text-soc-muted">Click an account to fill the form.</p>
          <ul className="mt-2 space-y-1">
            {DEMO_ACCOUNTS.map((a) => (
              <li key={a.email}>
                <button
                  type="button"
                  className="w-full rounded-md border border-soc-border bg-soc-panel2 px-3 py-2 text-left text-sm hover:bg-soc-border"
                  onClick={() => { setEmail(a.email); setPassword(a.password); setError(null) }}
                >
                  <span className="font-medium">{a.label}</span>{' '}
                  <span className="text-soc-muted">{a.email}</span>
                </button>
              </li>
            ))}
          </ul>
        </div>
      </div>
    </main>
  )
}
