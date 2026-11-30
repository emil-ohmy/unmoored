using System;
using System.Collections.Generic;
using System.Linq;
using MyGame;
using UnityEditor;
using UnityEngine;

// The map editor's set pieces (2026-11-30, docs/notes/map-editor.md): what a level marker's code builds, wherever it's
// placed, for the codes a level's builder doesn't handle itself (the Hub's builder builds its own lantern, lamps, ruins,
// fires...; any other creature, find or provision placed in the Unity level editor is built from here). And the model
// that stands for each code in the editor's palette and while it's being placed (`PieceModels`), so the palette shows
// the thing, not a sticker.
public static partial class MainSceneBuilder
{
    // code -> (name, where, yaw, label) -> the built thing (its root).
    static readonly Dictionary<string, Func<string, Vector3, float, string, GameObject>> GenericPieces =
        new Dictionary<string, Func<string, Vector3, float, string, GameObject>>
        {
            // The Soured: as the lab's Tester's Post sets them down (LabTemplates), awake where they're put.
            { "LA", (n, at, yaw, label) => Laden(n, at, yaw).gameObject },
            { "AR", (n, at, yaw, label) => LadenArcher(n, at, yaw).gameObject },
            { "CL", (n, at, yaw, label) => Clinger(n, at, yaw).gameObject },
            { "DR", (n, at, yaw, label) => Drowned(n, new Vector3(at.x, 0f, at.z), yaw).gameObject },
            { "MO", (n, at, yaw, label) => MothFlockAt(n, at + Vector3.up * 1.5f, null, 6).gameObject },
            { "GL", (n, at, yaw, label) => Gleaner(n, at, yaw).gameObject },
            { "TH", (n, at, yaw, label) => Thresher(n, at, yaw).gameObject },
            { "PU", (n, at, yaw, label) => Punctual(n, at, yaw).gameObject },
            { "WO", (n, at, yaw, label) => Wound(n, at, yaw).gameObject },
            { "KE", (n, at, yaw, label) => Keener(n, at, yaw).gameObject },
            { "MRN", (n, at, yaw, label) => Mourner(n, at, yaw).gameObject },
            { "UNP", (n, at, yaw, label) => TheUnparted(n, at, yaw).gameObject },
            // Finds: picked up for good (saved by where they lie).
            { "WS", (n, at, yaw, label) => UpgradePieceAt(UpgradePiece.Kind.WarmStone, at, yaw).gameObject },
            { "FN", (n, at, yaw, label) => UpgradePieceAt(UpgradePiece.Kind.FerryNail, at, yaw).gameObject },
            { "HB", (n, at, yaw, label) => UpgradePieceAt(UpgradePiece.Kind.HeldBreath, at, yaw).gameObject },
            { "EM", (n, at, yaw, label) => EmberAt(at, yaw) },
            // Provisions lying about (one each; "2"..."9" in the label for more).
            { "PP", (n, at, yaw, label) => ProvisionAt("pitch_pot", Count(label), at, yaw).gameObject },
            { "ET", (n, at, yaw, label) => ProvisionAt("ember_tar", Count(label), at, yaw).gameObject },
            { "WB", (n, at, yaw, label) => ProvisionAt("way_back", Count(label), at, yaw).gameObject },
            { "BR", (n, at, yaw, label) => ProvisionAt("warm_broth", Count(label), at, yaw).gameObject },
            { "RT", (n, at, yaw, label) => ProvisionAt("bitter_root", Count(label), at, yaw).gameObject },
            { "SS", (n, at, yaw, label) => ProvisionAt("sodden_sack", Count(label), at, yaw).gameObject },
        };

    static int Count(string label)
    {
        foreach (char c in label ?? "")
            if (c >= '2' && c <= '9')
                return c - '0';
        return 1;
    }

    // An Ember (one more Healing charge, for good), as the Drowned City's Hook islet has it.
    static GameObject EmberAt(Vector3 at, float yaw)
    {
        var ember = Place("Environment/charge_ember", at, yaw);
        ember.name = "Healing Charge Piece";
        ember.AddComponent<ChargePiece>();
        var glow = ember.AddComponent<PickupGlow>();
        glow.tier = PickupGlow.Tier.Item;
        glow.colour = LanternLight;
        glow.height = 1.0f;
        return ember;
    }

    // The model that stands for a code in the level editor (its palette's picture, the ghost while placing): the thing
    // itself where it's one model (a creature's generated body, a lamp), else the nearest thing to it.
    public static readonly Dictionary<string, string> PieceModels = new Dictionary<string, string>
    {
        { "MP", "Environment/hub_gen_mooring_post" }, { "LT", "Environment/hub_gen_lamp" }, { "BN", "Environment/hub_bench" },
        { "SM", "Environment/hub_gen_smithy" }, { "RU", "Environment/hub_ruins_house_a" }, { "RW", "Environment/ruined_wall_long" },
        { "FIRE", "Environment/hub_gen_fire_pit" }, { "HP", "Environment/hub_gen_hook_post" }, { "RK", "Environment/hub_gen_boulder" },
        { "CG", "Environment/hub_ruins_cage" }, { "WRK", "Environment/hub_gen_wreck" }, { "MK", "Environment/hub_ruins_great_oar" },
        { "ME", "Characters/style_test_merchant4_gen" }, { "HUT", "Environment/ferryman_hut_ground" }, { "DK", "Environment/jetty_landing" },
        { "BOAT", "Environment/boat_gen" },
        { "LA", "Characters/laden_gen" }, { "AR", "Characters/laden_archer_gen" }, { "CL", "Characters/clinger_gen" },
        { "DR", "Characters/drowned_gen" }, { "MO", "Characters/moth_gen" }, { "GL", "Characters/gleaner_gen" },
        { "TH", "Characters/thresher_gen" }, { "PU", "Characters/punctual_gen" }, { "WO", "Characters/wound_gen" },
        { "KE", "Characters/keener_gen" }, { "MRN", "Characters/mourner_gen" }, { "UNP", "Characters/unparted_gen" },
        { "KP", "Characters/kept_gen" },
        { "WS", "Environment/upgrade_piece_warm_stone" }, { "FN", "Environment/upgrade_piece_ferry_nail" },
        { "HB", "Environment/upgrade_piece_held_breath" }, { "EM", "Environment/charge_ember" },
        { "PP", "Environment/provision_pitch_pot" }, { "ET", "Environment/provision_ember_tar" }, { "WB", "Environment/provision_way_back" },
        { "BR", "Environment/provision_warm_broth" }, { "RT", "Environment/provision_bitter_root" }, { "SS", "Environment/provision_sodden_sack" },
    };

    // A model as the builder places it, painted if it's a generated one (its texture made): for the level editor's
    // thumbnails and ghosts, and a prop placed in it. Null if there's no such model.
    public static GameObject LevelEditorModel(string model, Vector3 at, float yaw)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(Models + model + ".fbx") == null)
            return null;
        var go = PlaceModel(model, at, yaw);
        string texture = System.IO.Path.GetFileName(model);
        if (AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Textures/{texture}.png") != null)
            PaintGenerated(go, texture);
        return go;
    }

    // The levels the Unity level editor can open: each its file's name, its scene, its builder.
    public static readonly (string level, string scene, Action build)[] EditableLevels =
    {
        ("the_hub", "Assets/_Project/Scenes/Lab_HubLayout.unity", BuildHubLayoutLabFromCommandLine),
        ("the_hold_spiral", "Assets/_Project/Scenes/Lab_HoldLayout.unity", BuildHoldLayoutLabFromCommandLine),
    };

    // What grows each level's ground from its floors and terrain stamps (a model script, run in Blender headless: the
    // level editor's Regrow), and the model it makes (re-imported before the rebuild).
    // `stamps`: whether the grower reads the file's terrain stamps (the Hold's cave doesn't: its floor is flat stone).
    public static readonly Dictionary<string, (string script, string model, bool stamps)> LevelGrowers = new Dictionary<string, (string, string, bool)>
    {
        { "the_hub", ("art/models/environment/hub_drawn.py", "Assets/_Project/Art/Models/Environment/hub_drawn.fbx", true) },
        { "the_hold_spiral", ("art/models/environment/hold_drawn.py", "Assets/_Project/Art/Models/Environment/hold_drawn.fbx", false) },
    };

    // Whether a level's builder builds a code (its own handling or the generic pieces): the editor marks the others.
    public static bool LevelBuilds(string level, string code) =>
        level == HoldLevelName ? HoldOwnCodes.Contains(code) || GenericPieces.ContainsKey(code) : HubBuilds(code);

    // ---- What every level's builder shares (the map editor's, 2026-11-30)

    // A marker's entry: an object at its place holding what's built for it, so the editor moves it as one.
    // `yaw`: the yaw it was built with (NaN: its pieces face ways of their own, it's moved, not turned); `derived`: the
    // builder worked the yaw out (the file has none).
    static Transform LevelEntryAt(Transform root, string level, string id, string code, string label, Vector3 at, float yaw, bool derived)
    {
        var go = new GameObject($"{code} · {(string.IsNullOrEmpty(label) ? id : label)}");
        go.transform.position = at;
        go.transform.SetParent(root, true);
        var entry = go.AddComponent<LevelEntry>();
        entry.level = level;
        entry.id = id;
        entry.kind = "marker";
        entry.code = code;
        entry.label = label;
        entry.builtYaw = yaw;
        entry.derivedYaw = derived;
        entry.turnAtBuild = 0f;
        return go.transform;
    }

    // A marker whose pieces are worked out from it by the level's grower (an eye set into the nearest wall, a Kept torn
    // out of it, a gate across the way): a handle at the marker's own place, labelled in the Scene view (and clickable
    // there); moved, the grower puts its pieces anew (Regrow). Nothing in the game.
    static Transform LevelHandleAt(Transform root, string level, string id, string code, string label, Vector3 at)
    {
        var handle = LevelEntryAt(root, level, id, code, label, at, float.NaN, true);
        handle.name = $"◇ {code} · {(string.IsNullOrEmpty(label) ? id : label)}";
        var icon = EditorGUIUtility.IconContent("sv_label_5").image as Texture2D;
        if (icon != null)
            EditorGUIUtility.SetIconForObject(handle.gameObject, icon);
        return handle;
    }

    // The level file's props: anything placed freely, a model where the file says, its yaw and scale its own; set on
    // whatever's under it where no height's given. Painted if it's a generated model (its texture made).
    sealed class LevelProp { public string id, model; public float e, n, u, yaw, scale = 1f; public bool hasU; }

    static List<LevelProp> LevelProps(string level)
    {
        var file = LevelFile.Load(level);
        return file.Props.OfType<Newtonsoft.Json.Linq.JObject>().Select(p => new LevelProp
        {
            id = (string)p["id"], model = (string)p["model"], e = (float?)p["e"] ?? 0f, n = (float?)p["n"] ?? 0f,
            hasU = p["u"] != null, u = (float?)p["u"] ?? 0f, yaw = (float?)p["yaw"] ?? 0f, scale = (float?)p["scale"] ?? 1f,
        }).Where(p => !string.IsNullOrEmpty(p.model)).ToList();
    }

    static void PlaceLevelProps(string level, Transform root)
    {
        Physics.SyncTransforms();
        foreach (var prop in LevelProps(level))
        {
            float u = prop.hasU ? prop.u : (Physics.Raycast(new Vector3(prop.e, 40f, prop.n), Vector3.down, out var propGround, 80f) ? propGround.point.y : 0f);
            var go = new GameObject($"Prop · {prop.model.Split('/').Last()}");
            go.transform.position = new Vector3(prop.e, u, prop.n);
            go.transform.SetParent(root, true);
            var entry = go.AddComponent<LevelEntry>();
            entry.level = level;
            entry.id = prop.id;
            entry.kind = "prop";
            entry.code = prop.model;
            entry.builtYaw = prop.yaw;
            if (AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Art/Models/{prop.model}.fbx") == null)
            {
                Debug.LogWarning($"[MainSceneBuilder] prop {prop.id}: no model Art/Models/{prop.model}.fbx");
                continue;
            }
            var model = Place(prop.model, go.transform.position, prop.yaw);
            string texture = prop.model.Split('/').Last();
            if (AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Textures/{texture}.png") != null)
                PaintGenerated(model, texture);
            model.transform.SetParent(go.transform, true);
            if (prop.scale > 0f && !Mathf.Approximately(prop.scale, 1f))
                go.transform.localScale = Vector3.one * prop.scale;
            Static(go);
        }
    }

    // Whether a code is built in this level (by its builder's own handling or the generic pieces): the editor shows the
    // others as "not built here yet".
    public static bool HubBuilds(string code) => HubOwnCodes.Contains(code) || GenericPieces.ContainsKey(code);
    static readonly HashSet<string> HubOwnCodes = new HashSet<string>
        { "HUT", "MP", "LT", "BN", "SM", "RU", "RW", "FIRE", "HP", "WS", "RK", "ME", "CG", "AR", "LA", "WRK", "MK", "DK", "BOAT" };
}
