import { useState } from 'react'
import { NavLink, Outlet, useNavigate } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { useAuth } from './auth'
import { api } from '../services/api'
import type { Role } from '../types'

interface NavItem {
  to: string
  label: string
  roles?: Role[]
  end?: boolean
}

const NAV: NavItem[] = [
  { to: '/', label: 'Dashboard', end: true },
  { to: '/alerts', label: 'Alerts', roles: ['Administrator', 'SecurityLead', 'SecurityAnalyst', 'Auditor'] },
  { to: '/incidents', label: 'Incidents', roles: ['Administrator', 'SecurityLead', 'SecurityAnalyst', 'Auditor'] },
  { to: '/assets', label: 'Assets', roles: ['Administrator', 'SecurityLead', 'SecurityAnalyst', 'Auditor'] },
  { to: '/vulnerabilities', label: 'Vulnerabilities', roles: ['Administrator', 'SecurityLead', 'SecurityAnalyst', 'Auditor'] },
  { to: '/reports', label: 'Reports', roles: ['Administrator', 'SecurityLead', 'SecurityAnalyst', 'Auditor'] },
  { to: '/audit', label: 'Audit Trail', roles: ['Administrator', 'SecurityLead', 'Auditor'] },
  { to: '/admin', label: 'Administration', roles: ['Administrator'] },
]

function ApiHealth() {
  const q = useQuery({
    queryKey: ['health'],
    queryFn: () => api.get<unknown>('/health/ready'),
    refetchInterval: 30000,
    retry: false,
  })
  const ok = q.isSuccess
  return (
    <span
      role="status"
      title={ok ? 'API reachable' : 'API unreachable'}
      className={`inline-flex items-center gap-1.5 rounded-full border px-2 py-0.5 text-xs ${
        ok
          ? 'border-emerald-500/40 bg-emerald-500/10 text-emerald-300'
          : 'border-red-500/40 bg-red-500/10 text-red-300'
      }`}
    >
      <span aria-hidden className={`h-2 w-2 rounded-full ${ok ? 'bg-emerald-400' : 'bg-red-400'}`} />
      API {ok ? 'online' : 'offline'}
    </span>
  )
}

export default function Layout() {
  const { user, logout, hasRole } = useAuth()
  const navigate = useNavigate()
  const [menuOpen, setMenuOpen] = useState(false)

  const items = NAV.filter((i) => !i.roles || hasRole(...i.roles))

  async function onLogout() {
    await logout()
    navigate('/login')
  }

  const nav = (
    <nav aria-label="Primary" className="flex flex-col gap-1 p-3">
      {items.map((i) => (
        <NavLink
          key={i.to}
          to={i.to}
          end={i.end}
          onClick={() => setMenuOpen(false)}
          className={({ isActive }) =>
            `rounded-md px-3 py-2 text-sm font-medium ${
              isActive ? 'bg-sky-600/20 text-sky-200' : 'text-soc-muted hover:bg-soc-panel2 hover:text-soc-text'
            }`
          }
        >
          {i.label}
        </NavLink>
      ))}
    </nav>
  )

  return (
    <div className="min-h-screen lg:flex">
      <aside className="hidden w-60 shrink-0 border-r border-soc-border bg-soc-panel lg:block">
        <div className="border-b border-soc-border p-4">
          <p className="text-lg font-bold tracking-wide">DEFENDEX</p>
          <p className="text-xs text-soc-muted">Security Operations Dashboard</p>
        </div>
        {nav}
      </aside>

      <div className="min-w-0 flex-1">
        <header className="flex flex-wrap items-center gap-3 border-b border-soc-border bg-soc-panel px-4 py-3">
          <button
            type="button"
            className="rounded-md border border-soc-border px-2 py-1 text-sm lg:hidden"
            aria-expanded={menuOpen}
            aria-label="Toggle navigation menu"
            onClick={() => setMenuOpen((v) => !v)}
          >
            ☰
          </button>
          <span className="font-bold lg:hidden">DEFENDEX</span>
          <span className="ml-auto flex flex-wrap items-center gap-3">
            <ApiHealth />
            {user && (
              <span className="text-sm">
                <span className="font-medium">{user.displayName}</span>{' '}
                <span className="text-soc-muted">({user.roles.join(', ')})</span>
              </span>
            )}
            <button
              type="button"
              onClick={onLogout}
              className="rounded-md border border-soc-border bg-soc-panel2 px-3 py-1.5 text-sm hover:bg-soc-border"
            >
              Sign out
            </button>
          </span>
        </header>
        {menuOpen && <div className="border-b border-soc-border bg-soc-panel lg:hidden">{nav}</div>}
        <main className="mx-auto max-w-7xl p-4 sm:p-6">
          <Outlet />
        </main>
      </div>
    </div>
  )
}
