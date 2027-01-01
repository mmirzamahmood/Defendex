import { useState } from 'react'
import { useMutation, useQuery } from '@tanstack/react-query'
import { api, apiDownload, ApiError } from '../../services/api'
import type { AlertReport, KeyCount } from '../../types'
import { normalizeReport } from '../../hooks/report'
import { PRIORITIES } from '../../types'
import {
  Card, EmptyState, ErrorState, Loading, PageHeader, SeverityBadge,
  btnCls, inputCls, labelCls,
} from '../../components/ui'
import { useAuth } from '../../app/auth'

function CountTable({ title, rows, severity }: { title: string; rows: KeyCount[]; severity?: boolean }) {
  return (
    <Card title={title}>
      {rows.length === 0 ? (
        <EmptyState message="No data." />
      ) : (
        <table className="w-full text-sm">
          <caption className="sr-only">{title}</caption>
          <tbody>
            {rows.map((r) => (
              <tr key={r.key} className="border-t border-soc-border">
                <td className="py-1.5">{severity ? <SeverityBadge value={r.key} /> : r.key}</td>
                <td className="py-1.5 text-right font-medium">{r.count}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </Card>
  )
}

export default function ReportsPage() {
  const { hasRole } = useAuth()
  const canExport = hasRole('SecurityAnalyst', 'SecurityLead', 'Administrator')
  const [from, setFrom] = useState('')
  const [to, setTo] = useState('')
  const [priority, setPriority] = useState('')
  const [exportError, setExportError] = useState<string | null>(null)
  const [exported, setExported] = useState(false)

  const report = useQuery({
    queryKey: ['reports', 'alerts'],
    queryFn: async () => normalizeReport(await api.get<AlertReport>('/api/v1/reports/alerts')),
  })

  const exportCsv = useMutation({
    mutationFn: () =>
      apiDownload(
        '/api/v1/reports/export',
        {
          from: from ? new Date(from).toISOString() : null,
          to: to ? new Date(to).toISOString() : null,
          priority: priority || null,
        },
        'defendex-alerts.csv',
      ),
    onSuccess: () => { setExported(true); setExportError(null) },
    onError: (e: unknown) =>
      setExportError(e instanceof ApiError ? e.message : 'Export failed.'),
  })

  return (
    <>
      <PageHeader title="Reports" subtitle="Alert summary within your authorized scope. Exports are audited and redacted by policy." />

      {report.isPending ? (
        <Loading label="Loading report…" />
      ) : report.isError ? (
        <ErrorState message={report.error.message} onRetry={() => report.refetch()} />
      ) : (
        <>
          <p className="mb-4 text-sm text-soc-muted">
            Total alerts in scope: <span className="text-lg font-bold text-soc-text">{report.data.total}</span>
          </p>
          <div className="grid gap-4 md:grid-cols-2">
            <CountTable title="By priority" rows={report.data.byPriority} severity />
            <CountTable title="By status" rows={report.data.byStatus} />
            <CountTable title="By asset" rows={report.data.byAsset} />
            <CountTable title="By rule group" rows={report.data.byRuleGroup} />
          </div>
        </>
      )}

      <div className="mt-4">
        <Card title="CSV export">
          {canExport ? (
            <form
              className="grid gap-3 sm:grid-cols-4"
              onSubmit={(e) => { e.preventDefault(); setExported(false); exportCsv.mutate() }}
            >
              <div>
                <label htmlFor="export-from" className={labelCls}>From</label>
                <input id="export-from" type="datetime-local" className={inputCls} value={from} onChange={(e) => setFrom(e.target.value)} />
              </div>
              <div>
                <label htmlFor="export-to" className={labelCls}>To</label>
                <input id="export-to" type="datetime-local" className={inputCls} value={to} onChange={(e) => setTo(e.target.value)} />
              </div>
              <div>
                <label htmlFor="export-priority" className={labelCls}>Priority</label>
                <select id="export-priority" className={inputCls} value={priority} onChange={(e) => setPriority(e.target.value)}>
                  <option value="">All priorities</option>
                  {PRIORITIES.map((p) => <option key={p} value={p}>{p}</option>)}
                </select>
              </div>
              <div className="flex items-end">
                <button type="submit" className={btnCls} disabled={exportCsv.isPending}>
                  {exportCsv.isPending ? 'Exporting…' : 'Export CSV'}
                </button>
              </div>
            </form>
          ) : (
            <p className="text-sm text-soc-muted">Your role cannot export alert data.</p>
          )}
          {exported && <p role="status" className="mt-3 text-sm text-emerald-300">Export downloaded.</p>}
          {exportError && <p role="alert" className="mt-3 text-sm text-red-300">{exportError}</p>}
        </Card>
      </div>
    </>
  )
}
