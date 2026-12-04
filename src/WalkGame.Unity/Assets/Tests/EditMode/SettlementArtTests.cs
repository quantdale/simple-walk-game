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
    /// <summary>D-226: Millbrook Settlement mapping (SettlementProgression arc → layers), Tavi + villager, ledger find,
    /// reduced motion, map wiring and texture budget. Unity-editor-tested.</summary>
    public sealed class SettlementArtTests
    {
        private static PresentationAssetResolver<string> Shipped()
        {
            var d = new DictionaryAssetCatalog<string>();
            foreach (var kv in SettlementArt.CatalogEntries()) d.Add(kv.Key, kv.Value);
            return new PresentationAssetResolver<string>(d);
        }
        private static LandmarkPresentation Lm(string stage) =>
            new LandmarkPresentation(SettlementArt.LocationId, "Millbrook Settlement", SettlementArt.LocationId + "@" + stage, null, true, true, false,
                new[] { SettlementArt.TaviId }, new[] { new WorldViewReadModel.ProjectVisual(SettlementArt.WorkshopId, SettlementArt.LocationId, ProjectStatus.Available, 0, 2) });

        [Test] public void Layers_follow_the_SettlementProgression_arc_cumulatively()
        {
            var a0 = SettlementArt.Map(Lm("ruined"), 0, Shipped());
            Assert.AreEqual(0, a0.Arc); Assert.IsNull(a0.Workshop); Assert.IsNull(a0.Well); Assert.IsNull(a0.Market);
            Assert.AreEqual(0f, a0.TendedShare); Assert.AreEqual(0f, a0.LitShare); Assert.IsFalse(a0.LanternsLit); Assert.IsFalse(a0.VillagerPresent);
            var a1 = SettlementArt.Map(Lm("stabilized"), 1, Shipped());
            Assert.AreEqual(SettlementArt.WorkshopLayer, a1.Workshop); Assert.IsNull(a1.Well); Assert.AreEqual(1f, a1.TendedShare);
            var a2 = SettlementArt.Map(Lm("stabilized"), 2, Shipped());
            Assert.AreEqual(SettlementArt.WellLayer, a2.Well); Assert.IsNull(a2.Market);
            var a3 = SettlementArt.Map(Lm("functional"), 3, Shipped());
            Assert.AreEqual(SettlementArt.MarketLayer, a3.Market); Assert.IsTrue(a3.VillagerPresent); Assert.IsFalse(a3.LanternsLit);
            var a4 = SettlementArt.Map(Lm("restored"), 4, Shipped());
            Assert.AreEqual(1f, a4.LitShare); Assert.IsTrue(a4.LanternsLit);
        }

        [Test] public void Landmark_stage_sets_an_arc_floor_and_the_arc_is_clamped()
        {
            Assert.AreEqual(1, SettlementArt.Map(Lm("stabilized"), 0, Shipped()).Arc, "workshop done ⇒ at least arc 1");
            Assert.AreEqual(3, SettlementArt.Map(Lm("functional"), 0, Shipped()).Arc, "market hall done ⇒ at least arc 3");
            Assert.AreEqual(4, SettlementArt.Map(Lm("restored"), 2, Shipped()).Arc);
            Assert.AreEqual(4, SettlementArt.Map(Lm("ruined"), 9, Shipped()).Arc);
            Assert.AreEqual(0, SettlementArt.Map(Lm("ruined"), -3, Shipped()).Arc);
        }

        [Test] public void Arc_mapping_matches_the_authored_settlement_arc()
        {
            var arc = WalkGame.Application.Content.Region1Catalog.Create().SettlementProgression.Stages;
            Assert.AreEqual(SettlementArt.ArcMax, arc.Count);
            Assert.AreEqual(SettlementArt.WorkshopId, arc[0].UnlockedByProjectId);
            Assert.AreEqual(SettlementArt.MarketHallId, arc[2].UnlockedByProjectId);
            Assert.AreEqual(SettlementArt.PowerId, arc[3].UnlockedByProjectId);
        }

        [Test] public void Ledger_find_is_optional_and_hits_are_thumb_sized()
        {
            Assert.IsFalse(SettlementArt.LedgerTappable(false, 4));
            Assert.IsFalse(SettlementArt.LedgerTappable(true, 0));
            Assert.IsTrue(SettlementArt.LedgerTappable(true, 1));
            Assert.IsTrue(SettlementArt.LedgerGlow(true, 1, reviewed: false));
            Assert.IsFalse(SettlementArt.LedgerGlow(true, 1, reviewed: true));
            Assert.AreEqual(SettlementTarget.Ledger, SettlementArt.HitTest(SettlementArt.LedgerX, SettlementArt.LedgerY, true, true, true));
            Assert.AreEqual(SettlementTarget.Workshop, SettlementArt.HitTest(SettlementArt.LedgerX, SettlementArt.LedgerY, true, true, false));
            Assert.AreEqual(SettlementTarget.Tavi, SettlementArt.HitTest(SettlementArt.TaviX, 0.85f, true, false, false));
            Assert.AreEqual(SettlementTarget.Square, SettlementArt.HitTest(SettlementArt.TaviX, 0.85f, false, false, false));
            Assert.AreEqual(SettlementTarget.Villager, SettlementArt.HitTest(SettlementArt.VillagerX, 0.80f, false, true, false));
            foreach (var r in SettlementArt.TapRegions)
            {
                Assert.GreaterOrEqual((r.x1 - r.x0) * 720f, 48f, r.target.ToString());
                Assert.GreaterOrEqual((r.y1 - r.y0) * 1280f, 48f, r.target.ToString());
            }
        }

        [Test] public void Reduced_motion_stills_people_lanterns_and_glow()
        {
            Assert.AreEqual((0f, 0f), SettlementArt.IdlePose(1.7f, true));
            Assert.AreEqual(SettlementArt.LanternAlpha(0f, 1, true), SettlementArt.LanternAlpha(2.2f, 3, true));
            Assert.AreNotEqual(SettlementArt.LanternAlpha(0f, 0, false), SettlementArt.LanternAlpha(0.9f, 0, false));
            Assert.AreEqual(SettlementArt.GlowAlpha(0f, true), SettlementArt.GlowAlpha(1.4f, true));
        }

        [Test] public void Tavi_reuses_the_river_intake_art_and_portraits()
        {
            var keys = SettlementArt.CatalogEntries();
            Assert.AreEqual(RiverIntakeArt.ResourceFolder + RiverIntakeArt.TaviBody, keys[SettlementArt.TaviId]);
            foreach (var e in RiverIntakeArt.TaviExpressions)
                Assert.IsNotNull(Resources.Load<Texture2D>(keys["portrait." + SettlementArt.TaviId + "@" + e]), e);
            var tavi = WalkGame.Application.Content.Region1Characters.All.Single(c => c.Id == SettlementArt.TaviId);
            Assert.IsTrue(tavi.Appearances.Any(a => a.LocationId == SettlementArt.LocationId && a.AfterProjectId == SettlementArt.WorkshopId),
                "content moves Tavi to the settlement after the workshop");
        }

        [Test] public void Every_settlement_layer_exists_and_fits_its_texture_budget()
        {
            long bytes = 0;
            var names = SettlementArt.CatalogEntries().Values.Where(v => !v.Contains("/"))
                .Concat(SettlementArt.VillagerParts.Select(p => p.name)).Distinct().ToArray();
            Assert.GreaterOrEqual(names.Length, 9);
            foreach (var name in names)
            {
                var tex = Resources.Load<Texture2D>(SettlementArt.ResourceFolder + name);
                Assert.IsNotNull(tex, name);
                Assert.AreEqual(1, tex.mipmapCount, name);
                Assert.AreEqual(0, tex.width % 4, name); Assert.AreEqual(0, tex.height % 4, name);
                bytes += Profiler.GetRuntimeMemorySizeLong(tex);
            }
            Debug.Log("D226_TEXTURE_BYTES " + bytes);
            Assert.LessOrEqual(bytes, 22L * 1024 * 1024, "editor DXT estimate ≤ 22 MB (device ASTC ≤ 12 MB)");
        }

        [Test] public void The_view_draws_what_the_presentation_says()
        {
            var go = new GameObject("settlement");
            try
            {
                var v = go.AddComponent<SettlementSceneView>(); v.Build(); v.ReducedMotion = true;
                v.Show(Lm("ruined"));
                Assert.AreEqual(0, v.Frame!.Arc); Assert.AreEqual(0f, v.TendedAlpha); Assert.IsFalse(v.WorkshopShown);
                Assert.IsFalse(v.Lanterns.Any(l => l.enabled)); Assert.IsFalse(v.VillagerVisible); Assert.IsFalse(v.Glow.enabled);
                v.SetDiscovery(true, false); Assert.IsFalse(v.Glow.enabled, "abandoned: no find yet");
                v.SetSettlementStage(2); v.Show(Lm("stabilized"));
                Assert.AreEqual(1f, v.TendedAlpha); Assert.IsTrue(v.WorkshopShown); Assert.IsTrue(v.WellShown); Assert.IsFalse(v.MarketShown);
                Assert.IsTrue(v.LedgerTappable); Assert.IsTrue(v.Glow.enabled);
                v.SetDiscovery(true, true); Assert.IsFalse(v.Glow.enabled); Assert.IsTrue(v.LedgerTappable);
                v.SetSettlementStage(3); v.Show(Lm("functional"));
                Assert.IsTrue(v.MarketShown); Assert.IsTrue(v.VillagerVisible); Assert.IsFalse(v.Lanterns.Any(l => l.enabled));
                v.SetSettlementStage(4); v.Show(Lm("restored"));
                Assert.AreEqual(1f, v.LitAlpha); Assert.IsTrue(v.Lanterns.All(l => l.enabled));
                Assert.IsEmpty(v.MissingKeys);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test] public void Tavi_and_villager_idle_with_cut_out_parts_and_rest_under_reduced_motion()
        {
            var go = new GameObject("settlement-idle");
            try
            {
                var v = go.AddComponent<SettlementSceneView>(); v.Build();
                Assert.GreaterOrEqual(v.TaviPartsList.Count, 2, "Tavi parts from the River Intake art");
                Assert.AreEqual(2, v.VillagerPartsList.Count, "villager body + head");
                var head = v.VillagerPartsList.Single(p => p.name.EndsWith("head")).t;
                v.ReducedMotion = false; v.Tick(1.3f);
                Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(0f, head.localEulerAngles.z)), 0.05f, "idle moves the villager's head");
                v.ReducedMotion = true; v.Tick(2.9f);
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(0f, head.localEulerAngles.z)), 1e-3f, "reduced motion: at rest");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test] public void Region_map_opens_the_settlement_as_a_painted_place()
        {
            Assert.IsTrue(RegionArt.IsPaintedPlace(SettlementArt.LocationId));
            Assert.IsTrue(RegionArt.TryPin(SettlementArt.LocationId, out var x, out var y));
            Assert.Greater(x, 0f); Assert.Greater(y, 0f);
            Assert.AreEqual("Walk to Millbrook Settlement", PlayerStrings.T("world.goSettlement"));
            Assert.AreEqual("Look at the workshop ledger", PlayerStrings.T("world.ledger"));
        }
    }
}
