using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

// Import rules for FBX files built by tools/build-models.sh into Assets/_Project/Art/Models/:
//  - Characters/ import with Legacy animation clips; Environment/ import static, with mesh colliders.
//  - Blender's material colours become MyGame/Toon materials; names ending in _Glow become emissive, in _Metal
//    metal (a glint from the moon and every lantern, a bright rim), and in _Vertex take their colour from the
//    vertices; in _Ground are the Hub's ground (MyGame/Ground: what it is per vertex, drawn per pixel).
//  - Unity does the axis conversion (bakeAxisConversion): rigged FBX are exported without Blender's
//    bake_space_transform, which Blender flags as broken with armatures.
//  - Smoothed normals are baked into the tangents for the Toon shader's outline pass.
//  - Architecture (Cutaway below) gets the Toon shader's cutaway: it opens up when it stands between the camera and
//    the Apprentice. Characters and props (souls, lanterns, the boat, pickups) never do.
public class ModelImportRules : AssetPostprocessor
{
    const string Root = "Assets/_Project/Art/Models/";
    const float GlowIntensity = 5f;

    bool InScope => assetPath.StartsWith(Root) && assetPath.EndsWith(".fbx");
    bool IsCharacter => assetPath.StartsWith(Root + "Characters/");
    // The Apprentice and what's theirs (the Hook's head, a thrown Pitch Pot): never stilled, wherever time's stopped.
    static readonly string[] InTimeModels = { "apprentice.fbx", "apprentice_gen.fbx", "hook_head.fbx", "provision_pitch_pot.fbx" };
    bool InTime => System.Array.IndexOf(InTimeModels, System.IO.Path.GetFileName(assetPath)) >= 0;

    // (Not thin posts: a Mooring post, a street lantern, a hook post, the far light. They hide nothing worth opening,
    // and a hole in one just looks broken.)
    static readonly string[] Cutaway = { "house", "ruined_wall", "tower", "stone_block", "stone_stairs", "railing",
                                         "drowned_chapel", "islet", "rock", "quay", "jetty", "shortcut_gate", "crate", "barrel",
                                         "terrace", "orchard_steps", "orchard_wall", "press_house",
                                         "glasshouse_house", "glasshouse_roof", "glasshouse_ground", "glasshouse_leaf", "unreaped_field_ground",
                                         "last_hour", "mill_yard", "tailrace" }; // (buildings and walls: not trees)
    // (The Hall's props are things in the rooms, not the rooms: a pendulum overhead must not vanish in the cut; but its
    // facade's are the building's outside, and open with it.)
    static readonly string[] Facade = { "last_hour_props_spire", "last_hour_props_turret", "last_hour_props_gear_wall",
                                        "last_hour_props_counterweight", "last_hour_props_drive.", "last_hour_props_escapement" }; // (drive.: not drive_gear)
    bool IsArchitecture
    {
        get
        {
            if (IsCharacter)
                return false;
            string file = System.IO.Path.GetFileName(assetPath);
            if (file.StartsWith("last_hour_props") && !System.Array.Exists(Facade, f => file.StartsWith(f)))
                return false;
            return System.Array.Exists(Cutaway, c => file.StartsWith(c));
        }
    }

    public override uint GetVersion() => 14; // (14: the Hold's sludge; 13: the Hold's patches; 12: the Apprentice's materials in time; 2: the cutaway flag; 3: environment meshes readable; 4: metal; 5: no cutaway for posts; 6: the Orchard; 7: not its trees; 8: the Glasshouse; 9: the mill, the tailrace; 10: the Hall of the Last Hour; 11: not the Hall's props (but its facade). Bumping re-imports every model)

    void OnPreprocessModel()
    {
        if (!InScope)
            return;
        var importer = (ModelImporter)assetImporter;
        importer.bakeAxisConversion = true;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        importer.importTangents = ModelImporterTangents.None; // replaced by smoothed normals below
        importer.animationType = IsCharacter ? ModelImporterAnimationType.Legacy : ModelImporterAnimationType.None;
        importer.importAnimation = IsCharacter;
        importer.addCollider = !IsCharacter;
        importer.isReadable = !IsCharacter; // (the Soured's ways are built from these at runtime: NavMeshBaker)
    }

    // The Hold's patches (Toon's _Mottle), by material: plate size (m), how long they run up a wall, the dark, light and
    // third tones (times the colour), the wet foot. (the user, 2026-12-04: "the overall vibe is too basic compared to all
    // work we did with the hub... add more detail to the floor and walls, in coloring. Keep it in the palette")
    static readonly System.Collections.Generic.Dictionary<string, float[]> HoldPatches = new System.Collections.Generic.Dictionary<string, float[]>
    {
        // floors: slate plates, a few paler, a few with a green-grey bloom (the eyes' iris green)
        { "HoldRock",             new[] { 1.1f, 1f,   0.78f, 0.78f, 0.85f,  1.22f, 1.19f, 1.16f,  0.86f, 1.10f, 1.00f,  0f } },
        { "HoldRockWet",          new[] { 1.1f, 1f,   0.82f, 0.82f, 0.88f,  1.18f, 1.15f, 1.13f,  0.86f, 1.10f, 1.00f,  0f } },
        // the rock mass's tops: violet in the dark
        { "HoldRockDark",         new[] { 1.5f, 2.5f, 0.72f, 0.72f, 0.80f,  1.50f, 1.42f, 1.50f,  1.30f, 1.15f, 1.55f,  0f } },
        // the living walls: long seeps down them, some warm as the veins, the foot wet
        { "HoldWall_Breathe",     new[] { 0.9f, 3.5f, 0.88f, 0.87f, 0.93f,  1.10f, 1.07f, 1.07f,  1.08f, 1.03f, 0.97f,  1f } }, // (quieter: the sludge is its detail)
        { "HoldWallVein_Breathe", new[] { 0.9f, 3.5f, 0.86f, 0.85f, 0.89f,  1.10f, 1.08f, 1.06f,  1.00f, 1.00f, 1.00f,  1f } },
    };

    void OnPreprocessMaterialDescription(MaterialDescription description, Material material, AnimationClip[] clips)
    {
        if (!InScope)
            return;
        material.shader = Shader.Find("MyGame/Toon");
        // Blender exports linear colours; SetVector stores them without another sRGB conversion.
        Vector4 colour = description.TryGetProperty("DiffuseColor", out Vector4 c) ? c : Vector4.one;
        colour.w = 1f;
        material.SetVector("_BaseColor", colour);
        material.SetFloat("_Cutaway", IsArchitecture ? 1f : 0f);
        material.SetFloat("_InTime", InTime ? 1f : 0f); // (where time's stopped, the rest is drained grey: not the Apprentice)
        if (description.materialName.StartsWith("Torch") && description.materialName.EndsWith("_Glow"))
        {
            // Torch flames: the animated flame shader (sways, stretches, flickers; hot core, dark red tip).
            material.shader = Shader.Find("MyGame/Flame");
            material.SetVector("_EmissionColor", colour * GlowIntensity);
            material.SetVector("_TipColor", new Vector4(colour.x, colour.y * 0.3f, colour.z * 0.2f, 1f) * GlowIntensity * 0.55f);
            return;
        }
        if (description.materialName.EndsWith("_Metal"))
        {
            // Metal: a glint, a bright rim, and deeper shadows (so its highlights stand out).
            material.SetFloat("_Specular", 1.1f);
            material.SetFloat("_SpecularSize", 0.1f);
            material.SetFloat("_RimStrength", 0.45f);
            material.SetVector("_RimColor", Vector4.Lerp(colour, Vector4.one, 0.5f));
            material.SetVector("_ShadowTint", new Vector4(0.5f, 0.46f, 0.6f, 1f));
            material.SetFloat("_AmbientStrength", 0.35f);
        }
        if (description.materialName.EndsWith("_Glow"))
        {
            material.SetVector("_EmissionColor", colour * GlowIntensity);
            material.SetFloat("_OutlineWidth", 0f);
        }
        if (description.materialName.EndsWith("_Ground"))
        {
            material.shader = Shader.Find("MyGame/Ground"); // (the Hub's ground: what it is per vertex, its look per pixel)
            return;
        }
        if (description.materialName.EndsWith("_Vertex"))
        {
            material.SetFloat("_VertexColor", 1f); // (its colour painted on the vertices: the Hub's ground)
            material.SetVector("_BaseColor", Vector4.one);
            material.SetFloat("_OutlineWidth", 0f); // (ground: nothing to outline)
        }
        if (description.materialName.StartsWith("ShoreStone"))
        {
            // The Hub's pebbles: so small their facets mostly face away from the low moon, and an outline swallowed
            // them: no outline, a soft shadow side, more of the sky's light (else they read as black lumps).
            material.SetFloat("_OutlineWidth", 0f);
            material.SetVector("_ShadowTint", new Vector4(0.86f, 0.85f, 0.92f, 1f));
            material.SetFloat("_AmbientStrength", 0.9f);
        }
        if (description.materialName.EndsWith("_Breathe"))
            material.SetFloat("_Breathe", 1f); // (the Hold's living walls: they move with its breath; LivingWalls)
        if (!IsCharacter && HoldPatches.TryGetValue(description.materialName, out var p))
        {
            // The Hold's rock and walls in more than one tone: flat-toned plates, broad damp and dry stretches, the walls'
            // feet wet (Toon's _Mottle). Never on what moves: the patches are laid over the world, not the model.
            material.SetFloat("_Mottle", 1f);
            material.SetFloat("_MottleScale", p[0]);
            material.SetFloat("_MottleRun", p[1]);
            material.SetColor("_MottleDark", new Color(p[2], p[3], p[4]));
            material.SetColor("_MottleLight", new Color(p[5], p[6], p[7]));
            material.SetColor("_MottleTint", new Color(p[8], p[9], p[10]));
            material.SetFloat("_MottleFoot", p[11]);
            material.SetFloat("_MottleFootY", 0.5f); // (the Hold's floor)
            if (description.materialName.StartsWith("HoldWall"))
            {
                // (and something thick always running down them: the user, 2026-12-04, "make the walls flow like some
                // sort of sludge is always running down it, like water but thicker")
                material.SetFloat("_Sludge", 1f);
                material.SetColor("_SludgeColor", new Color(0.075f, 0.06f, 0.085f));
                material.SetFloat("_SludgeSpeed", 0.13f);
                material.SetFloat("_SludgeGloss", 0.7f);
                material.SetFloat("_SludgeAmount", 0.45f);
            }
        }
        if (description.materialName == "HoldKept_Breathe")
            material.SetVector("_EmissionColor", colour * 0.6f); // (the kept glow faintly in the dark: faces, hands, lids, swelling with each breath)
        if (description.materialName == "HoldEyeWhite")
            material.SetVector("_EmissionColor", colour * 0.3f); // (a wet glint: an open eye reads in the dark)
    }

    void OnPostprocessModel(GameObject root)
    {
        if (!InScope)
            return;
        foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            BakeSmoothNormalsIntoTangents(filter.sharedMesh);
        foreach (var skinned in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            BakeSmoothNormalsIntoTangents(skinned.sharedMesh);
    }

    static void BakeSmoothNormalsIntoTangents(Mesh mesh)
    {
        Vector3[] vertices = mesh.vertices;
        Vector3[] normals = mesh.normals;
        var sums = new Dictionary<Vector3Int, Vector3>();
        Vector3Int Key(Vector3 v) => new Vector3Int(Mathf.RoundToInt(v.x * 10000f), Mathf.RoundToInt(v.y * 10000f), Mathf.RoundToInt(v.z * 10000f));

        for (int i = 0; i < vertices.Length; i++)
        {
            var key = Key(vertices[i]);
            sums[key] = (sums.TryGetValue(key, out var sum) ? sum : Vector3.zero) + normals[i];
        }

        var tangents = new Vector4[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 n = sums[Key(vertices[i])].normalized;
            tangents[i] = new Vector4(n.x, n.y, n.z, 1f);
        }
        mesh.tangents = tangents;
    }
}
