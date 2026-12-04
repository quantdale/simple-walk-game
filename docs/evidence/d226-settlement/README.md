# D-226 Millbrook Settlement — evidence (2026-12-04)

| Lane | Result | Label |
|---|---|---|
| .NET suites | 1,878/1,878 (Domain 165, Infrastructure 255, Application 1,458) | headless-tested |
| Unity C# compile (Shell, Shell.Editor, EditMode, PlayMode) | PASS (`tools/unity/compile-check-no-licence.sh`; fails correctly on an injected error) | compile-checked, NOT a Unity run |
| SettlementArtTests pure-logic subset run outside Unity (arc layers, floor/clamp, arc vs authored SettlementProgression, ledger/hit regions, reduced motion, region map/strings) | 6/6 pass, 17/17 catalog entries resolve to files | headless (outside Unity) |
| Dark-key pocket sweep (Python mirror of the new ArtFringe gate) | worst sprite 2 px (limit 4); settlement sprites 0 | offline |
| EditMode / PlayMode (Xvfb) / editor captures | BLOCKED: exit 198, Unity licence expired (KI-032), see `editmode-run.log` | UNVERIFIED |
| verify-unity-meta / guard suite | PASS (194 metas) / 51 passed | headless |

`settlement-arc-OFFLINE-preview.jpg` is an **offline layer composite** (Python, SettlementSceneView draw order, approximate character placement). It is NOT a Unity capture.
