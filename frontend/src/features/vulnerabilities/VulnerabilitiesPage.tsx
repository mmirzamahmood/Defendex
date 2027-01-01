import { useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { api, queryString } from '../../services/api'
import type { Paged, VulnerabilityItem } from '../../types'
import { PRIORITIES } from '../../types'
import {
  Card, EmptyState, ErrorState, Loading, PageHeader, Pagination,
  SeverityBadge, StatusBadge, btnCls, inputCls, labelCls,
} from '../../components/ui'
import { formatDateTime } from '../../hooks/format'

const PAGE_SIZE = 20
const VULN_STATUSES = ['Open', 'InProgress', 'Remediated', 'Accepted', 'FalsePositive']

export default function VulnerabilitiesPage() {
  const [params, setParams] = useSearchParams()
  const [search, setSearch] = useState(params.get('search') ?? '')
  const page = Number(params.get('page') ?? '1')
  const severity = params.get('severity') ?? ''
  const status = params.get('status') ?? ''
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

  const vulns = useQuery({
    queryKey: ['vulnerabilities', page, appliedSearch, severity, status],
    queryFn: () =>
      api.get<Paged<VulnerabilityItem>>(
        `/api/v1/vulnerabilities${queryString({ page, pageSize: PAGE_SIZE, search: appliedSearch, severity, status })}`,
      ),
  })

  return (
    <>
      <PageHeader
        title="Vulnerabilities"
        subtitle="Findings from the approved telemetry source. Severity alone does not prove exploitability."
      />
      <Card>
        <form
          className="mb-4 grid gap-3 sm:grid-cols-4"
          onSubmit={(e) => { e.preventDefault(); update({ search }) }}
        >
          <div>
            <label htmlFor="vuln-search" className={labelCls}>Search</label>
            <input id="vuln-search" className={inputCls} value={search} onChange={(e) => setSearch(e.target.value)} placeholder="Package, CVE, asset…" />
          </div>
          <div>
            <label htmlFor="vuln-severity" className={labelCls}>Severity</label>
            <select id="vuln-severity" className={inputCls} value={severity} onChange={(e) => update({ severity: e.target.value })}>
              <option value="">All severities</option>
              {PRIORITIES.filter((p) => p !== 'Unclassified').map((p) => (
                <option key={p} value={p}>{p}</option>
              ))}
            </select>
          </div>
          <div>
            <label htmlFor="vuln-status" className={labelCls}>Status</label>
            <select id="vuln-status" className={inputCls} value={status} onChange={(e) => update({ status: e.target.value })}>
              <option value="">All statuses</option>
              {VULN_STATUSES.map((s) => <option key={s} value={s}>{s}</option>)}
            </select>
          </div>
          <div className="flex items-end">
            <button type="submit" className={btnCls}>Apply search</button>
          </div>
        </form>

        {vulns.isPending ? (
          <Loading label="Loading vulnerabilities…" />
        ) : vulns.isError ? (
          <ErrorState message={vulns.error.message} onRetry={() => vulns.refetch()} />
        ) : vulns.data.items.length === 0 ? (
          <EmptyState message="No vulnerability findings match the current filters." />
        ) : (
          <>
            <div className="overflow-x-auto">
              <table className="w-full min-w-[820px] text-sm">
                <thead>
                  <tr className="border-b border-soc-border text-left text-soc-muted">
                    <th className="py-2 pr-3">Severity</th>
                    <th className="py-2 pr-3">Package</th>
                    <th className="py-2 pr-3">CVE</th>
                    <th className="py-2 pr-3">Asset</th>
                    <th className="py-2 pr-3">Installed → Fixed</th>
                    <th className="py-2 pr-3">Status</th>
                    <th className="py-2">Detected</th>
                  </tr>
                </thead>
                <tbody>
                  {vulns.data.items.map((v) => (
                    <tr key={v.id} className="border-b border-soc-border/60 hover:bg-soc-panel2">
                      <td className="py-2 pr-3"><SeverityBadge value={v.severity} /></td>
                      <td className="py-2 pr-3 font-medium">{v.packageName}</td>
                      <td className="py-2 pr-3 font-mono text-xs">{v.cveId ?? '—'}</td>
                      <td className="py-2 pr-3">{v.assetName ?? '—'}</td>
                      <td className="py-2 pr-3">{v.installedVersion ?? '—'} → {v.fixedVersion ?? '—'}</td>
                      <td className="py-2 pr-3"><StatusBadge value={v.status} /></td>
                      <td className="whitespace-nowrap py-2">{formatDateTime(v.detectedAtUtc)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <Pagination
              page={vulns.data.page}
              pageSize={vulns.data.pageSize}
              totalCount={vulns.data.totalCount}
              onPage={(p) => update({ page: String(p) })}
            />
          </>
        )}
      </Card>
    </>
  )
}
