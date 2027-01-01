# ADR-002: Authentication and authorization

Status: Accepted (2027-01-01)

Decision: ASP.NET Core Identity with cookie authentication for the same-site SPA + API
(HttpOnly, SameSite=Lax, Secure outside Development, CSRF-aware configuration, rate-limited
login). Five SDS roles: Administrator, SecurityLead, SecurityAnalyst, Auditor,
ManagementViewer. Policy-based authorization plus environment scope on every query/command;
ManagementViewer sees aggregates only. Demo seed users exist only when demo seeding is enabled
and are documented as demo-only. OIDC/MFA deferred to a later increment.

Rationale: SDS allowed Identity or OIDC; Identity keeps the demo self-contained while the
policy model carries over to an external IdP.
