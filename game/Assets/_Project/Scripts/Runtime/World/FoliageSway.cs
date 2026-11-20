using UnityEngine;

namespace MyGame
{
    // Low growth that moves (the user, 2026-11-18: "the bushes and grass don't move when I walk through them"). Each
    // plant leans a little with the wind and bends away from whatever pushes through it (the Apprentice on foot, the
    // boat through reeds and lilies), then springs back with a wobble. Pushing in at a walk or faster rustles. Not
    // realistic, just alive. One manager drives every plant: one Update, not hundreds.
    public sealed class FoliageSway : MonoBehaviour
    {
        [System.Serializable]
        public struct Plant
        {
            public Transform t;
            public float reach;     // how near (m, from the plant's foot to the pusher's edge) it's pushed
            public float bend;      // how far it bends away at the most (degrees; lilies: drift, 1 m per 30)
            public float wind;      // how far it leans in the wind (degrees)
            public float stiffness; // how quickly it springs back (rad/s)
            public int sound;       // which rustle: 0 grass, 1 bush, 2 ferns, 3 reeds; -1 none
            public bool drift;      // floats (lilies): pushed aside, not bent
        }

        public Plant[] plants = new Plant[0];
        public AudioClip[] brush;           // foliage_brush_1..4, in the order of Plant.sound
        public float brushVolume = 0.35f;
        public Vector2 windFrom = new Vector2(0.8f, 0.6f); // the way the wind leans things (east, north)
        public float apprenticeRadius = 0.35f;
        public float boatRadius = 1.4f;

        Quaternion[] baseRotation;
        Vector3[] basePosition;
        Vector2[] tilt, speed;
        bool[] touched;
        float[] phase;
        AudioClip[][] rustles;
        float lastRustle;

        Transform apprentice, boat;
        Vector3 apprenticeWas, boatWas;
        float lookAgain;

        // For tests: how far a plant leans now (degrees, or for a lily, how far it has drifted x30).
        public float LeanOf(Transform plant)
        {
            for (int i = 0; i < plants.Length; i++)
                if (plants[i].t == plant)
                    return tilt[i].magnitude;
            return 0f;
        }

        public int RustlesPlayed { get; private set; }

        void Awake()
        {
            int n = plants.Length;
            baseRotation = new Quaternion[n];
            basePosition = new Vector3[n];
            tilt = new Vector2[n];
            speed = new Vector2[n];
            touched = new bool[n];
            phase = new float[n];
            for (int i = 0; i < n; i++)
            {
                if (plants[i].t == null)
                    continue;
                baseRotation[i] = plants[i].t.rotation;
                basePosition[i] = plants[i].t.position;
                phase[i] = basePosition[i].x * 0.37f + basePosition[i].z * 0.23f; // the wind rolls across in waves
            }
            if (brush != null)
            {
                rustles = new AudioClip[brush.Length][];
                for (int i = 0; i < brush.Length; i++)
                    rustles[i] = new[] { brush[i] };
            }
        }

        void Find()
        {
            var a = FindAnyObjectByType<Apprentice>();
            apprentice = a != null ? a.transform : null;
            var b = FindAnyObjectByType<Boat>();
            boat = b != null ? b.transform : null;
            if (apprentice != null) apprenticeWas = apprentice.position;
            if (boat != null) boatWas = boat.position;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;
            if (Time.time >= lookAgain || apprentice == null)
            {
                lookAgain = Time.time + 2f;
                if (apprentice == null || boat == null)
                    Find();
            }

            Vector3 a = apprentice != null ? apprentice.position : new Vector3(1e6f, 0f, 1e6f);
            Vector3 b = boat != null ? boat.position : new Vector3(1e6f, 0f, 1e6f);
            float aSpeed = Flat(a - apprenticeWas).magnitude / dt;
            float bSpeed = Flat(b - boatWas).magnitude / dt;
            apprenticeWas = a;
            boatWas = b;

            Vector2 windDir = windFrom.normalized;
            float time = Time.time;
            for (int i = 0; i < plants.Length; i++)
            {
                var p = plants[i];
                if (p.t == null)
                    continue;
                Vector3 at = basePosition[i];
                float gust = Mathf.Sin(time * 1.3f + phase[i]) * 0.6f + Mathf.Sin(time * 0.47f + phase[i] * 1.7f) * 0.4f;
                Vector2 target = windDir * (p.wind * (0.4f + 0.6f * gust));

                float push = 0f;
                float pusherSpeed = 0f;
                push = Push(at, a, apprenticeRadius, p.reach, ref target, p.bend, aSpeed, ref pusherSpeed);
                push = Mathf.Max(push, Push(at, b, boatRadius, p.reach, ref target, p.bend, bSpeed, ref pusherSpeed));

                bool now = push > 0.2f;
                if (now && !touched[i] && pusherSpeed > 0.9f && p.sound >= 0 && rustles != null && p.sound < rustles.Length
                    && time - lastRustle > 0.12f && Sfx.Instance != null)
                {
                    lastRustle = time;
                    RustlesPlayed++;
                    Sfx.Instance.Rustle(rustles[p.sound], at, brushVolume * Mathf.Clamp01(pusherSpeed / 3f + 0.4f));
                }
                touched[i] = now;

                // A spring, a little under-damped: it gives way at once to what pushes it (a walk passes a tuft in a
                // third of a second), then wobbles slowly back upright.
                float k = push > 0f ? p.stiffness * 2.5f : p.stiffness;
                speed[i] += ((target - tilt[i]) * (k * k) - speed[i] * (2f * 0.32f * k)) * dt;
                tilt[i] += speed[i] * dt;

                if (p.drift)
                {
                    p.t.position = at + new Vector3(tilt[i].x, 0f, tilt[i].y) / 30f;
                    continue;
                }
                float angle = tilt[i].magnitude;
                if (angle < 0.01f)
                {
                    p.t.rotation = baseRotation[i];
                    continue;
                }
                Vector3 toward = new Vector3(tilt[i].x, 0f, tilt[i].y) / angle;
                p.t.rotation = Quaternion.AngleAxis(angle, Vector3.Cross(Vector3.up, toward)) * baseRotation[i];
            }
        }

        // Bends the plant at `at` away from a pusher at `by` (its size `radius`): full bend when it's at the plant's
        // foot, none at `reach` beyond its edge. Returns how hard (0..1).
        static float Push(Vector3 at, Vector3 by, float radius, float reach, ref Vector2 target, float bend, float pusherSpeed, ref float fastest)
        {
            Vector2 away = new Vector2(at.x - by.x, at.z - by.z);
            float d = away.magnitude;
            float r = radius + reach;
            if (d >= r || Mathf.Abs(at.y - by.y) > 2.5f)
                return 0f;
            float push = 1f - d / r;
            push = push * push * (3f - 2f * push);
            Vector2 dir = d > 0.01f ? away / d : new Vector2(0f, 1f);
            target += dir * (bend * push);
            fastest = Mathf.Max(fastest, pusherSpeed);
            return push;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
