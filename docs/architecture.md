# Architecture

Modular monolith, layered:

```
React + TypeScript SPA (frontend/)
        │ HTTPS REST /api/v1 (cookie auth)
ASP.NET Core API (backend/src/Defendex.Api)        — thin controllers, policies, Problem Details
        │
Application (Defendex.Application)                 — use-case services, DTOs, validation
        │
Domain (Defendex.Domain)                           — entities, enums, priority mapping, workflow rules
Infrastructure (Defendex.Infrastructure)           — EF Core, Identity, Wazuh adapters, seeding
Worker (Defendex.Worker)                           — bounded background synchronization
        │
SQLite (demo) / SQL Server (production)   ·   Wazuh Indexer (alerts) + Manager API (agents)
```

Rules: browser never contacts Wazuh or holds its credentials; deny-by-default authorization
with environment scope; source severity preserved separately from Defendex priority
(mapping policy v1, ADR-005); idempotent ingestion via dedup fingerprint + SyncRun +
checkpoint; UTC storage; audit on sensitive actions; stale/degraded upstream state is
surfaced in the UI. Decisions: `docs/decisions/`.
