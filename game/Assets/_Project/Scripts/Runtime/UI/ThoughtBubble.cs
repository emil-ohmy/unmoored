using System;
using UnityEngine;
using UnityEngine.UI;

namespace MyGame
{
    // A thought over the Apprentice's head (2026-11-26, the user: "He looks very strained when rowing, which I like... a
    // small system for having a thought bubble above his head. And every 25 seconds he thinks something along the lines
    // of 'This is tiresome'. 'Sigh...' 'I hope water dies.' etc. It should be random"). While rowing, after every
    // `Interval` seconds of it (the first after `First`: the rows between islands are short, so the time at the oars
    // adds up across them), a line picked at random (never the one before), in an inked cloud above his head with two
    // small puffs trailing down to him: it pops up, holds, fades. Built and ticked by the Hud; `Think` shows any line.
    public sealed class ThoughtBubble
    {
        public const float Interval = 25f, First = 8f, Hold = 4.2f, PopIn = 0.35f, FadeOut = 0.6f;

        public static readonly string[] RowingLines =
        {
            "This is tiresome.",
            "Sigh...",
            "I hope water dies.",
            "Row. Row. Row. Forever, apparently.",
            "My arms were not made for this.",
            "Who needs this much water?",
            "He never mentioned the blisters.",
            "Is that shore getting any closer?",
            "I could have dug graves. Dry work.",
            "The oar was lighter yesterday.",
            "Splash. Splash. Splash.",
            "Nobody ever rows the Ferryman.",
            "One more stroke. Then another.",
            "The water doesn't even notice me.",
        };

        public static event Action<string> Thought; // (a line thought: the tests listen)

        public bool Showing => shownAt >= 0f && Now - shownAt < Hold + FadeOut;
        public string Current => text.text;
        public RectTransform Root => root; // (where it's shown: its position is in screen pixels, the canvas an overlay)

        // (2026-11-26, the user: "smaller and dark... the bubble itself doesnt have to be so 'cloudy'... dark instead with
        // white text. And some fade effects": a small dark rounded panel, pale words, three dark dots rising to it)
        static readonly Color Panel = new Color(0.07f, 0.06f, 0.06f, 0.86f);
        readonly RectTransform canvas, root, cloud;
        readonly Image[] dots = new Image[3];
        readonly Image panel;
        readonly CanvasGroup group;
        readonly Text text;
        float rowed, shownAt = -1f;
        bool thoughtOnce;
        int last = -1;
        readonly System.Random random = new System.Random();

        static float Now => Time.time; // (game time: paused, it waits)

        public ThoughtBubble(RectTransform canvas, Font font)
        {
            this.canvas = canvas;
            // (anchored at the canvas's corner, as the point under his head is measured from it: anchored in the middle,
            // it showed half a screen off, out of view)
            root = UiKit.Rect(canvas, "Thought", Vector2.zero, Vector2.zero, Vector2.zero);
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            for (int i = 0; i < dots.Length; i++)
                dots[i] = UiKit.Image(root, "Dot", Round(24), Panel, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * (7f + 4f * i));
            panel = UiKit.Image(root, "Panel", Round(18), Panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240f, 44f));
            panel.type = Image.Type.Sliced;
            cloud = panel.rectTransform;
            text = UiKit.Text(cloud, "Words", font, 23, UiKit.Bone, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 1f));
            text.fontStyle = FontStyle.Italic;
            root.gameObject.SetActive(false);
        }

        // Thinks `line` now (shown over the Apprentice wherever he is).
        public void Think(string line)
        {
            text.text = line;
            cloud.sizeDelta = new Vector2(Mathf.Max(text.preferredWidth, 60f) + 36f, 44f);
            shownAt = Now;
            root.gameObject.SetActive(true);
            Thought?.Invoke(line);
        }

        public void Tick(Apprentice apprentice)
        {
            if (apprentice == null)
                return;
            bool rowing = apprentice.CurrentState == Apprentice.State.Rowing && apprentice.Boat != null && apprentice.Boat.Rowing;
            if (rowing)
            {
                rowed += Time.deltaTime;
                if (rowed >= (thoughtOnce ? Interval : First))
                {
                    rowed = 0f;
                    thoughtOnce = true;
                    int pick = random.Next(RowingLines.Length - 1);
                    if (pick >= last && last >= 0)
                        pick++; // (never the same twice running)
                    last = pick;
                    Think(RowingLines[pick]);
                }
            }

            if (!Showing)
            {
                root.gameObject.SetActive(false);
                return;
            }
            var cam = Camera.main;
            Vector3 head = apprentice.transform.position + Vector3.up * 1.75f;
            Vector3 screen = cam != null ? cam.WorldToScreenPoint(head) : Vector3.zero;
            if (cam == null || screen.z <= 0f)
            {
                group.alpha = 0f;
                return;
            }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, screen, null, out var local);
            root.anchoredPosition = local - canvas.rect.min; // (from the canvas's corner)

            // Rising from his head: the dots one after another, then the panel; each fading in as it drifts up a little,
            // held; all fading out together as they drift on up.
            float t = Now - shownAt;
            float leave = UiKit.Smooth(Hold, Hold + FadeOut, t);
            group.alpha = 1f - leave;
            float lift = 10f * leave; // (drifting up as it goes)
            for (int i = 0; i < dots.Length; i++)
            {
                float come = UiKit.Smooth(i * 0.12f, i * 0.12f + 0.25f, t);
                dots[i].color = Panel.WithAlpha(Panel.a * come);
                dots[i].rectTransform.anchoredPosition = new Vector2(6f + 9f * i, 14f + 16f * i + 6f * (1f - come) + lift);
            }
            float shown = UiKit.Smooth(0.3f, 0.65f, t);
            panel.color = Panel.WithAlpha(Panel.a * shown);
            text.color = UiKit.Bone.WithAlpha(shown);
            cloud.anchoredPosition = new Vector2(cloud.sizeDelta.x * 0.5f + 8f, 64f + cloud.sizeDelta.y * 0.5f + 8f * (1f - shown) + lift
                                                 + Mathf.Sin(t * 1.8f) * 1.5f);
        }

        // A soft-edged rounded shape: a dot as it is, the panel sliced (its corners kept, its middle stretched).
        static readonly System.Collections.Generic.Dictionary<int, Sprite> rounds = new System.Collections.Generic.Dictionary<int, Sprite>();
        static Sprite Round(int radius)   // (24: a circle; less: a rounded panel, sliced)
        {
            if (rounds.TryGetValue(radius, out var round) && round != null)
                return round;
            const int size = 48;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "UI_ThoughtRound", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Clamp(x + 0.5f, radius, size - radius), py = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(px, py));
                    byte a = (byte)(255 * Mathf.Clamp01((radius - d) / 1.5f + 0.5f));
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var border = radius < size / 2 ? new Vector4(radius, radius, radius, radius) : Vector4.zero;
            return rounds[radius] = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }
    }
}
