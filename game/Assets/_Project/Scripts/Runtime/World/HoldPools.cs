using UnityEngine;

namespace MyGame
{
    // The Hold's pools of black water (the user, 2026-12-04: "pools of water on the ground that we walk through";
    // hold_drawn.py scatters them, MainSceneBuilder.HoldLayout lays each down): whoever wades through one (the Apprentice,
    // the Soured) sends rings out from their feet, a stride at a time, and the water sloshes round them (hold_wade).
    // Standing still in it, a small ring now and then. The rings are the water shader's (MyGame/Pool's _PoolRipples:
    // eight at once, the oldest given up first).
    public sealed class HoldPools : MonoBehaviour
    {
        public Vector4[] pools = new Vector4[0];   // each: x, z, radius, the water's height
        public AudioClip[] wade;
        public float stride = 0.55f;               // (m between rings, walking)
        public float stillEvery = 1.6f;            // (s between the small rings, standing)
        public float wadeVolume = 0.55f;

        static readonly int RipplesId = Shader.PropertyToID("_PoolRipples");
        readonly Vector4[] ripples = new Vector4[8];
        int next;

        sealed class Wader { public Transform t; public Vector3 was; public float since, still; public bool inside; }
        readonly System.Collections.Generic.Dictionary<Transform, Wader> waders = new System.Collections.Generic.Dictionary<Transform, Wader>();
        float lookAgain;
        Transform[] watched = new Transform[0];

        public int Rings { get; private set; } // (tests: how many rings so far)
        public int Splashes { get; private set; } // (tests: how many sloshes)

        void OnEnable()
        {
            System.Array.Clear(ripples, 0, ripples.Length);
            Shader.SetGlobalVectorArray(RipplesId, ripples);
        }

        void OnDisable()
        {
            System.Array.Clear(ripples, 0, ripples.Length);
            Shader.SetGlobalVectorArray(RipplesId, ripples);
        }

        // In a pool (and which), on the flat.
        public int PoolAt(Vector3 at)
        {
            for (int i = 0; i < pools.Length; i++)
            {
                var p = pools[i];
                float dx = at.x - p.x, dz = at.z - p.y;
                if (dx * dx + dz * dz < p.z * p.z && Mathf.Abs(at.y - p.w) < 1.2f)
                    return i;
            }
            return -1;
        }

        public void Ring(Vector3 at, float strength)
        {
            ripples[next] = new Vector4(at.x, at.z, Time.time, strength);
            next = (next + 1) % ripples.Length;
            Rings++;
            Shader.SetGlobalVectorArray(RipplesId, ripples);
        }

        void Update()
        {
            if (pools.Length == 0)
                return;
            if (Time.time >= lookAgain)
            {
                // Who might wade: the Apprentice and the Soured (looked for again now and then: they come and go).
                lookAgain = Time.time + 1f;
                var list = new System.Collections.Generic.List<Transform>();
                var a = FindAnyObjectByType<Apprentice>();
                if (a != null)
                    list.Add(a.transform);
                foreach (var s in FindObjectsByType<Soured>())
                    list.Add(s.transform);
                watched = list.ToArray();
            }
            foreach (var t in watched)
            {
                if (t == null)
                    continue;
                if (!waders.TryGetValue(t, out var w))
                    waders[t] = w = new Wader { t = t, was = t.position };
                Vector3 at = t.position;
                bool inside = PoolAt(at) >= 0;
                float moved = Vector2.Distance(new Vector2(at.x, at.z), new Vector2(w.was.x, w.was.z));
                if (inside)
                {
                    if (!w.inside)
                    {
                        Wade(at, 1f, t);
                        w.since = 0f;
                    }
                    w.since += moved;
                    if (w.since >= stride)
                    {
                        w.since = 0f;
                        Wade(at, 1f, t);
                    }
                    w.still = moved < 0.002f ? w.still + Time.deltaTime : 0f;
                    if (w.still >= stillEvery)
                    {
                        w.still = 0f;
                        Ring(at, 0.4f);
                    }
                }
                w.inside = inside;
                w.was = at;
            }
        }

        void Wade(Vector3 at, float strength, Transform who)
        {
            Ring(at, strength);
            if (wade != null && wade.Length > 0 && who.GetComponent<Apprentice>() != null)
            {
                Splashes++;
                Sfx.Instance?.Attack(wade, at, wadeVolume, "hold_wade");
            }
        }
    }
}
