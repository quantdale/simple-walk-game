# D-228 Ridge Observatory — evidence (2026-12-04)

| Lane | Result | Label |
|---|---|---|
| Unity C# compile (Shell, Shell.Editor, EditMode, PlayMode incl. the observatory capture test) | PASS (`tools/unity/compile-check-no-licence.sh`) | compile-checked, NOT a Unity run |
| ObservatoryArtTests pure subset (arc from stages + rig, dome fade-in, authored landmark/chain/find match, star chart find on the dome + hit sizes, reduced motion, Eli expressions vs authored lines, region map/strings) + Wetland and Settlement pure subsets | 20/20 pass (7 observatory + 7 wetland + 6 settlement); 41/41 catalog entries + 2 Eli parts resolve to files | headless (outside Unity) |
| Key sweeps (Python mirror of the ArtFringe gates) | observatory sprites 0 dark-pocket / 0 bright-key px; worst alpha sprite in Resources/Art = 2 (limit 4) | offline |
| EditMode / PlayMode (Xvfb) / editor captures | BLOCKED: Unity licence expired (KI-032) | UNVERIFIED |
| verify-unity-meta / guard suite / .NET | PASS (218 metas) / 51 passed / 1,878 passed | headless |

`observatory-arc-OFFLINE-preview.jpg` is an **offline layer composite** (Python, ObservatorySceneView placements and draw order). It is NOT a Unity capture.
