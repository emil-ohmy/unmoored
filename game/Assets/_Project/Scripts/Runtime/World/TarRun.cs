using UnityEngine;

namespace MyGame
{
    // Tar running down the Hold's walls (hold_gen.py's tar runs, hung where hold_drawn.py says; the user, 2026-12-04:
    // "make the walls flow like some sort of sludge is always running down it, like water but thicker"): it sags, slowly,
    // stretching down from where it hangs and drawing back, each at its own pace, and glistens (its material's glint).
    // The transform is the run's top: scaled downward from there.
    public sealed class TarRun : MonoBehaviour
    {
        public float stretch = 0.07f;   // (how much longer at its longest)
        public float period = 7f;       // (s: once down and back)
        float phase;
        Vector3 rest;

        void Start()
        {
            rest = transform.localScale;
            phase = Mathf.Repeat(transform.position.x * 0.37f + transform.position.z * 0.71f, 1f) * Mathf.PI * 2f;
        }

        void Update()
        {
            // (slow to stretch, quicker to draw back: a heavy drop gathering, then letting go)
            float t = Mathf.Repeat(Time.time / period + phase / (Mathf.PI * 2f), 1f);
            float k = t < 0.8f ? Mathf.SmoothStep(0f, 1f, t / 0.8f) : 1f - Mathf.SmoothStep(0f, 1f, (t - 0.8f) / 0.2f);
            transform.localScale = new Vector3(rest.x * (1f - 0.02f * k), rest.y * (1f + stretch * k), rest.z);
        }
    }
}
