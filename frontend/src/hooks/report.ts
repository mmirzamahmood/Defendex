import type { AlertReport, KeyCount } from '../types'

/** Tolerate {priority,count} / {status,count} style rows as well as {key,count}. */
export function normalizeKeyCounts(rows: unknown): KeyCount[] {
  if (!Array.isArray(rows)) return []
  return rows.map((r) => {
    const row = r as Record<string, unknown>
    const key = row.key ?? row.priority ?? row.status ?? row.name ?? row.asset ?? row.ruleGroup ?? 'Unknown'
    return { key: String(key), count: Number(row.count ?? 0) }
  })
}

export function normalizeReport(raw: AlertReport): AlertReport {
  return {
    total: raw.total ?? 0,
    byPriority: normalizeKeyCounts(raw.byPriority),
    byStatus: normalizeKeyCounts(raw.byStatus),
    byAsset: normalizeKeyCounts(raw.byAsset),
    byRuleGroup: normalizeKeyCounts(raw.byRuleGroup),
  }
}
