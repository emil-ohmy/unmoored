using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MyGame
{
    // The chart of the Hub's waters (the user, 2026-11-18: "a stylized minimap when you are on the boat... unexplored
    // things as '?', and when found, it highlights it"; then "create a map function for real... a tab in the menu with a
    // hotkey"). An ink night-chart, north up, the islands drawn in ink (baked by hub_drawn.py: tools/blender/chart.py).
    // Seen two ways, each a ChartView: small in the corner while you row, centred on the boat; and whole, on the
    // character screen's Map page (M; Select on a gamepad), you marked on it. An island you haven't found is a dark
    // smudge with a "?" on it (on the rim, pointing, if it's off the chart); come within `findWithin` of its shore, by
    // boat or on foot, and it's found: the next time a chart is in front of you, its ink spreads from where you found
    // it, its coast glows gold, its name is written in, the "?" goes. Lit lanterns show as small flames.
    // Drawn by MyGame/Chart.
    public sealed class ChartMap : MonoBehaviour
    {
        [System.Serializable]
        public struct Island
        {
            public int id;          // its number in the ids texture (1..8)
            public string name;     // as the chart calls it
            public string place;    // ferryman, respite, rock
            public Vector2 centre;  // (e, n)
            public float radius;
        }

        // One drawing of the chart: a disc of ink, its "?"s, names and lanterns over it.
        public sealed class View
        {
            public RectTransform panel;
            public RawImage ink;
            public Material material;
            public Text[] marks, names;
            public Image[] bands;
            public Image[] flames = new Image[0];
            public float diameter;
        }

        public static ChartMap Instance { get; private set; }

        public Texture2D art, ids;  // the baked chart; ids: R the island, G how far from its shore (read here too)
        public Material material;   // MyGame/Chart
        public Rect chartRect;      // (e0, n0, width, height) in metres
        public float far = 25f;     // the ids' G at 1
        public Island[] islands = new Island[0];
        public string[] knownFromStart = { "ferryman" };
        public Font titleFont, textFont;
        public float findWithin = 7f;   // how near its shore you must come
        public float viewRadius = 42f;  // the corner chart: metres from its centre to its rim
        public float diameter = 360f;   // the corner chart, on screen (1080p reference)
        public float revealSeconds = 2.6f;
        public AudioClip inked;

        public bool Showing => group != null && group.alpha > 0.5f;
        public float Alpha => group != null ? group.alpha : 0f;
        public IEnumerable<string> Charted => islands.Where((_, k) => found[k]).Select(i => i.name);
        public bool IsCharted(string name) => islands.Select((isle, k) => (isle, k)).Any(x => x.isle.name == name && found[x.k]);
        public bool IsInked(string name) => islands.Select((isle, k) => (isle, k)).Any(x => x.isle.name == name && reveal[x.k] >= 1f);
        public int QuestionMarksShown => QuestionMarksOn(corner);
        public int QuestionMarksOn(View view) => view == null ? 0 : view.marks.Count(m => m != null && m.gameObject.activeSelf && m.color.a > 0.3f);
        // Where you are on the chart (e, n): the boat while you row, else you.
        public Vector2 You { get; private set; }
        public bool OnFoot { get; private set; } = true;

        Apprentice apprentice;
        Boat boat;
        CanvasGroup group;
        View corner;
        bool[] found;
        float[] reveal, glow;
        Vector4[] revealFrom;
        MooringPost[] posts = new MooringPost[0];
        readonly Vector4[] wake = new Vector4[12];
        int wakeNext;
        float wakeAt, lookAgain, wholeShownAt = -10f;
        Vector2 heading = Vector2.up;
        AudioSource voice;
        readonly List<View> views = new List<View>();
        const int MaxIslands = 32; // (the chart shader's arrays: 2026-12-03, the blueprint's twenty-odd islands; was 8)
        readonly float[] revealArray = new float[MaxIslands], glowArray = new float[MaxIslands];
        readonly Vector4[] fromArray = new Vector4[MaxIslands];
        static readonly Color Lettering = UiKit.Hex(0x2a1e14), Parchment = UiKit.Hex(0xd8ccae);

        void Awake()
        {
            Instance = this;
            int n = islands.Length;
            found = new bool[n];
            reveal = new float[n];
            glow = new float[n];
            revealFrom = new Vector4[n];
            for (int k = 0; k < n; k++)
                if (knownFromStart.Contains(islands[k].place))
                {
                    found[k] = true;
                    reveal[k] = 1f;
                }
            for (int w = 0; w < wake.Length; w++)
                wake[w] = new Vector4(0f, 0f, 1f, 0f);

            var canvasGo = new GameObject("Chart Canvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5; // over the HUD's bars (they don't meet), under menus and the fader
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            group = canvasGo.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = group.blocksRaycasts = false;
            // Bottom right, above the Obols, clear of the prompts in the middle; tight to the edge (the user, 2026-12-04:
            // further in, it was sometimes in the way of the Apprentice rowing).
            var holder = UiKit.Rect(canvasGo.transform, "Chart", new Vector2(1f, 0f), new Vector2(-diameter / 2f - 14f, diameter / 2f + 104f), new Vector2(diameter, diameter));
            corner = NewView(holder, diameter);

            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0f;
            voice.ignoreListenerPause = true;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            foreach (var v in views)
                if (v.material != null)
                    Destroy(v.material);
        }

        // From a save: these were found already (no ink spreading, no glow).
        public void Restore(IEnumerable<string> charted)
        {
            var set = new HashSet<string>(charted ?? Enumerable.Empty<string>());
            for (int k = 0; k < islands.Length; k++)
                if (set.Contains(islands[k].name))
                {
                    found[k] = true;
                    reveal[k] = 1f;
                    glow[k] = 0f;
                }
        }

        // A drawing of the chart `size` across, filling `parent` (centred in it).
        public View NewView(RectTransform parent, float size)
        {
            var v = new View { diameter = size };
            v.panel = UiKit.Rect(parent, "Chart View", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            var shadow = UiKit.Image(v.panel, "Shadow", UiKit.SoftDot, Color.black.WithAlpha(0.75f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(size * 1.32f, size * 1.32f));
            shadow.raycastTarget = false;
            var inkGo = new GameObject("Ink", typeof(RectTransform), typeof(RawImage));
            inkGo.transform.SetParent(v.panel, false);
            UiKit.Stretch((RectTransform)inkGo.transform);
            v.ink = inkGo.GetComponent<RawImage>();
            v.ink.raycastTarget = false;
            if (material != null)
            {
                v.material = new Material(material);
                v.material.SetTexture("_Art", art);
                v.material.SetTexture("_Ids", ids);
                v.material.SetVector("_ChartRect", new Vector4(chartRect.x, chartRect.y, chartRect.width, chartRect.height));
                v.material.SetFloat("_Far", far);
                v.ink.material = v.material;
            }
            float scale = Mathf.Clamp(size / 360f, 1f, 1.6f); // (lettering a little larger on the big chart)
            // North, on the rim.
            Label(v, "N", titleFont, Mathf.RoundToInt(26 * scale), UiKit.Bone.WithAlpha(0.9f), new Vector2(0f, size * 0.5f * 0.93f + 1f));
            // A "?" on each island not yet found; its name once it is, lettered in ink on a band of parchment.
            int n = islands.Length;
            v.marks = new Text[n];
            v.names = new Text[n];
            v.bands = new Image[n];
            for (int k = 0; k < n; k++)
            {
                v.marks[k] = Label(v, "?", titleFont, Mathf.RoundToInt(40 * scale), UiKit.Info, Vector2.zero);
                v.bands[k] = UiKit.Image(v.panel, "Name Band", UiKit.Band, Parchment, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 30f * scale));
                v.names[k] = UiKit.Text(v.panel, islands[k].name, textFont, Mathf.RoundToInt(20 * scale), Lettering, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, 1f);
                v.names[k].text = islands[k].name;
                v.bands[k].rectTransform.sizeDelta = new Vector2(v.names[k].preferredWidth + 46f * scale, 30f * scale);
            }
            views.Add(v);
            return v;
        }

        static Text Label(View v, string content, Font font, int size, Color colour, Vector2 at)
        {
            var text = UiKit.Text(v.panel, content, font, size, colour, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), at, 0f);
            text.text = content;
            var o = text.gameObject.AddComponent<Outline>();
            o.effectColor = Color.black.WithAlpha(0.85f);
            o.effectDistance = new Vector2(1.5f, -1.5f);
            return text;
        }

        void Update()
        {
            if (UiKit.Now >= lookAgain)
            {
                lookAgain = UiKit.Now + 1f;
                if (apprentice == null) apprentice = FindAnyObjectByType<Apprentice>();
                if (boat == null) boat = FindAnyObjectByType<Boat>();
                var all = MooringPost.All.ToArray();
                if (all.Length != posts.Length)
                {
                    posts = all;
                    foreach (var v in views)
                    {
                        foreach (var f in v.flames)
                            if (f != null) Destroy(f.gameObject);
                        float s = Mathf.Clamp(v.diameter / 360f, 1f, 1.6f);
                        v.flames = posts.Select(p => UiKit.Image(v.panel, "Lantern", UiKit.Flame, UiKit.Ember, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16f, 24f) * s)).ToArray();
                    }
                }
            }
            if (apprentice == null)
                return;

            bool rowing = boat != null && boat.Rowing && boat.Rower == apprentice;
            Vector3 at = rowing ? boat.transform.position : apprentice.transform.position;
            You = new Vector2(at.x, at.z);
            OnFoot = !rowing;
            Find(at);

            float dt = UiKit.DeltaTime;
            bool show = rowing && apprentice.OpenMenu == null && !Pause.IsPaused;
            group.alpha = Mathf.MoveTowards(group.alpha, show ? 1f : 0f, dt / (show ? 0.5f : 0.35f));
            corner.panel.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, Mathf.SmoothStep(0f, 1f, group.alpha));

            if (rowing)
            {
                Vector3 f = boat.transform.forward;
                var flat = new Vector2(f.x, f.z);
                if (flat.sqrMagnitude > 0.01f)
                    heading = flat.normalized;
                if (Time.time >= wakeAt)
                {
                    wakeAt = Time.time + 0.35f;
                    wake[wakeNext] = new Vector4(at.x, at.z, 0f, 0f);
                    wakeNext = (wakeNext + 1) % wake.Length;
                }
            }
            else
            {
                Vector3 f = apprentice.transform.forward;
                var flat = new Vector2(f.x, f.z);
                if (flat.sqrMagnitude > 0.01f)
                    heading = flat.normalized;
            }
            for (int w = 0; w < wake.Length; w++)
                wake[w].z = Mathf.Min(1f, wake[w].z + Time.deltaTime / 4f);

            // Ink spreads only while a chart's in front of you: found ashore, it's waiting for you the next time you row
            // (or open the map).
            bool seen = Showing || UiKit.Now - wholeShownAt < 0.2f;
            for (int k = 0; k < islands.Length; k++)
            {
                if (found[k] && reveal[k] < 1f && seen)
                {
                    if (reveal[k] == 0f && inked != null)
                        voice.PlayOneShot(inked, 0.55f * Settings.Effects);
                    reveal[k] = Mathf.Min(1f, reveal[k] + dt / revealSeconds);
                    if (reveal[k] >= 1f)
                        glow[k] = 1f;
                }
                else if (reveal[k] >= 1f && glow[k] > 0f && seen)
                    glow[k] = Mathf.Max(0f, glow[k] - dt / 5f);
            }

            if (group.alpha > 0f)
                Draw(corner, You, viewRadius);
        }

        // The whole chart, as the Map page shows it (drawn each frame it's open: CharacterScreen).
        public void DrawWhole(View view)
        {
            wholeShownAt = UiKit.Now;
            Vector2 middle = chartRect.center;
            float radius = Mathf.Max(chartRect.width, chartRect.height) * 0.64f; // (every island within the rim)
            Draw(view, middle, radius);
        }

        void Find(Vector3 at)
        {
            if (ids == null || !ids.isReadable)
                return;
            float u = (at.x - chartRect.x) / chartRect.width, v = (at.z - chartRect.y) / chartRect.height;
            if (u < 0f || u > 1f || v < 0f || v > 1f)
                return;
            Color c = Pixel(u, v);
            int id = Mathf.RoundToInt(c.r * 255f);
            float shore = c.g * far;
            if (id <= 0 || shore > findWithin)
                return;
            for (int k = 0; k < islands.Length; k++)
                if (islands[k].id == id && !found[k])
                {
                    found[k] = true;
                    reveal[k] = 0f;
                    var isle = islands[k];
                    float spread = Vector2.Distance(new Vector2(at.x, at.z), isle.centre) + isle.radius + 14f;
                    revealFrom[k] = new Vector4(at.x, at.z, spread, 0f);
                }
        }

        void Draw(View view, Vector2 centre, float radius)
        {
            float now = UiKit.Now;
            if (view.material != null)
            {
                for (int k = 0; k < MaxIslands; k++)
                {
                    int slot = k;
                    int i = System.Array.FindIndex(islands, x => x.id == slot + 1);
                    revealArray[k] = i >= 0 ? reveal[i] : 0f;
                    glowArray[k] = i >= 0 ? glow[i] : 0f;
                    fromArray[k] = i >= 0 ? revealFrom[i] : Vector4.zero;
                }
                view.material.SetFloatArray("_Reveal", revealArray);
                view.material.SetFloatArray("_Glow", glowArray);
                view.material.SetVectorArray("_RevealFrom", fromArray);
                view.material.SetVectorArray("_Wake", wake);
                view.material.SetVector("_View", new Vector4(centre.x, centre.y, radius, now));
                view.material.SetVector("_Boat", new Vector4(heading.x, heading.y, 1f, OnFoot ? 1f : 0f));
                // (the glyph a constant size on screen, whatever the chart's scale)
                view.material.SetVector("_YouAt", new Vector4(You.x, You.y, 0.075f * 360f / view.diameter, 0f));
            }

            float half = view.diameter / 2f;
            float pulse = 0.5f + 0.5f * Mathf.Sin(now * 2.4f);
            for (int k = 0; k < islands.Length; k++)
            {
                Vector2 p = (islands[k].centre - centre) / radius; // in disc units
                float r = p.magnitude;
                bool onChart = r < 0.8f;
                // "?": on the island while it's on the chart, else on the rim pointing to it, smaller.
                var mark = view.marks[k];
                float markAlpha = found[k] ? Mathf.Clamp01(1f - reveal[k] * 3f) : 1f;
                mark.gameObject.SetActive(markAlpha > 0.01f && r < 3.2f);
                if (mark.gameObject.activeSelf)
                {
                    Vector2 shown = onChart ? p : p / r * 0.8f;
                    float bob = Mathf.Sin(now * 1.7f + k * 1.3f) * 3f;
                    mark.rectTransform.anchoredPosition = shown * half + new Vector2(0f, bob);
                    float size = (onChart ? 1f : 0.62f) * (found[k] ? 1f + reveal[k] * 1.5f : 1f);
                    mark.rectTransform.localScale = Vector3.one * size;
                    mark.color = Color.Lerp(UiKit.Info, Color.white, found[k] ? reveal[k] : pulse * 0.25f).WithAlpha(markAlpha * (onChart ? 1f : 0.75f));
                }
                // Its name, written in as the ink reaches the middle; kept within the rim.
                var name = view.names[k];
                float nameAlpha = found[k] ? Mathf.Clamp01((reveal[k] - 0.45f) / 0.4f) : 0f;
                Vector2 at = p + new Vector2(0f, -Mathf.Min(islands[k].radius, 14f) / radius - 0.05f);
                bool shownName = nameAlpha > 0.01f && at.magnitude < 0.78f;
                name.gameObject.SetActive(shownName);
                view.bands[k].gameObject.SetActive(shownName);
                if (shownName)
                {
                    float a = nameAlpha * Mathf.Clamp01((0.78f - at.magnitude) / 0.08f);
                    name.rectTransform.anchoredPosition = at * half;
                    view.bands[k].rectTransform.anchoredPosition = at * half;
                    name.color = Lettering.WithAlpha(a);
                    view.bands[k].color = Color.Lerp(Parchment, UiKit.Info, glow[k] * 0.6f).WithAlpha(a * 0.92f);
                }
            }

            // The lanterns lit, on islands found.
            for (int i = 0; i < posts.Length && i < view.flames.Length; i++)
            {
                var post = posts[i];
                var flame = view.flames[i];
                if (post == null || flame == null)
                    continue;
                Vector2 p = (new Vector2(post.transform.position.x, post.transform.position.z) - centre) / radius;
                bool known = post.IsLit && p.magnitude < 0.84f && FoundAt(post.transform.position);
                flame.gameObject.SetActive(known);
                if (known)
                {
                    flame.rectTransform.anchoredPosition = p * half + new Vector2(0f, 8f);
                    float flicker = 0.85f + 0.15f * Mathf.Sin(now * 9f + i) * Mathf.Sin(now * 5.3f);
                    flame.rectTransform.localScale = Vector3.one * flicker;
                    flame.color = UiKit.Ember.WithAlpha(0.95f);
                }
            }
        }

        // The ids' nearest pixel (never blended: an island's number is a number).
        Color Pixel(float u, float v) =>
            ids.GetPixel(Mathf.Clamp((int)(u * ids.width), 0, ids.width - 1), Mathf.Clamp((int)(v * ids.height), 0, ids.height - 1));

        bool FoundAt(Vector3 at)
        {
            if (ids == null || !ids.isReadable)
                return true;
            Color c = Pixel((at.x - chartRect.x) / chartRect.width, (at.z - chartRect.y) / chartRect.height);
            int id = Mathf.RoundToInt(c.r * 255f);
            for (int k = 0; k < islands.Length; k++)
                if (islands[k].id == id)
                    return found[k] && reveal[k] >= 0.6f;
            return false;
        }
    }
}
