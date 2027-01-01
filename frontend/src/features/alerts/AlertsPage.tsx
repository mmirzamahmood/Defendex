import { useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { api, queryString } from '../../services/api'
import type { AlertItem, AssetItem, AssignableUser, Paged } from '../../types'
import { ALERT_STATUSES, PRIORITIES } from '../../types'
import {
  Card, EmptyState, ErrorState, Loading, PageHeader, Pagination,
  SeverityBadge, StatusBadge, inputCls, labelCls,
} from '../../components/ui'
import { formatDateTime } from '../../hooks/format'

const PAGE_SIZE = 20

export default function AlertsPage() {
  const [params, setParams] = useSearchParams()
  const [search, setSearch] = useState(params.get('search') ?? '')
  const page = Number(params.get('page') ?? '1')
  const priority = params.get('priority') ?? ''
  const status = params.get('status') ?? ''
  const assetId = params.get('assetId') ?? ''
  const assigneeId = params.get('assigneeId') ?? ''
  const appliedSearch = params.get('search') ?? ''

  function update(next: Record<string, string>) {
    const merged = new URLSearchParams(params)
    for (const [k, v] of Object.entries(next)) {
      if (v) merged.set(k, v)
      else merged.delete(k)
    }
    if (!('page' in next)) merged.set('page', '1')
    setParams(merged)
  }

  const assets = useQuery({ queryKey: ['assets'], queryFn: () => api.get<AssetItem[]>('/api/v1/assets') })
  const users = useQuery({
    queryKey: ['users', 'assignable'],
    queryFn: () => api.get<AssignableUser[]>('/api/v1/users/assignable'),
  })

  const alerts = useQuery({
    queryKey: ['alerts', page, appliedSearch, priority, status, assetId, assigneeId],
    queryFn: () =>
      api.get<Paged<AlertItem>>(
        `/api/v1/alerts${queryString({ page, pageSize: PAGE_SIZE, search: appliedSearch, priority, status, assetId, assigneeId })}`,
      ),
  })

  return (
    <>
      <PageHeader title="Alert Explorer" subtitle="Filter, search and triage security alerts in your authorized scope." />
      <Card>
        <form
          className="grid gap-3 sm:grid-cols-2 lg:grid-cols-5"
          onSubmit={(e) => { e.preventDefault(); update({ search }) }}
        >
          <div className="lg:col-span-2">
            <label htmlFor="alert-search" className={labelCls}>Search</label>
            <input
              id="alert-search" className={inputCls} value={search}
              onChange={(e) => setSearch(e.target.value)}
              placeholder="Rule, asset, description…"
            />
          </div>
          <div>
            <label htmlFor="alert-priority" className={labelCls}>Priority</label>
            <select id="alert-priority" className={inputCls} value={priority} onChange={(e) => update({ priority: e.target.value })}>
              <option value="">All priorities</option>
              {PRIORITIES.map((p) => <option key={p} value={p}>{p}</option>)}
            </select>
          </div>
          <div>
            <label htmlFor="alert-status" className={labelCls}>Status</label>
            <select id="alert-status" className={inputCls} value={status} onChange={(e) => update({ status: e.target.value })}>
              <option value="">All statuses</option>
              {ALERT_STATUSES.map((s) => <option key={s} value={s}>{s}</option>)}
            </select>
          </div>
          <div>
            <label htmlFor="alert-asset" className={labelCls}>Asset</label>
            <select id="alert-asset" className={inputCls} value={assetId} onChange={(e) => update({ assetId: e.target.value })}>
              <option value="">All assets</option>
              {(assets.data ?? []).map((a) => <option key={a.id} value={a.id}>{a.name}</option>)}
            </select>
          </div>
          <div>
            <label htmlFor="alert-assignee" className={labelCls}>Assignee</label>
            <select id="alert-assignee" className={inputCls} value={assigneeId} onChange={(e) => update({ assigneeId: e.target.value })}>
              <option value="">Anyone</option>
              {(users.data ?? []).map((u) => <option key={u.id} value={u.id}>{u.displayName}</option>)}
            </select>
          </div>
          <div className="flex items-end gap-2">
            <button type="submit" className="rounded-md bg-sky-600 px-3 py-2 text-sm font-medium text-white hover:bg-sky-500">
              Apply search
            </button>
            <button
              type="button"
              className="rounded-md border border-soc-border bg-soc-panel2 px-3 py-2 text-sm hover:bg-soc-border"
              onClick={() => { setSearch(''); setParams({}) }}
            >
              Clear
            </button>
          </div>
        </form>
      </Card>

      <div className="mt-4">
        <Card>
          {alerts.isPending ? (
            <Loading label="Loading alerts…" />
          ) : alerts.isError ? (
            <ErrorState message={alerts.error.message} onRetry={() => alerts.refetch()} />
          ) : alerts.data.items.length === 0 ? (
            <EmptyState message="No alerts match the current filters." />
          ) : (
            <>
              <div className="overflow-x-auto">
                <table className="w-full min-w-[720px] text-sm">
                  <thead>
                    <tr className="border-b border-soc-border text-left text-soc-muted">
                      <th className="py-2 pr-3">Occurred</th>
                      <th className="py-2 pr-3">Priority</th>
                      <th className="py-2 pr-3">Rule</th>
                      <th className="py-2 pr-3">Asset</th>
                      <th className="py-2 pr-3">Status</th>
                      <th className="py-2">Assignee</th>
                    </tr>
                  </thead>
                  <tbody>
                    {alerts.data.items.map((a) => (
                      <tr key={a.id} className="border-b border-soc-border/60 hover:bg-soc-panel2">
                        <td className="whitespace-nowrap py-2 pr-3">{formatDateTime(a.occurredAtUtc)}</td>
                        <td className="py-2 pr-3"><SeverityBadge value={a.priority} /></td>
                        <td className="py-2 pr-3">
                          <Link className="font-medium hover:underline" to={`/alerts/${a.id}`}>{a.ruleDescription}</Link>
                          <span className="block text-xs text-soc-muted">
                            Rule {a.ruleId}
                            {a.sourceSeverityLevel !== null && ` · source level ${a.sourceSeverityLevel}`}
                          </span>
                        </td>
                        <td className="py-2 pr-3">{a.assetName ?? '—'}</td>
                        <td className="py-2 pr-3"><StatusBadge value={a.status} /></td>
                        <td className="py-2">{a.assigneeName ?? 'Unassigned'}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
              <Pagination
                page={alerts.data.page}
                pageSize={alerts.data.pageSize}
                totalCount={alerts.data.totalCount}
                onPage={(p) => update({ page: String(p) })}
              />
            </>
          )}
        </Card>
      </div>
    </>
  )
}
