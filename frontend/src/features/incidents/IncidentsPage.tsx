import { useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, ApiError, queryString } from '../../services/api'
import type { IncidentItem, Paged } from '../../types'
import { INCIDENT_STATUSES, PRIORITIES } from '../../types'
import {
  Card, EmptyState, ErrorState, Loading, PageHeader, Pagination,
  SeverityBadge, StatusBadge, btnCls, inputCls, labelCls,
} from '../../components/ui'
import { formatDateTime } from '../../hooks/format'
import { useAuth } from '../../app/auth'

const PAGE_SIZE = 20

export default function IncidentsPage() {
  const [params, setParams] = useSearchParams()
  const [search, setSearch] = useState(params.get('search') ?? '')
  const page = Number(params.get('page') ?? '1')
  const status = params.get('status') ?? ''
  const appliedSearch = params.get('search') ?? ''
  const { hasRole } = useAuth()
  const canCreate = hasRole('SecurityAnalyst', 'SecurityLead')
  const navigate = useNavigate()
  const queryClient = useQueryClient()

  const [title, setTitle] = useState('')
  const [summary, setSummary] = useState('')
  const [severity, setSeverity] = useState('High')
  const [createError, setCreateError] = useState<string | null>(null)

  function update(next: Record<string, string>) {
    const merged = new URLSearchParams(params)
    for (const [k, v] of Object.entries(next)) {
      if (v) merged.set(k, v)
      else merged.delete(k)
    }
    if (!('page' in next)) merged.set('page', '1')
    setParams(merged)
  }

  const incidents = useQuery({
    queryKey: ['incidents', page, appliedSearch, status],
    queryFn: () =>
      api.get<Paged<IncidentItem>>(
        `/api/v1/incidents${queryString({ page, pageSize: PAGE_SIZE, search: appliedSearch, status })}`,
      ),
  })

  const create = useMutation({
    mutationFn: () =>
      api.post<IncidentItem>('/api/v1/incidents', { title, summary, severity, alertIds: [] }),
    onSuccess: (inc) => {
      void queryClient.invalidateQueries({ queryKey: ['incidents'] })
      navigate(`/incidents/${inc.id}`)
    },
    onError: (e: unknown) =>
      setCreateError(e instanceof ApiError ? e.message : 'Could not create incident.'),
  })

  return (
    <>
      <PageHeader title="Incidents" subtitle="Case management with ownership, evidence links and append-only activity." />

      {canCreate && (
        <div className="mb-4">
          <Card title="New incident">
            <form
              className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4"
              onSubmit={(e) => { e.preventDefault(); if (title.trim()) create.mutate() }}
            >
              <div>
                <label htmlFor="inc-title" className={labelCls}>Title</label>
                <input id="inc-title" required className={inputCls} value={title} onChange={(e) => setTitle(e.target.value)} />
              </div>
              <div className="lg:col-span-2">
                <label htmlFor="inc-summary" className={labelCls}>Summary</label>
                <input id="inc-summary" className={inputCls} value={summary} onChange={(e) => setSummary(e.target.value)} />
              </div>
              <div>
                <label htmlFor="inc-severity" className={labelCls}>Severity</label>
                <select id="inc-severity" className={inputCls} value={severity} onChange={(e) => setSeverity(e.target.value)}>
                  {PRIORITIES.filter((p) => p !== 'Unclassified').map((p) => (
                    <option key={p} value={p}>{p}</option>
                  ))}
                </select>
              </div>
              <div className="flex items-end">
                <button type="submit" className={btnCls} disabled={!title.trim() || create.isPending}>
                  Create incident
                </button>
              </div>
            </form>
            {createError && <p role="alert" className="mt-3 text-sm text-red-300">{createError}</p>}
          </Card>
        </div>
      )}

      <Card>
        <form
          className="mb-4 grid gap-3 sm:grid-cols-3"
          onSubmit={(e) => { e.preventDefault(); update({ search }) }}
        >
          <div>
            <label htmlFor="inc-search" className={labelCls}>Search</label>
            <input id="inc-search" className={inputCls} value={search} onChange={(e) => setSearch(e.target.value)} placeholder="Title or summary…" />
          </div>
          <div>
            <label htmlFor="inc-status" className={labelCls}>Status</label>
            <select id="inc-status" className={inputCls} value={status} onChange={(e) => update({ status: e.target.value })}>
              <option value="">All statuses</option>
              {INCIDENT_STATUSES.map((s) => <option key={s} value={s}>{s}</option>)}
            </select>
          </div>
          <div className="flex items-end">
            <button type="submit" className={btnCls}>Apply search</button>
          </div>
        </form>

        {incidents.isPending ? (
          <Loading label="Loading incidents…" />
        ) : incidents.isError ? (
          <ErrorState message={incidents.error.message} onRetry={() => incidents.refetch()} />
        ) : incidents.data.items.length === 0 ? (
          <EmptyState message="No incidents match the current filters." />
        ) : (
          <>
            <div className="overflow-x-auto">
              <table className="w-full min-w-[720px] text-sm">
                <thead>
                  <tr className="border-b border-soc-border text-left text-soc-muted">
                    <th className="py-2 pr-3">Title</th>
                    <th className="py-2 pr-3">Severity</th>
                    <th className="py-2 pr-3">Status</th>
                    <th className="py-2 pr-3">Owner</th>
                    <th className="py-2 pr-3">Alerts / Assets</th>
                    <th className="py-2">Updated</th>
                  </tr>
                </thead>
                <tbody>
                  {incidents.data.items.map((i) => (
                    <tr key={i.id} className="border-b border-soc-border/60 hover:bg-soc-panel2">
                      <td className="py-2 pr-3">
                        <Link className="font-medium hover:underline" to={`/incidents/${i.id}`}>{i.title}</Link>
                        {i.summary && <span className="block max-w-md truncate text-xs text-soc-muted">{i.summary}</span>}
                      </td>
                      <td className="py-2 pr-3"><SeverityBadge value={i.severity} /></td>
                      <td className="py-2 pr-3"><StatusBadge value={i.status} /></td>
                      <td className="py-2 pr-3">{i.ownerName ?? 'Unassigned'}</td>
                      <td className="py-2 pr-3">{i.alertCount} / {i.assetCount}</td>
                      <td className="whitespace-nowrap py-2">{formatDateTime(i.updatedAtUtc)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <Pagination
              page={incidents.data.page}
              pageSize={incidents.data.pageSize}
              totalCount={incidents.data.totalCount}
              onPage={(p) => update({ page: String(p) })}
            />
          </>
        )}
      </Card>
    </>
  )
}
