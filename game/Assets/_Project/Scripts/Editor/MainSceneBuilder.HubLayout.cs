using System.Collections.Generic;
using System.IO;
using System.Linq;
using MyGame;
using UnityEditor;
using UnityEngine;

// The Hub, the level (Build Lab (The Hub, the level)): from Levels/the_hub.json (the level editor's), ~600 x 600 m of
// still black water and islands, rowed freely; built in increments (the user's, 2026-11-18). This one: where you
// begin (the Ferryman's isle: you come up out of the Hold through the trapdoor in his hut's floor; his boat at the end
// of his jetty), the respite (a hamlet in ruins, empty, on its own island: its lantern on the old square is the Mooring
// post, the street lamps round it kindle with it) and the merchant's rescue (his boat wrecked on a bare islet far out
// his lamp guttering there, the Drowned circling it: MerchantRescue).
// hub_drawn.py grows the islands round the level's floors and writes where everything went (the growing things, the
// worn ways, each marker's ground height, the jetties and landings) to the_hub.spots.json; this places it all.
public static partial class MainSceneBuilder
{
    const string HubLayoutPath = "Assets/_Project/Scenes/Lab_HubLayout.unity";
    const string HubLevelPath = "Assets/_Project/Levels/the_hub.json";
    const string HubSpotsPath = "Assets/_Project/Levels/the_hub.spots.json";

    // The Hub's dusk (Lab_Hub's), the mist further off: it's open water, and the camera pulls back over the boat.
    static readonly AreaNight HubWideNight = new AreaNight
    {
        volume = "HubLevelVolume", moon = Hex("#c3cde6"), moonIntensity = 0.65f, moonAngles = new Vector3(32f, -40f, 0f), shadowStrength = 0.7f,
        sky = Hex("#4d587e"), equator = Hex("#3a3f56"), ground = Hex("#16171d"),
        fog = Hex("#20253a"), fogStart = 30f, fogEnd = 82f,
        saturation = 6f, contrast = 10f, exposure = 0.45f, vignette = 0.3f, grain = 0.22f, filter = Hex("#fff2e2"),
    };

    [System.Serializable] sealed class HubSpots { public HubIsland[] islands; public HubMark[] markers; public HubJetty[] jetties; public HubLanding[] docks; public HubGrowth[] growth; public HubChart chart; }
    [System.Serializable] sealed class HubChart { public float[] rect; public float px, ring, far; public HubChartIsland[] islands; }
    [System.Serializable] sealed class HubChartIsland { public int id; public string name, place; public float e, n, r; }
    [System.Serializable] sealed class HubIsland { public string name; public float[] box; public bool rocky; }
    [System.Serializable] sealed class HubMark { public string code, label; public float e, n, u; public bool water; }
    [System.Serializable] sealed class HubJetty { public float[] start, end; public float width; public int pieces, side; public string place; }
    [System.Serializable] sealed class HubLanding { public float e, n; public float[] ashore; }
    [System.Serializable] sealed class HubGrowth { public string m; public float e, n, u, yaw, s; }
    [System.Serializable] sealed class HubLevel { public HubMark[] markers; }

    [MenuItem("Assets/MyGame/Build Lab (The Hub, the level)")]
    static void BuildHubLayoutLabFromMenu()
    {
        if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        BuildHubLayoutLab();
    }

    public static void BuildHubLayoutLabFromCommandLine() => BuildHubLayoutLab();

    static void BuildHubLayoutLab()
    {
        var spots = JsonUtility.FromJson<HubSpots>(File.ReadAllText(HubSpotsPath));
        var levelMarks = JsonUtility.FromJson<HubLevel>(File.ReadAllText(HubLevelPath)).markers;
        var scene = BeginScene(Vector3.zero, HubWideNight);
        // The water: Lab_Hub's still black mirror, wide (it goes with the camera: WaterFollow).
        var water = GameObject.Find("Water");
        var still = GeneratedMaterial("M_HubWater", "MyGame/Water");
        still.SetColor("_DeepColor", Hex("#080f16"));
        still.SetColor("_ShallowColor", Hex("#13232b"));
        still.SetColor("_FoamColor", Hex("#7f8c90"));
        still.SetFloat("_WaveHeight", 0.012f);
        still.SetFloat("_WaveLength", 5f);
        still.SetFloat("_WaveSpeed", 0.35f);
        still.SetFloat("_FoamDistance", 0.15f);
        EditorUtility.SetDirty(still);
        water.GetComponent<MeshRenderer>().sharedMaterial = still;
        water.GetComponent<MeshFilter>().sharedMesh = WideWaterGrid(220f, 1f);
        water.AddComponent<WaterFollow>().step = 4f;

        var root = new GameObject("The Hub").transform;
        var ground = Place("Environment/hub_drawn", Vector3.zero, 0f);
        ground.name = "The Islands (hub_drawn)";
        ground.transform.SetParent(root, true);
        Static(ground);

        Vector3 At(HubMark m, float lift = 0f) => new Vector3(m.e, m.u + lift, m.n);
        IEnumerable<HubMark> Marks(string code) => spots.markers.Where(m => m.code == code);
        bool Says(HubMark m, string word) => (m.label ?? "").IndexOf(word, System.StringComparison.OrdinalIgnoreCase) >= 0;
        HubMark Nearest(string code, Vector3 to) => Marks(code).OrderBy(m => (new Vector2(m.e, m.n) - new Vector2(to.x, to.z)).sqrMagnitude).FirstOrDefault();

        // ---- The Ferryman's isle: his hut (you come up through its trapdoor), his jetty, his boat.
        var hutMark = Marks("HUT").First();
        Vector3 hut = At(hutMark);
        HubHutWithin(root, hut);
        var start = new GameObject("Start Point").transform;
        start.position = hut + new Vector3(1.2f, HubHutFloor, -0.55f); // (beside the trapdoor you've just come up through)
        var isle = new GameObject("Area Entrance (the Ferryman's isle)").AddComponent<AreaEntrance>();
        isle.transform.position = hut + new Vector3(0f, 1f, -3.5f); // (as you come out of his door)
        isle.areaName = "The Ferryman's Isle";
        isle.size = new Vector3(4f, 4f, 2f);

        // His jetty and every other landing's stage: planks out to deep water, a dock alongside the landing at the end
        // (the boat moors on its deeper side), a bell there to call the boat.
        Boat boat = null;
        Dock respiteDock = null, rockDock = null;
        var docks = new List<Dock>();
        Vector3 head = Vector3.zero, along = Vector3.forward;
        foreach (var j in spots.jetties.OrderBy(j => j.place == "ferryman" ? 0 : 1))
        {
            Vector3 from = new Vector3(j.start[0], QuayTop - 0.03f, j.start[1]);
            Vector3 to = new Vector3(j.end[0], QuayTop - 0.03f, j.end[1]);
            Vector3 dir = (to - from).normalized;
            if (j.pieces > 0)
                Boardwalk(from, dir, j.pieces);
            Vector3 landing = from + dir * (Segment * j.pieces);
            float yaw = Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg; // (the jetty's models run south at 0)
            var stage = Place("Environment/jetty_landing", landing, yaw);
            stage.transform.SetParent(root, true);
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 middle = landing + turn * new Vector3(0f, 0.03f, -1.6f);
            Vector3 mooring = middle + turn * new Vector3(2.55f * j.side, 0f, 0f) + Vector3.up * (-0.12f - QuayTop);
            Vector3 ashore = middle + turn * new Vector3(1.15f * j.side, 0f, 0.4f);
            float bow = yaw + 180f - 6f * j.side; // (alongside, its bow out to sea)
            Dock dock;
            if (j.place == "ferryman")
            {
                head = from;
                along = dir;
                boat = BoatAt(mooring, bow, ashore);
                boat.home.displayName = "the Ferryman's jetty";
                // The water you can row: round the islands built so far (their boxes hold the shores and a margin), no
                // further: past it there's only mist (the user: "a lot of rowing through nothing").
                float e0 = spots.islands.Min(i => i.box[0]), e1 = spots.islands.Max(i => i.box[1]);
                float n0 = spots.islands.Min(i => i.box[2]), n1 = spots.islands.Max(i => i.box[3]);
                boat.lagoon = Rect.MinMaxRect(e0 - 4f, n0 - 4f, e1 + 4f, n1 + 4f);
                boat.maxSpeed = 5f;            // (open water)
                boat.rowingZoom = 1.35f;
                boat.leadSeconds = 1.6f;       // (the camera looks ahead of the bow, whichever way it goes)
                dock = boat.home;
            }
            else
            {
                dock = DockAt(j.place == "rock" ? "the merchant's rock" : "the respite", mooring, bow, ashore, false);
                if (j.place == "rock")
                    rockDock = dock;
                else
                    respiteDock = dock;
            }
            docks.Add(dock);
            DockBellAt(dock, boat, middle + turn * new Vector3(-1.25f * j.side, 0f, -1.0f), yaw - 90f * j.side);
        }
        foreach (var bell in Object.FindObjectsByType<DockBell>(FindObjectsInactive.Include))
            bell.boat = boat; // (the stages laid before the boat was: none, but all ring for it)
        boat.docks = docks.ToArray();
        if (respiteDock != null)
        {
            var hamlet = new GameObject("Area Entrance (the respite)").AddComponent<AreaEntrance>();
            hamlet.transform.position = respiteDock.ashore.position + Vector3.up;
            hamlet.areaName = "The Waiting Hamlet";
            hamlet.size = new Vector3(14f, 4f, 10f);
        }

        // ---- The respite: the lantern on the old square (the Mooring post, on its dais), the lamps lit with it, the
        // bench, the ruins, the fallen walls.
        MooringPost post = null;
        foreach (var m in Marks("MP"))
        {
            var dais = Place("Environment/hub_ruins_dais", At(m), 0f);
            dais.transform.SetParent(root, true);
            Static(dais);
            post = MooringPostAt(At(m, 0.45f), 180f);
            post.transform.SetParent(root, true);
            post.respawnPoint.position = At(m) + new Vector3(0.6f, 0.02f, -2.7f); // (at the dais's foot, south)
            post.name = "Mooring Post (the respite's lantern)";
            var motes = new GameObject("Motes").AddComponent<Motes>();
            motes.transform.SetParent(post.transform, true);
            motes.transform.position = At(m, 2.4f);
            motes.perSecond = 0.5f;
            motes.colour = new Color(1f, 0.82f, 0.55f, 0.7f);
        }
        foreach (var m in Marks("LT"))
        {
            if (Says(m, "guttering"))
                continue; // (the merchant's lamp: with him)
            var go = Place("Environment/street_lantern", At(m), 180f + Mathf.Repeat(m.e * 13f + m.n * 7f, 30f) - 15f);
            go.transform.SetParent(root, true);
            var light = PointLight(go.transform, GlowCentre(go, "Lantern_Glow"), 6.5f, 2.6f, LanternLight);
            Flicker(light, 0.1f, 5f, 0.01f);
            if (Says(m, "dark") && post != null)
            {
                var lit = go.AddComponent<LitWithPost>();
                lit.post = post;
                lit.lamp = light;
                lit.delay = 0.5f + 0.06f * Vector3.Distance(go.transform.position, post.transform.position); // (spreading out from it)
            }
        }
        foreach (var m in Marks("BN"))
            Place("Environment/hub_bench", At(m), 180f + 15f).transform.SetParent(root, true);
        int houses = 0;
        foreach (var m in Marks("RU"))
        {
            string kind = Says(m, "chapel") ? "chapel" : Says(m, "boathouse") ? "boathouse" : Says(m, "storehouse") ? "storehouse"
                : (houses++ % 2 == 0 ? "house_a" : "house_b");
            var ruin = Place("Environment/hub_ruins_" + kind, At(m), Mathf.Repeat(m.e * 3f + m.n * 5f, 10f) - 5f);
            ruin.name = $"Ruin ({m.label})";
            ruin.transform.SetParent(root, true);
            // What lies about in it (fallen beams, roof planks, rubble) is walked through: only its walls stop you
            // (a caved-in roof made wedges you could get into and not out of).
            foreach (var loose in ruin.GetComponentsInChildren<Transform>().Where(t => t.name.EndsWith("Loose")).ToArray())
            {
                foreach (var c in loose.GetComponentsInChildren<Collider>())
                    Object.DestroyImmediate(c);
                loose.gameObject.AddComponent<NavMeshIgnore>();
            }
            Static(ruin);
        }
        foreach (var m in Marks("RW"))
        {
            var wall = Place("Environment/ruined_wall_" + (Mathf.Repeat(m.e, 2f) < 1f ? "long" : "short"), At(m), Mathf.Repeat(m.e * 17f + m.n * 11f, 180f));
            wall.transform.SetParent(root, true);
            Static(wall);
        }

        // ---- The merchant: caged on his rock by the Laden (his wreck, his lamp, a Laden and an archer guarding him), and
        // at the storehouse once he's rowed home (his shop, hidden till then).
        var stranded = Marks("ME").FirstOrDefault(m => Says(m, "caged") || Says(m, "stranded"));
        var home = Marks("ME").FirstOrDefault(m => m != stranded);
        if (stranded != null)
        {
            bool Near(HubMark m) => Vector2.Distance(new Vector2(m.e, m.n), new Vector2(stranded.e, stranded.n)) < 15f;
            var guards = Marks("LA").Concat(Marks("AR")).Where(Near);
            var rescue = MerchantRescueAt(root, stranded, home, boat, rockDock, respiteDock, guards, Marks("CG").FirstOrDefault(Near));
            foreach (var w in Marks("WRK"))
            {
                var wreck = Place("Environment/hub_ruins_wreck", At(w, -0.25f), Mathf.Atan2(stranded.e - w.e, stranded.n - w.n) * Mathf.Rad2Deg + 70f);
                wreck.transform.SetParent(rescue.transform, true);
            }
            foreach (var m in Marks("LT").Where(l => Says(l, "guttering")))
            {
                var lamp = Place("Environment/boat_lantern", At(m), 140f);
                lamp.name = "His Lamp (guttering)";
                lamp.transform.SetParent(rescue.transform, true);
                foreach (var c in lamp.GetComponentsInChildren<Collider>())
                    Object.DestroyImmediate(c);
                Vector3 glass = GlowCentre(lamp, "BoatLantern_Glow");
                Flicker(PointLight(lamp.transform, glass, 7f, 2.6f, LanternLight), 0.45f, 3f, 0.03f); // (guttering)
            }
        }
        foreach (var m in Marks("RK"))
        {
            var rock = Place("Environment/rock_" + "abc"[Mathf.Abs((int)(m.e * 7 + m.n * 3)) % 3], new Vector3(m.e, m.water ? -0.25f : m.u - 0.15f, m.n), Mathf.Repeat(m.e * 29f + m.n * 13f, 360f));
            rock.transform.localScale *= m.water ? 2.4f : 1.5f;
            rock.transform.SetParent(root, true);
        }

        // ---- The landmark: the colossal oar standing out of the water (it isn't on an island: from the level itself).
        foreach (var m in levelMarks.Where(m => m.code == "MK"))
        {
            var oar = Place("Environment/hub_ruins_great_oar", new Vector3(m.e, 0f, m.n), 15f);
            oar.name = "The Colossal Oar";
            oar.transform.SetParent(root, true);
            foreach (var r in levelMarks.Where(r => r.code == "RK" && Vector2.Distance(new Vector2(r.e, r.n), new Vector2(m.e, m.n)) < 12f))
            {
                var rock = Place("Environment/rock_" + "abc"[Mathf.Abs((int)(r.e * 7 + r.n * 3)) % 3], new Vector3(r.e, -0.3f, r.n), Mathf.Repeat(r.e * 29f, 360f));
                rock.transform.localScale *= 2.6f;
                rock.transform.SetParent(oar.transform, true);
            }
        }

        // ---- What grows (and the shore's rocks): walked through, all but the trees' trunks and the rocks.
        // Trees, dead trees and stumps are solid (a trunk to walk round); the low growth is walked through and moves:
        // it leans in the wind and bends away from you and the boat (FoliageSway), so it isn't static.
        var growing = new GameObject("What Grows").transform;
        growing.SetParent(root, true);
        var sway = growing.gameObject.AddComponent<FoliageSway>();
        sway.brush = Clips("foliage_brush");
        var plants = new System.Collections.Generic.List<FoliageSway.Plant>();
        foreach (var g in spots.growth)
        {
            bool rock = g.m.StartsWith("rock_");
            var go = Place(rock ? "Environment/" + g.m : "Environment/hub_foliage_" + g.m, new Vector3(g.e, g.u, g.n), g.yaw);
            go.transform.localScale *= g.s;
            go.transform.SetParent(growing, true);
            bool moves = false;
            if (!rock)
            {
                foreach (var c in go.GetComponentsInChildren<Collider>())
                    Object.DestroyImmediate(c);
                if (g.m == "willow" || g.m == "cypress" || g.m == "dead" || g.m == "stump")
                {
                    var trunk = go.AddComponent<CapsuleCollider>();
                    float radius = g.m == "willow" ? 0.4f : g.m == "stump" ? 0.42f : 0.3f;
                    float height = g.m == "stump" ? 1.1f : 3f;
                    trunk.radius = radius / Mathf.Max(0.01f, go.transform.lossyScale.x);
                    trunk.height = height / Mathf.Max(0.01f, go.transform.lossyScale.y);
                    trunk.center = new Vector3(0f, trunk.height / 2f, 0f);
                    trunk.direction = 1;
                }
                else if (g.m == "pebbles" || g.m == "stones")
                    go.AddComponent<NavMeshIgnore>(); // (stones underfoot: walked over, never moving)
                else
                {
                    go.AddComponent<NavMeshIgnore>();
                    var plant = Swaying(g.m, g.s);
                    plant.t = go.transform;
                    plants.Add(plant);
                    moves = true;
                }
            }
            foreach (var r in go.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = g.m == "grass" || g.m == "poppies" || g.m == "lilies" || g.m == "fern" || g.m == "pebbles" ? UnityEngine.Rendering.ShadowCastingMode.Off : r.shadowCastingMode;
            if (!moves)
                Static(go);
        }
        sway.plants = plants.ToArray();

        // ---- The air: mist lying on the water round each island; the water lapping at its shores.
        foreach (var i in spots.islands)
        {
            Vector3 c = new Vector3((i.box[0] + i.box[1]) / 2f, 0.15f, (i.box[2] + i.box[3]) / 2f);
            HoldMist(root, c, new Vector3(i.box[1] - i.box[0] + 30f, 0.3f, i.box[3] - i.box[2] + 30f));
        }
        foreach (var at in new[] { head + along * 3f, respiteDock != null ? respiteDock.ashore.position : head })
        {
            var lap = new GameObject("The Water Lapping", typeof(AudioSource)).GetComponent<AudioSource>();
            lap.transform.SetParent(root, true);
            lap.transform.position = at;
            lap.clip = Clips("hub_water") is var w1 && w1.Length > 0 ? w1[0] : null;
            lap.loop = true;
            lap.playOnAwake = true;
            lap.spatialBlend = 0.7f;
            lap.rolloffMode = AudioRolloffMode.Linear;
            lap.minDistance = 6f;
            lap.maxDistance = 30f;
            lap.volume = 0.5f;
            lap.dopplerLevel = 0f;
        }

        // ---- The chart you see while rowing (ChartMap): baked by hub_drawn.py with the islands.
        ChartAt(root, spots.chart);

        // ---- The lab's post, by the hut (the Tester's Post: spawn anything, give anything); the Apprentice, in the hut.
        var tester = TesterPostAt(hut + new Vector3(4.2f, 0f, -1.5f), 200f);
        tester.spawner = LabTemplates();
        var apprentice = Apprentice(start.position);
        apprentice.transform.rotation = Quaternion.Euler(0f, 180f, 0f) * apprentice.transform.rotation; // (facing the door)
        var readout = new GameObject("Lab Readout").AddComponent<LabReadout>();
        readout.font = AssetDatabase.LoadAssetAtPath<Font>(Fonts + "IMFellEnglish-Regular.ttf");
        tester.readout = readout;

        FinishScene(scene, HubLayoutPath, start, apprentice, "music_hub");
    }

    static bool Inside(float[] box, float e, float n) => e >= box[0] && e <= box[1] && n >= box[2] && n <= box[3];

    // Marks a built thing static (it never moves): batched with its like.
    // How each kind of low growth moves (FoliageSway): soft stalks bend far and spring back fast, a bush gives a little
    // and slowly; reeds and lilies are pushed by the boat too. `scale` is the plant's size (a bigger bush is reached
    // sooner).
    static FoliageSway.Plant Swaying(string kind, float scale)
    {
        switch (kind)
        {
            case "grass": return new FoliageSway.Plant { reach = 0.4f * scale, bend = 30f, wind = 4f, stiffness = 9f, sound = 0 };
            case "asphodel": return new FoliageSway.Plant { reach = 0.4f * scale, bend = 28f, wind = 5f, stiffness = 8f, sound = 0 };
            case "poppies": return new FoliageSway.Plant { reach = 0.4f * scale, bend = 30f, wind = 5f, stiffness = 9f, sound = 0 };
            case "fern": return new FoliageSway.Plant { reach = 0.45f * scale, bend = 22f, wind = 2.5f, stiffness = 8f, sound = 2 };
            case "bush": return new FoliageSway.Plant { reach = 0.65f * scale, bend = 12f, wind = 1.2f, stiffness = 6f, sound = 1 };
            case "reeds": return new FoliageSway.Plant { reach = 0.45f * scale, bend = 26f, wind = 4f, stiffness = 7f, sound = 3 };
            case "lilies": return new FoliageSway.Plant { reach = 0.6f * scale, bend = 12f, wind = 0.6f, stiffness = 2.5f, sound = -1, drift = true };
            default: return new FoliageSway.Plant { reach = 0.4f * scale, bend = 20f, wind = 3f, stiffness = 8f, sound = 0 };
        }
    }

    const string ChartArt = "Assets/_Project/Art/Textures/hub_chart.png", ChartIds = "Assets/_Project/Art/Textures/hub_chart_ids.png";

    static ChartMap ChartAt(Transform parent, HubChart data)
    {
        // The art: crisp (no compression), no mips (they'd bleed the clear water into the coast); the ids: exact numbers,
        // nearest pixel, read on the CPU too (ChartMap finds the island you're near from them).
        foreach (var (path, ids) in new[] { (ChartArt, false), (ChartIds, true) })
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = ids ? FilterMode.Point : FilterMode.Bilinear;
            importer.sRGBTexture = !ids;
            importer.isReadable = ids;
            importer.alphaIsTransparency = !ids;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
        }
        var go = new GameObject("The Chart (while rowing)");
        go.transform.SetParent(parent, false);
        var chart = go.AddComponent<ChartMap>();
        chart.art = AssetDatabase.LoadAssetAtPath<Texture2D>(ChartArt);
        chart.ids = AssetDatabase.LoadAssetAtPath<Texture2D>(ChartIds);
        chart.material = GeneratedMaterial("M_Chart", "MyGame/Chart");
        chart.chartRect = Rect.MinMaxRect(data.rect[0], data.rect[1], data.rect[2], data.rect[3]);
        chart.far = data.far;
        chart.islands = data.islands.Select(i => new ChartMap.Island { id = i.id, name = i.name, place = i.place, centre = new Vector2(i.e, i.n), radius = i.r }).ToArray();
        chart.titleFont = AssetDatabase.LoadAssetAtPath<Font>(Fonts + "IMFellEnglishSC-Regular.ttf");
        chart.textFont = AssetDatabase.LoadAssetAtPath<Font>(Fonts + "IMFellEnglish-Regular.ttf");
        chart.inked = Clips("chart_ink").FirstOrDefault();
        return chart;
    }

    static void Static(GameObject go)
    {
        foreach (var t in go.GetComponentsInChildren<Transform>(true))
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
    }

    // The merchant's rescue (MerchantRescue): him on his rock, beset; him in the boat's bow; him at the storehouse, his
    // stall set out, selling Pitch Pots and an Ember.
    static MerchantRescue MerchantRescueAt(Transform parent, HubMark on, HubMark at, Boat boat, Dock rock, Dock respite, IEnumerable<HubMark> guarding, HubMark cageMark)
    {
        var root = new GameObject("The Merchant's Rescue");
        root.transform.SetParent(parent, true);
        root.transform.position = new Vector3(on.e, on.u, on.n);
        var rescue = root.AddComponent<MerchantRescue>();
        // Him, caged: facing the way you'll come (his landing), the cage's door that way too.
        Vector3 toLanding = rock != null ? rock.ashore.position - root.transform.position : Vector3.forward;
        float facing = Mathf.Atan2(toLanding.x, toLanding.z) * Mathf.Rad2Deg;
        var figure = Place("Environment/merchant_soul", root.transform.position, facing + 180f); // (a static model: its visual front is its back)
        figure.name = "The Merchant, Stranded";
        figure.transform.SetParent(root.transform, true);
        Flicker(PointLight(figure.transform, GlowCentre(figure, "MerchantLantern_Glow"), 3.2f, 1.4f, LanternLight), 0.12f, 5f, 0.015f);
        rescue.figure = figure.transform;
        if (cageMark != null)
        {
            var cage = Place("Environment/hub_ruins_cage", new Vector3(cageMark.e, cageMark.u, cageMark.n), facing); // (its door, north in the model, towards the landing)
            cage.name = "The Merchant's Cage";
            cage.transform.SetParent(root.transform, true);
            rescue.cageDoor = cage.transform.Find("CageDoor");
        }
        // Him in the bow, once he's aboard.
        var bow = Place("Environment/merchant_soul", boat.passengerSeat.position + Vector3.up * 0.12f, boat.transform.eulerAngles.y + 180f + 180f);
        bow.name = "The Merchant, Aboard";
        foreach (var c in bow.GetComponentsInChildren<Collider>())
            Object.DestroyImmediate(c);
        bow.transform.SetParent(boat.passengerSeat, true);
        bow.transform.localScale *= 0.92f;
        rescue.boatFigure = bow;
        // Him at the storehouse, trading; his things set out.
        if (at != null)
        {
            var shop = Place("Environment/merchant_soul", new Vector3(at.e, at.u, at.n), 0f); // (facing south, where you come up from the beach: a static model faces its back)
            shop.name = "The Merchant Soul (at the respite)";
            shop.transform.SetParent(parent, true);
            var merchant = shop.AddComponent<Merchant>();
            merchant.interactRadius = 1.8f;
            merchant.stockIds = new string[0];
            merchant.provisionIds = new[] { "pitch_pot" };
            merchant.embersForSale = 1;
            merchant.emberPrice = 600;
            merchant.patter = new[]
            {
                "Pitch Pots. Light the rag, throw, step back. In that order, ideally.",
                "Back again. I'd say I missed you, but I've been very busy not being eaten.",
                "Everything's for sale. Except the storehouse. Squatter's rights.",
            };
            Flicker(PointLight(shop.transform, GlowCentre(shop, "MerchantLantern_Glow"), 3.2f, 1.6f, LanternLight), 0.12f, 5f, 0.015f);
            rescue.shop = merchant;
            var stall = Place("Environment/hub_ruins_stall", new Vector3(at.e, at.u, at.n - 0.7f), 0f); // (its counter before him, its shelf behind)
            stall.name = "The Merchant's Stall";
            stall.transform.SetParent(parent, true);
            Flicker(PointLight(stall.transform, GlowCentre(stall, "StallLamp_Glow"), 6f, 2.4f, LanternLight), 0.08f, 4f, 0.01f);
            rescue.stall = stall;
        }
        // His guards: two Laden archers (the user: "two archers instead"), facing the landing.
        int k = 0;
        var guards = new List<Soured>();
        foreach (var g in guarding)
        {
            var at3 = new Vector3(g.e, g.u, g.n);
            float yaw = Mathf.Atan2(toLanding.x, toLanding.z) * Mathf.Rad2Deg;
            Soured guard = g.code == "AR" ? (Soured)LadenArcher($"Laden Archer (guarding the merchant) {++k}", at3, yaw) : Laden($"Laden (guarding the merchant) {++k}", at3, yaw);
            guard.transform.SetParent(root.transform, true);
            guards.Add(guard);
        }
        rescue.guards = guards.ToArray();
        rescue.islet = rock;
        rescue.home = respite;
        rescue.beset = new[]
        {
            "Oh, thank the dark. Someone with an oar. Don't look at me, look at them.",
            "They dragged me off my wreck and shut me in here. Stock, they called me. Me! I'm the one who sells things.",
            "Two of them, both with bows. They like to keep their distance. Don't let them: close in, and they're all elbows.",
        };
        rescue.besetAgain = new[]
        {
            "Still caged. Still guarded. Get in close, I'd say. I'm told I say a lot.",
        };
        rescue.freed = new[]
        {
            "The latch! Mind the... there. Out. I won't pretend I'm not impressed. I'll pretend a little.",
            "My boat's firewood now, and so's most of my stock. But you've got a boat, haven't you.",
            "There's a hamlet north-east of here, past the old man's isle. Nobody in it. A lantern on the square that nobody lights. I could set up there.",
            "Take the oars. I'll get in. I'm very light. Mostly regret.",
        };
        rescue.waiting = new[]
        {
            "Whenever you're ready. I'll be in your boat the moment you are.",
        };
        rescue.aboardElsewhere = new[]
        {
            "This isn't it. Empty houses, a square, a lantern. North-east of the old man's jetty. I'll wait.",
        };
        rescue.arrived = new[]
        {
            "Here. Yes. It's quiet. Quiet's good for business: nobody to undercut you.",
            "That storehouse will do. Come and see me. Bring Obols. Bring lots.",
        };
        return rescue;
    }

    // The water's grid for wide open water (it goes with the camera).
    static Mesh WideWaterGrid(float size, float cell)
    {
        string path = Generated + $"/WaterGrid_{size:0}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null)
            return existing;
        int n = Mathf.RoundToInt(size / cell);
        var vertices = new Vector3[(n + 1) * (n + 1)];
        for (int z = 0; z <= n; z++)
            for (int x = 0; x <= n; x++)
                vertices[z * (n + 1) + x] = new Vector3(x * cell - size / 2f, 0f, z * cell - size / 2f);
        var triangles = new int[n * n * 6];
        for (int z = 0, t = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                int i = z * (n + 1) + x;
                triangles[t++] = i; triangles[t++] = i + n + 1; triangles[t++] = i + 1;
                triangles[t++] = i + 1; triangles[t++] = i + n + 1; triangles[t++] = i + n + 2;
            }
        var mesh = new Mesh { name = $"WaterGrid_{size:0}", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = vertices, triangles = triangles };
        mesh.RecalculateNormals();
        mesh.bounds = new Bounds(Vector3.zero, new Vector3(size, 2f, size));
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }
}
