using UnityEngine;

namespace MyGame
{
    // A lamp that's dark till a Mooring post near it is lit (the respite's street lamps: lit with its lantern), then
    // kindles after `delay` (each a little later the further it stands from the post: the light spreading out from it),
    // its glass glowing and its light coming up. A save that has the post lit lights it at once.
    public sealed class LitWithPost : MonoBehaviour
    {
        public MooringPost post;
        public Light lamp;
        public float delay = 0.6f;
        public string glass = "Lantern_Glow";

        public bool Lit { get; private set; }
        Material glow;
        Color emission;
        float kindleAt = -1f, kindled;

        void Awake()
        {
            if (lamp != null)
                baseIntensity = lamp.intensity; // (as built: before anything dims it)
            foreach (var r in GetComponentsInChildren<Renderer>())
                foreach (var m in r.materials)
                    if (m.name.StartsWith(glass))
                    {
                        glow = m;
                        emission = m.GetColor("_EmissionColor");
                    }
            Show(0f);
        }

        void OnEnable() => MooringPost.Rested += OnRested;
        void OnDisable() => MooringPost.Rested -= OnRested;

        // Its lantern lit by a Rest: kindling after its delay, with a sound.
        void OnRested(MooringPost rested, bool firstLight)
        {
            if (rested == post && !Lit && kindleAt < 0f)
            {
                kindleAt = Time.time + delay;
                quietly = false;
            }
        }

        bool quietly = true;

        void Update()
        {
            if (!Lit && kindleAt < 0f && post != null && post.IsLit)
                kindleAt = Time.time; // (lit already, as a save had it: at once, quietly)
            if (!Lit && kindleAt >= 0f && Time.time >= kindleAt)
            {
                Lit = true;
                if (!quietly)
                    Sfx.Instance?.LanternLit(transform.position + Vector3.up * 2f);
                else
                    Show(kindled = 1f);
            }
            if (Lit && kindled < 1f)
                Show(kindled = Mathf.MoveTowards(kindled, 1f, Time.deltaTime / 0.8f));
        }

        void Show(float amount)
        {
            if (glow != null)
                glow.SetColor("_EmissionColor", emission * Mathf.Lerp(0.04f, 1f, amount));
            if (lamp != null)
            {
                lamp.enabled = amount > 0f;
                if (lamp.TryGetComponent<LightFlicker>(out var f))
                    f.enabled = amount >= 1f;
                if (amount > 0f && amount < 1f)
                    lamp.intensity = Mathf.Lerp(0f, baseIntensity, amount);
                else if (amount >= 1f)
                    lamp.intensity = baseIntensity;
            }
        }

        float baseIntensity;
    }
}
