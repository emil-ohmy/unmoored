using System.Collections;
using UnityEngine;

namespace MyGame
{
    // An illusory wall (the Hold's homage to the Souls games, the user's: the level's IW markers; hold_drawn.py's
    // IllusoryWall0..): a lump of the living stone right across a way, as tall as a wall, so the way seems to end there.
    // Strike it (any blow of the oar) and it fades away, eaten from its surface in (the Toon shader's dissolve, as a
    // beaten Soured's), and lets you by, for good.
    public sealed class IllusoryWall : MonoBehaviour, IStrikable
    {
        public Renderer[] stone;            // its stone (hold_drawn's IllusoryWallN)
        public Collider blocking;           // what holds the way till it's struck
        public float strikeRadius = 1.6f;
        public float fadeFor = 1.6f;
        public Color fadeEdge = new Color(1.1f, 1.3f, 1.8f, 1f); // (a cold pale glow at the edge of what's going)
        public AudioClip[] fadeSound;

        public bool Gone { get; private set; } // (tests)

        void OnEnable() => Strikables.Register(this);
        void OnDisable() => Strikables.Unregister(this);

        public Vector3 StrikePoint => transform.position + Vector3.up;
        public float StrikeRadius => strikeRadius;

        public void Struck(Apprentice by, bool heavy)
        {
            if (Gone)
                return;
            Gone = true;
            if (blocking != null)
                blocking.enabled = false;
            Sfx.Instance?.Attack(fadeSound, transform.position + Vector3.up, 0.8f, "illusory_wall");
            StartCoroutine(Fade());
        }

        IEnumerator Fade()
        {
            var block = new MaterialPropertyBlock();
            for (float t = 0f; t < fadeFor; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / fadeFor);
                foreach (var r in stone)
                {
                    if (r == null)
                        continue;
                    r.GetPropertyBlock(block);
                    block.SetFloat("_Dissolve", k);
                    block.SetColor("_DissolveEdgeColor", fadeEdge);
                    r.SetPropertyBlock(block);
                }
                yield return null;
            }
            foreach (var r in stone)
                if (r != null)
                    r.enabled = false;
        }
    }
}
