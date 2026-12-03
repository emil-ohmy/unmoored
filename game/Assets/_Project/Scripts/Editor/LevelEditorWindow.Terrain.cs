using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

// The level editor's Terrain mode (the map editor's phase 5, 2026-11-30: docs/notes/map-editor.md; the user: "I wouldnt
// mind being able to shape terrain as well"). The ground isn't sculpted in Unity: it's grown in Blender from the level's
// file (hub_drawn.py: the floors, the set pieces' clearings and ways, and the terrain stamps), so what's edited here is
// the file, and Regrow grows the ground again (~10 s) and rebuilds the scene.
//  - Floors (the islands' shapes): drawn as outlines, the picked one with handles: a round's middle and radius, a
//    rectangle's middle, corner and turn, a path's points; its height (`top`) and the rest in the panel. New ones are
//    put where the Scene view looks. A floor away from every built island isn't grown (shown dashed).
//  - Stamps (brushed on): raise, lower (metres at the middle, easing to nothing at the rim), flatten (to a height:
//    where you clicked), smooth (lumps eased out), paint (turf, lush turf, worn way, shingle, rock). Arm the brush,
//    click on the ground; each stamp stays editable (moved, resized, deleted) like a floor.
// Every change is written to the file at once (one undo step per drag), and, with "Regrow after each change" on, the
// ground follows a moment later.
public sealed partial class LevelEditorWindow
{
    enum Mode { Place, Terrain }
    Mode mode;

    static readonly string[] StampKinds = { "raise", "lower", "flatten", "smooth", "paint" };
    static readonly string[] StampNames = { "Raise", "Lower", "Flatten", "Smooth", "Paint" };
    static readonly string[] PaintKinds = { "turf", "green", "way", "shingle", "rock" };
    static readonly string[] PaintNames = { "Turf", "Lush turf", "Worn way", "Shingle", "Rock" };
    static readonly string[] Looks = { "", "turf", "rock", "marsh", "sand", "graves", "lush" };
    static readonly string[] LookNames = { "(as the island's other floors)", "Turf", "Rock", "Marsh (low, reeds, willows)", "Sand (a bar of shingle)", "Graves (asphodel, cypresses)", "Lush (greener turf)" };

    bool brushing;
    int brushKind, brushPaint;
    float brushRadius = 3f, brushAmount = 0.6f;
    bool autoRegrow = true;
    string picked;   // (the picked floor's or stamp's id)
    Vector2 terrainScroll;

    // ---- The file, as the terrain mode edits it: held while a handle drags, written when it's let go

    LevelFile tf;
    System.DateTime tfTime;
    bool tfDirty, tfEditing;
    readonly List<string> terrainUndo = new List<string>();
    string tfText;   // (the file as last written or read: what an undo step goes back to)
    double regrowAt = -1;

    string LevelPath => Path.Combine(LevelFile.Folder, Level.level + ".json");

    LevelFile TF
    {
        get
        {
            var time = File.GetLastWriteTimeUtc(LevelPath);
            if (tf == null || tf.name != Level.level || (!tfDirty && time != tfTime))
            {
                tf = LevelFile.Load(Level.level);
                tfTime = time;
                tfText = File.ReadAllText(LevelPath);
            }
            return tf;
        }
    }

    // Before a change: the file as it was, for Undo (once per drag or field edit).
    void BeginEdit()
    {
        var _ = TF;
        if (!tfEditing)
        {
            terrainUndo.Add(tfText);
            if (terrainUndo.Count > 50)
                terrainUndo.RemoveAt(0);
            tfEditing = true;
        }
        tfDirty = true;
    }

    // The held changes written to the file (and the ground regrown a moment later, if asked).
    void FlushTerrain(bool regrow = true)
    {
        tfEditing = false;
        if (!tfDirty || tf == null)
            return;
        tf.Save();
        tfDirty = false;
        tfTime = File.GetLastWriteTimeUtc(tf.path);
        tfText = File.ReadAllText(tf.path);
        if (regrow && autoRegrow)
        {
            regrowAt = EditorApplication.timeSinceStartup + 0.8;
            EditorApplication.update -= WaitToRegrow;
            EditorApplication.update += WaitToRegrow;
        }
        Repaint();
    }

    void WaitToRegrow()
    {
        if (EditorApplication.timeSinceStartup < regrowAt || GUIUtility.hotControl != 0)
            return;
        EditorApplication.update -= WaitToRegrow;
        Regrow();
    }

    void UndoTerrain()
    {
        if (terrainUndo.Count == 0)
            return;
        string text = terrainUndo[terrainUndo.Count - 1];
        terrainUndo.RemoveAt(terrainUndo.Count - 1);
        File.WriteAllText(LevelPath, text);
        tf = null;
        tfDirty = tfEditing = false;
        status = "Undone";
        if (autoRegrow)
            Regrow();
        SceneView.RepaintAll();
    }

    // ---- Whether the ground is as the file says: a print of what it grows from (floors, stamps, set pieces' places),
    // kept per machine when it's grown

    static string PrintFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "LevelEditorGrown"));
    string PrintPath => Path.Combine(PrintFolder, Level.level + ".txt");

    static string GrowPrint(JObject root)
    {
        var sb = new StringBuilder();
        sb.Append(root["floors"]?.ToString(Formatting.None)).Append('|').Append(root["terrain"]?.ToString(Formatting.None)).Append('|');
        foreach (var m in (root["markers"] as JArray ?? new JArray()).OfType<JObject>())
            sb.Append(m["code"]).Append(',').Append(m["label"]).Append(',').Append(m["e"]).Append(',').Append(m["n"]).Append(';');
        using (var md5 = System.Security.Cryptography.MD5.Create())
            return System.BitConverter.ToString(md5.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()))).Replace("-", "");
    }

    string cachedPrint;
    System.DateTime cachedPrintTime;

    bool NeedsRegrow
    {
        get
        {
            if (!MainSceneBuilder.LevelGrowers.ContainsKey(Level.level) || !File.Exists(LevelPath))
                return false;
            var time = File.GetLastWriteTimeUtc(LevelPath);
            if (cachedPrint == null || time != cachedPrintTime)
            {
                cachedPrint = GrowPrint(JObject.Parse(File.ReadAllText(LevelPath)));
                cachedPrintTime = time;
            }
            if (!File.Exists(PrintPath))
            {
                // (first time on this machine: taken as grown, as it was committed)
                Directory.CreateDirectory(PrintFolder);
                File.WriteAllText(PrintPath, cachedPrint);
            }
            return File.ReadAllText(PrintPath).Trim() != cachedPrint || tfDirty;
        }
    }

    // ---- Regrowing: Blender headless on the level's grower script, then the model re-imported and the scene rebuilt

    Process grower;
    readonly StringBuilder growerLog = new StringBuilder();
    double growStarted;
    string growPrint;
    bool growAgain, playAfterGrow;

    bool Growing => grower != null;

    static string Repo => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));

    // Blender: $BLENDER, else where tools/env.sh looks (the newest installed on Windows).
    static string BlenderPath()
    {
        string env = System.Environment.GetEnvironmentVariable("BLENDER");
        if (!string.IsNullOrEmpty(env) && File.Exists(env))
            return env;
        if (Application.platform == RuntimePlatform.WindowsEditor)
        {
            string dir = @"C:\Program Files\Blender Foundation";
            if (!Directory.Exists(dir))
                return null;
            return Directory.GetDirectories(dir, "Blender*")
                .Select(d => Path.Combine(d, "blender.exe")).Where(File.Exists)
                .OrderBy(p => System.Version.TryParse(new string(Path.GetFileName(Path.GetDirectoryName(p)).Where(c => char.IsDigit(c) || c == '.').ToArray()), out var v) ? v : new System.Version(0, 0))
                .LastOrDefault();
        }
        if (Application.platform == RuntimePlatform.OSXEditor)
            return File.Exists("/Applications/Blender.app/Contents/MacOS/Blender") ? "/Applications/Blender.app/Contents/MacOS/Blender" : null;
        return "blender";
    }

    // Starts a regrow (or queues one, if one's running). `wait`: runs it to the end now (the self-check).
    bool Regrow(bool play = false, bool wait = false)
    {
        if (Growing)
        {
            growAgain = true;
            playAfterGrow |= play;
            return false;
        }
        if (!MainSceneBuilder.LevelGrowers.TryGetValue(Level.level, out var grows))
        {
            status = $"{Level.level}'s ground isn't grown from its file";
            return false;
        }
        string blender = BlenderPath();
        if (blender == null)
        {
            status = "Blender not found (set BLENDER to it)";
            Debug.LogError("[LevelEditor] " + status);
            return false;
        }
        FlushTerrain(false);
        // (what's been moved in the scene saved first: the rebuild after would lose it, and it shapes the ground)
        if (LevelOpen)
            Save();
        growPrint = GrowPrint(JObject.Parse(File.ReadAllText(LevelPath)));
        playAfterGrow = play;
        growerLog.Clear();
        var info = new ProcessStartInfo(blender,
            $"-b --factory-startup --python-exit-code 1 --python \"{Path.Combine(Repo, "tools", "blender", "build_model.py")}\" -- \"{Path.Combine(Repo, grows.script)}\"")
        {
            WorkingDirectory = Repo,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };
        grower = new Process { StartInfo = info, EnableRaisingEvents = true };
        grower.OutputDataReceived += (_, e) => { if (e.Data != null) lock (growerLog) growerLog.AppendLine(e.Data); };
        grower.ErrorDataReceived += (_, e) => { if (e.Data != null) lock (growerLog) growerLog.AppendLine(e.Data); };
        grower.Start();
        grower.BeginOutputReadLine();
        grower.BeginErrorReadLine();
        growStarted = EditorApplication.timeSinceStartup;
        status = $"Regrowing {Level.level}…";
        if (wait)
        {
            grower.WaitForExit(300000);
            return FinishGrowing();
        }
        EditorApplication.update -= WatchGrower;
        EditorApplication.update += WatchGrower;
        return true;
    }

    void WatchGrower()
    {
        if (grower == null)
        {
            EditorApplication.update -= WatchGrower;
            return;
        }
        if (!grower.HasExited)
        {
            status = $"Regrowing {Level.level}… {EditorApplication.timeSinceStartup - growStarted:0} s";
            Repaint();
            return;
        }
        EditorApplication.update -= WatchGrower;
        FinishGrowing();
        if (growAgain)
        {
            growAgain = false;
            Regrow(playAfterGrow);
        }
    }

    bool FinishGrowing()
    {
        grower.WaitForExit();   // (the output read to its end)
        int code = grower.ExitCode;
        grower.Dispose();
        grower = null;
        string log;
        lock (growerLog)
            log = growerLog.ToString();
        if (code != 0 || !log.Contains("exported"))
        {
            status = "Regrow failed: see the Console";
            Debug.LogError($"[LevelEditor] Regrowing {Level.level} failed (exit {code}):\n" + string.Join("\n", log.Split('\n').Where(l => l.Contains("Error") || l.Contains("Traceback") || l.Contains("line ")).Take(30)));
            Repaint();
            return false;
        }
        Directory.CreateDirectory(PrintFolder);
        File.WriteAllText(PrintPath, growPrint);
        string grown = log.Split('\n').FirstOrDefault(l => l.StartsWith("[") && !l.StartsWith("[kit]"))?.Trim() ?? "";
        AssetDatabase.ImportAsset(MainSceneBuilder.LevelGrowers[Level.level].model, ImportAssetOptions.ForceUpdate);
        AssetDatabase.Refresh();
        Rebuild(playAfterGrow);
        playAfterGrow = false;
        status = $"Regrown and rebuilt in {EditorApplication.timeSinceStartup - growStarted:0} s {grown}";
        Debug.Log("[LevelEditor] " + status);
        Repaint();
        return true;
    }

    // ---- The panel

    void DrawTerrain()
    {
        var file = TF;
        if (!MainSceneBuilder.LevelGrowers.ContainsKey(Level.level))
        {
            EditorGUILayout.HelpBox($"{Level.level}'s ground isn't grown from its file yet.", MessageType.Info);
            return;
        }
        if (Growing)
            EditorGUILayout.HelpBox(status, MessageType.None);
        else if (NeedsRegrow)
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.HelpBox("The ground hasn't caught up with the file.", MessageType.Warning);
                if (GUILayout.Button("Regrow now", GUILayout.Width(90), GUILayout.Height(38)))
                    Regrow();
            }
        using (new EditorGUILayout.HorizontalScope())
        {
            autoRegrow = GUILayout.Toggle(autoRegrow, new GUIContent(" Regrow after each change", "~10 s, then the scene's rebuilt"));
            GUILayout.FlexibleSpace();
            using (new EditorGUI.DisabledScope(terrainUndo.Count == 0 || Growing))
                if (GUILayout.Button(new GUIContent($"Undo ({terrainUndo.Count})", "Undo the last terrain change"), EditorStyles.miniButton, GUILayout.Width(70)))
                    UndoTerrain();
        }

        // The brush (where the level's grower reads stamps).
        EditorGUILayout.Space(4);
        if (!MainSceneBuilder.LevelGrowers[Level.level].stamps)
        {
            brushing = false;
            EditorGUILayout.HelpBox($"{Level.level}'s grower doesn't read terrain stamps: shape it with its floors.", MessageType.None);
        }
        else
            DrawBrush();
        DrawFloorsAndStamps(file);
    }

    void DrawBrush()
    {
        EditorGUILayout.LabelField("Brush", EditorStyles.boldLabel);
        using (new EditorGUILayout.HorizontalScope())
        {
            var was = GUI.backgroundColor;
            if (brushing)
                GUI.backgroundColor = new Color(1f, 0.7f, 0.3f);
            if (GUILayout.Button(brushing ? "Brushing: click the ground (Esc stops)" : "Brush stamps on", GUILayout.Height(24)))
            {
                brushing = !brushing;
                SceneView.RepaintAll();
            }
            GUI.backgroundColor = was;
        }
        brushKind = GUILayout.Toolbar(brushKind, StampNames);
        if (StampKinds[brushKind] == "paint")
            brushPaint = GUILayout.Toolbar(brushPaint, PaintNames);
        brushRadius = EditorGUILayout.Slider(new GUIContent("Radius (m)", "- and = in the Scene view"), brushRadius, 0.5f, 20f);
        if (StampKinds[brushKind] is "raise" or "lower")
            brushAmount = EditorGUILayout.Slider(new GUIContent("Height (m)", "at the middle, easing to nothing at the rim"), brushAmount, 0.1f, 4f);
        else if (StampKinds[brushKind] != "flatten")
            brushAmount = EditorGUILayout.Slider(new GUIContent("Strength", "0..1"), Mathf.Min(brushAmount, 1f), 0.1f, 1f);
        else
            EditorGUILayout.LabelField(" ", "Flattens to the height where you click", EditorStyles.miniLabel);
    }

    void DrawFloorsAndStamps(LevelFile file)
    {
        // New floors.
        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField("Floors (the islands' shapes)", EditorStyles.boldLabel);
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("New round")) AddFloor("circle");
            if (GUILayout.Button("New rectangle")) AddFloor("rect");
            if (GUILayout.Button("New path")) AddFloor("path");
        }

        // The lists.
        terrainScroll = EditorGUILayout.BeginScrollView(terrainScroll, GUILayout.MinHeight(120));
        foreach (var f in file.Floors.OfType<JObject>())
            ListRow(f, $"{(string)f["type"]}  top {(double?)f["top"] ?? 0:0.##}", Grown(f) ? "" : "  (not grown)");
        if (file.Terrain.Count > 0)
            EditorGUILayout.LabelField("Stamps", EditorStyles.boldLabel);
        foreach (var s in file.Terrain.OfType<JObject>())
            ListRow(s, StampText(s), "");
        EditorGUILayout.EndScrollView();

        DrawPicked(file);
    }

    static string StampText(JObject s)
    {
        string kind = (string)s["kind"];
        string what = kind == "paint" ? $"paint {(string)s["paint"]}" : kind == "flatten" ? $"flatten to {(double?)s["u"] ?? 0.5:0.##}" : kind;
        return $"{what}  r {(double?)s["r"] ?? 0:0.#}" + (kind is "raise" or "lower" ? $"  {(double?)s["amount"] ?? 0.5:0.##} m" : "");
    }

    void ListRow(JObject json, string text, string warn)
    {
        string id = (string)json["id"];
        bool on = id == picked;
        var style = new GUIStyle(EditorStyles.label) { richText = true };
        string line = $"{(on ? "<b>" : "")}{id}{(on ? "</b>" : "")}   <color=#999>{text}</color>{(warn != "" ? $"<color=#e98>{warn}</color>" : "")}";
        if (GUILayout.Button(line, style))
        {
            picked = on ? null : id;
            brushing = false;
            if (picked != null && SceneView.lastActiveSceneView is SceneView view)
                view.LookAt(Centre(json), view.rotation, view.size);
            SceneView.RepaintAll();
        }
    }

    void DrawPicked(LevelFile file)
    {
        var json = picked != null ? file.Find(picked) : null;
        if (json == null)
            return;
        EditorGUILayout.Space(4);
        bool floor = json["type"] != null;
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.LabelField(picked, EditorStyles.boldLabel);
            if (GUILayout.Button("Delete", EditorStyles.miniButton, GUILayout.Width(56)))
            {
                BeginEdit();
                json.Remove();
                picked = null;
                FlushTerrain();
                SceneView.RepaintAll();
                return;
            }
        }
        EditorGUI.BeginChangeCheck();
        if (floor)
        {
            string type = (string)json["type"];
            // (its island's name on the chart and what it's like: hub_drawn's `name` and `look`, 2026-12-03)
            string name = (string)json["name"] ?? "";
            string newName = EditorGUILayout.DelayedTextField(new GUIContent("Island's name", "On the chart, and said as you land (one floor of an island is enough)"), name);
            if (newName != name)
            {
                BeginEdit();
                if (string.IsNullOrWhiteSpace(newName)) json.Remove("name"); else json["name"] = newName;
                FlushTerrain();
            }
            int look = System.Array.IndexOf(Looks, (string)json["look"] ?? "");
            int newLook = EditorGUILayout.Popup(new GUIContent("Look", "What its island is like (hub_drawn's looks); a cliff (top 3 m or more) is rock"), Mathf.Max(0, look), LookNames);
            if (newLook != Mathf.Max(0, look))
            {
                BeginEdit();
                if (newLook == 0) json.Remove("look"); else json["look"] = Looks[newLook];
                FlushTerrain();
            }
            Field(json, "top", "Height (top, m)");
            if (type == "circle")
            {
                Field(json, "e", "East"); Field(json, "n", "North"); Field(json, "r", "Radius");
            }
            else if (type == "rect")
            {
                Field(json, "e", "East"); Field(json, "n", "North"); Field(json, "w", "Width (east)"); Field(json, "h", "Depth (north)"); Field(json, "rot", "Turned (°)", 1);
            }
            else
            {
                Field(json, "width", "Width");
                using (new EditorGUILayout.HorizontalScope())
                {
                    var points = (JArray)json["points"];
                    EditorGUILayout.LabelField($"{points.Count} points", GUILayout.Width(70));
                    if (GUILayout.Button("Add a point", EditorStyles.miniButton))
                    {
                        BeginEdit();
                        var a = PointAt(points, points.Count - 2);
                        var b = PointAt(points, points.Count - 1);
                        var next = b + (b - a).normalized * 4f;
                        points.Add(new JArray(LevelFile.Num(next.x), LevelFile.Num(next.y)));
                    }
                    using (new EditorGUI.DisabledScope(points.Count <= 2))
                        if (GUILayout.Button("Remove the last", EditorStyles.miniButton))
                        {
                            BeginEdit();
                            points.RemoveAt(points.Count - 1);
                        }
                }
            }
        }
        else
        {
            string kind = (string)json["kind"];
            int k = System.Array.IndexOf(StampKinds, kind);
            int nk = GUILayout.Toolbar(k, StampNames);
            if (nk != k && nk >= 0)
            {
                BeginEdit();
                json["kind"] = StampKinds[nk];
                if (StampKinds[nk] == "paint" && json["paint"] == null) json["paint"] = "turf";
                if (StampKinds[nk] == "flatten" && json["u"] == null) json["u"] = LevelFile.Num(GroundAt(Centre(json)).y);
            }
            kind = (string)json["kind"];
            if (kind == "paint")
            {
                int p = System.Array.IndexOf(PaintKinds, (string)json["paint"]);
                int np = GUILayout.Toolbar(Mathf.Max(0, p), PaintNames);
                if (np != p) { BeginEdit(); json["paint"] = PaintKinds[np]; }
            }
            Field(json, "e", "East"); Field(json, "n", "North"); Field(json, "r", "Radius");
            if (kind == "flatten") Field(json, "u", "To the height (m)");
            else Field(json, "amount", kind is "raise" or "lower" ? "Height (m)" : "Strength (0..1)");
        }
        string note = (string)json["note"] ?? "";
        EditorGUILayout.LabelField("Note");
        string newNote = EditorGUILayout.TextArea(note, GUILayout.MinHeight(36));
        if (newNote != note)
        {
            BeginEdit();
            if (string.IsNullOrWhiteSpace(newNote)) json.Remove("note"); else json["note"] = newNote;
        }
        // (a field's edits written once it's left: typing "12" isn't two regrows)
        if (tfDirty && GUIUtility.keyboardControl == 0)
            FlushTerrain();
        if (EditorGUI.EndChangeCheck())
            SceneView.RepaintAll();
    }

    void Field(JObject json, string key, string label, int places = 2)
    {
        float v = json[key] != null ? (float)json[key] : 0f;
        float nv = EditorGUILayout.DelayedFloatField(label, v);
        if (Mathf.Abs(nv - v) > 1e-4f)
        {
            BeginEdit();
            json[key] = LevelFile.Num(nv, places);
            FlushTerrain();
        }
    }

    // ---- Adding

    void AddFloor(string type)
    {
        var view = SceneView.lastActiveSceneView;
        Vector3 at = view != null ? view.pivot : Vector3.zero;
        float top = Mathf.Max(0.5f, Mathf.Round(GroundAt(at).y * 10f) / 10f);
        BeginEdit();
        var file = TF;
        var json = new JObject { ["id"] = file.NewId(type), ["type"] = type, ["top"] = LevelFile.Num(top) };
        if (type == "circle")
        {
            json["e"] = LevelFile.Num(at.x); json["n"] = LevelFile.Num(at.z); json["r"] = 4;
        }
        else if (type == "rect")
        {
            json["e"] = LevelFile.Num(at.x); json["n"] = LevelFile.Num(at.z); json["w"] = 8; json["h"] = 6; json["rot"] = 0;
        }
        else
        {
            json["width"] = 3;
            json["points"] = new JArray(new JArray(LevelFile.Num(at.x - 4f), LevelFile.Num(at.z)), new JArray(LevelFile.Num(at.x + 4f), LevelFile.Num(at.z)));
        }
        json["note"] = $"Drawn in the Unity level editor ({System.DateTime.Now:yyyy-MM-dd})";
        file.Floors.Add(json);
        picked = (string)json["id"];
        FlushTerrain();
        SceneView.RepaintAll();
    }

    // A stamp of the brush's kind put down here (also the self-check's way in).
    string AddStamp(Vector3 at)
    {
        BeginEdit();
        var file = TF;
        string kind = StampKinds[brushKind];
        var json = new JObject
        {
            ["id"] = file.NewId("stamp"), ["kind"] = kind,
            ["e"] = LevelFile.Num(at.x), ["n"] = LevelFile.Num(at.z), ["r"] = LevelFile.Num(brushRadius),
        };
        if (kind == "flatten")
            json["u"] = LevelFile.Num(at.y);
        else
            json["amount"] = LevelFile.Num(kind is "raise" or "lower" ? brushAmount : Mathf.Min(1f, brushAmount));
        if (kind == "paint")
            json["paint"] = PaintKinds[brushPaint];
        file.Terrain.Add(json);
        FlushTerrain();
        return (string)json["id"];
    }

    // ---- Where things are

    static Vector2 PointAt(JArray points, int i)
    {
        var p = (JArray)points[Mathf.Clamp(i, 0, points.Count - 1)];
        return new Vector2((float)p[0], (float)p[1]);
    }

    static Vector3 Centre(JObject json)
    {
        float top = json["top"] != null ? (float)json["top"] : json["u"] != null ? (float)json["u"] : 0.5f;
        if ((string)json["type"] == "path")
        {
            var points = (JArray)json["points"];
            var a = PointAt(points, 0);
            var b = PointAt(points, 1);
            var m = (a + b) / 2f;
            return new Vector3(m.x, top, m.y);
        }
        return new Vector3((float)json["e"], top, (float)json["n"]);
    }

    static bool IsGround(Collider c) => c.transform.parent != null && c.transform.parent.name.StartsWith("The Islands");

    // The grown ground under a point (or the point at the water, 0, if there's none).
    static Vector3 GroundAt(Vector3 at)
    {
        var hits = Physics.RaycastAll(new Vector3(at.x, 80f, at.z), Vector3.down, 200f, ~0, QueryTriggerInteraction.Ignore)
            .Where(h => IsGround(h.collider)).OrderBy(h => h.distance).ToArray();
        return hits.Length > 0 ? hits[0].point : new Vector3(at.x, 0f, at.z);
    }

    // Whether a floor's ground was grown (some ground near its height at its middle).
    static bool Grown(JObject f)
    {
        var c = Centre(f);
        return Mathf.Abs(GroundAt(c).y - c.y) < 1.5f && Physics.RaycastAll(new Vector3(c.x, 80f, c.z), Vector3.down, 200f).Any(h => IsGround(h.collider));
    }

    static Color StampColour(JObject s)
    {
        switch ((string)s["kind"])
        {
            case "raise": return new Color(1f, 0.6f, 0.25f);
            case "lower": return new Color(0.35f, 0.6f, 1f);
            case "flatten": return new Color(1f, 0.9f, 0.3f);
            case "smooth": return new Color(0.9f, 0.9f, 0.95f);
        }
        switch ((string)s["paint"])
        {
            case "green": return new Color(0.4f, 1f, 0.35f);
            case "way": return new Color(0.75f, 0.5f, 0.3f);
            case "shingle": return new Color(0.85f, 0.8f, 0.65f);
            case "rock": return new Color(0.6f, 0.6f, 0.65f);
            default: return new Color(0.3f, 0.75f, 0.35f);
        }
    }

    // ---- The Scene view

    void TerrainSceneGUI(SceneView view)
    {
        var ev = Event.current;
        if (ev.rawType == EventType.MouseUp && tfDirty)
            FlushTerrain();
        var file = TF;
        var floorColour = new Color(0.45f, 0.8f, 1f, 0.9f);
        var pickedColour = new Color(1f, 0.85f, 0.35f, 1f);

        foreach (var f in file.Floors.OfType<JObject>())
        {
            string id = (string)f["id"];
            bool on = id == picked;
            bool grown = Grown(f);
            Handles.color = on ? pickedColour : grown ? floorColour : new Color(1f, 0.55f, 0.45f, 0.9f);
            DrawFloor(f, grown, on);
            var c = Centre(f);
            if (!on && Handles.Button(c, Quaternion.Euler(90f, 0f, 0f), HandleUtility.GetHandleSize(c) * 0.06f, HandleUtility.GetHandleSize(c) * 0.08f, Handles.DotHandleCap))
            {
                picked = id;
                brushing = false;
                Repaint();
            }
            if (on || HandleUtility.GetHandleSize(c) < 12f)
                Handles.Label(c + Vector3.up * 0.4f, id + (grown ? "" : " (not grown)"), EditorStyles.miniBoldLabel);
            if (on)
                FloorHandles(f);
        }

        foreach (var s in file.Terrain.OfType<JObject>())
        {
            string id = (string)s["id"];
            bool on = id == picked;
            var c = GroundAt(Centre(s));
            float r = s["r"] != null ? (float)s["r"] : 1f;
            var col = StampColour(s);
            Handles.color = new Color(col.r, col.g, col.b, 0.12f);
            Handles.DrawSolidDisc(c + Vector3.up * 0.05f, Vector3.up, r);
            Handles.color = on ? pickedColour : col;
            Handles.DrawWireDisc(c + Vector3.up * 0.05f, Vector3.up, r, on ? 3f : 1.5f);
            Handles.DrawWireDisc(c + Vector3.up * 0.05f, Vector3.up, r * 0.5f, 1f);
            if (!on && !brushing && Handles.Button(c, Quaternion.Euler(90f, 0f, 0f), HandleUtility.GetHandleSize(c) * 0.06f, HandleUtility.GetHandleSize(c) * 0.08f, Handles.DotHandleCap))
            {
                picked = id;
                Repaint();
            }
            if (on)
                StampHandles(s, c);
        }

        if (brushing)
            Brush(view, ev);
        else if (ev.type == EventType.KeyDown && ev.keyCode == KeyCode.Escape && picked != null)
        {
            picked = null;
            ev.Use();
            Repaint();
        }
    }

    void DrawFloor(JObject f, bool grown, bool on)
    {
        float top = f["top"] != null ? (float)f["top"] : 0.5f;
        float y = top + 0.08f;
        float thick = on ? 3f : 2f;
        string type = (string)f["type"];
        if (type == "circle")
        {
            var c = new Vector3((float)f["e"], y, (float)f["n"]);
            float r = (float)f["r"];
            if (grown)
                Handles.DrawWireDisc(c, Vector3.up, r, thick);
            else
                Handles.DrawDottedLines(Ring(c, r, 48), 4f);
        }
        else if (type == "rect")
        {
            var corners = RectCorners(f, y);
            var loop = new[] { corners[0], corners[1], corners[1], corners[2], corners[2], corners[3], corners[3], corners[0] };
            if (grown)
                Handles.DrawAAPolyLine(thick, corners[0], corners[1], corners[2], corners[3], corners[0]);
            else
                Handles.DrawDottedLines(loop, 4f);
        }
        else
        {
            var points = (JArray)f["points"];
            float w = f["width"] != null ? (float)f["width"] : 3f;
            var line = Enumerable.Range(0, points.Count).Select(i => { var p = PointAt(points, i); return new Vector3(p.x, y, p.y); }).ToArray();
            Handles.DrawAAPolyLine(thick, line);
            // (its width: a ring at each point, the edges along each leg)
            foreach (var p in line)
                Handles.DrawWireDisc(p, Vector3.up, w / 2f);
            for (int i = 0; i + 1 < line.Length; i++)
            {
                var side = Vector3.Cross(Vector3.up, (line[i + 1] - line[i]).normalized) * w / 2f;
                Handles.DrawLine(line[i] + side, line[i + 1] + side);
                Handles.DrawLine(line[i] - side, line[i + 1] - side);
            }
        }
    }

    static Vector3[] Ring(Vector3 c, float r, int n)
    {
        var lines = new Vector3[n * 2];
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.PI * 2f / n, b = (i + 1) * Mathf.PI * 2f / n;
            lines[i * 2] = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
            lines[i * 2 + 1] = c + new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * r;
        }
        return lines;
    }

    // A rectangle's corners: `rot` turns it anticlockwise seen from above (east towards north), as hub_drawn reads it.
    static Vector3[] RectCorners(JObject f, float y)
    {
        var c = new Vector3((float)f["e"], y, (float)f["n"]);
        var turn = Quaternion.Euler(0f, -(f["rot"] != null ? (float)f["rot"] : 0f), 0f);
        float w = (float)f["w"] / 2f, h = (float)f["h"] / 2f;
        return new[] { new Vector3(-w, 0, -h), new Vector3(w, 0, -h), new Vector3(w, 0, h), new Vector3(-w, 0, h) }.Select(v => c + turn * v).ToArray();
    }

    // A handle sliding on the ground's plane; true while it's dragged to somewhere new.
    static bool Slide(ref Vector3 p, float size)
    {
        EditorGUI.BeginChangeCheck();
        var moved = Handles.Slider2D(p, Vector3.up, Vector3.right, Vector3.forward, size, Handles.CircleHandleCap, Vector2.one * 0.5f);
        if (!EditorGUI.EndChangeCheck())
            return false;
        p = new Vector3(moved.x, p.y, moved.z);
        return true;
    }

    void FloorHandles(JObject f)
    {
        string type = (string)f["type"];
        float top = f["top"] != null ? (float)f["top"] : 0.5f;
        if (type == "path")
        {
            var points = (JArray)f["points"];
            for (int i = 0; i < points.Count; i++)
            {
                var p2 = PointAt(points, i);
                var p = new Vector3(p2.x, top + 0.08f, p2.y);
                if (Slide(ref p, HandleUtility.GetHandleSize(p) * 0.12f))
                {
                    BeginEdit();
                    points[i] = new JArray(LevelFile.Num(p.x), LevelFile.Num(p.z));
                }
            }
            return;
        }
        var c = new Vector3((float)f["e"], top + 0.08f, (float)f["n"]);
        float size = HandleUtility.GetHandleSize(c);
        if (Slide(ref c, size * 0.15f))
        {
            BeginEdit();
            f["e"] = LevelFile.Num(c.x);
            f["n"] = LevelFile.Num(c.z);
        }
        if (type == "circle")
        {
            float r = (float)f["r"];
            EditorGUI.BeginChangeCheck();
            var rim = Handles.Slider(c + Vector3.right * r, Vector3.right, size * 0.08f, Handles.DotHandleCap, 0.25f);
            if (EditorGUI.EndChangeCheck())
            {
                BeginEdit();
                f["r"] = LevelFile.Num(Mathf.Max(0.5f, rim.x - c.x));
            }
        }
        else
        {
            float rot = f["rot"] != null ? (float)f["rot"] : 0f;
            var turn = Quaternion.Euler(0f, -rot, 0f);
            float w = (float)f["w"], h = (float)f["h"];
            var corner = c + turn * new Vector3(w / 2f, 0f, h / 2f);
            if (Slide(ref corner, size * 0.08f))
            {
                BeginEdit();
                var local = Quaternion.Inverse(turn) * (corner - c);
                f["w"] = LevelFile.Num(Mathf.Max(0.5f, Mathf.Abs(local.x) * 2f));
                f["h"] = LevelFile.Num(Mathf.Max(0.5f, Mathf.Abs(local.z) * 2f));
            }
            EditorGUI.BeginChangeCheck();
            var turned = Handles.Disc(turn, c, Vector3.up, size * 0.9f, false, 5f);
            if (EditorGUI.EndChangeCheck())
            {
                BeginEdit();
                f["rot"] = LevelFile.Num(Mathf.DeltaAngle(0f, -turned.eulerAngles.y), 1);
            }
        }
    }

    void StampHandles(JObject s, Vector3 c)
    {
        float size = HandleUtility.GetHandleSize(c);
        var p = c + Vector3.up * 0.05f;
        if (Slide(ref p, size * 0.12f))
        {
            BeginEdit();
            s["e"] = LevelFile.Num(p.x);
            s["n"] = LevelFile.Num(p.z);
        }
        float r = (float)s["r"];
        EditorGUI.BeginChangeCheck();
        var rim = Handles.Slider(p + Vector3.right * r, Vector3.right, size * 0.08f, Handles.DotHandleCap, 0.25f);
        if (EditorGUI.EndChangeCheck())
        {
            BeginEdit();
            s["r"] = LevelFile.Num(Mathf.Max(0.3f, rim.x - p.x));
        }
        if ((string)s["kind"] == "flatten")
        {
            float u = s["u"] != null ? (float)s["u"] : 0.5f;
            var at = new Vector3(p.x, u, p.z);
            Handles.DrawDottedLine(p, at, 3f);
            EditorGUI.BeginChangeCheck();
            var lifted = Handles.Slider(at, Vector3.up, size * 0.1f, Handles.CubeHandleCap, 0.1f);
            if (EditorGUI.EndChangeCheck())
            {
                BeginEdit();
                s["u"] = LevelFile.Num(lifted.y);
            }
        }
    }

    void Brush(SceneView view, Event ev)
    {
        HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
        var ray = HandleUtility.GUIPointToWorldRay(ev.mousePosition);
        var hits = Physics.RaycastAll(ray, 2000f, ~0, QueryTriggerInteraction.Ignore).Where(h => IsGround(h.collider)).OrderBy(h => h.distance).ToArray();
        bool onGround = hits.Length > 0;
        Vector3 at;
        if (onGround)
            at = hits[0].point;
        else
        {
            // (out over the water: on the water's plane, for raising ground out of it)
            float t = ray.direction.y < -0.01f ? -ray.origin.y / ray.direction.y : 20f;
            at = ray.origin + ray.direction * t;
        }
        var probe = new JObject { ["kind"] = StampKinds[brushKind], ["paint"] = PaintKinds[brushPaint] };
        var col = StampColour(probe);
        Handles.color = new Color(col.r, col.g, col.b, 0.15f);
        Handles.DrawSolidDisc(at + Vector3.up * 0.05f, Vector3.up, brushRadius);
        Handles.color = col;
        Handles.DrawWireDisc(at + Vector3.up * 0.05f, Vector3.up, brushRadius, 2f);
        Handles.DrawWireDisc(at + Vector3.up * 0.05f, Vector3.up, brushRadius * 0.5f, 1f);
        Handles.Label(at + Vector3.up * 0.6f, $"{StampNames[brushKind]}{(StampKinds[brushKind] == "paint" ? " " + PaintNames[brushPaint] : "")}  r {brushRadius:0.#}", EditorStyles.miniBoldLabel);
        if (ev.type == EventType.KeyDown)
        {
            if (ev.keyCode == KeyCode.Escape) { brushing = false; ev.Use(); }
            else if (ev.keyCode == KeyCode.Minus) { brushRadius = Mathf.Max(0.5f, brushRadius - 0.5f); ev.Use(); }
            else if (ev.keyCode == KeyCode.Equals) { brushRadius = Mathf.Min(20f, brushRadius + 0.5f); ev.Use(); }
            Repaint();
        }
        if (ev.type == EventType.MouseDown && ev.button == 1)
        {
            brushing = false;
            ev.Use();
            Repaint();
        }
        else if (ev.type == EventType.MouseDown && ev.button == 0 && !ev.alt)
        {
            picked = AddStamp(at);
            status = $"Stamped {picked}";
            ev.Use();
            Repaint();
        }
        if (ev.type == EventType.MouseMove || ev.type == EventType.MouseDrag)
            view.Repaint();
    }
}
