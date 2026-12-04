using System;
using System.Collections.Generic;
using WalkGame.Application.ReadModels;
using WalkGame.Domain.Projects;
using WalkGame.Domain.Regions;

namespace WalkGame.Shell.Presentation
{
    /// <summary>
    /// D-228 (Phase D, direction A): Ridge Observatory, the sixth Region-1 place. Maps the landmark's authored stages
    /// (<c>lm.observatory</c>: Ruined → Functional by <c>proj.refit-observatory-dome</c> → Restored by
    /// <c>proj.complete-valley-survey</c>) and the in-between <c>proj.calibrate-survey-rig</c> to a four-step arc on three
    /// registered ground plates in <c>Resources/Art/Observatory</c>: 0 abandoned (S0), 1 dome refitted (S2), 2 survey rig
    /// calibrated (S2 + the brass rig on the terrace), 3 restored (S4: lit window, survey pennants, evening stars). While the
    /// dome is being refitted the working plate fades in by build stage. Eli (authored at the observatory after
    /// <c>proj.open-lookout</c>) is a new cut-out with three portrait expressions. The optional <c>disc.dome-star-chart</c>
    /// find is drawn on the inside of the dome (Region1DiscoveryCopy), so its glow and tap sit on the dome itself.
    /// Pure and EditMode-testable.
    /// </summary>
    public static class ObservatoryArt
    {
        public const string LocationId = "lm.observatory";
        public const string LookoutId = "proj.open-lookout";
        public const string DomeId = "proj.refit-observatory-dome";
        public const string CalibrateId = "proj.calibrate-survey-rig";
        public const string SurveyId = "proj.complete-valley-survey";
        public const string EliId = "npc.eli";
        public const string DiscoveryId = "disc.dome-star-chart";
        public const string ResourceFolder = "Art/Observatory/";
        public const string GroundAbandoned = "observatory_ground_S0";
        public const string GroundWorking = "observatory_ground_S2";
        public const string GroundRestored = "observatory_ground_S4";
        public const string RigSprite = "survey_rig";
        public const string EliBody = "eli_body";
        public const int ArcMax = 3;

        /// <summary>Eli: cut-out idle parts on a 360×1100 canvas (tools/art/villager_parts.py eli 0.20).</summary>
        public const int EliCanvasW = 360, EliCanvasH = 1100;
        public static readonly (string name, int x, int y, int w, int h, int px, int py, int order)[] EliParts =
        {
            ("eli_part_body", 0, 0, 360, 1100, 180, 1100, 0),
            ("eli_part_head", 56, 0, 212, 240, 166, 220, 1),
        };
        public static readonly string[] EliExpressions = { "neutral", "curious", "glad" };

        /// <summary>Feet positions in art space (0..1 of the 720×1280 plate) and share of view height.</summary>
        public const float EliX = 0.36f, EliFeetY = 0.76f, EliHeightShare = 0.18f;
        public const float RigX = 0.62f, RigFeetY = 0.72f, RigHeightShare = 0.13f;
        /// <summary>Centre of the dome (the star chart's glow) and the glow diameter as a share of view width.</summary>
        public const float DomeX = 0.655f, DomeY = 0.295f, DomeGlowShare = 0.30f;

        public static readonly (ObservatoryTarget target, float x0, float y0, float x1, float y1)[] TapRegions =
        {
            (ObservatoryTarget.Dome, 0.50f, 0.22f, 0.81f, 0.36f),
            (ObservatoryTarget.Eli, 0.26f, 0.56f, 0.46f, 0.78f),
            (ObservatoryTarget.Rig, 0.55f, 0.58f, 0.70f, 0.73f),
            (ObservatoryTarget.Tower, 0.48f, 0.22f, 0.82f, 0.58f),
            (ObservatoryTarget.Ridge, 0.00f, 0.18f, 1.00f, 1.00f),
        };

        /// <summary>0 abandoned, 1 dome refitted (Functional), 3 restored (Restored or later); 2 is set by the rig, not a stage.</summary>
        public static int StageIndex(RestorationStage stage) => stage switch
        {
            RestorationStage.Stabilized => 0,
            RestorationStage.Functional => 1,
            RestorationStage.Restored => 2,
            RestorationStage.Flourishing => 2,
            _ => 0,
        };

        /// <summary>The four-step arc: the calibrated rig lifts a Functional observatory to 2; Restored is 3.</summary>
        public static int Arc(int stageIndex, bool rigCalibrated) =>
            stageIndex >= 2 ? ArcMax : stageIndex == 1 ? (rigCalibrated ? 2 : 1) : 0;

        /// <summary>Working plate share: full once the dome turns; while the dome is being refitted it fades in by build stage.</summary>
        public static float WorkingShare(int arc, int domeBuildStage, int domeBuildStages, bool domeActive)
        {
            if (arc >= 1) return 1f;
            if (!domeActive || domeBuildStages <= 0) return 0f;
            return 0.15f + 0.45f * Math.Clamp(domeBuildStage, 0, domeBuildStages) / domeBuildStages;
        }
        public static float RestoredShare(int arc) => arc >= ArcMax ? 1f : 0f;
        public static bool RigShown(int arc) => arc >= 2;
        /// <summary>The chart is revealed by the dome refit (arc ≥ 1) and offered once the find is unlocked.</summary>
        public static bool ChartTappable(bool discoveryUnlocked, int arc) => discoveryUnlocked && arc >= 1;
        public static bool ChartGlow(bool discoveryUnlocked, int arc, bool reviewed) => ChartTappable(discoveryUnlocked, arc) && !reviewed;
        public static float GlowAlpha(float t, bool reducedMotion) => CanopyGroveArt.GlowAlpha(t, reducedMotion);

        public static ObservatoryTarget HitTest(float ax, float ay, bool eliPresent, bool chartTappable, bool rigShown)
        {
            foreach (var r in TapRegions)
            {
                if (r.target == ObservatoryTarget.Eli && !eliPresent) continue;
                if (r.target == ObservatoryTarget.Dome && !chartTappable) continue;
                if (r.target == ObservatoryTarget.Rig && !rigShown) continue;
                if (ax >= r.x0 && ax <= r.x1 && ay >= r.y0 && ay <= r.y1) return r.target;
            }
            return ObservatoryTarget.None;
        }

        public static IReadOnlyDictionary<string, string> CatalogEntries()
        {
            var d = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [LocationId] = GroundAbandoned,
                [LocationId + "@ruined"] = GroundAbandoned,
                [LocationId + "@functional"] = GroundWorking,
                [LocationId + "@restored"] = GroundRestored,
                [CalibrateId + "@done"] = RigSprite,
                [EliId] = EliBody,
                ["portrait." + EliId] = "portrait_eli_neutral",
            };
            foreach (var e in EliExpressions) d["portrait." + EliId + "@" + e] = "portrait_eli_" + e;
            return d;
        }

        public static ObservatoryFrame Map(LandmarkPresentation landmark, PresentationAssetResolver<string> resolver)
        {
            if (landmark == null) throw new ArgumentNullException(nameof(landmark));
            var stage = TrailheadArt.StageOf(landmark.VariantKey) ?? RestorationStage.Ruined;
            int k = 0, n = 0; bool active = false, rig = false;
            foreach (var p in landmark.Props)
            {
                if (p.ProjectId == DomeId && p.Status == ProjectStatus.Active) { active = true; k = p.BuildStage; n = p.BuildStages; }
                if (p.ProjectId == CalibrateId && p.IsCompleted) rig = true;
            }
            int arc = Arc(StageIndex(stage), rig);
            string? R(string key) => resolver.Resolve(key).Asset;
            return new ObservatoryFrame(stage, arc, WorkingShare(arc, k, n, active),
                R(LocationId + "@ruined"), R(LocationId + "@functional"), R(LocationId + "@restored"),
                RigShown(arc) ? R(CalibrateId + "@done") : null);
        }
    }

    public enum ObservatoryTarget { None = 0, Eli = 1, Dome = 2, Rig = 3, Tower = 4, Ridge = 5 }

    public sealed class ObservatoryFrame
    {
        public ObservatoryFrame(RestorationStage stage, int arc, float workingShare, string? abandoned, string? working, string? restored, string? rig)
        { Stage = stage; Arc = arc; WorkingShare = workingShare; GroundAbandoned = abandoned; GroundWorking = working; GroundRestored = restored; Rig = rig; }
        public RestorationStage Stage { get; }
        /// <summary>0 abandoned, 1 dome refitted, 2 survey rig calibrated, 3 restored.</summary>
        public int Arc { get; }
        public float WorkingShare { get; }
        public string? GroundAbandoned { get; }
        public string? GroundWorking { get; }
        public string? GroundRestored { get; }
        public string? Rig { get; }
        public float RestoredShare => ObservatoryArt.RestoredShare(Arc);
    }
}
