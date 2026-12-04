using System;
using System.Collections.Generic;
using WalkGame.Application.ReadModels;
using WalkGame.Domain.Regions;

namespace WalkGame.Shell.Presentation
{
    /// <summary>
    /// D-226 (Phase D, direction A): Millbrook Settlement, the fourth Region-1 place. Maps the region's
    /// SettlementProgression arc (0 = abandoned; 1 workshop, 2 water lines, 3 market hall, 4 settlement power) and the
    /// landmark stage <c>lm.settlement@&lt;stage&gt;</c> to the painted layers in <c>Resources/Art/Settlement</c>: three
    /// registered ground plates (S0 abandoned, S2 tended, S4 lit), cumulative workshop / well / market overlays, street
    /// lanterns that only light with power, Tavi (authored to move here after the workshop), a returning villager
    /// (presentation-only, from the market hall on), and the optional workshop-ledger find. Pure and EditMode-testable.
    /// </summary>
    public static class SettlementArt
    {
        public const string LocationId = "lm.settlement";
        public const string WorkshopId = "proj.build-workshop";
        public const string MarketHallId = "proj.restore-market-hall";
        public const string PowerId = "proj.wire-settlement-power";
        public const string TaviId = RiverIntakeArt.TaviId;
        public const string DiscoveryId = "disc.workshop-ledger";
        public const string ResourceFolder = "Art/Settlement/";
        public const string GroundAbandoned = "settlement_ground_S0";
        public const string GroundTended = "settlement_ground_S2";
        public const string GroundLit = "settlement_ground_S4";
        public const string WorkshopLayer = "settlement_workshop_W1";
        public const string WellLayer = "settlement_well_P2";
        public const string MarketLayer = "settlement_market_M3";
        public const string LedgerSprite = "ledger";
        public const int ArcMax = 4;

        /// <summary>The returning villager (ambient, non-speaking): cut-out idle parts on a 468×1100 canvas.</summary>
        public const string VillagerBody = "villager_body";
        public const int VillagerCanvasW = 468, VillagerCanvasH = 1100;
        public static readonly (string name, int x, int y, int w, int h, int px, int py, int order)[] VillagerParts =
        {
            ("villager_part_body", 0, 0, 468, 1100, 234, 1100, 0),
            ("villager_part_head", 119, 0, 336, 300, 276, 280, 1),
        };

        /// <summary>Feet positions in art space (0..1 of 720×1280) and share of view height.</summary>
        public const float TaviX = 0.60f, TaviFeetY = 0.92f, VillagerX = 0.24f, VillagerFeetY = 0.90f;
        public const float TaviHeightShare = 0.22f, VillagerHeightShare = 0.20f;
        public const float LedgerX = 0.80f, LedgerY = 0.645f;
        public const float LedgerWorldScale = 0.36f;

        /// <summary>Street and wall lanterns (art px of the 720×1280 plate) that glow once power is wired.</summary>
        public static readonly (int x, int y)[] Lanterns = { (220, 743), (316, 551), (497, 676), (451, 450) };

        public static readonly (SettlementTarget target, float x0, float y0, float x1, float y1)[] TapRegions =
        {
            (SettlementTarget.Ledger, 0.74f, 0.60f, 0.88f, 0.70f),
            (SettlementTarget.Tavi, 0.50f, 0.68f, 0.70f, 0.94f),
            (SettlementTarget.Villager, 0.13f, 0.68f, 0.35f, 0.92f),
            (SettlementTarget.Workshop, 0.68f, 0.33f, 1.00f, 0.67f),
            (SettlementTarget.Market, 0.00f, 0.30f, 0.44f, 0.52f),
            (SettlementTarget.Square, 0.00f, 0.25f, 1.00f, 1.00f),
        };

        /// <summary>Lowest arc a landmark stage implies (keeps key-driven frames consistent without the world row).</summary>
        public static int ArcFloorFor(RestorationStage stage) => stage switch
        {
            RestorationStage.Stabilized => 1,
            RestorationStage.Functional => 3,
            RestorationStage.Restored => 4,
            RestorationStage.Flourishing => 4,
            _ => 0,
        };

        public static int EffectiveArc(int settlementStage, RestorationStage stage) =>
            Math.Clamp(Math.Max(settlementStage, ArcFloorFor(stage)), 0, ArcMax);

        public static float TendedAlpha(int arc) => arc >= 1 ? 1f : 0f;
        public static float LitAlpha(int arc) => arc >= ArcMax ? 1f : 0f;
        public static bool ShowWorkshop(int arc) => arc >= 1;
        public static bool ShowWell(int arc) => arc >= 2;
        public static bool ShowMarket(int arc) => arc >= 3;
        public static bool LanternsLit(int arc) => arc >= ArcMax;
        /// <summary>"Residents return" (Creative Bible §9, §25): the villager is back once the market hall stands.</summary>
        public static bool VillagerPresent(int arc) => arc >= 3;

        public static bool LedgerTappable(bool discoveryUnlocked, int arc) => discoveryUnlocked && arc >= 1;
        public static bool LedgerGlow(bool discoveryUnlocked, int arc, bool reviewed) => LedgerTappable(discoveryUnlocked, arc) && !reviewed;
        public static float GlowAlpha(float t, bool reducedMotion) => CanopyGroveArt.GlowAlpha(t, reducedMotion);
        /// <summary>Lantern flicker: calm, slow, and constant under reduced motion.</summary>
        public static float LanternAlpha(float t, int index, bool reducedMotion) =>
            reducedMotion ? 0.75f : 0.62f + 0.13f * (float)Math.Sin(2 * Math.PI * (t / 3.1f + index * 0.37f));

        public static (float head, float breath) IdlePose(float t, bool reducedMotion)
        {
            if (reducedMotion) return (0f, 0f);
            float w = 2f * (float)Math.PI / 3.8f;
            return (0.8f * (float)Math.Sin(w * t + 0.9f), 0.006f * (float)Math.Sin(w * t + 0.9f));
        }

        public static SettlementTarget HitTest(float ax, float ay, bool taviPresent, bool villagerPresent, bool ledgerTappable)
        {
            foreach (var r in TapRegions)
            {
                if (r.target == SettlementTarget.Tavi && !taviPresent) continue;
                if (r.target == SettlementTarget.Villager && !villagerPresent) continue;
                if (r.target == SettlementTarget.Ledger && !ledgerTappable) continue;
                if (ax >= r.x0 && ax <= r.x1 && ay >= r.y0 && ay <= r.y1) return r.target;
            }
            return SettlementTarget.None;
        }

        public static IReadOnlyDictionary<string, string> CatalogEntries()
        {
            var d = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [LocationId] = GroundAbandoned,
                [LocationId + "@ruined"] = GroundAbandoned,
                [LocationId + "@tended"] = GroundTended,
                [LocationId + "@restored"] = GroundLit,
                [LocationId + "@flourishing"] = GroundLit,
                [WorkshopId + "@done"] = WorkshopLayer,
                [LocationId + "@well"] = WellLayer,
                [MarketHallId + "@done"] = MarketLayer,
                [DiscoveryId] = LedgerSprite,
                ["npc.villager"] = VillagerBody,
                // Tavi keeps one identity across places: the River Intake art, never a second drawing.
                [TaviId] = RiverIntakeArt.ResourceFolder + RiverIntakeArt.TaviBody,
                ["portrait." + TaviId] = RiverIntakeArt.ResourceFolder + "portrait_tavi_neutral",
            };
            foreach (var e in RiverIntakeArt.TaviExpressions) d["portrait." + TaviId + "@" + e] = RiverIntakeArt.ResourceFolder + "portrait_tavi_" + e;
            return d;
        }

        public static SettlementFrame Map(LandmarkPresentation landmark, int settlementStage, PresentationAssetResolver<string> resolver)
        {
            if (landmark == null) throw new ArgumentNullException(nameof(landmark));
            var stage = TrailheadArt.StageOf(landmark.VariantKey) ?? RestorationStage.Ruined;
            int arc = EffectiveArc(settlementStage, stage);
            string? R(string key) => resolver.Resolve(key).Asset;
            return new SettlementFrame(stage, arc,
                R(LocationId + "@ruined"), R(LocationId + "@tended"), R(LocationId + "@restored"),
                ShowWorkshop(arc) ? R(WorkshopId + "@done") : null,
                ShowWell(arc) ? R(LocationId + "@well") : null,
                ShowMarket(arc) ? R(MarketHallId + "@done") : null);
        }
    }

    public enum SettlementTarget { None = 0, Tavi = 1, Villager = 2, Workshop = 3, Market = 4, Ledger = 5, Square = 6 }

    public sealed class SettlementFrame
    {
        public SettlementFrame(RestorationStage stage, int arc, string? abandoned, string? tended, string? lit, string? workshop, string? well, string? market)
        { Stage = stage; Arc = arc; GroundAbandoned = abandoned; GroundTended = tended; GroundLit = lit; Workshop = workshop; Well = well; Market = market; }
        public RestorationStage Stage { get; }
        /// <summary>Effective SettlementProgression arc 0..4 drawn by this frame.</summary>
        public int Arc { get; }
        public string? GroundAbandoned { get; }
        public string? GroundTended { get; }
        public string? GroundLit { get; }
        public string? Workshop { get; }
        public string? Well { get; }
        public string? Market { get; }
        public float TendedShare => SettlementArt.TendedAlpha(Arc);
        public float LitShare => SettlementArt.LitAlpha(Arc);
        public bool LanternsLit => SettlementArt.LanternsLit(Arc);
        public bool VillagerPresent => SettlementArt.VillagerPresent(Arc);
    }
}
