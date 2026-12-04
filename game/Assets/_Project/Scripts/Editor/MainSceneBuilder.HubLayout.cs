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

    // The Hub's night, the mist further off: it's open water, and the camera pulls back over the boat. Darker since
    // 2026-11-26 (the user: "darken the environment overall, and add some more light sources instead": the moon 0.65 ->
    // 0.38, the sky's light and the mist about a third darker; the fires and lanterns carry the isle now).
    static readonly AreaNight HubWideNight = new AreaNight
    {
        volume = "HubLevelVolume", moon = Hex("#c3cde6"), moonIntensity = 0.38f, moonAngles = new Vector3(32f, -40f, 0f), shadowStrength = 0.7f,
        sky = Hex("#333a56"), equator = Hex("#26293a"), ground = Hex("#0f1014"),
        fog = Hex("#161a29"), fogStart = 30f, fogEnd = 82f,
        saturation = 6f, contrast = 10f, exposure = 0.45f, vignette = 0.3f, grain = 0.22f, filter = Hex("#fff2e2"),
    };

    [System.Serializable] sealed class HubSpots { public HubIsland[] islands; public HubMark[] markers; public HubJetty[] jetties; public HubLanding[] docks; public HubGrowth[] growth; public HubChart chart; }
    [System.Serializable] sealed class HubChart { public float[] rect; public float px, ring, far; public HubChartIsland[] islands; }
    [System.Serializable] sealed class HubChartIsland { public int id; public string name, place; public float e, n, r; }
    [System.Serializable] sealed class HubIsland { public string name, title, place, look; public float[] box; public bool rocky; }
    // (id, hasYaw/yaw, scale: the map editor's, 2026-11-30: its entry in the level file, and a yaw or scale the user gave it)
    [System.Serializable] sealed class HubMark { public string code, label, id; public float e, n, u, yaw, scale; public bool water, hasYaw; }
    [System.Serializable] sealed class HubJetty { public float[] start, end; public float width; public int pieces, side; public string place, title; }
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
        // (2026-12-04, the user: "sometimes you see something in the water very vaguely, perhaps a enourmous closed eye")
        water.AddComponent<WaterOmens>().waterY = water.transform.position.y;

        var root = new GameObject("The Hub").transform;
        var ground = Place("Environment/hub_drawn", Vector3.zero, 0f);
        ground.name = "The Islands (hub_drawn)";
        ground.transform.SetParent(root, true);
        Static(ground);

        // The set pieces (the map editor's, 2026-11-30): from the level file itself, so one placed or moved in the Unity
        // level editor is built at once, before the islands are regrown; its ground height from hub_drawn's spots while
        // it stands where they have it, else found by a ray down onto the islands (one off every built island is left
        // out: its island isn't grown yet). hub_drawn's own (a pier) from the spots.
        Physics.SyncTransforms();
        var islandColliders = new HashSet<Collider>(ground.GetComponentsInChildren<Collider>());
        float? GroundAt(float e, float n)
        {
            var hit = Physics.RaycastAll(new Vector3(e, 60f, n), Vector3.down, 120f).Where(h => islandColliders.Contains(h.collider))
                .OrderBy(h => h.distance).FirstOrDefault();
            return hit.collider != null ? hit.point.y : (float?)null;
        }
        var spotById = spots.markers.Where(s => !string.IsNullOrEmpty(s.id)).GroupBy(s => s.id).ToDictionary(g => g.Key, g => g.First());
        var marks = new List<HubMark>();
        foreach (var fm in HubFileMarks())
        {
            if (spotById.TryGetValue(fm.id ?? "", out var s))
            {
                bool moved = Mathf.Abs(s.e - fm.e) > 0.02f || Mathf.Abs(s.n - fm.n) > 0.02f;
                if (!moved || fm.code == "DR") // (hub_drawn moves a Drowned in to its shore itself: keep its place)
                {
                    s.label = fm.label;
                    s.hasYaw = fm.hasYaw;
                    s.yaw = fm.yaw;
                    s.scale = fm.scale;
                    marks.Add(s);
                    continue;
                }
                var moveGround = GroundAt(fm.e, fm.n);
                fm.u = Mathf.Max(0f, moveGround ?? 0f);
                fm.water = moveGround == null || moveGround.Value < 0.3f;
                marks.Add(fm);
                continue;
            }
            var newGround = GroundAt(fm.e, fm.n);
            if (newGround == null)
                continue; // (off every built island)
            fm.u = Mathf.Max(0f, newGround.Value);
            fm.water = newGround.Value < 0.3f;
            marks.Add(fm);
        }
        marks.AddRange(spots.markers.Where(s => string.IsNullOrEmpty(s.id))); // (hub_drawn's own: the pier)

        Vector3 At(HubMark m, float lift = 0f) => new Vector3(m.e, m.u + lift, m.n);
        IEnumerable<HubMark> Marks(string code) => marks.Where(m => m.code == code);
        bool Says(HubMark m, string word) => (m.label ?? "").IndexOf(word, System.StringComparison.OrdinalIgnoreCase) >= 0;
        HubMark Nearest(string code, Vector3 to) => Marks(code).OrderBy(m => (new Vector2(m.e, m.n) - new Vector2(to.x, to.z)).sqrMagnitude).FirstOrDefault();
        // The map editor's (2026-11-30, docs/notes/map-editor.md): each marker's pieces under one object, its entry (a
        // LevelEntry: its id in the level's file), so the Unity level editor moves it as one; a yaw of its own when the
        // file gives one, else the builder's (`derived`); its scale applied once everything's built.
        var scaled = new List<(Transform t, float s)>();
        HubMark yawOf = null;
        float lastYaw = float.NaN;
        float Yaw(HubMark m, float derived)
        {
            yawOf = m;
            return lastYaw = m.hasYaw ? m.yaw : derived;
        }
        Transform Entry(HubMark m)
        {
            var go = new GameObject($"{m.code} · {(string.IsNullOrEmpty(m.label) ? m.code : m.label)}");
            go.transform.position = At(m);
            go.transform.SetParent(root, true);
            var entry = go.AddComponent<LevelEntry>();
            entry.level = HubLevelName;
            entry.id = m.id;
            entry.kind = "marker";
            entry.code = m.code;
            entry.derivedYaw = !m.hasYaw;
            entry.builtYaw = yawOf == m ? lastYaw : float.NaN; // (the yaw its pieces were given, when they were given one)
            entry.turnAtBuild = 0f;
            if (m.scale > 0f && !Mathf.Approximately(m.scale, 1f))
                scaled.Add((go.transform, m.scale));
            return go.transform;
        }

        // ---- The Ferryman's isle: his hut (you come up through its trapdoor), his jetty, his boat.
        var hutMark = Marks("HUT").First();
        Vector3 hut = At(hutMark);
        HubHutWithin(root, hut);
        Tag(root.Cast<Transform>().FirstOrDefault(c => c.name == "The Ferryman's Hut")?.gameObject, hutMark);
        var start = new GameObject("Start Point").transform;
        start.position = hut + new Vector3(1.2f, HubHutFloor, -0.55f); // (beside the trapdoor you've just come up through)
        var isle = new GameObject("Area Entrance (the Ferryman's isle)").AddComponent<AreaEntrance>();
        isle.transform.position = hut + new Vector3(0f, 1f, -3.5f); // (as you come out of his door)
        isle.areaName = "The Ferryman's Isle";
        isle.size = new Vector3(4f, 4f, 2f);

        // His jetty and every other landing's stage: planks out to deep water, a dock alongside the landing at the end
        // (the boat moors on its deeper side), a bell there to call the boat, on the side the boat moors (the user,
        // 2026-12-04: on the far side from it, "It feels weird").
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
                boat = BoatAt(mooring, bow, ashore, BoatModel);
                boat.home.displayName = "the Ferryman's jetty";
                // The water you can row: round the islands built so far (their boxes hold the shores and a margin), no
                // further: past it there's only mist (the user: "a lot of rowing through nothing").
                float e0 = spots.islands.Min(i => i.box[0]), e1 = spots.islands.Max(i => i.box[1]);
                float n0 = spots.islands.Min(i => i.box[2]), n1 = spots.islands.Max(i => i.box[3]);
                boat.lagoon = Rect.MinMaxRect(e0 - 4f, n0 - 4f, e1 + 4f, n1 + 4f);
                boat.maxSpeed = 5f;            // (open water)
                boat.rowingZoom = 1.35f;
                boat.leadSeconds = 0.6f;       // (the camera looks ahead of the bow, whichever way it goes; a little: the user, 2026-12-04, at 1.6 "it pans too much")
                dock = boat.home;
            }
            else
            {
                dock = DockAt(j.place == "rock" ? "Small Rock" : j.place == "respite" ? "the respite" : (j.title ?? "a landing"), mooring, bow, ashore, false);
                if (j.place == "rock")
                    rockDock = dock;
                else if (j.place == "respite")
                    respiteDock = dock;
                else if (!string.IsNullOrEmpty(j.title))
                {
                    // (2026-12-03, the islands of the blueprint: each says its name as you step ashore)
                    var named = new GameObject($"Area Entrance ({j.title})").AddComponent<AreaEntrance>();
                    named.transform.position = ashore + Vector3.up;
                    named.areaName = j.title;
                    named.size = new Vector3(8f, 4f, 8f);
                }
            }
            docks.Add(dock);
            DockBellAt(dock, boat, middle + turn * new Vector3(1.25f * j.side, 0f, -1.0f), yaw - 90f * j.side); // (its arm over the planks)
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

        // ---- The respite: the lantern on its green (the Mooring post), the lamps lit with it, the bench, the ruins, its
        // smithy. (2026-11-30, the user: "The lamppost shouldnt be on a strange castle-wall": no dais, no raised square:
        // the post stands on the ground.)
        MooringPost post = null;
        foreach (var m in Marks("MP"))
        {
            // (generated since 2026-11-30, the user: "make the lamppost nicer looking using trellis": hub_gen.py's
            // mooring_post, once made; the code-built one till then)
            // (since 2026-12-03 the piles with their fire basket: the lantern post looked too like the street lamps)
            bool made = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Art/Models/Environment/{PilesModel}.fbx") != null;
            post = MooringPostAt(At(m), Yaw(m, 180f), made ? PilesModel : "mooring_post");
            post.transform.SetParent(Entry(m), true);
            post.respawnPoint.position = At(m) + new Vector3(0.6f, 0.02f, -1.8f); // (just south of it)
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
            var go = Place("Environment/" + LampModel, At(m), Yaw(m, 180f + Mathf.Repeat(m.e * 13f + m.n * 7f, 30f) - 15f));
            if (LampModel != "street_lantern")
                PaintGenerated(go, LampModel);
            go.transform.SetParent(Entry(m), true);
            var light = PointLight(go.transform, GlowCentre(go, "Lantern_Glow"), 6.5f, 2.6f, LampColour(m.label));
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
        {
            // (a bench by a bonfire faces it: the respite's, 2026-11-30, the user: "a bonfire and some benches around it")
            var fire = Marks("FIRE").Where(f => Vector2.Distance(new Vector2(f.e, f.n), new Vector2(m.e, m.n)) < 5f).FirstOrDefault();
            float benchYaw = fire != null ? Mathf.Atan2(fire.e - m.e, fire.n - m.n) * Mathf.Rad2Deg + BenchTurn : 180f + 15f;
            Place("Environment/hub_bench", At(m), Yaw(m, benchYaw)).transform.SetParent(Entry(m), true);
        }
        // The smithy (SM, 2026-11-30, the user: "We need a blacksmithy, even if the blackssmith is missing still. But we
        // can prepare"): generated (hub_gen.py's smithy), cold, its open front to the lantern; its smith comes later.
        foreach (var m in Marks("SM"))
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Models/Environment/hub_gen_smithy.fbx") == null)
            {
                Debug.LogWarning("[MainSceneBuilder] no hub_gen_smithy yet (tools/build-models.sh hub_gen): the smithy left out");
                continue;
            }
            Vector3 toPost = post != null ? post.transform.position - At(m) : Vector3.back;
            var smithy = Place("Environment/hub_gen_smithy", At(m, -0.05f), Yaw(m, Mathf.Atan2(toPost.x, toPost.z) * Mathf.Rad2Deg + SmithyTurn));
            PaintGenerated(smithy, "hub_gen_smithy");
            smithy.name = $"Smithy ({m.label})";
            smithy.transform.SetParent(Entry(m), true);
            Static(smithy);
        }
        int houses = 0;
        foreach (var m in Marks("RU"))
        {
            // (a tower: the bell tower, the lighthouse: the three storeys of the old tower stacked, 2026-12-03)
            if (Says(m, "tower") || Says(m, "lighthouse"))
            {
                float towerYaw = Yaw(m, 0f); // (square to the camera unless the file turns it: turned, its corners stood out into the way round it)
                var tower = Entry(m);
                foreach (string storey in new[] { "tower_ground", "tower_middle", "tower_top" })
                {
                    var part = Place("Environment/" + storey, At(m), towerYaw);
                    part.transform.SetParent(tower, true);
                    Static(part);
                }
                continue;
            }
            string kind = Says(m, "chapel") ? "chapel" : Says(m, "boathouse") ? "boathouse" : Says(m, "storehouse") ? "storehouse"
                : (houses++ % 2 == 0 ? "house_a" : "house_b");
            var ruin = Place("Environment/hub_ruins_" + kind, At(m), Yaw(m, Mathf.Repeat(m.e * 3f + m.n * 5f, 10f) - 5f));
            ruin.name = $"Ruin ({m.label})";
            ruin.transform.SetParent(Entry(m), true);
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
            var wall = Place("Environment/ruined_wall_" + (Mathf.Repeat(m.e, 2f) < 1f ? "long" : "short"), At(m), Yaw(m, Mathf.Repeat(m.e * 17f + m.n * 11f, 180f)));
            wall.transform.SetParent(Entry(m), true);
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
                // (generated since 2026-11-26, Small Rock's look: hub_gen.py's wreck, a heap of what it spilled beside it,
                // towards the cage)
                float wreckYaw = Mathf.Atan2(stranded.e - w.e, stranded.n - w.n) * Mathf.Rad2Deg + WreckTurn;
                var wreck = Place(GeneratedGrowth ? "Environment/hub_gen_wreck" : "Environment/hub_ruins_wreck", At(w, GeneratedGrowth ? -0.1f : -0.25f), wreckYaw);
                if (GeneratedGrowth)
                {
                    PaintGenerated(wreck, "hub_gen_wreck");
                    Vector3 toCage = new Vector3(stranded.e - w.e, 0f, stranded.n - w.n).normalized;
                    Vector3 spill = At(w) + toCage * 2.2f - Vector3.Cross(Vector3.up, toCage) * 2.0f; // (clear of his lamp)
                    if (Physics.Raycast(spill + Vector3.up * 5f, Vector3.down, out var spillGround, 10f))
                        spill = spillGround.point;
                    var cargo = Place("Environment/hub_gen_cargo", spill, wreckYaw + 35f);
                    PaintGenerated(cargo, "hub_gen_cargo");
                    cargo.name = "What His Boat Spilled";
                    cargo.transform.SetParent(rescue.transform, true);
                }
                wreck.transform.SetParent(rescue.transform, true);
                Tag(wreck, w);
            }
            foreach (var m in Marks("LT").Where(l => Says(l, "guttering")))
            {
                var lamp = Place("Environment/boat_lantern", At(m), 140f);
                lamp.name = "His Lamp (guttering)";
                Tag(lamp, m);
                lamp.transform.SetParent(rescue.transform, true);
                foreach (var c in lamp.GetComponentsInChildren<Collider>())
                    Object.DestroyImmediate(c);
                Vector3 glass = GlowCentre(lamp, "BoatLantern_Glow");
                Flicker(PointLight(lamp.transform, glass, 7f, 2.6f, LanternLight), 0.45f, 3f, 0.03f); // (guttering)
            }
        }

        // ---- The bonfire south of his hut (FIRE, 2026-11-26): fire.py's, its light the isle's heart at night.
        foreach (var m in Marks("FIRE"))
        {
            float yaw = Yaw(m, Mathf.Repeat(m.e * 31f + m.n * 17f, 360f));
            var fireEntry = Entry(m);
            if (Says(m, "cold"))
            {
                // (a fire long out: the merchant's on Small Rock, 2026-11-26: the pit alone, no flames, no light)
                if (!GeneratedGrowth)
                    continue; // (the code-built bonfire's flames are its model: no cold one)
                var cold = Place("Environment/hub_gen_fire_pit", At(m), yaw);
                PaintGenerated(cold, "hub_gen_fire_pit");
                cold.name = $"Fire Pit ({m.label})";
                cold.transform.SetParent(fireEntry, true);
                continue;
            }
            if (GeneratedGrowth)
            {
                // (the test: a generated pit, stones and logs; fire.py's flames, embers and seats in it)
                var pit = Place("Environment/hub_gen_fire_pit", At(m), yaw);
                PaintGenerated(pit, "hub_gen_fire_pit");
                pit.transform.SetParent(fireEntry, true);
            }
            FireAt(GeneratedGrowth ? "fire_bonfire_flames" : "fire_bonfire", At(m), yaw, 0.18f, 1.25f, 11f, 3.2f, Hex("#ff8a45"), 0.35f, 2.5f, true, fireEntry);
        }

        // ---- The Hook's ways (HP: hook posts, in pairs, each with the nearest other within 10 m) and the Warm Stones (WS)
        // (2026-11-26, the user: "a health upgrade that is only accessible if you have the hookshot-upgrade": a Warm Stone
        // on an islet off Small Rock, no landing on it; a post on each shore, the Hook's pull between). Each post stands
        // beside its landing, a little back from the water, never between the two landings (the pull would run into it).
        var hookPosts = Marks("HP").ToList();
        foreach (var m in hookPosts)
        {
            var other = hookPosts.Where(o => o != m).OrderBy(o => Vector2.Distance(new Vector2(o.e, o.n), new Vector2(m.e, m.n))).FirstOrDefault();
            if (other == null || Vector2.Distance(new Vector2(other.e, other.n), new Vector2(m.e, m.n)) > 10f)
                continue;
            Vector3 at = At(m), across = At(other);
            // (both landings to the same side of the line between the posts, so the pull runs straight: the Hook
            // reaches 9 m, landing to landing)
            Vector3 dir = Vector3.ProjectOnPlane(across - at, Vector3.up).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, m.e < other.e ? dir : -dir);
            Vector3 landing = at - dir * 0.7f + side * 0.9f;
            Physics.SyncTransforms();
            if (Physics.Raycast(landing + Vector3.up * 5f, Vector3.down, out var landGround, 10f))
                landing = landGround.point;
            var hookPost = HookPostAt(at, landing, across, HookPostModel, HookPostRing);
            hookPost.name = $"Hook Post ({m.label})";
            hookPost.transform.SetParent(Entry(m), true);
        }
        foreach (var m in Marks("WS"))
        {
            var stone = UpgradePieceAt(UpgradePiece.Kind.WarmStone, At(m), Yaw(m, Mathf.Repeat(m.e * 23f, 360f)));
            stone.transform.SetParent(Entry(m), true);
        }

        foreach (var m in Marks("RK"))
        {
            var rock = Place("Environment/rock_" + "abc"[Mathf.Abs((int)(m.e * 7 + m.n * 3)) % 3], new Vector3(m.e, m.water ? -0.25f : m.u - 0.15f, m.n), Yaw(m, Mathf.Repeat(m.e * 29f + m.n * 13f, 360f)));
            rock.transform.localScale *= m.water ? 2.4f : 1.5f;
            rock.transform.SetParent(Entry(m), true);
        }

        // ---- Anything else placed (the map editor's, 2026-11-30): a marker whose code this builder doesn't make itself
        // but the level pieces do (a creature, a find, a provision: MainSceneBuilder.LevelPieces), built where it is; and
        // a Laden or an archer that isn't guarding the merchant.
        bool Guarding(HubMark m) => stranded != null && Vector2.Distance(new Vector2(m.e, m.n), new Vector2(stranded.e, stranded.n)) < 15f;
        foreach (var m in marks.Where(m => GenericPieces.ContainsKey(m.code)
                                           && (!HubOwnCodes.Contains(m.code) || ((m.code == "AR" || m.code == "LA") && !Guarding(m)))))
        {
            float pieceYaw = Yaw(m, 180f);
            var entry = Entry(m);
            var piece = GenericPieces[m.code]($"{m.code} ({(string.IsNullOrEmpty(m.label) ? m.id : m.label)})", At(m), pieceYaw, m.label);
            piece.transform.SetParent(entry, true);
        }

        // ---- The Areas' ways in (2026-12-03, the user: "add the entrances to the various biomes (those will not be part of
        // the overworld, but we need the entrances)"): each Area's gate on its landing's island, in its lanterns' colour;
        // walked through, you cross into its scene (SceneExit). Its label names the Area.
        foreach (var m in Marks("AE"))
            AreaGateAt(Entry(m), m.label, At(m), Yaw(m, AreaGateYaw(m, marks)));
        // ---- Fast water (CU): a stretch of current running the way it faces (its yaw: 180 runs south), faster than the
        // boat rows: only the Stroke's surge climbs it (the Hall's channel, the whirlpool).
        foreach (var m in Marks("CU"))
            CurrentAt(Entry(m), new Vector3(m.e, 0f, m.n), Yaw(m, 180f), m.label);
        // ---- Anything else in the file this builder doesn't make yet (a Lingerer, a Keepsake, a Charm, a gate's marker,
        // the Far shore...): a handle where it is, labelled in the Scene view, so the level editor shows and moves it.
        foreach (var m in marks.Where(m => !string.IsNullOrEmpty(m.id) && !HubOwnCodes.Contains(m.code) && !GenericPieces.ContainsKey(m.code)))
            LevelHandleAt(root, HubLevelName, m.id, m.code, m.label, At(m));

        // ---- Props (the map editor's, 2026-11-30): anything placed freely, a model where the level file says, its yaw and
        // scale its own; set on the ground where no height's given. Painted if it's a generated model (its texture made).
        PlaceLevelProps(HubLevelName, root);
        foreach (var (t, s) in scaled)
            t.localScale = Vector3.one * s;

        // ---- The landmark: the colossal oar standing out of the water (it isn't on an island: from the level itself).
        foreach (var m in levelMarks.Where(m => m.code == "MK"))
        {
            var oar = Place("Environment/hub_ruins_great_oar", new Vector3(m.e, 0f, m.n), 15f);
            oar.name = "The Colossal Oar";
            Tag(oar, m);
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
            // (Small Rock's boulders and formations, 2026-11-26: generated, hub_gen.py's; solid, as the rocks are)
            bool boulder = Formations.TryGetValue(g.m, out var formation), rock = g.m.StartsWith("rock_") || boulder;
            string generated = null;
            bool isGenerated = boulder ? GeneratedGrowth : !rock && GeneratedGrowth && GeneratedPlants.TryGetValue(g.m, out generated);
            if (boulder)
                generated = formation;
            var go = Place(boulder ? (isGenerated ? "Environment/" + formation : "Environment/rock_a")
                           : rock ? "Environment/" + g.m : isGenerated ? "Environment/" + generated : "Environment/hub_foliage_" + g.m,
                           new Vector3(g.e, g.u, g.n), g.yaw);
            if (isGenerated)
                PaintGenerated(go, generated);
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
        // ---- The respite's buildings dressed as the Ferryman's hut is (2026-11-30, the user: "add some decorations around
        // the houses on the respite, please see what we did with the house on ferryman island. Grass tufts around, vines,
        // etc."): grass hugging their walls' feet, ivy (hub_foliage's) climbing some walls; the walls found by casting in
        // from all round at knee height.
        Physics.SyncTransforms();
        foreach (var building in root.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Ruin (") || t.name.StartsWith("Smithy (")).ToArray())
        {
            var cols = building.GetComponentsInChildren<Collider>();
            if (cols.Length == 0)
                continue;
            var bounds = cols[0].bounds;
            foreach (var c in cols)
                bounds.Encapsulate(c.bounds);
            Vector3 mid = new Vector3(bounds.center.x, 0f, bounds.center.z);
            float reach = Mathf.Max(bounds.extents.x, bounds.extents.z) + 2f;
            var rnd = new System.Random(Mathf.Abs((int)(mid.x * 73f + mid.z * 31f)));
            const int Rays = 30;
            for (int k = 0; k < Rays; k++)
            {
                Vector3 dir = Quaternion.Euler(0f, (k + (float)rnd.NextDouble() * 0.6f) * 360f / Rays, 0f) * Vector3.forward;
                Vector3 from = mid - dir * reach;
                from.y = (Physics.Raycast(from + Vector3.up * 10f, Vector3.down, out var under, 20f) ? under.point.y : bounds.min.y) + 0.6f;
                if (!Physics.Raycast(from, dir, out var wall, reach + 1f) || !wall.collider.transform.IsChildOf(building))
                    continue;
                Vector3 normal = new Vector3(wall.normal.x, 0f, wall.normal.z);
                if (normal.sqrMagnitude < 0.3f)
                    continue;
                normal.Normalize();
                Vector3 wallAlong = Vector3.Cross(Vector3.up, normal);
                Vector3 Ground(Vector3 p) => Physics.Raycast(new Vector3(p.x, wall.point.y + 0.9f, p.z), Vector3.down, out var g, 3f) && !g.collider.transform.IsChildOf(building)
                    ? g.point : new Vector3(p.x, from.y - 0.6f, p.z);
                for (int j = 0; j < 2; j++)   // (two tufts at its foot, one either side)
                {
                    Vector3 at = Ground(wall.point + normal * (0.12f + 0.1f * (float)rnd.NextDouble()) + wallAlong * (j == 0 ? -0.3f : 0.3f) * (float)rnd.NextDouble());
                    float s = 0.7f + 0.45f * (float)rnd.NextDouble();
                    var tuft = Place("Environment/hub_foliage_grass", at, (float)rnd.NextDouble() * 360f);
                    tuft.transform.localScale *= s;
                    tuft.transform.SetParent(growing, true);
                    foreach (var c in tuft.GetComponentsInChildren<Collider>())
                        Object.DestroyImmediate(c);
                    tuft.AddComponent<NavMeshIgnore>();
                    foreach (var r in tuft.GetComponentsInChildren<Renderer>())
                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    var plant = Swaying("grass", s);
                    plant.t = tuft.transform;
                    plants.Add(plant);
                }
                if (rnd.NextDouble() < 0.33)   // (ivy up a third of the walls found)
                {
                    var ivy = Place("Environment/hub_foliage_ivy", Ground(wall.point + normal * 0.03f), Mathf.Atan2(normal.x, normal.z) * Mathf.Rad2Deg + IvyTurn);
                    ivy.transform.localScale *= 0.85f + 0.35f * (float)rnd.NextDouble();
                    ivy.transform.SetParent(growing, true);
                    foreach (var c in ivy.GetComponentsInChildren<Collider>())
                        Object.DestroyImmediate(c);
                    ivy.AddComponent<NavMeshIgnore>();
                    Static(ivy);
                }
            }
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

    // The Merchant (generated, rigged on townsfolk.py: Idle, Talk, Bow, Work), alive: idling, bowing as you come,
    // rummaging in her pack now and then (TownsfolkClips); her light before her at chest height. `facing`: where she
    // looks. Since 2026-11-26 the creature (style_test_merchant4_gen: a grim little toad-like soul, a mustard hood, a
    // plum robe, a backpack; the user: "the merchant should be replaced with the new one... I'm happy with the design"),
    // everywhere; it stood by the hut as a style test (the STY marker, gone). Before: style_test_merchant_gen, and before
    // that merchant_soul_gen.
    const string MerchantModel = "style_test_merchant4_gen";
    // A test (2026-11-26, the user: "what would happen if we used trellis to make the fire? Also the trees and bushes?...
    // we might have to revert it"): true, the trees, the bush and the bonfire's pit are generated (hub_gen.py: FLUX,
    // TRELLIS.2), the bonfire's flames still code (fire.py's bonfire_flames); false, all code-built again (hub_foliage).
    const bool GeneratedGrowth = true;
    // (2026-11-26, the user: "make the boat in trellis... almost like a miniature version of a galleon"; "the road lamps
    // ... in trellis as well"): generated (boat_gen.py, hub_gen.py's lamp); "boat" and "street_lantern" for boat.py's
    // and the code-built lamp. The other scenes keep boat.py's.
    const string BoatModel = "boat_gen";
    const string HubLevelName = "the_hub"; // (LevelEntry.level: Levels/the_hub.json)

    // A set piece made of several markers' things (the hut, the merchant's rescue: her cage, her guards, her wreck...):
    // each marker's own object tagged as its entry, in place (the map editor's, 2026-11-30).
    static void Tag(GameObject go, HubMark m)
    {
        if (go == null || m == null || go.GetComponent<LevelEntry>() != null)
            return;
        var entry = go.AddComponent<LevelEntry>();
        entry.level = HubLevelName;
        entry.id = m.id;
        entry.kind = "marker";
        entry.code = m.code;
        entry.derivedYaw = !m.hasYaw;
        entry.builtYaw = float.NaN; // (a composite's pieces face ways of their own: moved, not turned, by the editor)
        entry.turnAtBuild = go.transform.eulerAngles.y;
        entry.unitScale = go.transform.localScale.x;
    }

    // The level file's markers (the map editor's, 2026-11-30), read with Newtonsoft: a yaw only where the file has one.
    static List<HubMark> HubFileMarks()
    {
        var file = LevelFile.Load(HubLevelName);
        return file.Markers.OfType<Newtonsoft.Json.Linq.JObject>().Select(m => new HubMark
        {
            id = (string)m["id"], code = (string)m["code"], label = (string)m["label"] ?? "", e = (float?)m["e"] ?? 0f,
            n = (float?)m["n"] ?? 0f, hasYaw = m["yaw"] != null, yaw = (float?)m["yaw"] ?? 0f, scale = (float?)m["scale"] ?? 1f,
        }).ToList();
    }

    const float WreckTurn = 70f; // (the wreck's yaw from facing the cage)
    const float BenchTurn = 0f; // (a bench's yaw from facing its bonfire)
    const float IvyTurn = 0f; // (an ivy patch's yaw from facing out of its wall)
    const float SmithyTurn = 0f; // (the smithy's yaw from facing the lantern: its open front to it, as the chest's faces the room)
    const string LampModel = "hub_gen_lamp";
    // (2026-11-26, the user: "the hookshot poles... should be trellis, so they stick out": hub_gen.py's hook_post, its
    // ring this high; "hook_post" and 2.42 for the code-built one. The other scenes keep the code-built.)
    const string HookPostModel = "hub_gen_hook_post";
    const float HookPostRing = 2.57f; // (measured off its mesh)
    static readonly System.Collections.Generic.Dictionary<string, string> Formations = new System.Collections.Generic.Dictionary<string, string>
    {
        { "boulder", "hub_gen_boulder" }, { "stack", "hub_gen_rock_stack" }, { "cluster", "hub_gen_rock_cluster" },
        { "shelf", "hub_gen_rock_shelf" }, { "spire", "hub_gen_rock_spire" },
    };
    static readonly System.Collections.Generic.Dictionary<string, string> GeneratedPlants = new System.Collections.Generic.Dictionary<string, string>
    {
        { "willow", "hub_gen_willow" }, { "cypress", "hub_gen_cypress" }, { "dead", "hub_gen_dead" }, { "bush", "hub_gen_bush" },
    };

    static GameObject MerchantFigure(string name, Vector3 at, float facing, float light, string model = MerchantModel)
    {
        var go = PlaceModel("Characters/" + model, at, facing);
        go.name = name;
        PaintGenerated(go, model);
        var clips = go.AddComponent<TownsfolkClips>();
        clips.anim = go.GetComponentInChildren<Animation>();
        Vector3 ahead = Quaternion.Euler(0f, facing, 0f) * Vector3.forward;
        if (light > 0f)   // (her lantern's light)
            Flicker(PointLight(go.transform, at + Vector3.up * 1.1f + ahead * 0.45f, 3.2f, light, LanternLight), 0.12f, 5f, 0.015f);
        return go;
    }

    // The merchant's rescue (MerchantRescue): her on her rock, beset; her in the boat's bow; her at the storehouse, her
    // stall set out, selling Pitch Pots and an Ember.
    static MerchantRescue MerchantRescueAt(Transform parent, HubMark on, HubMark at, Boat boat, Dock rock, Dock respite, IEnumerable<HubMark> guarding, HubMark cageMark)
    {
        var root = new GameObject("The Merchant's Rescue");
        root.transform.SetParent(parent, true);
        root.transform.position = new Vector3(on.e, on.u, on.n);
        var rescue = root.AddComponent<MerchantRescue>();
        Tag(root, on);
        // Him, caged: facing the way you'll come (his landing), the cage's door that way too.
        Vector3 toLanding = rock != null ? rock.ashore.position - root.transform.position : Vector3.forward;
        float facing = Mathf.Atan2(toLanding.x, toLanding.z) * Mathf.Rad2Deg;
        var figure = MerchantFigure("The Merchant, Stranded", root.transform.position, facing, 1.4f);
        figure.transform.SetParent(root.transform, true);
        rescue.figure = figure.transform;
        if (cageMark != null)
        {
            var cage = Place("Environment/hub_ruins_cage", new Vector3(cageMark.e, cageMark.u, cageMark.n), facing); // (its door, north in the model, towards the landing)
            Tag(cage, cageMark);
            cage.name = "The Merchant's Cage";
            cage.transform.SetParent(root.transform, true);
            rescue.cageDoor = cage.transform.Find("CageDoor");
        }
        // Him in the bow, once he's aboard.
        var bow = MerchantFigure("The Merchant, Aboard", boat.passengerSeat.position + Vector3.up * 0.12f, boat.transform.eulerAngles.y + 180f, 1.2f); // (facing you at the oar)
        foreach (var c in bow.GetComponentsInChildren<Collider>())
            Object.DestroyImmediate(c);
        bow.transform.SetParent(boat.passengerSeat, true);
        bow.transform.localScale *= 0.92f;
        rescue.boatFigure = bow;
        // Him at the storehouse, trading; his things set out.
        if (at != null)
        {
            var shop = MerchantFigure("The Merchant Soul (at the respite)", new Vector3(at.e, at.u, at.n), 180f, 1.6f); // (facing south, where you come up from the beach)
            Tag(shop, at);
            shop.transform.SetParent(parent, true);
            var body = shop.AddComponent<CapsuleCollider>(); // (not walked through)
            body.center = new Vector3(0f, 0.68f, 0f); // (the creature: 1.35 m, round)
            body.height = 1.36f;
            body.radius = 0.36f;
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
            rescue.shop = merchant;
            var stall = Place("Environment/hub_ruins_stall", new Vector3(at.e, at.u, at.n - 0.7f), 0f); // (its counter before him, its shelf behind)
            stall.name = "The Merchant's Stall";
            stall.transform.SetParent(parent, true);
            Flicker(PointLight(stall.transform, GlowCentre(stall, "StallLamp_Glow"), 6f, 2.4f, LanternLight), 0.08f, 4f, 0.01f);
            rescue.stall = stall;
            merchant.parts = new[] { stall.transform }; // (talked to across its counter: it hid him from the front)
        }
        // His guards: two Laden archers (the user: "two archers instead"), facing the landing.
        int k = 0;
        var guards = new List<Soured>();
        foreach (var g in guarding)
        {
            var at3 = new Vector3(g.e, g.u, g.n);
            float yaw = Mathf.Atan2(toLanding.x, toLanding.z) * Mathf.Rad2Deg;
            Soured guard = g.code == "AR" ? (Soured)LadenArcher($"Laden Archer (guarding the merchant) {++k}", at3, yaw) : Laden($"Laden (guarding the merchant) {++k}", at3, yaw);
            Tag(guard.gameObject, g);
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
