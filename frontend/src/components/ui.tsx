import type { ReactNode } from 'react'

export const inputCls =
  'w-full rounded-md border border-soc-border bg-soc-bg px-3 py-2 text-sm text-soc-text placeholder:text-soc-muted'
export const btnCls =
  'rounded-md bg-sky-600 px-3 py-2 text-sm font-medium text-white hover:bg-sky-500 disabled:cursor-not-allowed disabled:opacity-50'
export const btnGhostCls =
  'rounded-md border border-soc-border bg-soc-panel2 px-3 py-2 text-sm text-soc-text hover:bg-soc-border disabled:cursor-not-allowed disabled:opacity-50'
export const labelCls = 'mb-1 block text-xs font-medium uppercase tracking-wide text-soc-muted'

export function Card({ title, children, action }: { title?: string; children: ReactNode; action?: ReactNode }) {
  return (
    <section className="rounded-xl border border-soc-border bg-soc-panel p-4 shadow-sm">
      {(title || action) && (
        <div className="mb-3 flex items-center justify-between gap-2">
          {title && <h2 className="text-sm font-semibold uppercase tracking-wide text-soc-muted">{title}</h2>}
          {action}
        </div>
      )}
      {children}
    </section>
  )
}

const SEVERITY_STYLES: Record<string, string> = {
  Critical: 'bg-red-500/15 text-red-300 border-red-500/40',
  High: 'bg-orange-500/15 text-orange-300 border-orange-500/40',
  Medium: 'bg-yellow-500/15 text-yellow-200 border-yellow-500/40',
  Low: 'bg-sky-500/15 text-sky-300 border-sky-500/40',
  Informational: 'bg-slate-500/15 text-slate-300 border-slate-500/40',
  Unclassified: 'bg-purple-500/15 text-purple-300 border-purple-500/40',
}

/** Severity is always shown as text, never colour alone. */
export function SeverityBadge({ value }: { value: string }) {
  const cls = SEVERITY_STYLES[value] ?? 'bg-slate-500/15 text-slate-300 border-slate-500/40'
  return (
    <span className={`inline-block rounded-full border px-2 py-0.5 text-xs font-semibold ${cls}`}>
      {value}
    </span>
  )
}

export function StatusBadge({ value }: { value: string }) {
  const good = ['Connected', 'Active', 'Resolved', 'Closed', 'Healthy', 'Success', 'Succeeded']
  const bad = ['Unavailable', 'Disconnected', 'Degraded', 'Failed', 'Inactive']
  const cls = good.includes(value)
    ? 'bg-emerald-500/15 text-emerald-300 border-emerald-500/40'
    : bad.includes(value)
      ? 'bg-red-500/15 text-red-300 border-red-500/40'
      : 'bg-slate-500/15 text-slate-200 border-slate-500/40'
  return (
    <span className={`inline-block rounded-full border px-2 py-0.5 text-xs font-medium ${cls}`}>
      {value}
    </span>
  )
}

export function Loading({ label = 'Loading…' }: { label?: string }) {
  return (
    <p role="status" className="py-8 text-center text-sm text-soc-muted">
      {label}
    </p>
  )
}

export function ErrorState({ message, onRetry }: { message: string; onRetry?: () => void }) {
  return (
    <div role="alert" className="rounded-lg border border-red-500/40 bg-red-500/10 p-4 text-sm text-red-200">
      <p>{message}</p>
      {onRetry && (
        <button type="button" className={`${btnGhostCls} mt-3`} onClick={onRetry}>
          Retry
        </button>
      )}
    </div>
  )
}

export function EmptyState({ message }: { message: string }) {
  return <p className="py-8 text-center text-sm text-soc-muted">{message}</p>
}

export function Pagination({
  page, pageSize, totalCount, onPage,
}: {
  page: number
  pageSize: number
  totalCount: number
  onPage: (page: number) => void
}) {
  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize))
  return (
    <nav aria-label="Pagination" className="mt-4 flex items-center justify-between text-sm text-soc-muted">
      <span>
        Page {page} of {totalPages} · {totalCount} record{totalCount === 1 ? '' : 's'}
      </span>
      <span className="flex gap-2">
        <button type="button" className={btnGhostCls} disabled={page <= 1} onClick={() => onPage(page - 1)}>
          Previous
        </button>
        <button type="button" className={btnGhostCls} disabled={page >= totalPages} onClick={() => onPage(page + 1)}>
          Next
        </button>
      </span>
    </nav>
  )
}

export function PageHeader({ title, subtitle }: { title: string; subtitle?: string }) {
  return (
    <div className="mb-4">
      <h1 className="text-2xl font-bold">{title}</h1>
      {subtitle && <p className="mt-1 text-sm text-soc-muted">{subtitle}</p>}
    </div>
  )
}
