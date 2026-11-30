using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MyGame.Tests
{
    // Not a check: a short film of the Ferryman's hut in Lab_HubLayout (2026-11-25, the user: "film a small film when you
    // run outside and inside the house"): the Apprentice runs up the path past the style test, in at the door (the roof
    // fades), round to the sea chest, and out again. JPEG frames at a fixed 30 fps and a log of every sound, as
    // RecordDemoTests (tools/audio/mix_recording.py mixes them; ffmpeg makes the MP4). Runs only when HUT_FILM is a
    // folder: set it in the Editor's own process (System.Environment.SetEnvironmentVariable) to run it from the open
    // Editor.
    public class HutFilmTests
    {
        const int Fps = 30, Width = 1280, Height = 720;

        [Serializable] class Frame { public float t, x, y, z, music; }
        [Serializable] class Shot { public float t, x, y, z, volume, pitch, blend, min, max; public string clip; }
        [Serializable] class Loop { public float x, y, z, volume, offset, blend, min, max; public string clip; }
        [Serializable] class Log { public int fps; public string music = ""; public List<Frame> frames = new List<Frame>(); public List<Shot> shots = new List<Shot>(); public List<Loop> loops = new List<Loop>(); }

        string dir;
        RenderTexture rt;
        Texture2D readback;
        Log log;
        Transform listener;
        float t0;

        [UnityTest]
        public IEnumerator Film_InAndOutOfTheHut()
        {
            dir = Environment.GetEnvironmentVariable("HUT_FILM");
            if (string.IsNullOrEmpty(dir))
                Assert.Ignore("set HUT_FILM to film");
            Directory.CreateDirectory(Path.Combine(dir, "frames"));
            foreach (var old in Directory.GetFiles(Path.Combine(dir, "frames"), "*.jpg"))
                File.Delete(old);

            Time.captureDeltaTime = 0f;
            yield return SceneManager.LoadSceneAsync("Lab_HubLayout");
            yield return null;
            Time.captureFramerate = Fps;
            var apprentice = UnityEngine.Object.FindAnyObjectByType<Apprentice>();
            var input = new ScriptedInput();
            apprentice.Input = input;
            Vector3 hut = GameObject.Find("The Ferryman's Hut").transform.position;
            Vector3 Ground(float e, float n)
            {
                var p = hut + new Vector3(e, 6f, n);
                return Physics.Raycast(p, Vector3.down, out var hit, 12f, ~0, QueryTriggerInteraction.Ignore) ? hit.point : hut + new Vector3(e, 0f, n);
            }

            var cam = Camera.main;
            rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = rt;
            readback = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>())
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
            }

            foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>().Where(c => c.name == "Lab Readout Canvas"))
                c.gameObject.SetActive(false);   // (the lab's readout: not for a film)

            // Out on the path south-east of the door, then a moment for the camera to settle there.
            apprentice.Teleport(Ground(-4.2f, -10.4f) + Vector3.up * 0.05f);
            for (int i = 0; i < 20; i++)
                yield return null;

            log = new Log { fps = Fps };
            listener = UnityEngine.Object.FindAnyObjectByType<AudioListener>().transform;
            var music = UnityEngine.Object.FindAnyObjectByType<MusicPlayer>();
            if (music != null && music.GetComponent<AudioSource>() is AudioSource ms && ms.clip != null)
                log.music = AssetPath(ms.clip);
            foreach (var s in UnityEngine.Object.FindObjectsByType<AudioSource>())
                if (s.loop && s.isPlaying && s.clip != null && (music == null || s.gameObject != music.gameObject))
                {
                    var p = s.transform.position;
                    log.loops.Add(new Loop { clip = AssetPath(s.clip), x = p.x, y = p.y, z = p.z, volume = s.volume, offset = s.time,
                                             blend = s.spatialBlend, min = s.minDistance, max = s.maxDistance });
                }
            t0 = Time.time;
            void OnPlayed(AudioClip clip, AudioSource s)
            {
                var p = s.transform.position;
                log.shots.Add(new Shot { t = Time.time - t0, clip = AssetPath(clip), x = p.x, y = p.y, z = p.z, volume = s.volume,
                                         pitch = s.pitch, blend = s.spatialBlend, min = s.minDistance, max = s.maxDistance });
            }
            Sfx.Played += OnPlayed;
            try
            {
                // (e, n from the hut's middle; a pause in frames once there)
                // (2026-11-26: from beside the bonfire; the journal read at the desk)
                var route = new (float e, float n, int pause, bool read)[]
                {
                    (-1.2f, -11.0f, 0, false),  // round the bonfire's south side
                    (1.4f, -8.0f, 0, false),    // past it, up towards the door
                    (0.3f, -5.2f, 0, false),    // the door steps
                    (0f, -2.4f, 0, false),      // in at the door
                    (2.1f, -1.75f, 75, true),   // to the desk: read the journal's first page
                    (-0.9f, 1.6f, 10, false),   // past the trapdoor to the sea chest
                    (-2.4f, -0.4f, 15, false),  // to the hearth's fire, on the rug
                    (3.6f, 0.3f, 12, false),    // across the room: a look into the lean-to
                    (0f, -2.4f, 0, false),      // back to the door
                    (-0.6f, -5.0f, 0, false),   // out and down the steps
                    (-1.9f, -5.9f, 20, false),  // to the merchant (the style test), the fire beyond
                };
                foreach (var (e, n, pause, read) in route)
                {
                    Vector3 goal = hut + new Vector3(e, 0f, n);
                    for (int i = 0; i < Fps * 6; i++)
                    {
                        Vector3 to = goal - apprentice.transform.position;
                        to.y = 0f;
                        if (to.magnitude < 0.35f)
                            break;
                        input.Move = new Vector2(to.x, to.z).normalized;
                        yield return null;
                        Snap();
                    }
                    input.Move = Vector2.zero;
                    if (read)
                        input.PressInteract();
                    for (int i = 0; i < pause; i++)
                    {
                        yield return null;
                        Snap();
                    }
                }
                for (int i = 0; i < 15; i++)
                {
                    yield return null;
                    Snap();
                }
            }
            finally
            {
                Sfx.Played -= OnPlayed;
                input.Move = Vector2.zero;
                cam.targetTexture = null;
                rt.Release();
                Time.captureFramerate = 0;
            }
            File.WriteAllText(Path.Combine(dir, "recording.json"), JsonUtility.ToJson(log));
            Debug.Log($"[HutFilm] {log.frames.Count} frames ({log.frames.Count / (float)Fps:F1} s), {log.shots.Count} sounds, {log.loops.Count} loops -> {dir}");
        }

        void Snap()
        {
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            readback.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            readback.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(Path.Combine(dir, "frames", $"{log.frames.Count:D5}.jpg"), readback.EncodeToJPG(90));
            var p = listener.position;
            log.frames.Add(new Frame { t = Time.time - t0, x = p.x, y = p.y, z = p.z, music = 1f });
        }

        static string AssetPath(AudioClip clip)
        {
#if UNITY_EDITOR
            return clip != null ? UnityEditor.AssetDatabase.GetAssetPath(clip) : "";
#else
            return "";
#endif
        }
    }
}
