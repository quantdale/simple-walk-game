# CLAUDE.md

Read and follow [AGENTS.md](./AGENTS.md) as the single authoritative guide for this repository (`quantdale/simple-walk-game`).

Key reminders before any write:
- Verify repository identity: `scripts/assert-repo-identity.sh` (or `scripts\assert-repo-identity.ps1`). Exit `86` = STOP.
- Acquire the single-writer lease (`scripts/writer-lease.sh acquire` / `scripts\writer-lease.ps1 -Acquire`) in an isolated worktree.
- Follow the **Product First, Engineering Second** philosophy in `AGENTS.md`, distinguishing rapid product discovery from production hardening.
