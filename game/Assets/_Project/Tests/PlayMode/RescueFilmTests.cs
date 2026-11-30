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
    // Not a check: a film of the Hub's first increment played through (2026-11-26, the user: "make a movie when you walk
    // around on the first island, then row the boat to the second, fight the archers and rescue the NPC. You can use
    // cheats"): from the Ferryman's hut, past the bonfire and down the lamp-lit way to his jetty; the oars; round the
    // south of his isle to Small Rock; ashore; both archers beaten (cheats: the Apprentice can't be hurt for long and every
    // blow that lands scatters); the cage opened, the merchant heard out; back in the boat with him and off towards the
    // respite. JPEG frames at a fixed 30 fps and a log of every sound, as HutFilmTests (tools/audio/mix_recording.py
    // mixes them; ffmpeg makes the MP4). Runs only when RESCUE_FILM is a folder (set in the Editor's own process).
    public class RescueFilmTests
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
        Apprentice apprentice;
        ScriptedInput input;

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        [UnityTest]
        public IEnumerator Film_TheMerchantsRescue()
        {
            dir = Environment.GetEnvironmentVariable("RESCUE_FILM");
            if (string.IsNullOrEmpty(dir))
                Assert.Ignore("set RESCUE_FILM to film");
            Directory.CreateDirectory(Path.Combine(dir, "frames"));
            foreach (var old in Directory.GetFiles(Path.Combine(dir, "frames"), "*.jpg"))
                File.Delete(old);

            Time.captureDeltaTime = 0f;
            yield return SceneManager.LoadSceneAsync("Lab_HubLayout");
            yield return null;
            Time.captureFramerate = Fps;
            apprentice = UnityEngine.Object.FindAnyObjectByType<Apprentice>();
            input = new ScriptedInput();
            apprentice.Input = input;
            // (the cheats: hurt now and then, never for long; every blow that lands scatters)
            apprentice.postHitInvulnerability = 1000f;
            apprentice.lightDamage = 1000f;
            apprentice.heavyDamage = 1000f;
            Vector3 hut = GameObject.Find("The Ferryman's Hut").transform.position;
            Vector3 Ground(float e, float n)
            {
                var p = new Vector3(e, 8f, n);
                return Physics.Raycast(p, Vector3.down, out var hit, 16f, ~0, QueryTriggerInteraction.Ignore) ? hit.point : new Vector3(e, 0.5f, n);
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

            var boat = UnityEngine.Object.FindAnyObjectByType<Boat>();
            var rescue = UnityEngine.Object.FindAnyObjectByType<MerchantRescue>();
            Assert.IsNotNull(rescue, "the merchant's rescue");

            // Just out of his door, a moment for the camera to settle.
            apprentice.Teleport(Ground(hut.x - 0.4f, hut.z - 4.8f) + Vector3.up * 0.05f);
            for (int i = 0; i < 20; i++)
                yield return null;

            log = new Log { fps = Fps };
            listener = UnityEngine.Object.FindAnyObjectByType<AudioListener>().transform;
            foreach (var s in UnityEngine.Object.FindObjectsByType<AudioSource>())
                if (s.loop && s.isPlaying && s.clip != null)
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
                // ---- His isle: round the bonfire, along the lamps, down to the jetty and its boat.
                yield return Frames(25);
                foreach (var (e, n, pause) in new (float e, float n, int pause)[]
                         {
                             (-5.0f, -24.6f, 0), (-6.0f, -20.5f, 0), (-4.8f, -16.0f, 0),   // west along the hut, round its corner
                             (1.5f, -15.4f, 0), (7.2f, -16.4f, 0), (8.0f, -21.0f, 10),     // along behind it, round the lean-to
                             (5.2f, -25.2f, 0),                                            // back to the front, by the lamp
                             (-3.6f, -27.0f, 0), (-2.6f, -31.4f, 0), (0.4f, -31.6f, 20),   // round the bonfire's south side
                             (4.0f, -26.6f, 0), (8.2f, -28.0f, 0), (12.6f, -29.0f, 0),     // along the lamp-lit way
                             (19.0f, -29.0f, 0),                                           // out along the jetty
                         })
                    yield return WalkTo(Ground(e, n), 0.4f, pause);
                yield return WalkUntil(boat.MooredAt.ashore.position, () => apprentice.Nearby == (IInteractable)boat, 10);
                input.PressInteract(); // (Row)
                yield return Until(() => boat.Rowing && apprentice.CurrentState == Apprentice.State.Rowing, 3f);
                yield return Frames(30);

                // ---- Rowed round the south of his isle to Small Rock.
                var rock = rescue.islet;
                Assert.IsTrue(boat.Rowing, "aboard");
                // (moored on the jetty's north side: out east past its end first, then round its south)
                foreach (var (e, n) in new (float, float)[] { (29f, -25f), (31.5f, -33f), (24f, -45f), (4f, -51f), (-14f, -52f), (-26f, -56f) })
                    yield return RowTo(new Vector3(e, 0f, n), 2.5f);
                yield return RowTo(rock.mooring.position, 1.0f, () => boat.DockInReach == rock);
                Assert.AreEqual(rock, boat.DockInReach, $"rowed to Small Rock's landing (at {boat.transform.position})");
                input.Move = Vector2.zero;
                yield return Frames(12);
                input.PressInteract(); // (Step ashore)
                yield return Until(() => apprentice.CurrentState == Apprentice.State.Free, 3f);
                yield return Frames(20);
                Assert.AreEqual(Apprentice.State.Free, apprentice.CurrentState, "ashore on Small Rock");

                // ---- Its guards: up the rock to each archer in turn, locked on, struck till it scatters.
                foreach (var guard in rescue.guards.OrderBy(g => Flat(g.transform.position - apprentice.transform.position).magnitude))
                {
                    for (int f = 0; f < Fps * 25 && guard.IsAlive; f++)
                    {
                        Vector3 to = Flat(guard.transform.position - apprentice.transform.position);
                        if (to.magnitude > 1.6f)
                        {
                            input.Move = new Vector2(to.x, to.z).normalized;
                            yield return Frames(1);
                            continue;
                        }
                        input.Move = Vector2.zero;
                        if (apprentice.LockTarget != guard)
                            input.PressLock();
                        input.PressLight();
                        yield return Frames(14);
                    }
                    input.Move = Vector2.zero;
                    yield return Frames(40); // (its fall played out)
                }

                Assert.IsTrue(rescue.Clear, "his guards beaten");
                // ---- The cage opened; what he has to say.
                yield return WalkUntil(rescue.InteractPosition, () => apprentice.Nearby == (IInteractable)rescue, 10);
                Assert.AreEqual(rescue, apprentice.Nearby, "at the cage");
                input.PressInteract(); // (Open the cage)
                yield return Frames(20);
                for (int k = 0; k < 30 && apprentice.OpenMenu != null; k++)
                {
                    yield return Frames(80); // (each line read)
                    if (apprentice.OpenMenu is Conversation)
                        input.PressInteract();
                    else
                        apprentice.OpenMenu?.Close();
                }
                yield return Frames(30);

                // ---- Back to the boat: he comes aboard; off towards the respite.
                yield return WalkUntil(rock.ashore.position, () => apprentice.Nearby == (IInteractable)boat, 8);
                input.PressInteract(); // (Row)
                yield return Until(() => boat.Rowing && apprentice.CurrentState == Apprentice.State.Rowing, 3f);
                yield return Frames(60);
                foreach (var (e, n) in new (float, float)[] { (-24f, -50f), (-12f, -46f) })
                    yield return RowTo(new Vector3(e, 0f, n), 2.5f);
                input.Move = Vector2.zero;
                yield return Frames(45);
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
            Debug.Log($"[RescueFilm] {log.frames.Count} frames ({log.frames.Count / (float)Fps:F1} s), {log.shots.Count} sounds, {log.loops.Count} loops; " +
                      $"the merchant {rescue.State} -> {dir}");
        }

        // A number of frames, each one filmed.
        IEnumerator Frames(int n)
        {
            for (int i = 0; i < n; i++)
            {
                yield return null;
                Snap();
            }
        }

        IEnumerator Until(Func<bool> what, float within)
        {
            for (float t = 0f; !what() && t < within; t += Time.deltaTime)
                yield return Frames(1);
        }

        // Walked on foot to `goal` (the stick straight at it), then a pause.
        IEnumerator WalkTo(Vector3 goal, float near, int pause)
        {
            for (int i = 0; i < Fps * 8; i++)
            {
                Vector3 to = Flat(goal - apprentice.transform.position);
                if (to.magnitude < near)
                    break;
                input.Move = new Vector2(to.x, to.z).normalized;
                yield return Frames(1);
            }
            input.Move = Vector2.zero;
            yield return Frames(pause);
        }

        // Walked towards `goal` till `offered` (its prompt up: then stopped), then a pause.
        IEnumerator WalkUntil(Vector3 goal, Func<bool> offered, int pause)
        {
            for (int i = 0; i < Fps * 10 && !offered(); i++)
            {
                Vector3 to = Flat(goal - apprentice.transform.position);
                input.Move = to.magnitude > 0.2f ? new Vector2(to.x, to.z).normalized * Mathf.Clamp01(to.magnitude) : Vector2.zero;
                yield return Frames(1);
            }
            input.Move = Vector2.zero;
            yield return Frames(pause);
        }

        // Rowed to `goal` (the stick straight at it: it rows where the stick points), till near it or `arrived`.
        IEnumerator RowTo(Vector3 goal, float near, Func<bool> arrived = null)
        {
            for (int i = 0; i < Fps * 20; i++)
            {
                Vector3 to = Flat(goal - apprentice.transform.position);
                if (to.magnitude < near || (arrived != null && arrived()))
                    break;
                input.Move = new Vector2(to.x, to.z).normalized;
                yield return Frames(1);
            }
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
