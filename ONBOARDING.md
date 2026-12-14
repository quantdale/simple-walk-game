# Fresh-machine onboarding

This is the canonical bootstrap entry point for a new workstation or a fresh coding-agent environment. Complete this document before implementation work. The objective is a reproducible machine that can build, test, inspect, and operate this repository without rediscovering tooling mid-campaign.

## 1. Preflight rule

1. Clone the repository and enter its root.
2. Confirm repository identity (`scripts/assert-repo-identity.sh` or `scripts\assert-repo-identity.ps1`) and fetch `origin/main`.
3. Read `AGENTS.md` (the authoritative repository guide — **Product First, Engineering Second**). Consult `README.md` or domain docs in `docs/` as needed for your task.
4. Install/verify the machine prerequisites below and restore dependencies from lockfiles/pins.
5. For production integration or hardening work, run the baseline validation commands in §6. For isolated experimental discovery on a branch/worktree, get the project building/running quickly and defer full release-gate ceremony until hardening.

Credentials, API keys, signing material, account logins, licensed assets, and other secrets are machine/user responsibilities. Never commit them.

## 2. Supported host and prerequisites

**Primary host:** Cross-platform .NET for the deterministic headless core. Unity 6 LTS is required only when executing the presentation/runtime campaign.

**Required machine tools**
- Git
- **.NET SDK satisfying the pin in `global.json`** (baseline `9.0.100`, `rollForward: latestFeature`, `allowPrerelease: false`) — see below
- PowerShell and/or Bash for repository guard scripts

**Task-dependent / optional tools**
- Unity 6 LTS editor for the next presentation/runtime campaign
- Android Studio/SDK/JDK for Android device integration
- macOS/Xcode for iOS/HealthKit integration

**Resolving the pinned SDK.** The toolchain is pinned in `global.json` at the repository
root. `rollForward: latestFeature` means: any .NET 9 SDK on a feature band **>= 1** is
acceptable (9.0.100, 9.0.300, …), and a different major/minor is refused with an explicit
message. Preview SDKs are excluded. Inside the checkout, `dotnet --version` reports the
SDK the pin resolves to; outside it, `dotnet --list-sdks` shows what is installed. If the
build fails with "requested SDK version not found", install a .NET 9 SDK (9.0.100 or any
later 9.0.x) — do not edit `global.json` to fit whatever happens to be installed, and do
not change `.github/workflows/ci.yml` without `global.json`, because CI installs the pin
via `global-json-file` and `scripts/verify-ci-steps.sh` asserts that the two still agree.


## 3. Agent setup

- Load repository instructions before acting. Prefer committed repository state over chat history.
- Repository-local skills: `goal`.
- Discover and use committed agent adapter/config directories in-place; do not duplicate them globally unless the harness cannot load repository-local configuration.
- Relevant committed agent surfaces: `.agent/`, `.agents/`, `.claude/`, `.githooks/`, `.kimi-code/`, `.opencode/`, `.repo-identity.json`.
- MCP policy: No root `.mcp.json` is committed. Do not replace the repository's deterministic CLI/simulation and guard rails with generic automation.
- Keep diagnostic/documentation MCPs narrow. An MCP does not grant architecture, publishing, production, or gate-bypass authority.
- Authenticate GitHub and coding-agent CLIs separately on the machine. Never store tokens in tracked files.

## 4. Bootstrap

```bash
dotnet --version                                  # must resolve via global.json (a 9.0.x SDK)
dotnet --list-sdks                                # installed SDKs, if the above refuses
dotnet restore SimpleWalkGame.sln
./scripts/assert-repo-identity.sh
```

Package versions are pinned centrally in `Directory.Packages.props`; `dotnet restore`
reads them from there, so do not add a `Version` attribute to any `PackageReference`
(NETSDK1206). Shared compiler settings live in `Directory.Build.props` (and
`src/Directory.Build.props` for the production layers' C# 9.0 pin) — declare new
settings there rather than per project, so there is exactly one declarations site.

Before any write session, obey the repository's single-writer lease/worktree rules. Missing Unity must remain an explicit environment blocker for Unity-specific milestones.


## 5. Editor/LSP baseline

Use Roslyn/C# language support against the solution. For Unity work, use Unity-aware C# project generation but keep the domain layer engine-free.

The editor is optional; reliable language diagnostics are not.

## 6. Baseline verification

```bash
dotnet build SimpleWalkGame.sln
dotnet test SimpleWalkGame.sln
./tests/guards/run-guard-tests.sh
```

Because hosted CI is blocked (KI-001), the **release gate itself** is only reproducible
locally. Reproduce it the same way CI does — every `run:` step of
`.github/workflows/ci.yml`, in order:

```bash
scripts/verify-ci-steps.sh
```

That includes the pacing-evidence, save-growth, content-drift, coverage-floor and
dependency-health gates. Skipping it means committing without executing the gate the
repository claims is green; the D-049 property ("the workflow file is the single source of
truth") only holds if somebody runs the thing that reads the workflow file.

For a release candidate specifically, work from `docs/RELEASE_CHECKLIST.md` and assemble the
evidence package rather than typing one:

```bash
scripts/assemble-release-evidence.sh --output <dir>
```

A fresh machine is **development-ready** when all applicable non-external gates pass. Hardware/device/signing/account gates may remain explicitly blocked when repository state already classifies them that way.

## 7. Fresh-agent instruction

> Read `AGENTS.md` first (Product First, Engineering Second) and use `ONBOARDING.md` to verify prerequisites and pinned tooling. Confirm repository identity before writing, distinguish rapid product discovery from production hardening, and report any unexecuted gates honestly as UNVERIFIED rather than bypassing them.
