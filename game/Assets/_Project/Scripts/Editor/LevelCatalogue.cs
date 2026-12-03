using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

// Everything the Unity level editor can place (the map editor, 2026-11-30: docs/notes/map-editor.md): the set pieces
// (the level markers' kinds, from the browser editor's own sticker sheet, tools/level-editor/index.html, so both editors
// know the same kinds; with variants where a word in the label changes what's built), and the props (every environment
// model). Each with the model that stands for it, and a thumbnail rendered from that model (cached per machine in
// Library/LevelEditorThumbs; remade when the model is newer).
public static class LevelCatalogue
{
    public sealed class Item
    {
        public string key, name, group, kind, code, label, model;
        public bool built = true;   // (a set piece: built in this level by its builder; else placed, and built later)
    }

    static List<Item> items;

    public static List<Item> Items => items ??= Make();

    public static void Refresh()
    {
        items = null;
        thumbs.Clear();
    }

    // (marker variants: the word in the label the builder reads)
    static readonly Dictionary<string, (string name, string label)[]> Variants = new Dictionary<string, (string, string)[]>
    {
        { "LT", new[] { ("Lamp, lit", "A street lamp"), ("Lamp, dark (lit with the lantern)", "A street lamp, dark (lit with the lantern)"), ("Lamp, guttering (the merchant's)", "His lamp, guttering"),
                        ("Lamp, teal (the Drowned City's)", "A teal lantern"), ("Lamp, amber (the Orchard's)", "An amber lantern"), ("Lamp, pale gold (the Hall's)", "A pale gold lantern") } },
        { "AE", new[] { ("Way into the Drowned City", "The Drowned City"), ("Way into the Orchard", "The Orchard of Last Autumn"), ("Way into the Hall", "The Hall of the Last Hour") } },
        { "FIRE", new[] { ("Bonfire, lit", "A bonfire"), ("Fire pit, cold", "A campfire, cold") } },
        { "RU", new[] { ("Ruin: house", "A house, empty"), ("Ruin: chapel", "A roofless chapel, empty"), ("Ruin: storehouse", "A storehouse, empty"), ("Ruin: boathouse", "A boathouse, caved in"), ("Ruin: a tower", "A tower, empty"), ("Ruin: a lighthouse, dark", "A lighthouse, dark") } },
        { "ME", new[] { ("Merchant, caged", "The merchant, caged"), ("Merchant, at home (her shop)", "The merchant, once rescued") } },
    };

    static List<Item> Make()
    {
        var list = new List<Item>();
        // The set pieces: the sticker sheet's groups and kinds.
        string html = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "tools", "level-editor", "index.html"));
        if (File.Exists(html))
        {
            string text = File.ReadAllText(html);
            foreach (Match g in Regex.Matches(text, @"\[""([^""]+)"", ""#[0-9a-fA-F]{6}"", \[(.*?)\]\]\]"))
                foreach (Match k in Regex.Matches(g.Groups[2].Value, @"\[""([A-Z_0-9]+)"", ""([^""]*)""\]"))
                {
                    string code = k.Groups[1].Value, name = k.Groups[2].Value;
                    MainSceneBuilder.PieceModels.TryGetValue(code, out var model);
                    bool built = MainSceneBuilder.HubBuilds(code);
                    if (Variants.TryGetValue(code, out var variants))
                        foreach (var (vName, vLabel) in variants)
                            list.Add(new Item { key = $"marker:{code}:{vLabel}", name = vName, group = g.Groups[1].Value, kind = "marker", code = code, label = vLabel, model = model, built = built });
                    else
                        list.Add(new Item { key = $"marker:{code}", name = name, group = g.Groups[1].Value, kind = "marker", code = code, label = "", model = model, built = built });
                }
        }
        // The props: every environment model, grouped by its family.
        foreach (string path in Directory.GetFiles(Path.Combine(Application.dataPath, "_Project", "Art", "Models", "Environment"), "*.fbx"))
        {
            string name = Path.GetFileNameWithoutExtension(path);
            list.Add(new Item { key = $"prop:{name}", name = Pretty(name), group = "Props: " + Family(name), kind = "prop", model = "Environment/" + name });
        }
        return list;
    }

    static string Family(string name) =>
        name.StartsWith("hub_gen_rock") || name.StartsWith("rock_") || name.StartsWith("hub_gen_boulder") ? "Rocks"
        : name.StartsWith("hub_foliage_") || name.StartsWith("hub_gen_willow") || name.StartsWith("hub_gen_cypress") || name.StartsWith("hub_gen_dead") || name.StartsWith("hub_gen_bush") ? "Growth"
        : name.StartsWith("hub_ruins_") || name.StartsWith("ruined_") ? "Ruins"
        : name.StartsWith("hut_gen_") || name.StartsWith("ferryman_hut") || name.StartsWith("style_test_") ? "The Ferryman's things"
        : name.StartsWith("fire_") || name.Contains("lantern") || name.Contains("lamp") || name.Contains("torch") ? "Fire and light"
        : name.StartsWith("hub_gen_") ? "Generated"
        : name.StartsWith("jetty") || name.StartsWith("quay") || name.StartsWith("boat") || name.StartsWith("dock") ? "Water's edge"
        : name.StartsWith("provision_") || name.StartsWith("upgrade_piece") || name.StartsWith("charge_") ? "Finds"
        : "Other";

    static string Pretty(string name)
    {
        string s = name.Replace("hub_gen_", "").Replace("hub_foliage_", "").Replace("hub_ruins_", "").Replace("hut_gen_", "").Replace('_', ' ');
        return s.Length > 0 ? char.ToUpper(s[0]) + s.Substring(1) : s;
    }

    // ---- Thumbnails

    static readonly Dictionary<string, Texture2D> thumbs = new Dictionary<string, Texture2D>();
    static string ThumbFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "LevelEditorThumbs"));
    const int Size = 96;

    // The item's thumbnail (null if it has no model): loaded from the cache, or rendered now.
    public static Texture2D Thumb(Item item)
    {
        if (string.IsNullOrEmpty(item.model))
            return null;
        if (thumbs.TryGetValue(item.model, out var tex) && tex != null)
            return tex;
        string fbx = Path.Combine(Application.dataPath, "_Project", "Art", "Models", item.model + ".fbx");
        if (!File.Exists(fbx))
            return null;
        Directory.CreateDirectory(ThumbFolder);
        string png = Path.Combine(ThumbFolder, item.model.Replace('/', '_') + ".png");
        if (!File.Exists(png) || File.GetLastWriteTimeUtc(png) < File.GetLastWriteTimeUtc(fbx))
        {
            var made = Render(item.model);
            if (made == null)
                return null;
            File.WriteAllBytes(png, made.EncodeToPNG());
            Object.DestroyImmediate(made);
        }
        tex = new Texture2D(2, 2) { hideFlags = HideFlags.HideAndDontSave };
        tex.LoadImage(File.ReadAllBytes(png));
        thumbs[item.model] = tex;
        return tex;
    }

    // The model, painted as the builder paints it, framed from the game camera's side (from above, a little south),
    // lit by a key and a fill, on a dark ground.
    static Texture2D Render(string model)
    {
        var pru = new PreviewRenderUtility();
        try
        {
            var go = MainSceneBuilder.LevelEditorModel(model, Vector3.zero, 160f);
            if (go == null)
                return null;
            pru.AddSingleGO(go);
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return null;
            // (a rigged body's renderer bounds are its whole rig's reach, far too big: framed by its mesh as it stands)
            Bounds Of(Renderer r)
            {
                if (r is SkinnedMeshRenderer skinned && skinned.sharedMesh != null)
                {
                    var local = skinned.sharedMesh.bounds;
                    var b = new Bounds(skinned.transform.TransformPoint(local.center), Vector3.zero);
                    for (int i = 0; i < 8; i++)
                        b.Encapsulate(skinned.transform.TransformPoint(local.center + Vector3.Scale(local.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))));
                    return b;
                }
                return r.bounds;
            }
            var bounds = Of(renderers[0]);
            foreach (var r in renderers)
                bounds.Encapsulate(Of(r));
            float radius = Mathf.Max(0.2f, bounds.extents.magnitude);
            var cam = pru.camera;
            cam.fieldOfView = 30f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = radius * 20f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.13f, 0.14f, 0.17f);
            var look = Quaternion.Euler(32f, -25f, 0f);
            cam.transform.SetPositionAndRotation(bounds.center - look * Vector3.forward * radius / Mathf.Sin(15f * Mathf.Deg2Rad), look);
            pru.lights[0].intensity = 1.6f;
            pru.lights[0].transform.rotation = Quaternion.Euler(45f, -40f, 0f);
            pru.lights[1].intensity = 0.8f;
            pru.ambientColor = new Color(0.5f, 0.5f, 0.55f);
            pru.BeginStaticPreview(new Rect(0, 0, Size, Size));
            pru.Render(true);
            return pru.EndStaticPreview();
        }
        finally
        {
            pru.Cleanup();
        }
    }
}
