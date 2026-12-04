using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using WalkGame.Application.ReadModels;

namespace WalkGame.Shell.Presentation
{
    /// <summary>
    /// D-227: the painted East Wetland (direction A), fifth Region-1 place. Ground S0 → S2 → S3 → S4 by the landmark
    /// stage (water seeps back while the drainage is built), the boardwalk overlay once it is raised, Rowan (same cut-out
    /// as the Canopy Grove) while the marsh heals, and the returning cranes on the islet as the optional find with a honey
    /// glow. Static under reduced motion. Presentation only.
    /// </summary>
    public sealed class WetlandSceneView : MonoBehaviour, IPaintedPlaceView
    {
        public const float PixelsPerUnit = 100f;
        private const float ViewW = 7.2f, ViewH = 12.8f;
        private PresentationAssetResolver<string> _resolver = new PresentationAssetResolver<string>(new DictionaryAssetCatalog<string>());
        private readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
        private SpriteRenderer _s0 = null!, _s2 = null!, _s3 = null!, _s4 = null!, _boardwalk = null!, _cranes = null!, _glow = null!;
        private Transform _rowan = null!, _cranesRoot = null!;
        private readonly List<(Transform t, string name)> _rowanParts = new List<(Transform, string)>();
        private float _clock, _reactAt = float.NegativeInfinity, _cranesScale = 1f;
        private readonly float[] _from = new float[3], _to = new float[3];
        private float _fadeT = 1f, _fadeLen;
        private VisualElement? _dialogueRoot;
        private System.Action<DialogueAction>? _onAction;
        private System.Action? _onSkip;
        private bool _reduced, _rowanOn, _discoveryUnlocked, _discoveryReviewed;

        public bool ReducedMotion { get => _reduced; set { _reduced = value; Tick(_clock); } }
        public float TextScale { get; set; } = 1f;
        public WetlandFrame? Frame { get; private set; }
        public DialogueSequence? Dialogue { get; private set; }
        public string LocationId => WetlandArt.LocationId;
        public string CharacterId => WetlandArt.RowanId;
        public IReadOnlyCollection<string> MissingKeys => _resolver.MissingKeys;
        public bool RowanVisible => _rowanOn;
        public bool CranesVisible => _cranes.enabled;
        public bool CranesTappable => WetlandArt.CranesTappable(_discoveryUnlocked, Frame?.StageIndex ?? 0) && _cranes.sprite != null;
        public bool BoardwalkShown => _boardwalk.enabled;
        public SpriteRenderer Glow => _glow;
        public Transform CranesRoot => _cranesRoot;
        public IReadOnlyList<(Transform t, string name)> RowanPartsList => _rowanParts;
        public float WaterAlpha => _s2.color.a;
        public float SedgeAlpha => _s3.color.a;
        public float FlourishAlpha => _s4.color.a;

        public void Build(IPresentationAssetCatalog<string>? catalog = null)
        {
            if (catalog == null)
            {
                var d = new DictionaryAssetCatalog<string>();
                foreach (var kv in WetlandArt.CatalogEntries()) d.Add(kv.Key, kv.Value);
                catalog = d;
            }
            _resolver = new PresentationAssetResolver<string>(catalog);
            _s0 = Layer("ground_s0", 0); _s2 = Layer("ground_s2", 1); _s3 = Layer("ground_s3", 2); _s4 = Layer("ground_s4", 3);
            _boardwalk = Layer("boardwalk", 4);
            foreach (var r in new[] { _s2, _s3, _s4 }) SetAlpha(r, 0f);
            // Cranes: one cut-out pair standing on the islet (pivot at their feet), with the find glow behind them.
            _cranesRoot = new GameObject("cranes_root").transform; _cranesRoot.SetParent(transform, false);
            _cranesRoot.localPosition = ArtToWorld(WetlandArt.CranesX, WetlandArt.CranesFeetY);
            var ring = Sprite.Create(GlowRing(), new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 64f);
            _glow = Layer("cranes_glow", 6); _glow.sprite = ring; _glow.transform.SetParent(_cranesRoot, false);
            _glow.transform.localPosition = new Vector3(0f, WetlandArt.CranesHeightShare * ViewH * 0.5f, 0f);
            _glow.transform.localScale = new Vector3(0.55f, 0.55f, 1f); _glow.enabled = false;
            _cranes = Layer("cranes", 7); _cranes.transform.SetParent(_cranesRoot, false);
            _cranes.sprite = SpriteFor(WetlandArt.CranesSprite, new Vector2(0.5f, 0f));
            if (_cranes.sprite != null)
            {
                _cranesScale = WetlandArt.CranesHeightShare * ViewH / (_cranes.sprite.rect.height / PixelsPerUnit);
                _cranes.transform.localScale = new Vector3(_cranesScale, _cranesScale, 1f);
            }
            _cranes.enabled = false;
            _rowan = new GameObject("npc.rowan").transform; _rowan.SetParent(transform, false);
            _rowan.localPosition = ArtToWorld(WetlandArt.RowanX, WetlandArt.RowanFeetY);
            float s = WetlandArt.RowanHeightShare * ViewH / (CanopyGroveArt.RowanCanvasH / PixelsPerUnit);
            _rowan.localScale = new Vector3(s, s, 1f);
            BuildParts(_rowan, CanopyGroveArt.ResourceFolder, CanopyGroveArt.RowanParts, CanopyGroveArt.RowanCanvasW, CanopyGroveArt.RowanCanvasH, 10, _rowanParts);
            SetRowan(false);
        }

        private static Vector3 ArtToWorld(float ax, float ay) => new Vector3((ax - 0.5f) * ViewW, (0.5f - ay) * ViewH, 0f);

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
        public void React() { _reactAt = _clock; Tick(_clock); }

        private void SetRowan(bool on)
        {
            _rowanOn = on && _rowanParts.Count > 0;
            foreach (var p in _rowanParts) p.t.gameObject.SetActive(_rowanOn);
        }

        public void Tick(float t)
        {
            _clock = t;
            var rp = CanopyGroveArt.IdlePose(t, ReducedMotion);
            var re = TrailheadArt.ReactionPose(t - _reactAt, ReducedMotion);
            foreach (var (tr, name) in _rowanParts)
            {
                tr.localRotation = Quaternion.Euler(0, 0, name.EndsWith("head") ? rp.head + re.head : 0f);
                if (name.EndsWith("body")) tr.localScale = new Vector3(1f, 1f + rp.breath, 1f);
            }
            int idx = Frame?.StageIndex ?? 0;
            _cranes.enabled = WetlandArt.CranesPresent(idx) && _cranes.sprite != null;
            if (_cranes.enabled)
            {
                float bob = WetlandArt.CranesBob(t, ReducedMotion);
                _cranes.transform.localScale = new Vector3(_cranesScale, _cranesScale * (1f + bob), 1f);
            }
            bool glow = WetlandArt.CranesGlow(_discoveryUnlocked, idx, _discoveryReviewed) && _cranes.enabled;
            _glow.enabled = glow;
            if (glow) _glow.color = new Color(1f, 1f, 1f, WetlandArt.GlowAlpha(t, ReducedMotion));
        }

        private SpriteRenderer Layer(string name, int order)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>(); r.sortingOrder = order; return r;
        }

        /// <summary>Wetland art by bare name; shared art (Rowan) by its full Resources path.</summary>
        private Sprite? SpriteFor(string? resource, Vector2 pivot)
        {
            if (string.IsNullOrEmpty(resource)) return null;
            string id = resource + pivot;
            if (_sprites.TryGetValue(id, out var cached)) return cached;
            var path = resource!.Contains("/") ? resource : WetlandArt.ResourceFolder + resource;
            var tex = Resources.Load<Texture2D>(path);
            Sprite? s = tex == null ? null : Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, PixelsPerUnit);
            if (s != null) _sprites[id] = s;
            return s;
        }

        public void ShowWorld(WorldViewReadModel view) { }
        public ILandmarkView? FindLandmark(string locationId) => locationId == WetlandArt.LocationId ? this : null;

        public void Show(LandmarkPresentation landmark)
        {
            var f = WetlandArt.Map(landmark, _resolver);
            Frame = f;
            var c = new Vector2(0.5f, 0.5f);
            _s0.sprite = SpriteFor(f.GroundDrained, c); _s2.sprite = SpriteFor(f.GroundWater, c);
            _s3.sprite = SpriteFor(f.GroundSedges, c); _s4.sprite = SpriteFor(f.GroundFlourishing, c);
            _boardwalk.sprite = SpriteFor(f.Boardwalk, c); _boardwalk.enabled = _boardwalk.sprite != null;
            var layers = new[] { _s2, _s3, _s4 };
            float[] targets = { f.WaterShare, f.SedgeShare, f.FlourishShare };
            for (int i = 0; i < 3; i++) { _from[i] = layers[i].color.a; _to[i] = targets[i]; }
            _fadeLen = TrailheadArt.TransitionSeconds(ReducedMotion);
            _fadeT = _fadeLen <= 0f ? 1f : 0f;
            if (_fadeT >= 1f) Settle();
            Tick(_clock);
        }

        private static void SetAlpha(SpriteRenderer r, float a) { var col = r.color; col.a = a; r.color = col; }
        private void Update()
        {
            if (_fadeT < 1f)
            {
                _fadeT = Mathf.Min(1f, _fadeT + Time.deltaTime / Mathf.Max(0.0001f, _fadeLen));
                SetAlpha(_s2, Mathf.Lerp(_from[0], _to[0], _fadeT)); SetAlpha(_s3, Mathf.Lerp(_from[1], _to[1], _fadeT)); SetAlpha(_s4, Mathf.Lerp(_from[2], _to[2], _fadeT));
            }
            Tick(Time.time);
        }
        public void Settle() { _fadeT = 1f; SetAlpha(_s2, _to[0]); SetAlpha(_s3, _to[1]); SetAlpha(_s4, _to[2]); }

        public ICharacterView? FindCharacter(string characterId) => characterId == WetlandArt.RowanId ? this : null;
        public void Show(CharacterPresentation character) => SetRowan(character.LocationId == WetlandArt.LocationId);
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
