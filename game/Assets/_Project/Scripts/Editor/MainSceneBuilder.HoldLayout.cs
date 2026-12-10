using System.Collections.Generic;
using System.IO;
using System.Linq;
using MyGame;
using UnityEditor;
using UnityEngine;

// The Hold, the level (the game's first), as the user laid it out in the level editor (Levels/the_hold_spiral.json:
// tools/level-editor.sh; CLAUDE.md): one winding way spiralling in to the Boss's chamber at its middle, a side way to a
// grotto (a Warm Stone, and the door of eyes: shut, for later), a Mooring post on the way and a shortcut back to it from
// the antechamber, the tutorial's messages on the floor. hold_drawn.py grows hold.py's living cave round its floors (the
// walls leaning, folding, breathing, the kept pressing out of them; the Boss's wall, the tunnel out behind its face, a
// door's wall built and flat) and says where it put the set pieces (Levels/the_hold_spiral.spots.json): the eyes in their
// sockets' holes, the faces and hands pressing out, the wall each of the Kept tears out of, the Boss's wall, the way out,
// the door's wall, the way across each gate. The rest stands where its marker is.
public static partial class MainSceneBuilder
{
    const string HoldLayoutLabPath = "Assets/_Project/Scenes/Lab_HoldLayout.unity";
    const string HoldLayoutData = "Assets/_Project/Levels/the_hold_spiral.json";

    // The level (format "level/2", metres: e east, n north; its floors are the cave builder's, not read here).
    [System.Serializable] sealed class LevelMarker { public string id, code, label, note; public float e, n; }

    const string HoldLevelName = "the_hold_spiral"; // (LevelEntry.level: Levels/the_hold_spiral.json)
    // The codes this builder makes itself (the editor's palette marks the rest that the generic pieces don't make).
    static readonly HashSet<string> HoldOwnCodes = new HashSet<string>
        { "EYE", "FACE", "HAND", "KP", "MRN", "MP", "WS", "OB", "MSG", "VOICE", "HOLD", "AG", "SG", "SIGN", "IW", "EYED", "DRIP", "START" };
    // Of those, the ones hold_drawn.py works its pieces out from (set into a wall, torn out of one, across the way...),
    // or built over the whole level: in the editor, a handle at the marker's place (moved, they follow on Regrow).
    static readonly HashSet<string> HoldGrownCodes = new HashSet<string>
        { "EYE", "FACE", "HAND", "KP", "HOLD", "AG", "SG", "IW", "EYED", "DRIP", "START" };
    [System.Serializable] sealed class LevelData { public string format, name; public float scale = 1f; public LevelMarker[] markers; }
    // Where hold_drawn.py put the set pieces in its cave (its metres: the scene's; e, n, u).
    [System.Serializable] sealed class LevelSpot { public string what; public float[] at, normal; }
    [System.Serializable] sealed class LevelRelief { public float[] at, normal; public float size; }
    [System.Serializable] sealed class LevelFenceSpot { public float[] at, inward; public float yaw; }
    [System.Serializable] sealed class LevelKept { public float[] spot, foot, @out; }
    [System.Serializable] sealed class LevelDoor { public float[] foot, @out; }
    [System.Serializable] sealed class LevelGate { public string code; public float[] spot, a, b; }
    [System.Serializable] sealed class LevelBoss { public float[] wall, chamber, way_out; }
    // The floor's small things (hold_floor.py's pieces): lichen, moss, fungus, puddles, what the kept dropped.
    [System.Serializable] sealed class LevelDetail { public string what; public float[] at; public float yaw, scale; }
    [System.Serializable] sealed class LevelSpots
    {
        public LevelSpot[] eyes, presences; public LevelKept[] kept; public LevelDoor[] doors; public LevelGate[] gates;
        public LevelBoss boss; public float[] gleams, extent; public LevelDetail[] details; public LevelRelief[] reliefs, tar; public LevelFenceSpot[] fence;
    }

    // The door of eyes: its eyes' places on its leaves (x across from the middle, u up) and their scale over the Hold's
    // eye parts (hold_pieces.py's EYE_DOOR_EYES).
    static readonly (float x, float u, float scale)[] EyeDoorEyes =
        { (0f, 2.6f, 3.0f), (-1.2f, 4.25f, 1.8f), (1.25f, 4.3f, 1.7f), (-1.35f, 1.0f, 1.6f), (1.4f, 0.95f, 1.75f) };

    // The Hold's generated pieces (hold_gen.py: the signposts, the faces in the walls, the door of eyes; the user,
    // 2026-12-04: "The signs should be made using trellis, also the faces in the walls. The giant door can be made using
    // trellis as well"). False: the code-built ones back (signpost.py, hold.py's faces, hold_pieces' eye_door).
    const bool HoldGenerated = true;
    // The masks in the walls (the generated faces: the FACE markers' and the cave's reliefs): off since 2026-12-10 (the
    // user: "We should probably remove the masks from the walls and make the eyes more cosmic instead. The masks can be
    // used elsewhere"). The hands stay.
    const bool HoldMasks = false;
    // The hands pressing out of the walls: off too (the user, 2026-12-10: "the weird stuff on the walls can be removed,
    // so we only keep the eyes"; hold_drawn.py's CARVED_HANDS).
    const bool HoldHands = false;
    // The masks on poles beside the fence instead (the user, 2026-12-10: "The faces we crafted, can we use them as some
    // sort of decoration, perhaps attach them to a pole here and there around the fances?"): one every this many sections.
    const int MaskPoleEvery = 6;
    // The walls a window onto the sky below, the eyes cosmic (2026-12-10, the user: "the walls being stars, or
    // space-like in nature"; "As above, so below"). False: the walls as round four left them (ShadeHoldWalls).
    const bool HoldSpace = true;
    // The tar runs hung on the walls (hold_gen.py's tar): off with the painted walls (2026-12-04).
    const bool HoldTar = false;

    // The generated door's eyes: over the six painted in its leaves (measured on it: x across, u up), each sunk to the
    // leaf's face where a ray finds it.
    static readonly (float x, float u, float scale)[] EyeDoorEyesGen =
        { (-0.84f, 4.27f, 1.5f), (0.84f, 4.27f, 1.5f), (-0.84f, 2.99f, 1.5f), (0.84f, 2.99f, 1.5f), (-0.84f, 1.51f, 1.5f), (0.84f, 1.51f, 1.5f) };

    [MenuItem("Assets/MyGame/Build Lab (The Hold, the level)")]
    static void BuildHoldLayoutLabFromMenu()
    {
        if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        BuildHoldLayoutLab();
    }

    public static void BuildHoldLayoutLabFromCommandLine() => BuildHoldLayoutLab();

    static void BuildHoldLayoutLab()
    {
        var data = JsonUtility.FromJson<LevelData>(File.ReadAllText(HoldLayoutData));
        var spots = JsonUtility.FromJson<LevelSpots>(File.ReadAllText(HoldLayoutData.Replace(".json", ".spots.json")));
        var scene = BeginScene(new Vector3(0f, -60f, 0f), HoldNight); // (no water to be seen: the dark outside the walls)
        var root = new GameObject("The Hold").transform;
        float scale = data.scale > 0f ? data.scale : 1f;
        const float Floor = 0.5f;
        Vector3 At(LevelMarker m) => new Vector3(m.e * scale, Floor, m.n * scale);
        Vector3 V(float[] a) => new Vector3(a[0], a[2], a[1]);          // (e, n, u: the scene's x, z, y)
        Vector3 Flat(float[] a) => new Vector3(a[0], Floor, a[1]);     // (e, n on the floor)
        IEnumerable<LevelMarker> Markers(string code) => data.markers.Where(m => m.code == code);
        // (the map editor's, 2026-11-30: each marker's id and yaw from the file; ids given where it has none, in memory:
        // the editor's Open writes them)
        var file = LevelFile.Load(HoldLevelName);
        if (file.EnsureIds() > 0)
            Debug.LogWarning("[MainSceneBuilder] the Hold's level file has markers without ids: open it in the Level Editor to give them theirs");
        var fileMarks = file.Markers.OfType<Newtonsoft.Json.Linq.JObject>().ToArray();
        for (int i = 0; i < data.markers.Length && i < fileMarks.Length; i++)
            data.markers[i].id = (string)fileMarks[i]["id"];
        var yaws = fileMarks.Where(j => j["yaw"] != null).ToDictionary(j => (string)j["id"], j => (float)j["yaw"]);
        float Yaw(LevelMarker m, float derived) => m.id != null && yaws.TryGetValue(m.id, out var y) ? y : derived;
        Transform Entry(LevelMarker m, float yaw) =>
            LevelEntryAt(root, HoldLevelName, m.id, m.code, m.label, At(m), yaw, m.id == null || !yaws.ContainsKey(m.id));

        // The cave, grown round the level's floors (hold_drawn.py): its living walls breathe.
        var cave = Place("Environment/hold_drawn", Vector3.zero, 0f);
        PrefabUtility.UnpackPrefabInstance(cave, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); // (its seal is taken out of it)
        cave.transform.SetParent(root, true);
        // (the walls their plain colour: painted, "they are suddenly too detailed compared to the floor", the user,
        // 2026-12-04; PaintHoldWalls kept for another try. Then, 2026-12-10: told from the floor by value and edge)
        ShadeHoldWalls(cave);
        var living = new GameObject("The Living Walls").AddComponent<LivingWalls>();
        living.transform.SetParent(root, true);
        living.inSound = Clips("hold_breath_in");
        living.outSound = Clips("hold_breath_out");

        // Eyes in their sockets' holes, faces and hands pressing out, where the cave put them.
        foreach (var eye in spots.eyes)
            WallEyeAt(root, V(eye.at), V(eye.normal));
        int kind = 0;
        foreach (var p in spots.presences.Where(p => p.what == "face" ? HoldMasks : HoldHands))
            PresenceAt(root, V(p.at), V(p.normal), p.what == "face" ? (HoldGenerated ? "gen_" : "") + new[] { "face_1", "face_2", "face_3" }[kind++ % 3] : new[] { "hand_1", "hand_2" }[kind++ % 2]);
        // A low fence of pale stone along the floors' edges (hold_drawn.py's fence): the island's rail over the stars.
        if (spots.fence != null && HoldPieceMade("hold_gen_fence"))
        {
            var rail = new GameObject("The Fence (pale stone)").transform;
            rail.SetParent(root, true);
            int k = 0;
            foreach (var f in spots.fence)
            {
                var at = new Vector3(f.at[0], f.at[2], f.at[1]);
                FenceAt(rail, at, f.yaw);
                // (not on the edges between the camera and the floor: there a mask would only show its back)
                if (MaskPoleEvery > 0 && k % MaskPoleEvery == 3 && f.inward != null && f.inward.Length == 2 && f.inward[1] < 0.35f)
                    MaskPoleAt(rail, at, new Vector3(f.inward[0], 0f, f.inward[1]), k / MaskPoleEvery);
                k++;
            }
        }
        // Tar running down the walls, where the cave says (hold_drawn.py's TAR_APART: spots' "tar").
        if (HoldTar && spots.tar != null && HoldPieceMade("hold_gen_tar"))
        {
            var tar = new GameObject("Tar (running down the walls)").transform;
            tar.SetParent(root, true);
            foreach (var r in spots.tar)
                TarRunAt(tar, V(r.at), V(r.normal), r.size);
        }
        // The kept's faces all along the walls, where the cave once carved them (hold_drawn.py's GEN_FACES: their places
        // in spots' "reliefs"): the generated faces, still, sunk in the stone. (the user, 2026-12-04: "all the faces doesnt
        // seem replaced?")
        if (HoldMasks && spots.reliefs != null)
        {
            var faces = new GameObject("The Kept's Faces (in the walls)").transform;
            faces.SetParent(root, true);
            int f = 0;
            foreach (var r in spots.reliefs)
                ReliefFaceAt(faces, V(r.at), V(r.normal), r.size, f++);
        }

        // The Kept: each torn out of the wall nearest its marker as you pass it; those close together come out together.
        var group = new int[spots.kept.Length];
        int groups = 0;
        for (int i = 0; i < spots.kept.Length; i++)
        {
            if (group[i] != 0)
                continue;
            group[i] = ++groups;
            for (int j = i + 1; j < spots.kept.Length; j++)
                if (group[j] == 0 && new Vector2(spots.kept[i].spot[0] - spots.kept[j].spot[0], spots.kept[i].spot[1] - spots.kept[j].spot[1]).magnitude < 7f)
                    group[j] = group[i];
        }
        for (int i = 0; i < spots.kept.Length; i++)
        {
            var k = spots.kept[i];
            var foot = new Vector3(k.foot[0], k.foot[2], k.foot[1]);
            var outward = new Vector3(k.@out[0], 0f, k.@out[1]).normalized;
            var one = Kept("The Kept", foot + outward * 1.1f, foot + outward * 0.2f, group[i]);
            one.transform.SetParent(root, true);
            one.wakeWithin = Mathf.Max(one.wakeWithin, new Vector2(k.foot[0] - k.spot[0], k.foot[1] - k.spot[1]).magnitude + 3f);
        }

        // The Mourner, where the level has it, turned toward the way you'll come (the nearest of the voice's places: the
        // hidden way's).
        foreach (var m in Markers("MRN"))
        {
            Vector3 at = At(m);
            var toward = Markers("VOICE").OrderBy(v => Vector3.Distance(At(v), at)).FirstOrDefault();
            Vector3 face = toward != null ? At(toward) - at : Vector3.back;
            float yaw = Yaw(m, Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg);
            Mourner("The Mourner", at, yaw).transform.SetParent(Entry(m, yaw), true);
        }

        // Mooring posts (Rest, and its lantern is lit); the finds.
        foreach (var m in Markers("MP"))
            (HoldPieceMade("hold_gen_piles") ? HoldTorchPostAt(At(m), Yaw(m, 180f), "hold_gen_piles")
             : HoldPieceMade("hold_gen_torch") ? HoldTorchPostAt(At(m), Yaw(m, 180f)) : MooringPostAt(At(m), Yaw(m, 180f)))
                .transform.SetParent(Entry(m, Yaw(m, 180f)), true);
        foreach (var m in Markers("WS"))
            UpgradePieceAt(UpgradePiece.Kind.WarmStone, At(m), Yaw(m, 0f)).transform.SetParent(Entry(m, Yaw(m, 0f)), true);
        foreach (var m in Markers("OB"))
        {
            var cache = Place("Environment/obol_cache", At(m), Yaw(m, 30f));
            cache.name = "Obol Cache";
            cache.transform.SetParent(Entry(m, Yaw(m, 30f)), true);
            cache.AddComponent<ObolCache>();
            var glow = cache.AddComponent<PickupGlow>();
            glow.tier = PickupGlow.Tier.Item;
            glow.colour = LanternLight;
            glow.height = 0.7f;
        }

        // The tutorial's messages on the floor: the genre's template, then the dry line ("Try dodging / {dodge} to...").
        foreach (var m in Markers("MSG"))
        {
            string label = m.label ?? "";
            int cut = label.IndexOf(" / ", System.StringComparison.Ordinal);
            FloorMessageAt(Entry(m, float.NaN), At(m), cut < 0 ? label : label.Substring(0, cut), cut < 0 ? "" : label.Substring(cut + 3));
        }
        // The tutorial, in the voice in the dark (VoiceLine): its line, then the dry line with the controls ("line / hint").
        var whispers = Clips("hold_whisper");
        int spoken = 0;
        foreach (var m in Markers("VOICE"))
        {
            string label = m.label ?? "";
            int cut = label.IndexOf(" / ", System.StringComparison.Ordinal);
            var voice = new GameObject("Voice: " + label.Split('/')[0].Trim()).AddComponent<VoiceLine>();
            voice.transform.SetParent(Entry(m, float.NaN), true);
            voice.transform.position = At(m);
            voice.line = cut < 0 ? label : label.Substring(0, cut);
            voice.hint = cut < 0 ? "" : label.Substring(cut + 3);
            voice.voice = whispers.Length > 0 ? whispers[spoken++ % whispers.Length] : null;
        }

        // The Boss, the First of the Kept (since 2026-11-23: the Hold, That Would Not Let Go, shelved), standing against its
        // chamber's north wall before the way out (hiding its tunnel); the arena sealed behind you while it fights; the way
        // out behind it, blocked till it falls.
        FirstKept boss = null;
        if (spots.boss != null && spots.boss.wall != null && spots.boss.wall.Length == 3)
        {
            Vector3 wall = new Vector3(spots.boss.wall[0], Floor, spots.boss.wall[1]);
            // The way out: blocked (an unseen wall at the tunnel's mouth) till it falls.
            var block = new GameObject("The Way Out (blocked)").AddComponent<BoxCollider>();
            block.transform.SetParent(root, true);
            block.transform.position = wall + new Vector3(0f, 1.5f, 0.6f);
            block.size = new Vector3(2.8f, 3f, 1f);
            boss = FirstKeptBoss("The First of the Kept", wall + Vector3.back * FirstKeptOffWall, 180f, block); // (facing the way in)
            boss.transform.SetParent(root, true);
            // Its arena: the whole chamber (the fight's on from a step past the seal).
            Vector3 chamber = new Vector3(spots.boss.chamber[0], Floor, spots.boss.chamber[1]);
            boss.arenaCentre = chamber;
            boss.arenaRadius = spots.boss.chamber[2] - 0.75f;
            boss.aggroRadius = 8f;          // (not through the rock from the way round its chamber)
            boss.noticeCloseRadius = 4f;
            Vector3 arena = boss.arenaCentre;
            PointLight(root, arena + new Vector3(0f, 5f, -2f), 22f, 5f, Hex("#66708a")).shadows = LightShadows.None; // (its chamber, 21 m across)
            PointLight(root, wall + new Vector3(0f, 2.5f, -5f), 14f, 6f, Hex("#7d88a3")).shadows = LightShadows.None;
            // The way out: through its mouth once it's let go, up the tunnel to the cleft, the grey day falling into it.
            Vector3 opening = V(spots.boss.way_out);
            var day = PointLight(root, opening + new Vector3(0f, 3f, 0f), 9f, 4f, HoldDaylight);
            day.shadows = LightShadows.Soft;
            LightShaft(root, opening, 4f, 1.0f, brightness: 3f);
            var wind = new GameObject("The Day Outside (the way out)", typeof(AudioSource)).GetComponent<AudioSource>();
            wind.transform.SetParent(root, true);
            wind.transform.position = opening + Vector3.up * 1.5f;
            wind.clip = Clips("hold_hatch") is var hatch && hatch.Length > 0 ? hatch[0] : null;
            wind.loop = true;
            wind.playOnAwake = true;
            wind.spatialBlend = 1f;
            wind.rolloffMode = AudioRolloffMode.Linear;
            wind.minDistance = 3f;
            wind.maxDistance = 18f;
            wind.volume = 0.4f;
            wind.dopplerLevel = 0f;
            // Into its mouth (open once it's let go: the way out's unseen wall stands before this) and you're
            // swallowed: walked on into the dark, the next scene loading, the Hub (you come up into the Ferryman's hut).
            var exit = new GameObject("Into Its Mouth (to the Hub)").AddComponent<SceneExit>();
            exit.transform.SetParent(root, true);
            exit.transform.position = wall + new Vector3(0f, 1.5f, 2.2f);
            exit.size = new Vector3(3f, 3f, 1.2f);
            exit.walkOn = Vector3.forward;
            exit.scene = "Lab_HubLayout";
        }
        foreach (var g in spots.gates)
        {
            Vector3 a = Flat(g.a), b = Flat(g.b), mid = (a + b) / 2f, across = b - a;
            float width = across.magnitude;
            Vector3 dir = across / width, through = Vector3.Cross(dir, Vector3.up); // (along the way)
            Vector3 towardsBoss = boss != null ? boss.arenaCentre - mid : Vector3.forward;
            if (Vector3.Dot(through, towardsBoss) < 0f)
                through = -through;
            if (g.code == "AG" && boss != null)
                HoldSealAt(root, cave.transform, mid, through, width, boss);
            else if (g.code == "SG")
                HoldShortcutAt(root, mid, dir, through, width);
        }

        // Signposts (read, as a message on the floor: "title / line").
        foreach (var m in Markers("SIGN"))
        {
            string label = m.label ?? "";
            int cut = label.IndexOf(" / ", System.StringComparison.Ordinal);
            SignpostAt(Entry(m, float.NaN), At(m), cut < 0 ? label : label.Substring(0, cut), cut < 0 ? "" : label.Substring(cut + 3));
        }
        // The illusory walls (the homage to the Souls games): hold_drawn.py's IllusoryWall0.. in the markers' order, each
        // struck to fade away (IllusoryWall), its collider what holds the way till then.
        int walls = 0;
        foreach (var m in Markers("IW"))
        {
            var stone = cave.transform.Find($"IllusoryWall{walls++}");
            if (stone == null)
            {
                Debug.LogWarning($"[MainSceneBuilder] no IllusoryWall{walls - 1} in the cave: run tools/build-models.sh hold_drawn");
                continue;
            }
            var wall = new GameObject("Illusory Wall").AddComponent<IllusoryWall>();
            wall.transform.SetParent(root, true);
            wall.transform.position = At(m);
            wall.stone = stone.GetComponentsInChildren<Renderer>();
            wall.blocking = stone.GetComponentInChildren<Collider>();
            wall.fadeSound = Clips("hold_breath_out");
        }

        // The door of eyes, in its built wall.
        foreach (var d in spots.doors)
            EyeDoorAt(root, V(d.foot), new Vector3(d.@out[0], 0f, d.@out[1]).normalized);

        // ---- The map editor's (2026-11-30): handles for what the cave works out from its markers; anything else placed
        // (a creature, a find, a provision: the generic pieces), built where it is; the props.
        foreach (var m in data.markers.Where(m => HoldGrownCodes.Contains(m.code)))
            LevelHandleAt(root, HoldLevelName, m.id, m.code, m.label, At(m));
        foreach (var m in data.markers.Where(m => !HoldOwnCodes.Contains(m.code) && GenericPieces.ContainsKey(m.code)))
        {
            float yaw = Yaw(m, 180f);
            GenericPieces[m.code]($"{m.code} ({(string.IsNullOrEmpty(m.label) ? m.id : m.label)})", At(m), yaw, m.label).transform.SetParent(Entry(m, yaw), true);
        }
        PlaceLevelProps(HoldLevelName, root);

        // The floor's small things, where the cave put them: walked through (no colliders), not in the Soured's ways.
        HoldFloorDetails(root, spots.details);

        // Drips all through it, the rock settling far off, ash in the dark.
        float minE = spots.extent[0], maxE = spots.extent[1], minN = spots.extent[2], maxN = spots.extent[3];
        Vector3 middle = new Vector3((minE + maxE) / 2f, Floor, (minN + maxN) / 2f);
        var drips = new GameObject("Drips").AddComponent<Drips>();
        drips.transform.SetParent(root, true);
        drips.transform.position = middle;
        drips.size = new Vector3(maxE - minE, 0f, maxN - minN);
        drips.everySecond = 0.5f;
        drips.from = 6f;
        drips.dripSound = Clips("hold_drip");
        HoldAsh(root, middle + Vector3.up * 8.5f, new Vector3(maxE - minE, 1f, maxN - minN));
        var groans = new GameObject("The Rock Settling").AddComponent<AmbientOneShots>();
        groans.transform.SetParent(root, true);
        groans.transform.position = middle + Vector3.up * 6f;
        groans.clips = Clips("hold_creak");
        groans.every = new Vector2(12f, 26f);
        groans.spread = 30f;
        groans.volume = 0.5f;

        // A cold gleam here and there along the way (the walls' shapes, no more): every 12 m or so.
        for (int i = 0; i + 1 < spots.gleams.Length; i += 2)
            PointLight(root, new Vector3(spots.gleams[i], 3.6f, spots.gleams[i + 1]), 11f, 14f, Hex("#7d879e")).shadows = LightShadows.None;

        // Where you begin; the lab's post beside it.
        var startMarker = Markers("START").FirstOrDefault() ?? new LevelMarker();
        var start = new GameObject("Start Point").transform;
        start.position = At(startMarker);
        var entrance = new GameObject("Area Entrance").AddComponent<AreaEntrance>();
        entrance.transform.position = start.position + Vector3.up;
        entrance.areaName = "The Hold";
        var tester = HoldPieceMade("hold_gen_piles") ? HoldTesterTorchAt(start.position + new Vector3(1.8f, 0f, 0.8f), 200f, "hold_gen_piles")
            : HoldPieceMade("hold_gen_torch") ? HoldTesterTorchAt(start.position + new Vector3(1.8f, 0f, 0.8f), 200f)
            : TesterPostAt(start.position + new Vector3(1.8f, 0f, 0.8f), 200f);
        tester.spawner = LabTemplates();
        var apprentice = Apprentice(start.position);
        var bow = apprentice.GetComponent<BowLantern>();
        bow.minRange = 7.5f;
        bow.minIntensity = 3f;
        apprentice.GetComponent<Equipment>().startingCharms = new[] { Charm.TestersKnot.Id };
        TheOpeningAt(root, apprentice);
        var readout = new GameObject("Lab Readout").AddComponent<LabReadout>();
        readout.font = AssetDatabase.LoadAssetAtPath<Font>(Fonts + "IMFellEnglish-Regular.ttf");
        tester.readout = readout;
        Debug.Log($"[MainSceneBuilder] The Hold, the level ({data.name}): {data.markers.Length} markers, {spots.kept.Length} Kept in {groups} groups, " +
                  $"{spots.eyes.Length} eyes, {spots.presences.Length} presences, {spots.gates.Length} gates, {spots.doors.Length} doors");

        if (HoldSpace)
            CosmicEyes(root);
        FinishScene(scene, HoldLayoutLabPath, start, apprentice, "music_hold");
    }

    // The game's opening (TheOpening): you lie at the start in the dark, the lantern standing on the floor before you on
    // the side you reach with, its ring where the hand closes on it (apprentice.py's WAKE_LANTERN: 0.74 m ahead, 0.37 m
    // to the left, where the hip lantern hangs, 0.31 m up), at the hip lantern's size (it's that lantern: carried in the
    // hand, it's hung there); its light kindling out of nothing; a whisper with the words.
    const float WakeAhead = 0.74f, WakeAside = 0.37f, WakeRing = 0.31f, BowLanternSize = 1.4f;
    static void TheOpeningAt(Transform parent, Apprentice apprentice)
    {
        var t = apprentice.transform;
        var hip = t.GetComponentsInChildren<Transform>(true).FirstOrDefault(b => b.name == "Lantern");
        float side = hip != null && Vector3.Dot(hip.position - t.position, t.right) > 0f ? 1f : -1f; // (the hip lantern's side, whichever way the axes went)
        Vector3 at = t.position + t.forward * WakeAhead + t.right * side * WakeAside;
        // (bow_lantern hangs from its origin, its ring; made 1.4 times the hip's, so scaled back to it: stood on the
        //  floor, the ring is 0.31 m up)
        GameObject lantern;
        if (LanternMade)
        {
            // (the generated lantern, as it hangs at the hip: stood on its foot, its glass where the bow lantern's was)
            var model = GeneratedLantern(at + Vector3.up * (WakeRing - 0.2f), Quaternion.Euler(0f, 25f, 0f));
            var foot = model.GetComponentInChildren<Renderer>().bounds.min.y;
            model.transform.position += Vector3.up * (at.y - foot);
            // (held by its ring, as the hand takes it and the hip hangs it: the holder is the ring, the model under it)
            var top = model.GetComponentInChildren<Renderer>().bounds;
            lantern = new GameObject("The Lantern");
            lantern.transform.SetPositionAndRotation(new Vector3(top.center.x, top.max.y - 0.02f, top.center.z), model.transform.rotation);
            model.transform.SetParent(lantern.transform, true);
        }
        else
        {
            lantern = Place("Environment/bow_lantern", at + Vector3.up * WakeRing, 25f);
            lantern.transform.localScale /= BowLanternSize;
        }
        lantern.name = "The Lantern (on the floor)";
        lantern.transform.SetParent(parent, true);
        foreach (var c in lantern.GetComponentsInChildren<Collider>())
            Object.DestroyImmediate(c);
        lantern.AddComponent<NavMeshIgnore>();
        var light = PointLight(lantern.transform, at + Vector3.up * (WakeRing - 0.2f), 4.5f, 0f, Hex("#cfe6ff"));
        light.name = "Its Light";
        light.shadows = LightShadows.Soft; // (the Apprentice's shadow thrown long across the floor)
        var opening = new GameObject("The Opening").AddComponent<TheOpening>();
        opening.transform.SetParent(parent, true);
        opening.apprentice = apprentice;
        opening.floorLantern = lantern;
        opening.floorLight = light;
        opening.foreArm = t.GetComponentsInChildren<Transform>(true).FirstOrDefault(b => b.name == "ForeL"); // (the hand that carries it)
        var whisper = Clips("hold_whisper");
        opening.voice = whisper.Length > 0 ? whisper[0] : null;
    }

    // A kept soul's face in the wall (hold_gen.py's), still: sunk in the stone where the cave once carved one, turned up a
    // little to the camera, `size` (m) tall.
    static void ReliefFaceAt(Transform parent, Vector3 at, Vector3 normal, float size, int k)
    {
        normal = (new Vector3(normal.x, 0f, normal.z).normalized * Mathf.Cos(20f * Mathf.Deg2Rad) + Vector3.up * Mathf.Sin(20f * Mathf.Deg2Rad)).normalized;
        string variant = "gen_face_" + (1 + k % 3);
        var body = Place("Environment/hold_" + variant, at + normal * 0.03f, 0f);
        PaintGenerated(body, "hold_" + variant);
        body.name = "A Face in the Wall";
        body.transform.rotation = Quaternion.LookRotation(-normal, Vector3.up) * Quaternion.Euler(0f, 0f, ((k * 37) % 23) - 11f);
        body.transform.localScale *= Mathf.Clamp(size / 0.87f, 0.9f, 2.0f);
        body.transform.SetParent(parent, true);
        foreach (var c in body.GetComponentsInChildren<Collider>())
            Object.DestroyImmediate(c);
        body.AddComponent<NavMeshIgnore>();
        Static(body);
    }

    // Lichen, moss and fungus along the walls' feet, black puddles, what the kept dropped (hold_floor.py): flat things
    // underfoot, so no colliders and no shadows; the glowing fungus each a faint cold light to read the floor by. And
    // (2026-12-04, the user: "This place needs identity!") pools of black water you wade through (HoldPools) and tall
    // mushrooms, hold_gen.py's, that sway as you pass (FoliageSway).
    static void HoldFloorDetails(Transform parent, LevelDetail[] details)
    {
        if (details == null || details.Length == 0)
            return;
        var group = new GameObject("The Floor's Small Things").transform;
        group.SetParent(parent, true);
        var sway = group.gameObject.AddComponent<FoliageSway>();
        sway.brush = Clips("foliage_brush");
        sway.windFrom = new Vector2(0.3f, 0.2f); // (a cave: only the faintest draught)
        var plants = new List<FoliageSway.Plant>();
        var pools = new List<Vector4>();
        foreach (var d in details)
        {
            var at = new Vector3(d.at[0], d.at[2], d.at[1]);
            if (d.what == "pool")
            {
                PoolAt(group, at, d.scale, d.yaw);
                pools.Add(new Vector4(at.x, at.z, d.scale, at.y));
                continue;
            }
            bool generated = d.what.StartsWith("gen_");
            var go = Place(generated ? "Environment/hold_" + d.what : "Environment/hold_floor_" + d.what, at, d.yaw);
            if (generated)
            {
                PaintGenerated(go, "hold_" + d.what);
                go.name = "Mushrooms";
                var plant = new FoliageSway.Plant { reach = 0.55f * d.scale, bend = 16f, wind = 0.8f, stiffness = 4.5f, sound = 2 };
                plant.t = go.transform;
                plants.Add(plant);
            }
            go.transform.SetParent(group, true);
            go.transform.localScale *= d.scale > 0f ? d.scale : 1f;
            foreach (var c in go.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(c);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<NavMeshIgnore>();
            if (d.what == "fungus_glow")
                PointLight(go.transform, at + Vector3.up * 0.25f, 2.4f, 0.45f, Hex("#7fc9a2")).shadows = LightShadows.None;
        }
        sway.plants = plants.ToArray();
        var water = group.gameObject.AddComponent<HoldPools>();
        water.pools = pools.ToArray();
        water.wade = Clips("hold_wade");
    }

    // A pool of black water (MyGame/Pool): a flat, wandering round just over the floor, `radius` across, walked through.
    static void PoolAt(Transform parent, Vector3 at, float radius, float seed)
    {
        var go = new GameObject("A Pool", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, true);
        go.transform.position = at + Vector3.up * 0.03f;
        const int sides = 40;
        var verts = new Vector3[sides + 1];
        var uvs = new Vector2[sides + 1];
        var tris = new int[sides * 3];
        verts[0] = Vector3.zero;
        uvs[0] = Vector2.zero;
        float a0 = seed * 0.0174f;
        for (int i = 0; i < sides; i++)
        {
            float a = i * Mathf.PI * 2f / sides;
            // (its edge wanders: never a circle)
            float r = radius * (1f + 0.13f * Mathf.Sin(a * 2f + a0) + 0.08f * Mathf.Sin(a * 3f + a0 * 2.3f) + 0.05f * Mathf.Sin(a * 5f + a0 * 0.7f));
            verts[i + 1] = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            uvs[i + 1] = new Vector2(1f, 0f);
            tris[i * 3] = 0;
            tris[i * 3 + 1] = 1 + (i + 1) % sides;
            tris[i * 3 + 2] = 1 + i;
        }
        var mesh = new Mesh { name = "Pool", vertices = verts, uv = uvs, triangles = tris };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = GeneratedMaterial("HoldPool", "MyGame/Pool");
        renderer.sharedMaterial.SetFloat("_GlintSize", 0.012f); // (small hard glints: a flat pool lit all at once glared white)
        renderer.sharedMaterial.SetFloat("_Stir", 0.25f);
        EditorUtility.SetDirty(renderer.sharedMaterial);
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.AddComponent<NavMeshIgnore>();
    }

    // The arena's seal: the cave's own ridge of the living stone across the way in (hold_drawn.py's HoldSeal), sunk in the
    // floor till its Boss wakes with you inside.
    static void HoldSealAt(Transform parent, Transform cave, Vector3 mid, Vector3 into, float width, FirstKept boss)
    {
        var seal = new GameObject("The Seal (the arena's)").AddComponent<HoldSeal>();
        seal.transform.SetParent(parent, true);
        seal.transform.SetPositionAndRotation(mid, Quaternion.LookRotation(into, Vector3.up));
        seal.first = boss;
        seal.wallSize = new Vector3(width + 1.2f, 3f, 1.6f);
        var ridge = new GameObject("Ridge").transform;
        ridge.SetParent(seal.transform, false);
        var stone = cave.Find("HoldSeal");
        if (stone != null)
        {
            stone.SetParent(ridge, true);
            foreach (var c in stone.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(c); // (its unseen wall is what holds the way)
            stone.gameObject.AddComponent<NavMeshIgnore>();
        }
        seal.ridge = ridge;
        seal.riseSound = Clips("hold_stone_press");
        seal.sinkSound = Clips("hold_creak");
    }

    // A shortcut: a barred gate across the way, opened only from the side nearer the Boss (the way you fought through),
    // the rock either side closed to it (the way is wider than the gate).
    static void HoldShortcutAt(Transform parent, Vector3 mid, Vector3 across, Vector3 through, float width)
    {
        float yaw = Mathf.Atan2(across.x, across.z) * Mathf.Rad2Deg - 90f;
        var go = Place("Environment/shortcut_gate", mid, yaw);
        if (HoldPieceMade("hold_gen_gate"))
            StoneGate(go);
        go.name = "Shortcut Gate";
        go.transform.SetParent(parent, true);
        go.AddComponent<ShortcutGate>().openFrom = through;
        const float GateHalf = 1.08f;
        foreach (float side in new[] { -1f, 1f })
        {
            float reach = width / 2f + 0.8f - GateHalf;
            var block = new GameObject("Shortcut Gate (the rock beside it)").AddComponent<BoxCollider>();
            block.transform.SetParent(go.transform, true);
            block.transform.SetPositionAndRotation(mid + across * side * (GateHalf + reach / 2f) + Vector3.up * 1.5f, Quaternion.LookRotation(through, Vector3.up));
            block.size = new Vector3(reach, 3f, 0.6f);
        }
    }

    // The door of eyes (hold_pieces' eye_door) at its wall's foot, out of the wall along `outward`: its great eyes set in
    // its leaves (the Hold's eye parts, many times over), shut till you come near.
    static EyeDoor EyeDoorAt(Transform parent, Vector3 foot, Vector3 outward)
    {
        foot += outward * 0.5f; // (its built wall, 0.45 m thick, stood out in front of the living one: not sunk in it)
        ClearFenceBefore(foot, outward, 3.3f, 2f); // (the fence stops either side of it)
        var door = new GameObject("The Door of Eyes").AddComponent<EyeDoor>();
        door.transform.SetParent(parent, true);
        door.transform.SetPositionAndRotation(foot, Quaternion.LookRotation(outward, Vector3.up));
        var model = Place(HoldGenerated ? "Environment/hold_gen_eye_door" : "Environment/hold_pieces_eye_door", foot, 0f);
        model.transform.rotation = Quaternion.LookRotation(outward, Vector3.up); // (its face, game north as built, turned out of the wall)
        model.transform.SetParent(door.transform, true);
        if (HoldGenerated)
        {
            PaintGenerated(model, "hold_gen_eye_door");
            // (its painted leaves are near white: under the door's own light they glared; the kept's grey-violet)
            foreach (var r in model.GetComponentsInChildren<Renderer>())
                foreach (var m in r.sharedMaterials)
                    if (m != null && m.name.Contains("hold_gen_eye_door"))
                    {
                        m.SetColor("_BaseColor", new Color(0.6f, 0.58f, 0.64f));
                        EditorUtility.SetDirty(m);
                    }
        }
        Physics.SyncTransforms();
        Vector3 side = Vector3.Cross(Vector3.up, outward);
        var eyes = new List<WallEye>();
        foreach (var (x, u, s) in HoldGenerated ? EyeDoorEyesGen : EyeDoorEyes)
        {
            Vector3 at = foot + side * x + Vector3.up * u - outward * 0.04f;
            if (HoldGenerated)
            {
                // (onto the leaf's face, a little into it: the painted eye's bulge round the socket)
                var ray = new Ray(at + outward * 3f, -outward);
                float nearest = 6f;
                Vector3 onLeaf = at;
                foreach (var c in model.GetComponentsInChildren<Collider>())
                    if (c.Raycast(ray, out var hit, nearest))
                    {
                        nearest = hit.distance;
                        onLeaf = hit.point - outward * 0.12f;
                    }
                at = onLeaf;
            }
            var eye = WallEyeAt(door.transform, at, outward, s, 14f);
            eye.openWithin = 9f;
            eye.shutBeyond = 13f;
            eyes.Add(eye);
        }
        door.eyes = eyes.ToArray();
        door.triedSound = Clips("hold_eye_open");
        PointLight(door.transform, foot + outward * 2.4f + Vector3.up * 2.6f, 8f, 10f, Hex("#8590a8")).shadows = LightShadows.None;
        return door;
    }

    // A signpost (signpost.py): stood facing the camera (south), read as a message on the floor (its words come up).
    static void SignpostAt(Transform parent, Vector3 at, string message, string line)
    {
        if (HoldPieceMade("hold_gen_tablet"))
        {
            TabletAt(parent, at, message, line);
            return;
        }
        var go = Place(HoldGenerated ? "Environment/hold_gen_signpost" : "Environment/signpost", at, 0f);
        if (HoldGenerated)
        {
            PaintGenerated(go, "hold_gen_signpost");
            // (leant back, its top away from the camera: from high above, upright, its plank was only an edge)
            go.transform.rotation = Quaternion.AngleAxis(22f, Vector3.right) * go.transform.rotation;
            // (solid at its post only: its whole mesh, the plank leaning out over the way, caught you as you passed)
            foreach (var c in go.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(c);
            var post = new GameObject("Post").AddComponent<CapsuleCollider>();
            post.transform.SetParent(go.transform, false);
            post.transform.position = at + Vector3.up * 0.8f;
            post.transform.rotation = Quaternion.identity;
            post.radius = 0.07f; // (as thin as signpost.py's: you walk right up to read it)
            post.height = 1.6f;
        }
        go.name = "Signpost: " + message;
        go.transform.SetParent(parent, true);
        var msg = go.AddComponent<FloorMessage>();
        msg.message = message;
        msg.line = line;
        msg.prompt = "Read the sign";
        msg.interactRadius = 1.6f;
        go.AddComponent<NavMeshIgnore>();
    }

    static bool HoldPieceMade(string model) =>
        HoldGenerated && AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Art/Models/Environment/{model}.fbx") != null;

    // The Hold's signs since 2026-12-04 (the user: "the signposts dont really fit... perhaps they need to stand next to a
    // wall instead of just alone"; "something more pale... a pale sort of ore or rock"): a tablet of pale ore (hold_gen.py's
    // tablet) leant against the wall nearest its marker, its face out; read from the floor in front of it. With no wall
    // within reach, it stands where the marker is, facing the camera.
    static void TabletAt(Transform parent, Vector3 at, string message, string line)
    {
        Physics.SyncTransforms();
        Vector3 face = Vector3.back, foot = at;
        float best = float.MaxValue;
        for (int i = 0; i < 32; i++)
        {
            float a = i * Mathf.PI * 2f / 32f;
            var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            foreach (var hit in Physics.RaycastAll(at + Vector3.up * 1.0f, dir, 4.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                var n = new Vector3(hit.normal.x, 0f, hit.normal.z);
                if (n.sqrMagnitude < 0.3f || hit.collider.GetComponentInParent<IllusoryWall>() != null || hit.collider.name.Contains("Seal"))
                    continue;
                // (a wall that faces the camera (south) is best: one facing away would hide its words)
                float score = hit.distance + (n.normalized.z > 0.3f ? 3f : 0f);
                if (score < best)
                {
                    best = score;
                    face = n.normalized;
                    foot = new Vector3(hit.point.x, at.y, hit.point.z) + face * 0.32f;
                }
            }
        }
        ClearFence(foot, 1.5f); // (it leans on the wall where the fence would run)
        var go = Place("Environment/hold_gen_tablet", foot, 0f);
        PaintGenerated(go, "hold_gen_tablet");
        foreach (var r in go.GetComponentsInChildren<Renderer>())
            foreach (var m in r.sharedMaterials)
                if (m != null && m.name.Contains("hold_gen_tablet"))
                {
                    m.SetColor("_BaseColor", new Color(0.66f, 0.64f, 0.7f)); // (pale, not white: lit near, it glared)
                    EditorUtility.SetDirty(m);
                }
        go.name = "Signpost: " + message;
        // (its face out of the wall; leant back against it, its top towards the wall)
        go.transform.rotation = Quaternion.AngleAxis(12f, Vector3.Cross(face, Vector3.up)) * Quaternion.LookRotation(-face, Vector3.up);
        go.transform.SetParent(parent, true);
        foreach (var c in go.GetComponentsInChildren<Collider>())
            Object.DestroyImmediate(c);
        var solid = go.AddComponent<BoxCollider>();
        solid.center = new Vector3(0f, 0.6f, 0f);
        solid.size = new Vector3(0.8f, 1.2f, 0.3f);
        go.AddComponent<NavMeshIgnore>();
        // (read from the floor in front of it)
        var read = new GameObject("Read Here");
        read.transform.SetParent(go.transform, true);
        read.transform.position = foot + face * 0.85f;
        var msg = read.AddComponent<FloorMessage>();
        msg.message = message;
        msg.line = line;
        msg.prompt = "Read the sign";
        msg.interactRadius = 1.6f;
    }

    // The Hold's walls, painted (the user, 2026-12-04: "I want the walls to look distinct from the floor"; the shader's
    // sludge "doesnt look like running sludge"): the cave's living-wall materials swapped for copies wrapped in the
    // generated painting (Art/Textures/hold_wall.png: Toon's _WallMap), darker and more violet than the floor; the veins
    // the painting's, paler; the wet foot kept. No sludge in the shader: the tar is real (TarRunAt).
    const string HoldWallArt = "Assets/_Project/Art/Textures/hold_wall.png";
    const float HoldWallTile = 3.2f; // (m a tile of the painting)
    static void PaintHoldWalls(GameObject cave)
    {
        var art = AssetDatabase.LoadAssetAtPath<Texture2D>(HoldWallArt);
        if (art == null)
            return;
        foreach (var renderer in cave.GetComponentsInChildren<Renderer>(true))
        {
            var mats = renderer.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null || !(mats[i].name == "HoldWall_Breathe" || mats[i].name == "HoldWallVein_Breathe"))
                    continue;
                bool vein = mats[i].name.StartsWith("HoldWallVein");
                var painted = GeneratedMaterial(mats[i].name + "_Painted", "MyGame/Toon");
                painted.CopyPropertiesFromMaterial(mats[i]);
                painted.SetTexture("_WallMap", art);
                painted.SetFloat("_WallMapScale", HoldWallTile);
                painted.SetColor("_WallMapTint", vein ? new Color(1.25f, 1.2f, 1.25f) : Color.white);
                painted.SetFloat("_Sludge", 0f);
                painted.SetFloat("_Mottle", 0.001f); // (no patches: only the wet foot)
                painted.SetFloat("_MottleFoot", 1f);
                EditorUtility.SetDirty(painted);
                mats[i] = painted;
                changed = true;
            }
            if (changed)
                renderer.sharedMaterials = mats;
        }
    }

    // The Hold's walls told from its floor by value and edge, not detail (2026-12-10, the user: "We need to solve the
    // walls somehow", and then: "go with your recommendation"): the floor the lit stage, a little lighter; the walls
    // near-black violet, darker still toward their wet, glinting foot; a thin pale crest where each turns over into the
    // dark above (a drawn contour), its top beyond it dark; the veins in them glowing faintly, swelling with each breath
    // and fading between (Toon's _WallShade, _Crest, _FootGloss, _BreathPulse). Copies of the cave's own materials.
    // (Colours here are linear: the cave's are as Blender exported them.)
    static void ShadeHoldWalls(GameObject cave)
    {
        var crest = new Color(0.46f, 0.43f, 0.52f);
        void Wall(Material m, bool vein)
        {
            m.SetColor("_BaseColor", vein ? new Color(0.2f, 0.19f, 0.24f) : new Color(0.05f, 0.038f, 0.07f));
            m.SetFloat("_WallShade", vein ? 0.35f : 0.45f);
            m.SetFloat("_WallShadeHeight", 2.6f);
            m.SetFloat("_Mottle", 0.001f); // (no patches: only the wet foot)
            m.SetFloat("_MottleFoot", 1f);
            m.SetFloat("_MottleFootY", 0.5f);
            m.SetFloat("_Crest", HoldSpace && HoldPieceMade("hold_gen_fence") ? 0f : 1f); // (the fence marks the edge now)
            m.SetColor("_CrestColor", crest);
            m.SetFloat("_CrestFrom", 0.3f);
            m.SetFloat("_CrestWidth", 0.14f);
            m.SetFloat("_CrestAbove", 1.2f); // (only along its top: the sloped faces at its foot lit up in patches)
            m.SetFloat("_TopDark", 0.35f);
            m.SetFloat("_FootGloss", vein ? 0f : 0.9f);
            m.SetFloat("_SpecularSize", 0.05f);
            m.SetFloat("_Sludge", 0f);
            if (vein)
            {
                m.SetColor("_EmissionColor", new Color(0.22f, 0.32f, 0.42f));
                m.SetFloat("_BreathPulse", 1f);
            }
        }
        var made = new Dictionary<Material, Material>();
        foreach (var renderer in cave.GetComponentsInChildren<Renderer>(true))
        {
            var mats = renderer.sharedMaterials;
            bool changed = false;
            if (HoldSpace && renderer.name.StartsWith("GateWall") && HoldPieceMade("hold_gen_gate"))
            {
                // (the shortcut gate's jambs: its stone, not the void)
                var jamb = GeneratedMaterial("HoldGate_Stone", "MyGame/Toon");
                jamb.SetColor("_BaseColor", new Color(0.3f, 0.295f, 0.32f));
                EditorUtility.SetDirty(jamb);
                renderer.sharedMaterials = Enumerable.Repeat(jamb, mats.Length).ToArray();
                continue;
            }
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                if (m == null || !(m.name == "HoldWall_Breathe" || m.name == "HoldWallVein_Breathe" || m.name == "HoldRock" || m.name == "HoldRockWet" || m.name == "HoldRockDark"
                                   || (HoldSpace && m.name == "HoldKept_Breathe")))
                    continue;
                if (!made.TryGetValue(m, out var shaded))
                {
                    shaded = GeneratedMaterial(m.name + "_Shaded", "MyGame/Toon");
                    shaded.CopyPropertiesFromMaterial(m);
                    if (m.name == "HoldWall_Breathe" || m.name == "HoldWallVein_Breathe")
                        Wall(shaded, m.name.StartsWith("HoldWallVein"));
                    else if (m.name == "HoldRock")
                        shaded.SetColor("_BaseColor", new Color(0.1f, 0.102f, 0.11f)); // (a little lighter: the stage)
                    else if (m.name == "HoldRockWet")
                        shaded.SetColor("_BaseColor", new Color(0.04f, 0.042f, 0.047f));
                    else if (m.name == "HoldKept_Breathe")
                        Shadowed(shaded); // (the hands carved in the walls: shadows reaching out of the dark)
                    else
                        shaded.SetFloat("_Mottle", 0f); // (the dark mass behind: plain, so the walls' crest reads)
                    if (HoldSpace && (m.name.StartsWith("HoldWall") || m.name == "HoldRockDark"))
                        Spaced(shaded);
                    EditorUtility.SetDirty(shaded);
                    made[m] = shaded;
                }
                mats[i] = shaded;
                changed = true;
            }
            if (changed)
                renderer.sharedMaterials = mats;
        }
    }

    // Space (Toon's _Space): the wall a window onto the sky below, far off, holding still as the wall moves past it: a
    // deep, a violet nebula and a cold one, stars twinkling. (2026-12-10, tuned live from the game camera)
    static void Spaced(Material m)
    {
        m.SetFloat("_Space", 1f);
        m.SetColor("_SpaceDeep", new Color(0.012f, 0.008f, 0.03f));
        m.SetColor("_SpaceNebulaA", new Color(0.22f, 0.06f, 0.36f));
        m.SetColor("_SpaceNebulaB", new Color(0.04f, 0.2f, 0.3f));
        m.SetFloat("_SpaceStars", 3f);
        m.SetFloat("_SpaceStarScale", 42f);
        m.SetColor("_EmissionColor", Color.black); // (the veins gone into it)
    }

    // The kept's stone against the void (the hands in the walls, the eyes' lids): near black, a faint violet glow and rim.
    static void Shadowed(Material m)
    {
        m.SetColor("_BaseColor", new Color(0.03f, 0.02f, 0.05f));
        m.SetColor("_EmissionColor", new Color(0.05f, 0.025f, 0.1f));
        m.SetFloat("_RimStrength", 0.5f);
        m.SetColor("_RimColor", new Color(0.6f, 0.45f, 1f));
        m.SetFloat("_Mottle", 0f);
    }

    // The eyes made cosmic (the user, 2026-12-10: "make the eyes more cosmic"): every WallEye under `root` (the walls',
    // the door's): its socket the walls' own space, its lids shadowed, its eyeball a violet glow, its iris a cold bright
    // teal, its pupil a void.
    static void CosmicEyes(Transform root)
    {
        var made = new Dictionary<Material, Material>();
        Material For(Material m)
        {
            if (made.TryGetValue(m, out var c))
                return c;
            string name = m.name;
            if (name.StartsWith("HoldWall"))
                c = GeneratedMaterial("HoldWall_Breathe_Shaded", "MyGame/Toon"); // (the walls' own: ShadeHoldWalls made it)
            else
            {
                c = GeneratedMaterial(name + "_Cosmic", "MyGame/Toon");
                c.CopyPropertiesFromMaterial(m);
                if (name.StartsWith("HoldKept"))
                    Shadowed(c);
                else if (name.StartsWith("HoldEyeWhite"))
                {
                    c.SetColor("_BaseColor", new Color(0.02f, 0.015f, 0.04f));
                    c.SetColor("_EmissionColor", new Color(0.2f, 0.1f, 0.42f));
                }
                else if (name.StartsWith("HoldEyeIris"))
                {
                    c.SetColor("_BaseColor", new Color(0.05f, 0.1f, 0.12f));
                    c.SetColor("_EmissionColor", new Color(0.35f, 1.1f, 1.4f));
                }
                else if (name.StartsWith("HoldEyePupil"))
                {
                    c.SetColor("_BaseColor", Color.black);
                    c.SetColor("_EmissionColor", Color.black);
                }
                else
                    c = m;
                if (c != m)
                    EditorUtility.SetDirty(c);
            }
            made[m] = c;
            return c;
        }
        foreach (var eye in root.GetComponentsInChildren<WallEye>(true))
            foreach (var r in eye.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null)
                        mats[i] = For(mats[i]);
                r.sharedMaterials = mats;
            }
    }

    // Tar running down a wall (hold_gen.py's tar run): its top at `top` on the wall, hanging down it, its back to the
    // stone, `size` times its made length; it sags slowly (TarRun) and glistens (a hard glint, as metal's).
    static void TarRunAt(Transform parent, Vector3 top, Vector3 normal, float size, int k = 0)
    {
        var out_ = new Vector3(normal.x, 0f, normal.z).normalized;
        var hang = new GameObject("Tar");
        hang.transform.SetParent(parent, true);
        hang.transform.SetPositionAndRotation(top, Quaternion.LookRotation(-out_, Vector3.up));
        var go = Place("Environment/hold_gen_tar", top, 0f);
        PaintGenerated(go, "hold_gen_tar");
        go.transform.rotation = Quaternion.LookRotation(-out_, Vector3.up);
        go.transform.localScale *= size;
        // (hung by its top: lowered by its height, its back pressed to the wall)
        var b = go.GetComponentInChildren<Renderer>().bounds;
        go.transform.position += Vector3.up * (top.y - b.max.y);
        b = go.GetComponentInChildren<Renderer>().bounds;
        float back = float.MaxValue;
        for (int i = 0; i < 8; i++)
        {
            var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
            back = Mathf.Min(back, Vector3.Dot(c - top, out_));
        }
        go.transform.position += out_ * (-back - 0.12f); // (a little into the stone: the wall bulges and folds)
        go.transform.SetParent(hang.transform, true);
        foreach (var c in go.GetComponentsInChildren<Collider>())
            Object.DestroyImmediate(c);
        foreach (var r in go.GetComponentsInChildren<Renderer>())
            foreach (var m in r.sharedMaterials)
                if (m != null && m.name.Contains("hold_gen_tar"))
                {
                    m.SetFloat("_Specular", 0.9f);
                    m.SetFloat("_SpecularSize", 0.05f);
                    m.SetFloat("_RimStrength", 0.25f);
                    EditorUtility.SetDirty(m);
                }
        go.AddComponent<NavMeshIgnore>();
        hang.AddComponent<TarRun>();
    }

    // The Hold's Mooring post (2026-12-04, the user: the lamppost where you wake "should have some other design,
    // pale-like, like the signpost. Perhaps its not a lamppost but a pale torch instead, and the flame is white/pale"):
    // a torch of pale ore (hold_gen.py's torch), its flames white (fire_basket's, recoloured), dark until you Rest.
    // (2026-12-10, the user: "can we create a version of the one we use above, but a stone version?": `model`
    // hold_gen_piles, the Hub's three lashed piles in pale stone, its flame on the tallest)
    static MooringPost HoldTorchPostAt(Vector3 position, float yaw, string model = "hold_gen_torch")
    {
        var go = Place("Environment/" + model, position, yaw);
        PaintGenerated(go, model);
        TintPale(go, model);
        go.name = model == "hold_gen_piles" ? "Mooring Post (pale stone)" : "Mooring Post (a pale torch)";
        ClearFence(position, 1.6f); // (it stands at the edge: the fence makes way for it)
        var post = go.AddComponent<MooringPost>();
        var respawn = new GameObject("Respawn Point").transform;
        respawn.SetParent(go.transform, false);
        post.respawnPoint = respawn;
        foreach (var mesh in go.GetComponentsInChildren<MeshCollider>())
            Object.DestroyImmediate(mesh);
        var core = go.AddComponent<CapsuleCollider>();
        bool piles = model == "hold_gen_piles";
        core.center = new Vector3(0f, piles ? 1f : 0.6f, 0f);
        core.height = piles ? 2f : 1.2f;
        core.radius = piles ? 0.45f : 0.25f;
        respawn.position = FreeSpotNear(position);
        var fire = PaleFlame(go, yaw);
        fire.name = "Pale Flame";
        post.flames = fire;
        post.lanternLight = fire.GetComponentInChildren<Light>();
        post.lanternLight.enabled = false;
        fire.SetActive(false);
        return post;
    }

    // The lab's Tester's Post in the Hold (the user, 2026-12-04: the lamppost where you wake "should have some other
    // design, pale-like... a pale torch instead, and the flame is white/pale"): the pale torch, always alight.
    static TesterPost HoldTesterTorchAt(Vector3 at, float yaw, string model = "hold_gen_torch")
    {
        var go = Place("Environment/" + model, at, yaw);
        PaintGenerated(go, model);
        TintPale(go, model);
        go.name = "Tester's Post (pale stone)";
        ClearFence(at, 1.6f);
        foreach (var mesh in go.GetComponentsInChildren<MeshCollider>())
            Object.DestroyImmediate(mesh);
        var core = go.AddComponent<CapsuleCollider>();
        bool piles = model == "hold_gen_piles";
        core.center = new Vector3(0f, piles ? 1f : 0.6f, 0f);
        core.height = piles ? 2f : 1.2f;
        core.radius = piles ? 0.45f : 0.25f;
        PaleFlame(go, yaw).name = "Pale Flame";
        return go.AddComponent<TesterPost>();
    }

    // White flames in a pale torch's bowl (fire_basket's, recoloured), their light cold.
    static GameObject PaleFlame(GameObject go, float yaw)
    {
        // (the bowl: the top of its highest part, its middle: of the piles, the tallest's)
        Vector3 bowl = TopCentre(go) + Vector3.down * 0.06f;
        var fire = FireAt("fire_basket", bowl, yaw, 0f, 0.35f, 6f, 2.8f, PaleFlameLight, 0.2f, 0.35f, true, go.transform);
        foreach (var collider in fire.GetComponentsInChildren<Collider>())
            Object.DestroyImmediate(collider);
        foreach (var renderer in fire.GetComponentsInChildren<Renderer>())
        {
            var mats = renderer.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null || mats[i].shader.name != "MyGame/Flame")
                    continue;
                var pale = GeneratedMaterial("M_PaleFlame_" + mats[i].name.Replace("M_Flame_fire_basket_", ""), "MyGame/Flame");
                pale.CopyPropertiesFromMaterial(mats[i]);
                bool coreFlame = mats[i].name.Contains("Core");
                pale.SetColor("_EmissionColor", coreFlame ? new Color(2.4f, 2.5f, 2.7f) : new Color(1.3f, 1.45f, 1.75f));
                pale.SetColor("_TipColor", new Color(0.55f, 0.62f, 0.8f));
                EditorUtility.SetDirty(pale);
                mats[i] = pale;
            }
            renderer.sharedMaterials = mats;
        }
        return fire;
    }
    static readonly Color PaleFlameLight = Hex("#dfe9ff");

    // The middle of a model's highest 12 cm (its vertices, in the world).
    static Vector3 TopCentre(GameObject go)
    {
        var points = new List<Vector3>();
        foreach (var f in go.GetComponentsInChildren<MeshFilter>())
            foreach (var v in f.sharedMesh.vertices)
                points.Add(f.transform.TransformPoint(v));
        float top = points.Max(p => p.y);
        var near = points.Where(p => p.y > top - 0.12f).ToList();
        return new Vector3(near.Average(p => p.x), top, near.Average(p => p.z));
    }

    // The Hold's pale stone pieces, tinted back from the near white they're painted (lit up close, it glared).
    static void TintPale(GameObject go, string model)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>())
            foreach (var m in r.sharedMaterials)
                if (m != null && m.name.Contains(model))
                {
                    m.SetColor("_BaseColor", new Color(0.66f, 0.64f, 0.7f));
                    EditorUtility.SetDirty(m);
                }
    }

    // A section of the pale stone fence (hold_gen.py's fence), along the floor's edge: `yaw` the edge's way (degrees from
    // east towards north, as the cave measures it).
    static void FenceAt(Transform parent, Vector3 at, float yaw)
    {
        var along = new Vector3(Mathf.Cos(yaw * Mathf.Deg2Rad), 0f, Mathf.Sin(yaw * Mathf.Deg2Rad));
        var go = Place("Environment/hold_gen_fence", at, 0f);
        PaintGenerated(go, "hold_gen_fence");
        TintPale(go, "hold_gen_fence");
        go.name = "Fence";
        go.transform.rotation = Quaternion.LookRotation(Vector3.Cross(along, Vector3.up), Vector3.up) * go.transform.rotation;
        go.transform.SetParent(parent, true);
        // (solid: a box round each section's mesh. 2026-12-10, the user: "I can walk through fences, that shouldn't be
        // allowed")
        foreach (var c in go.GetComponentsInChildren<Collider>())
            Object.DestroyImmediate(c);
        foreach (var f in go.GetComponentsInChildren<MeshFilter>())
            f.gameObject.AddComponent<BoxCollider>();
        go.AddComponent<NavMeshIgnore>();
        Static(go);
    }

    // The fence made way where something stands at the floor's edge (a sign leant on the wall, a Mooring post): every
    // section (and mask pole) whose middle is within `radius` of `at`.
    static void ClearFence(Vector3 at, float radius)
    {
        var rail = GameObject.Find("The Fence (pale stone)");
        if (rail == null)
            return;
        foreach (Transform t in rail.transform.Cast<Transform>().ToList())
        {
            var p = t.GetComponentInChildren<Renderer>() is Renderer r ? r.bounds.center : t.position;
            if (new Vector2(p.x - at.x, p.z - at.z).magnitude < radius)
                Object.DestroyImmediate(t.gameObject);
        }
    }

    // ...and before the door of eyes: every section in front of its wall, across its width.
    static void ClearFenceBefore(Vector3 foot, Vector3 outward, float halfWidth, float depth)
    {
        var rail = GameObject.Find("The Fence (pale stone)");
        if (rail == null)
            return;
        var frame = Quaternion.Inverse(Quaternion.LookRotation(outward, Vector3.up));
        foreach (Transform t in rail.transform.Cast<Transform>().ToList())
        {
            var p = t.GetComponentInChildren<Renderer>() is Renderer r ? r.bounds.center : t.position;
            var local = frame * (p - foot);
            if (Mathf.Abs(local.x) < halfWidth && local.z > -1f && local.z < depth)
                Object.DestroyImmediate(t.gameObject);
        }
    }

    // Where to wake by a Mooring post: south of it (towards the camera) if that's free, else the nearest free spot round
    // it (2026-12-10, the user: woken inside the fence; "should be below the post, as in south of").
    static Vector3 FreeSpotNear(Vector3 post)
    {
        Physics.SyncTransforms();
        foreach (float a in new[] { 180f, 150f, 210f, 120f, 240f, 90f, 270f, 60f, 300f, 0f })
            foreach (float r in new[] { 1.3f, 1.8f, 2.4f })
            {
                var p = post + Quaternion.Euler(0f, a, 0f) * Vector3.forward * r;
                if (!Physics.CheckCapsule(p + Vector3.up * 0.35f, p + Vector3.up * 1.6f, 0.4f, ~0, QueryTriggerInteraction.Ignore))
                    return p;
            }
        return post + Vector3.back * 1.3f;
    }

    // A mask on a pole (hold_gen.py's faces, once in the walls): a slender pole of pale stone just inside the fence, a
    // kept soul's face on top looking in over the floor, turned up a little to the camera.
    static void MaskPoleAt(Transform parent, Vector3 fence, Vector3 inward, int k)
    {
        inward = inward.sqrMagnitude > 0.01f ? inward.normalized : Vector3.back;
        Vector3 foot = fence + inward * 0.4f;
        const float tall = 1.9f;
        var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.name = "Mask Pole";
        pole.transform.SetParent(parent, true);
        pole.transform.position = foot + Vector3.up * tall / 2f;
        pole.transform.localScale = new Vector3(0.1f, tall / 2f, 0.1f);
        pole.transform.rotation = Quaternion.Euler(((k * 53) % 9) - 4f, 0f, ((k * 31) % 9) - 4f); // (none quite straight)
        var stone = GeneratedMaterial("HoldGate_Stone", "MyGame/Toon");
        stone.SetColor("_BaseColor", new Color(0.3f, 0.295f, 0.32f));
        EditorUtility.SetDirty(stone);
        pole.GetComponent<Renderer>().sharedMaterial = stone;
        Object.DestroyImmediate(pole.GetComponent<Collider>());
        var solid = pole.AddComponent<CapsuleCollider>();
        solid.radius = 0.5f;
        solid.height = 2f;
        pole.AddComponent<NavMeshIgnore>();
        Vector3 top = pole.transform.position + pole.transform.up * tall / 2f;
        // (at the angle the faces had in the walls, which "looked fine" (the user, 2026-12-10): out to the south, to the
        // camera, turned up 20 degrees; aimed at the camera itself (50 degrees), or in over the floor, they looked up at
        // the sky)
        Vector3 look = new Vector3(0f, Mathf.Sin(20f * Mathf.Deg2Rad), -Mathf.Cos(20f * Mathf.Deg2Rad));
        string variant = "hold_gen_face_" + (1 + k % 3);
        // (on a stake: the pole meets the middle of its back, as the wall held it, not its chin)
        var face = Place("Environment/" + variant, top + Vector3.up * 0.32f + look * 0.04f, 0f);
        PaintGenerated(face, variant);
        foreach (var r in face.GetComponentsInChildren<Renderer>())
            foreach (var m in r.sharedMaterials)
                if (m != null && m.name.Contains(variant))
                {
                    m.SetColor("_BaseColor", new Color(0.78f, 0.74f, 0.86f));
                    EditorUtility.SetDirty(m);
                }
        face.name = "Mask";
        face.transform.rotation = Quaternion.LookRotation(-look, Vector3.up);
        face.transform.localScale *= 0.85f;
        foreach (var c in face.GetComponentsInChildren<Collider>())
            Object.DestroyImmediate(c);
        face.transform.SetParent(pole.transform, true);
        face.AddComponent<NavMeshIgnore>();
    }

    // The shortcut gate in pale stone (2026-12-10, the user: "the gate which we open should be stone as well"): its leaf
    // the generated stone gate (hold_gen.py's gate), swinging as the wooden one did (in its place under GateDoor); its
    // frame pale stone.
    static void StoneGate(GameObject gate)
    {
        var door = gate.transform.Find("GateDoor");
        var stone = GeneratedMaterial("HoldGate_Stone", "MyGame/Toon");
        stone.SetColor("_BaseColor", new Color(0.3f, 0.295f, 0.32f));
        EditorUtility.SetDirty(stone);
        var nothing = GeneratedMaterial("M_Nothing", "MyGame/Nothing");
        foreach (var r in gate.GetComponentsInChildren<Renderer>())
        {
            bool leaf = door != null && r.transform.IsChildOf(door);
            r.sharedMaterials = Enumerable.Repeat(leaf ? nothing : stone, r.sharedMaterials.Length).ToArray();
        }
        if (door == null)
            return;
        var b = door.GetComponentInChildren<Renderer>().bounds;
        var model = Place("Environment/hold_gen_gate", new Vector3(b.center.x, b.min.y, b.center.z), 0f);
        PaintGenerated(model, "hold_gen_gate");
        TintPale(model, "hold_gen_gate");
        // (turned to lie across the way as the leaf does: its width along the leaf's wider side)
        Vector3 across = b.size.x >= b.size.z ? Vector3.right : Vector3.forward;
        model.transform.rotation = Quaternion.LookRotation(Vector3.Cross(across, Vector3.up), Vector3.up) * model.transform.rotation;
        // (stretched to the wooden leaf's width and height: the stone gate was drawn narrower than the way)
        var mb = model.GetComponentInChildren<Renderer>().bounds;
        float w = across == Vector3.right ? b.size.x / Mathf.Max(0.01f, mb.size.x) : b.size.z / Mathf.Max(0.01f, mb.size.z);
        float h = b.size.y / Mathf.Max(0.01f, mb.size.y);
        model.transform.localScale = Vector3.Scale(model.transform.localScale, new Vector3(w, h, Mathf.Min(w, h)));
        mb = model.GetComponentInChildren<Renderer>().bounds;
        model.transform.position += new Vector3(b.center.x - mb.center.x, b.min.y - mb.min.y, b.center.z - mb.center.z);
        foreach (var c in model.GetComponentsInChildren<Collider>())
            Object.DestroyImmediate(c); // (the wooden leaf's collider, under it, is the one that holds the way)
        model.transform.SetParent(door, true);
    }

    // A message on the floor: a faint warm scrawl you stand on and read (FloorMessage).
    static void FloorMessageAt(Transform parent, Vector3 at, string message, string line)
    {
        var go = new GameObject("Message: " + message);
        go.transform.SetParent(parent, true);
        go.transform.position = at;
        var msg = go.AddComponent<FloorMessage>();
        msg.message = message;
        msg.line = line;
        var scrawl = GameObject.CreatePrimitive(PrimitiveType.Quad);
        scrawl.name = "Scrawl";
        Object.DestroyImmediate(scrawl.GetComponent<Collider>());
        scrawl.transform.SetParent(go.transform, false);
        scrawl.transform.localPosition = new Vector3(0f, 0.02f, 0f);
        scrawl.transform.localRotation = Quaternion.Euler(90f, Mathf.Repeat(at.x * 41f + at.z * 13f, 30f) - 15f, 0f);
        scrawl.transform.localScale = new Vector3(1.6f, 0.8f, 1f);
        var mat = ParticleMaterial("M_FloorMessage", ScrawlTexture("T_Scrawl"));
        scrawl.GetComponent<MeshRenderer>().sharedMaterial = mat;
        scrawl.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        msg.glow = scrawl.GetComponent<MeshRenderer>();
        var light = PointLight(go.transform, at + Vector3.up * 0.4f, 2.2f, 0.8f, Hex("#ff9a52"));
        Flicker(light, 0.15f, 1.5f, 0.01f);
        go.AddComponent<NavMeshIgnore>();
    }

    // A warm scrawl, as if written on the stone with a fingertip of light: a few lines of loops and strokes.
    static Texture2D ScrawlTexture(string name)
    {
        string path = $"{Generated}/{name}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null)
            return existing;
        const int w = 256, h = 128;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color[w * h];
        var rng = new System.Random(11);
        void Dot(float x, float y, float r, float a)
        {
            for (int j = (int)(y - r - 1); j <= (int)(y + r + 1); j++)
                for (int i = (int)(x - r - 1); i <= (int)(x + r + 1); i++)
                {
                    if (i < 0 || j < 0 || i >= w || j >= h) continue;
                    float d = Mathf.Sqrt((i - x) * (i - x) + (j - y) * (j - y));
                    float v = Mathf.Clamp01(1f - d / r) * a;
                    var c = px[j * w + i];
                    px[j * w + i] = new Color(1f, 0.62f, 0.3f, Mathf.Max(c.a, v));
                }
        }
        for (int row = 0; row < 3; row++)
        {
            float y0 = 30f + row * 34f, x = 22f + (float)rng.NextDouble() * 10f;
            float end = w - 22f - (row == 2 ? 70f : (float)rng.NextDouble() * 20f);
            while (x < end)
            {
                // A "letter": a short squiggle, then a gap now and then (words).
                float len = 6f + (float)rng.NextDouble() * 10f, phase = (float)rng.NextDouble() * 6f, amp = 4f + (float)rng.NextDouble() * 7f;
                for (float t = 0f; t < len; t += 0.5f)
                    Dot(x + t, y0 + Mathf.Sin(phase + t * 0.7f) * amp, 1.6f, 1f);
                x += len + 2f + (rng.NextDouble() < 0.25 ? 10f : 0f);
            }
        }
        // A soft halo under it.
        for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
            {
                float dx = (i - w / 2f) / (w / 2f), dy = (j - h / 2f) / (h / 2f);
                float halo = Mathf.Clamp01(1f - (dx * dx + dy * dy)) * 0.18f;
                var c = px[j * w + i];
                px[j * w + i] = new Color(1f, 0.62f, 0.3f, Mathf.Max(c.a, halo));
            }
        tex.SetPixels(px);
        tex.Apply();
        AssetDatabase.CreateAsset(tex, path);
        return tex;
    }
}
