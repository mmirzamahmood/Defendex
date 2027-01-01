import { Link } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import {
  Bar, BarChart, CartesianGrid, Cell, Line, LineChart,
  ResponsiveContainer, Tooltip, XAxis, YAxis,
} from 'recharts'
import { api } from '../../services/api'
import type { AlertTrendPoint, DashboardSummary } from '../../types'
import { Card, EmptyState, ErrorState, Loading, PageHeader, SeverityBadge, StatusBadge } from '../../components/ui'
import { formatDateTime, isStale, timeAgo } from '../../hooks/format'
import { useAuth } from '../../app/auth'

const PRIORITY_COLORS: Record<string, string> = {
  Critical: '#f87171', High: '#fb923c', Medium: '#facc15',
  Low: '#38bdf8', Informational: '#94a3b8', Unclassified: '#c084fc',
}

function Metric({ label, value, hint }: { label: string; value: number; hint?: string }) {
  return (
    <div className="rounded-xl border border-soc-border bg-soc-panel p-4">
      <p className="text-xs font-medium uppercase tracking-wide text-soc-muted">{label}</p>
      <p className="mt-1 text-3xl font-bold">{value}</p>
      {hint && <p className="mt-1 text-xs text-soc-muted">{hint}</p>}
    </div>
  )
}

export default function DashboardPage() {
  const { hasRole } = useAuth()
  const canSeeDetail = hasRole('Administrator', 'SecurityLead', 'SecurityAnalyst', 'Auditor')

  const summary = useQuery({
    queryKey: ['dashboard', 'summary'],
    queryFn: () => api.get<DashboardSummary>('/api/v1/dashboard/summary'),
    refetchInterval: 60000,
  })
  const trends = useQuery({
    queryKey: ['dashboard', 'trends'],
    queryFn: () => api.get<AlertTrendPoint[]>('/api/v1/dashboard/alert-trends?days=14'),
  })

  if (summary.isPending) return <Loading label="Loading dashboard…" />
  if (summary.isError) {
    return (
      <>
        <PageHeader title="Security Overview" />
        <ErrorState message={summary.error.message} onRetry={() => summary.refetch()} />
      </>
    )
  }

  const s = summary.data
  const stale = isStale(s.lastSyncUtc) || s.integrationHealth === 'Unavailable'

  return (
    <>
      <PageHeader
        title="Security Overview"
        subtitle={`Integration: ${s.integrationHealth} · Last sync ${formatDateTime(s.lastSyncUtc)} (${timeAgo(s.lastSyncUtc)})`}
      />

      {stale && (
        <p role="alert" className="mb-4 rounded-lg border border-yellow-500/40 bg-yellow-500/10 p-3 text-sm text-yellow-200">
          Telemetry may be stale or the integration is unavailable — figures below reflect the
          last successful sync ({formatDateTime(s.lastSyncUtc)}), not necessarily the current state.
        </p>
      )}

      <div className="grid grid-cols-2 gap-3 md:grid-cols-4">
        <Metric label="Alerts (24h)" value={s.alertsLast24h} />
        <Metric label="Critical open" value={s.criticalOpen} />
        <Metric label="High open" value={s.highOpen} />
        <Metric label="Open incidents" value={s.openIncidents} />
        <Metric label="Affected assets" value={s.affectedAssets} hint={`of ${s.totalAssets} monitored`} />
        <Metric label="Healthy assets" value={s.healthyAssets} />
        <Metric label="Stale assets" value={s.staleAssets} />
        <div className="rounded-xl border border-soc-border bg-soc-panel p-4">
          <p className="text-xs font-medium uppercase tracking-wide text-soc-muted">Integration health</p>
          <p className="mt-2"><StatusBadge value={s.integrationHealth} /></p>
          <p className="mt-1 text-xs text-soc-muted">Last sync {timeAgo(s.lastSyncUtc)}</p>
        </div>
      </div>

      <div className="mt-4 grid gap-4 lg:grid-cols-2">
        <Card title="Alerts by priority">
          {s.severityDistribution.length === 0 ? (
            <EmptyState message="No alerts recorded yet." />
          ) : (
            <>
              <div aria-hidden>
                <ResponsiveContainer width="100%" height={220}>
                  <BarChart data={s.severityDistribution}>
                    <CartesianGrid stroke="#243354" />
                    <XAxis dataKey="priority" tick={{ fill: '#93a4c3', fontSize: 12 }} />
                    <YAxis allowDecimals={false} tick={{ fill: '#93a4c3', fontSize: 12 }} />
                    <Tooltip contentStyle={{ background: '#111a2e', border: '1px solid #243354' }} />
                    <Bar dataKey="count" name="Alerts">
                      {s.severityDistribution.map((d) => (
                        <Cell key={d.priority} fill={PRIORITY_COLORS[d.priority] ?? '#94a3b8'} />
                      ))}
                    </Bar>
                  </BarChart>
                </ResponsiveContainer>
              </div>
              <table className="mt-2 w-full text-sm">
                <caption className="sr-only">Alert counts by priority</caption>
                <tbody>
                  {s.severityDistribution.map((d) => (
                    <tr key={d.priority} className="border-t border-soc-border">
                      <td className="py-1"><SeverityBadge value={d.priority} /></td>
                      <td className="py-1 text-right font-medium">{d.count}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </>
          )}
        </Card>

        <Card title="Alert trend (14 days)">
          {trends.isPending ? (
            <Loading />
          ) : trends.isError ? (
            <ErrorState message={trends.error.message} onRetry={() => trends.refetch()} />
          ) : trends.data.length === 0 ? (
            <EmptyState message="No trend data yet." />
          ) : (
            <>
              <div aria-hidden>
                <ResponsiveContainer width="100%" height={220}>
                  <LineChart data={trends.data}>
                    <CartesianGrid stroke="#243354" />
                    <XAxis dataKey="date" tick={{ fill: '#93a4c3', fontSize: 11 }} />
                    <YAxis allowDecimals={false} tick={{ fill: '#93a4c3', fontSize: 12 }} />
                    <Tooltip contentStyle={{ background: '#111a2e', border: '1px solid #243354' }} />
                    <Line type="monotone" dataKey="total" name="Total" stroke="#38bdf8" dot={false} />
                    <Line type="monotone" dataKey="critical" name="Critical" stroke="#f87171" dot={false} />
                    <Line type="monotone" dataKey="high" name="High" stroke="#fb923c" dot={false} />
                  </LineChart>
                </ResponsiveContainer>
              </div>
              <div className="max-h-40 overflow-auto">
                <table className="mt-2 w-full text-sm">
                  <caption className="sr-only">Daily alert totals, critical and high counts</caption>
                  <thead>
                    <tr className="text-left text-soc-muted">
                      <th className="py-1">Date</th><th>Total</th><th>Critical</th><th>High</th>
                    </tr>
                  </thead>
                  <tbody>
                    {trends.data.map((d) => (
                      <tr key={d.date} className="border-t border-soc-border">
                        <td className="py-1">{d.date}</td><td>{d.total}</td><td>{d.critical}</td><td>{d.high}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </>
          )}
        </Card>
      </div>

      <div className="mt-4 grid gap-4 lg:grid-cols-2">
        <Card
          title="Recent alerts"
          action={canSeeDetail ? <Link className="text-sm text-sky-300 hover:underline" to="/alerts">View all</Link> : undefined}
        >
          {s.recentAlerts.length === 0 ? (
            <EmptyState message="No recent alerts." />
          ) : (
            <ul className="divide-y divide-soc-border">
              {s.recentAlerts.map((a) => (
                <li key={a.id} className="flex items-center gap-3 py-2 text-sm">
                  <SeverityBadge value={a.priority} />
                  <span className="min-w-0 flex-1">
                    {canSeeDetail ? (
                      <Link className="block truncate hover:underline" to={`/alerts/${a.id}`}>{a.ruleDescription}</Link>
                    ) : (
                      <span className="block truncate">{a.ruleDescription}</span>
                    )}
                    <span className="text-xs text-soc-muted">
                      {a.assetName ?? 'Unknown asset'} · {formatDateTime(a.occurredAtUtc)}
                    </span>
                  </span>
                  <StatusBadge value={a.status} />
                </li>
              ))}
            </ul>
          )}
        </Card>

        <Card
          title="Recent incidents"
          action={canSeeDetail ? <Link className="text-sm text-sky-300 hover:underline" to="/incidents">View all</Link> : undefined}
        >
          {s.recentIncidents.length === 0 ? (
            <EmptyState message="No incidents yet." />
          ) : (
            <ul className="divide-y divide-soc-border">
              {s.recentIncidents.map((i) => (
                <li key={i.id} className="flex items-center gap-3 py-2 text-sm">
                  <SeverityBadge value={i.severity} />
                  <span className="min-w-0 flex-1">
                    {canSeeDetail ? (
                      <Link className="block truncate hover:underline" to={`/incidents/${i.id}`}>{i.title}</Link>
                    ) : (
                      <span className="block truncate">{i.title}</span>
                    )}
                    <span className="text-xs text-soc-muted">
                      Owner: {i.ownerName ?? 'Unassigned'} · Updated {formatDateTime(i.updatedAtUtc)}
                    </span>
                  </span>
                  <StatusBadge value={i.status} />
                </li>
              ))}
            </ul>
          )}
        </Card>
      </div>
    </>
  )
}
