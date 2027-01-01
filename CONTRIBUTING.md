# Contributing

Read `DEVELOPMENT_INSTRUCTIONS.md` first — it is the development authority; the SDS is the
requirements authority.

- Branch from `main`: `feature/<name>`, `bugfix/<name>`. Open a pull request; CI must pass.
- Commits: `feat: ...`, `fix: ...`, `test: ...`, `docs: ...`, `refactor: ...`.
- Every change: validation + authorization where applicable, tests, docs updated, no secrets
  or real telemetry (synthetic fixtures only), no placeholder presented as working.
- Significant decisions need an ADR in `docs/decisions/`.
