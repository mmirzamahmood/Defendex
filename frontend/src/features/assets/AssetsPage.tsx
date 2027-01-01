import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { api } from '../../services/api'
import type { AssetItem } from '../../types'
import {
  Card, EmptyState, ErrorState, Loading, PageHeader, StatusBadge, inputCls, labelCls,
} from '../../components/ui'
import { formatDateTime, timeAgo } from '../../hooks/format'

export default function AssetsPage() {
  const [search, setSearch] = useState('')
  const [health, setHealth] = useState('')
  const assets = useQuery({
    queryKey: ['assets'],
    queryFn: () => api.get<AssetItem[]>('/api/v1/assets'),
  })

  const filtered = (assets.data ?? []).filter((a) => {
    const matchesSearch =
      !search ||
      a.name.toLowerCase().includes(search.toLowerCase()) ||
      (a.platform ?? '').toLowerCase().includes(search.toLowerCase()) ||
      (a.group ?? '').toLowerCase().includes(search.toLowerCase())
    const matchesHealth = !health || a.connectionState === health
    return matchesSearch && matchesHealth
  })
  const states = [...new Set((assets.data ?? []).map((a) => a.connectionState))]

  return (
    <>
      <PageHeader title="Assets" subtitle="Monitored endpoints/agents, connection state and telemetry freshness." />
      <Card>
        <div className="mb-4 grid gap-3 sm:grid-cols-2">
          <div>
            <label htmlFor="asset-search" className={labelCls}>Search</label>
            <input id="asset-search" className={inputCls} value={search} onChange={(e) => setSearch(e.target.value)} placeholder="Name, platform, group…" />
          </div>
          <div>
            <label htmlFor="asset-health" className={labelCls}>Connection state</label>
            <select id="asset-health" className={inputCls} value={health} onChange={(e) => setHealth(e.target.value)}>
              <option value="">All states</option>
              {states.map((s) => <option key={s} value={s}>{s}</option>)}
            </select>
          </div>
        </div>

        {assets.isPending ? (
          <Loading label="Loading assets…" />
        ) : assets.isError ? (
          <ErrorState message={assets.error.message} onRetry={() => assets.refetch()} />
        ) : filtered.length === 0 ? (
          <EmptyState message="No assets match the current filters." />
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full min-w-[760px] text-sm">
              <thead>
                <tr className="border-b border-soc-border text-left text-soc-muted">
                  <th className="py-2 pr-3">Asset</th>
                  <th className="py-2 pr-3">Platform</th>
                  <th className="py-2 pr-3">Group</th>
                  <th className="py-2 pr-3">State</th>
                  <th className="py-2 pr-3">Last seen</th>
                  <th className="py-2 pr-3">Agent</th>
                  <th className="py-2">Alerts (open / total)</th>
                </tr>
              </thead>
              <tbody>
                {filtered.map((a) => (
                  <tr key={a.id} className="border-b border-soc-border/60 hover:bg-soc-panel2">
                    <td className="py-2 pr-3 font-medium">
                      <Link className="hover:underline" to={`/alerts?assetId=${a.id}`}>{a.name}</Link>
                    </td>
                    <td className="py-2 pr-3">{a.platform ?? '—'}</td>
                    <td className="py-2 pr-3">{a.group ?? '—'}</td>
                    <td className="py-2 pr-3"><StatusBadge value={a.connectionState} /></td>
                    <td className="whitespace-nowrap py-2 pr-3">
                      {formatDateTime(a.lastSeenUtc)}
                      <span className="block text-xs text-soc-muted">{timeAgo(a.lastSeenUtc)}</span>
                    </td>
                    <td className="py-2 pr-3">{a.agentVersion ?? '—'}</td>
                    <td className="py-2">{a.openAlertCount} / {a.totalAlertCount}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </Card>
    </>
  )
}
