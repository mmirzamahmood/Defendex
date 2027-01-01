# ADR-003: Demo database provider

Status: Accepted (2027-01-01)

Decision: EF Core provider switch (`Database:Provider`). SQLite is the default so a clean
checkout runs the synthetic demo with zero installs (SDS SC-08). SQL Server is the documented
production provider via connection string. Schema is created with EF Core `EnsureCreated`
for the demo; provider-specific migrations are a pre-production task and are not claimed done.

Rationale: reviewer friction kills portfolio demos; the provider switch keeps the production
path honest without pretending migrations exist.
