using UnityEngine;

namespace MyGame
{
    // A way out of one scene into the next (the Hold's: into its mouth once it's let go, up the dark into the
    // Ferryman's hut). Stepping into its box, the stick is no longer the player's: the Apprentice walks on into the dark
    // as the screen and the sound fade; what they carry goes with them (SaveSystem.Cross: the slot written with the
    // next scene, or held for it when there's no slot), and the next scene fades in.
    public sealed class SceneExit : MonoBehaviour
    {
        public string scene = "Lab_HubLayout";
        public Vector3 size = new Vector3(2.8f, 3f, 1.2f);
        public Vector3 walkOn = Vector3.forward; // (world: the way on, into the dark)
        public float fade = 1.8f;

        public bool Taken { get; private set; }
        Apprentice apprentice;

        void Start() => apprentice = FindAnyObjectByType<Apprentice>();

        void Update()
        {
            if (Taken || apprentice == null || !apprentice.IsAlive || SceneFader.Busy)
                return;
            Vector3 local = transform.InverseTransformPoint(apprentice.transform.position);
            if (Mathf.Abs(local.x) <= size.x * 0.5f && Mathf.Abs(local.y) <= size.y * 0.5f && Mathf.Abs(local.z) <= size.z * 0.5f)
                Cross();
        }

        public void Cross()
        {
            if (Taken)
                return;
            Taken = true;
            Vector3 on = new Vector3(walkOn.x, 0f, walkOn.z).normalized;
            if (apprentice != null)
            {
                apprentice.Input = new ScriptedInput { Move = new Vector2(on.x, on.z) * 0.55f }; // (walking, not running)
            }
            SaveSystem.Instance?.Cross(scene);
            SceneFader.Load(scene, fade);
        }

        void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.6f, 0.8f, 1f, 0.5f);
            Gizmos.DrawWireCube(Vector3.zero, size);
        }
    }
}
