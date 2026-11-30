using UnityEngine;

namespace MyGame
{
    // A building of several storeys (the tower). While the Apprentice is inside it, every storey above the one
    // they're on fades away (dissolving, quickly), lamps and all, so the camera looks down into the room they're in;
    // outside, it's whole. Their colliders stay. `footprint`: the building's half-size (x, z) around this object.
    public sealed class Storeys : MonoBehaviour
    {
        [System.Serializable]
        public sealed class Storey
        {
            public float floor;          // the height of its floor (world)
            public GameObject[] parts;   // its models, torches and all
            [HideInInspector] public Renderer[] renderers;
            [HideInInspector] public Light[] lights;
            [HideInInspector] public float shown = 1f;
        }

        public Storey[] storeys = new Storey[0];
        public Vector2 footprint = new Vector2(3.5f, 3.5f);
        // (a building that isn't one rectangle, the Ferryman's hut and its lean-to: more of it, each (its middle's x, z
        // from this object; its half-size x, z))
        public Vector4[] moreFootprint = new Vector4[0];
        public float fadeTime = 0.25f;

        public int Level { get; private set; } = -1; // the storey the Apprentice is on inside, or -1 outside
        public bool Shown(int storey) => storeys[storey].shown > 0.5f;

        Apprentice apprentice;
        MaterialPropertyBlock block;

        void Start()
        {
            apprentice = FindAnyObjectByType<Apprentice>();
            block = new MaterialPropertyBlock();
            foreach (var s in storeys)
            {
                var list = new System.Collections.Generic.List<Renderer>();
                foreach (var p in s.parts)
                    if (p != null)
                        list.AddRange(p.GetComponentsInChildren<Renderer>(true));
                s.renderers = list.ToArray();
                var lights = new System.Collections.Generic.List<Light>();
                foreach (var p in s.parts)
                    if (p != null)
                        lights.AddRange(p.GetComponentsInChildren<Light>(true));
                s.lights = lights.ToArray();
            }
        }

        void Update()
        {
            Level = -1;
            if (apprentice != null)
            {
                Vector3 d = apprentice.transform.position - transform.position;
                bool inside = Mathf.Abs(d.x) < footprint.x + 0.1f && Mathf.Abs(d.z) < footprint.y + 0.1f;
                foreach (var f in moreFootprint)
                    inside |= Mathf.Abs(d.x - f.x) < f.z + 0.1f && Mathf.Abs(d.z - f.y) < f.w + 0.1f;
                if (inside)
                    for (int i = 0; i < storeys.Length; i++)
                        if (apprentice.transform.position.y + 0.5f >= storeys[i].floor)
                            Level = i;
            }
            for (int i = 0; i < storeys.Length; i++)
            {
                var s = storeys[i];
                float target = Level < 0 || i <= Level ? 1f : 0f;
                if (Mathf.Approximately(s.shown, target))
                    continue;
                s.shown = Mathf.MoveTowards(s.shown, target, Time.deltaTime / Mathf.Max(0.01f, fadeTime));
                foreach (var l in s.lights)
                    if (l != null)
                        l.enabled = s.shown > 0.5f; // (its lamps and glows go with it: nothing shines through the floor)
                foreach (var r in s.renderers)
                {
                    if (r == null)
                        continue;
                    r.enabled = s.shown > 0.01f;
                    if (s.shown >= 1f)
                        r.SetPropertyBlock(null);
                    else
                    {
                        block.Clear();
                        block.SetFloat("_Dissolve", 1f - s.shown);
                        block.SetColor("_DissolveEdgeColor", Color.black); // (no glowing edge: it's only stone)
                        r.SetPropertyBlock(block);
                    }
                }
            }
        }
    }
}
