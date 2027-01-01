# Security guidelines

- Defensive-only: monitor systems you own or are explicitly authorized to monitor. No
  exploitation, credential attack, evasion/persistence, remote shell, destructive response
  or unauthorized scanning — in code, tests or docs.
- Secrets server-side only (environment/user-secrets/secret store); never in the repo,
  frontend bundle, logs, API responses or screenshots. Rotate integration credentials.
- Least privilege everywhere: five-role policy model, environment scoping, read-only Wazuh
  accounts, restricted database/network access in production.
- HTTPS in hosted deployments; Secure/HttpOnly/SameSite cookies; rate-limit login, export
  and integration-test endpoints; validate/encode all user- and source-controlled text;
  parameterized data access; safe errors without stack traces or topology.
- Privacy: hostnames/IPs/usernames are sensitive. Minimize stored fields, restrict raw
  payload access, redact exports, define retention with the data owner, synthetic data in
  all public material.
- Audit sensitive actions (actor, action, target, outcome, correlation ID); audit records
  are append-only for ordinary operations.
- Demo seed accounts/passwords are for local synthetic demo only; disable seeding and change
  credentials before any real deployment. Production requires formal security review.
