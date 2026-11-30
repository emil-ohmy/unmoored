using System.Collections.Generic;
using System.Linq;
using MyGame;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// The level editor, in Unity (the map editor, 2026-11-30: docs/notes/map-editor.md; the user: "I want actual assets to
// place. In that way I can work faster and test directly"). Window > MyGame > Level Editor.
//
// Open a level: its scene (built from its file) is opened. The palette: every set piece and prop (LevelCatalogue), with
// thumbnails; pick one and click in the Scene view to place it on whatever's under the mouse ([ and ] turn it, - and =
// scale it, Esc or right-click stops). Move, rotate, scale, duplicate (Ctrl+D) and delete what's placed with Unity's own
// tools: clicking any piece of a set piece selects the whole of it. The panel below the palette edits the selected
// entry's label and note. Save writes every entry back into the level's file (moved, turned, scaled, added, deleted:
// nothing else in it is touched); Save & Rebuild rebuilds the scene from the file (what's placed comes alive: its
// lights, colliders, behaviour); Save & Play does that and plays from where the Scene view looks. The Terrain mode
// (LevelEditorWindow.Terrain.cs) shapes the ground: the floors, and stamps brushed on, regrown in Blender.
public sealed partial class LevelEditorWindow : EditorWindow
{
    [MenuItem("Window/MyGame/Level Editor")]
    static void Open() => GetWindow<LevelEditorWindow>("Level Editor");

    int levelIndex;
    string search = "";
    Vector2 scroll;
    LevelCatalogue.Item armed;
    float armedYaw, armedScale = 1f;
    GameObject ghost;
    bool wholeEntries = true;
    readonly HashSet<string> folded = new HashSet<string>();
    HashSet<string> idsAtOpen = new HashSet<string>();
    string status = "";

    static string PlaySpotKey => "MyGame.LevelEditor.PlaySpot";

    (string level, string scene, System.Action build) Level => MainSceneBuilder.EditableLevels[levelIndex];

    void OnEnable()
    {
        SceneView.duringSceneGui += OnSceneGUI;
        Selection.selectionChanged += OnSelectionChanged;
        EditorApplication.playModeStateChanged += OnPlayMode;
        RememberIds();
    }

    void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
        Selection.selectionChanged -= OnSelectionChanged;
        EditorApplication.playModeStateChanged -= OnPlayMode;
        Disarm();
        FlushTerrain(false);
    }

    // ---- The entries in the open scene

    IEnumerable<LevelEntry> Entries => FindObjectsByType<LevelEntry>(FindObjectsInactive.Include, FindObjectsSortMode.None)
        .Where(e => e.level == Level.level && e.gameObject.scene.IsValid());

    bool LevelOpen => EditorSceneManager.GetActiveScene().path == Level.scene;

    void RememberIds() => idsAtOpen = new HashSet<string>(LevelOpen ? Entries.Select(e => e.id) : Enumerable.Empty<string>());

    // ---- The window

    void OnGUI()
    {
        var levels = MainSceneBuilder.EditableLevels.Select(l => l.level).ToArray();
        using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
        {
            levelIndex = EditorGUILayout.Popup(levelIndex, levels, EditorStyles.toolbarPopup, GUILayout.Width(110));
            if (GUILayout.Button(LevelOpen ? "Reopen" : "Open", EditorStyles.toolbarButton))
                OpenLevel();
            GUILayout.FlexibleSpace();
            using (new EditorGUI.DisabledScope(!LevelOpen || EditorApplication.isPlayingOrWillChangePlaymode || Growing))
            {
                if (GUILayout.Button(new GUIContent(NeedsRegrow ? "Regrow ●" : "Regrow", "Grow the ground again from the file's floors, stamps and set pieces (Blender, ~10 s), then rebuild"), EditorStyles.toolbarButton))
                    Regrow();
                if (GUILayout.Button("Save", EditorStyles.toolbarButton))
                    Save();
                if (GUILayout.Button("Save & Rebuild", EditorStyles.toolbarButton))
                    SaveAndRebuild(false);
                if (GUILayout.Button("Save & Play", EditorStyles.toolbarButton))
                    SaveAndRebuild(true);
            }
        }
        if (!LevelOpen)
        {
            EditorGUILayout.HelpBox($"Open {Level.level} to edit it (its scene, {System.IO.Path.GetFileNameWithoutExtension(Level.scene)}).", MessageType.Info);
            return;
        }
        if (!string.IsNullOrEmpty(status))
            EditorGUILayout.LabelField(status, EditorStyles.miniLabel);

        var newMode = (Mode)GUILayout.Toolbar((int)mode, new[] { "Place", "Terrain" });
        if (newMode != mode)
        {
            Disarm();
            brushing = false;
            FlushTerrain(false);
            mode = newMode;
            SceneView.RepaintAll();
        }
        if (mode == Mode.Terrain)
        {
            DrawTerrain();
            return;
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            search = EditorGUILayout.TextField(search, EditorStyles.toolbarSearchField);
            wholeEntries = GUILayout.Toggle(wholeEntries, new GUIContent("Whole", "Clicking a piece selects its whole set piece"), EditorStyles.miniButton, GUILayout.Width(52));
            if (GUILayout.Button(new GUIContent("↻", "Remake the catalogue and its thumbnails"), EditorStyles.miniButton, GUILayout.Width(24)))
                LevelCatalogue.Refresh();
        }
        if (armed != null)
            EditorGUILayout.HelpBox($"Placing: {armed.name}. Click in the Scene view. [ ] turn ({armedYaw:0}°), - = scale ({armedScale:0.00}), Esc stops.", MessageType.None);

        scroll = EditorGUILayout.BeginScrollView(scroll);
        DrawPalette();
        EditorGUILayout.EndScrollView();

        DrawSelected();
    }

    void DrawPalette()
    {
        const float cell = 74f;
        int perRow = Mathf.Max(1, (int)((position.width - 24f) / cell));
        var shown = LevelCatalogue.Items.Where(i => string.IsNullOrEmpty(search)
            || i.name.IndexOf(search, System.StringComparison.OrdinalIgnoreCase) >= 0
            || (i.code ?? "").Equals(search, System.StringComparison.OrdinalIgnoreCase)
            || i.group.IndexOf(search, System.StringComparison.OrdinalIgnoreCase) >= 0);
        foreach (var group in shown.GroupBy(i => i.group))
        {
            bool open = !folded.Contains(group.Key) || !string.IsNullOrEmpty(search);
            bool now = EditorGUILayout.Foldout(open, $"{group.Key} ({group.Count()})", true, EditorStyles.foldoutHeader);
            if (string.IsNullOrEmpty(search) && now != open)
            {
                if (now) folded.Remove(group.Key); else folded.Add(group.Key);
            }
            if (!now)
                continue;
            var row = new List<LevelCatalogue.Item>();
            foreach (var item in group)
            {
                row.Add(item);
                if (row.Count == perRow)
                {
                    DrawRow(row, cell);
                    row.Clear();
                }
            }
            if (row.Count > 0)
                DrawRow(row, cell);
        }
    }

    void DrawRow(List<LevelCatalogue.Item> row, float cell)
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            foreach (var item in row)
            {
                var rect = GUILayoutUtility.GetRect(cell, cell + 14f, GUILayout.Width(cell), GUILayout.Height(cell + 14f));
                bool isArmed = armed == item;
                if (isArmed)
                    EditorGUI.DrawRect(rect, new Color(0.95f, 0.65f, 0.25f, 0.55f));
                var pic = new Rect(rect.x + 4f, rect.y + 2f, cell - 8f, cell - 8f);
                var thumb = LevelCatalogue.Thumb(item);
                if (thumb != null)
                    GUI.DrawTexture(pic, thumb, ScaleMode.ScaleToFit);
                else
                {
                    EditorGUI.DrawRect(pic, new Color(0.2f, 0.21f, 0.25f));
                    GUI.Label(pic, item.code ?? "?", new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 15 });
                }
                if (item.kind == "marker" && !MainSceneBuilder.LevelBuilds(Level.level, item.code))
                    GUI.Label(new Rect(pic.x, pic.y, pic.width, 14f), "not built here", new GUIStyle(EditorStyles.miniLabel) { normal = { textColor = new Color(1f, 0.6f, 0.4f) } });
                GUI.Label(new Rect(rect.x, rect.yMax - 16f, cell, 16f), new GUIContent(item.name, item.name), new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.UpperCenter, clipping = TextClipping.Clip });
                if (Event.current.type == EventType.MouseDown && rect.Contains(Event.current.mousePosition))
                {
                    if (isArmed) Disarm(); else Arm(item);
                    Event.current.Use();
                }
            }
        }
    }

    void DrawSelected()
    {
        var entry = Selection.activeGameObject != null ? Selection.activeGameObject.GetComponentInParent<LevelEntry>(true) : null;
        EditorGUILayout.Space(4);
        if (entry == null || entry.level != Level.level)
        {
            EditorGUILayout.LabelField("Nothing of the level's selected.", EditorStyles.miniLabel);
            return;
        }
        var file = LevelFile.Load(Level.level);
        var json = file.Find(entry.id);
        EditorGUILayout.LabelField($"{entry.kind} {entry.code}", entry.id + (json == null ? "  (new: not saved yet)" : ""), EditorStyles.boldLabel);
        var p = entry.transform.position;
        EditorGUILayout.LabelField("Where", $"e {p.x:0.00}  n {p.z:0.00}  u {p.y:0.00}   yaw {entry.transform.eulerAngles.y:0}   scale {entry.transform.localScale.x:0.00}");
        if (json == null)
            return;
        if (entry.kind == "marker")
        {
            string label = (string)json["label"] ?? "";
            string newLabel = EditorGUILayout.TextField("Label", label);
            if (newLabel != label)
            {
                json["label"] = newLabel;
                file.Save();
                status = $"{entry.id}: its label saved (Save & Rebuild to see what it changes)";
            }
        }
        string note = (string)json["note"] ?? "";
        EditorGUILayout.LabelField("Note");
        string newNote = EditorGUILayout.TextArea(note, GUILayout.MinHeight(48));
        if (newNote != note)
        {
            if (string.IsNullOrWhiteSpace(newNote)) json.Remove("note"); else json["note"] = newNote;
            file.Save();
        }
    }

    // ---- Opening, saving, rebuilding

    void OpenLevel()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        // (every entry given its id in the file, where it has none: the editor and the scene know them by it)
        var file = LevelFile.Load(Level.level);
        int given = file.EnsureIds();
        if (given > 0)
        {
            file.Save();
            Level.build();
        }
        else if (!System.IO.File.Exists(Level.scene))
            Level.build();
        else
            EditorSceneManager.OpenScene(Level.scene);
        RememberIds();
        status = $"{Level.level} open: {idsAtOpen.Count} entries";
    }

    // Every entry of the level in the scene written back into its file; new ones added, deleted ones taken out. Returns
    // how many changed.
    int Save()
    {
        FlushTerrain(false);
        var file = LevelFile.Load(Level.level);
        int changed = 0, added = 0, removed = 0;
        var inScene = new HashSet<string>();
        foreach (var entry in Entries)
        {
            inScene.Add(entry.id);
            var json = file.Find(entry.id);
            var t = entry.transform;
            if (json == null)
            {
                json = new JObject { ["id"] = entry.id };
                if (entry.kind == "prop")
                {
                    json["model"] = entry.code;
                    file.Props.Add(json);
                }
                else
                {
                    json["code"] = entry.code;
                    json["label"] = entry.label ?? "";
                    file.Markers.Add(json);
                }
                json["note"] = $"Placed in the Unity level editor ({System.DateTime.Now:yyyy-MM-dd})";
                added++;
            }
            if (Write(json, entry))
                changed++;
        }
        // Deleted: there when the level was opened (or last saved), gone now.
        foreach (string id in idsAtOpen.Where(id => !inScene.Contains(id)).ToList())
        {
            var json = file.Find(id);
            if (json != null)
            {
                json.Remove();
                removed++;
            }
        }
        file.Save();
        idsAtOpen = inScene;
        status = $"Saved {Level.level}: {changed} changed, {added} added, {removed} removed";
        Debug.Log("[LevelEditor] " + status);
        return changed + added + removed;
    }

    // An entry's place, yaw and scale into its JSON; true if anything changed. Its yaw: the one it was built with plus
    // how far it's been turned since (a set piece the builder turns its own way gets one only once it's turned).
    static bool Write(JObject json, LevelEntry entry)
    {
        var t = entry.transform;
        bool changed = false;
        void Set(string key, JToken value)
        {
            if (json[key] == null || !JToken.DeepEquals(json[key], value))
            {
                json[key] = value;
                changed = true;
            }
        }
        double fileE = json["e"] != null ? (double)json["e"] : double.NaN, fileN = json["n"] != null ? (double)json["n"] : double.NaN;
        if (double.IsNaN(fileE) || double.IsNaN(fileN) || System.Math.Abs(fileE - t.position.x) > 0.005 || System.Math.Abs(fileN - t.position.z) > 0.005)
        {
            Set("e", LevelFile.Num(t.position.x));
            Set("n", LevelFile.Num(t.position.z));
        }
        float turn = Mathf.DeltaAngle(entry.turnAtBuild, t.eulerAngles.y);
        bool turned = Mathf.Abs(turn) > 0.5f;
        if (entry.kind == "prop" || !entry.derivedYaw || turned)
        {
            if (float.IsNaN(entry.builtYaw))
            {
                if (turned)
                    Debug.LogWarning($"[LevelEditor] {entry.id} ({entry.code}): its pieces face ways the builder works out; it's moved, not turned");
            }
            else
            {
                float yaw = Mathf.Repeat(entry.builtYaw + turn, 360f);
                Set("yaw", LevelFile.Num(yaw, 1));
                entry.builtYaw = yaw;
                entry.turnAtBuild = t.eulerAngles.y;
                entry.derivedYaw = false;
            }
        }
        if (entry.kind == "prop")
        {
            // (on the ground: its height found when it's built; else kept)
            // (the ground under it: not its own colliders)
            var under = Physics.RaycastAll(t.position + Vector3.up * 0.5f, Vector3.down, 2f).Where(h => !h.collider.transform.IsChildOf(t))
                .OrderBy(h => h.distance).ToArray();
            bool onGround = under.Length > 0 && Mathf.Abs(under[0].point.y - t.position.y) < 0.03f;
            if (onGround)
            {
                if (json["u"] != null) { json.Remove("u"); changed = true; }
            }
            else
                Set("u", LevelFile.Num(t.position.y));
        }
        float s = t.localScale.x / Mathf.Max(0.0001f, entry.unitScale);
        if (Mathf.Abs(s - 1f) > 0.005f)
            Set("scale", LevelFile.Num(s));
        else if (json["scale"] != null)
        {
            json.Remove("scale");
            changed = true;
        }
        return changed;
    }

    void SaveAndRebuild(bool play)
    {
        Disarm();
        Save();
        // (the ground first, if what it's grown from has changed: a floor, a stamp, a set piece moved)
        if (NeedsRegrow && MainSceneBuilder.LevelGrowers.ContainsKey(Level.level))
            Regrow(play);
        else
            Rebuild(play);
    }

    // The scene built again from the file, the Scene view kept where it was; played from there if asked.
    void Rebuild(bool play)
    {
        var view = SceneView.lastActiveSceneView;
        Vector3 pivot = view != null ? view.pivot : Vector3.zero;
        Quaternion rotation = view != null ? view.rotation : Quaternion.identity;
        float size = view != null ? view.size : 10f;
        // (no "save the scene?": it's built from the file, all of which was just saved)
        Level.build();
        if (view != null)
        {
            view.pivot = pivot;
            view.rotation = rotation;
            view.size = size;
        }
        RememberIds();
        status = $"Rebuilt {Level.level} from its file";
        if (play)
        {
            // Played from the ground under where the Scene view looks.
            Vector3 spot = pivot;
            if (Physics.Raycast(new Vector3(pivot.x, 60f, pivot.z), Vector3.down, out var hit, 120f))
                spot = hit.point;
            SessionState.SetVector3(PlaySpotKey, spot);
            SessionState.SetBool(PlaySpotKey + ".set", true);
            EditorApplication.isPlaying = true;
        }
    }

    static void OnPlayMode(PlayModeStateChange change)
    {
        if (change != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(PlaySpotKey + ".set", false))
            return;
        SessionState.SetBool(PlaySpotKey + ".set", false);
        var spot = SessionState.GetVector3(PlaySpotKey, Vector3.zero);
        // (a level that opens with a moment of its own, the Hold's lying in the dark: over at once, you're put here)
        var opening = FindAnyObjectByType<TheOpening>();
        if (opening != null)
            opening.Skip();
        var apprentice = FindAnyObjectByType<Apprentice>();
        if (apprentice != null)
            apprentice.Teleport(spot + Vector3.up * 0.05f);
    }

    // ---- Placing

    void Arm(LevelCatalogue.Item item)
    {
        Disarm();
        armed = item;
        armedYaw = 0f;
        armedScale = 1f;
        if (!string.IsNullOrEmpty(item.model))
        {
            ghost = MainSceneBuilder.LevelEditorModel(item.model, Vector3.down * 500f, 0f);
            if (ghost != null)
            {
                ghost.name = "(placing) " + item.name;
                foreach (var t in ghost.GetComponentsInChildren<Transform>(true))
                    t.gameObject.hideFlags = HideFlags.HideAndDontSave;
                foreach (var c in ghost.GetComponentsInChildren<Collider>(true))
                    c.enabled = false;
            }
        }
        SceneView.RepaintAll();
    }

    void Disarm()
    {
        armed = null;
        if (ghost != null)
            DestroyImmediate(ghost);
        ghost = null;
        SceneView.RepaintAll();
        Repaint();
    }

    void OnSceneGUI(SceneView view)
    {
        if (mode == Mode.Terrain && LevelOpen)
        {
            TerrainSceneGUI(view);
            return;
        }
        if (armed == null || !LevelOpen)
            return;
        var ev = Event.current;
        HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
        var ray = HandleUtility.GUIPointToWorldRay(ev.mousePosition);
        bool hitSomething = Physics.Raycast(ray, out var hit, 2000f, ~0, QueryTriggerInteraction.Ignore);
        Vector3 at = hitSomething ? hit.point : ray.origin + ray.direction * 20f;
        if (ghost != null)
        {
            ghost.transform.position = at;
            ghost.transform.rotation = Quaternion.Euler(0f, armedYaw, 0f) * PrefabRotation(armed.model);
            ghost.transform.localScale = Vector3.one * armedScale;
        }
        Handles.color = new Color(1f, 0.7f, 0.3f, 0.9f);
        Handles.DrawWireDisc(at, Vector3.up, 0.6f * armedScale);
        Handles.DrawLine(at, at + Quaternion.Euler(0f, armedYaw, 0f) * Vector3.forward * 0.9f * armedScale);
        if (ev.type == EventType.KeyDown)
        {
            if (ev.keyCode == KeyCode.Escape) { Disarm(); ev.Use(); }
            else if (ev.keyCode == KeyCode.LeftBracket) { armedYaw = Mathf.Repeat(armedYaw - 15f, 360f); ev.Use(); }
            else if (ev.keyCode == KeyCode.RightBracket) { armedYaw = Mathf.Repeat(armedYaw + 15f, 360f); ev.Use(); }
            else if (ev.keyCode == KeyCode.Minus) { armedScale = Mathf.Max(0.1f, armedScale - 0.1f); ev.Use(); }
            else if (ev.keyCode == KeyCode.Equals) { armedScale += 0.1f; ev.Use(); }
            Repaint();
        }
        if (ev.type == EventType.MouseDown && ev.button == 1)
        {
            Disarm();
            ev.Use();
            return;
        }
        if (ev.type == EventType.MouseDown && ev.button == 0 && !ev.alt && hitSomething)
        {
            PlaceArmed(at);
            ev.Use();
        }
        if (ev.type == EventType.MouseMove || ev.type == EventType.MouseDrag)
            view.Repaint();
    }

    static Quaternion PrefabRotation(string model)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Models/" + model + ".fbx");
        return prefab != null ? prefab.transform.localRotation : Quaternion.identity;
    }

    // The armed thing put down as an entry: a prop as itself; a set piece as its model (what it'll be once rebuilt: its
    // behaviour, light and colliders come then). Under the level's root, undoable; saved with Save.
    void PlaceArmed(Vector3 at)
    {
        var file = LevelFile.Load(Level.level);
        var taken = new HashSet<string>(Entries.Select(e => e.id));
        string stem = armed.kind == "prop" ? "prop" : armed.code.ToLowerInvariant();
        int k = 1;
        string id;
        do id = $"{stem}-{k++}"; while (taken.Contains(id) || file.Find(id) != null);

        var go = new GameObject(armed.kind == "prop" ? $"Prop · {armed.name}" : $"{armed.code} · {armed.name}");
        go.transform.position = at;
        var root = Entries.Select(e => e.transform.parent).FirstOrDefault(p => p != null);
        if (root != null)
            go.transform.SetParent(root, true);
        var entry = go.AddComponent<LevelEntry>();
        entry.level = Level.level;
        entry.id = id;
        entry.kind = armed.kind;
        entry.code = armed.kind == "prop" ? armed.model : armed.code;
        entry.label = armed.label;
        entry.builtYaw = armedYaw;
        entry.turnAtBuild = 0f;
        entry.derivedYaw = false;
        if (!string.IsNullOrEmpty(armed.model))
        {
            var model = MainSceneBuilder.LevelEditorModel(armed.model, at, armedYaw);
            if (model != null)
                model.transform.SetParent(go.transform, true);
        }
        go.transform.localScale = Vector3.one * armedScale;
        Undo.RegisterCreatedObjectUndo(go, "Place " + armed.name);
        EditorSceneManager.MarkSceneDirty(go.scene);
        status = $"Placed {armed.name} ({id}): Save to keep it, Save & Rebuild to bring it alive";
        Repaint();
    }

    // Clicking any piece of a set piece selects the whole of it (its LevelEntry), so it moves as one.
    void OnSelectionChanged()
    {
        Repaint();
        if (!wholeEntries || !LevelOpen || armed != null)
            return;
        var objects = Selection.gameObjects;
        var whole = objects.Select(o => o.GetComponentInParent<LevelEntry>(true)).ToArray();
        if (whole.Any(w => w == null) || objects.All(o => o.GetComponent<LevelEntry>() != null))
            return;
        Selection.objects = whole.Select(w => (Object)w.gameObject).Distinct().ToArray();
    }
}
