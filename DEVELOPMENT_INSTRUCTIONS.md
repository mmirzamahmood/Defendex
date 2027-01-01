# Defendex — Development Instructions

Authority order: (1) Defendex Software Development Specification (SDS) for requirements,
(2) this file for development practice. Where an earlier instruction set conflicts with the
SDS, the SDS wins and the conflict is recorded in `docs/decisions/`.

## Mission and boundaries

Defendex is a defensive cybersecurity monitoring and analyst-workflow dashboard for
authorized environments and labs. It is not an offensive tool: no exploitation, credential
attack, persistence/evasion, remote shell, destructive response, or unauthorized scanning.
Use synthetic data in development, screenshots, fixtures and issues. Never commit real logs,
hostnames, usernames, IPs, tokens, certificates or production configuration.

## Stack (pinned at Phase 1)

- Frontend: React + TypeScript (strict) + Vite + Tailwind CSS, React Router, TanStack Query, Recharts
- Backend: ASP.NET Core Web API (.NET 10 LTS), C#, EF Core, ASP.NET Core Identity (cookie auth)
- Database: SQLite for zero-install demo; SQL Server for production configuration (provider switch)
- Telemetry: Wazuh Indexer (alerts/vulnerabilities) + Wazuh Manager API (agents), server-side only
- Tests: xUnit (backend), Vitest + React Testing Library (frontend), GitHub Actions CI
- Delivery: Docker / Docker Compose for demo

## Architecture rules

- Modular monolith: `Defendex.Api` (thin controllers) → `Defendex.Application` (use cases, DTOs)
  → `Defendex.Domain` (entities, enums, workflow rules); `Defendex.Infrastructure` (EF Core,
  Identity, Wazuh adapters); `Defendex.Worker` (bounded background synchronization).
- Browser never talks to Wazuh and never receives integration credentials.
- Deny-by-default authorization at the API; resource/environment scope on every query/command.
  Hiding UI controls is not security.
- Preserve source severity separately from Defendex priority (versioned mapping policy).
  Preserve source timestamps and references; never silently rewrite source events.
- Idempotent ingestion: stable source ID or deterministic dedup fingerprint, SyncRun records,
  checkpoints, bounded retries with backoff, visible stale/degraded states.
- Problem Details (RFC 9457) errors with correlation ID; no stack traces or secrets in responses/logs.
- DTOs at API boundary; async I/O; pagination on lists; UTC storage, configured-timezone display.

## Roles (SDS)

Administrator, SecurityLead, SecurityAnalyst, Auditor, ManagementViewer (aggregate only).
Incident states: New, Triage, InProgress, Contained, Resolved, Closed, Reopened;
Close/Reopen require a reason; activity history is append-only.

## Working rules for AI-assisted development

1. Inspect existing code/docs before changing anything; explain the plan for each increment.
2. Work incrementally; build and run relevant tests after every increment; fix regressions.
3. No fabricated implementation: no placeholder presented as working, no fake success
   responses, no hardcoded dashboard statistics, no hardcoded credentials, no unexplained TODOs.
   Mock/synthetic data only in clearly identified demo/test paths.
4. Document significant decisions as ADRs in `docs/decisions/`; keep
   `docs/development-progress.md` current.
5. A feature is done only when: requirements implemented, validation + authorization included,
   tests pass, build clean, error handling present, docs updated, verified in the running app.
6. Never claim a Wazuh integration works until tested against an authorized lab; contract
   tests use sanitized synthetic fixtures.
