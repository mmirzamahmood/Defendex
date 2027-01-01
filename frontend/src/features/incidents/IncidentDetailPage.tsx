import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, ApiError } from '../../services/api'
import type { AssignableUser, IncidentDetail } from '../../types'
import { INCIDENT_STATUSES } from '../../types'
import {
  Card, EmptyState, ErrorState, Loading, PageHeader, SeverityBadge, StatusBadge,
  btnCls, btnGhostCls, inputCls, labelCls,
} from '../../components/ui'
import { formatDateTime } from '../../hooks/format'
import { useAuth } from '../../app/auth'

export default function IncidentDetailPage() {
  const { id = '' } = useParams()
  const queryClient = useQueryClient()
  const { hasRole } = useAuth()
  const canManage = hasRole('SecurityAnalyst', 'SecurityLead')

  const [nextStatus, setNextStatus] = useState('')
  const [reason, setReason] = useState('')
  const [note, setNote] = useState('')
  const [ownerId, setOwnerId] = useState('')
  const [actionError, setActionError] = useState<string | null>(null)

  const incident = useQuery({
    queryKey: ['incident', id],
    queryFn: () => api.get<IncidentDetail>(`/api/v1/incidents/${id}`),
  })
  const users = useQuery({
    queryKey: ['users', 'assignable'],
    queryFn: () => api.get<AssignableUser[]>('/api/v1/users/assignable'),
    enabled: canManage,
  })

  function invalidate() {
    void queryClient.invalidateQueries({ queryKey: ['incident', id] })
    void queryClient.invalidateQueries({ queryKey: ['incidents'] })
    void queryClient.invalidateQueries({ queryKey: ['dashboard'] })
  }
  function onError(e: unknown) {
    setActionError(e instanceof ApiError ? e.message : 'Action failed.')
  }

  const transition = useMutation({
    mutationFn: () => api.post(`/api/v1/incidents/${id}/transition`, { status: nextStatus, reason }),
    onSuccess: () => { setReason(''); invalidate() }, onError,
  })
  const addNote = useMutation({
    mutationFn: () => api.post(`/api/v1/incidents/${id}/notes`, { body: note }),
    onSuccess: () => { setNote(''); invalidate() }, onError,
  })
  const assign = useMutation({
    mutationFn: () => api.patch(`/api/v1/incidents/${id}/assignment`, { ownerId }),
    onSuccess: invalidate, onError,
  })

  if (incident.isPending) return <Loading label="Loading incident…" />
  if (incident.isError) {
    return (
      <>
        <PageHeader title="Incident" />
        <ErrorState message={incident.error.message} onRetry={() => incident.refetch()} />
      </>
    )
  }
  const inc = incident.data
  const needsReason = nextStatus === 'Closed' || nextStatus === 'Reopened'

  return (
    <>
      <p className="mb-2 text-sm"><Link className="text-sky-300 hover:underline" to="/incidents">← Back to incidents</Link></p>
      <PageHeader title={inc.title} subtitle={inc.summary || undefined} />
      {actionError && (
        <p role="alert" className="mb-4 rounded-lg border border-red-500/40 bg-red-500/10 p-3 text-sm text-red-200">
          {actionError}
        </p>
      )}

      <div className="grid gap-4 lg:grid-cols-3">
        <div className="space-y-4 lg:col-span-2">
          <Card title="Incident detail">
            <dl className="grid grid-cols-2 gap-3 text-sm sm:grid-cols-3">
              <div><dt className={labelCls}>Severity</dt><dd><SeverityBadge value={inc.severity} /></dd></div>
              <div><dt className={labelCls}>Status</dt><dd><StatusBadge value={inc.status} /></dd></div>
              <div><dt className={labelCls}>Owner</dt><dd>{inc.ownerName ?? 'Unassigned'}</dd></div>
              <div><dt className={labelCls}>Created</dt><dd>{formatDateTime(inc.createdAtUtc)}</dd></div>
              <div><dt className={labelCls}>Updated</dt><dd>{formatDateTime(inc.updatedAtUtc)}</dd></div>
              <div><dt className={labelCls}>Linked</dt><dd>{inc.alertCount} alerts · {inc.assetCount} assets</dd></div>
            </dl>
          </Card>

          <Card title="Linked alerts">
            {inc.alerts.length === 0 ? (
              <EmptyState message="No alerts linked to this incident." />
            ) : (
              <ul className="divide-y divide-soc-border">
                {inc.alerts.map((a) => (
                  <li key={a.id} className="flex items-center gap-3 py-2 text-sm">
                    <SeverityBadge value={a.priority} />
                    <span className="min-w-0 flex-1">
                      <Link className="block truncate hover:underline" to={`/alerts/${a.id}`}>{a.ruleDescription}</Link>
                      <span className="text-xs text-soc-muted">{a.assetName ?? '—'} · {formatDateTime(a.occurredAtUtc)}</span>
                    </span>
                    <StatusBadge value={a.status} />
                  </li>
                ))}
              </ul>
            )}
          </Card>

          <Card title="Linked assets">
            {inc.assets.length === 0 ? (
              <EmptyState message="No assets linked to this incident." />
            ) : (
              <ul className="divide-y divide-soc-border">
                {inc.assets.map((a) => (
                  <li key={a.id} className="flex items-center justify-between py-2 text-sm">
                    <span>{a.name} <span className="text-soc-muted">({a.platform ?? 'unknown platform'})</span></span>
                    <StatusBadge value={a.connectionState} />
                  </li>
                ))}
              </ul>
            )}
          </Card>

          <Card title="Activity timeline">
            {inc.activity.length === 0 ? (
              <EmptyState message="No activity recorded yet." />
            ) : (
              <ol className="space-y-3">
                {inc.activity.map((act) => (
                  <li key={act.id} className="border-l-2 border-soc-border pl-3 text-sm">
                    <p><span className="font-medium">{act.action}</span>
                      {act.details && <span className="text-soc-muted"> — {act.details}</span>}
                    </p>
                    <p className="text-xs text-soc-muted">{act.actorName} · {formatDateTime(act.createdAtUtc)}</p>
                  </li>
                ))}
              </ol>
            )}
          </Card>
        </div>

        <div className="space-y-4">
          {canManage ? (
            <>
              <Card title="Change status">
                <label htmlFor="next-status" className={labelCls}>New status</label>
                <select id="next-status" className={inputCls} value={nextStatus} onChange={(e) => setNextStatus(e.target.value)}>
                  <option value="">Select status…</option>
                  {INCIDENT_STATUSES.filter((s) => s !== inc.status).map((s) => (
                    <option key={s} value={s}>{s}</option>
                  ))}
                </select>
                <label htmlFor="transition-reason" className={`${labelCls} mt-3`}>
                  Reason{needsReason ? ' (required)' : ''}
                </label>
                <textarea
                  id="transition-reason" className={inputCls} rows={2} value={reason}
                  onChange={(e) => setReason(e.target.value)}
                  placeholder="Why is this transition being made?"
                />
                <button
                  type="button" className={`${btnCls} mt-3 w-full`}
                  disabled={!nextStatus || (needsReason && !reason.trim()) || transition.isPending}
                  onClick={() => transition.mutate()}
                >
                  Apply transition
                </button>
              </Card>

              <Card title="Assign owner">
                <label htmlFor="owner" className={labelCls}>Owner</label>
                <select id="owner" className={inputCls} value={ownerId} onChange={(e) => setOwnerId(e.target.value)}>
                  <option value="">Select owner…</option>
                  {(users.data ?? []).map((u) => (
                    <option key={u.id} value={u.id}>{u.displayName} ({u.roles.join(', ')})</option>
                  ))}
                </select>
                <button
                  type="button" className={`${btnGhostCls} mt-2 w-full`}
                  disabled={!ownerId || assign.isPending}
                  onClick={() => assign.mutate()}
                >
                  Assign
                </button>
              </Card>

              <Card title="Add note">
                <label htmlFor="incident-note" className={labelCls}>Note</label>
                <textarea
                  id="incident-note" className={inputCls} rows={3} value={note}
                  onChange={(e) => setNote(e.target.value)}
                />
                <button
                  type="button" className={`${btnCls} mt-2 w-full`}
                  disabled={!note.trim() || addNote.isPending}
                  onClick={() => addNote.mutate()}
                >
                  Add note
                </button>
              </Card>
            </>
          ) : (
            <Card title="Incident actions">
              <p className="text-sm text-soc-muted">Your role has read-only access to incidents.</p>
            </Card>
          )}
        </div>
      </div>
    </>
  )
}
