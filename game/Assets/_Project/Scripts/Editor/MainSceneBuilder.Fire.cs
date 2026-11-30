using MyGame;
using UnityEditor;
using UnityEngine;

// Fires (2026-11-26: the hut's hearth and the desk's candles, the bonfire south of the hut): fire.py's models, their
// flames given the torch's animated MyGame/Flame shader with this fire's own heights (its own material, in
// Art/Generated: the shader sways a flame by its height above `flameBase`), a flickering warm light, embers and soft
// tongues rising (TorchFlame, `scale` against a torch's), and the torch's crackle.
public static partial class MainSceneBuilder
{
    static GameObject FireAt(string model, Vector3 at, float yaw, float flameBase, float flameHeight, float range, float intensity,
                             Color colour, float flicker, float embers, bool sound, Transform parent)
    {
        var go = PlaceModel("Environment/" + model, at, yaw);
        go.name = model;
        if (parent != null)
            go.transform.SetParent(parent, true);
        float k = flameHeight / 0.5f; // (against the torch's flame, 0.5 m)
        foreach (var renderer in go.GetComponentsInChildren<Renderer>())
        {
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] == null || materials[i].shader.name != "MyGame/Flame")
                    continue;
                var flame = GeneratedMaterial($"M_Flame_{model}_{materials[i].name}", "MyGame/Flame");
                flame.CopyPropertiesFromMaterial(materials[i]);
                flame.SetFloat("_FlameBase", flameBase);
                flame.SetFloat("_FlameHeight", flameHeight);
                flame.SetFloat("_Sway", 0.07f * k);
                flame.SetFloat("_Speed", 6f / Mathf.Sqrt(Mathf.Max(0.3f, k))); // (a big fire's tongues heave slower)
                EditorUtility.SetDirty(flame);
                materials[i] = flame;
            }
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        Vector3 heart = at + Vector3.up * (flameBase + flameHeight * 0.45f);
        var light = PointLight(go.transform, heart, range, intensity, colour);
        light.name = "Fire Light";
        Flicker(light, flicker, 7f, 0.02f * k);
        if (embers > 0f)
        {
            var sparks = new GameObject("Embers");
            sparks.transform.SetParent(go.transform, false);
            sparks.transform.position = at + Vector3.up * (flameBase + flameHeight * 0.6f);
            if (sound)
            {
                var crackle = sparks.AddComponent<AudioSource>();
                crackle.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Audio + "torch_loop.wav");
                crackle.loop = true;
                crackle.playOnAwake = false; // (TorchFlame starts it at a random point in the loop)
                crackle.spatialBlend = 1f;
                crackle.rolloffMode = AudioRolloffMode.Linear;
                crackle.minDistance = 1f;
                crackle.maxDistance = 6f + 4f * embers;
                crackle.volume = Mathf.Clamp(0.4f * embers, 0.3f, 0.85f);
                crackle.dopplerLevel = 0f;
            }
            var flame = sparks.AddComponent<TorchFlame>();
            flame.emberMaterial = sparkMaterial != null ? sparkMaterial : ParticleMaterial("M_Spark", RadialTexture("T_SoftDot", ring: false));
            flame.scale = embers;
            flame.rate = 7f * embers;
        }
        return go;
    }
}
