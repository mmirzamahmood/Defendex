# Defendex — Cybersecurity Monitoring & Security Operations Dashboard

Defendex is a defensive security monitoring dashboard for authorized environments and labs.
It consolidates security alerts (Wazuh telemetry), asset/agent posture, vulnerability
findings and analyst incident workflows into one role-secured interface, with auditability
and explainable prioritization. It complements Wazuh; it does not replace it, and it contains
no offensive capability (no exploitation, credential attack, remote shell or unauthorized
scanning).

> Portfolio project. Demo mode runs entirely on synthetic data. Real deployment requires
> authorization, threat modelling, privacy/retention review and validation against the
> deployed Wazuh version.

## Features

- **Dashboard** — alert volume/severity, trends, open incidents, asset health, integration
  health and data-freshness indicators (stale data is shown, never hidden).
- **Alert explorer** — filter/search/paginate by time, priority, status, asset, assignee;
  detail view preserves source severity, source reference and timestamps.
- **Analyst workflow** — acknowledge, assign, annotate, record disposition
  (true/false positive, needs review), create/link incidents. Every action is audited.
- **Incidents** — New → Triage → InProgress → Contained → Resolved → Closed (Reopened with
  reason), linked alerts/assets, append-only activity timeline.
- **Assets & vulnerabilities** — agent inventory/health and vulnerability findings by asset,
  severity, status and age.
- **Reports** — alert summaries and permission-gated, redacted CSV export.
- **Administration & audit** — user/role management, integration health/testing, searchable
  read-only audit trail.
- **Access control** — five roles (Administrator, Security Lead, Security Analyst, Auditor,
  Management Viewer), deny-by-default API authorization, environment scoping.

## Stack

React + TypeScript + Vite + Tailwind CSS · ASP.NET Core Web API (.NET 10) · EF Core ·
ASP.NET Core Identity · SQLite (demo) / SQL Server (production config) ·
Wazuh Indexer + Manager API adapters (server-side) · xUnit · Vitest · GitHub Actions · Docker

Architecture: modular monolith — `Defendex.Api` → `Defendex.Application` → `Defendex.Domain`,
with `Defendex.Infrastructure` (EF Core, Identity, Wazuh) and `Defendex.Worker`
(bounded background synchronization). See `docs/architecture.md` and `docs/decisions/`.

## Run the demo

Prerequisites: .NET 10 SDK, Node 22+.

```bash
# Backend (http://localhost:5080) — creates and seeds a synthetic SQLite demo database
dotnet run --project backend/src/Defendex.Api

# Frontend (http://localhost:5173), in a second terminal
cd frontend && npm install && npm run dev
```

Or with Docker:

```bash
docker compose up --build   # frontend http://localhost:5173, API http://localhost:5080
```

Demo accounts (synthetic demo only — change/disable seeding before any real use):

| Role | Email | Password |
|---|---|---|
| Administrator | admin@defendex.local | Admin!234 |
| Security Lead | lead@defendex.local | Lead!2345 |
| Security Analyst | analyst@defendex.local | Analyst!234 |
| Auditor | auditor@defendex.local | Auditor!234 |
| Management Viewer | viewer@defendex.local | Viewer!234 |

## Connect an authorized Wazuh lab (optional)

Alerts/vulnerabilities come from the Wazuh Indexer (`wazuh-alerts-*`); agent inventory from
the Manager API — see `docs/decisions/ADR-004-wazuh-integration-boundary.md`. Configure via
environment variables / user-secrets (never commit credentials), least-privilege read-only
accounts, TLS validation on:

```bash
Wazuh__Enabled=true
Wazuh__IndexerUrl=https://<indexer-host>:9200
Wazuh__IndexerUsername=<read-only-indexer-user>
Wazuh__IndexerPassword=<secret>
Wazuh__ManagerUrl=https://<manager-host>:55000
Wazuh__ManagerUsername=<least-privilege-api-user>
Wazuh__ManagerPassword=<secret>
```

The worker (`backend/src/Defendex.Worker`) performs bounded, idempotent synchronization.
Live integration must be validated against your pinned Wazuh version; contract tests use
sanitized synthetic fixtures.

## Tests

```bash
dotnet test backend/Defendex.slnx
cd frontend && npm test && npm run build
```

CI (`.github/workflows/ci.yml`) builds and tests both applications on every push/PR.

## Documentation

- `DEVELOPMENT_INSTRUCTIONS.md` — development authority and working rules
- `docs/architecture.md`, `docs/security-guidelines.md`, `docs/development-progress.md`
- `docs/decisions/` — ADRs (stack, auth, demo DB, Wazuh boundary, spec conflicts)
- `samples/synthetic-events/` — synthetic fixture format

## Limitations (honest list)

- Synthetic demo data by default; real Wazuh sync requires an authorized lab and version pinning.
- Demo schema via EF Core `EnsureCreated`; provider migrations are a pre-production task.
- No MFA/OIDC, email notifications, PDF reports or response automation in this release.
- Not a certified security product; production use needs formal security/privacy review.

## Licence

MIT — see `LICENSE`.
