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
    /// <summary>D-228: Ridge Observatory mapping (landmark stage + calibrated rig → four-step arc, dome refit fade-in),
    /// Eli's cut-out and portraits, the dome star chart find, reduced motion, map wiring and texture budget.</summary>
    public sealed class ObservatoryArtTests
    {
        private static PresentationAssetResolver<string> Shipped()
        {
            var d = new DictionaryAssetCatalog<string>();
            foreach (var kv in ObservatoryArt.CatalogEntries()) d.Add(kv.Key, kv.Value);
            return new PresentationAssetResolver<string>(d);
        }
        private static LandmarkPresentation Lm(string stage, params WorldViewReadModel.ProjectVisual[] props) =>
            new LandmarkPresentation(ObservatoryArt.LocationId, "Ridge Observatory", ObservatoryArt.LocationId + "@" + stage, null, true, true, false,
                new[] { ObservatoryArt.EliId }, props);
        private static WorldViewReadModel.ProjectVisual P(string id, ProjectStatus s, int k = 0, int n = 1) =>
            new WorldViewReadModel.ProjectVisual(id, ObservatoryArt.LocationId, s, k, n);

        [Test] public void Arc_follows_the_authored_stages_and_the_calibrated_rig()
        {
            var r = ObservatoryArt.Map(Lm("ruined"), Shipped());
            Assert.AreEqual(0, r.Arc); Assert.AreEqual(0f, r.WorkingShare); Assert.AreEqual(0f, r.RestoredShare); Assert.IsNull(r.Rig);
            Assert.AreEqual(ObservatoryArt.GroundAbandoned, r.GroundAbandoned);
            var f = ObservatoryArt.Map(Lm("functional"), Shipped());
            Assert.AreEqual(1, f.Arc); Assert.AreEqual(1f, f.WorkingShare); Assert.AreEqual(0f, f.RestoredShare); Assert.IsNull(f.Rig);
            Assert.AreEqual(ObservatoryArt.GroundWorking, f.GroundWorking);
            var c = ObservatoryArt.Map(Lm("functional", P(ObservatoryArt.CalibrateId, ProjectStatus.Completed)), Shipped());
            Assert.AreEqual(2, c.Arc); Assert.AreEqual(ObservatoryArt.RigSprite, c.Rig); Assert.AreEqual(0f, c.RestoredShare);
            Assert.IsNull(ObservatoryArt.Map(Lm("functional", P(ObservatoryArt.CalibrateId, ProjectStatus.Active, 1, 2)), Shipped()).Rig, "rig shows once calibrated");
            var s = ObservatoryArt.Map(Lm("restored", P(ObservatoryArt.CalibrateId, ProjectStatus.Completed)), Shipped());
            Assert.AreEqual(3, s.Arc); Assert.AreEqual(1f, s.RestoredShare); Assert.AreEqual(ObservatoryArt.RigSprite, s.Rig);
            Assert.AreEqual(ObservatoryArt.GroundRestored, s.GroundRestored);
            Assert.AreEqual(0, ObservatoryArt.Map(Lm("sparkly"), Shipped()).Arc, "unknown stage falls back to abandoned");
        }

        [Test] public void Working_plate_fades_in_while_the_dome_is_refitted()
        {
            Assert.AreEqual(0f, ObservatoryArt.Map(Lm("ruined", P(ObservatoryArt.DomeId, ProjectStatus.Available, 0, 3)), Shipped()).WorkingShare);
            float w0 = ObservatoryArt.Map(Lm("ruined", P(ObservatoryArt.DomeId, ProjectStatus.Active, 0, 3)), Shipped()).WorkingShare;
            float w2 = ObservatoryArt.Map(Lm("ruined", P(ObservatoryArt.DomeId, ProjectStatus.Active, 2, 3)), Shipped()).WorkingShare;
            Assert.Greater(w0, 0f); Assert.Greater(w2, w0); Assert.Less(w2, 1f);
            Assert.AreEqual(1f, ObservatoryArt.Map(Lm("functional", P(ObservatoryArt.DomeId, ProjectStatus.Completed)), Shipped()).WorkingShare);
        }

        [Test] public void Mapping_matches_the_authored_observatory_landmark_chain_and_find()
        {
            var c = WalkGame.Application.Content.Region1Catalog.Create();
            var lm = c.Landmarks.Single(l => l.Id.Value == ObservatoryArt.LocationId);
            Assert.AreEqual(ObservatoryArt.DomeId, lm.Stages.Single(s => s.Stage == RestorationStage.Functional).UnlockedByProjectId);
            Assert.AreEqual(ObservatoryArt.SurveyId, lm.Stages.Single(s => s.Stage == RestorationStage.Restored).UnlockedByProjectId);
            foreach (var s in lm.Stages) Assert.Greater(ObservatoryArt.StageIndex(s.Stage), 0, s.Stage.ToString());
            var rig = c.Projects.Single(p => p.Id.Value == ObservatoryArt.CalibrateId);
            Assert.IsTrue(rig.Prerequisites.Any(p => p.Value == ObservatoryArt.DomeId), "the rig is calibrated after the dome turns");
            var chart = c.Discoveries.Single(d => d.Id.Value == ObservatoryArt.DiscoveryId);
            Assert.AreEqual(ObservatoryArt.DomeId, chart.UnlockedByProjectId, "the chart is revealed by the dome refit = arc 1");
        }

        [Test] public void Star_chart_find_is_optional_on_the_dome_and_hits_are_thumb_sized()
        {
            Assert.IsFalse(ObservatoryArt.ChartTappable(false, 1));
            Assert.IsFalse(ObservatoryArt.ChartTappable(true, 0));
            Assert.IsTrue(ObservatoryArt.ChartTappable(true, 1));
            Assert.IsTrue(ObservatoryArt.ChartGlow(true, 2, reviewed: false));
            Assert.IsFalse(ObservatoryArt.ChartGlow(true, 2, reviewed: true));
            Assert.AreEqual(ObservatoryTarget.Dome, ObservatoryArt.HitTest(ObservatoryArt.DomeX, ObservatoryArt.DomeY, true, true, true));
            Assert.AreEqual(ObservatoryTarget.Tower, ObservatoryArt.HitTest(ObservatoryArt.DomeX, ObservatoryArt.DomeY, true, false, true));
            Assert.AreEqual(ObservatoryTarget.Eli, ObservatoryArt.HitTest(ObservatoryArt.EliX, 0.66f, true, false, false));
            Assert.AreEqual(ObservatoryTarget.Ridge, ObservatoryArt.HitTest(ObservatoryArt.EliX, 0.66f, false, false, false));
            float ry = ObservatoryArt.RigFeetY - 0.05f;
            Assert.AreEqual(ObservatoryTarget.Rig, ObservatoryArt.HitTest(ObservatoryArt.RigX, ry, false, false, true));
            Assert.AreEqual(ObservatoryTarget.Ridge, ObservatoryArt.HitTest(ObservatoryArt.RigX, ry, false, false, false));
            foreach (var r in ObservatoryArt.TapRegions)
            {
                Assert.GreaterOrEqual((r.x1 - r.x0) * 720f, 48f, r.target.ToString());
                Assert.GreaterOrEqual((r.y1 - r.y0) * 1280f, 48f, r.target.ToString());
            }
        }

        [Test] public void Reduced_motion_stills_the_glow()
        {
            Assert.AreEqual(ObservatoryArt.GlowAlpha(0f, true), ObservatoryArt.GlowAlpha(1.4f, true));
            Assert.AreNotEqual(ObservatoryArt.GlowAlpha(0.2f, false), ObservatoryArt.GlowAlpha(1.1f, false));
        }

        [Test] public void Eli_has_his_own_art_for_every_authored_expression_and_content_sends_him_here()
        {
            var keys = ObservatoryArt.CatalogEntries();
            Assert.AreEqual(ObservatoryArt.EliBody, keys[ObservatoryArt.EliId]);
            var eli = WalkGame.Application.Content.Region1Characters.All.Single(c => c.Id == ObservatoryArt.EliId);
            Assert.IsTrue(eli.Appearances.Any(a => a.LocationId == ObservatoryArt.LocationId && a.AfterProjectId == ObservatoryArt.LookoutId),
                "content puts Eli at the observatory after the lookout opens");
            foreach (var line in eli.Lines)
                Assert.IsTrue(keys.ContainsKey("portrait." + ObservatoryArt.EliId + "@" + line.Expression), line.Id + " → " + line.Expression);
        }

        [Test] public void Region_map_opens_the_observatory_as_a_painted_place()
        {
            Assert.IsTrue(RegionArt.IsPaintedPlace(ObservatoryArt.LocationId));
            Assert.IsTrue(RegionArt.TryPin(ObservatoryArt.LocationId, out var x, out var y));
            Assert.Greater(x, 0f); Assert.Greater(y, 0f);
            Assert.AreEqual("Walk up to the Ridge Observatory", PlayerStrings.T("world.goObservatory"));
            Assert.AreEqual("Look at the star chart inside the dome", PlayerStrings.T("world.starChart"));
        }

        [Test] public void Every_observatory_layer_exists_and_fits_its_texture_budget()
        {
            long bytes = 0;
            var names = ObservatoryArt.CatalogEntries().Values.Concat(ObservatoryArt.EliParts.Select(p => p.name)).Distinct().ToArray();
            Assert.AreEqual(10, names.Length);
            foreach (var name in names)
            {
                var tex = Resources.Load<Texture2D>(ObservatoryArt.ResourceFolder + name);
                Assert.IsNotNull(tex, name);
                Assert.AreEqual(1, tex.mipmapCount, name);
                Assert.AreEqual(0, tex.width % 4, name); Assert.AreEqual(0, tex.height % 4, name);
                bytes += Profiler.GetRuntimeMemorySizeLong(tex);
            }
            Debug.Log("D228_TEXTURE_BYTES " + bytes);
            Assert.LessOrEqual(bytes, 22L * 1024 * 1024, "editor DXT estimate ≤ 22 MB (device ASTC ≤ 12 MB)");
        }

        [Test] public void The_view_draws_what_the_presentation_says()
        {
            var go = new GameObject("observatory");
            try
            {
                var v = go.AddComponent<ObservatorySceneView>(); v.Build(); v.ReducedMotion = true;
                v.Show(Lm("ruined"));
                Assert.AreEqual(0f, v.WorkingAlpha); Assert.AreEqual(0f, v.RestoredAlpha); Assert.IsFalse(v.RigShown); Assert.IsFalse(v.Glow.enabled);
                v.SetDiscovery(true, false); Assert.IsFalse(v.Glow.enabled, "dome still shut: no chart yet");
                v.Show(Lm("functional"));
                Assert.AreEqual(1f, v.WorkingAlpha); Assert.IsFalse(v.RigShown); Assert.IsTrue(v.ChartTappable); Assert.IsTrue(v.Glow.enabled);
                v.Show(Lm("functional", P(ObservatoryArt.CalibrateId, ProjectStatus.Completed))); Assert.IsTrue(v.RigShown);
                v.Show(Lm("restored", P(ObservatoryArt.CalibrateId, ProjectStatus.Completed)));
                Assert.AreEqual(1f, v.RestoredAlpha); Assert.IsTrue(v.RigShown);
                v.SetDiscovery(true, true); Assert.IsFalse(v.Glow.enabled); Assert.IsTrue(v.ChartTappable);
                Assert.IsEmpty(v.MissingKeys);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test] public void Eli_idles_with_cut_out_parts_and_rests_under_reduced_motion()
        {
            var go = new GameObject("observatory-idle");
            try
            {
                var v = go.AddComponent<ObservatorySceneView>(); v.Build();
                Assert.AreEqual(2, v.EliPartsList.Count, "Eli body + head");
                var head = v.EliPartsList.Single(p => p.name.EndsWith("head")).t;
                v.ReducedMotion = false; v.Tick(0.9f);
                Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(0f, head.localEulerAngles.z)), 0.05f, "idle moves Eli's head");
                v.ReducedMotion = true; v.Tick(2.1f);
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(0f, head.localEulerAngles.z)), 1e-3f, "reduced motion: at rest");
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
