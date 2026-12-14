# AGENTS.md — Repository Guide (`quantdale/simple-walk-game`)

This is the authoritative guide for coding agents working in **`quantdale/simple-walk-game`**. Secondary agent files (`CLAUDE.md`, `.kimi-code/AGENTS.md`, etc.) defer here.

---

## Development Philosophy: Product First, Engineering Second

Build an extraordinary walking-powered restoration game — not a checklist of tickets.

1. **Vision over prescription** — Understand the player experience we are after (calm, restorative, rewarding real-world movement) and exercise independent judgment instead of mechanically following exhaustive specs.
2. **Creative autonomy** — Think ambitiously, explore unconventional mechanics and presentation, and make bold creative or implementation decisions without waiting for approval on ordinary choices.
3. **Exceptional design** — Reject generic, cookie-cutter, vibe-coded UI and visuals. Study strong real-world references, commit to a coherent artistic direction, and use original generated assets where valuable so the game has a distinctive identity.
4. **Experience over metrics** — Judge success by actual game feel, atmosphere, clarity, and delight — not by commit count, test count, doc volume, or completed tasks.
5. **Radical transformation** — Nothing in the current implementation is sacred. Freely rewrite, replace, simplify, or remove inadequate systems. Preserve valuable player outcomes, not legacy code.
6. **Product discovery before engineering hardening** — Build, experience, critique, and refine the game rapidly. During isolated creative exploration, skip exhaustive planning docs, regression campaigns, and CI ceremony. Once a strong product direction is established, harden and qualify it without diluting its identity.
7. **Deep independent thinking** — Be relentlessly self-critical. Challenge your own design and architecture choices; never settle for technically acceptable but aesthetically mediocre work.
8. **Efficient autonomy** — Use available tools, reference libraries, image generators, skills, and subagents opportunistically. Parallelize independent work and keep lightweight durable context to prevent context rot.
9. **Quality over quota conservation** — Never compromise meaningful product quality to conserve subscription usage.

*Scope judgment:* Apply this proportionally — do not unnecessarily expand the scope of a routine bug fix or impose an unrequested aesthetic overhaul on unrelated work.

### Experimental Discovery vs. Production Hardening

- **Experimental discovery** (isolated branches/worktrees, prototyping game feel, visual direction, UX flows): move fast, iterate directly on the playable experience, rewrite freely, and skip heavy planning/doc/CI ceremony until the direction earns it.
- **Production integration & hardening** (`main`, saves, activity crediting, release candidates): enforce the domain invariants, persistence/content compatibility, security/privacy rules, and verification gates below.

---

## Repository Identity — Fail Closed

This repository is **`quantdale/simple-walk-game`**. It is **NOT** `quantdale/walk-game`. They share nothing (no state, SHAs, prompts, branches, or push targets).

Before modifying any file, verify identity:

```bash
scripts/assert-repo-identity.sh                                                      # POSIX / Git Bash / CI
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\assert-repo-identity.ps1 # Windows
```

Exit code `86` = wrong repository → **STOP**, touch nothing, report. Never modify or borrow state from `quantdale/walk-game`.

---

## Single-Writer Lease & Worktrees

One writer = one worktree = one branch. Never run concurrent writers in the same checkout.

```bash
scripts/writer-lease.sh acquire    # before first write (exit 87 = busy → STOP)
scripts/writer-lease.sh release    # on completion
scripts/writer-lease.sh status     # inspect
# Windows twin: scripts\writer-lease.ps1 (-Acquire / -Release / -Status)
# New isolated worktree: scripts/new-agent-worktree.sh <campaign> <session-id>
```

Export a stable `SWG_SESSION_ID` for your session. Never pass `--force` to steal a lease (human operator only).

---

## Essential Domain & Production Invariants

Preserve these whenever integrating into production or touching canonical state:

- **Deterministic canonical state:** same inputs + same seed ⇒ same final state; integer-only economy math (no floating-point resources).
- **Exactly-once activity crediting:** durable reward-transaction identity prevents double-crediting or loss across restarts/crashes.
- **Offline-first & atomic persistence:** committed mutations persist atomically before presentation; durable dedup state never outruns durable reward state.
- **Conservative reconciliation:** activity corrections/deletions never drive balances negative or destroy completed world progress (`UnappliedReversalVitality`).
- **Save & content compatibility:** never silently reinterpret persisted fields or remove shipped content IDs without tombstones and `AuthoredContentVersion` updates.
- **Privacy & security:** never commit credentials, tokens, or user health data.

---

## Orientation & Reference Docs

Consult only what is relevant to your task (not a mandatory read-all gate):

| Topic | Document |
|---|---|
| Product & world design | `docs/PRODUCT_SPEC.md`, `docs/WORLD_AND_CONTENT.md`, `docs/UX_DESIGN.md` |
| Architecture & activity pipeline | `docs/TECHNICAL_ARCHITECTURE.md`, `docs/ACTIVITY_PIPELINE.md` |
| Production hardening & safeguards | `docs/AGENT_EXECUTION_GUIDE.md` |
| Machine bootstrap | `ONBOARDING.md` |
| Testing & release gates | `docs/TESTING_AND_RELEASE.md`, `docs/RELEASE_CHECKLIST.md` |
| Roadmap, decisions & status | `README.md`, `docs/ROADMAP.md`, `docs/DECISIONS.md` |

---

## Verification & Git Safety

**Minimum integration / hardening bar:**

```bash
dotnet build SimpleWalkGame.sln
dotnet test
# simulation smoke:
dotnet run --project tools/simulation -- new --save <tmpdir> --seed 7 --at 2026-08-20T08:00:00Z
dotnet run --project tools/simulation -- simulate --save <tmpdir> --days 5 --start 2026-08-20T08:00:00Z
dotnet run --project tools/simulation -- validate --save <tmpdir> --selftest
```

Guard self-tests: `tests/guards/run-guard-tests.sh`. Full local CI parity for release candidates: `scripts/verify-ci-steps.sh`. Report any gate you could not execute as **UNVERIFIED** — never fabricate evidence.

**Git & guard safety:**
- Fetch `origin` and reconcile deliberately before pushing. Exit `88` from `pre-push` means remote advanced unexpectedly (lost-update protection).
- Forbidden without explicit human authorization: `git push --force` / `-f`, `git reset --hard <remote>`, `git clean -fdx`, deleting failing tests to fake green suites, or weakening identity/lease/hook guards.
- Guard exit codes: `86` = identity failure, `87` = writer lease busy, `88` = remote advanced (`pre-push`).

---

## Cross-Project UX, DX, and AX Principles

Cut taglines, helper text, and secondary labels. If a screen needs them to make sense, fix the layout.

Make the best decision that elevates user experience (UX), developer experience (DX), and agent experience (AX) together, without breaking essential safeguards.
