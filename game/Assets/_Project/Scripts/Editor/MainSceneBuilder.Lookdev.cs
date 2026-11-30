using System.Collections.Generic;
using System.IO;
using System.Linq;
using MyGame;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Look development (2026-11-24, the user: the new hut "doesn't look very nice... the old jetty planks actually look
// nicer"; "I'm looking for variants, to find the actual art direction"): the Ferryman's hut in Lab_HubLayout rendered
// from the game camera several ways, the generated characters before it in every one, so the styles can be compared
// side by side. Nothing is saved: the scene is reopened as it was afterwards.
//   A  as it is: the new hut (ferryman_hut.py), its generated textures, the generated props
//   B  the new hut's shape in the old style: every board one flat tone (the jetty's warm browns), flat shingles and
//      stone; the generated props kept
//   C  the old simple hut (hub.py's), a few generated props set out by it (the rope and net, the jar, the lantern)
//   D  the old simple hut, nothing generated but the characters
public static partial class MainSceneBuilder
{
    public static string LookdevHut(string outDir) => LookdevHut(outDir, 0);

    // A model's idle clip: its states are named "<Rig>|Idle", never the default clip (Wake, Work: the first renders
    // sampled those by mistake).
    static AnimationClip LookdevIdle(Animation anim)
    {
        foreach (AnimationState st in anim)
            if (st.name == "Idle" || st.name.EndsWith("|Idle"))
                return st.clip;
        return null;
    }

    // E and F (the user: "perhaps trying to see how it would look with those [detailed objects] still being detailed but
    // the overall house being more simple"): the same hut built simply (ferryman_hut.py's simple_ground, simple_roof:
    // wide boards, no gaps or patches, barely bowed, a gentle lean, a clean roof), flat-toned in the old huts' darker
    // browns, its roof and footing in flat-toned courses; E its things as they are, F its things a little darker.
    public static string LookdevHutSimple(string outDir) => LookdevHut(outDir, 1);

    // G (the user chose to test it: "Lets test 1"): his things and the Merchant stylised (hut_sty.py, merchant_sty.py:
    // genmesh.stylise: coarse, faceted, a few flat tones, a little darker and duller), in the simple hut (inside, and
    // its outside), and set out by the old hut (outside).
    public static string LookdevHutStylised(string outDir) => LookdevHut(outDir, 2);

    // H (2026-11-25): things designed in the Apprentice's style (art/ai/style_test_*: the chest, the boathook, the
    // Merchant: style_test.py, style_test_merchant_gen.py), in the simple hut and by the old hut.
    public static string LookdevHutStyleTest(string outDir) => LookdevHut(outDir, 3);

    // (a renderer in one of the hut's other models under `part`: the lid, a stool)
    // Crispness (2026-11-25, the user: the new Merchant "isn't quite as nice as the apprentice... a more clear
    // silhouette"; the chest "a bit blurry... isn't looking drawn"): the Apprentice, the new Merchant and the new chest
    // side by side, close, from the game camera: as they are; a heavier outline; a crisper texture (sharpened, a little
    // more contrast); both.
    public static string LookdevCrisp(string outDir)
    {
        Directory.CreateDirectory(outDir);
        const string ScenePath = "Assets/_Project/Scenes/Lab_HubLayout.unity";
        var made = new List<string>();
        try
        {
            EditorSceneManager.OpenScene(ScenePath);
            var hut = GameObject.Find("The Ferryman's Hut").transform;
            Vector3 H = hut.position;
            var mainCam = Camera.main;
            var camGo = Object.Instantiate(mainCam.gameObject);
            foreach (var b2 in camGo.GetComponents<MonoBehaviour>())
                b2.enabled = false;
            var cam = camGo.GetComponent<Camera>();
            mainCam.gameObject.SetActive(false);
            var rig = mainCam.GetComponent<CameraRig>();
            float pitch = rig != null ? rig.pitch : 50f, distance = rig != null ? rig.distance : 15f;
            Vector3 focus = H + new Vector3(0.4f, 0f, -5.6f);
            void Shot(string name)
            {
                camGo.transform.SetPositionAndRotation(focus + Quaternion.Euler(pitch, 0f, 0f) * new Vector3(0f, 0f, -distance * 0.42f), Quaternion.Euler(pitch, 0f, 0f));
                var rt = new RenderTexture(1600, 900, 24);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
                cam.targetTexture = null;
                RenderTexture.active = null;
                Object.DestroyImmediate(tex);
                rt.Release();
                made.Add(name);
            }
            GameObject Pose(GameObject go)
            {
                var anim = go.GetComponentInChildren<Animation>();
                var idle = anim != null ? LookdevIdle(anim) : null;
                if (idle != null)
                    idle.SampleAnimation(anim.gameObject, idle.length * 0.3f);
                return go;
            }
            var apprentice = Object.FindAnyObjectByType<Apprentice>();
            apprentice.transform.position = H + new Vector3(-0.6f, 0.02f, -5.8f);
            apprentice.transform.rotation = Quaternion.Euler(0f, 180f, 0f) * apprentice.transform.rotation;
            Pose(apprentice.gameObject);
            var merchant = PlaceModel("Characters/style_test_merchant_gen", H + new Vector3(0.7f, 0f, -5.5f), 180f);
            PaintGenerated(merchant, "style_test_merchant_gen");
            Pose(merchant);
            var chest = PlaceModel("Environment/style_test_chest", H + new Vector3(1.9f, 0f, -5.9f), 180f);
            PaintGenerated(chest, "style_test_chest");
            var them = new[] { merchant, chest };

            Shot("1-as-now");
            void ForMaterials(System.Action<Material> what)
            {
                foreach (var go in them)
                    foreach (var r in go.GetComponentsInChildren<Renderer>())
                    {
                        var mats = r.sharedMaterials.Select(m => m == null ? null : new Material(m)).ToArray();
                        foreach (var m in mats)
                            if (m != null)
                                what(m);
                        r.sharedMaterials = mats;
                    }
            }
            ForMaterials(m => m.SetFloat("_OutlineWidth", 2.8f));
            Shot("2-heavier-outline");
            ForMaterials(m => m.SetFloat("_OutlineWidth", 1.6f));
            // A crisper texture: an unsharp mask (radius 2 px, amount 1.2) and a little more contrast about the middle.
            Texture2D Crisp(Texture t)
            {
                var src = new Texture2D(2, 2);
                src.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(t)));
                int w = src.width, h = src.height;
                var px = src.GetPixels();
                var blur = new Color[px.Length];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        Color sum = Color.clear;
                        for (int dy = -2; dy <= 2; dy++)
                            for (int dx = -2; dx <= 2; dx++)
                                sum += px[Mathf.Clamp(y + dy, 0, h - 1) * w + Mathf.Clamp(x + dx, 0, w - 1)];
                        blur[y * w + x] = sum / 25f;
                    }
                for (int i = 0; i < px.Length; i++)
                {
                    Color c = px[i] + (px[i] - blur[i]) * 1.2f;
                    c = (c - new Color(0.5f, 0.5f, 0.5f, 0f)) * 1.12f + new Color(0.5f, 0.5f, 0.5f, 0f);
                    px[i] = new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), 1f);
                }
                var o = new Texture2D(w, h, TextureFormat.RGBA32, true);
                o.SetPixels(px);
                o.Apply();
                return o;
            }
            var crisp = new Dictionary<Texture, Texture2D>();
            ForMaterials(m =>
            {
                var t = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
                if (t == null)
                    return;
                if (!crisp.ContainsKey(t))
                    crisp[t] = Crisp(t);
                m.SetTexture("_BaseMap", crisp[t]);
            });
            Shot("3-crisper-texture");
            ForMaterials(m => m.SetFloat("_OutlineWidth", 2.8f));
            Shot("4-both");
        }
        finally
        {
            EditorSceneManager.OpenScene(ScenePath);
        }
        return string.Join(", ", made);
    }

    // The third style tests beside the second (2026-11-25, the user: "I want to see the 3D-model compared to the
    // apprentice. Preferably idle, next to each other"): chest v2, Merchant v2, the Apprentice, Merchant v3 (the shared
    // WORLD_STYLE, deeper sculpted), chest v3, in a row before the hut, every one idle; from the game camera, closer
    // and lower, and the three figures close up.
    public static string LookdevCompare(string outDir)
    {
        Directory.CreateDirectory(outDir);
        const string ScenePath = "Assets/_Project/Scenes/Lab_HubLayout.unity";
        var made = new List<string>();
        try
        {
            EditorSceneManager.OpenScene(ScenePath);
            Vector3 H = GameObject.Find("The Ferryman's Hut").transform.position;
            var mainCam = Camera.main;
            var camGo = Object.Instantiate(mainCam.gameObject);
            foreach (var b in camGo.GetComponents<MonoBehaviour>())
                b.enabled = false;
            var cam = camGo.GetComponent<Camera>();
            mainCam.gameObject.SetActive(false);
            var rig = mainCam.GetComponent<CameraRig>();
            float gamePitch = rig != null ? rig.pitch : 50f, distance = rig != null ? rig.distance : 15f;
            Vector3 row = H + new Vector3(0f, 0f, -5.7f);
            void Shot(string name, Vector3 focus, float pitch, float yaw, float zoom)
            {
                var look = Quaternion.Euler(pitch, yaw, 0f);
                camGo.transform.SetPositionAndRotation(focus + look * new Vector3(0f, 0f, -distance * zoom), look);
                var rt = new RenderTexture(1920, 1080, 24) { antiAliasing = 4 };
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
                cam.targetTexture = null;
                RenderTexture.active = null;
                Object.DestroyImmediate(tex);
                rt.Release();
                made.Add(name);
            }
            void Idle(GameObject go)
            {
                var anim = go.GetComponentInChildren<Animation>();
                var idle = anim != null ? LookdevIdle(anim) : null;
                if (idle != null)
                    idle.SampleAnimation(anim.gameObject, idle.length * 0.3f);
            }
            GameObject Put(string path, string name, float east)
            {
                var go = PlaceModel(path, row + new Vector3(east, 0f, 0f), 180f);
                PaintGenerated(go, name);
                Idle(go);
                return go;
            }
            var apprentice = Object.FindAnyObjectByType<Apprentice>();
            apprentice.transform.position = row + new Vector3(0f, 0.02f, 0f);
            apprentice.transform.rotation = Quaternion.LookRotation(Vector3.back); // (facing the camera)
            Idle(apprentice.gameObject);
            Put("Environment/style_test_chest", "style_test_chest", -2.7f);
            Put("Characters/style_test_merchant4_gen", "style_test_merchant4_gen", -1.25f);   // (2026-11-25: the creature, in v2's place)
            Put("Characters/style_test_merchant3_gen", "style_test_merchant3_gen", 1.25f);
            Put("Environment/style_test_chest3", "style_test_chest3", 2.7f);

            Shot("1-game-camera", row, gamePitch, 0f, 0.6f);
            Shot("2-closer-lower", row + Vector3.up * 0.6f, 22f, 0f, 0.42f);
            Shot("3-figures-close", row + Vector3.up * 0.7f, 18f, 0f, 0.27f);
            Shot("4-three-quarter", row + Vector3.up * 0.6f, 25f, -30f, 0.42f);
        }
        finally
        {
            EditorSceneManager.OpenScene(ScenePath);
        }
        return string.Join(", ", made);
    }

    // The hut as it now stands in Lab_HubLayout (2026-11-25: rebuilt plain, in the jetty's style: weatherboards laid
    // across, flat tones, no generated things), the Apprentice by its door: from the game camera, closer, a lower
    // three-quarter view, and inside (its roof faded, as when you're in).
    public static string LookdevHutPlain(string outDir)
    {
        Directory.CreateDirectory(outDir);
        const string ScenePath = "Assets/_Project/Scenes/Lab_HubLayout.unity";
        var made = new List<string>();
        try
        {
            EditorSceneManager.OpenScene(ScenePath);
            var hut = GameObject.Find("The Ferryman's Hut").transform;
            Vector3 H = hut.position;
            var mainCam = Camera.main;
            var camGo = Object.Instantiate(mainCam.gameObject);
            foreach (var b in camGo.GetComponents<MonoBehaviour>())
                b.enabled = false;
            var cam = camGo.GetComponent<Camera>();
            mainCam.gameObject.SetActive(false);
            var rig = mainCam.GetComponent<CameraRig>();
            float gamePitch = rig != null ? rig.pitch : 50f, distance = rig != null ? rig.distance : 15f;
            void Shot(string name, Vector3 focus, float pitch, float yaw, float zoom)
            {
                var look = Quaternion.Euler(pitch, yaw, 0f);
                camGo.transform.SetPositionAndRotation(focus + look * new Vector3(0f, 0f, -distance * zoom), look);
                var rt = new RenderTexture(1920, 1080, 24) { antiAliasing = 4 };
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
                cam.targetTexture = null;
                RenderTexture.active = null;
                Object.DestroyImmediate(tex);
                rt.Release();
                made.Add(name);
            }
            var apprentice = Object.FindAnyObjectByType<Apprentice>();
            apprentice.transform.position = H + new Vector3(-1.3f, 0.02f, -4.2f);
            apprentice.transform.rotation = Quaternion.LookRotation(new Vector3(0.4f, 0f, -1f));
            var anim = apprentice.GetComponentInChildren<Animation>();
            if (anim != null && LookdevIdle(anim) is AnimationClip idle)
                idle.SampleAnimation(anim.gameObject, idle.length * 0.3f);
            Vector3 mid = H + new Vector3(1.2f, 0f, 0f);
            Shot("1-game-camera", mid, gamePitch, 0f, 1f);
            Shot("2-closer-at-the-door", H + new Vector3(0.6f, 0.6f, -3.6f), gamePitch, 0f, 0.6f);
            Shot("3-three-quarter-low", mid + Vector3.up * 1.4f, 24f, -35f, 0.75f);
            Shot("4-from-the-north-east", mid + Vector3.up * 1.4f, 26f, 145f, 0.8f);
            var roof = hut.GetComponentsInChildren<Transform>(true).First(t => t.name.StartsWith("ferryman_hut_roof"));
            roof.gameObject.SetActive(false);
            apprentice.transform.position = H + new Vector3(1.2f, 0.34f, -0.4f);
            Shot("5-inside", H + new Vector3(0.9f, 0.5f, 0f), gamePitch, 0f, 0.72f);
        }
        finally
        {
            EditorSceneManager.OpenScene(ScenePath);
        }
        return string.Join(", ", made);
    }

    static bool InOtherHutModel(Transform t, Transform part)
    {
        for (; t != null && t != part; t = t.parent)
            if (t.name.StartsWith("ferryman_hut_"))
                return true;
        return false;
    }

    static bool HasGenParent(Transform t)
    {
        for (; t != null; t = t.parent)
            if (t.name.StartsWith("hut_gen"))
                return true;
        return false;
    }

    static Texture2D Cells(int w, int h, string[] tones, string moss, float mossChance, int seed)
    {
        var rng = new System.Random(seed);
        var t = new Texture2D(w, h, TextureFormat.RGB24, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
        var px = new Color[w * h];
        for (int i = 0; i < px.Length; i++)
            px[i] = Hex(moss != null && rng.NextDouble() < mossChance ? moss : tones[rng.Next(tones.Length)]);
        t.SetPixels(px);
        t.Apply();
        return t;
    }

    static string LookdevHut(string outDir, int mode)
    {
        Directory.CreateDirectory(outDir);
        const string ScenePath = "Assets/_Project/Scenes/Lab_HubLayout.unity";
        var made = new List<string>();
        try
        {
            EditorSceneManager.OpenScene(ScenePath);
            var hut = GameObject.Find("The Ferryman's Hut").transform;
            Vector3 H = hut.position;
            var mainCam = Camera.main;
            var camGo = Object.Instantiate(mainCam.gameObject);
            foreach (var b in camGo.GetComponents<MonoBehaviour>())
                b.enabled = false;
            var cam = camGo.GetComponent<Camera>();
            mainCam.gameObject.SetActive(false);
            float pitch = 50f, distance = 15f;
            var rig = mainCam.GetComponent<CameraRig>();
            if (rig != null) { pitch = rig.pitch; distance = rig.distance; }

            void Shot(string name, Vector3 focus, float zoom)
            {
                camGo.transform.SetPositionAndRotation(focus + Quaternion.Euler(pitch, 0f, 0f) * new Vector3(0f, 0f, -distance * zoom),
                                                       Quaternion.Euler(pitch, 0f, 0f));
                var rt = new RenderTexture(1600, 900, 24);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
                cam.targetTexture = null;
                RenderTexture.active = null;
                Object.DestroyImmediate(tex);
                rt.Release();
                made.Add(name);
            }

            // The characters, before the door, posed in their idle.
            GameObject Pose(GameObject go)
            {
                var anim = go.GetComponentInChildren<Animation>();
                var idle = anim != null ? LookdevIdle(anim) : null;
                if (idle != null)
                    idle.SampleAnimation(anim.gameObject, idle.length * 0.3f);
                return go;
            }
            var apprentice = Object.FindAnyObjectByType<Apprentice>();
            apprentice.transform.position = H + new Vector3(0.9f, 0.02f, -5.1f);
            apprentice.transform.rotation = Quaternion.Euler(0f, 200f, 0f) * apprentice.transform.rotation;
            Pose(apprentice.gameObject);
            if (mode == 3)
            {
                var st = PlaceModel("Characters/style_test_merchant_gen", H + new Vector3(-1.4f, 0f, -4.7f), 160f);
                PaintGenerated(st, "style_test_merchant_gen");
                Pose(st);
            }
            else if (mode == 2)
            {
                var sty = PlaceModel("Characters/merchant_sty", H + new Vector3(-1.4f, 0f, -4.7f), 160f);
                PaintGenerated(sty, "merchant_sty");
                Pose(sty);
            }
            else
                Pose(MerchantFigure("Merchant (lookdev)", H + new Vector3(-1.4f, 0f, -4.7f), 160f, 1.4f));
            var laden = Place("Characters/laden", H + new Vector3(3.6f, 0f, -5.6f), 215f);
            Pose(laden);

            Vector3 front = H + new Vector3(1.0f, 0f, -3.2f), inside = H + new Vector3(0.6f, 0.32f, -0.4f);
            var roof = hut.Find("ferryman_hut_roof") ?? hut.GetComponentsInChildren<Transform>(true).First(t => t.name.StartsWith("ferryman_hut_roof"));

            if (mode >= 1)
            {
                // The simple hut in place of the hut's own meshes (its things, lights and glows stay where they are).
                var boards = Cells(6, 1, new[] { "#5a4538", "#4e3d31", "#634d3e", "#57504a", "#523f33", "#5e4a3c" }, null, 0f, 1);
                var shingles = Cells(6, 10, new[] { "#5f5852", "#6a625a", "#544e49" }, "#4d5640", 0.1f, 2);
                var stones = Cells(5, 8, new[] { "#58544f", "#625d58", "#4e4a46" }, null, 0f, 3);
                foreach (var part in new[] { "ferryman_hut_ground", "ferryman_hut_roof" })
                {
                    var old = hut.GetComponentsInChildren<Transform>(true).First(t => t.name.StartsWith(part));
                    // (its own mesh, on the model's root or a child of it: not his things, the hatch, the stools)
                    foreach (var r in old.GetComponentsInChildren<Renderer>(true))
                        if (!HasGenParent(r.transform) && !InOtherHutModel(r.transform, old))
                            r.enabled = false;
                    var swap = PlaceModel("Environment/" + part.Replace("ferryman_hut_", "ferryman_hut_simple_"), old.position, 0f);
                    swap.transform.SetParent(old, true);
                    foreach (var r in swap.GetComponentsInChildren<Renderer>())
                    {
                        var mats = r.sharedMaterials;
                        for (int i = 0; i < mats.Length; i++)
                        {
                            string n = mats[i] != null ? mats[i].name : "";
                            Texture2D tex = n.StartsWith("HutBoards") || n.StartsWith("HutTimber") ? boards
                                          : n.StartsWith("HutShingles") ? shingles : n.StartsWith("HutStone") ? stones : null;
                            if (tex == null)
                                continue;
                            var m = new Material(Shader.Find("MyGame/Toon"));
                            m.CopyPropertiesFromMaterial(mats[i]);
                            m.SetTexture("_BaseMap", tex);
                            m.SetColor("_BaseColor", n.StartsWith("HutBoardsDark") ? new Color(0.82f, 0.82f, 0.82f) : n.StartsWith("HutTimber") ? new Color(0.72f, 0.7f, 0.68f) : Color.white);
                            mats[i] = m;
                        }
                        r.sharedMaterials = mats;
                    }
                }
                if (mode == 3)
                {
                    GameObject New(string model, Vector3 at, float yaw)
                    {
                        var go = PlaceModel(model, at, yaw);
                        PaintGenerated(go, model.Substring(model.IndexOf('/') + 1));
                        return go;
                    }
                    // The new chest in the old one's place; the boathook in the corner; her, in the room.
                    var oldChest = hut.GetComponentsInChildren<Transform>(true).First(t => t.name.StartsWith("hut_gen_chest"));
                    var chest = New("Environment/style_test_chest", oldChest.position, 0f);
                    chest.transform.rotation = oldChest.rotation;
                    oldChest.gameObject.SetActive(false);
                    New("Environment/style_test_boathook", H + new Vector3(-3.25f, 0.32f, -2.35f), 90f);
                    Pose(New("Characters/style_test_merchant_gen", H + new Vector3(-0.3f, 0.32f, -1.4f), 200f));
                    roof.gameObject.SetActive(false);
                    Shot("H-style-test-simple-hut-inside", inside, 0.75f);
                    roof.gameObject.SetActive(true);
                    // And by the old hut.
                    hut.gameObject.SetActive(false);
                    Place("Environment/hub_hut", H, 0f);
                    Place("Environment/hub_hut_roof", H, 0f);
                    var porchH = Place("Environment/tower_props_lantern", H + new Vector3(-1.0f, 0.28f, -2.32f), 0f);
                    Flicker(PointLight(porchH.transform, GlowCentre(porchH, "HangingLantern_Glow") + Vector3.back * 0.3f, 6f, 2.6f, LanternLight), 0.1f, 5f, 0.01f);
                    foreach (float e in new[] { -3.2f, 3.2f })
                        PointLight(null, H + new Vector3(e, 1.6f, 0f), 4.5f, 1.2f, LanternLight);
                    New("Environment/style_test_chest", H + new Vector3(-2.2f, 0f, -3.1f), 15f);
                    New("Environment/style_test_boathook", H + new Vector3(2.1f, 0f, -2.55f), 0f);
                    Shot("H-style-test-old-hut-outside", front, 0.85f);
                    return string.Join(", ", made);
                }
                if (mode == 2)
                {
                    // His things stylised, in their places.
                    foreach (var t in hut.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("hut_gen_")).ToList())
                    {
                        string model = t.name.Replace("hut_gen_", "hut_sty_");
                        if (AssetDatabase.LoadAssetAtPath<GameObject>(Models + "Environment/" + model + ".fbx") == null)
                            continue;
                        var go = PlaceModel("Environment/" + model, t.position, 0f);
                        go.transform.rotation = t.rotation;
                        PaintGenerated(go, model);
                        go.transform.SetParent(t.parent, true);
                        t.gameObject.SetActive(false);
                    }
                    Shot("G-stylised-simple-hut-outside", front, 0.85f);
                    roof.gameObject.SetActive(false);
                    Shot("G-stylised-simple-hut-inside", inside, 0.75f);
                    roof.gameObject.SetActive(true);
                    // And by the old hut.
                    hut.gameObject.SetActive(false);
                    Place("Environment/hub_hut", H, 0f);
                    Place("Environment/hub_hut_roof", H, 0f);
                    var porchG = Place("Environment/tower_props_lantern", H + new Vector3(-1.0f, 0.28f, -2.32f), 0f);
                    Flicker(PointLight(porchG.transform, GlowCentre(porchG, "HangingLantern_Glow") + Vector3.back * 0.3f, 6f, 2.6f, LanternLight), 0.1f, 5f, 0.01f);
                    foreach (float e in new[] { -3.2f, 3.2f })
                        PointLight(null, H + new Vector3(e, 1.6f, 0f), 4.5f, 1.2f, LanternLight);
                    GameObject StyThing(string model, Vector3 at, float yaw)
                    {
                        var go = PlaceModel("Environment/" + model, at, yaw);
                        PaintGenerated(go, model);
                        return go;
                    }
                    StyThing("hut_sty_rope_net", H + new Vector3(2.0f, 0f, -3.2f), 15f);
                    StyThing("hut_sty_obol_jar", H + new Vector3(-1.9f, 0f, -2.9f), 20f);
                    StyThing("hut_sty_chest", H + new Vector3(-3.6f, 0f, -2.6f), -60f);
                    StyThing("hut_sty_lantern", H + new Vector3(1.0f, 1.75f, -2.3f - 0.01f - 0.272f), -90f);
                    Shot("G-stylised-old-hut-outside", front, 0.85f);
                    return string.Join(", ", made);
                }
                Shot("E-simple-outside", front, 0.85f);
                roof.gameObject.SetActive(false);
                Shot("E-simple-inside", inside, 0.75f);
                // F: his things a little darker (they belong to the room, and still stand out).
                foreach (var r in hut.GetComponentsInChildren<Renderer>(true).Where(r => HasGenParent(r.transform)))
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                        if (mats[i] != null && mats[i].HasProperty("_BaseColor") && !mats[i].name.Contains("Glow"))
                        {
                            var m = new Material(mats[i]);
                            m.SetColor("_BaseColor", new Color(0.72f, 0.7f, 0.68f));
                            mats[i] = m;
                        }
                    r.sharedMaterials = mats;
                }
                Shot("F-simple-darker-things-inside", inside, 0.75f);
                roof.gameObject.SetActive(true);
                Shot("F-simple-darker-things-outside", front, 0.85f);
                return string.Join(", ", made);
            }

            // A: as it is.
            Shot("A-now-outside", front, 0.85f);
            roof.gameObject.SetActive(false);
            Shot("A-now-inside", inside, 0.75f);
            roof.gameObject.SetActive(true);

            // B: its shape, flat-toned (each of the six painted boards one flat colour: the old planks' browns).
            var strips = new Texture2D(6, 1, TextureFormat.RGB24, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            strips.SetPixels(new[] { "#6e5746", "#5f4b3d", "#7a6250", "#6a6158", "#66503f", "#735c4a" }.Select(Hex).ToArray());
            strips.Apply();
            foreach (var r in hut.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string n = mats[i] != null ? mats[i].name : "";
                    Color? flat = n.StartsWith("HutShingles") ? Hex("#8c8277") : n.StartsWith("HutStone") ? Hex("#6f6b66") : (Color?)null;
                    bool boards = n.StartsWith("HutBoards") || n.StartsWith("HutTimber");
                    if (flat == null && !boards)
                        continue;
                    var m = new Material(mats[i]);
                    if (boards)
                    {
                        m.SetTexture("_BaseMap", strips);
                        m.SetColor("_BaseColor", n.StartsWith("HutBoardsDark") ? new Color(0.8f, 0.8f, 0.8f) : n.StartsWith("HutTimber") ? new Color(0.75f, 0.72f, 0.7f) : Color.white);
                    }
                    else
                    {
                        m.SetTexture("_BaseMap", null);
                        m.SetColor("_BaseColor", flat.Value);
                    }
                    mats[i] = m;
                }
                r.sharedMaterials = mats;
            }
            Shot("B-flat-outside", front, 0.85f);
            roof.gameObject.SetActive(false);
            Shot("B-flat-inside", inside, 0.75f);
            roof.gameObject.SetActive(true);

            // C and D: the old simple hut (hub.py's), the new one gone.
            hut.gameObject.SetActive(false);
            Place("Environment/hub_hut", H, 0f);
            Place("Environment/hub_hut_roof", H, 0f);
            var porch = Place("Environment/tower_props_lantern", H + new Vector3(-1.0f, 0.28f, -2.32f), 0f);
            Flicker(PointLight(porch.transform, GlowCentre(porch, "HangingLantern_Glow") + Vector3.back * 0.3f, 6f, 2.6f, LanternLight), 0.1f, 5f, 0.01f);
            foreach (float e in new[] { -3.2f, 3.2f })
                PointLight(null, H + new Vector3(e, 1.6f, 0f), 4.5f, 1.2f, LanternLight);
            Shot("D-old-plain-outside", front, 0.85f);
            // C: with a few generated things set out by it.
            GameObject Thing(string model, Vector3 at, float yaw)
            {
                var go = PlaceModel("Environment/" + model, at, yaw);
                PaintGenerated(go, model);
                return go;
            }
            Thing("hut_gen_rope_net", H + new Vector3(2.0f, 0f, -3.2f), 15f);
            Thing("hut_gen_obol_jar", H + new Vector3(-1.9f, 0f, -2.9f), 20f);
            Thing("hut_gen_chest", H + new Vector3(-3.6f, 0f, -2.6f), -60f);
            var lamp = Thing("hut_gen_lantern", H + new Vector3(1.0f, 1.75f, -2.3f - 0.01f - 0.272f), -90f);
            Shot("C-old-with-generated-things-outside", front, 0.85f);
        }
        finally
        {
            EditorSceneManager.OpenScene(ScenePath); // (as it was: nothing saved)
        }
        return string.Join(", ", made);
    }

    // The Hub's growth, code-built (hub_foliage) beside generated (hub_gen: the test of 2026-11-26), in pairs on the
    // grass south-west of the hut: the willow, the cypress, the dead tree, the bush; the bonfire's pit. A row for
    // each, the code-built nearer the camera.
    public static string LookdevGrowth(string outDir)
    {
        Directory.CreateDirectory(outDir);
        const string ScenePath = "Assets/_Project/Scenes/Lab_HubLayout.unity";
        var made = new List<string>();
        try
        {
            EditorSceneManager.OpenScene(ScenePath);
            Vector3 H = GameObject.Find("The Ferryman's Hut").transform.position;
            var mainCam = Camera.main;
            var camGo = Object.Instantiate(mainCam.gameObject);
            foreach (var b in camGo.GetComponents<MonoBehaviour>())
                b.enabled = false;
            var cam = camGo.GetComponent<Camera>();
            mainCam.gameObject.SetActive(false);
            var rig = mainCam.GetComponent<CameraRig>();
            float gamePitch = rig != null ? rig.pitch : 50f, distance = rig != null ? rig.distance : 15f;
            void Shot(string name, Vector3 focus, float pitch, float yaw, float zoom)
            {
                var look = Quaternion.Euler(pitch, yaw, 0f);
                camGo.transform.SetPositionAndRotation(focus + look * new Vector3(0f, 0f, -distance * zoom), look);
                var rt = new RenderTexture(1920, 1080, 24) { antiAliasing = 4 };
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
                cam.targetTexture = null;
                RenderTexture.active = null;
                Object.DestroyImmediate(tex);
                rt.Release();
                made.Add(name);
            }
            // (pairs side by side, code-built left, generated right; the island's own growth cleared round them)
            Vector3 row = H + new Vector3(-1f, 0f, -12f);
            foreach (var grows in GameObject.Find("What Grows").GetComponentsInChildren<Transform>())
                if (grows.parent != null && grows.parent.name == "What Grows" && Vector3.Distance(grows.position, row) < 16f)
                    grows.gameObject.SetActive(false);
            Vector3 Ground(Vector3 p) => Physics.Raycast(p + Vector3.up * 20f, Vector3.down, out var hit, 40f) ? hit.point : p;
            GameObject Pair(string code, string gen, float x, float apart)
            {
                PlaceModel("Environment/" + code, Ground(row + new Vector3(x, 0f, 0f)), 20f);
                var g = PlaceModel("Environment/" + gen, Ground(row + new Vector3(x + apart, 0f, 0f)), 20f);
                if (!gen.StartsWith("fire_"))
                    PaintGenerated(g, gen);
                return g;
            }
            Pair("hub_foliage_willow", "hub_gen_willow", -13f, 6f);
            Pair("hub_foliage_cypress", "hub_gen_cypress", -0.5f, 3.5f);
            Pair("hub_foliage_dead", "hub_gen_dead", 6.5f, 4.5f);
            Pair("hub_foliage_bush", "hub_gen_bush", 1.5f, 1.8f).name = "x";
            var pit = PlaceModel("Environment/hub_gen_fire_pit", Ground(row + new Vector3(-4.5f, 0f, -4.5f)), 0f);
            PaintGenerated(pit, "hub_gen_fire_pit");
            PlaceModel("Environment/fire_bonfire_flames", Ground(row + new Vector3(-4.5f, 0f, -4.5f)), 0f);
            PlaceModel("Environment/fire_bonfire", Ground(row + new Vector3(-8.5f, 0f, -4.5f)), 0f);
            Shot("1-all-game-camera", row + new Vector3(-2f, 1f, -1f), gamePitch, 0f, 1.7f);
            Shot("2-trees-lower", row + new Vector3(-3f, 3f, 0f), 18f, 0f, 1.6f);
            Shot("3-bush-and-fire", row + new Vector3(-3f, 0.5f, -2.5f), 40f, 0f, 0.65f);
        }
        finally
        {
            EditorSceneManager.OpenScene(ScenePath); // (as it was: nothing saved)
        }
        return string.Join(", ", made);
    }

    // (2026-11-26, later: the hut's things moved and generated, the generated boat and road lamp: for Claude's own check)
    public static string LookdevThings(string outDir)
    {
        Directory.CreateDirectory(outDir);
        const string ScenePath = "Assets/_Project/Scenes/Lab_HubLayout.unity";
        var made = new List<string>();
        try
        {
            EditorSceneManager.OpenScene(ScenePath);
            var hut = GameObject.Find("The Ferryman's Hut").transform;
            Vector3 H = hut.position;
            var mainCam = Camera.main;
            var camGo = Object.Instantiate(mainCam.gameObject);
            foreach (var b in camGo.GetComponents<MonoBehaviour>())
                b.enabled = false;
            var cam = camGo.GetComponent<Camera>();
            mainCam.gameObject.SetActive(false);
            var rig = mainCam.GetComponent<CameraRig>();
            float gamePitch = rig != null ? rig.pitch : 50f, distance = rig != null ? rig.distance : 15f;
            void Shot(string name, Vector3 focus, float pitch, float yaw, float zoom)
            {
                var look = Quaternion.Euler(pitch, yaw, 0f);
                camGo.transform.SetPositionAndRotation(focus + look * new Vector3(0f, 0f, -distance * zoom), look);
                var rt = new RenderTexture(1920, 1080, 24) { antiAliasing = 4 };
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
                cam.targetTexture = null;
                RenderTexture.active = null;
                Object.DestroyImmediate(tex);
                rt.Release();
                made.Add(name);
            }
            var apprentice = Object.FindAnyObjectByType<Apprentice>();
            var roof = hut.GetComponentsInChildren<Transform>(true).First(t => t.name.StartsWith("ferryman_hut_roof"));
            roof.gameObject.SetActive(false);
            apprentice.transform.position = H + new Vector3(0.2f, 0.34f, -1.6f);
            Shot("1-inside", H + new Vector3(1.2f, 0.5f, 0f), gamePitch, 0f, 0.72f);
            Shot("2-desk-close", H + new Vector3(2.6f, 1.1f, 2.3f), 40f, 0f, 0.22f);
            Shot("3-bed-and-rug", H + new Vector3(1.2f, 0.6f, -0.3f), 62f, 0f, 0.55f);
            roof.gameObject.SetActive(true);
            var boat = Object.FindAnyObjectByType<Boat>();
            apprentice.transform.position = boat.seat.position;
            Shot("4-boat-game-camera", boat.transform.position, gamePitch, 0f, 0.55f);
            Shot("5-boat-side", boat.transform.position + Vector3.up * 0.6f, 15f, boat.transform.eulerAngles.y - 70f, 0.3f);
            var lamp = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).First(t => t.name.StartsWith("hub_gen_lamp"));
            Shot("6-lamp-game-camera", lamp.position + Vector3.up, gamePitch, 0f, 0.45f);
            Shot("7-lamp-low", lamp.position + Vector3.up * 1.4f, 10f, 30f, 0.25f);
            Shot("8-the-way-to-the-jetty", H + new Vector3(7.5f, 0f, -7.5f), gamePitch, 0f, 1.05f); // (the hut at (0, -20) in the level, the jetty from (13, -29))
        }
        finally
        {
            EditorSceneManager.OpenScene(ScenePath); // (as it was: nothing saved)
        }
        return string.Join(", ", made);
    }

    // (2026-11-26, the user: "the oar clips a bit into the boat when its rowing"): the Apprentice sat in the boat, its
    // Row clip at points through a stroke (frames of 49), from the game camera and low beside it: for Claude's checks.
    public static string LookdevRowing(string outDir)
    {
        Directory.CreateDirectory(outDir);
        const string ScenePath = "Assets/_Project/Scenes/Lab_HubLayout.unity";
        var made = new List<string>();
        try
        {
            EditorSceneManager.OpenScene(ScenePath);
            var mainCam = Camera.main;
            var camGo = Object.Instantiate(mainCam.gameObject);
            foreach (var b in camGo.GetComponents<MonoBehaviour>())
                b.enabled = false;
            var cam = camGo.GetComponent<Camera>();
            mainCam.gameObject.SetActive(false);
            var rig = mainCam.GetComponent<CameraRig>();
            float gamePitch = rig != null ? rig.pitch : 50f, distance = rig != null ? rig.distance : 15f;
            void Shot(string name, Vector3 focus, float pitch, float yaw, float zoom)
            {
                var look = Quaternion.Euler(pitch, yaw, 0f);
                camGo.transform.SetPositionAndRotation(focus + look * new Vector3(0f, 0f, -distance * zoom), look);
                var rt = new RenderTexture(960, 640, 24) { antiAliasing = 4 };
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(960, 640, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 960, 640), 0, 0);
                File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
                cam.targetTexture = null;
                RenderTexture.active = null;
                Object.DestroyImmediate(tex);
                rt.Release();
                made.Add(name);
            }
            var boat = Object.FindAnyObjectByType<Boat>();
            var apprentice = Object.FindAnyObjectByType<Apprentice>();
            apprentice.transform.SetPositionAndRotation(boat.seat.position, boat.transform.rotation);
            var anim = apprentice.GetComponentInChildren<Animation>();
            AnimationClip row = null;
            foreach (var skin in apprentice.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                skin.forceMatrixRecalculationPerRender = true; // (each sample skinned afresh: within one call they all showed the first pose)
            foreach (AnimationState st in anim)
                if (st.name == "Row" || st.name.EndsWith("|Row"))
                    row = st.clip;
            float yaw = boat.transform.eulerAngles.y;
            foreach (int f in new[] { 1, 9, 14, 19, 25, 33 })
            {
                row.SampleAnimation(anim.gameObject, row.length * (f - 1) / 48f);
                Shot($"f{f:00}-game", boat.transform.position + Vector3.up * 0.4f, gamePitch, 0f, 0.3f);
                Shot($"f{f:00}-side", boat.transform.position + Vector3.up * 0.4f, 8f, yaw - 90f, 0.24f);
                Shot($"f{f:00}-stern", boat.transform.position + Vector3.up * 0.5f, 12f, yaw, 0.24f);
            }
        }
        finally
        {
            EditorSceneManager.OpenScene(ScenePath); // (as it was: nothing saved)
        }
        return string.Join(", ", made);
    }

    // (2026-11-26, Small Rock's look: any spot of the Hub level (its e, n: the level's metres are the world's), from the
    // game camera, nearer, and low from the south-east: for Claude's checks)
    public static string LookdevArea(string outDir, float e, float n, float zoom)
    {
        Directory.CreateDirectory(outDir);
        const string ScenePath = "Assets/_Project/Scenes/Lab_HubLayout.unity";
        var made = new List<string>();
        try
        {
            EditorSceneManager.OpenScene(ScenePath);
            var mainCam = Camera.main;
            var camGo = Object.Instantiate(mainCam.gameObject);
            foreach (var b in camGo.GetComponents<MonoBehaviour>())
                b.enabled = false;
            var cam = camGo.GetComponent<Camera>();
            mainCam.gameObject.SetActive(false);
            var rig = mainCam.GetComponent<CameraRig>();
            float gamePitch = rig != null ? rig.pitch : 50f, distance = rig != null ? rig.distance : 15f;
            void Shot(string name, Vector3 focus, float pitch, float yaw, float z)
            {
                var look = Quaternion.Euler(pitch, yaw, 0f);
                camGo.transform.SetPositionAndRotation(focus + look * new Vector3(0f, 0f, -distance * z), look);
                var rt = new RenderTexture(1920, 1080, 24) { antiAliasing = 4 };
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
                cam.targetTexture = null;
                RenderTexture.active = null;
                Object.DestroyImmediate(tex);
                rt.Release();
                made.Add(name);
            }
            Vector3 at = new Vector3(e, 0f, n);
            if (Physics.Raycast(at + Vector3.up * 30f, Vector3.down, out var hit, 60f))
                at = hit.point;
            Shot("1-game-camera", at, gamePitch, 0f, zoom);
            Shot("2-nearer", at, gamePitch, 0f, zoom * 0.5f);
            Shot("3-low-from-the-south-east", at + Vector3.up * 1.2f, 22f, -40f, zoom * 0.6f);
        }
        finally
        {
            EditorSceneManager.OpenScene(ScenePath); // (as it was: nothing saved)
        }
        return string.Join(", ", made);
    }
}
