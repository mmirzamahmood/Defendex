# ADR-001: Stack and versions

Status: Accepted (2027-01-01)

Decision: .NET 10 (LTS) ASP.NET Core Web API + EF Core backend in a modular monolith
(Api/Application/Domain/Infrastructure/Worker); React + TypeScript strict + Vite + Tailwind CSS
frontend; React Router, TanStack Query, Recharts; xUnit and Vitest/RTL tests; GitHub Actions CI.
SDK pinned via `global.json` (10.0.100, rollForward latestFeature). Node 22+ for frontend/CI.

Rationale: matches the SDS/DIS stack and the author's existing ASP.NET Core + React profile;
LTS runtime; no microservices without demonstrated need.
