# Development progress

## 2027-01-01 — Specification review and build

- Reviewed SDS (16 pp) and Development Instruction Set (11 pp); conflicts resolved in
  ADR-005 with SDS as authority. Key finding: Wazuh alerts come from the Indexer, agent
  inventory from the Manager API (ADR-004).
- Phase 1 foundation: repository structure, .NET 10 solution (Api/Application/Domain/
  Infrastructure/Worker + tests), React + TypeScript frontend, docs/ADRs, CI, Docker demo.
- Continued without stopping per owner instruction into the full module set: Identity +
  five roles, synthetic seed, dashboard, alert explorer/triage, incidents, assets,
  vulnerabilities, reports/CSV export, audit, admin/integration health, Wazuh adapters
  (synthetic default; live lab validation pending), worker, backend + frontend tests.

## Known limitations / next

- Validate Wazuh adapters against an authorized lab with a pinned Wazuh version.
- EF Core provider migrations for SQL Server production deployments.
- OIDC/MFA, email notifications, PDF reports, saved filters, performance testing (k6).
- Screenshots from synthetic demo for README.
