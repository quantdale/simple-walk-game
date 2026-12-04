using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using WalkGame.Application.ReadModels;
using WalkGame.Domain.Regions;

namespace WalkGame.Shell.Presentation
{
    /// <summary>
    /// D-226: the painted Millbrook Settlement (direction A), fourth Region-1 place. Ground S0 → S2 → S4 by the
    /// SettlementProgression arc, cumulative workshop / well / market overlays, lanterns that glow only with power,
    /// Tavi (same cut-out as the River Intake), a returning villager from the market hall on, and the optional
    /// workshop-ledger find with a honey glow. Static under reduced motion. Presentation only.
    /// </summary>
    public sealed class SettlementSceneView : MonoBehaviour, IPaintedPlaceView
    {
        public const float PixelsPerUnit = 100f;
        private const float ViewW = 7.2f, ViewH = 12.8f;
        private PresentationAssetResolver<string> _resolver = new PresentationAssetResolver<string>(new DictionaryAssetCatalog<string>());
        private readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
        private SpriteRenderer _s0 = null!, _s2 = null!, _s4 = null!, _workshop = null!, _well = null!, _market = null!, _ledger = null!, _glow = null!;
        private Transform _tavi = null!, _villager = null!;
        private readonly List<SpriteRenderer> _lanterns = new List<SpriteRenderer>();
        private readonly List<(Transform t, string name)> _taviParts = new List<(Transform, string)>();
        private readonly List<(Transform t, string name)> _villagerParts = new List<(Transform, string)>();
        private float _clock, _reactAt = float.NegativeInfinity;
        private float _s2From, _s2To, _s4From, _s4To, _fadeT = 1f, _fadeLen;
        private VisualElement? _dialogueRoot;
        private System.Action<DialogueAction>? _onAction;
        private System.Action? _onSkip;
        private bool _reduced, _taviOn, _discoveryUnlocked, _discoveryReviewed;
        private int _worldArc;

        public bool ReducedMotion { get => _reduced; set { _reduced = value; Tick(_clock); } }
        public float TextScale { get; set; } = 1f;
        public SettlementFrame? Frame { get; private set; }
        public DialogueSequence? Dialogue { get; private set; }
        public string LocationId => SettlementArt.LocationId;
        public string CharacterId => SettlementArt.TaviId;
        public IReadOnlyCollection<string> MissingKeys => _resolver.MissingKeys;
        public bool TaviVisible => _taviOn;
        public bool VillagerVisible => Frame != null && Frame.VillagerPresent && _villagerParts.Count > 0;
        public bool LedgerTappable => SettlementArt.LedgerTappable(_discoveryUnlocked, Frame?.Arc ?? 0);
        public SpriteRenderer Glow => _glow;
        public IReadOnlyList<SpriteRenderer> Lanterns => _lanterns;
        public IReadOnlyList<(Transform t, string name)> TaviPartsList => _taviParts;
        public IReadOnlyList<(Transform t, string name)> VillagerPartsList => _villagerParts;
        public float TendedAlpha => _s2.color.a;
        public float LitAlpha => _s4.color.a;
        public bool WorkshopShown => _workshop.enabled;
        public bool WellShown => _well.enabled;
        public bool MarketShown => _market.enabled;

        public void Build(IPresentationAssetCatalog<string>? catalog = null)
        {
            if (catalog == null)
            {
                var d = new DictionaryAssetCatalog<string>();
                foreach (var kv in SettlementArt.CatalogEntries()) d.Add(kv.Key, kv.Value);
                catalog = d;
            }
            _resolver = new PresentationAssetResolver<string>(catalog);
            _s0 = Layer("ground_s0", 0); _s2 = Layer("ground_s2", 1);
            _workshop = Layer("workshop", 2); _well = Layer("well", 3); _market = Layer("market", 4);
            _s4 = Layer("ground_s4", 5);
            var ring = Sprite.Create(GlowRing(), new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 64f);
            for (int i = 0; i < SettlementArt.Lanterns.Length; i++)
            {
                var l = Layer("lantern_glow_" + i, 6); l.sprite = ring;
                var (x, y) = SettlementArt.Lanterns[i];
                l.transform.localPosition = ArtToWorld(x / 720f, y / 1280f);
                l.transform.localScale = new Vector3(0.30f, 0.30f, 1f);
                l.enabled = false; _lanterns.Add(l);
            }
            _ledger = Layer("ledger", 7); _glow = Layer("ledger_glow", 8);
            _ledger.sprite = SpriteFor(SettlementArt.LedgerSprite, new Vector2(0.5f, 0.5f));
            _ledger.transform.localPosition = ArtToWorld(SettlementArt.LedgerX, SettlementArt.LedgerY);
            _ledger.transform.localScale = new Vector3(SettlementArt.LedgerWorldScale, SettlementArt.LedgerWorldScale, 1f);
            _ledger.enabled = false;
            _glow.sprite = ring; _glow.transform.localPosition = _ledger.transform.localPosition;
            _glow.transform.localScale = new Vector3(0.42f, 0.42f, 1f); _glow.enabled = false;
            _villager = Figure("npc.villager", SettlementArt.VillagerX, SettlementArt.VillagerFeetY, SettlementArt.VillagerHeightShare, SettlementArt.VillagerCanvasH);
            BuildParts(_villager, SettlementArt.ResourceFolder, SettlementArt.VillagerParts, SettlementArt.VillagerCanvasW, SettlementArt.VillagerCanvasH, 10, _villagerParts);
            _tavi = Figure("npc.tavi", SettlementArt.TaviX, SettlementArt.TaviFeetY, SettlementArt.TaviHeightShare, RiverIntakeArt.TaviCanvasH);
            BuildParts(_tavi, RiverIntakeArt.ResourceFolder, RiverIntakeArt.TaviParts, RiverIntakeArt.TaviCanvasW, RiverIntakeArt.TaviCanvasH, 14, _taviParts);
            SetTavi(false); SetVillager(false);
        }

        private static Vector3 ArtToWorld(float ax, float ay) => new Vector3((ax - 0.5f) * ViewW, (0.5f - ay) * ViewH, 0f);

        private Transform Figure(string name, float ax, float feetY, float heightShare, int canvasH)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            go.transform.localPosition = ArtToWorld(ax, feetY);
            float s = heightShare * ViewH / (canvasH / PixelsPerUnit);
            go.transform.localScale = new Vector3(s, s, 1f);
            return go.transform;
        }

        private static void BuildParts(Transform root, string folder, (string name, int x, int y, int w, int h, int px, int py, int order)[] parts,
            int canvasW, int canvasH, int baseOrder, List<(Transform, string)> into)
        {
            foreach (var p in parts)
            {
                var tex = Resources.Load<Texture2D>(folder + p.name);
                if (tex == null) continue;
                var go = new GameObject(p.name); go.transform.SetParent(root, false);
                var r = go.AddComponent<SpriteRenderer>(); r.sortingOrder = baseOrder + p.order;
                var pivot = new Vector2((p.px - p.x) / (float)p.w, 1f - (p.py - p.y) / (float)p.h);
                r.sprite = Sprite.Create(tex, new Rect(0, 0, Mathf.Min(p.w, tex.width), Mathf.Min(p.h, tex.height)), pivot, PixelsPerUnit);
                go.transform.localPosition = new Vector3((p.px - canvasW / 2f) / PixelsPerUnit, (canvasH - p.py) / PixelsPerUnit, 0f);
                into.Add((go.transform, p.name));
            }
        }

        private static Texture2D GlowRing()
        {
            var t = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(32, 32)) / 32f;
                float ring = Mathf.Exp(-Mathf.Pow((d - 0.72f) / 0.12f, 2f)), core = Mathf.Clamp01(1f - d) * 0.25f;
                t.SetPixel(x, y, new Color(0.898f, 0.729f, 0.412f, Mathf.Clamp01(ring + core)));
            }
            t.Apply(); return t;
        }

        public void SetDiscovery(bool unlocked, bool reviewed) { _discoveryUnlocked = unlocked; _discoveryReviewed = reviewed; Tick(_clock); }
        /// <summary>The region's SettlementProgression arc (normally from <see cref="ShowWorld"/>).</summary>
        public void SetSettlementStage(int arc) { _worldArc = arc; }
        public void React() { _reactAt = _clock; Tick(_clock); }

        private void SetTavi(bool on)
        {
            _taviOn = on && _taviParts.Count > 0;
            foreach (var p in _taviParts) p.t.gameObject.SetActive(_taviOn);
        }
        private void SetVillager(bool on) { foreach (var p in _villagerParts) p.t.gameObject.SetActive(on); }

        public void Tick(float t)
        {
            _clock = t;
            var tp = RiverIntakeArt.IdlePose(t, ReducedMotion);
            var re = TrailheadArt.ReactionPose(t - _reactAt, ReducedMotion);
            foreach (var (tr, name) in _taviParts)
            {
                float deg = name.EndsWith("head") ? tp.head + re.head : name.EndsWith("bandana_tail") ? tp.bandana : 0f;
                tr.localRotation = Quaternion.Euler(0, 0, deg);
                if (name.EndsWith("body")) tr.localScale = new Vector3(1f, 1f + tp.breath, 1f);
            }
            var vp = SettlementArt.IdlePose(t, ReducedMotion);
            foreach (var (tr, name) in _villagerParts)
            {
                tr.localRotation = Quaternion.Euler(0, 0, name.EndsWith("head") ? vp.head : 0f);
                if (name.EndsWith("body")) tr.localScale = new Vector3(1f, 1f + vp.breath, 1f);
            }
            int arc = Frame?.Arc ?? 0;
            bool lit = SettlementArt.LanternsLit(arc);
            for (int i = 0; i < _lanterns.Count; i++)
            {
                _lanterns[i].enabled = lit;
                if (lit) _lanterns[i].color = new Color(1f, 1f, 1f, SettlementArt.LanternAlpha(t, i, ReducedMotion));
            }
            _ledger.enabled = LedgerTappable && _ledger.sprite != null;
            bool glow = SettlementArt.LedgerGlow(_discoveryUnlocked, arc, _discoveryReviewed);
            _glow.enabled = glow;
            if (glow) _glow.color = new Color(1f, 1f, 1f, SettlementArt.GlowAlpha(t, ReducedMotion));
        }

        private SpriteRenderer Layer(string name, int order)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>(); r.sortingOrder = order; return r;
        }

        /// <summary>Settlement art by bare name; shared art (Tavi) by its full Resources path.</summary>
        private Sprite? SpriteFor(string? resource, Vector2 pivot)
        {
            if (string.IsNullOrEmpty(resource)) return null;
            string id = resource + pivot;
            if (_sprites.TryGetValue(id, out var cached)) return cached;
            var path = resource!.Contains("/") ? resource : SettlementArt.ResourceFolder + resource;
            var tex = Resources.Load<Texture2D>(path);
            Sprite? s = tex == null ? null : Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, PixelsPerUnit);
            if (s != null) _sprites[id] = s;
            return s;
        }

        public void ShowWorld(WorldViewReadModel view) { if (view != null) _worldArc = view.SettlementStage; }
        public ILandmarkView? FindLandmark(string locationId) => locationId == SettlementArt.LocationId ? this : null;

        public void Show(LandmarkPresentation landmark)
        {
            var f = SettlementArt.Map(landmark, _worldArc, _resolver);
            Frame = f;
            var c = new Vector2(0.5f, 0.5f);
            _s0.sprite = SpriteFor(f.GroundAbandoned, c); _s2.sprite = SpriteFor(f.GroundTended, c); _s4.sprite = SpriteFor(f.GroundLit, c);
            _workshop.sprite = SpriteFor(f.Workshop, c); _workshop.enabled = _workshop.sprite != null;
            _well.sprite = SpriteFor(f.Well, c); _well.enabled = _well.sprite != null;
            _market.sprite = SpriteFor(f.Market, c); _market.enabled = _market.sprite != null;
            SetVillager(f.VillagerPresent);
            _s2From = _s2.color.a; _s2To = f.TendedShare; _s4From = _s4.color.a; _s4To = f.LitShare;
            _fadeLen = TrailheadArt.TransitionSeconds(ReducedMotion);
            _fadeT = _fadeLen <= 0f ? 1f : 0f;
            if (_fadeT >= 1f) { SetAlpha(_s2, _s2To); SetAlpha(_s4, _s4To); }
            Tick(_clock);
        }

        private static void SetAlpha(SpriteRenderer r, float a) { var col = r.color; col.a = a; r.color = col; }
        private void Update()
        {
            if (_fadeT < 1f)
            {
                _fadeT = Mathf.Min(1f, _fadeT + Time.deltaTime / Mathf.Max(0.0001f, _fadeLen));
                SetAlpha(_s2, Mathf.Lerp(_s2From, _s2To, _fadeT)); SetAlpha(_s4, Mathf.Lerp(_s4From, _s4To, _fadeT));
            }
            Tick(Time.time);
        }
        public void Settle() { _fadeT = 1f; SetAlpha(_s2, _s2To); SetAlpha(_s4, _s4To); }

        public ICharacterView? FindCharacter(string characterId) => characterId == SettlementArt.TaviId ? this : null;
        public void Show(CharacterPresentation character) => SetTavi(character.LocationId == SettlementArt.LocationId);
        public void React(CharacterReaction reaction) { }

        public void BindDialogue(VisualElement root, System.Action<DialogueAction> onAction, System.Action onSkip)
        { _dialogueRoot = root; _onAction = onAction; _onSkip = onSkip; }
        public void ShowDialogue(DialogueSequence sequence) { Dialogue = sequence; RedrawDialogue(); }
        public void HideDialogue() { Dialogue = null; RedrawDialogue(); }
        public void RedrawDialogue()
        {
            if (_dialogueRoot == null) return;
            _dialogueRoot.Clear();
            var beat = Dialogue?.Current;
            if (Dialogue == null || beat == null) return;
            _dialogueRoot.Add(TrailheadDialoguePanel.Build(beat, Dialogue.Actions, SpriteFor(_resolver.Resolve(beat.PortraitKey + "@" + beat.Expression).Asset, new Vector2(0.5f, 0.5f))?.texture,
                a => _onAction?.Invoke(a), () => _onSkip?.Invoke(), TextScale));
        }
    }
}
