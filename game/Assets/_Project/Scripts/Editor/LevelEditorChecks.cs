using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using MyGame;
using UnityEditor;
using UnityEngine;

// The level editor's own check (the map editor, 2026-11-30: docs/notes/map-editor.md). The test assemblies can't reach
// the editor's code (it's in Assembly-CSharp-Editor), so this drives the window as a person would, on the real level, and
// puts everything back: an untouched save changes nothing; a set piece moved and turned, one deleted, a prop and a
// creature placed: the file has exactly those; rebuilt, the scene has them (the creature alive). Menu: MyGame > Level
// Editor Self-Check; or `unity command script eval 'return LevelEditorChecks.RoundTrip();'`.
public static class LevelEditorChecks
{
    [MenuItem("Assets/MyGame/Level Editor Self-Check")]
    static void Menu() => Debug.Log("[LevelEditor] " + RoundTrip() + "\n" + TerrainRoundTrip() + "\n" + HoldRoundTrip());

    // The Hold's level in the editor: every marker has its entry (or its handle), an untouched save changes nothing; its
    // lantern post moved, a Laden placed: the file has them, and rebuilt, the scene (the post where it was moved, the
    // Laden alive). Then the file put back and rebuilt. (No regrow: the post is built at its marker.)
    public static string HoldRoundTrip()
    {
        var report = new StringBuilder();
        int index = System.Array.FindIndex(MainSceneBuilder.EditableLevels, l => l.level == "the_hold_spiral");
        var (level, scene, build) = MainSceneBuilder.EditableLevels[index];
        string path = Path.Combine(LevelFile.Folder, level + ".json");
        string before = File.ReadAllText(path);
        bool ok = true;
        void Check(bool condition, string what)
        {
            report.Append(condition ? "ok: " : "FAILED: ").Append(what).Append("; ");
            ok &= condition;
        }
        var window = EditorWindow.GetWindow<LevelEditorWindow>();
        var bf = BindingFlags.NonPublic | BindingFlags.Instance;
        var type = typeof(LevelEditorWindow);
        int levelWas = (int)type.GetField("levelIndex", bf).GetValue(window);
        try
        {
            type.GetField("levelIndex", bf).SetValue(window, index);
            build();
            type.GetMethod("RememberIds", bf).Invoke(window, null);
            var file0 = LevelFile.Load(level);
            var entries = Object.FindObjectsByType<LevelEntry>(FindObjectsInactive.Include).Where(e => e.level == level).ToArray();
            var missing = file0.Markers.OfType<Newtonsoft.Json.Linq.JObject>().Select(m => (string)m["id"]).Where(id => entries.All(e => e.id != id)).ToArray();
            Check(missing.Length == 0, missing.Length == 0 ? $"all {entries.Length} markers have their entries" : "no entry for " + string.Join(", ", missing));
            int changed = (int)type.GetMethod("Save", bf).Invoke(window, null);
            Check(changed == 0 && File.ReadAllText(path) == before, "an untouched save changes nothing");

            var post = entries.First(e => e.code == "MP");
            post.transform.position += new Vector3(1f, 0f, 0.5f);
            Vector3 movedTo = post.transform.position;
            Vector3 lademAt = movedTo + new Vector3(3f, 0f, 0f);
            type.GetField("armed", bf).SetValue(window, LevelCatalogue.Items.First(i => i.code == "LA"));
            type.GetMethod("PlaceArmed", bf).Invoke(window, new object[] { lademAt });
            type.GetField("armed", bf).SetValue(window, null);
            type.GetMethod("Save", bf).Invoke(window, null);
            var file = LevelFile.Load(level);
            var pj = file.Find(post.id);
            Check(pj != null && Mathf.Abs((float)pj["e"] - movedTo.x) < 0.01f && Mathf.Abs((float)pj["n"] - movedTo.z) < 0.01f, $"{post.id} moved in the file");
            var laden = file.Markers.OfType<Newtonsoft.Json.Linq.JObject>().LastOrDefault(m => (string)m["code"] == "LA");
            Check(laden != null, "the Laden in the file");

            build();
            var postNow = Object.FindAnyObjectByType<MooringPost>();
            Check(postNow != null && Vector2.Distance(new Vector2(postNow.transform.position.x, postNow.transform.position.z), new Vector2(movedTo.x, movedTo.z)) < 0.05f, "the post rebuilt where it was moved");
            Check(laden != null && Object.FindObjectsByType<LevelEntry>(FindObjectsInactive.Include).Any(e => e.id == (string)laden["id"] && e.GetComponentInChildren<Soured>(true) != null), "the Laden rebuilt, alive");
        }
        finally
        {
            File.WriteAllText(path, before);
            build();
            type.GetField("levelIndex", bf).SetValue(window, levelWas);
        }
        return (ok ? "PASSED: " : "FAILED: ") + report;
    }

    // The Terrain mode: a raise stamp brushed on by the window and a round floor added at the respite's east shore,
    // regrown in Blender: the ground there rises by about the stamp's height, and the floor stands out of the water.
    // Then the file put back and regrown.
    public static string TerrainRoundTrip()
    {
        var report = new StringBuilder();
        var (level, scene, build) = MainSceneBuilder.EditableLevels[0];
        string path = Path.Combine(LevelFile.Folder, level + ".json");
        string before = File.ReadAllText(path);
        bool ok = true;
        void Check(bool condition, string what)
        {
            report.Append(condition ? "ok: " : "FAILED: ").Append(what).Append("; ");
            ok &= condition;
        }
        var window = EditorWindow.GetWindow<LevelEditorWindow>();
        typeof(LevelEditorWindow).GetField("levelIndex", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(window, 0);   // (the Hub)
        var bf = BindingFlags.NonPublic | BindingFlags.Instance;
        var sf = BindingFlags.NonPublic | BindingFlags.Static;
        var type = typeof(LevelEditorWindow);
        object Call(string name, params object[] args) => type.GetMethod(name, bf).Invoke(window, args);
        Vector3 GroundAt(Vector3 at) => (Vector3)type.GetMethod("GroundAt", sf).Invoke(null, new object[] { at });
        // (what the ground is there: its vertex colour's A, turf 0 .. rock 1, from the grown mesh under the point)
        float RockAt(Vector3 at)
        {
            var hit = Physics.RaycastAll(new Vector3(at.x, 80f, at.z), Vector3.down, 200f)
                .Where(h => h.collider is MeshCollider && h.collider.transform.parent != null && h.collider.transform.parent.name.StartsWith("The Islands"))
                .OrderBy(h => h.distance).FirstOrDefault();
            var mesh = hit.collider != null ? ((MeshCollider)hit.collider).sharedMesh : null;
            if (mesh == null || hit.triangleIndex < 0 || mesh.colors.Length == 0)
                return -1f;
            var tris = mesh.triangles;
            var colours = mesh.colors;
            var b = hit.barycentricCoordinate;
            return colours[tris[hit.triangleIndex * 3]].a * b.x + colours[tris[hit.triangleIndex * 3 + 1]].a * b.y + colours[tris[hit.triangleIndex * 3 + 2]].a * b.z;
        }
        bool regrown = false;
        try
        {
            build();
            type.GetField("autoRegrow", bf).SetValue(window, false);
            Call("RememberIds");
            var bench = Object.FindObjectsByType<LevelEntry>(FindObjectsInactive.Include).First(e => e.level == level && e.code == "BN");
            Vector3 spot = bench.transform.position + new Vector3(0f, 0f, 1.2f);
            float ground0 = GroundAt(spot).y;
            Vector3 shore = new Vector3(58f, 0f, 17f);   // (inside the new round: its shore falls off over its outer 2 m)
            float shore0 = GroundAt(shore).y;
            Vector3 painted = spot + new Vector3(-6f, 0f, 0f);
            float rock0 = RockAt(painted);

            type.GetField("brushKind", bf).SetValue(window, 0);   // (raise)
            type.GetField("brushRadius", bf).SetValue(window, 3f);
            type.GetField("brushAmount", bf).SetValue(window, 1f);
            string stamp = (string)Call("AddStamp", GroundAt(spot));
            type.GetField("brushKind", bf).SetValue(window, 4);   // (paint)
            type.GetField("brushPaint", bf).SetValue(window, 4);  // (rock)
            type.GetField("brushRadius", bf).SetValue(window, 2.5f);
            Call("AddStamp", GroundAt(painted));
            var file = LevelFile.Load(level);
            file.Floors.Add(new Newtonsoft.Json.Linq.JObject { ["id"] = file.NewId("circle"), ["type"] = "circle", ["top"] = 0.5, ["e"] = 57, ["n"] = 17, ["r"] = 4 });
            file.Save();
            Check(LevelFile.Load(level).Find(stamp) is var sj && sj != null && (string)sj["kind"] == "raise", $"{stamp} in the file");
            Check((bool)type.GetProperty("NeedsRegrow", bf).GetValue(window), "the ground known to be behind the file");

            regrown = (bool)Call("Regrow", false, true);
            Check(regrown, "regrown in Blender and rebuilt");
            float ground1 = GroundAt(spot).y, shore1 = GroundAt(shore).y;
            Check(ground1 - ground0 > 0.7f && ground1 - ground0 < 1.3f, $"the ground raised {ground1 - ground0:0.00} m under the stamp (1 asked)");
            float rock1 = RockAt(painted);
            Check(rock0 >= 0f && rock0 < 0.5f && rock1 > 0.8f, $"painted rock ({rock0:0.00} -> {rock1:0.00})");
            Check(shore0 < 0.1f && shore1 > 0.4f, $"the new floor grown out of the water ({shore0:0.00} -> {shore1:0.00})");
            Check(!(bool)type.GetProperty("NeedsRegrow", bf).GetValue(window), "the ground caught up");
        }
        finally
        {
            File.WriteAllText(path, before);
            if (!(bool)Call("Regrow", false, true))
                report.Append("FAILED: the ground put back; ");
        }
        return (ok ? "PASSED: " : "FAILED: ") + report;
    }

    public static string RoundTrip()
    {
        var report = new StringBuilder();
        var (level, scene, build) = MainSceneBuilder.EditableLevels[0];
        string path = Path.Combine(LevelFile.Folder, level + ".json");
        string before = File.ReadAllText(path);
        bool ok = true;
        void Check(bool condition, string what)
        {
            report.Append(condition ? "ok: " : "FAILED: ").Append(what).Append("; ");
            ok &= condition;
        }
        try
        {
            build();
            var window = EditorWindow.GetWindow<LevelEditorWindow>();
            typeof(LevelEditorWindow).GetField("levelIndex", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(window, 0);   // (the Hub)
            var bf = BindingFlags.NonPublic | BindingFlags.Instance;
            var type = typeof(LevelEditorWindow);
            type.GetMethod("RememberIds", bf).Invoke(window, null);
            int changed = (int)type.GetMethod("Save", bf).Invoke(window, null);
            Check(changed == 0 && File.ReadAllText(path) == before, "an untouched save changes nothing");

            var entries = Object.FindObjectsByType<LevelEntry>(FindObjectsInactive.Include).Where(e => e.level == level).ToArray();
            var moved = entries.First(e => e.code == "BN");
            var deleted = entries.First(e => e.code == "RK");
            float yaw0 = moved.builtYaw;
            moved.transform.position += new Vector3(1.5f, 0f, 0f);
            moved.transform.rotation = Quaternion.Euler(0f, 30f, 0f) * moved.transform.rotation;
            Vector3 movedTo = moved.transform.position;
            string movedId = moved.id, deletedId = deleted.id;
            Object.DestroyImmediate(deleted.gameObject);
            var armed = type.GetField("armed", bf);
            var place = type.GetMethod("PlaceArmed", bf);
            Vector3 propAt = movedTo + new Vector3(2.5f, 0f, 1.5f), creatureAt = movedTo + new Vector3(-2f, 0f, -3f);
            armed.SetValue(window, LevelCatalogue.Items.First(i => i.key == "prop:hub_gen_boulder"));
            place.Invoke(window, new object[] { propAt });
            armed.SetValue(window, LevelCatalogue.Items.First(i => i.code == "LA"));
            place.Invoke(window, new object[] { creatureAt });
            armed.SetValue(window, null);
            type.GetMethod("Save", bf).Invoke(window, null);

            var file = LevelFile.Load(level);
            var mj = file.Find(movedId);
            Check(mj != null && Mathf.Abs((float)mj["e"] - movedTo.x) < 0.01f, $"{movedId} moved in the file");
            Check(mj != null && mj["yaw"] != null && Mathf.Abs(Mathf.DeltaAngle((float)mj["yaw"], yaw0 + 30f)) < 0.2f, $"{movedId} turned by 30 in the file");
            Check(file.Find(deletedId) == null, $"{deletedId} deleted from the file");
            var newProp = file.Props.OfType<Newtonsoft.Json.Linq.JObject>().LastOrDefault(p => (string)p["model"] == "Environment/hub_gen_boulder");
            var newCreature = file.Markers.OfType<Newtonsoft.Json.Linq.JObject>().LastOrDefault(m => (string)m["code"] == "LA");
            Check(newProp != null && Mathf.Abs((float)newProp["e"] - propAt.x) < 0.01f, "the boulder in the file");
            Check(newCreature != null && Mathf.Abs((float)newCreature["n"] - creatureAt.z) < 0.01f, "the Laden in the file");

            build();
            var rebuilt = Object.FindObjectsByType<LevelEntry>(FindObjectsInactive.Include).Where(e => e.level == level).ToArray();
            var mr = rebuilt.FirstOrDefault(e => e.id == movedId);
            Check(mr != null && Vector2.Distance(new Vector2(mr.transform.position.x, mr.transform.position.z), new Vector2(movedTo.x, movedTo.z)) < 0.02f, $"{movedId} rebuilt where it was moved");
            Check(rebuilt.All(e => e.id != deletedId), $"{deletedId} not rebuilt");
            Check(newProp != null && rebuilt.Any(e => e.id == (string)newProp["id"] && e.GetComponentsInChildren<Renderer>().Length > 0), "the boulder rebuilt");
            Check(newCreature != null && rebuilt.Any(e => e.id == (string)newCreature["id"] && e.GetComponentInChildren<Soured>(true) != null), "the Laden rebuilt, alive");
        }
        finally
        {
            File.WriteAllText(path, before);
            build();
        }
        return (ok ? "PASSED: " : "FAILED: ") + report;
    }
}
