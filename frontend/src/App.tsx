import type { ReactNode } from 'react'
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { AuthProvider, useAuth } from './app/auth'
import Layout from './app/Layout'
import LoginPage from './features/auth/LoginPage'
import DashboardPage from './features/dashboard/DashboardPage'
import AlertsPage from './features/alerts/AlertsPage'
import AlertDetailPage from './features/alerts/AlertDetailPage'
import IncidentsPage from './features/incidents/IncidentsPage'
import IncidentDetailPage from './features/incidents/IncidentDetailPage'
import AssetsPage from './features/assets/AssetsPage'
import VulnerabilitiesPage from './features/vulnerabilities/VulnerabilitiesPage'
import ReportsPage from './features/reports/ReportsPage'
import AuditPage from './features/audit/AuditPage'
import AdminPage from './features/admin/AdminPage'
import { Loading } from './components/ui'
import type { Role } from './types'

const queryClient = new QueryClient({
  defaultOptions: { queries: { retry: 1, staleTime: 15000 } },
})

const DETAIL_ROLES: Role[] = ['Administrator', 'SecurityLead', 'SecurityAnalyst', 'Auditor']

function Protected({ children, roles }: { children: ReactNode; roles?: Role[] }) {
  const { user, loading, hasRole } = useAuth()
  if (loading) return <Loading label="Checking session…" />
  if (!user) return <Navigate to="/login" replace />
  if (roles && !hasRole(...roles)) {
    return (
      <div role="alert" className="rounded-lg border border-yellow-500/40 bg-yellow-500/10 p-4 text-sm text-yellow-200">
        Your role ({user.roles.join(', ')}) does not have access to this page.
      </div>
    )
  }
  return <>{children}</>
}

export default function App() {
  return (
    <QueryClientProvider client={queryClient}>
      <AuthProvider>
        <BrowserRouter>
          <Routes>
            <Route path="/login" element={<LoginPage />} />
            <Route
              element={
                <Protected>
                  <Layout />
                </Protected>
              }
            >
              <Route index element={<DashboardPage />} />
              <Route path="alerts" element={<Protected roles={DETAIL_ROLES}><AlertsPage /></Protected>} />
              <Route path="alerts/:id" element={<Protected roles={DETAIL_ROLES}><AlertDetailPage /></Protected>} />
              <Route path="incidents" element={<Protected roles={DETAIL_ROLES}><IncidentsPage /></Protected>} />
              <Route path="incidents/:id" element={<Protected roles={DETAIL_ROLES}><IncidentDetailPage /></Protected>} />
              <Route path="assets" element={<Protected roles={DETAIL_ROLES}><AssetsPage /></Protected>} />
              <Route path="vulnerabilities" element={<Protected roles={DETAIL_ROLES}><VulnerabilitiesPage /></Protected>} />
              <Route path="reports" element={<Protected roles={DETAIL_ROLES}><ReportsPage /></Protected>} />
              <Route
                path="audit"
                element={<Protected roles={['Administrator', 'SecurityLead', 'Auditor']}><AuditPage /></Protected>}
              />
              <Route path="admin" element={<Protected roles={['Administrator']}><AdminPage /></Protected>} />
              <Route path="*" element={<Navigate to="/" replace />} />
            </Route>
          </Routes>
        </BrowserRouter>
      </AuthProvider>
    </QueryClientProvider>
  )
}
