# ADR-004: Wazuh integration boundary (two upstream sources)

Status: Accepted (2027-01-01)

Context: In Wazuh 4.x, alert documents live in the Wazuh Indexer (OpenSearch,
`wazuh-alerts-*`, HTTPS 9200) and vulnerability state in indexer state indices, while the
Wazuh Manager API (HTTPS 55000, JWT) serves agents, groups, rules and RBAC. A single
"GetAlerts from the Wazuh API" client would therefore not work against a real deployment.

Decision: two server-side adapters behind interfaces — Indexer client (read-only search,
least-privilege indexer user) for alerts/vulnerabilities and Manager client for agent
inventory/health — feeding one normalized ingestion pipeline with dedup fingerprints,
SyncRun records and checkpoints. A synthetic adapter implements the same contract for demo
mode. Credentials come from environment/secret storage only, TLS validation stays on, and
the integration is disabled by default. Real-lab validation against a pinned Wazuh version
is required before claiming live integration; contract tests use sanitized synthetic fixtures.
