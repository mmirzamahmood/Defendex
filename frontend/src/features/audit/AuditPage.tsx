import { useSearchParams } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { api, queryString } from '../../services/api'
import type { AuditEvent, Paged } from '../../types'
import {
  Card, EmptyState, ErrorState, Loading, PageHeader, Pagination, StatusBadge,
} from '../../components/ui'
import { formatDateTime } from '../../hooks/format'

const PAGE_SIZE = 25

export default function AuditPage() {
  const [params, setParams] = useSearchParams()
  const page = Number(params.get('page') ?? '1')

  const audit = useQuery({
    queryKey: ['audit', page],
    queryFn: () =>
      api.get<Paged<AuditEvent>>(`/api/v1/audit-events${queryString({ page, pageSize: PAGE_SIZE })}`),
  })

  return (
    <>
      <PageHeader title="Audit Trail" subtitle="Read-only record of sensitive actions. Audit records cannot be edited or deleted." />
      <Card>
        {audit.isPending ? (
          <Loading label="Loading audit events…" />
        ) : audit.isError ? (
          <ErrorState message={audit.error.message} onRetry={() => audit.refetch()} />
        ) : audit.data.items.length === 0 ? (
          <EmptyState message="No audit events recorded yet." />
        ) : (
          <>
            <div className="overflow-x-auto">
              <table className="w-full min-w-[760px] text-sm">
                <thead>
                  <tr className="border-b border-soc-border text-left text-soc-muted">
                    <th className="py-2 pr-3">Time</th>
                    <th className="py-2 pr-3">Actor</th>
                    <th className="py-2 pr-3">Action</th>
                    <th className="py-2 pr-3">Target</th>
                    <th className="py-2">Outcome</th>
                  </tr>
                </thead>
                <tbody>
                  {audit.data.items.map((e) => (
                    <tr key={e.id} className="border-b border-soc-border/60 hover:bg-soc-panel2">
                      <td className="whitespace-nowrap py-2 pr-3">{formatDateTime(e.createdAtUtc)}</td>
                      <td className="py-2 pr-3">{e.actorName ?? 'System'}</td>
                      <td className="py-2 pr-3 font-medium">{e.action}</td>
                      <td className="py-2 pr-3">
                        {e.targetType ?? '—'}
                        {e.targetId && (
                          <span className="block font-mono text-xs text-soc-muted">{e.targetId}</span>
                        )}
                      </td>
                      <td className="py-2"><StatusBadge value={e.outcome} /></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <Pagination
              page={audit.data.page}
              pageSize={audit.data.pageSize}
              totalCount={audit.data.totalCount}
              onPage={(p) => setParams({ page: String(p) })}
            />
          </>
        )}
      </Card>
    </>
  )
}
