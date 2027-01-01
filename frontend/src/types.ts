export type Role =
  | 'Administrator'
  | 'SecurityLead'
  | 'SecurityAnalyst'
  | 'Auditor'
  | 'ManagementViewer'

export interface CurrentUser {
  id: string
  email: string
  displayName: string
  roles: Role[]
}

export interface Paged<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
}

export interface AlertItem {
  id: string
  occurredAtUtc: string
  sourceSeverityLevel: number | null
  priority: string
  ruleId: string
  ruleDescription: string
  ruleGroups: string[]
  assetId: string | null
  assetName: string | null
  status: string
  assigneeName: string | null
  disposition: string | null
}

export interface AlertNote {
  id: string
  authorName: string
  body: string
  createdAtUtc: string
}

export interface AlertDetail extends AlertItem {
  sourceAlertId: string | null
  notes: AlertNote[]
  linkedIncidentIds: string[]
}

export interface IncidentItem {
  id: string
  title: string
  summary: string
  severity: string
  status: string
  ownerName: string | null
  createdAtUtc: string
  updatedAtUtc: string
  alertCount: number
  assetCount: number
}

export interface IncidentActivity {
  id: string
  actorName: string
  action: string
  details: string | null
  createdAtUtc: string
}

export interface IncidentDetail extends IncidentItem {
  alerts: AlertItem[]
  assets: AssetItem[]
  activity: IncidentActivity[]
}

export interface AssetItem {
  id: string
  name: string
  platform: string | null
  group: string | null
  connectionState: string
  lastSeenUtc: string | null
  agentVersion: string | null
  openAlertCount: number
  totalAlertCount: number
}

export interface VulnerabilityItem {
  id: string
  assetName: string | null
  packageName: string
  installedVersion: string | null
  fixedVersion: string | null
  cveId: string | null
  severity: string
  status: string
  detectedAtUtc: string
}

export interface DashboardSummary {
  alertsLast24h: number
  criticalOpen: number
  highOpen: number
  openIncidents: number
  affectedAssets: number
  totalAssets: number
  healthyAssets: number
  staleAssets: number
  integrationHealth: string
  lastSyncUtc: string | null
  severityDistribution: { priority: string; count: number }[]
  recentAlerts: AlertItem[]
  recentIncidents: IncidentItem[]
}

export interface AlertTrendPoint {
  date: string
  total: number
  critical: number
  high: number
}

export interface AssignableUser {
  id: string
  displayName: string
  email: string
  roles: Role[]
}

export interface KeyCount {
  key: string
  count: number
}

export interface AlertReport {
  total: number
  byPriority: KeyCount[]
  byStatus: KeyCount[]
  byAsset: KeyCount[]
  byRuleGroup: KeyCount[]
}

export interface AuditEvent {
  id: string
  actorName: string | null
  action: string
  targetType: string | null
  targetId: string | null
  outcome: string
  createdAtUtc: string
}

export interface Integration {
  id: string
  name: string
  type: string
  health: string
  lastSyncUtc: string | null
  lastError: string | null
}

export interface AdminUser {
  id: string
  email: string
  displayName: string
  isActive: boolean
  roles: Role[]
}

export const ALL_ROLES: Role[] = [
  'Administrator',
  'SecurityLead',
  'SecurityAnalyst',
  'Auditor',
  'ManagementViewer',
]

export const PRIORITIES = ['Critical', 'High', 'Medium', 'Low', 'Informational', 'Unclassified']
export const ALERT_STATUSES = [
  'New', 'Acknowledged', 'Assigned', 'Investigating', 'NeedsEscalation',
  'LinkedToIncident', 'Resolved', 'Closed', 'ClosedAsDuplicate',
]
export const DISPOSITIONS = ['TruePositive', 'FalsePositive', 'NeedsReview']
export const INCIDENT_STATUSES = [
  'New', 'Triage', 'InProgress', 'Contained', 'NeedsReview', 'Resolved', 'Closed', 'Reopened',
]
