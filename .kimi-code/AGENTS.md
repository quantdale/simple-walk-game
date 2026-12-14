# Kimi Code Adapter

Follow root [AGENTS.md](../AGENTS.md) as the authoritative guide (Product First, Engineering Second).

Mandatory preflight before any write:
1. `scripts/assert-repo-identity.sh` (exit `86` = wrong repo → STOP).
2. `scripts/writer-lease.sh acquire` (exit `87` = busy → STOP).

For `/goal continue`, reconcile current Git state and any active `.agent/` handoff/prompt against `AGENTS.md`, finish cleanly, and release the lease.
