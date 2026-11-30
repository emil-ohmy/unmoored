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
    static void Menu() => Debug.Log("[LevelEditor] " + RoundTrip());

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
