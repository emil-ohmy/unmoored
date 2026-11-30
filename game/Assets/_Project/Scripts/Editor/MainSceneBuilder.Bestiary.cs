using System.Collections.Generic;
using System.Linq;
using MyGame;
using UnityEditor;
using UnityEngine;

// The Bestiary (Lab_Bestiary): the meta lab, every creature in one place, fought one at a time. A wide stone floor in
// the water; every Soured stands on a plinth in an arc along its north rim (nothing tall south: the camera looks north),
// in its idle, facing the middle. Walk up to one and "Fight" (BestiaryStatue): one of it is set down in the middle of
// the floor, facing you, whatever you were fighting gone, you made whole. The Drowned comes up in the water nearest
// you. A Mooring post by the start (die, and you wake there, the foe back where it was set down). Nothing saved.
// The Bosses (and the Widow, the Watchman) are fought in their own arenas: not here.
//   Assets menu > MyGame > Build Lab (Bestiary), or MainSceneBuilder.BuildBestiaryFromCommandLine
public static partial class MainSceneBuilder
{
    const string BestiaryPath = "Assets/_Project/Scenes/Lab_Bestiary.unity";

    [MenuItem("Assets/MyGame/Build Lab (Bestiary)")]
    static void BuildBestiaryFromMenu()
    {
        if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        BuildBestiary();
    }

    public static void BuildBestiaryFromCommandLine() => BuildBestiary();

    // West to east along the rim: (the spawner's kind, the model on the plinth, its name).
    static readonly (string kind, string model, string title)[] BestiaryOrder =
    {
        ("The Kept", "kept", "The Kept"),
        ("The Mourner", "mourner", "The Mourner"),
        ("Laden", "laden", "Laden"),
        ("Laden archer", "laden_archer", "Laden archer"),
        ("Clinger", "clinger", "Clinger"),
        ("Drowned", "drowned", "Drowned"),
        ("The Unparted", "unparted", "The Unparted"),
        ("Moths", "moth", "Moths"),
        ("Gleaner", "gleaner", "Gleaner"),
        ("Thresher", "thresher", "Thresher"),
        ("Punctual", "punctual", "Punctual"),
        ("Wound", "wound", "Wound"),
        ("Keener", "keener", "Keener"),
    };

    // The Bosses, in the row behind: (where its fight is, the model, its name). The First of the Kept (the Hold's Boss)
    // leads the row, fought here, in the arena (held where it's set down, as against its wall); the one after it takes
    // you to it in its chamber, the Hold level.
    const string FirstKeptKind = "The First of the Kept";
    static readonly (BestiaryTrip.Boss boss, string model, string title)[] BestiaryBosses =
    {
        (BestiaryTrip.Boss.TheHold, "first_kept", FirstKeptKind),
        (BestiaryTrip.Boss.TheHold, "first_kept", "The First of the Kept, in the Hold"),   // (its chamber in the level)
        (BestiaryTrip.Boss.Anchoress, "anchoress", "The Antediluvian Anchoress"),
        (BestiaryTrip.Boss.Watchman, "watchman", "The Watchman"),
        (BestiaryTrip.Boss.FatherMoth, "father_moth", "Father Moth"),
        (BestiaryTrip.Boss.Widow, "widow", "The Widow Hale"),
        (BestiaryTrip.Boss.TheHourRunning, "the_hour", "The One Who Waits"),
    };

    static void BuildBestiary()
    {
        var centre = new Vector3(0f, QuayTop, 2f);
        var scene = BeginScene(new Vector3(0f, 0f, 4f));
        var root = new GameObject("The Bestiary").transform;

        var stone = GeneratedMaterial("M_BestiaryStone", "MyGame/Toon");
        stone.SetColor("_BaseColor", Hex("#4b4846"));
        EditorUtility.SetDirty(stone);
        var ring = GeneratedMaterial("M_BestiaryRing", "MyGame/Toon");
        ring.SetColor("_BaseColor", Hex("#3a3735"));
        EditorUtility.SetDirty(ring);
        var plinthStone = GeneratedMaterial("M_BestiaryPlinth", "MyGame/Toon");
        plinthStone.SetColor("_BaseColor", Hex("#7c766d"));
        EditorUtility.SetDirty(plinthStone);

        // The kinds the statues set down: the Drowned City lab's, and the Hold's.
        var spawner = LabTemplates();
        GameObject Template(GameObject go)
        {
            go.transform.SetParent(spawner.transform, true);
            foreach (var soured in go.GetComponentsInChildren<Soured>(true))
                if (soured.droppedLantern != null)
                {
                    soured.droppedLantern.transform.SetParent(spawner.transform, true);
                    soured.droppedLantern.gameObject.SetActive(false);
                }
            go.SetActive(false);
            return go;
        }
        var off = new Vector3(0f, QuayTop, -60f);
        var kept = Template(Kept("The Kept", off, off, 0).gameObject);
        var mourner = Template(Mourner("The Mourner", off, 0f).gameObject);
        var firstKept = Template(FirstKeptBoss("The First of the Kept", off, 0f).gameObject);
        spawner.kinds = spawner.kinds.Concat(new[]
        {
            new LabSpawner.Kind { name = "The Kept", template = kept },
            new LabSpawner.Kind { name = "The Mourner", template = mourner },
            new LabSpawner.Kind { name = FirstKeptKind, template = firstKept },
        }).ToArray();
        spawner.followRange = 60f;

        // A model as a statue: on its plinth (raised `plinthHeight`), facing `yaw`, scaled down to `maxHeight` if taller,
        // in its idle; walking up to it, "Fight".
        (GameObject go, float radius, float height) Model(string model, string title, float maxHeight)
        {
            var go = Place("Characters/" + model, Vector3.zero, 0f);
            go.name = title;
            foreach (var c in go.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(c);
            Bounds Measure()
            {
                var b = new Bounds(go.transform.position, Vector3.zero);
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                    b.Encapsulate(r.bounds);
                return b;
            }
            var bounds = Measure();
            float tall = Mathf.Max(bounds.max.y, bounds.size.x * 0.75f); // (a wide one, too: the Hold is all arms)
            if (tall > maxHeight)
            {
                go.transform.localScale *= maxHeight / tall;
                bounds = Measure();
            }
            float radius = Mathf.Clamp(Mathf.Max(bounds.extents.x, bounds.extents.z), 0.6f, 3f);
            return (go, radius, Mathf.Max(1f, bounds.max.y));
        }
        BestiaryStatue Stand(GameObject go, float radius, float height, string title, Vector3 at, float yaw, float plinthHeight, float lift)
        {
            go.transform.position = at + Vector3.up * (plinthHeight + lift);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * go.transform.rotation;
            go.transform.SetParent(root, true);
            var plinth = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            plinth.name = $"Plinth ({title})";
            Object.DestroyImmediate(plinth.GetComponent<Collider>());
            plinth.transform.SetParent(root, true);
            float width = Mathf.Min(radius, 2.4f) * 2f + 0.5f;
            plinth.transform.position = at + Vector3.up * (plinthHeight / 2f);
            plinth.transform.localScale = new Vector3(width, plinthHeight / 2f, width);
            plinth.GetComponent<MeshRenderer>().sharedMaterial = plinthStone;
            var block = plinth.AddComponent<BoxCollider>(); // (stand before it, not on it)
            block.size = new Vector3(0.9f, 2f / Mathf.Max(0.15f, plinthHeight / 2f), 0.9f);
            var statue = plinth.AddComponent<BestiaryStatue>();
            statue.spawner = spawner;
            statue.title = title;
            statue.model = go.GetComponentInChildren<Animation>();
            statue.interactRadius = Mathf.Min(radius, 2.4f) + 1.4f;
            Vector3 toward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            var key = PointLight(root, at + toward * 2f + Vector3.up * (plinthHeight + Mathf.Min(height, 5f) + 1.5f),
                Mathf.Max(9f, height * 2.5f), 3.2f, Hex("#ffe8c8"));
            key.shadows = LightShadows.None;
            return statue;
        }

        // The Soured: along an arc round the middle, north of it, spaced by their size.
        var statues = new List<(GameObject go, float radius, float height, string kind, string title, string model)>();
        foreach (var (kind, model, title) in BestiaryOrder)
        {
            if (!spawner.kinds.Any(k => k.name == kind))
            {
                Debug.LogWarning($"[Bestiary] no kind {kind}");
                continue;
            }
            var m = Model(model, title, 4f);
            statues.Add((m.go, m.radius, m.height, kind, title, model));
        }
        const float gap = 1.8f; // (room to walk between them, to the Bosses behind)
        float span = statues.Sum(s => 2f * s.radius + gap) - gap;
        float arc = 13f;
        arc = Mathf.Max(arc, span / (200f * Mathf.Deg2Rad)); // (never round further than east and west of the middle)
        float along = -span / 2f;
        foreach (var s in statues)
        {
            along += s.radius;
            float angle = along / arc; // (radians from north, east positive)
            along += s.radius + gap;
            var at = centre + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * arc;
            float yaw = Mathf.Atan2(centre.x - at.x, centre.z - at.z) * Mathf.Rad2Deg; // (facing the middle)
            Stand(s.go, s.radius, s.height, s.title, at, yaw, 0.3f, s.model == "moth" ? 1.4f : 0f).kind = s.kind;
        }

        // The Bosses (and the minibosses fought in an arena of their own): statues on tall plinths in a row behind,
        // facing south; "Fight" takes you to their arena (BestiaryTrip).
        var bosses = BestiaryBosses.Select(b => (b, m: Model(b.model, b.title, 4.5f))).ToList();
        float row = centre.z + arc + 7f, rowSpan = bosses.Sum(b => 2f * b.m.radius + 2.5f) - 2.5f, x = -rowSpan / 2f;
        foreach (var (b, m) in bosses)
        {
            x += m.radius;
            var statue = Stand(m.go, m.radius, m.height, b.title, new Vector3(x, QuayTop, row), 180f, 0.8f, b.model == "the_hour" ? 1.2f : 0f);
            if (b.title == FirstKeptKind)
                statue.kind = FirstKeptKind;   // (set down here, in the arena)
            else
            {
                statue.trip = true;
                statue.tripTo = b.boss;
            }
            x += m.radius + 2.5f;
        }
        var middle = new GameObject("Arena Centre").transform;
        middle.SetParent(root, true);
        middle.position = centre;
        foreach (var statue in root.GetComponentsInChildren<BestiaryStatue>())
            statue.arenaCentre = middle;

        // The floor: a wide flagged square in the water, the fighting ring marked out in the middle.
        float halfWide = Mathf.Max(arc + 6f, rowSpan / 2f + 4f);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Floor";
        floor.transform.SetParent(root, true);
        float north = row + 5f, south = centre.z - 15f;
        floor.transform.position = new Vector3(0f, QuayTop - 1.5f, (north + south) / 2f);
        floor.transform.localScale = new Vector3(halfWide * 2f, 3f, north - south);
        floor.GetComponent<MeshRenderer>().sharedMaterial = stone;
        var marked = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        marked.name = "The Ring";
        Object.DestroyImmediate(marked.GetComponent<Collider>());
        marked.transform.SetParent(root, true);
        marked.transform.position = centre + Vector3.up * 0.005f;
        marked.transform.localScale = new Vector3(18f, 0.005f, 18f);
        marked.GetComponent<MeshRenderer>().sharedMaterial = ring;

        // Fire round the rim, east, west and behind the statues; a pale light over the middle.
        foreach (var p in new[] { new Vector3(-halfWide + 1f, 0f, south + 2f), new Vector3(halfWide - 1f, 0f, south + 2f),
                                  new Vector3(-halfWide + 1f, 0f, centre.z + 2f), new Vector3(halfWide - 1f, 0f, centre.z + 2f),
                                  new Vector3(-halfWide + 1f, 0f, north - 1f), new Vector3(halfWide - 1f, 0f, north - 1f) })
            Torch(new Vector3(p.x, QuayTop, p.z));
        var over = PointLight(root, centre + Vector3.up * 8f, 24f, 3.5f, Hex("#cfd8ff"));
        over.shadows = LightShadows.Soft;

        MooringPostAt(new Vector3(-4.5f, QuayTop, south + 3.5f), 0f);
        // The Tester's Post beside it (the labs': make yourself stronger, any Charm, the abilities, a full Satchel; and the
        // Spawn page, any Soured in any number), and a readout of the numbers.
        var tester = TesterPostAt(new Vector3(-2.0f, QuayTop, south + 2.9f), 20f);
        tester.spawner = spawner;
        var readout = new GameObject("Lab Readout").AddComponent<LabReadout>();
        readout.font = AssetDatabase.LoadAssetAtPath<Font>(Fonts + "IMFellEnglish-Regular.ttf");
        tester.readout = readout;
        var start = new GameObject("Start Point").transform;
        start.position = new Vector3(0f, QuayTop, south + 4f);
        var entrance = new GameObject("Area Entrance").AddComponent<AreaEntrance>();
        entrance.transform.position = start.position + Vector3.up;
        entrance.areaName = "The Bestiary";
        var apprentice = Apprentice(start.position);
        apprentice.GetComponent<Equipment>().startingCharms = new[] { Charm.TestersKnot.Id };

        FinishScene(scene, BestiaryPath, start, apprentice, "music_drowned_dark");
    }
}
