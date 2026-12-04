using UnityEngine;

namespace MyGame
{
    // Now and then, while you row the Hub, something shows far down in the still water, very faintly: an enormous closed
    // eye (and, rarely, its lids part a sliver); a ring of closed eyes; something long passing beneath. It comes up
    // slowly in open water ahead, lingers, and fades; row onto it and it breaks up like a reflection. Never explained:
    // the user, 2026-12-04, "Its just vague and hinting of something beyond" (docs/notes/story.md, the Witness).
    // The water shader draws it (MyGame/Water's Omen) from the globals set here.
    public sealed class WaterOmens : MonoBehaviour
    {
        public enum Kind { Eye, Ring, Passing }

        public Vector2 firstAfter = new Vector2(30f, 60f);   // (seconds in the boat before the first)
        public Vector2 between = new Vector2(60f, 150f);     // (and between them; the user, 2026-12-04: "make it happen more often")
        public float fadeIn = 6f, hold = 7f, fadeOut = 7f;
        public float strength = 0.55f; // (at its clearest: an impression, never a picture)
        public float eyeSize = 7f, ringSize = 7f, passingSize = 9f; // (m: the eye 14 m across, the boat 3; the camera sees about 18 by 15 m)
        public float passingSpeed = 1.2f;
        public float lidChance = 0.2f;   // (an eye, now and then, parts its lids a sliver while it's there)
        public float waterY = 0f;
        public Color pale = new Color(0.04f, 0.055f, 0.075f);
        public Color glow = new Color(0.16f, 0.24f, 0.32f); // (the bow lantern's cold light)

        static readonly int OmenId = Shader.PropertyToID("_Omen"), ShapeId = Shader.PropertyToID("_OmenShape"),
            PaleId = Shader.PropertyToID("_OmenPale"), GlowId = Shader.PropertyToID("_OmenGlow");

        public static WaterOmens Instance { get; private set; }
        public bool Showing { get; private set; }
        public Kind Current { get; private set; }
        public Vector3 At { get; private set; }
        public float Size { get; private set; }
        public float Alpha { get; private set; }
        public float Open { get; private set; }
        public bool Broken { get; private set; }

        float rowed, wait, shownFor, turn, breakFrom;
        bool parts;
        Vector3 heading;
        Boat boat;

        void OnEnable()
        {
            Instance = this;
            wait = Random.Range(firstAfter.x, firstAfter.y);
            Clear();
        }

        void OnDisable()
        {
            Clear();
            if (Instance == this)
                Instance = null;
        }

        void Update()
        {
            if (boat == null)
                boat = FindAnyObjectByType<Boat>();
            if (!Showing)
            {
                if (boat == null || !boat.Rowing)
                    return;
                rowed += Time.deltaTime;
                if (rowed < wait)
                    return;
                float roll = Random.value;
                if (Show(roll < 0.6f ? Kind.Eye : roll < 0.8f ? Kind.Ring : Kind.Passing))
                    return;
                wait = rowed + 4f; // (no open water in view: look again in a moment)
                return;
            }

            shownFor += Time.deltaTime;
            if (Current == Kind.Passing)
                At += heading * passingSpeed * Time.deltaTime;
            // Rowed onto, it breaks up: gone in a breath, as a reflection is when the water's stirred.
            if (!Broken && boat != null && Flat(boat.transform.position - At).magnitude < Size * 0.3f) // (onto its middle)
            {
                Broken = true;
                breakFrom = Alpha;
                shownFor = 0f;
            }
            if (Broken)
            {
                Alpha = breakFrom * Mathf.Clamp01(1f - shownFor / 1.2f);
                Open = 0f;
            }
            else
            {
                float a = shownFor < fadeIn ? shownFor / fadeIn
                    : shownFor < fadeIn + hold ? 1f
                    : 1f - (shownFor - fadeIn - hold) / fadeOut;
                Alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(a)) * strength;
                // (the lids parting: slowly, a little, in the middle of its stay, and shut again)
                float mid = (shownFor - fadeIn) / hold;
                Open = parts ? Mathf.Sin(Mathf.Clamp01(mid) * Mathf.PI) * Mathf.Clamp01(Mathf.Sin(Mathf.Clamp01(mid) * Mathf.PI) * 1.4f - 0.2f) : 0f;
            }
            bool over = Broken ? shownFor >= 1.2f : shownFor >= fadeIn + hold + fadeOut;
            if (over)
            {
                Clear();
                rowed = 0f;
                wait = Random.Range(between.x, between.y);
                return;
            }
            Apply();
        }

        // Show one now, in open water where the camera looks (false if there's none in view). Tests call it too.
        public bool Show(Kind kind, bool lidsPart = false)
        {
            var cam = Camera.main;
            if (cam == null)
                return false;
            float size = kind == Kind.Eye ? eyeSize : kind == Kind.Ring ? ringSize : passingSize;
            // In view: its middle somewhere on the screen's upper half, ahead of the bow; so big it reaches under the boat.
            // (2026-12-04: placed round the camera's look point and kept off the boat, it fell mostly off the screen:
            // the user saw the Console line and nothing in the water.)
            var water = new Plane(Vector3.up, new Vector3(0f, waterY, 0f));
            for (int attempt = 0; attempt < 24; attempt++)
            {
                var vp = attempt < 12 ? new Vector2(Random.Range(0.3f, 0.7f), Random.Range(0.6f, 0.85f))
                    : new Vector2(Random.Range(0.15f, 0.85f), Random.Range(0.35f, 0.95f));
                var ray = cam.ViewportPointToRay(new Vector3(vp.x, vp.y, 0f));
                if (!water.Raycast(ray, out float t))
                    continue;
                var at = ray.GetPoint(t);
                at.y = waterY;
                if (boat != null && Flat(boat.transform.position - at).magnitude < size * 0.45f)
                    continue; // (not with the boat on its middle: it would break at once)
                if (!OpenWater(at, size))
                    continue;
                Current = kind;
                At = at;
                Size = size;
                turn = kind == Kind.Eye ? Random.Range(-0.25f, 0.25f) : Random.Range(0f, Mathf.PI * 2f);
                heading = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)); // (the long shape moves the way its head points)
                parts = kind == Kind.Eye && (lidsPart || Random.value < lidChance);
                Showing = true;
                Broken = false;
                shownFor = 0f;
                Alpha = 0f;
                Apply();
                Debug.Log($"[WaterOmens] {kind}{(parts ? " (its lids part)" : "")} in the water at {at.x:0}, {at.z:0}");
                return true;
            }
            return false;
        }

        // Deep water all under it: no land, no shallows (a ray down from high up at its middle and round it).
        bool OpenWater(Vector3 at, float size)
        {
            for (int ring = 0; ring < 3; ring++)
            {
                float r = size * (ring == 0 ? 0f : ring == 1 ? 0.5f : 1f);
                int count = ring == 0 ? 1 : 8;
                for (int i = 0; i < count; i++)
                {
                    float a = i * Mathf.PI * 2f / count;
                    var from = at + new Vector3(Mathf.Cos(a) * r, 40f, Mathf.Sin(a) * r);
                    foreach (var hit in Physics.RaycastAll(from, Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore))
                        if (hit.point.y > waterY - 1.5f && !Afloat(hit.collider))
                            return false;
                }
            }
            return true;
        }

        // The boat and whoever's in it don't count as land.
        bool Afloat(Collider c) => boat != null && (c.transform.IsChildOf(boat.transform) || c.GetComponentInParent<Apprentice>() != null);

        void Apply()
        {
            Shader.SetGlobalVector(OmenId, new Vector4(At.x, At.z, Size, Alpha));
            Shader.SetGlobalVector(ShapeId, new Vector4((int)Current, turn, Open, Time.time));
            Shader.SetGlobalColor(PaleId, pale);
            Shader.SetGlobalColor(GlowId, glow);
        }

        void Clear()
        {
            Showing = false;
            Broken = false;
            Alpha = 0f;
            Open = 0f;
            Shader.SetGlobalVector(OmenId, Vector4.zero);
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
