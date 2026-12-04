using System;
using System.Collections.Generic;
using WalkGame.Application.ReadModels;
using WalkGame.Domain.Projects;
using WalkGame.Domain.Regions;

namespace WalkGame.Shell.Presentation
{
    /// <summary>
    /// D-227 (Phase D, direction A): East Wetland, the fifth Region-1 place. Maps the landmark's authored stages
    /// (<c>lm.wetland</c>: Ruined → Stabilized by <c>proj.wetland-drainage</c> → Functional by
    /// <c>proj.replant-native-sedges</c> → Flourishing by <c>proj.build-nesting-islets</c>) to four registered ground plates
    /// in <c>Resources/Art/Wetland</c> (S0 drained, S2 water back, S3 sedge banks, S4 flourishing with grassy islets). While
    /// the drainage project is being built, water seeps back in steps. The boardwalk overlay follows
    /// <c>proj.wetland-boardwalk</c>. Rowan (authored to tend the wetland after the drainage) reuses the Canopy Grove art.
    /// The returning cranes stand on the islet once it flourishes, and they are the optional <c>disc.crane-return</c> find.
    /// Pure and EditMode-testable.
    /// </summary>
    public static class WetlandArt
    {
        public const string LocationId = "lm.wetland";
        public const string DrainageId = "proj.wetland-drainage";
        public const string SedgesId = "proj.replant-native-sedges";
        public const string IsletsId = "proj.build-nesting-islets";
        public const string BoardwalkId = "proj.wetland-boardwalk";
        public const string RowanId = CanopyGroveArt.RowanId;
        public const string DiscoveryId = "disc.crane-return";
        public const string ResourceFolder = "Art/Wetland/";
        public const string GroundDrained = "wetland_ground_S0";
        public const string GroundWater = "wetland_ground_S2";
        public const string GroundSedges = "wetland_ground_S3";
        public const string GroundFlourishing = "wetland_ground_S4";
        public const string BoardwalkLayer = "wetland_boardwalk_B";
        public const string CranesSprite = "cranes";
        public const int StageMax = 3;

        /// <summary>Feet positions in art space (0..1 of the 720×1280 plate) and share of view height.</summary>
        public const float RowanX = 0.26f, RowanFeetY = 0.94f, RowanHeightShare = 0.22f;
        public const float CranesX = 0.59f, CranesFeetY = 0.585f, CranesHeightShare = 0.09f;

        public static readonly (WetlandTarget target, float x0, float y0, float x1, float y1)[] TapRegions =
        {
            (WetlandTarget.Cranes, 0.50f, 0.48f, 0.69f, 0.60f),
            (WetlandTarget.Rowan, 0.12f, 0.70f, 0.40f, 0.96f),
            (WetlandTarget.Sluice, 0.12f, 0.31f, 0.44f, 0.43f),
            (WetlandTarget.Boardwalk, 0.46f, 0.40f, 1.00f, 0.88f),
            (WetlandTarget.Marsh, 0.00f, 0.25f, 1.00f, 1.00f),
        };

        /// <summary>0 drained, 1 water back, 2 sedge banks, 3 flourishing (Restored is not authored here; it reads as 2).</summary>
        public static int StageIndex(RestorationStage stage) => stage switch
        {
            RestorationStage.Stabilized => 1,
            RestorationStage.Functional => 2,
            RestorationStage.Restored => 2,
            RestorationStage.Flourishing => 3,
            _ => 0,
        };

        /// <summary>Water plate share: full once drained; while the drainage is being built it seeps back in steps.</summary>
        public static float WaterShare(int stageIndex, int drainageBuildStage, int drainageBuildStages, bool drainageActive)
        {
            if (stageIndex >= 1) return 1f;
            if (!drainageActive || drainageBuildStages <= 0) return 0f;
            return 0.15f + 0.45f * Math.Clamp(drainageBuildStage, 0, drainageBuildStages) / drainageBuildStages;
        }
        public static float SedgeShare(int stageIndex) => stageIndex >= 2 ? 1f : 0f;
        public static float FlourishShare(int stageIndex) => stageIndex >= StageMax ? 1f : 0f;
        public static bool CranesPresent(int stageIndex) => stageIndex >= StageMax;
        public static bool CranesTappable(bool discoveryUnlocked, int stageIndex) => discoveryUnlocked && CranesPresent(stageIndex);
        public static bool CranesGlow(bool discoveryUnlocked, int stageIndex, bool reviewed) => CranesTappable(discoveryUnlocked, stageIndex) && !reviewed;
        public static float GlowAlpha(float t, bool reducedMotion) => CanopyGroveArt.GlowAlpha(t, reducedMotion);

        /// <summary>The cranes breathe and dip slowly; still under reduced motion.</summary>
        public static float CranesBob(float t, bool reducedMotion) =>
            reducedMotion ? 0f : 0.012f * (float)Math.Sin(2 * Math.PI * t / 4.6f);

        public static WetlandTarget HitTest(float ax, float ay, bool rowanPresent, bool cranesTappable, bool boardwalkShown)
        {
            foreach (var r in TapRegions)
            {
                if (r.target == WetlandTarget.Rowan && !rowanPresent) continue;
                if (r.target == WetlandTarget.Cranes && !cranesTappable) continue;
                if (r.target == WetlandTarget.Boardwalk && !boardwalkShown) continue;
                if (ax >= r.x0 && ax <= r.x1 && ay >= r.y0 && ay <= r.y1) return r.target;
            }
            return WetlandTarget.None;
        }

        public static IReadOnlyDictionary<string, string> CatalogEntries()
        {
            var d = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [LocationId] = GroundDrained,
                [LocationId + "@ruined"] = GroundDrained,
                [LocationId + "@stabilized"] = GroundWater,
                [LocationId + "@functional"] = GroundSedges,
                [LocationId + "@flourishing"] = GroundFlourishing,
                [BoardwalkId + "@done"] = BoardwalkLayer,
                [DiscoveryId] = CranesSprite,
                // Rowan keeps one identity across places: the Canopy Grove art, never a second drawing.
                [RowanId] = CanopyGroveArt.ResourceFolder + CanopyGroveArt.RowanBody,
                ["portrait." + RowanId] = CanopyGroveArt.ResourceFolder + "portrait_rowan_neutral",
            };
            foreach (var e in CanopyGroveArt.RowanExpressions) d["portrait." + RowanId + "@" + e] = CanopyGroveArt.ResourceFolder + "portrait_rowan_" + e;
            return d;
        }

        public static WetlandFrame Map(LandmarkPresentation landmark, PresentationAssetResolver<string> resolver)
        {
            if (landmark == null) throw new ArgumentNullException(nameof(landmark));
            var stage = TrailheadArt.StageOf(landmark.VariantKey) ?? RestorationStage.Ruined;
            int idx = StageIndex(stage);
            int k = 0, n = 0; bool active = false, boardwalk = false;
            foreach (var p in landmark.Props)
            {
                if (p.ProjectId == DrainageId && p.Status == ProjectStatus.Active) { active = true; k = p.BuildStage; n = p.BuildStages; }
                if (p.ProjectId == BoardwalkId && p.IsCompleted) boardwalk = true;
            }
            string? R(string key) => resolver.Resolve(key).Asset;
            return new WetlandFrame(stage, idx, WaterShare(idx, k, n, active),
                R(LocationId + "@ruined"), R(LocationId + "@stabilized"), R(LocationId + "@functional"), R(LocationId + "@flourishing"),
                boardwalk ? R(BoardwalkId + "@done") : null);
        }
    }

    public enum WetlandTarget { None = 0, Rowan = 1, Cranes = 2, Sluice = 3, Boardwalk = 4, Marsh = 5 }

    public sealed class WetlandFrame
    {
        public WetlandFrame(RestorationStage stage, int stageIndex, float waterShare, string? drained, string? water, string? sedges, string? flourishing, string? boardwalk)
        { Stage = stage; StageIndex = stageIndex; WaterShare = waterShare; GroundDrained = drained; GroundWater = water; GroundSedges = sedges; GroundFlourishing = flourishing; Boardwalk = boardwalk; }
        public RestorationStage Stage { get; }
        /// <summary>0 drained, 1 water back, 2 sedge banks, 3 flourishing.</summary>
        public int StageIndex { get; }
        public float WaterShare { get; }
        public string? GroundDrained { get; }
        public string? GroundWater { get; }
        public string? GroundSedges { get; }
        public string? GroundFlourishing { get; }
        public string? Boardwalk { get; }
        public float SedgeShare => WetlandArt.SedgeShare(StageIndex);
        public float FlourishShare => WetlandArt.FlourishShare(StageIndex);
        public bool CranesPresent => WetlandArt.CranesPresent(StageIndex);
    }
}
