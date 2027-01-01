import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, ApiError } from '../../services/api'
import type { AlertDetail, AssignableUser, IncidentItem } from '../../types'
import { DISPOSITIONS, PRIORITIES } from '../../types'
import {
  Card, EmptyState, ErrorState, Loading, PageHeader, SeverityBadge, StatusBadge,
  btnCls, btnGhostCls, inputCls, labelCls,
} from '../../components/ui'
import { formatDateTime } from '../../hooks/format'
import { useAuth } from '../../app/auth'

export default function AlertDetailPage() {
  const { id = '' } = useParams()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const { hasRole } = useAuth()
  const canTriage = hasRole('SecurityAnalyst', 'SecurityLead')

  const [note, setNote] = useState('')
  const [assigneeId, setAssigneeId] = useState('')
  const [disposition, setDisposition] = useState('')
  const [incidentTitle, setIncidentTitle] = useState('')
  const [incidentSeverity, setIncidentSeverity] = useState('High')
  const [actionError, setActionError] = useState<string | null>(null)

  const alert = useQuery({
    queryKey: ['alert', id],
    queryFn: () => api.get<AlertDetail>(`/api/v1/alerts/${id}`),
  })
  const users = useQuery({
    queryKey: ['users', 'assignable'],
    queryFn: () => api.get<AssignableUser[]>('/api/v1/users/assignable'),
    enabled: canTriage,
  })

  function invalidate() {
    void queryClient.invalidateQueries({ queryKey: ['alert', id] })
    void queryClient.invalidateQueries({ queryKey: ['alerts'] })
    void queryClient.invalidateQueries({ queryKey: ['dashboard'] })
  }
  function onError(e: unknown) {
    setActionError(e instanceof ApiError ? e.message : 'Action failed.')
  }

  const acknowledge = useMutation({
    mutationFn: () => api.post(`/api/v1/alerts/${id}/acknowledge`),
    onSuccess: invalidate, onError,
  })
  const assign = useMutation({
    mutationFn: () => api.patch(`/api/v1/alerts/${id}/assignment`, { assigneeId }),
    onSuccess: invalidate, onError,
  })
  const addNote = useMutation({
    mutationFn: () => api.post(`/api/v1/alerts/${id}/notes`, { body: note }),
    onSuccess: () => { setNote(''); invalidate() }, onError,
  })
  const setDisp = useMutation({
    mutationFn: () => api.post(`/api/v1/alerts/${id}/disposition`, { disposition }),
    onSuccess: invalidate, onError,
  })
  const createIncident = useMutation({
    mutationFn: () =>
      api.post<IncidentItem>('/api/v1/incidents', {
        title: incidentTitle || `Investigation: ${alert.data?.ruleDescription ?? 'alert'}`,
        summary: `Created from alert ${id}`,
        severity: incidentSeverity,
        alertIds: [id],
      }),
    onSuccess: (inc) => navigate(`/incidents/${inc.id}`),
    onError,
  })

  if (alert.isPending) return <Loading label="Loading alert…" />
  if (alert.isError) {
    return (
      <>
        <PageHeader title="Alert" />
        <ErrorState message={alert.error.message} onRetry={() => alert.refetch()} />
      </>
    )
  }
  const a = alert.data

  return (
    <>
      <p className="mb-2 text-sm"><Link className="text-sky-300 hover:underline" to="/alerts">← Back to alerts</Link></p>
      <PageHeader title={a.ruleDescription} subtitle={`Rule ${a.ruleId} · ${formatDateTime(a.occurredAtUtc)}`} />
      {actionError && (
        <p role="alert" className="mb-4 rounded-lg border border-red-500/40 bg-red-500/10 p-3 text-sm text-red-200">
          {actionError}
        </p>
      )}

      <div className="grid gap-4 lg:grid-cols-3">
        <div className="space-y-4 lg:col-span-2">
          <Card title="Alert detail">
            <dl className="grid grid-cols-2 gap-3 text-sm sm:grid-cols-3">
              <div><dt className={labelCls}>Defendex priority</dt><dd><SeverityBadge value={a.priority} /></dd></div>
              <div><dt className={labelCls}>Source severity level</dt><dd>{a.sourceSeverityLevel ?? '—'}</dd></div>
              <div><dt className={labelCls}>Status</dt><dd><StatusBadge value={a.status} /></dd></div>
              <div><dt className={labelCls}>Asset</dt><dd>{a.assetName ?? '—'}</dd></div>
              <div><dt className={labelCls}>Assignee</dt><dd>{a.assigneeName ?? 'Unassigned'}</dd></div>
              <div><dt className={labelCls}>Disposition</dt><dd>{a.disposition ?? 'Not recorded'}</dd></div>
              <div><dt className={labelCls}>Rule groups</dt><dd>{a.ruleGroups.join(', ') || '—'}</dd></div>
              <div className="col-span-2">
                <dt className={labelCls}>Source event reference</dt>
                <dd className="break-all font-mono text-xs">{a.sourceAlertId ?? '—'}</dd>
              </div>
            </dl>
            {a.linkedIncidentIds.length > 0 && (
              <p className="mt-4 text-sm">
                Linked incidents:{' '}
                {a.linkedIncidentIds.map((iid) => (
                  <Link key={iid} className="mr-2 text-sky-300 hover:underline" to={`/incidents/${iid}`}>
                    {iid.slice(0, 8)}…
                  </Link>
                ))}
              </p>
            )}
          </Card>

          <Card title="Analyst notes">
            {a.notes.length === 0 ? (
              <EmptyState message="No notes yet." />
            ) : (
              <ul className="space-y-3">
                {a.notes.map((n) => (
                  <li key={n.id} className="rounded-md border border-soc-border bg-soc-panel2 p-3 text-sm">
                    <p>{n.body}</p>
                    <p className="mt-1 text-xs text-soc-muted">{n.authorName} · {formatDateTime(n.createdAtUtc)}</p>
                  </li>
                ))}
              </ul>
            )}
            {canTriage && (
              <form
                className="mt-4"
                onSubmit={(e) => { e.preventDefault(); if (note.trim()) addNote.mutate() }}
              >
                <label htmlFor="alert-note" className={labelCls}>Add note</label>
                <textarea
                  id="alert-note" className={inputCls} rows={3} value={note}
                  onChange={(e) => setNote(e.target.value)}
                  placeholder="Observed evidence vs hypothesis…"
                />
                <button type="submit" className={`${btnCls} mt-2`} disabled={!note.trim() || addNote.isPending}>
                  Add note
                </button>
              </form>
            )}
          </Card>
        </div>

        <div className="space-y-4">
          {canTriage ? (
            <>
              <Card title="Triage actions">
                <button
                  type="button" className={`${btnCls} w-full`}
                  disabled={acknowledge.isPending || a.status !== 'New'}
                  onClick={() => acknowledge.mutate()}
                >
                  Acknowledge
                </button>
                <div className="mt-4">
                  <label htmlFor="assign-user" className={labelCls}>Assign to</label>
                  <select id="assign-user" className={inputCls} value={assigneeId} onChange={(e) => setAssigneeId(e.target.value)}>
                    <option value="">Select analyst…</option>
                    {(users.data ?? []).map((u) => (
                      <option key={u.id} value={u.id}>{u.displayName} ({u.roles.join(', ')})</option>
                    ))}
                  </select>
                  <button
                    type="button" className={`${btnGhostCls} mt-2 w-full`}
                    disabled={!assigneeId || assign.isPending}
                    onClick={() => assign.mutate()}
                  >
                    Assign
                  </button>
                </div>
                <div className="mt-4">
                  <label htmlFor="disposition" className={labelCls}>Disposition</label>
                  <select id="disposition" className={inputCls} value={disposition} onChange={(e) => setDisposition(e.target.value)}>
                    <option value="">Select disposition…</option>
                    {DISPOSITIONS.map((d) => <option key={d} value={d}>{d}</option>)}
                  </select>
                  <button
                    type="button" className={`${btnGhostCls} mt-2 w-full`}
                    disabled={!disposition || setDisp.isPending}
                    onClick={() => setDisp.mutate()}
                  >
                    Record disposition
                  </button>
                </div>
              </Card>

              <Card title="Create incident from this alert">
                <label htmlFor="incident-title" className={labelCls}>Incident title</label>
                <input
                  id="incident-title" className={inputCls} value={incidentTitle}
                  onChange={(e) => setIncidentTitle(e.target.value)}
                  placeholder={`Investigation: ${a.ruleDescription}`}
                />
                <label htmlFor="incident-severity" className={`${labelCls} mt-3`}>Severity</label>
                <select
                  id="incident-severity" className={inputCls} value={incidentSeverity}
                  onChange={(e) => setIncidentSeverity(e.target.value)}
                >
                  {PRIORITIES.filter((p) => p !== 'Unclassified').map((p) => (
                    <option key={p} value={p}>{p}</option>
                  ))}
                </select>
                <button
                  type="button" className={`${btnCls} mt-3 w-full`}
                  disabled={createIncident.isPending}
                  onClick={() => createIncident.mutate()}
                >
                  Create incident
                </button>
              </Card>
            </>
          ) : (
            <Card title="Triage actions">
              <p className="text-sm text-soc-muted">
                Your role has read-only access to alert triage.
              </p>
            </Card>
          )}
        </div>
      </div>
    </>
  )
}
