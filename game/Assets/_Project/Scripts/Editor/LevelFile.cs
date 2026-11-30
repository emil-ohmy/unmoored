using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

// A level's file (format "level/2", game/Assets/_Project/Levels/<name>.json) as a JSON tree, edited in place: only what's
// touched changes, everything else (notes, fields the map editor doesn't know) rides along (the map editor, 2026-11-30:
// docs/notes/map-editor.md). Written as the level editor's own server and the Python tools write it (one-space indents,
// a newline at the end), so a save changes only what was edited.
public sealed class LevelFile
{
    public const string Folder = "Assets/_Project/Levels";
    public readonly string name, path;
    public readonly JObject root;

    LevelFile(string name, string path, JObject root)
    {
        this.name = name;
        this.path = path;
        this.root = root;
    }

    public static LevelFile Load(string name)
    {
        string path = Path.Combine(Folder, name + ".json");
        var root = JObject.Parse(File.ReadAllText(path), new JsonLoadSettings { LineInfoHandling = LineInfoHandling.Ignore });
        return new LevelFile(name, path, root);
    }

    public JArray Markers => List("markers");
    public JArray Floors => List("floors");
    public JArray Props => List("props");
    public JArray Terrain => List("terrain");

    JArray List(string key)
    {
        if (!(root[key] is JArray list))
            root[key] = list = new JArray();
        return list;
    }

    public IEnumerable<JObject> Entries => Markers.Concat(Floors).Concat(Props).Concat(Terrain).OfType<JObject>();

    public JObject Find(string id) => Entries.FirstOrDefault(e => (string)e["id"] == id);

    // Every entry given an id where it has none, or shares one (the browser editor's "duplicate" copies it): a marker's
    // from its code ("lt-3"), a floor's from its type ("circle-2"), a prop's "prop-4", a stamp's "stamp-1". Returns how
    // many were given.
    public int EnsureIds()
    {
        var seen = new HashSet<string>();
        int given = 0;
        void Give(JArray list, System.Func<JObject, string> stem)
        {
            foreach (var e in list.OfType<JObject>())
            {
                string id = (string)e["id"];
                if (!string.IsNullOrEmpty(id) && seen.Add(id))
                    continue;
                string s = stem(e);
                int k = 1;
                while (seen.Contains($"{s}-{k}") || IdTaken($"{s}-{k}"))
                    k++;
                id = $"{s}-{k}";
                seen.Add(id);
                // (the id first in the entry, where it reads best)
                e.Remove("id");
                e.AddFirst(new JProperty("id", id));
                given++;
            }
        }
        Give(Markers, e => ((string)e["code"] ?? "mark").ToLowerInvariant());
        Give(Floors, e => (string)e["type"] ?? "floor");
        Give(Props, e => "prop");
        Give(Terrain, e => "stamp");
        return given;
    }

    bool IdTaken(string id) => Entries.Any(e => (string)e["id"] == id);

    // A new id for an entry of this stem, not yet in the file.
    public string NewId(string stem)
    {
        int k = 1;
        while (IdTaken($"{stem}-{k}"))
            k++;
        return $"{stem}-{k}";
    }

    public void Save()
    {
        var sw = new StringWriter { NewLine = "\n" };
        using (var w = new JsonTextWriter(sw) { Formatting = Formatting.Indented, Indentation = 1, IndentChar = ' ' })
            root.WriteTo(w);
        File.WriteAllText(path, sw.ToString() + "\n");
    }

    // A number for the file, as the tools write it: whole numbers plain, else to the centimetre (a yaw to the tenth).
    public static JToken Num(float v, int places = 2)
    {
        // (rounded as a double from the float's shortest form: 0.85f is 0.85, not 0.85000002384185791)
        double r = System.Math.Round(double.Parse(v.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
                                                  System.Globalization.CultureInfo.InvariantCulture), places);
        return System.Math.Abs(r - System.Math.Round(r)) < 1e-9 ? new JValue((long)System.Math.Round(r)) : new JValue(r);
    }
}
