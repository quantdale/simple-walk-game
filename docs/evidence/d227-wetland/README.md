# D-227 East Wetland — evidence (2026-12-04)

| Lane | Result | Label |
|---|---|---|
| Unity C# compile (Shell, Shell.Editor, EditMode, PlayMode incl. the wetland capture test) | PASS (`tools/unity/compile-check-no-licence.sh`) | compile-checked, NOT a Unity run |
| WetlandArtTests pure subset (stages, drainage seep-in + boardwalk, authored landmark/discovery match, crane find + hit sizes, reduced motion, Rowan reuse, region map/strings) + SettlementArtTests pure subset | 13/13 pass (7 wetland + 6 settlement); a mutation makes them fail; 31/31 catalog entries resolve to files | headless (outside Unity) |
| Key sweeps (Python mirror of the ArtFringe gates) | wetland sprites 0 dark-pocket / 0 bright-key px; worst alpha sprite in Resources/Art = 2 (limit 4) | offline |
| EditMode / PlayMode (Xvfb) / editor captures | BLOCKED: Unity licence expired (KI-032) | UNVERIFIED |
| verify-unity-meta / guard suite | PASS (208 metas) / 51 passed | headless |

`wetland-arc-OFFLINE-preview.jpg` is an **offline layer composite** (Python, WetlandSceneView draw order, approximate figure scaling). It is NOT a Unity capture.
