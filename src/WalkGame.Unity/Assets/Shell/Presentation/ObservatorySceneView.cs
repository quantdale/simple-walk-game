using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using WalkGame.Application.ReadModels;

namespace WalkGame.Shell.Presentation
{
    /// <summary>
    /// D-228: the painted Ridge Observatory (direction A), sixth Region-1 place. Ground S0 → S2 → S4 by the four-step arc
    /// (the working plate fades in while the dome is refitted), the brass survey rig on the terrace once it is calibrated,
    /// Eli (new cut-out, three expressions) after the lookout opens, and the dome star chart as the optional find with a honey
    /// glow over the dome. Static under reduced motion. Presentation only.
    /// </summary>
    public sealed class ObservatorySceneView : MonoBehaviour, IPaintedPlaceView
    {
        public const float PixelsPerUnit = 100f;
        private const float ViewW = 7.2f, ViewH = 12.8f;
        private PresentationAssetResolver<string> _resolver = new PresentationAssetResolver<string>(new DictionaryAssetCatalog<string>());
        private readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
        private SpriteRenderer _s0 = null!, _s2 = null!, _s4 = null!, _rig = null!, _glow = null!;
        private Transform _eli = null!;
        private readonly List<(Transform t, string name)> _eliParts = new List<(Transform, string)>();
        private float _clock, _reactAt = float.NegativeInfinity;
        private readonly float[] _from = new float[2], _to = new float[2];
        private float _fadeT = 1f, _fadeLen;
        private VisualElement? _dialogueRoot;
        private System.Action<DialogueAction>? _onAction;
        private System.Action? _onSkip;
        private bool _reduced, _eliOn, _discoveryUnlocked, _discoveryReviewed;

        public bool ReducedMotion { get => _reduced; set { _reduced = value; Tick(_clock); } }
        public float TextScale { get; set; } = 1f;
        public ObservatoryFrame? Frame { get; private set; }
        public DialogueSequence? Dialogue { get; private set; }
        public string LocationId => ObservatoryArt.LocationId;
        public string CharacterId => ObservatoryArt.EliId;
        public IReadOnlyCollection<string> MissingKeys => _resolver.MissingKeys;
        public bool EliVisible => _eliOn;
        public bool RigShown => _rig.enabled;
        public bool ChartTappable => ObservatoryArt.ChartTappable(_discoveryUnlocked, Frame?.Arc ?? 0);
        public SpriteRenderer Glow => _glow;
        public IReadOnlyList<(Transform t, string name)> EliPartsList => _eliParts;
        public float WorkingAlpha => _s2.color.a;
        public float RestoredAlpha => _s4.color.a;

        public void Build(IPresentationAssetCatalog<string>? catalog = null)
        {
            if (catalog == null)
            {
                var d = new DictionaryAssetCatalog<string>();
                foreach (var kv in ObservatoryArt.CatalogEntries()) d.Add(kv.Key, kv.Value);
                catalog = d;
            }
            _resolver = new PresentationAssetResolver<string>(catalog);
            _s0 = Layer("ground_s0", 0); _s2 = Layer("ground_s2", 1); _s4 = Layer("ground_s4", 2);
            SetAlpha(_s2, 0f); SetAlpha(_s4, 0f);
            // Star chart glow: a honey ring over the dome, where the chart is drawn (Region1DiscoveryCopy).
            var ring = Sprite.Create(GlowRing(), new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 64f);
            _glow = Layer("chart_glow", 5); _glow.sprite = ring;
            _glow.transform.localPosition = ArtToWorld(ObservatoryArt.DomeX, ObservatoryArt.DomeY);
            float g = ObservatoryArt.DomeGlowShare * ViewW; _glow.transform.localScale = new Vector3(g, g, 1f); _glow.enabled = false;
            // Survey rig: one cut-out on the terrace, pivot at the tripod feet.
            _rig = Layer("survey_rig", 6);
            _rig.transform.localPosition = ArtToWorld(ObservatoryArt.RigX, ObservatoryArt.RigFeetY);
            _rig.enabled = false;
            _eli = new GameObject("npc.eli").transform; _eli.SetParent(transform, false);
            _eli.localPosition = ArtToWorld(ObservatoryArt.EliX, ObservatoryArt.EliFeetY);
            float s = ObservatoryArt.EliHeightShare * ViewH / (ObservatoryArt.EliCanvasH / PixelsPerUnit);
            _eli.localScale = new Vector3(s, s, 1f);
            BuildParts(_eli, ObservatoryArt.ResourceFolder, ObservatoryArt.EliParts, ObservatoryArt.EliCanvasW, ObservatoryArt.EliCanvasH, 10, _eliParts);
            SetEli(false);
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

        private void SetEli(bool on)
        {
            _eliOn = on && _eliParts.Count > 0;
            foreach (var p in _eliParts) p.t.gameObject.SetActive(_eliOn);
        }

        public void Tick(float t)
        {
            _clock = t;
            var ip = CanopyGroveArt.IdlePose(t, ReducedMotion);
            var re = TrailheadArt.ReactionPose(t - _reactAt, ReducedMotion);
            foreach (var (tr, name) in _eliParts)
            {
                tr.localRotation = Quaternion.Euler(0, 0, name.EndsWith("head") ? ip.head + re.head : 0f);
                if (name.EndsWith("body")) tr.localScale = new Vector3(1f, 1f + ip.breath, 1f);
            }
            bool glow = ObservatoryArt.ChartGlow(_discoveryUnlocked, Frame?.Arc ?? 0, _discoveryReviewed);
            _glow.enabled = glow;
            if (glow) _glow.color = new Color(1f, 1f, 1f, ObservatoryArt.GlowAlpha(t, ReducedMotion));
        }

        private SpriteRenderer Layer(string name, int order)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>(); r.sortingOrder = order; return r;
        }

        private Sprite? SpriteFor(string? resource, Vector2 pivot)
        {
            if (string.IsNullOrEmpty(resource)) return null;
            string id = resource + pivot;
            if (_sprites.TryGetValue(id, out var cached)) return cached;
            var path = resource!.Contains("/") ? resource : ObservatoryArt.ResourceFolder + resource;
            var tex = Resources.Load<Texture2D>(path);
            Sprite? s = tex == null ? null : Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, PixelsPerUnit);
            if (s != null) _sprites[id] = s;
            return s;
        }

        public void ShowWorld(WorldViewReadModel view) { }
        public ILandmarkView? FindLandmark(string locationId) => locationId == ObservatoryArt.LocationId ? this : null;

        public void Show(LandmarkPresentation landmark)
        {
            var f = ObservatoryArt.Map(landmark, _resolver);
            Frame = f;
            var c = new Vector2(0.5f, 0.5f);
            _s0.sprite = SpriteFor(f.GroundAbandoned, c); _s2.sprite = SpriteFor(f.GroundWorking, c); _s4.sprite = SpriteFor(f.GroundRestored, c);
            _rig.sprite = SpriteFor(f.Rig, new Vector2(0.5f, 0f)); _rig.enabled = _rig.sprite != null;
            if (_rig.sprite != null)
            {
                float rs = ObservatoryArt.RigHeightShare * ViewH / (_rig.sprite.rect.height / PixelsPerUnit);
                _rig.transform.localScale = new Vector3(rs, rs, 1f);
            }
            _from[0] = _s2.color.a; _to[0] = f.WorkingShare; _from[1] = _s4.color.a; _to[1] = f.RestoredShare;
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
                SetAlpha(_s2, Mathf.Lerp(_from[0], _to[0], _fadeT)); SetAlpha(_s4, Mathf.Lerp(_from[1], _to[1], _fadeT));
            }
            Tick(Time.time);
        }
        public void Settle() { _fadeT = 1f; SetAlpha(_s2, _to[0]); SetAlpha(_s4, _to[1]); }

        public ICharacterView? FindCharacter(string characterId) => characterId == ObservatoryArt.EliId ? this : null;
        public void Show(CharacterPresentation character) => SetEli(character.LocationId == ObservatoryArt.LocationId);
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
