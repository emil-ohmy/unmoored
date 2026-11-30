using UnityEngine;

namespace MyGame
{
    // Water wider than any grid: the water's mesh goes with the camera, in whole steps of its cells, so the waves (laid
    // out in world space by the Water shader) never swim. For the Hub's open water (~600 m across).
    public sealed class WaterFollow : MonoBehaviour
    {
        public float step = 4f; // (a whole number of the grid's cells)
        Transform cam;

        void LateUpdate()
        {
            if (cam == null)
            {
                if (Camera.main == null)
                    return;
                cam = Camera.main.transform;
            }
            // Where the camera looks down onto the water (it's pitched: the middle of the view is north of it).
            Vector3 p = cam.position, f = cam.forward;
            float along = f.y < -0.05f ? (transform.position.y - p.y) / f.y : 0f;
            Vector3 seen = p + f * along;
            transform.position = new Vector3(Mathf.Round(seen.x / step) * step, transform.position.y, Mathf.Round(seen.z / step) * step);
        }
    }
}
