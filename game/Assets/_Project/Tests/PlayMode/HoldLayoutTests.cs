using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MyGame.Tests
{
    // The Hold, the level (Lab_HoldLayout, from Levels/the_hold_spiral.json, as laid out in the level editor): one way
    // winding in to the Boss's chamber (the Kept tear out of its walls as you pass, the tutorial's messages on its
    // floor), a side way to a grotto (a Warm Stone; the door of eyes, which won't open), a shortcut back to the Mooring
    // post opened only from the antechamber, the arena sealed behind you while the Hold fights. Read from the level's
    // own file, so they follow it as it's changed.
    public class HoldLayoutTests
    {
        Apprentice apprentice;
        ScriptedInput input;

        [Serializable] sealed class Marker { public string code, label; public float e, n; }
        [Serializable] sealed class Level { public float scale = 1f; public Marker[] markers; }
        [Serializable] sealed class Spot { public float[] at; }
        [Serializable] sealed class Spots { public Spot[] eyes, presences; }

        static string LevelFile => Path.Combine(Application.dataPath, "_Project/Levels/the_hold_spiral.json");
        static Level TheLevel => JsonUtility.FromJson<Level>(File.ReadAllText(LevelFile));
        static Spots TheSpots => JsonUtility.FromJson<Spots>(File.ReadAllText(LevelFile.Replace(".json", ".spots.json")));
        static Marker[] Markers(string code) => TheLevel.markers.Where(m => m.code == code).ToArray();
        static Vector2 At(Marker m) => new Vector2(m.e, m.n) * TheLevel.scale;

        // Its paths' points (e, n), straight out of the file (Unity's JSON can't read nested lists).
        static List<List<Vector2>> Paths()
        {
            var text = File.ReadAllText(LevelFile);
            float scale = TheLevel.scale;
            float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
            return Regex.Matches(text, @"""points""\s*:\s*\[((?:\s*\[[^\]]*\]\s*,?)*)\s*\]").Cast<Match>()
                .Select(m => Regex.Matches(m.Groups[1].Value, @"\[\s*([-\d.eE+]+)\s*,\s*([-\d.eE+]+)\s*\]").Cast<Match>()
                    .Select(p => new Vector2(F(p.Groups[1].Value), F(p.Groups[2].Value)) * scale).ToList())
                .ToList();
        }

        // The way: the longest of them, start to Boss.
        static List<Vector2> TheWay() => Paths().OrderByDescending(p => p.Count).First();

        [UnitySetUp]
        public IEnumerator LoadIt()
        {
            Application.targetFrameRate = -1;
            Time.timeScale = 1f; // (a run cancelled mid-pause or mid-freeze leaves it at 0, and the Editor keeps it)
            Time.captureDeltaTime = 1f / 60f;
            yield return SceneManager.LoadSceneAsync("Lab_HoldLayout");
            yield return null;
            apprentice = UnityEngine.Object.FindAnyObjectByType<Apprentice>();
            apprentice.Input = input = new ScriptedInput();
            apprentice.postHitInvulnerability = 1000f; // (struck once, then left alone: the way is what's tested)
            if (!TestContext.CurrentContext.Test.Name.StartsWith("TheOpening"))
                UnityEngine.Object.FindAnyObjectByType<TheOpening>()?.Skip(); // (standing, the lantern at the hip: the way is what's tested)
            yield return new WaitForSeconds(0.3f);
        }

        // The game's opening: lying still in complete darkness (no light but the lantern's, and that out); it kindles, the
        // words come, then the prompt (nothing pressed before it does anything); taken, you rise, the cave's lights come
        // back, and only once you stand is the Hold named. Unharmed throughout; free to walk after.
        [UnityTest]
        public IEnumerator TheOpening_YouLieInTheDark_TakeTheLight_AndRise()
        {
            var opening = UnityEngine.Object.FindAnyObjectByType<TheOpening>();
            var bow = apprentice.GetComponent<BowLantern>();
            var hud = UnityEngine.Object.FindAnyObjectByType<Hud>();
            var entrance = UnityEngine.Object.FindAnyObjectByType<AreaEntrance>();
            Assert.IsTrue(opening.Playing, "it plays as the Hold loads");
            Assert.AreEqual(Apprentice.State.Waking, apprentice.CurrentState, "lying still");
            Assert.IsFalse(apprentice.LanternAtTheHip, "the lantern on the floor, not at the hip");
            // (the world's lights: not the character screen's stage lamps, 400 m under it, lighting only its portrait)
            IEnumerable<Light> WorldLights() => UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.transform.position.y > -100f);
            int lightsAtAll = WorldLights().Count(l => l.enabled);
            Assert.That(WorldLights().Where(l => l.enabled),
                Is.All.Matches<Light>(l => l == opening.floorLight || l == bow.lanternLight), "no light but the lanterns'");
            Assert.AreEqual(0f, bow.Dimmed, "the hip's out");
            Assert.Less(opening.floorLight.intensity, 0.01f, "and the floor's not yet lit: complete darkness");
            Assert.IsFalse(entrance.Announced, "not named over the dark");

            // Pressing before you're bidden does nothing.
            yield return new WaitForSeconds(1f);
            input.PressInteract();
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(Apprentice.State.Waking, apprentice.CurrentState);
            Assert.IsFalse(opening.Carried, "nothing taken before the word");

            for (float t = 0f; opening.Current != TheOpening.Stage.Bidden; t += Time.deltaTime)
            {
                Assert.Less(t, 15f, "bidden in time");
                yield return null;
            }
            Assert.Greater(opening.floorLight.intensity, 1f, "the lantern lit before you");
            Assert.AreEqual("Apprentice. Take light.", hud.OpeningLine.Text.text);
            Assert.IsTrue(hud.OpeningLine.Showing, "the words in the dark");
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual("Take light", hud.PromptText);
            Assert.Greater(hud.PromptAlpha, 0.9f, "the prompt");
            Assert.IsTrue(apprentice.AwaitingLight);

            Vector3 onTheFloor = opening.floorLantern.transform.position;
            input.PressInteract();
            yield return new WaitForSeconds(apprentice.wakeTakeAt - 0.3f);
            Assert.IsFalse(opening.Carried, "the hand still on its way to it (slow: it breathes)");
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(opening.Carried, "taken: in the hand, by its ring");
            Assert.Less(Vector3.Distance(onTheFloor, opening.floorLantern.transform.position), 0.05f, "taken where it stood (no jump)");
            Assert.IsFalse(apprentice.LanternAtTheHip, "not at the hip yet");
            yield return new WaitForSeconds(1.5f);
            Assert.Greater(opening.floorLantern.transform.position.y - onTheFloor.y, 0.1f, "lifted with the hand");
            Assert.Less(Vector3.Angle(opening.floorLantern.transform.up, Vector3.up), 25f, "hanging upright from the hand");
            yield return new WaitForSeconds(apprentice.wakeStowAt - apprentice.wakeTakeAt - 1.7f + 0.05f);
            Assert.IsTrue(apprentice.LanternAtTheHip, "hung at the hip");
            Vector3 hip = apprentice.transform.GetComponentsInChildren<Transform>().First(b => b.name == "Lantern").position;
            Assert.Less(Vector3.Distance(opening.floorLantern.transform.position, hip), 0.25f, "handed over where the hip's hangs (no jump)");
            yield return new WaitForSeconds(opening.handOver + 0.1f);
            Assert.IsFalse(opening.floorLantern.activeSelf, "the carried one gone: the hip's is it");
            for (float t = 0f; apprentice.CurrentState != Apprentice.State.Free; t += Time.deltaTime)
            {
                Assert.Less(t, apprentice.wakeDuration + 1f, "up in time");
                yield return null;
            }
            for (float t = 0f; opening.Playing; t += Time.deltaTime)
            {
                Assert.Less(t, 6f, "the lights back in time");
                yield return null;
            }
            Assert.AreEqual(1f, bow.Dimmed, "the hip lantern burning");
            Assert.Greater(WorldLights().Count(l => l.enabled), lightsAtAll + 10,
                "the cave's lights all back");
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(entrance.Announced, "named once you've risen");
            Assert.AreEqual(apprentice.maxHealth, apprentice.Health, "unharmed");
            Vector3 was = apprentice.transform.position;
            input.Move = new Vector2(0f, -1f);
            yield return new WaitForSeconds(0.6f);
            input.Move = Vector2.zero;
            Assert.Greater(Vector3.Distance(was, apprentice.transform.position), 1f, "free to walk");
        }

        [TearDown]
        public void ResetTime() => Time.captureDeltaTime = 0f;

        IEnumerator Walk(Vector2 to, Action each = null, float within = 0.5f)
        {
            Vector3 last = apprentice.transform.position;
            float stuck = 0f;
            for (float t = 0f; t < 40f; t += Time.deltaTime)
            {
                Vector3 d = new Vector3(to.x, 0f, to.y) - new Vector3(apprentice.transform.position.x, 0f, apprentice.transform.position.z);
                if (d.magnitude < within)
                    break;
                input.Move = new Vector2(d.x, d.z).normalized;
                if (apprentice.CurrentState == Apprentice.State.Staggered || apprentice.CurrentState == Apprentice.State.Attacking)
                    input.PressLight(); // (the Kept in the way: strike back)
                each?.Invoke();
                yield return null;
                Vector3 now = apprentice.transform.position;
                stuck = (now - last).magnitude < 0.003f ? stuck + Time.deltaTime : 0f;
                last = now;
                Assert.Less(stuck, 3f, $"stuck at {now} on the way to {to}");
                Assert.IsTrue(apprentice.IsAlive, $"died at {now}");
            }
            input.Move = Vector2.zero;
        }

        IEnumerator Interact()
        {
            yield return null;
            input.PressInteract();
            yield return null;
            yield return null;
        }

        static int Count<T>() where T : UnityEngine.Object => UnityEngine.Object.FindObjectsByType<T>(FindObjectsSortMode.None).Length;

        [UnityTest]
        public IEnumerator ItsPieces_AreAllThere_AsTheLevelHasThem()
        {
            int doors = Markers("EYED").Length;
            Assert.AreEqual(Markers("MSG").Length + Markers("SIGN").Length, Count<FloorMessage>(), "a message on the floor, or a signpost, for each");
            Assert.AreEqual(Markers("IW").Length, Count<IllusoryWall>(), "the illusory walls");
            Assert.AreEqual(Markers("VOICE").Length, Count<VoiceLine>(), "the voice, where the level has it");
            Assert.AreEqual(Markers("MRN").Length, Count<Mourner>(), "the Mourner, on the hidden way");
            Assert.AreEqual(Markers("KP").Length, Count<Kept>(), "the Kept");
            Assert.AreEqual(Markers("MP").Length, Count<MooringPost>(), "the Mooring post");
            Assert.AreEqual(Markers("WS").Length, UnityEngine.Object.FindObjectsByType<UpgradePiece>(FindObjectsSortMode.None).Count(p => p.kind == UpgradePiece.Kind.WarmStone), "the Warm Stone");
            Assert.AreEqual(Markers("OB").Length, Count<ObolCache>(), "the Obols");
            Assert.AreEqual(Markers("SG").Length, Count<ShortcutGate>(), "the shortcut");
            Assert.AreEqual(Markers("HOLD").Length, Count<TheHoldWall>(), "the Boss");
            Assert.AreEqual(Markers("AG").Length, Count<HoldSeal>(), "its arena's seal");
            foreach (var seal in UnityEngine.Object.FindObjectsByType<HoldSeal>(FindObjectsSortMode.None))
                Assert.IsNotNull(seal.ridge.GetComponentInChildren<Renderer>(true), "its stone in it (to sink and raise)");
            Assert.AreEqual(doors, Count<EyeDoor>(), "the door of eyes");
            Assert.AreEqual(TheSpots.eyes.Length + 5 * doors, Count<WallEye>(), "the eyes in the walls, and the door's");
            Assert.GreaterOrEqual(TheSpots.eyes.Length, Markers("EYE").Length - 1, "every eye drawn found its wall (or all but one)");
            Assert.AreEqual(TheSpots.presences.Length, Count<WallPresence>(), "the faces and hands");
            Assert.IsNotNull(UnityEngine.Object.FindAnyObjectByType<Drips>(), "drips all through it");
            yield return null;
        }

        // You walk the way in, reading each message as you come to it; the Kept come out of the walls as you pass; the
        // Hold keeps its arms out of sight while you go round behind its wall; you come into its chamber, it wakes, and
        // the way in heaves shut behind you.
        [UnityTest]
        public IEnumerator YouWalkTheWayIn_ReadingTheMessages_AndTheHoldWakes_AndSealsYouIn()
        {
            var hud = UnityEngine.Object.FindAnyObjectByType<Hud>();
            var hold = UnityEngine.Object.FindAnyObjectByType<TheHoldWall>();
            var seal = UnityEngine.Object.FindAnyObjectByType<HoldSeal>();
            var way = TheWay();
            var messages = UnityEngine.Object.FindObjectsByType<FloorMessage>(FindObjectsSortMode.None).ToList();
            var voices = UnityEngine.Object.FindObjectsByType<VoiceLine>(FindObjectsSortMode.None).ToList();
            // (the way, with a step aside onto each message and to each voice along it, at the point it's nearest)
            var stops = way.Select(p => (p, (Component)null)).ToList();
            var along = messages.Where(m => way.Min(p => Vector2.Distance(p, Flat(m.transform.position))) < 6f).ToList();
            var voicesAlong = voices.Where(v => way.Min(p => Vector2.Distance(p, Flat(v.transform.position))) < 6f).ToList();
            foreach (var c in along.Cast<Component>().Concat(voicesAlong).OrderByDescending(c => Nearest(way, Flat(c.transform.position))))
                stops.Insert(Nearest(way, Flat(c.transform.position)) + 1, (Flat(c.transform.position), c));
            bool hiddenBehind = false;
            void Watch()
            {
                float d = Vector3.Distance(new Vector3(apprentice.transform.position.x, 0f, apprentice.transform.position.z),
                                           new Vector3(hold.arenaCentre.x, 0f, hold.arenaCentre.z));
                if (d > hold.armsHiddenBeyond + 2f && hold.ArmsHidden)
                    hiddenBehind = true;
            }
            foreach (var (p, c) in stops)
            {
                yield return Walk(p, Watch, c is FloorMessage ? 0.5f : 1.2f);
                if (c is FloorMessage m)
                {
                    yield return null;
                    Assert.AreEqual(m, apprentice.Nearby, $"{m.message}: in reach to read");
                    yield return Interact();
                    Assert.AreEqual(m.message, hud.FoundBanner.Text.text, "its message up");
                }
                else if (c is VoiceLine v)
                {
                    yield return null;
                    Assert.IsTrue(v.Spoken, $"{v.line}: spoken as you came near");
                    Assert.AreEqual(UiKit.Unmarked(v.line), hud.LastSpoken, "its words up");
                    Assert.IsTrue(hud.VoiceBanner.Showing, "as subtitles");
                    StringAssert.Contains("<color=", hud.VoiceBanner.Text.text, "what matters in it in the Info colour");
                }
            }
            Assert.AreEqual(along.Count, along.Count(m => m.Read > 0), "every message on the way read");
            Assert.AreEqual(Markers("MSG").Length + Markers("SIGN").Length, messages.Count, "the floor's messages and the signposts");
            Assert.AreEqual(voicesAlong.Count, voicesAlong.Count(v => v.Spoken), "the voice heard all along the way");
            Assert.GreaterOrEqual(voicesAlong.Count, 3, "the tutorial in the voice along the way (dodge and strike, the post, healing)");
            var keptAlong = UnityEngine.Object.FindObjectsByType<Kept>(FindObjectsSortMode.None)
                .Where(k => way.Min(p => Vector2.Distance(p, Flat(k.transform.position))) < 8f).ToList();
            Assert.GreaterOrEqual(keptAlong.Count, 4, "the Kept wait along the way");
            Assert.IsTrue(keptAlong.All(k => k.Emerged || !k.IsAlive), "the Kept torn out of the walls as you passed");
            Assert.IsTrue(hiddenBehind, "its arms folded away while you went round behind its wall");
            Assert.AreEqual(TheHoldWall.Mood.Dormant, hold.State, "asleep till you come in");
            var stone = seal.ridge.GetComponentInChildren<Renderer>(true);
            Assert.IsTrue(!stone.gameObject.activeInHierarchy || stone.bounds.max.y < 0.45f, $"the seal sunk in the floor (its top at {stone.bounds.max.y})");
            Assert.Less(hold.transform.position.z - seal.transform.position.z, 13f, "a short walk from the way in to its wall");
            // Into its chamber: it wakes, and the way in heaves shut behind you; its name only once its face has formed.
            float wokeAt = -1f, namedAt = -1f;
            void Waking()
            {
                if (wokeAt < 0f && hold.State != TheHoldWall.Mood.Dormant)
                    wokeAt = Time.time;
                if (namedAt < 0f && BossFight.Current == (IBoss)hold)
                {
                    namedAt = Time.time;
                    Assert.IsTrue(hold.Framed, "the camera turned to it before its name comes up");
                }
            }
            yield return Walk(Flat(seal.transform.position + seal.transform.forward * 3f), Waking);
            for (float t = 0f; t < 2.5f; t += Time.deltaTime)
            {
                Waking();
                yield return null;
            }
            Assert.Greater(wokeAt, 0f, "it wakes as you come in");
            Assert.Greater(namedAt, 0f, "its name up");
            Assert.GreaterOrEqual(namedAt - wokeAt, hold.namedAfter - 0.05f, "its name not up before its face has formed");
            Assert.IsFalse(hold.ArmsHidden, "its arms there to see");
            Assert.IsTrue(seal.Shut, "the way in sealed");
            Assert.Greater(seal.Raised, 0.99f, "heaved up");
            Assert.Greater(stone.bounds.max.y, 1.4f, "its stone up across the way");
            Vector2 behind = Flat(seal.transform.position) - Flat(seal.transform.forward) * 4f;
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                var d = behind - Flat(apprentice.transform.position);
                input.Move = d.normalized;
                yield return null;
            }
            input.Move = Vector2.zero;
            Assert.Greater(Vector3.Dot(apprentice.transform.position - seal.transform.position, seal.transform.forward), 0f, "held in: no way back out over it");
        }

        // Beaten (struck wherever it's open: the fight itself is the Hold lab's), it lets go: the seal sinks back into the
        // floor, and its mouth is open on the way out: through it, up the tunnel behind, into the cleft where the day falls.
        [UnityTest]
        public IEnumerator TheHold_Beaten_TheSealSinks_AndYouWalkOutThroughItsMouth()
        {
            var hold = UnityEngine.Object.FindAnyObjectByType<TheHoldWall>();
            var seal = UnityEngine.Object.FindAnyObjectByType<HoldSeal>();
            Vector3 stand = hold.arenaCentre + Vector3.back * 2f + Vector3.up * 0.05f; // (inside where it wakes: its chamber's smaller now)
            apprentice.Teleport(stand);
            apprentice.maxHealth = 100000f; // (whatever it lands on you: the fight itself is the Hold lab's)
            apprentice.RestoreFully();
            for (float t = 0f; t < 90f && hold.IsAlive; t += Time.deltaTime)
            {
                foreach (var part in new[] { hold.handL, hold.handR, hold.face })
                    if (part.Open)
                        part.TakeHit(new Hit { Damage = 200f, Stagger = 0f, From = apprentice.transform.position, Knockback = Vector3.zero });
                if (Vector3.Distance(apprentice.transform.position, stand) > 2f)
                    apprentice.Teleport(stand); // (stood still: the test only strikes)
                yield return null;
            }
            Assert.IsFalse(hold.IsAlive, $"beaten (it {hold.State}, you {(apprentice.IsAlive ? "alive" : "dead")})");
            Assert.IsTrue(BossFall.Framing, "its fall made a moment of (time slowed, the camera on it)");
            for (float t = 0f; t < 8f && hold.State != TheHoldWall.Mood.Gone; t += Time.deltaTime)
                yield return null;
            yield return new WaitForSeconds(3f);
            Assert.IsFalse(seal.Shut, "the way in open again");
            Assert.Less(seal.Raised, 0.01f, "the seal sunk back into the floor");
            float mouthE = hold.transform.position.x, outAt = hold.transform.position.z + 4f;
            var exit = UnityEngine.Object.FindAnyObjectByType<SceneExit>();
            apprentice.GainObols(37); // (carried out with you)
            int carrying = apprentice.Obols;
            float heard = AudioListener.volume; // (tests run muted: whatever it was)
            Vector3 last = apprentice.transform.position;
            float stuck = 0f;
            for (float t = 0f; t < 20f && apprentice.transform.position.z < outAt && !exit.Taken; t += Time.deltaTime)
            {
                Vector3 p = apprentice.transform.position;
                input.Move = new Vector2(Mathf.Clamp((mouthE - p.x) * 0.8f, -0.7f, 0.7f), 1f).normalized; // (up the middle)
                stuck = (p - last).magnitude < 0.002f ? stuck + Time.deltaTime : 0f;
                last = p;
                if (stuck > 1f)
                {
                    string what = Physics.SphereCast(p + Vector3.up, 0.3f, Vector3.forward, out var hit, 2f) ? $"{hit.collider.name} at {hit.point}" : "nothing ahead";
                    Assert.Fail($"stuck at {p}: {what}");
                }
                yield return null;
            }
            input.Move = Vector2.zero;
            // Into its mouth: swallowed, walked on into the dark as the screen fades, and up into the Ferryman's hut (the
            // Hub, its own scene), carrying what you carried.
            Assert.IsTrue(exit.Taken, $"into its mouth: the way on (got to {apprentice.transform.position})");
            Assert.AreEqual("Lab_HubLayout", SceneFader.Destination, "the Hub loading");
            Assert.AreEqual(carrying, SaveSystem.Carried?.obols, "what you carry goes with you");
            Assert.AreEqual("Lab_HubLayout", SaveSystem.Carried.scene);
            Vector3 swallowedAt = apprentice.transform.position;
            yield return new WaitForSeconds(0.6f);
            Assert.Greater(apprentice.transform.position.z, swallowedAt.z + 0.3f, "walked on into the dark");
            for (float t = 0f; t < 15f && SceneManager.GetActiveScene().name != "Lab_HubLayout"; t += Time.unscaledDeltaTime)
                yield return null;
            Assert.AreEqual("Lab_HubLayout", SceneManager.GetActiveScene().name, "the Hub");
            for (float t = 0f; t < 10f && SceneFader.Busy; t += Time.unscaledDeltaTime)
                yield return null;
            var risen = UnityEngine.Object.FindAnyObjectByType<Apprentice>();
            var hut = UnityEngine.Object.FindObjectsByType<AreaEntrance>().First(a => a.areaName == "The Ferryman's Isle");
            Assert.Less(Vector3.Distance(risen.transform.position, hut.transform.position), 6f, "come up into his hut");
            Assert.AreEqual(carrying, risen.Obols, "your Obols with you");
            Assert.IsNull(SaveSystem.Carried, "put back, and let go");
            Assert.AreEqual(heard, AudioListener.volume, 0.01f, "the sound back");
        }

        // The side way to the grotto: the Warm Stone (more health, for good), and the door of eyes: it won't open; every
        // eye in it looks at you; it says its piece.
        [UnityTest]
        public IEnumerator TheSideWay_TheWarmStone_AndTheDoorOfEyes_WhichWontOpen()
        {
            var hud = UnityEngine.Object.FindAnyObjectByType<Hud>();
            var stone = UnityEngine.Object.FindObjectsByType<UpgradePiece>(FindObjectsSortMode.None).First(p => p.kind == UpgradePiece.Kind.WarmStone);
            var door = UnityEngine.Object.FindAnyObjectByType<EyeDoor>();
            var way = TheWay();
            var side = Paths().Where(p => p != way).OrderBy(p => Vector2.Distance(p.Last(), Flat(stone.transform.position))).First();
            // (from the way, where the side way leaves it)
            apprentice.Teleport(new Vector3(side[0].x, 0.6f, side[0].y));
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(door.eyes.Any(e => e.Open), "its eyes shut till you come");
            foreach (var p in side.Skip(1))
                yield return Walk(p, null, 1.0f);
            float health = apprentice.maxHealth;
            yield return Walk(Flat(stone.transform.position) + Vector2.down * 0.6f);
            Assert.AreEqual(stone, apprentice.Nearby, "the Warm Stone in reach");
            yield return Interact();
            yield return new WaitForSeconds(2f);
            Assert.IsTrue(stone.Taken, "taken");
            Assert.Greater(apprentice.maxHealth, health, "more health, for good");
            // The door.
            yield return Walk(Flat(door.InteractPosition));
            yield return new WaitForSeconds(1.5f);
            Assert.GreaterOrEqual(door.eyes.Count(e => e.Open), 4, "its eyes open as you come near");
            Assert.AreEqual(door, apprentice.Nearby, "the door in reach");
            yield return Interact();
            Assert.AreEqual(1, door.Tried, "tried");
            Assert.AreEqual("...", hud.FoundBanner.Text.text, "it says its piece");
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(door.eyes.All(e => e.Open), "every eye on you");
            Assert.Greater(Vector3.Dot(apprentice.transform.position - door.transform.position, door.transform.forward), 0.5f, "still this side of it: it won't open");
        }

        // The Mourner, at the hidden way's end: it Grieves up close, three blows a step into each; a perfect block on one
        // breaks it off (stunned: no more blows that run), and a riposte lands double. Beaten as it's played (blocks,
        // ripostes, blows), it's written in the Ledger; its harder blows hurt more than the Kept's.
        [UnityTest]
        public IEnumerator TheMourner_GrievesInThrees_APerfectBlockBreaksIt_AndItsWrittenIn()
        {
            var mourner = UnityEngine.Object.FindAnyObjectByType<Mourner>();
            Assert.IsNotNull(mourner, "on the hidden way");
            var kept = UnityEngine.Object.FindAnyObjectByType<Kept>();
            Assert.Greater(mourner.grieve.damage + mourner.lastBlowDamage, kept.primary.damage * 2f, "harder than the Kept");
            Assert.Greater(mourner.maxHealth, kept.maxHealth * 3f);
            apprentice.postHitInvulnerability = 0.5f;
            // (the Mourner alone: the Kept that waits in the grotto behind it out of the way)
            foreach (var k in UnityEngine.Object.FindObjectsByType<Kept>(FindObjectsSortMode.None))
                if (Vector3.Distance(k.transform.position, mourner.transform.position) < 15f)
                    k.gameObject.SetActive(false);
            Vector3 front = mourner.transform.position + mourner.transform.forward * 1.6f;
            apprentice.Teleport(front + Vector3.up * 0.1f);
            yield return null;
            // Its Grieve: wait for the strike, raise the block just before the first blow lands (a perfect block).
            for (float t = 0f; !(mourner.CurrentState == Soured.State.Strike && mourner.CurrentAttack == mourner.grieve); t += Time.deltaTime)
            {
                Assert.Less(t, 8f, "it Grieves at you up close");
                var to = mourner.transform.position - apprentice.transform.position;
                input.Move = to.magnitude > 1.8f ? new Vector2(to.x, to.z).normalized : Vector2.zero;
                yield return null;
            }
            input.Move = Vector2.zero;
            while (mourner.StateTime < mourner.blowAt[0] - 0.1f)
                yield return null;
            int blowsBefore = mourner.GrieveBlows;
            float health = apprentice.Health;
            input.BlockHeld = true;
            for (float t = 0f; mourner.CurrentState != Soured.State.Stunned; t += Time.deltaTime)
            {
                Assert.Less(t, 0.6f, "a perfect block on its first blow stuns it");
                yield return null;
            }
            input.BlockHeld = false;
            Assert.AreEqual(health, apprentice.Health, 0.01f, "a perfect block takes nothing");
            Assert.AreEqual(blowsBefore + 1, mourner.GrieveBlows, "its grief broken off after the one blow");
            // The riposte: double.
            float before = mourner.Health;
            yield return null;
            input.PressLight();
            for (float t = 0f; t < 0.8f && mourner.Health >= before; t += Time.deltaTime)
                yield return null;
            Assert.AreEqual(apprentice.lightDamage * mourner.riposteMultiplier, before - mourner.Health, 0.5f, "a riposte, double");
            // And on till it's down, fought as it teaches: a perfect block on the first blow of each Grieve (just before
            // it lands: holding block through all three empties your stamina and breaks your guard), a dodge aside from
            // its lunge (as it springs), and blows while it's open (stunned, recovering, staggered).
            bool dodged = false;
            var hurts = new System.Text.StringBuilder();
            float lastHealth = apprentice.Health;
            for (float t = 0f; mourner.IsAlive; t += Time.deltaTime)
            {
                if (apprentice.Health < lastHealth - 0.01f)
                    hurts.Append($"\n  t {t:0.00}: -{lastHealth - apprentice.Health:0.0} ({mourner.CurrentAttack?.name} {mourner.CurrentState} at {mourner.StateTime:0.00}; you {apprentice.CurrentState}, stamina {apprentice.Stamina:0})");
                lastHealth = apprentice.Health;
                Assert.Less(t, 90f, "beaten in time" + hurts);
                Assert.IsTrue(apprentice.IsAlive, "the Apprentice survives it, fought as it teaches" + hurts);
                var to = mourner.transform.position - apprentice.transform.position;
                var state = mourner.CurrentState;
                bool grieving = mourner.CurrentAttack == mourner.grieve;
                bool lunging = mourner.CurrentAttack == mourner.primary && (state == Soured.State.Telegraph || state == Soured.State.Strike);
                input.BlockHeld = grieving && state == Soured.State.Strike && mourner.StateTime >= mourner.blowAt[0] - 0.12f
                                  && mourner.StateTime < mourner.blowAt[0] + 0.1f;
                if (!lunging)
                    dodged = false;
                else if (!dodged && state == Soured.State.Telegraph && mourner.StateTime >= mourner.primary.telegraph - 0.15f)
                {
                    dodged = true;
                    Vector3 aside = Vector3.Cross(Vector3.up, to.normalized);
                    input.Move = new Vector2(aside.x, aside.z);
                    input.PressDash();
                }
                bool open = state == Soured.State.Stunned || state == Soured.State.Staggered
                            || (state == Soured.State.Recover && mourner.StateTime < mourner.CurrentAttack.recover - 0.3f);
                if (!lunging)
                    input.Move = to.magnitude > 1.7f && (open || state == Soured.State.Chase) ? new Vector2(to.x, to.z).normalized : Vector2.zero;
                if (open && to.magnitude <= 2.2f && apprentice.CurrentState == Apprentice.State.Free && apprentice.Stamina > 15f)
                    input.PressLight();
                if (apprentice.HealingCharges > 0 && apprentice.Health < apprentice.maxHealth * 0.45f && state == Soured.State.Recover)
                    input.PressHeal();
                yield return null;
            }
            input.BlockHeld = false;
            input.Move = Vector2.zero;
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(apprentice.Equipment.Met(LedgerEntry.Mourner), "written in the Ledger");
            Assert.AreEqual("Written in the Ledger: the Mourner", UnityEngine.Object.FindAnyObjectByType<Hud>().LastWritten);
        }

        // The homage to the Souls games (the user's): by the grotto a signpost, "There might be illusionary walls."; strike
        // the wall behind it and it fades away; behind it a message; and so on, four walls, three messages; behind the last,
        // an Obol cache. Each wall holds the way till it's struck.
        [UnityTest]
        public IEnumerator TheIllusoryWalls_FadeWhenStruck_AndHideAnObolCache()
        {
            // (the grotto's own out of the way: the walls are what's tested)
            var mourner = UnityEngine.Object.FindAnyObjectByType<Mourner>();
            foreach (var k in UnityEngine.Object.FindObjectsByType<Kept>(FindObjectsSortMode.None))
                if (Vector3.Distance(k.transform.position, mourner.transform.position) < 15f)
                    k.gameObject.SetActive(false);
            mourner.gameObject.SetActive(false);
            var sign = UnityEngine.Object.FindObjectsByType<FloorMessage>(FindObjectsSortMode.None).First(m => m.message.StartsWith("There might be"));
            apprentice.Teleport(sign.transform.position + Vector3.right * 0.8f + Vector3.up * 0.1f);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(sign, apprentice.Nearby, "the signpost in reach");
            Assert.AreEqual("Read the sign", sign.PromptLabel);
            yield return Interact();
            Assert.AreEqual("There might be illusionary walls.", UnityEngine.Object.FindAnyObjectByType<Hud>().FoundBanner.Text.text);
            var walls = UnityEngine.Object.FindObjectsByType<IllusoryWall>(FindObjectsSortMode.None)
                .OrderBy(w => Vector3.Distance(w.transform.position, sign.transform.position)).ToList();
            Assert.AreEqual(4, walls.Count);
            var messages = UnityEngine.Object.FindObjectsByType<FloorMessage>(FindObjectsSortMode.None)
                .Where(m => m != sign && Vector3.Distance(m.transform.position, walls[0].transform.position) < 16f && m.prompt != "Read the sign")
                .OrderBy(m => Vector3.Distance(m.transform.position, sign.transform.position)).ToList();
            CollectionAssert.AreEqual(new[] { "Don't give up skeleton.", "Amazing chest ahead", "Try finger?" }, messages.Select(m => m.message).ToArray());
            var cache = UnityEngine.Object.FindObjectsByType<ObolCache>(FindObjectsSortMode.None)
                .OrderBy(c => Vector3.Distance(c.transform.position, walls[3].transform.position)).First();
            for (int i = 0; i < walls.Count; i++)
            {
                var wall = walls[i];
                // (along the corridor: towards the next wall, or the cache behind the last)
                Vector2 on = Flat(i + 1 < walls.Count ? walls[i + 1].transform.position : cache.transform.position) - Flat(wall.transform.position);
                Vector3 dir = new Vector3(on.x, 0f, on.y).normalized;
                // Up to it: it holds the way.
                yield return Walk(Flat(wall.transform.position - dir * 1.6f));
                for (float t = 0f; t < 1.2f; t += Time.deltaTime)
                {
                    input.Move = new Vector2(dir.x, dir.z);
                    yield return null;
                }
                input.Move = Vector2.zero;
                Assert.Less(Vector3.Dot(apprentice.transform.position - wall.transform.position, dir), 0f, $"wall {i + 1} holds the way");
                // Struck: it fades away.
                yield return null;
                input.PressLight();
                yield return new WaitForSeconds(wall.fadeFor + 0.5f);
                Assert.IsTrue(wall.Gone, $"wall {i + 1} struck: gone");
                Assert.IsFalse(wall.blocking.enabled, "and lets you by");
                Assert.IsTrue(wall.stone.All(r => !r.enabled), "faded away");
                if (i < messages.Count)
                {
                    yield return Walk(Flat(messages[i].transform.position), null, 0.5f);
                    yield return null;
                    Assert.AreEqual(messages[i], apprentice.Nearby, $"{messages[i].message}: in reach to read");
                    yield return Interact();
                    Assert.AreEqual(messages[i].message, UnityEngine.Object.FindAnyObjectByType<Hud>().FoundBanner.Text.text);
                }
            }
            int obols = apprentice.Obols;
            yield return Walk(Flat(cache.transform.position), null, 0.9f);
            yield return null;
            Assert.AreEqual(cache, apprentice.Nearby, "the Obol cache behind the last wall");
            yield return Interact();
            yield return new WaitForSeconds(1f);
            Assert.Greater(apprentice.Obols, obols, "the amazing chest");
        }

        // (SHOTS=dir) The illusory walls from the game camera: by the signpost, the way looks to end; the first wall struck.
        [UnityTest]
        public IEnumerator TheIllusoryWalls_Captured()
        {
            string outDir = Environment.GetEnvironmentVariable("SHOTS");
            if (string.IsNullOrEmpty(outDir))
                Assert.Ignore("set SHOTS to capture");
            Directory.CreateDirectory(outDir);
            var mourner = UnityEngine.Object.FindAnyObjectByType<Mourner>();
            foreach (var k in UnityEngine.Object.FindObjectsByType<Kept>(FindObjectsSortMode.None))
                if (Vector3.Distance(k.transform.position, mourner.transform.position) < 15f)
                    k.gameObject.SetActive(false);
            mourner.gameObject.SetActive(false);
            var cam = Camera.main;
            void Shot(string name)
            {
                var rt = new RenderTexture(1600, 900, 24);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                File.WriteAllBytes(Path.Combine(outDir, $"walls-{name}.png"), tex.EncodeToPNG());
                cam.targetTexture = null;
                RenderTexture.active = null;
                UnityEngine.Object.Destroy(tex);
                rt.Release();
            }
            var walls = UnityEngine.Object.FindObjectsByType<IllusoryWall>(FindObjectsSortMode.None)
                .OrderBy(w => w.transform.position.x).Reverse().ToList(); // (east to west: the grotto's first)
            Vector3 dir = (walls[1].transform.position - walls[0].transform.position).normalized;
            apprentice.Teleport(walls[0].transform.position - dir * 1.6f + Vector3.up * 0.1f);
            yield return new WaitForSeconds(1.5f);
            Shot("1-the-way-ends");
            walls[0].Struck(apprentice, false);
            yield return new WaitForSeconds(walls[0].fadeFor * 0.5f);
            Shot("2-fading");
            yield return new WaitForSeconds(walls[0].fadeFor);
            Shot("3-behind-it");
        }

        // The Hold at half turns itself inside out (the user's direction, 2026-11-17): the face shrinks back into the stone
        // and a great hand grows where it was, a head swells at each arm's end. Then it can't stop: every head that strikes
        // the stone hurts it, and nothing you strike does (nor can you lock on): you survive it, and it breaks itself. It
        // dies as it was (its face again: its mouth is the way out).
        [UnityTest]
        public IEnumerator TheHold_AtHalf_TurnsInsideOut_AndBreaksItselfOnTheStone()
        {
            var hold = UnityEngine.Object.FindAnyObjectByType<TheHoldWall>();
            // (in, to wake it; then at the chamber's far edge, as far from it as you can get: it reaches you there too)
            Vector3 stand = hold.arenaCentre + Vector3.back * (hold.arenaRadius - 1.5f) + Vector3.up * 0.05f;
            apprentice.Teleport(hold.arenaCentre + Vector3.back * 2f + Vector3.up * 0.05f);
            apprentice.postHitInvulnerability = 0.3f;
            apprentice.maxHealth = 100000f; // (whatever it lands on you: what's tested is that it reaches you, and breaks itself)
            apprentice.RestoreFully();
            for (float t = 0f; hold.State != TheHoldWall.Mood.Fighting; t += Time.deltaTime)
            {
                Assert.Less(t, 10f, "it wakes as you come in");
                yield return null;
            }
            apprentice.Teleport(stand);
            hold.Harm(hold.maxHealth); // (enough to kill it: held at half, for the turn)
            Assert.AreEqual(0.5f, hold.HealthFraction, 0.001f, "never past half before it's turned");
            // Its scream: you're held where you stand, braced, as it screams; rings burst from it.
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(apprentice.Cowering, "braced against its scream: you can't move");
            Assert.Greater(hold.ScreamLoud, 0f, "screaming");
            Assert.Greater(Effects.Instance.LiveScreamRings, 0, "rings of it burst from its mouth");
            Assert.IsTrue(MusicPlayer.Instance.IntroPlaying, "the music builds up under its scream");
            Assert.AreEqual(2, MusicPlayer.Instance.FightPhase, "into phase two's");
            for (float t = 0f; !hold.Turned; t += Time.deltaTime)
            {
                Assert.Less(t, hold.turnFor + 2f, "turned in time");
                yield return null;
            }
            yield return null;
            Assert.IsFalse(apprentice.Cowering, "free again once it's turned");
            Assert.AreEqual(0f, hold.ScreamLoud, "its scream over");
            Assert.Less(hold.boneFace.localScale.x, 0.05f, "its face shrunk back into the stone");
            Assert.Less(hold.boneHandL.localScale.x, 0.05f, "its hands shrunk away");
            Assert.Greater(hold.boneFaceHand.localScale.x, 0.9f, "a great hand where its face was");
            Assert.Greater(hold.boneHeadL.localScale.x, 0.9f, "a head at each arm's end");
            Assert.Greater(hold.boneHeadR.localScale.x, 0.9f);
            Assert.IsFalse(hold.handL.Out || hold.handR.Out || hold.face.Out, "nothing to lock on to");
            float was = hold.HealthFraction;
            foreach (var part in new[] { hold.handL, hold.handR, hold.face })
                part.TakeHit(new Hit { Damage = 200f, Stagger = 0f, From = apprentice.transform.position, Knockback = Vector3.zero });
            Assert.AreEqual(was, hold.HealthFraction, 0.001f, "nothing you strike harms it now");
            int struck = 0, blowsSeen = 0;
            var landed = new System.Text.StringBuilder();
            float health = apprentice.Health, slid = 0f;
            for (float t = 0f; hold.IsAlive; t += Time.deltaTime)
            {
                Assert.Less(t, 75f, $"it breaks itself in time (at {hold.HealthFraction:P0}: {hold.SelfBlows} blows on the stone, {hold.Smashes} smashes)");
                if (apprentice.Health < health - 0.01f)
                    struck++;
                health = apprentice.Health;
                slid = Mathf.Max(slid, hold.Slide(true), hold.Slide(false));
                if (hold.SelfBlows > blowsSeen)
                {
                    blowsSeen = hold.SelfBlows;
                    Vector2 you = Flat(apprentice.transform.position);
                    float dl = Vector2.Distance(Flat(hold.boneHandL.position), you), dr = Vector2.Distance(Flat(hold.boneHandR.position), you);
                    bool l = dl < dr;
                    Vector2 sh = Flat((l ? hold.shoulderL : hold.shoulderR).position), at = Flat((l ? hold.boneHandL : hold.boneHandR).position);
                    landed.Append($" [{Mathf.Min(dl, dr):0.0}m off; slid {hold.Slide(l):0.0}; shoulder to you {Vector2.Distance(sh, you):0.0}, to it {Vector2.Distance(sh, at):0.0}, angle {Vector2.Angle(you - sh, at - sh):0}]");
                }
                if (Vector3.Distance(apprentice.transform.position, stand) > 2f)
                    apprentice.Teleport(stand); // (stood there: it comes at you; its heads strike the stone)
                yield return null;
            }
            Assert.GreaterOrEqual(hold.SelfBlows, 5, "beaten by its own blows on the stone");
            Assert.Greater(slid, 0.5f, "its arms pushed out of the wall to reach you");
            Assert.GreaterOrEqual(struck, 2, "no standing back out of its reach: its heads came down on you there (landed from you:" + landed + ")");
            Assert.IsTrue(apprentice.IsAlive);
            yield return new WaitForSeconds(2f);
            Assert.Less(hold.TurnedBy, 0.05f, "it dies as it was: its face again");
        }

        // A hand hanging idle between its blows can be struck (the user's, 2026-11-17: it swiped on and on and gave no
        // opening), for half what it takes lying stunned; a hand busy at a blow can't. A blow landing lights its skin.
        [UnityTest]
        public IEnumerator TheHold_AnIdleHand_CanBeStruck_ForLess()
        {
            var hold = UnityEngine.Object.FindAnyObjectByType<TheHoldWall>();
            apprentice.Teleport(hold.arenaCentre + Vector3.back * 2f + Vector3.up * 0.05f);
            apprentice.maxHealth = 100000f;
            apprentice.RestoreFully();
            for (float t = 0f; hold.State != TheHoldWall.Mood.Fighting; t += Time.deltaTime)
            {
                Assert.Less(t, 10f, "it wakes as you come in");
                yield return null;
            }
            bool sawBusy = false;
            HoldPart idle = null;
            for (float t = 0f; idle == null || !sawBusy; t += Time.deltaTime)
            {
                Assert.Less(t, 20f, $"a hand idle between blows (idle seen: {idle != null}), and one busy at a blow (seen: {sawBusy})");
                foreach (var h in new[] { hold.handL, hold.handR })
                {
                    if (h.Out && !h.Idle && !h.Open)
                    {
                        sawBusy = true;
                        Assert.IsFalse(h.Targetable, "a hand busy at a blow can't be struck");
                    }
                    if (h.Idle && idle == null)
                        idle = h;
                }
                yield return null;
            }
            yield return new WaitUntil(() => idle.Idle);
            Assert.IsTrue(idle.Targetable && !idle.OutOfReach, "an idle hand can be struck");
            float was = hold.HealthFraction;
            int wounds = hold.Wounds;
            var heard = new List<string>();
            System.Action<AudioClip, AudioSource> listen = (clip, _) => heard.Add(clip.name);
            Sfx.Played += listen;
            idle.TakeHit(new Hit { Damage = 20f, Stagger = 0f, From = apprentice.transform.position, Knockback = Vector3.zero });
            Assert.AreEqual(was - 20f * hold.idleVulnerability / hold.maxHealth, hold.HealthFraction, 0.001f, "struck idle: half");
            Sfx.Played -= listen;
            Assert.AreEqual(wounds + 1, hold.Wounds, "the blow shows on it");
            Assert.IsTrue(heard.Exists(n => n.StartsWith("the_hold_impact")), "and sounds of stone (heard: " + string.Join(", ", heard) + ")");
            foreach (var kept in UnityEngine.Object.FindObjectsByType<Soured>(FindObjectsInactive.Include))
                if (kept is Kept || kept is Mourner)
                    Assert.IsTrue(kept.impactSound != null && kept.impactSound.Length > 0 && kept.impactSound[0] != null
                                  && kept.impactSound[0].name.StartsWith("kept_impact"), $"{kept.name}: struck, it sounds of wet clay");
        }

        // (SHOTS=dir) The Hold turned, from the game camera: before; turning; turned; a head coming down; the great hand's smash.
        [UnityTest]
        public IEnumerator TheHold_Turned_Captured()
        {
            string outDir = Environment.GetEnvironmentVariable("SHOTS");
            if (string.IsNullOrEmpty(outDir))
                Assert.Ignore("set SHOTS to capture");
            Directory.CreateDirectory(outDir);
            var hold = UnityEngine.Object.FindAnyObjectByType<TheHoldWall>();
            var cam = Camera.main;
            void Shot(string name)
            {
                var rt = new RenderTexture(1600, 900, 24);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                File.WriteAllBytes(Path.Combine(outDir, $"turn-{name}.png"), tex.EncodeToPNG());
                cam.targetTexture = null;
                RenderTexture.active = null;
                UnityEngine.Object.Destroy(tex);
                rt.Release();
            }
            IEnumerator Until(Func<bool> what, float within)
            {
                for (float t = 0f; !what() && t < within; t += Time.deltaTime)
                    yield return null;
            }
            Vector3 stand = hold.arenaCentre + Vector3.back * 2.5f + Vector3.up * 0.05f;
            apprentice.Teleport(stand);
            apprentice.maxHealth = 100000f;
            apprentice.RestoreFully();
            yield return Until(() => hold.State == TheHoldWall.Mood.Fighting, 10f);
            yield return new WaitForSeconds(1f);
            Shot("1-before");
            hold.Harm(hold.maxHealth);
            yield return Until(() => hold.TurnedBy > 0.45f, 5f);
            Shot("2-turning");
            yield return Until(() => hold.Turned, 5f);
            yield return new WaitForSeconds(0.3f);
            Shot("3-turned");
            int blows = hold.SelfBlows, smashes = hold.Smashes;
            bool head = false, smash = false;
            for (float t = 0f; t < 30f && (!head || !smash) && hold.IsAlive; t += Time.deltaTime)
            {
                if (!head && hold.SelfBlows > blows) { head = true; Shot("4-a-head-on-the-stone"); }
                if (!smash && hold.Smashes > smashes) { smash = true; Shot("5-the-great-hand-smashes"); }
                if (Vector3.Distance(apprentice.transform.position, stand) > 2f)
                    apprentice.Teleport(stand);
                yield return null;
            }
        }

        // The shortcut back to the Mooring post: barred from the post's side; opened from the antechamber's, for good.
        [UnityTest]
        public IEnumerator TheShortcut_IsBarred_FromThePost_AndOpens_FromTheAntechamber()
        {
            var gate = UnityEngine.Object.FindAnyObjectByType<ShortcutGate>();
            Vector3 from = gate.openFrom.normalized;
            apprentice.Teleport(gate.transform.position - from * 1.3f + Vector3.up * 0.1f);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(gate, apprentice.Nearby, "the gate in reach (the post's side)");
            Assert.AreEqual("Barred", gate.PromptLabel);
            yield return Interact();
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(gate.IsOpen, "barred from here");
            // (and no way round it)
            Vector3 was = apprentice.transform.position;
            for (float t = 0f; t < 2.5f; t += Time.deltaTime)
            {
                input.Move = new Vector2(from.x, from.z);
                yield return null;
            }
            input.Move = Vector2.zero;
            Assert.Less(Vector3.Dot(apprentice.transform.position - gate.transform.position, from), 0.2f, "it holds the way");
            apprentice.Teleport(gate.transform.position + from * 1.3f + Vector3.up * 0.1f);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual("Open", gate.PromptLabel);
            yield return Interact();
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(gate.IsOpen, "opened from the antechamber");
            yield return Walk(Flat(gate.transform.position - from * 3f));
        }

        // (SHOTS=dir) The words over the cave, with the UI (as PlayCaptureTests.Capture_Ui): the voice's first line and its
        // controls, low; then a kind of Soured written in the Ledger (its name in the Info colour).
        [UnityTest]
        public IEnumerator Capture_TheVoice_AndTheLedgerLine()
        {
            string outDir = Environment.GetEnvironmentVariable("SHOTS");
            if (string.IsNullOrEmpty(outDir))
                Assert.Ignore("set SHOTS to capture");
            Directory.CreateDirectory(outDir);
            var cam = Camera.main;
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = rt;
            foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
            }
            void Shot(string name)
            {
                var previous = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply();
                RenderTexture.active = previous;
                File.WriteAllBytes(Path.Combine(outDir, $"words-{name}.png"), tex.EncodeToPNG());
                UnityEngine.Object.Destroy(tex);
            }
            try
            {
                var first = UnityEngine.Object.FindObjectsByType<VoiceLine>(FindObjectsSortMode.None)
                    .OrderBy(v => Vector3.Distance(v.transform.position, apprentice.transform.position)).First();
                yield return Walk(Flat(first.transform.position), null, 1.2f);
                yield return new WaitForSeconds(1.6f);
                Shot("1-the-voice");
                yield return new WaitForSeconds(5f);
                apprentice.Equipment.Record(LedgerEntry.TheKept);
                yield return new WaitForSeconds(1.2f);
                Shot("2-written-in-the-ledger");
            }
            finally
            {
                cam.targetTexture = null;
                rt.Release();
            }
        }

        // (SHOTS=dir) The Mourner from the game camera: waiting; its Grieve raised (the tell); a blow; sunk to lunge; the lunge.
        [UnityTest]
        public IEnumerator TheMourner_Captured()
        {
            string outDir = Environment.GetEnvironmentVariable("SHOTS");
            if (string.IsNullOrEmpty(outDir))
                Assert.Ignore("set SHOTS to capture");
            Directory.CreateDirectory(outDir);
            var mourner = UnityEngine.Object.FindAnyObjectByType<Mourner>();
            foreach (var k in UnityEngine.Object.FindObjectsByType<Kept>(FindObjectsSortMode.None))
                if (Vector3.Distance(k.transform.position, mourner.transform.position) < 15f)
                    k.gameObject.SetActive(false);
            var cam = Camera.main;
            void Shot(string name)
            {
                var rt = new RenderTexture(1600, 900, 24);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                File.WriteAllBytes(Path.Combine(outDir, $"mourner-{name}.png"), tex.EncodeToPNG());
                cam.targetTexture = null;
                RenderTexture.active = null;
                UnityEngine.Object.Destroy(tex);
                rt.Release();
            }
            IEnumerator Until(Func<bool> what, float within)
            {
                for (float t = 0f; !what() && t < within; t += Time.deltaTime)
                    yield return null;
            }
            // Waiting, seen from down the way.
            apprentice.Teleport(mourner.transform.position + mourner.transform.forward * 9f + Vector3.up * 0.1f);
            yield return new WaitForSeconds(1f);
            Shot("1-waiting");
            // Up close: its Grieve.
            apprentice.Teleport(mourner.transform.position + mourner.transform.forward * 1.6f + Vector3.up * 0.1f);
            yield return Until(() => mourner.CurrentState == Soured.State.Telegraph && mourner.CurrentAttack == mourner.grieve, 8f);
            yield return Until(() => mourner.StateTime >= mourner.grieve.telegraph - 0.05f, 2f);
            Shot("2-grieve-raised");
            yield return Until(() => mourner.CurrentState == Soured.State.Strike && mourner.StateTime >= mourner.blowAt[2] - 0.02f, 3f);
            Shot("3-grieve-the-last-blow");
            // Further off: its lunge.
            yield return Until(() => mourner.CurrentState == Soured.State.Chase, 6f);
            apprentice.Teleport(mourner.transform.position + mourner.transform.forward * 4.2f + Vector3.up * 0.1f);
            yield return Until(() => mourner.CurrentAttack == mourner.primary && mourner.CurrentState == Soured.State.Telegraph
                                     && mourner.StateTime >= mourner.primary.telegraph * 0.8f, 8f);
            Shot("4-sunk-to-lunge");
            yield return Until(() => mourner.CurrentState == Soured.State.Strike, 1f);
            yield return new WaitForSeconds(mourner.primary.strike * 0.36f);
            Shot("5-the-lunge");
        }

        // (SHOTS=dir) The opening, from the game camera (no UI): the dark; the lantern lit; reaching for it; kneeling; risen.
        [UnityTest]
        public IEnumerator TheOpening_Captured()
        {
            string outDir = Environment.GetEnvironmentVariable("SHOTS");
            if (string.IsNullOrEmpty(outDir))
                Assert.Ignore("set SHOTS to capture");
            Directory.CreateDirectory(outDir);
            var opening = UnityEngine.Object.FindAnyObjectByType<TheOpening>();
            var cam = Camera.main;
            void Shot(string name)
            {
                var rt = new RenderTexture(1600, 900, 24);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                File.WriteAllBytes(Path.Combine(outDir, $"opening-{name}.png"), tex.EncodeToPNG());
                cam.targetTexture = null;
                RenderTexture.active = null;
                UnityEngine.Object.Destroy(tex);
                rt.Release();
            }
            yield return new WaitForSeconds(1.5f);
            Shot("1-dark");
            while (opening.Current != TheOpening.Stage.Bidden)
                yield return null;
            yield return new WaitForSeconds(0.5f);
            Shot("2-the-lantern-lit");
            input.PressInteract();
            yield return new WaitForSeconds(2.2f);
            Shot("3-the-hand-going-out");
            yield return new WaitForSeconds(1.1f);
            Shot("4-taken");
            yield return new WaitForSeconds(1.8f);
            Shot("5-held-up-before-its-face");
            yield return new WaitForSeconds(1.0f);
            Shot("6-rising");
            yield return new WaitForSeconds(1.1f);
            Shot("7-hung-at-the-hip");
            yield return new WaitForSeconds(3f);
            Shot("8-the-cave-back");
        }

        // (SHOTS=dir) The way, from the game camera: the start, the first message, the post, the far side, behind the
        // Boss's wall, the grotto and its door, the chamber.
        [UnityTest]
        public IEnumerator Capture_TheWay()
        {
            string outDir = Environment.GetEnvironmentVariable("SHOTS");
            if (string.IsNullOrEmpty(outDir))
                Assert.Ignore("set SHOTS to capture");
            Directory.CreateDirectory(outDir);
            var cam = Camera.main;
            void Shot(string name)
            {
                var rt = new RenderTexture(1600, 900, 24);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                File.WriteAllBytes(Path.Combine(outDir, $"level-{name}.png"), tex.EncodeToPNG());
                cam.targetTexture = null;
                RenderTexture.active = null;
                UnityEngine.Object.Destroy(tex);
                rt.Release();
            }
            IEnumerator At(Vector2 p, string name, float settle = 1.2f)
            {
                apprentice.Teleport(new Vector3(p.x, 0.6f, p.y));
                yield return new WaitForSeconds(settle);
                Shot(name);
            }
            var way = TheWay();
            yield return new WaitForSeconds(1.5f);
            Shot("01-start");
            for (int i = 4; i < way.Count - 3; i += 5)
                yield return At(way[i], $"{i + 2:00}-way-{i}");
            var door = UnityEngine.Object.FindAnyObjectByType<EyeDoor>();
            yield return At(Flat(door.transform.position + door.transform.forward * 6f), "60-the-grotto");
            yield return At(Flat(door.InteractPosition), "61-the-door-of-eyes", 2.5f);
            var gate = UnityEngine.Object.FindAnyObjectByType<ShortcutGate>();
            yield return At(Flat(gate.transform.position - gate.openFrom.normalized * 2.5f), "65-the-shortcut-gate");
            yield return At(Flat(gate.transform.position + gate.openFrom.normalized * 2.5f), "66-the-shortcut-gate-behind");
            var hold = UnityEngine.Object.FindAnyObjectByType<TheHoldWall>();
            yield return At(Flat(hold.arenaCentre) + Vector2.down * 11f, "70-the-antechamber");
            yield return At(Flat(hold.arenaCentre) + Vector2.down * 3f, "71-the-hold-wakes", hold.namedAfter + 0.3f);
            var seal = UnityEngine.Object.FindAnyObjectByType<HoldSeal>();
            yield return At(Flat(seal.transform.position + seal.transform.forward * 1.8f), "72-sealed-in", 0.6f);
            yield return At(Flat(hold.arenaCentre) + Vector2.down * 3f, "73-the-fight", 3f);
        }

        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

        static int Nearest(List<Vector2> way, Vector2 p)
        {
            int best = 0;
            for (int i = 1; i < way.Count; i++)
                if (Vector2.Distance(way[i], p) < Vector2.Distance(way[best], p))
                    best = i;
            return best;
        }
    }
}
