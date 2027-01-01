# Defendex Web

React + TypeScript (strict) frontend for Defendex, the defensive cybersecurity
monitoring & security operations dashboard. Dark SOC theme, Tailwind CSS v4,
React Router, TanStack Query and Recharts. All data comes from the ASP.NET Core
API — no hardcoded statistics.

## Run

```bash
npm install
cp .env.example .env   # optional; defaults to http://localhost:5080
npm run dev            # http://localhost:5173
```

The API must be running (default `http://localhost:5080`) with cookie auth and
CORS allowing `http://localhost:5173`. Demo accounts are listed on the login
page (synthetic data only).

## Verify

```bash
npm run build   # tsc -b && vite build
npm test        # vitest run
npm run lint    # oxlint
```

## Structure

- `src/app` — auth context, layout shell
- `src/features/*` — login, dashboard, alerts, incidents, assets,
  vulnerabilities, reports, audit, admin
- `src/services/api.ts` — central API client (credentials, ProblemDetails)
- `src/components/ui.tsx` — shared badges, states, pagination
- `src/types.ts` — API contract types and role/status constants
