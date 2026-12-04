using UnityEngine;

namespace MyGame
{
    // Now and then, while you row the Hub, something shows far down in the still water, very faintly: an enormous closed
    // eye that opens, looks up a moment and shuts again; a ring of eyes opening one after another; something long
    // passing beneath. It comes up right under the boat, only where there's open water all round (the user, 2026-12-04: "It should fade in under
    // the apprentice, if there's space for it"), lingers, and fades. It's deep down: it keeps pace with the boat,
    // nearly (`follow`), so rowing on it slides slowly back beneath you. Never explained:
    // the user, 2026-12-04, "Its just vague and hinting of something beyond" (docs/notes/story.md, the Witness).
    // The water shader draws it (MyGame/Water's Omen) from the globals set here.
    public sealed class WaterOmens : MonoBehaviour
    {
        public enum Kind { Eye, Ring, Passing }

        public Vector2 firstAfter = new Vector2(30f, 60f);   // (seconds in the boat before the first)
        public Vector2 between = new Vector2(60f, 150f);     // (and between them; the user, 2026-12-04: "make it happen more often")
        // (quicker: the user, 2026-12-04, at 3 + 9 + 6 s "it lingered for too long"; an eye opens through its hold, then shuts)
        public float fadeIn = 1.5f, hold = 3.5f, fadeOut = 1.5f;
        // (how much of the boat's way it keeps, deep below: 0.8 slides it back 0.7 m a second at full speed. 2026-12-04:
        // left where it came up, the boat at 3.6 m/s was over it before it had faded in, and the user never saw one)
        public float follow = 0.9f;
        public float strength = 0.65f; // (at its clearest: an impression, never a picture)
        public float eyeSize = 8f, ringSize = 7f, passingSize = 9f; // (m: the eye 16 m across, the boat 3; the camera sees about 18 by 15 m)
        public float passingSpeed = 1.2f;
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

        float rowed, wait, shownFor, turn;
        Vector3 boatWas;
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
            if (boat != null)
            {
                At += Flat(boat.transform.position - boatWas) * follow;
                boatWas = boat.transform.position;
            }
            float a = shownFor < fadeIn ? shownFor / fadeIn
                : shownFor < fadeIn + hold ? 1f
                : 1f - (shownFor - fadeIn - hold) / fadeOut;
            Alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(a)) * strength;
            // (the eyes, come up shut, open over the first third of its stay, look a while, and shut again before it goes)
            float mid = (shownFor - fadeIn) / hold;
            Open = Current == Kind.Passing ? 0f
                : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(mid / 0.3f)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((mid - 0.75f) / 0.25f)));
            if (shownFor >= fadeIn + hold + fadeOut)
            {
                Clear();
                rowed = 0f;
                wait = Random.Range(between.x, between.y);
                return;
            }
            Apply();
        }

        // Show one now, under the boat (false if there isn't open water all round it). Tests call it too.
        public bool Show(Kind kind)
        {
            var cam = Camera.main;
            if (cam == null)
                return false;
            if (boat == null)
                boat = FindAnyObjectByType<Boat>();
            float size = kind == Kind.Eye ? eyeSize : kind == Kind.Ring ? ringSize : passingSize;
            // Under the boat (or, with no boat, where the camera looks), so it's in the middle of the screen.
            // (2026-12-04: placed off the boat, it fell off the screen, then the boat rowed past it as it came up.)
            Vector3 at;
            if (boat != null)
            {
                // (an eye a little up the screen from the boat, so its iris isn't hidden under the hull)
                Vector3 up = Flat(cam.transform.forward).normalized;
                at = boat.transform.position + (kind == Kind.Eye ? up * size * 0.3f : Vector3.zero);
            }
            else
            {
                var ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                if (!new Plane(Vector3.up, new Vector3(0f, waterY, 0f)).Raycast(ray, out float t))
                    return false;
                at = ray.GetPoint(t);
            }
            at.y = waterY;
            if (!OpenWater(at, size))
                return false; // (land or shallows near: not here)
            Current = kind;
            At = at;
            Size = size;
            turn = kind == Kind.Eye ? Random.Range(-0.25f, 0.25f) : Random.Range(0f, Mathf.PI * 2f);
            heading = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)); // (the long shape moves the way its head points)
            Showing = true;
            if (boat != null)
                boatWas = boat.transform.position;
            shownFor = 0f;
            Alpha = 0f;
            Apply();
            Debug.Log($"[WaterOmens] {kind} in the water at {at.x:0}, {at.z:0}");
            return true;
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
            Alpha = 0f;
            Open = 0f;
            Shader.SetGlobalVector(OmenId, Vector4.zero);
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
