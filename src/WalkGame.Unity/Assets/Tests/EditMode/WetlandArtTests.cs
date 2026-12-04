using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Profiling;
using WalkGame.Application.ReadModels;
using WalkGame.Domain.Projects;
using WalkGame.Domain.Regions;
using WalkGame.Shell.Presentation;

namespace WalkGame.Shell.Tests
{
    /// <summary>D-227: East Wetland mapping (landmark stage → ground plates, drainage seep-in, boardwalk), Rowan reuse,
    /// crane find, reduced motion, map wiring and texture budget.</summary>
    public sealed class WetlandArtTests
    {
        private static PresentationAssetResolver<string> Shipped()
        {
            var d = new DictionaryAssetCatalog<string>();
            foreach (var kv in WetlandArt.CatalogEntries()) d.Add(kv.Key, kv.Value);
            return new PresentationAssetResolver<string>(d);
        }
        private static LandmarkPresentation Lm(string stage, params WorldViewReadModel.ProjectVisual[] props) =>
            new LandmarkPresentation(WetlandArt.LocationId, "East Wetland", WetlandArt.LocationId + "@" + stage, null, true, true, false,
                new[] { WetlandArt.RowanId }, props);
        private static WorldViewReadModel.ProjectVisual P(string id, ProjectStatus s, int k = 0, int n = 1) =>
            new WorldViewReadModel.ProjectVisual(id, WetlandArt.LocationId, s, k, n);

        [Test] public void Ground_plates_follow_the_authored_landmark_stages()
        {
            var r = WetlandArt.Map(Lm("ruined"), Shipped());
            Assert.AreEqual(0, r.StageIndex); Assert.AreEqual(0f, r.WaterShare); Assert.AreEqual(0f, r.SedgeShare); Assert.AreEqual(0f, r.FlourishShare);
            Assert.AreEqual(WetlandArt.GroundDrained, r.GroundDrained); Assert.IsNull(r.Boardwalk); Assert.IsFalse(r.CranesPresent);
            var s = WetlandArt.Map(Lm("stabilized"), Shipped());
            Assert.AreEqual(1f, s.WaterShare); Assert.AreEqual(0f, s.SedgeShare); Assert.AreEqual(WetlandArt.GroundWater, s.GroundWater);
            var f = WetlandArt.Map(Lm("functional"), Shipped());
            Assert.AreEqual(1f, f.SedgeShare); Assert.AreEqual(0f, f.FlourishShare); Assert.AreEqual(WetlandArt.GroundSedges, f.GroundSedges);
            var fl = WetlandArt.Map(Lm("flourishing"), Shipped());
            Assert.AreEqual(1f, fl.FlourishShare); Assert.IsTrue(fl.CranesPresent); Assert.AreEqual(WetlandArt.GroundFlourishing, fl.GroundFlourishing);
            Assert.AreEqual(2, WetlandArt.Map(Lm("restored"), Shipped()).StageIndex, "Restored is not authored here: reads as sedge banks");
            Assert.AreEqual(0, WetlandArt.Map(Lm("sparkly"), Shipped()).StageIndex, "unknown stage falls back to drained");
        }

        [Test] public void Water_seeps_back_while_the_drainage_is_built_and_the_boardwalk_follows_its_project()
        {
            Assert.AreEqual(0f, WetlandArt.Map(Lm("ruined", P(WetlandArt.DrainageId, ProjectStatus.Available, 0, 3)), Shipped()).WaterShare);
            float w0 = WetlandArt.Map(Lm("ruined", P(WetlandArt.DrainageId, ProjectStatus.Active, 0, 3)), Shipped()).WaterShare;
            float w2 = WetlandArt.Map(Lm("ruined", P(WetlandArt.DrainageId, ProjectStatus.Active, 2, 3)), Shipped()).WaterShare;
            Assert.Greater(w0, 0f); Assert.Greater(w2, w0); Assert.Less(w2, 1f);
            Assert.AreEqual(1f, WetlandArt.Map(Lm("stabilized", P(WetlandArt.DrainageId, ProjectStatus.Completed)), Shipped()).WaterShare);
            Assert.IsNull(WetlandArt.Map(Lm("stabilized", P(WetlandArt.BoardwalkId, ProjectStatus.Active, 1, 1)), Shipped()).Boardwalk);
            Assert.AreEqual(WetlandArt.BoardwalkLayer, WetlandArt.Map(Lm("stabilized", P(WetlandArt.BoardwalkId, ProjectStatus.Completed)), Shipped()).Boardwalk);
        }

        [Test] public void Stage_mapping_matches_the_authored_wetland_landmark_and_chain()
        {
            var c = WalkGame.Application.Content.Region1Catalog.Create();
            var lm = c.Landmarks.Single(l => l.Id.Value == WetlandArt.LocationId);
            Assert.AreEqual(WetlandArt.DrainageId, lm.Stages.Single(s => s.Stage == RestorationStage.Stabilized).UnlockedByProjectId);
            Assert.AreEqual(WetlandArt.SedgesId, lm.Stages.Single(s => s.Stage == RestorationStage.Functional).UnlockedByProjectId);
            Assert.AreEqual(WetlandArt.IsletsId, lm.Stages.Single(s => s.Stage == RestorationStage.Flourishing).UnlockedByProjectId);
            foreach (var s in lm.Stages) Assert.Greater(WetlandArt.StageIndex(s.Stage), 0, s.Stage.ToString());
            var crane = c.Discoveries.Single(d => d.Id.Value == WetlandArt.DiscoveryId);
            Assert.AreEqual(WetlandArt.IsletsId, crane.UnlockedByProjectId, "the crane find unlocks with the islets = when the cranes appear");
        }

        [Test] public void Crane_find_is_optional_and_hits_are_thumb_sized()
        {
            Assert.IsFalse(WetlandArt.CranesTappable(false, 3));
            Assert.IsFalse(WetlandArt.CranesTappable(true, 2));
            Assert.IsTrue(WetlandArt.CranesTappable(true, 3));
            Assert.IsTrue(WetlandArt.CranesGlow(true, 3, reviewed: false));
            Assert.IsFalse(WetlandArt.CranesGlow(true, 3, reviewed: true));
            float cy = WetlandArt.CranesFeetY - 0.03f;
            Assert.AreEqual(WetlandTarget.Cranes, WetlandArt.HitTest(WetlandArt.CranesX, cy, true, true, true));
            Assert.AreEqual(WetlandTarget.Boardwalk, WetlandArt.HitTest(WetlandArt.CranesX, cy, true, false, true));
            Assert.AreEqual(WetlandTarget.Marsh, WetlandArt.HitTest(WetlandArt.CranesX, cy, true, false, false));
            Assert.AreEqual(WetlandTarget.Rowan, WetlandArt.HitTest(WetlandArt.RowanX, 0.85f, true, false, false));
            Assert.AreEqual(WetlandTarget.Marsh, WetlandArt.HitTest(WetlandArt.RowanX, 0.85f, false, false, false));
            Assert.AreEqual(WetlandTarget.Sluice, WetlandArt.HitTest(0.25f, 0.36f, false, false, false));
            foreach (var r in WetlandArt.TapRegions)
            {
                Assert.GreaterOrEqual((r.x1 - r.x0) * 720f, 48f, r.target.ToString());
                Assert.GreaterOrEqual((r.y1 - r.y0) * 1280f, 48f, r.target.ToString());
            }
        }

        [Test] public void Reduced_motion_stills_cranes_and_glow()
        {
            Assert.AreEqual(0f, WetlandArt.CranesBob(1.3f, true));
            Assert.AreNotEqual(WetlandArt.CranesBob(0.4f, false), WetlandArt.CranesBob(1.6f, false));
            Assert.AreEqual(WetlandArt.GlowAlpha(0f, true), WetlandArt.GlowAlpha(1.4f, true));
        }

        [Test] public void Rowan_reuses_the_canopy_art_and_content_sends_her_to_the_wetland()
        {
            var keys = WetlandArt.CatalogEntries();
            Assert.AreEqual(CanopyGroveArt.ResourceFolder + CanopyGroveArt.RowanBody, keys[WetlandArt.RowanId]);
            foreach (var e in CanopyGroveArt.RowanExpressions)
                Assert.AreEqual(CanopyGroveArt.ResourceFolder + "portrait_rowan_" + e, keys["portrait." + WetlandArt.RowanId + "@" + e]);
            var rowan = WalkGame.Application.Content.Region1Characters.All.Single(c => c.Id == WetlandArt.RowanId);
            Assert.IsTrue(rowan.Appearances.Any(a => a.LocationId == WetlandArt.LocationId && a.AfterProjectId == WetlandArt.DrainageId),
                "content moves Rowan to the wetland after the drainage");
        }

        [Test] public void Region_map_opens_the_wetland_as_a_painted_place()
        {
            Assert.IsTrue(RegionArt.IsPaintedPlace(WetlandArt.LocationId));
            Assert.IsTrue(RegionArt.TryPin(WetlandArt.LocationId, out var x, out var y));
            Assert.Greater(x, 0f); Assert.Greater(y, 0f);
            Assert.AreEqual("Walk to the East Wetland", PlayerStrings.T("world.goWetland"));
            Assert.AreEqual("Watch the cranes on the islet", PlayerStrings.T("world.cranes"));
        }

        [Test] public void Every_wetland_layer_exists_and_fits_its_texture_budget()
        {
            long bytes = 0;
            var names = WetlandArt.CatalogEntries().Values.Where(v => !v.Contains("/")).Distinct().ToArray();
            Assert.AreEqual(6, names.Length);
            foreach (var name in names)
            {
                var tex = Resources.Load<Texture2D>(WetlandArt.ResourceFolder + name);
                Assert.IsNotNull(tex, name);
                Assert.AreEqual(1, tex.mipmapCount, name);
                Assert.AreEqual(0, tex.width % 4, name); Assert.AreEqual(0, tex.height % 4, name);
                bytes += Profiler.GetRuntimeMemorySizeLong(tex);
            }
            Debug.Log("D227_TEXTURE_BYTES " + bytes);
            Assert.LessOrEqual(bytes, 22L * 1024 * 1024, "editor DXT estimate ≤ 22 MB (device ASTC ≤ 12 MB)");
        }

        [Test] public void The_view_draws_what_the_presentation_says()
        {
            var go = new GameObject("wetland");
            try
            {
                var v = go.AddComponent<WetlandSceneView>(); v.Build(); v.ReducedMotion = true;
                v.Show(Lm("ruined"));
                Assert.AreEqual(0f, v.WaterAlpha); Assert.IsFalse(v.CranesVisible); Assert.IsFalse(v.BoardwalkShown); Assert.IsFalse(v.Glow.enabled);
                v.SetDiscovery(true, false); Assert.IsFalse(v.Glow.enabled, "drained: no cranes yet");
                v.Show(Lm("stabilized", P(WetlandArt.BoardwalkId, ProjectStatus.Completed)));
                Assert.AreEqual(1f, v.WaterAlpha); Assert.AreEqual(0f, v.SedgeAlpha); Assert.IsTrue(v.BoardwalkShown);
                v.Show(Lm("functional")); Assert.AreEqual(1f, v.SedgeAlpha); Assert.IsFalse(v.CranesVisible);
                v.Show(Lm("flourishing"));
                Assert.AreEqual(1f, v.FlourishAlpha); Assert.IsTrue(v.CranesVisible); Assert.IsTrue(v.CranesTappable); Assert.IsTrue(v.Glow.enabled);
                v.SetDiscovery(true, true); Assert.IsFalse(v.Glow.enabled); Assert.IsTrue(v.CranesTappable);
                Assert.IsEmpty(v.MissingKeys);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test] public void Rowan_idles_with_cut_out_parts_and_rests_under_reduced_motion()
        {
            var go = new GameObject("wetland-idle");
            try
            {
                var v = go.AddComponent<WetlandSceneView>(); v.Build();
                Assert.AreEqual(2, v.RowanPartsList.Count, "Rowan body + head from the Canopy Grove art");
                var head = v.RowanPartsList.Single(p => p.name.EndsWith("head")).t;
                v.ReducedMotion = false; v.Tick(0.9f);
                Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(0f, head.localEulerAngles.z)), 0.05f, "idle moves Rowan's head");
                v.ReducedMotion = true; v.Tick(2.1f);
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(0f, head.localEulerAngles.z)), 1e-3f, "reduced motion: at rest");
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
