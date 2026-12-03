using MyGame;
using UnityEditor;
using UnityEngine;

// The Hub's lab (docs/brief.md): the Ferryman's island at the centre of the underworld, a quiet refuge after the Hold. A
// small island in still black water (hub.py): his hut at the north, where you come up out of the Hold through the
// trapdoor in its floor; a worn path down to the jetty and its landing, where his boat waits and the Mooring post
// stands; the merchant soul by the hut. Warm lanterns (warm light is safety), mist on the water, the Far shore's
// light out in the dark to the south-east, and the ways to the Areas leading off into the mist, each marked by its
// lanterns (the Drowned City west, the Orchard east, the Hall north). Atmosphere only: no Lingerers, no Crossings yet.
public static partial class MainSceneBuilder
{
    const string HubLabPath = "Assets/_Project/Scenes/Lab_Hub.unity";

    // The Hub: a soft, kind dusk. A pale moon low through the mist, a blue-violet ambient, the fog warm-grey and not
    // too close; the colour kept (it's alive here), little grain, the edges open.
    static readonly AreaNight HubNight = new AreaNight
    {
        volume = "HubVolume", moon = Hex("#c3cde6"), moonIntensity = 0.65f, moonAngles = new Vector3(32f, -40f, 0f), shadowStrength = 0.7f,
        sky = Hex("#4d587e"), equator = Hex("#3a3f56"), ground = Hex("#16171d"),
        fog = Hex("#20253a"), fogStart = 20f, fogEnd = 58f,
        saturation = 6f, contrast = 10f, exposure = 0.3f, vignette = 0.3f, grain = 0.22f, filter = Hex("#fff2e2"),
    };

    static readonly Vector3 HubHut = new Vector3(0f, QuayTop, 5.2f);              // the hut's floor centre on the island (hub.py)
    const float HubHutFloor = 0.32f;  // (ferryman_hut.py's FLOOR)
    // (was 0.28: the first hut, hub.py's)                                               // (its floor above the island's top)
    static readonly Vector3 HubJettyHead = new Vector3(0f, QuayTop - 0.03f, -9.3f); // where the jetty leaves the shore
    const int HubJettyPieces = 3;

    [MenuItem("Assets/MyGame/Build Lab (The Hub)")]
    static void BuildHubLabFromMenu()
    {
        if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        BuildHubLab();
    }

    public static void BuildHubLabFromCommandLine() => BuildHubLab();

    static void BuildHubLab()
    {
        var scene = BeginScene(new Vector3(0f, 0f, -8f), HubNight);
        // The water: still here (hardly a ripple), and darker, a mirror for the lanterns.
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

        var root = new GameObject("The Hub").transform;
        var island = Place("Environment/hub_island", Vector3.zero, 0f);
        island.transform.SetParent(root, true);

        // His hut: its roof fades while you're inside (Storeys); the trapdoor open in its floor, the way up from the Hold.
        var hut = HubHutWithin(root);

        // The path's lanterns, the jetty and its landing.
        Boardwalk(HubJettyHead, Vector3.back, HubJettyPieces);
        Vector3 landing = HubJettyHead + Vector3.back * (Segment * HubJettyPieces);
        Place("Environment/jetty_landing", landing, 0f).transform.SetParent(root, true);
        Vector3 landingMiddle = landing + new Vector3(0f, 0.03f, -1.6f);
        StreetLantern(new Vector3(1.25f, QuayTop, -8.7f), -90f, 2.6f);   // (the jetty's head)
        StreetLantern(new Vector3(-1.6f, QuayTop, -1.5f), 90f, 2.4f);    // (half-way down the path)
        StreetLantern(landingMiddle + new Vector3(-1.25f, 0f, -1.25f), 90f, 2.6f); // (the landing)
        MooringPostAt(landingMiddle + new Vector3(1.25f, 0f, -1.1f), 180f, inWater: true);
        var boat = BoatAt(landingMiddle + new Vector3(2.55f, -0.12f - QuayTop, 0f), 6f, landingMiddle + new Vector3(1.15f, 0f, 0.4f));
        var far = FarShore(boat, new Vector3(landingMiddle.x - 2.4f, 0f, landingMiddle.z + 25.6f)); // (where Main's is from its landing)
        far.leftBehind.SetActive(false); // (no one's crossed yet)
        MerchantAt(new Vector3(3.6f, QuayTop, 1.4f), 215f);               // (by the hut, east of the path, under its lantern)
        var bench = Place("Environment/hub_bench", new Vector3(-5.2f, QuayTop, 2.6f), 200f); // (for a Lingerer, later)
        bench.transform.SetParent(root, true);


        // The ways off to the Areas, each marked out into the mist by its lanterns: the Drowned City west, the
        // Orchard east, the Hall of the Last Hour north, past the hut.
        foreach (var (model, colour, points) in new[]
        {
            ("city", Hex("#8fd6cc"), new[] { new Vector2(-17.5f, -3f), new Vector2(-23f, -5f), new Vector2(-29f, -6f), new Vector2(-35f, -6.5f) }),
            ("orchard", Hex("#ffb35c"), new[] { new Vector2(17.5f, -1.5f), new Vector2(23f, 0.5f), new Vector2(29f, 1.5f), new Vector2(35f, 2f) }),
            ("hall", Hex("#f2dfa6"), new[] { new Vector2(6f, 14.5f), new Vector2(9f, 20f), new Vector2(12f, 25.5f), new Vector2(15f, 31f) }),
        })
            foreach (var p in points)
            {
                var marker = Place("Environment/hub_marker_" + model, new Vector3(p.x, 0f, p.y), Mathf.Repeat(p.x * 31f + p.y * 17f, 360f));
                marker.transform.SetParent(root, true);
                var glow = PointLight(marker.transform, GlowCentre(marker, "Marker" + char.ToUpper(model[0]) + model.Substring(1) + "_Glow"), 5f, 1.6f, colour);
                Flicker(glow, 0.08f, 3f, 0.01f);
            }

        // Rocks and islets in the water round it.
        foreach (var (model, e, n, u, yaw) in new[]
        {
            ("rock_a", -15.2f, 4.5f, -0.12f, 40f), ("rock_b", 15.8f, 6.2f, -0.1f, 200f), ("rock_c", -9.5f, -14.6f, -0.15f, 120f),
            ("rock_b", 8.6f, -15.8f, -0.1f, 300f), ("islet_small", -19f, 10f, -0.6f, 80f), ("islet_small", 20f, -9f, -0.6f, 250f),
            ("islet_big", -6f, 22f, -0.8f, 160f), ("rock_a", 13.4f, 12.8f, -0.12f, 10f),
        })
            Place("Environment/" + model, new Vector3(e, u, n), yaw).transform.SetParent(root, true);

        // The air: mist lying on the water; a few warm motes round the lanterns; the moon's light soft.
        HoldMist(root, new Vector3(0f, 0.15f, -8f), new Vector3(70f, 0.3f, 60f));
        foreach (var p in new[] { new Vector3(1.25f, 2.2f, -8.7f), new Vector3(-1.6f, 2.2f, -1.5f), HubHut + new Vector3(0f, 2.2f, -3f) })
        {
            var motes = new GameObject("Motes").AddComponent<Motes>();
            motes.transform.SetParent(root, true);
            motes.transform.position = p;
            motes.perSecond = 0.6f;
            motes.radius = 1.6f;
            motes.colour = new Color(1f, 0.82f, 0.55f, 0.7f);
        }

        // Sounds: the water lapping at the piles and the shore; now and then, a bell far off across the water.
        var lap = new GameObject("The Water Lapping", typeof(AudioSource)).GetComponent<AudioSource>();
        lap.transform.SetParent(root, true);
        lap.transform.position = HubJettyHead + Vector3.back * 3f;
        lap.clip = Clips("hub_water") is var water1 && water1.Length > 0 ? water1[0] : null;
        lap.loop = true;
        lap.playOnAwake = true;
        lap.spatialBlend = 0.6f;
        lap.rolloffMode = AudioRolloffMode.Linear;
        lap.minDistance = 6f;
        lap.maxDistance = 30f;
        lap.volume = 0.5f;
        lap.dopplerLevel = 0f;
        var bell = new GameObject("The Far Bell").AddComponent<AmbientOneShots>();
        bell.transform.SetParent(root, true);
        bell.transform.position = far.light.transform.position;
        bell.clips = Clips("hub_far_bell");
        bell.every = new Vector2(30f, 60f);
        bell.spread = 2f;
        bell.volume = 0.4f;

        // The lab's posts by the landing; where you start: in his hut, beside the trapdoor you've just come up through.
        var tester = TesterPostAt(new Vector3(-2.6f, QuayTop, -6.5f), 160f);
        tester.spawner = LabTemplates();
        var start = new GameObject("Start Point").transform;
        start.position = HubHut + new Vector3(1.2f, HubHutFloor, -0.55f);
        var entrance = new GameObject("Area Entrance").AddComponent<AreaEntrance>();
        entrance.transform.position = HubHut + new Vector3(0f, 1f, -3.5f); // (as you come out of his door)
        entrance.areaName = "The Ferryman's Jetty";
        var apprentice = Apprentice(start.position);
        apprentice.transform.rotation = Quaternion.Euler(0f, 180f, 0f) * apprentice.transform.rotation; // (facing the door)
        apprentice.GetComponent<Equipment>().startingCharms = new[] { Charm.TestersKnot.Id };
        var readout = new GameObject("Lab Readout").AddComponent<LabReadout>();
        readout.font = AssetDatabase.LoadAssetAtPath<Font>(Fonts + "IMFellEnglish-Regular.ttf");
        tester.readout = readout;

        FinishScene(scene, HubLabPath, start, apprentice, "music_hub");
    }

    // The Ferryman's hut (ferryman_hut.py: built in code, every board its own, in flat tones like the jetty's since
    // 2026-11-25; its things too, the generated ones taken out till their style is found): its ground storey (the
    // floor, the walls, the south walls to the rail) and its roof (with the south walls above the rail: it fades while
    // you're inside, so the camera sees the room); the trapdoor's lid thrown open (an unseen lid over the shaft: the
    // Hold is another scene); his things where ferryman_hut.py put them (Art/Models/Environment/ferryman_hut.places.json),
    // and its light. (PaintHut and PaintGenerated still paint the textured or generated pieces, if any come back.)
    [System.Serializable] sealed class HutThing { public string model, storey, collider; public float e, n, u, yaw; }
    [System.Serializable] sealed class HutLamp { public float e, n, u, range, intensity, flicker; public string colour, storey; }
    [System.Serializable] sealed class HutTuft { public float e, n, u, yaw, s; public string storey; }
    [System.Serializable] sealed class HutFire { public string model, colour, storey; public float e, n, u, yaw, @base, height, range, intensity, flicker; public bool embers, sound; }
    [System.Serializable] sealed class HutPlaces
    {
        public float floor;
        public float[] footprint, more, hatch;
        public HutThing[] things;
        public HutLamp[] lights;
        public HutTuft[] tufts;
        public HutFire[] fires;
    }

    // The Ferryman's journal, on his desk (Journal: a page a reading). A first draft from the brief (the Story): his
    // own words, sincere; the user will rewrite them.
    static readonly string[] JournalPages =
    {
        "Forty-one across tonight. A woman on the jetty asked me to wait for her husband. I didn't. I never wait. That is the work.",
        "I kept one back. An old man, afraid of the water. One more night in the dry, below the hut. What harm is one?",
        "There are more below now. I hear them through the floor at night. Every time the boat is ready, I find something to mend.",
        "They don't sleep down there any more. They have stopped being who they were. I know what I've made, and I can't undo it.",
        "The young one asks where the souls go. Across, I say. If I'm gone when you read this: take the oar. Row them. Let them go. I couldn't.",
    };

    static HutPlaces HutPlan => JsonUtility.FromJson<HutPlaces>(System.IO.File.ReadAllText(
        System.IO.Path.Combine(Application.dataPath, "_Project/Art/Models/Environment/ferryman_hut.places.json")));

    // The hut's own pieces painted: each kind of piece its texture (generated: art/ai/hut_boards, hut_shingles,
    // hut_stone), tinted (the darker boards, the timbers).
    static void PaintHut(GameObject go)
    {
        foreach (var renderer in go.GetComponentsInChildren<Renderer>())
        {
            var mats = renderer.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                string n = mats[i] != null ? mats[i].name : "";
                string tex = null;
                Color tint = Color.white;
                if (n.StartsWith("HutBoardsDark")) { tex = "hut_boards_gen"; tint = new Color(0.72f, 0.7f, 0.68f); }
                else if (n.StartsWith("HutBoards")) tex = "hut_boards_gen";
                else if (n.StartsWith("HutTimber")) { tex = "hut_boards_gen"; tint = new Color(0.58f, 0.52f, 0.46f); }
                else if (n.StartsWith("HutShingles")) tex = "hut_shingles_gen";
                else if (n.StartsWith("HutStone")) tex = "hut_stone_gen";
                if (tex == null)
                    continue;
                var painted = GeneratedMaterial($"{n}_Painted", "MyGame/Toon");
                painted.CopyPropertiesFromMaterial(mats[i]);
                painted.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Textures/{tex}.png"));
                painted.SetColor("_BaseColor", tint);
                EditorUtility.SetDirty(painted);
                mats[i] = painted;
            }
            renderer.sharedMaterials = mats;
        }
    }

    static Transform HubHutWithin(Transform parent, Vector3? at = null)
    {
        Vector3 HubHut = at ?? MainSceneBuilder.HubHut; // (the lab's island, or wherever a level has it: the hut's floor centre on the ground)
        var plan = HutPlan;
        var root = new GameObject("The Ferryman's Hut").transform;
        root.SetParent(parent, true);
        root.position = HubHut;
        var storeys = root.gameObject.AddComponent<Storeys>();
        storeys.footprint = new Vector2(plan.footprint[0], plan.footprint[1]);
        storeys.moreFootprint = new[] { new Vector4(plan.more[0], plan.more[1], plan.more[2], plan.more[3]) }; // (the lean-to)
        GameObject Part(string model)
        {
            var go = PlaceModel("Environment/" + model, HubHut, 0f);
            go.transform.SetParent(root, true);
            PaintHut(go);
            return go;
        }
        var ground = Part("ferryman_hut_ground");
        var roof = Part("ferryman_hut_roof");
        storeys.storeys = new[]
        {
            new Storeys.Storey { floor = HubHut.y + plan.floor, parts = new[] { ground } },
            new Storeys.Storey { floor = HubHut.y + 99f, parts = new[] { roof } }, // (never stood on: gone whenever you're inside)
        };
        Vector3 At(float e, float n, float u) => HubHut + new Vector3(e, u, n);
        // The trapdoor's lid, thrown back open on its hinges (north), and the lid nobody sees over the shaft.
        var hatch = PlaceModel("Environment/ferryman_hut_hatch", At(plan.hatch[0], plan.hatch[1], plan.floor), 0f);
        PaintHut(hatch);
        hatch.transform.rotation = Quaternion.AngleAxis(100f, Vector3.right) * hatch.transform.rotation; // (up past upright, leaning back north)
        hatch.transform.SetParent(ground.transform, true);
        var heaved = hatch.AddComponent<AudioSource>(); // (as the scene opens: you've just heaved it open and climbed out)
        heaved.clip = Clips("hub_trapdoor") is var lids && lids.Length > 0 ? lids[0] : null;
        heaved.playOnAwake = true;
        heaved.spatialBlend = 0.8f;
        heaved.minDistance = 2f;
        heaved.maxDistance = 14f;
        heaved.volume = 0.7f;
        heaved.dopplerLevel = 0f;
        var cover = new GameObject("Over the Shaft (unseen)").AddComponent<BoxCollider>();
        cover.transform.SetParent(ground.transform, true);
        cover.transform.position = At(plan.hatch[0], plan.hatch[1] - 0.5f, plan.floor - 0.05f);
        cover.size = new Vector3(1.05f, 0.1f, 1.05f);
        // His things: generated, painted, where the hut's script put them; only the big ones block (a box round each).
        foreach (var thing in plan.things)
        {
            var go = PlaceModel("Environment/" + thing.model, At(thing.e, thing.n, thing.u), thing.yaw);
            go.name = thing.model;
            if (thing.model.EndsWith("journal"))
            {
                var journal = go.AddComponent<Journal>();
                journal.pages = JournalPages;
            }
            if (thing.model.StartsWith("ferryman_hut"))
                PaintHut(go); // (the hut's own: the stool)
            else
                PaintGenerated(go, thing.model);
            go.transform.SetParent((thing.storey == "roof" ? roof : ground).transform, true);
            foreach (var c in go.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(c);
            if (thing.collider == "box")
            {
                var b = new Bounds(go.transform.position, Vector3.zero);
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                    b.Encapsulate(r.bounds);
                var box = new GameObject(thing.model + " (solid)").AddComponent<BoxCollider>();
                box.transform.SetParent(go.transform, true);
                box.transform.position = b.center;
                box.size = new Vector3(b.size.x * 0.9f, b.size.y, b.size.z * 0.9f);
            }
        }
        // The grass at its foot and on its roofs (hub_foliage's tufts), swaying and brushed aside as the island's own.
        if (plan.tufts != null && plan.tufts.Length > 0)
        {
            var sway = root.gameObject.AddComponent<FoliageSway>();
            sway.brush = Clips("foliage_brush");
            var plants = new System.Collections.Generic.List<FoliageSway.Plant>();
            foreach (var tuft in plan.tufts)
            {
                var go = PlaceModel("Environment/hub_foliage_grass", At(tuft.e, tuft.n, tuft.u), tuft.yaw);
                go.name = "Grass";
                go.transform.localScale *= tuft.s;
                go.transform.SetParent(tuft.storey == "roof" ? roof.transform : root, true);
                foreach (var c in go.GetComponentsInChildren<Collider>())
                    Object.DestroyImmediate(c);
                go.AddComponent<NavMeshIgnore>();
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var plant = Swaying("grass", tuft.s);
                plant.t = go.transform;
                plants.Add(plant);
            }
            sway.plants = plants.ToArray();
        }
        // Their light: the hearth's embers, the candles, his lanterns, the windows' warmth out onto the grass.
        // The fires: the hearth's, the desk's candles (fire.py; FireAt: their flames, light, embers, crackle).
        foreach (var fire in plan.fires ?? new HutFire[0])
            FireAt(fire.model, At(fire.e, fire.n, fire.u), fire.yaw, fire.@base, fire.height, fire.range, fire.intensity, Hex(fire.colour),
                   fire.flicker, fire.embers ? (fire.model.EndsWith("bonfire") ? 2.5f : 1.2f) : 0f, fire.sound,
                   (fire.storey == "roof" ? roof : ground).transform);
        foreach (var lamp in plan.lights)
        {
            // (the windows' warmth outside goes with the roof: off while you're inside, where it shone in through the
            //  walls, 2026-11-25)
            var light = PointLight(lamp.storey == "roof" || lamp.storey == "outside" ? roof.transform : ground.transform,
                                   At(lamp.e, lamp.n, lamp.u), lamp.range, lamp.intensity, Hex(lamp.colour));
            if (lamp.flicker > 0f)
                Flicker(light, lamp.flicker, 4.5f, lamp.flicker * 0.1f);
        }
        return root;
    }
}
