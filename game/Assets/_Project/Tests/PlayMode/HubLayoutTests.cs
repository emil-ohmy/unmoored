using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MyGame.Tests
{
    // The Hub, the level (Lab_HubLayout, from Levels/the_hub.json as laid out in the level editor; its islands grown by
    // hub_drawn.py, which writes the_hub.spots.json): this increment's islands: the Ferryman's isle (you come up into his
    // hut), the respite (its lantern on the old square, its ruins) and the merchant's rescue (his rock far out in the
    // mist). Read from the level's own files, so they follow it as it changes.
    public class HubLayoutTests
    {
        Apprentice apprentice;
        ScriptedInput input;

        [Serializable] sealed class Mark { public string code, label; public float e, n, u; public bool water; }
        [Serializable] sealed class Landing { public float e, n; public float[] ashore; }
        [Serializable] sealed class Spots { public Mark[] markers; public Landing[] docks; }

        static string SpotsFile => Path.Combine(Application.dataPath, "_Project/Levels/the_hub.spots.json");
        static Spots TheSpots => JsonUtility.FromJson<Spots>(File.ReadAllText(SpotsFile));
        static Mark[] Marks(string code) => TheSpots.markers.Where(m => m.code == code).ToArray();
        static Vector3 At(Mark m) => new Vector3(m.e, m.u, m.n);
        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

        [UnitySetUp]
        public IEnumerator LoadIt()
        {
            Application.targetFrameRate = -1;
            Time.timeScale = 1f;
            Time.captureDeltaTime = 1f / 60f;
            yield return SceneManager.LoadSceneAsync("Lab_HubLayout");
            yield return null;
            apprentice = UnityEngine.Object.FindAnyObjectByType<Apprentice>();
            apprentice.Input = input = new ScriptedInput();
            apprentice.postHitInvulnerability = 1000f;
            yield return new WaitForSeconds(0.3f);
        }

        [UnityTearDown]
        public IEnumerator Settle()
        {
            Time.captureDeltaTime = 0f;
            yield return null;
        }

        IEnumerator Until(Func<bool> what, float within)
        {
            for (float t = 0f; !what() && t < within; t += Time.deltaTime)
                yield return null;
        }

        IEnumerator Interact()
        {
            input.PressInteract();
            yield return null;
            yield return null;
        }

        // Talked through to the end (Interact on each line), so the stick is the Apprentice's again.
        IEnumerator TalkThrough()
        {
            for (int k = 0; k < 40 && apprentice.OpenMenu != null; k++)
            {
                yield return new WaitForSeconds(0.25f);
                if (apprentice.OpenMenu is Conversation)
                    yield return Interact();
                else
                    apprentice.OpenMenu.Close();
            }
            yield return null;
        }

        // You come up out of the Hold into the Ferryman's hut, beside the trapdoor, its lid thrown open; out of his door, the
        // isle is named.
        [UnityTest]
        public IEnumerator YouBegin_InTheFerrymansHut_AndOutOfItsDoor_TheIsleIsNamed()
        {
            var hut = Marks("HUT").First();
            Assert.Less(Vector2.Distance(Flat(apprentice.transform.position), new Vector2(hut.e, hut.n)), 3f, "in his hut");
            var isle = UnityEngine.Object.FindObjectsByType<AreaEntrance>().First(a => a.areaName == "The Ferryman's Isle");
            Assert.IsFalse(isle.Announced, "not named inside");
            string named = null;
            AreaEntrance.Entered += Heard;
            void Heard(string name) => named = name;
            try
            {
                Vector3 door = isle.transform.position;
                for (float t = 0f; t < 8f && named == null; t += Time.deltaTime)
                {
                    Vector3 to = door - apprentice.transform.position;
                    to.y = 0f;
                    input.Move = to.magnitude > 0.2f ? new Vector2(to.x, to.z).normalized : Vector2.down;
                    yield return null;
                }
            }
            finally
            {
                AreaEntrance.Entered -= Heard;
                input.Move = Vector2.zero;
            }
            Assert.AreEqual("The Ferryman's Isle", named, "named as you step out of his door");
        }

        // Every place the level puts something on an island stands on its ground (nothing floating, nothing sunk).
        [UnityTest]
        public IEnumerator EveryPlace_StandsOnItsIslandsGround()
        {
            foreach (var m in TheSpots.markers.Where(m => !m.water && (m.code == "HUT" || m.code == "MP" || m.code == "RU" || m.code == "ME" || m.code == "LT" || m.code == "BN" || m.code == "WRK")))
            {
                Vector3 above = At(m) + Vector3.up * 30f;
                var hits = Physics.RaycastAll(above, Vector3.down, 60f).Where(h => h.collider.GetComponentInParent<Apprentice>() == null).ToArray();
                Assert.IsTrue(hits.Length > 0, $"{m.code} ({m.label}) at {At(m)}: ground under it");
                float ground = hits.Where(h => h.collider.name.StartsWith("Isle") || h.collider.name.StartsWith("Rock") || h.collider.name.StartsWith("SquareWall") || h.collider.name.StartsWith("Steps"))
                                   .Select(h => h.point.y).DefaultIfEmpty(float.NaN).Max();
                Assert.IsFalse(float.IsNaN(ground), $"{m.code} ({m.label}): the island's own ground under it (hit {string.Join(", ", hits.Select(h => h.collider.name))})");
                Assert.AreEqual(m.u, ground, 0.35f, $"{m.code} ({m.label}): its ground where the spots say");
            }
            yield return null;
        }

        // The growth isn't stage scenery: walked through, the grass bends away from you and rustles, then springs back
        // upright; a stump is solid (the user walked through one).
        [UnityTest]
        public IEnumerator TheGrowth_WalkedThrough_Bends_AndRustles_AndAStumpIsSolid()
        {
            var sway = UnityEngine.Object.FindAnyObjectByType<FoliageSway>();
            Assert.IsNotNull(sway, "the growth moves");
            Assert.Greater(sway.plants.Length, 50, "the low growth all moves");

            // A tuft of grass with open ground on its south: walk north through it.
            Transform grass = null;
            foreach (var p in sway.plants.Where(p => p.t.name.Contains("grass") && p.sound == 0))
            {
                Vector3 from = p.t.position + new Vector3(0f, 0.2f, -2.5f);
                if (!Physics.CheckCapsule(from + Vector3.up * 0.4f, p.t.position + Vector3.up * 0.6f + Vector3.forward * 2f, 0.35f, ~0, QueryTriggerInteraction.Ignore))
                {
                    grass = p.t;
                    break;
                }
            }
            Assert.IsNotNull(grass, "a tuft of grass with a clear way through it");
            apprentice.Teleport(grass.position + new Vector3(0f, 0.2f, -2.5f));
            yield return new WaitForSeconds(0.5f);
            int rustled = sway.RustlesPlayed;
            float most = 0f;
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                input.Move = Vector2.up;
                most = Mathf.Max(most, sway.LeanOf(grass));
                yield return null;
            }
            input.Move = Vector2.zero;
            Assert.Greater(most, 12f, "the grass bent away as you went through it");
            Assert.Greater(sway.RustlesPlayed, rustled, "and rustled");
            yield return new WaitForSeconds(3f);
            Assert.Less(sway.LeanOf(grass), 7f, "and sprang back (only the wind leans it)");

            // A stump: walk straight at it, and you're stopped at its side.
            var stump = UnityEngine.Object.FindObjectsByType<Transform>().Where(t => t.name.StartsWith("hub_foliage_stump")).FirstOrDefault();
            Assert.IsNotNull(stump, "a stump on the islands");
            Assert.IsNotNull(stump.GetComponent<Collider>(), "the stump is solid");
            apprentice.Teleport(stump.position + new Vector3(0f, 0.2f, -2f));
            yield return new WaitForSeconds(0.3f);
            float nearest = float.MaxValue;
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                Vector3 to = stump.position - apprentice.transform.position;
                input.Move = new Vector2(to.x, to.z).normalized;
                nearest = Mathf.Min(nearest, Vector2.Distance(Flat(apprentice.transform.position), Flat(stump.position)));
                yield return null;
            }
            input.Move = Vector2.zero;
            Assert.Greater(nearest, 0.5f, "stopped at the stump, not through it");
        }

        // His boat waits at his jetty's end: take the oars, row it over the water to the respite, close by, put in at its
        // landing, and you're ashore in the Waiting Hamlet.
        [UnityTest]
        public IEnumerator HisBoat_RowedFromHisJetty_ToTheRespitesLanding()
        {
            var boat = UnityEngine.Object.FindAnyObjectByType<Boat>();
            var respite = boat.docks.First(d => d.displayName == "the respite");
            apprentice.Teleport(boat.home.ashore.position);
            yield return null;
            apprentice.Board(boat);
            yield return Until(() => apprentice.CurrentState == Apprentice.State.Rowing && boat.Rowing, 3f);
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(boat.Rowing, "took the oars");
            Vector3 home = boat.transform.position;
            // Straight across: the respite is just over the water from his jetty (a short row).
            var marks = new[] { respite.mooring.position };
            float stuck = 0f;
            Vector3 last = boat.transform.position;
            foreach (var to in marks)
                for (float t = 0f; t < 60f && boat.DockInReach != respite; t += Time.deltaTime)
                {
                    Vector3 d = to - boat.transform.position;
                    d.y = 0f;
                    if (d.magnitude < 4f)
                        break;
                    input.Move = new Vector2(d.x, d.z).normalized;
                    stuck = (boat.transform.position - last).magnitude < 0.002f ? stuck + Time.deltaTime : 0f;
                    last = boat.transform.position;
                    Assert.Less(stuck, 3f, $"the boat stuck at {boat.transform.position} on its way to {to}");
                    yield return null;
                }
            input.Move = Vector2.zero;
            yield return Until(() => boat.DockInReach == respite, 8f);
            Assert.Less(Vector3.Distance(home, boat.transform.position), 35f, "a short row");
            Assert.AreEqual(respite, boat.DockInReach, $"near the respite's landing (the boat at {boat.transform.position}, {Vector3.Distance(home, boat.transform.position):0} m from his jetty)");
            apprentice.StepAshore(respite);
            yield return Until(() => apprentice.CurrentState == Apprentice.State.Free, 4f);
            Assert.AreEqual(Apprentice.State.Free, apprentice.CurrentState, "ashore");
            Assert.Less(Vector2.Distance(Flat(apprentice.transform.position), Flat(respite.ashore.position)), 1.5f, "on the respite's beach");
            var hamlet = UnityEngine.Object.FindObjectsByType<AreaEntrance>().First(a => a.areaName == "The Waiting Hamlet");
            yield return Until(() => hamlet.Announced, 2f);
            Assert.IsTrue(hamlet.Announced, "the hamlet named as you come ashore");
        }

        // The chart: out only while you row; his isle on it from the start, the others a "?" each; row near the
        // respite and it's found: its ink spreads in, the "?" goes, and the save remembers it.
        [UnityTest]
        public IEnumerator TheChart_WhileRowing_InksInTheRespite_OnceYouveFoundIt()
        {
            var chart = ChartMap.Instance;
            Assert.IsNotNull(chart, "the chart");
            Assert.AreEqual(3, chart.islands.Length, "the three islands built");
            Assert.IsTrue(chart.IsCharted("The Ferryman's Isle"), "his isle known from the start");
            Assert.IsFalse(chart.IsCharted("The Waiting Hamlet"), "the respite not yet found");
            Assert.IsFalse(chart.IsCharted("The Merchant's Rock"), "nor his rock");
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(0f, chart.Alpha, "not out on foot");

            var boat = UnityEngine.Object.FindAnyObjectByType<Boat>();
            var respite = boat.docks.First(d => d.displayName == "the respite");
            apprentice.Teleport(boat.home.ashore.position);
            yield return null;
            apprentice.Board(boat);
            yield return Until(() => boat.Rowing, 3f);
            yield return Until(() => chart.Alpha >= 1f, 2f);
            Assert.AreEqual(1f, chart.Alpha, "out while rowing");
            Assert.AreEqual(2, chart.QuestionMarksShown, "a \"?\" on each island not yet found");

            for (float t = 0f; t < 30f && !chart.IsCharted("The Waiting Hamlet"); t += Time.deltaTime)
            {
                Vector3 d = respite.mooring.position - boat.transform.position;
                input.Move = new Vector2(d.x, d.z).normalized;
                yield return null;
            }
            input.Move = Vector2.zero;
            Assert.IsTrue(chart.IsCharted("The Waiting Hamlet"), "found, rowing up to it");
            yield return Until(() => chart.IsInked("The Waiting Hamlet"), chart.revealSeconds + 1f);
            Assert.IsTrue(chart.IsInked("The Waiting Hamlet"), "its ink spread in");
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(1, chart.QuestionMarksShown, "its \"?\" gone; his rock's still there");
            CollectionAssert.Contains(SaveSystem.Instance.Capture().charted, "The Waiting Hamlet", "the save remembers it");

            for (float t = 0f; t < 20f && boat.DockInReach != respite; t += Time.deltaTime)
            {
                Vector3 d = respite.mooring.position - boat.transform.position;
                input.Move = d.magnitude > 3f ? new Vector2(d.x, d.z).normalized : Vector2.zero;
                yield return null;
            }
            input.Move = Vector2.zero;
            yield return Until(() => boat.DockInReach == respite, 6f);
            apprentice.StepAshore(respite);
            yield return Until(() => chart.Alpha <= 0f, 3f);
            Assert.AreEqual(0f, chart.Alpha, "put away ashore");
        }

        // Every ruin on the respite: walked into, and out again (the user got stuck in the boathouse: its caved-in roof's
        // planks made a wedge; what lies about in a ruin is walked through now, only its walls stop you).
        [UnityTest]
        public IEnumerator EveryRuin_WalkedInto_YouWalkOutAgain()
        {
            // (with the merchant home: his stall and him at the storehouse's door, as it is for the rest of the game)
            UnityEngine.Object.FindAnyObjectByType<MerchantRescue>().Restore("Rescued:0");
            yield return null;
            foreach (var ruin in Marks("RU"))
            {
                Vector3 centre = At(ruin);
                Vector3 outside = centre + new Vector3(0f, 0.3f, -7f);
                apprentice.Teleport(outside);
                yield return new WaitForSeconds(0.2f);
                for (float t = 0f; t < 2.6f; t += Time.deltaTime)
                {
                    Vector3 to = centre - apprentice.transform.position;
                    input.Move = new Vector2(to.x, to.z).magnitude > 0.5f ? new Vector2(to.x, to.z).normalized : Vector2.zero;
                    yield return null;
                }
                // Inside, every way you might have wandered: out again, south.
                foreach (var nudge in new[] { new Vector2(1f, 1f), new Vector2(-1f, 1f), new Vector2(1f, -0.2f), new Vector2(-1f, -0.2f) })
                {
                    for (float t = 0f; t < 0.8f; t += Time.deltaTime)
                    {
                        input.Move = nudge.normalized;
                        yield return null;
                    }
                    // Out as you'd go: back the way you wandered, to the middle, then south out of it.
                    for (float t = 0f; t < 0.9f; t += Time.deltaTime)
                    {
                        input.Move = -nudge.normalized;
                        yield return null;
                    }
                    for (float t = 0f; t < 1.2f; t += Time.deltaTime)
                    {
                        Vector3 to = new Vector3(centre.x, 0f, apprentice.transform.position.z) - apprentice.transform.position;
                        input.Move = Mathf.Abs(to.x) > 0.2f ? new Vector2(Mathf.Sign(to.x), 0f) : Vector2.zero;
                        yield return null;
                    }
                    for (float t = 0f; t < 4f && apprentice.transform.position.z > centre.z - 6f; t += Time.deltaTime)
                    {
                        Vector3 to = outside - apprentice.transform.position;
                        input.Move = new Vector2(to.x, to.z).normalized;
                        yield return null;
                    }
                    input.Move = Vector2.zero;
                    Assert.Less(apprentice.transform.position.z, centre.z - 5f, $"out of {ruin.label} again (stuck at {apprentice.transform.position}, having wandered {nudge})");
                    for (float t = 0f; t < 2.6f; t += Time.deltaTime)
                    {
                        Vector3 to = centre - apprentice.transform.position;
                        input.Move = new Vector2(to.x, to.z).magnitude > 0.5f ? new Vector2(to.x, to.z).normalized : Vector2.zero;
                        yield return null;
                    }
                }
                input.Move = Vector2.zero;
            }
        }

        // The storehouse (the merchant's, once he's home: the user got stuck in it twice): from anywhere on its floor,
        // with him home and without, you walk out of its door.
        [UnityTest]
        public IEnumerator TheStorehouse_FromAnywhereInside_YouWalkOut()
        {
            var store = Marks("RU").First(m => m.label.Contains("storehouse"));
            Vector3 centre = At(store);
            var stuck = new System.Collections.Generic.List<string>();
            foreach (bool home in new[] { false, true })
            {
                if (home)
                    UnityEngine.Object.FindAnyObjectByType<MerchantRescue>().Restore("Rescued:0");
                for (float de = -1.8f; de <= 1.81f; de += 0.6f)
                    for (float dn = -2.2f; dn <= 2.21f; dn += 0.6f)
                    {
                        Vector3 from = centre + new Vector3(de, 0.3f, dn);
                        apprentice.Teleport(from, onSafeGround: false);
                        yield return new WaitForSeconds(0.15f);
                        Vector3 start = apprentice.transform.position;
                        if (Vector2.Distance(Flat(start), Flat(from)) > 0.6f)
                            continue; // (no room for you there: a wall, a post)
                        for (float t = 0f; t < 1.0f; t += Time.deltaTime)
                        {
                            float dx = centre.x - apprentice.transform.position.x;
                            input.Move = Mathf.Abs(dx) > 0.2f ? new Vector2(Mathf.Sign(dx), 0f) : Vector2.zero;
                            yield return null;
                        }
                        for (float t = 0f; t < 3f && apprentice.transform.position.z > centre.z - 3.6f; t += Time.deltaTime)
                        {
                            input.Move = Vector2.down;
                            yield return null;
                        }
                        input.Move = Vector2.zero;
                        if (apprentice.transform.position.z > centre.z - 3.6f) // (out of its door: its south wall is 3 m from its middle)
                            stuck.Add($"from ({de:0.0}, {dn:0.0}){(home ? " with him home" : "")}: stuck at {apprentice.transform.position - centre}");
                    }
            }
            Assert.IsEmpty(stuck, string.Join("; ", stuck));
        }

        // The map (M; Select on a gamepad): the character screen opens on the whole chart, the world paused behind it,
        // the islands not yet found each a "?".
        [UnityTest]
        public IEnumerator TheMap_OpensOnTheWholeChart()
        {
            var screen = CharacterScreen.Instance;
            Assert.IsNotNull(screen, "the character screen");
            yield return null;
            screen.OpenMap();
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsTrue(screen.Open, "open");
            Assert.AreEqual(CharacterScreen.Tab.Map, screen.Current, "on the map");
            Assert.IsNotNull(screen.MapView, "the chart drawn on it");
            Assert.IsTrue(Pause.IsPaused, "the world paused behind it");
            Assert.AreEqual(2, ChartMap.Instance.QuestionMarksOn(screen.MapView), "the respite and his rock, each a \"?\"");
            Assert.AreEqual(0f, ChartMap.Instance.Alpha, "not the corner chart as well");
            screen.Turn(1);
            Assert.AreEqual(CharacterScreen.Tab.Apprentice, screen.Current, "the pages go round from it");
            screen.Turn(-1);
            Assert.AreEqual(CharacterScreen.Tab.Map, screen.Current);
            screen.Toggle(false);
            yield return null;
            Assert.IsFalse(Pause.IsPaused, "closed: the world goes on");
        }

        // The respite's lantern, on its dais on the old square: Rest there and it's lit, the Mooring post you wake at;
        // the dark street lamps round it kindle one by one, spreading out from it.
        [UnityTest]
        public IEnumerator TheRespitesLantern_Rested_LightsIt_AndTheLampsKindleFromIt()
        {
            var post = UnityEngine.Object.FindObjectsByType<MooringPost>().Single();
            var lamps = UnityEngine.Object.FindObjectsByType<LitWithPost>();
            Assert.GreaterOrEqual(lamps.Length, 3, "the hamlet's street lamps, dark");
            Assert.IsTrue(lamps.All(l => !l.Lit && !l.lamp.enabled), "dark till the lantern's lit");
            Assert.IsFalse(post.IsLit);
            apprentice.Teleport(post.RespawnPoint);
            yield return null;
            post.Rest(apprentice);
            yield return null;
            apprentice.OpenMenu?.Close();
            Assert.IsTrue(post.IsLit, "lit");
            Assert.AreEqual(post, WorldState.Instance.LastRested, "where you wake now");
            var nearest = lamps.OrderBy(l => Vector3.Distance(l.transform.position, post.transform.position)).First();
            var furthest = lamps.OrderBy(l => Vector3.Distance(l.transform.position, post.transform.position)).Last();
            yield return Until(() => nearest.Lit, 6f);
            Assert.IsTrue(nearest.Lit, "the nearest lamp kindled");
            Assert.IsFalse(furthest.Lit, "the furthest not yet: it spreads");
            yield return Until(() => lamps.All(l => l.Lit), 8f);
            Assert.IsTrue(lamps.All(l => l.Lit && l.lamp.enabled), "every lamp lit");
        }

        // The merchant, caged on his rock by the Laden, two archers guarding him: he can't come while they're
        // about. Row there from his jetty (its own jetty out to deep water: the boat comes alongside, no running aground),
        // beat them, open the cage, take the oars: he's in the bow. Put in at the respite: he goes ashore to the
        // storehouse and opens it as his shop: Pitch Pots, and one Ember (one more Healing charge, for good).
        // Saved as rescued, with the Ember sold.
        [UnityTest]
        public IEnumerator TheMerchant_Rescued_FromHisRock_SetsUpShopAtTheRespite()
        {
            var rescue = UnityEngine.Object.FindAnyObjectByType<MerchantRescue>();
            var boat = UnityEngine.Object.FindAnyObjectByType<Boat>();
            Assert.AreEqual(MerchantRescue.Stage.Stranded, rescue.State);
            Assert.AreEqual(2, rescue.guards.Length, "two guards");
            Assert.AreEqual(2, rescue.guards.Count(g => g is LadenArcher), "two archers");
            Assert.IsNotNull(rescue.cageDoor, "in a cage");
            Assert.IsFalse(rescue.CageOpen, "shut");
            Assert.IsFalse(rescue.shop.gameObject.activeSelf, "no shop at the respite yet");
            Assert.IsFalse(rescue.boatFigure.activeSelf, "not in the boat");
            foreach (var g in rescue.guards)
                Assert.Greater(g.transform.position.y, 0.2f, $"{g.name} stands on his rock");
            apprentice.maxHealth = 100000f;
            apprentice.RestoreFully();

            // Rowed out from his jetty to the rock's: alongside its end, never aground.
            apprentice.Teleport(boat.home.ashore.position);
            yield return null;
            apprentice.Board(boat);
            yield return Until(() => boat.Rowing, 3f);
            float stuck = 0f;
            Vector3 last = boat.transform.position;
            // (out past his jetty's end, east, as you'd steer; round the south of his isle; across to the rock, west)
            Vector3 pastTheEnd = boat.home.mooring.position + (boat.home.mooring.position - boat.home.ashore.position).normalized * 6f;
            var isle = Marks("HUT").First();
            var route = new[] { pastTheEnd, new Vector3(isle.e + 20f, 0f, isle.n - 30f), new Vector3(isle.e - 18f, 0f, isle.n - 36f), rescue.islet.mooring.position };
            int leg = 0;
            bool past = false;
            for (float t = 0f; t < 60f && boat.DockInReach != rescue.islet; t += Time.deltaTime)
            {
                Vector3 to = route[leg];
                Vector3 d = to - boat.transform.position;
                d.y = 0f;
                if (leg < route.Length - 1 && d.magnitude < 3f)
                    leg++;
                past = leg == route.Length - 1;
                input.Move = !past || d.magnitude > 2.5f ? new Vector2(d.x, d.z).normalized : Vector2.zero;
                stuck = (!past || d.magnitude > 2.5f) && (boat.transform.position - last).magnitude < 0.002f ? stuck + Time.deltaTime : 0f;
                last = boat.transform.position;
                Assert.Less(stuck, 3f, $"the boat stuck at {boat.transform.position} on its way to his rock's jetty");
                yield return null;
            }
            input.Move = Vector2.zero;
            yield return Until(() => boat.DockInReach == rescue.islet, 6f);
            Assert.AreEqual(rescue.islet, boat.DockInReach, $"alongside his rock's jetty (the boat at {boat.transform.position})");
            Assert.Greater(boat.transform.position.y, -0.6f, "afloat, not sunk into the ground");
            apprentice.StepAshore(rescue.islet);
            yield return Until(() => apprentice.CurrentState == Apprentice.State.Free, 4f);
            Assert.AreEqual(Apprentice.State.Free, apprentice.CurrentState, "ashore on his rock");

            // Speak with him through the bars: beset.
            apprentice.Teleport(rescue.InteractPosition + (rescue.islet.ashore.position - rescue.InteractPosition).normalized * 1.9f);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual("Speak", rescue.PromptLabel);
            rescue.Interact(apprentice);
            Assert.IsInstanceOf<Conversation>(apprentice.OpenMenu, "he talks");
            yield return TalkThrough();
            Assert.AreEqual(MerchantRescue.Stage.Stranded, rescue.State, "still caged");
            // His guards beaten (the fight itself is the Laden's own tests').
            foreach (var g in rescue.guards)
                for (int k = 0; k < 20 && g.IsAlive; k++)
                {
                    g.TakeHit(new Hit { Damage = 1000f, From = apprentice.transform.position });
                    yield return new WaitForSeconds(0.1f);
                }
            Assert.IsTrue(rescue.Clear, $"his guards beaten ({rescue.guards.Count(s => s.IsAlive)} left)");
            yield return null;
            Assert.AreEqual(MerchantRescue.Stage.Stranded, rescue.State, "still shut in, till you open it");
            Assert.AreEqual("Open the cage", rescue.PromptLabel);
            Quaternion shut = rescue.cageDoor.localRotation;
            rescue.Interact(apprentice);
            Assert.AreEqual(MerchantRescue.Stage.Freed, rescue.State, "free");
            yield return TalkThrough();
            yield return new WaitForSeconds(1f);
            Assert.Greater(Quaternion.Angle(shut, rescue.cageDoor.localRotation), 80f, "the cage's door swung wide");
            // Take the oars at his rock: he comes aboard.
            boat.transform.SetPositionAndRotation(rescue.islet.mooring.position, rescue.islet.mooring.rotation);
            yield return null;
            apprentice.Board(boat);
            yield return Until(() => boat.Rowing, 3f);
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(MerchantRescue.Stage.Aboard, rescue.State, "in the boat");
            Assert.IsTrue(rescue.boatFigure.activeSelf, "sat in the bow");
            Assert.IsFalse(rescue.figure.gameObject.activeSelf, "gone from his rock");
            // Rowed home (the row itself is the jetty's test): put in at the respite.
            boat.transform.SetPositionAndRotation(rescue.home.mooring.position, rescue.home.mooring.rotation);
            yield return new WaitForSeconds(0.5f);
            apprentice.StepAshore(rescue.home);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(MerchantRescue.Stage.Rescued, rescue.State, "home");
            yield return TalkThrough();
            yield return new WaitForSeconds(2.5f);
            Assert.IsTrue(rescue.shop.gameObject.activeSelf && rescue.stall.activeSelf, "his shop and his stall at the storehouse");
            Assert.IsFalse(rescue.boatFigure.activeSelf, "out of the boat");
            // His wares: Pitch Pots and an Ember.
            int charges = apprentice.maxHealingCharges;
            apprentice.GainObols(700 - apprentice.Obols);
            var shop = (ShopMenu)rescue.shop.Open(apprentice);
            apprentice.ShowMenu(shop);
            var labels = shop.Rows.Select(r => r.Label).ToArray();
            Assert.IsTrue(labels.Any(l => l.StartsWith("Pitch Pot")), $"Pitch Pots ({string.Join(", ", labels)})");
            Assert.IsTrue(labels.Contains("Ember"), "an Ember");
            int ember = Array.IndexOf(labels, "Ember");
            input.Move = Vector2.zero; // (a menu takes the stick once it's rested)
            yield return null;
            yield return null;
            for (int k = 0; k < ember; k++)
            {
                input.Move = Vector2.down;
                yield return null;
                input.Move = Vector2.zero;
                yield return null;
            }
            Assert.AreEqual(ember, shop.Selected, "the Ember chosen");
            yield return Interact();
            Assert.AreEqual(charges + 1, apprentice.maxHealingCharges, "one more Healing charge, for good");
            Assert.AreEqual(100, apprentice.Obols, "for 600 Obols");
            yield return Interact();
            Assert.AreEqual(charges + 1, apprentice.maxHealingCharges, "only the one");
            Assert.AreEqual("Sold", shop.Rows[ember].Detail);
            shop.Close();
            var saved = SaveSystem.Instance.Capture();
            CollectionAssert.Contains(saved.quests, "merchant=Rescued:1", "saved: rescued, the Ember sold");
            Assert.AreEqual(charges + 1, saved.healingCharges);
        }

        // (SHOTS=dir) The Hub from the game camera: in his hut; out of his door; the jetty and his boat; rowing out; the
        // respite's beach; its square, the lantern lit; the storehouse, the merchant at it; rowing to his rock; on it.
        [UnityTest]
        public IEnumerator TheHub_Captured()
        {
            string outDir = Environment.GetEnvironmentVariable("SHOTS");
            if (string.IsNullOrEmpty(outDir))
                Assert.Ignore("set SHOTS to capture");
            Directory.CreateDirectory(outDir);
            var cam = Camera.main;
            var rig = cam.GetComponent<CameraRig>();
            void Shot(string name)
            {
                var rt = new RenderTexture(1600, 900, 24);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                File.WriteAllBytes(Path.Combine(outDir, $"hub-{name}.png"), tex.EncodeToPNG());
                cam.targetTexture = null;
                RenderTexture.active = null;
                UnityEngine.Object.Destroy(tex);
                rt.Release();
            }
            // With the UI over it (the chart is UI): the screen as shown, at the frame's end.
            IEnumerator ScreenShot(string name)
            {
                yield return new WaitForEndOfFrame();
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(outDir, $"hub-{name}.png"), tex.EncodeToPNG());
                UnityEngine.Object.Destroy(tex);
            }
            IEnumerator Go(Vector3 to, float settle = 1.2f)
            {
                apprentice.Teleport(to);
                rig.SnapToTarget();
                yield return new WaitForSeconds(settle);
            }
            var boat = UnityEngine.Object.FindAnyObjectByType<Boat>();
            var rescue = UnityEngine.Object.FindAnyObjectByType<MerchantRescue>();
            var post = UnityEngine.Object.FindObjectsByType<MooringPost>().Single();
            yield return new WaitForSeconds(1f);
            Shot("01-in-his-hut");
            var hut = Marks("HUT").First();
            yield return Go(At(hut) + new Vector3(0.5f, 0f, -5.5f));
            Shot("02-out-of-his-door");
            yield return Go(boat.home.ashore.position + new Vector3(Mathf.Sign(Marks("HUT").First().e - boat.home.ashore.position.x) * 3f, 0f, 0f)); // (back along his jetty, towards his isle)
            Shot("03-his-jetty-and-boat");
            apprentice.Teleport(boat.home.ashore.position);
            yield return null;
            apprentice.Board(boat);
            yield return Until(() => boat.Rowing, 3f);
            Assert.IsTrue(boat.Rowing, "took the oars (for the shots)");
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                input.Move = new Vector2(1f, 0.6f).normalized; // (out from his jetty, east, towards the respite)
                yield return null;
            }
            Shot("04-rowing-out");
            yield return ScreenShot("04b-the-chart");
            var respite = boat.docks.First(d => d.displayName == "the respite");
            var chart = ChartMap.Instance;
            for (float t = 0f; t < 20f && !chart.IsCharted("The Waiting Hamlet"); t += Time.deltaTime)
            {
                Vector3 d = respite.mooring.position - boat.transform.position;
                input.Move = new Vector2(d.x, d.z).normalized;
                yield return null;
            }
            input.Move = Vector2.zero;
            yield return new WaitForSeconds(1.3f);
            yield return ScreenShot("04c-the-chart-inking");
            yield return new WaitForSeconds(2.5f);
            yield return ScreenShot("04d-the-chart-found");
            boat.transform.SetPositionAndRotation(respite.mooring.position, respite.mooring.rotation);
            yield return new WaitForSeconds(0.3f);
            apprentice.StepAshore(respite);
            yield return Until(() => apprentice.CurrentState == Apprentice.State.Free, 4f);
            rig.SnapToTarget();
            yield return new WaitForSeconds(1.5f);
            Shot("05-the-respites-beach");
            yield return Go(post.RespawnPoint + new Vector3(0f, 0f, -3f));
            Shot("06-the-square-unlit");
            post.Rest(apprentice);
            yield return null;
            apprentice.OpenMenu?.Close();
            yield return new WaitForSeconds(5f);
            Shot("07-the-square-lit");
            CharacterScreen.Instance.OpenMap();
            yield return new WaitForSecondsRealtime(1.2f);
            yield return ScreenShot("07b-the-map");
            CharacterScreen.Instance.Toggle(false);
            yield return null;
            yield return Go(At(Marks("MP").First()) + new Vector3(8f, -1.8f, -14f));
            Shot("08-the-hamlet");
            // The merchant's shop, as it is once he's home.
            rescue.Restore("Rescued:0");
            var shop = Marks("ME").First(m => !m.label.Contains("stranded"));
            yield return Go(At(shop) + new Vector3(0f, 0f, -3.5f));
            Shot("09-his-shop");
            yield return SceneManager.LoadSceneAsync("Lab_HubLayout");
            yield return null;
            apprentice = UnityEngine.Object.FindAnyObjectByType<Apprentice>();
            apprentice.Input = input = new ScriptedInput();
            apprentice.postHitInvulnerability = 1000f;
            cam = Camera.main;
            rig = cam.GetComponent<CameraRig>();
            rescue = UnityEngine.Object.FindAnyObjectByType<MerchantRescue>();
            // His rock from the water (rowing in from the north-east), then ashore.
            Vector3 rock = rescue.islet.ashore.position;
            boat = UnityEngine.Object.FindAnyObjectByType<Boat>();
            boat.transform.position = new Vector3(rock.x + 9f, -0.12f, rock.z + 9f);
            yield return null;
            apprentice.Board(boat);
            yield return Until(() => boat.Rowing, 3f);
            yield return new WaitForSeconds(1f);
            for (float t = 0f; t < 2.5f; t += Time.deltaTime)
            {
                Vector3 d = rock - boat.transform.position;
                input.Move = new Vector2(d.x, d.z).normalized;
                yield return null;
            }
            input.Move = Vector2.zero;
            yield return new WaitForSeconds(0.5f);
            Shot("10-rowing-to-his-rock");
            yield return ScreenShot("10b-the-chart-by-his-rock");
            boat.transform.SetPositionAndRotation(rescue.islet.mooring.position, rescue.islet.mooring.rotation);
            yield return new WaitForSeconds(0.3f);
            apprentice.StepAshore(rescue.islet);
            yield return Until(() => apprentice.CurrentState == Apprentice.State.Free, 4f);
            yield return Go(rock, 2.5f);
            Shot("11-his-rock");
            yield return Go(rescue.figure.position + new Vector3(0f, 0f, -4f), 2f);
            Shot("12-the-merchant-stranded");
        }
    }
}
