# Production Hardening & Domain Safeguards

> **Philosophy:** Root [AGENTS.md](../AGENTS.md) is the authoritative guide (**Product First, Engineering Second**). During isolated **experimental discovery**, iterate rapidly on game feel, visual identity, and UX without heavy planning or CI ceremony. Use this guide when **hardening and integrating** changes into production (`main`), saves, activity crediting, or release candidates.

---

## 1. Architectural Boundaries (Production)

When hardening systems for production, keep core state clean and testable:

- Pure C# domain logic separated from Unity presentation.
- Canonical state owned outside Unity scene objects; platform adapters behind interfaces.
- Durable stable IDs, injected clock/RNG, versioned atomic persistence, and explicit content definitions separate from runtime state.

Nothing about existing code is sacred — freely refactor or replace weak subsystems as long as these boundaries hold at integration time.

---

## 2. Activity, Persistence & Time Safeguards

### Activity integrity
Changes touching activity ingestion or reward conversion must preserve:
- Idempotent, exactly-once crediting via durable transaction identity (safe across retries, crashes, overlapping queries, late records, and corrections).
- Durable dedup state never advancing ahead of durable reward state.
- Versioned conversion rules and conservative reconciliation (`UnappliedReversalVitality` rather than negative balances or lost world progress).

### Persistence & schema safety
Changes to persisted fields/schemas in production require:
- Explicit schema version / `ISaveMigration` handling and migration test coverage.
- Never silently reinterpreting an existing persisted field or overwriting the last recoverable save before migration/validation succeeds.

### Authored content compatibility (D-059)
Canonical state fails closed on unknown content IDs:
- Prefer keeping stable IDs (renaming display title keys is free; renaming IDs breaks saves).
- Retiring a shipped ID requires a `ContentTombstone(id, reason, retiredInContentVersion)` (non-empty reason; retired items grant nothing) and bumping `AuthoredContentVersion`.
- Run `scripts/verify-content-compatibility.sh` before integrating content changes to `main`.
- Distinguish the two version axes: `SchemaVersions` (payload wire format, migrated via `ISaveMigration`) vs. `AuthoredContentVersion` (authored content graph, never migrated).

### Time & canonical randomness
- Use injected time in domain logic; test edge cases (zero/long elapsed time, backward clock, timezone shift, repeated resume) when hardening offline progression.
- Canonical randomness must use persisted deterministic seeds/state (no save/reload rerolls or UI-driven reward rolls).
- **Dormant RNG note (D-057):** `DeterministicRng` is persisted and tested, but currently has no production consumer (`StartNewGame(seed)` does not yet alter canonical outcomes). Do not invent a random mechanic just to justify it; if you add the first canonical consumer, add an end-to-end save/load determinism test.

---

## 3. Attention-Budget & UX Check

When designing or critiquing mechanics, favor calm, meaningful play over chores:
- Does it punish rest or time away, or create repetitive claiming busywork? If so, simplify or automate it.
- For production screens, cover loading, empty, error, offline, restart/re-entry, accessibility semantics, and reduced-motion states.

---

## 4. Verification Vocabulary & Release Evidence

Use honest, precise status language when reporting verification:

- **implemented** — code exists
- **automated verified** — named automated tests passed
- **runtime verified** — exercised in the actual runtime
- **device verified** — tested on named physical hardware
- **unverified** — not executed yet (never claim green without running it)

For production integration, run the commands in `AGENTS.md` (and `scripts/verify-ci-steps.sh` / `docs/RELEASE_CHECKLIST.md` for release candidates). High-risk failure paths (interrupted save, duplicate activity, permission denied, invalid content, migration failure) should be tested before shipping.

---

## 5. Incident Prevention & Blockers

Repository identity (`scripts/assert-repo-identity.{sh,ps1}`, exit `86`), single-writer leases (`scripts/writer-lease.{sh,ps1}`, exit `87`), and lost-update `pre-push` checks (exit `88`) are mandatory — see `AGENTS.md` for commands and recovery rules.

When you hit a genuine environment blocker (e.g., missing Unity/device or hosted CI outage):
1. Log it in `docs/KNOWN_ISSUES.md` (operator items under "Needs Michael" if applicable).
2. Never bypass leases, hooks, or integrity checks; report unverifiable gates honestly as **UNVERIFIED**.
3. Use safe local verification and continue unblocked work.
