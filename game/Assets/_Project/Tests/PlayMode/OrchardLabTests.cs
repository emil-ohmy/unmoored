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
    static class TestVectors
    {
        public static Vector3 Flat(this Vector3 v) => new Vector3(v.x, 0f, v.z);
    }

    // The Orchard of Last Autumn's lab (Scenes/Lab_Orchard.unity): its terraces walk up (steps) and drop down, the press
    // house's loft is reached by its stair (and the roof fades inside), the air has its leaves and mist, the night its
    // harvest moon.
    public class OrchardLabTests
    {
        Apprentice apprentice;
        ScriptedInput input;
        TesterPost post;

        [UnitySetUp]
        public IEnumerator LoadOrchard()
        {
            Application.targetFrameRate = -1;
            Time.captureDeltaTime = 1f / 60f;
            yield return SceneManager.LoadSceneAsync("Lab_Orchard");
            yield return null;
            apprentice = UnityEngine.Object.FindAnyObjectByType<Apprentice>();
            apprentice.Input = input = new ScriptedInput();
            // The rows' own Soured start asleep (for play-testing one thing at a time): the tests want them there.
            post = UnityEngine.Object.FindAnyObjectByType<TesterPost>();
            Assert.IsFalse(post.ResidentsAwake, "the rows' own start asleep");
            post.SetResidents(true);
            // The Gleaners and the Thresher keep out of every test but their own (they'd cut into the rest).
            if (!TestContext.CurrentContext.Test.Name.Contains("Gleaner"))
                foreach (var g in UnityEngine.Object.FindObjectsByType<Gleaner>(FindObjectsSortMode.None))
                    g.passive = true;
            if (!TestContext.CurrentContext.Test.Name.Contains("Thresher"))
                foreach (var t in UnityEngine.Object.FindObjectsByType<Thresher>(FindObjectsSortMode.None))
                    t.passive = true;
            yield return new WaitForSeconds(0.3f);
        }

        [TearDown]
        public void ResetTime()
        {
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
        }

        IEnumerator Walk(Vector2 move, float seconds)
        {
            input.Move = move;
            yield return new WaitForSeconds(seconds);
            input.Move = Vector2.zero;
            yield return new WaitForSeconds(0.2f);
        }

        // Its night: a warm low moon (not the city's cold high one), the leaves falling, the mist lying low.
        [UnityTest]
        public IEnumerator TheOrchard_HasItsHarvestMoon_LeavesAndMist()
        {
            var moon = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l => l.type == LightType.Directional);
            Assert.Greater(moon.color.r, moon.color.b, "a warm moon");
            Assert.Less(moon.transform.eulerAngles.x, 35f, "and low: long shadows");
            var air = GameObject.Find("Orchard Air");
            Assert.IsNotNull(air);
            yield return new WaitForSeconds(0.5f);
            var leaves = air.transform.Find("Falling Leaves").GetComponent<ParticleSystem>();
            Assert.Greater(leaves.particleCount, 50, "leaves in the air from the start");
            Assert.Greater(air.GetComponentsInChildren<ParticleSystem>().Count(p => p.name == "Mist"), 2, "mist on the terraces");
        }

        // Up the steps from the bottom terrace to the middle, and from the middle to the top; down again by a drop.
        [UnityTest]
        public IEnumerator TheTerraces_WalkUpTheSteps_AndDropDown()
        {
            apprentice.Teleport(new Vector3(-9f, 0.55f, -1.6f));
            yield return Walk(Vector2.up, 1.8f);
            Assert.AreEqual(1.9f, apprentice.transform.position.y, 0.2f, $"up on the middle terrace ({apprentice.transform.position})");
            apprentice.Teleport(new Vector3(3f, 1.95f, 6.8f));
            yield return Walk(Vector2.up, 1.8f);
            Assert.AreEqual(3.3f, apprentice.transform.position.y, 0.2f, $"up on the top terrace ({apprentice.transform.position})");
            apprentice.Teleport(new Vector3(-6f, 3.35f, 10.8f));
            yield return Walk(Vector2.down, 1f);
            Assert.AreEqual(1.9f, apprentice.transform.position.y, 0.2f, "dropped down a terrace (one way)");
            Assert.IsTrue(apprentice.IsAlive && apprentice.CurrentState == Apprentice.State.Free, "no harm in it");
        }

        // The press house: up its stair (stepped onto from the floor beside it) to the loft; inside, its roof fades (and the loft over you,
        // down on the floor).
        [UnityTest]
        public IEnumerator ThePressHouse_UpTheStairToTheLoft_TheRoofFades()
        {
            var house = UnityEngine.Object.FindObjectsByType<Storeys>(FindObjectsSortMode.None).First(st => st.name == "Press House");
            apprentice.Teleport(new Vector3(12.4f, 1.95f, 3.5f)); // (on the floor, beside the stair's foot)
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(0, house.Level, "inside, on the floor");
            Assert.IsFalse(house.Shown(2), "the roof gone");
            Assert.IsFalse(house.Shown(1), "and the loft over you");
            yield return Walk(Vector2.right, 0.9f); // onto the stair from the side
            Assert.Greater(apprentice.transform.position.x, 13.5f, $"onto the stair ({apprentice.transform.position})");
            yield return Walk(Vector2.up, 2.6f);
            Assert.AreEqual(4.3f, apprentice.transform.position.y, 0.25f, $"up in the loft ({apprentice.transform.position})");
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(1, house.Level);
            Assert.IsTrue(house.Shown(1));
            Assert.IsFalse(house.Shown(2), "the roof still gone");
        }

        MothFlock Flock(string name) => UnityEngine.Object.FindObjectsByType<MothFlock>(FindObjectsSortMode.None).First(f => f.name == name);

        IEnumerator WaitFor(Func<bool> done, float seconds, string what)
        {
            for (float t = 0f; t < seconds && !done(); t += Time.deltaTime)
                yield return null;
            Assert.IsTrue(done(), $"waited {seconds} s for {what}");
        }

        // A flock circles its lantern while nothing's near; come close and they all come to you, circling, and send one
        // in at a time: it stalls, flaring, then dives, and strikes if you stand there.
        [UnityTest]
        public IEnumerator Moths_CircleTheirLantern_ThenComeAndDive()
        {
            var flock = Flock("Moths (middle terrace)");
            Assert.AreEqual(6, flock.Moths.Count);
            Assert.IsFalse(flock.Chasing, "circling their light");
            Assert.Less(Vector3.Distance(flock.Moths[0].transform.position, flock.lamp.position), 3f);
            Moth dived = null;
            Action<Moth> onDive = m => { if (m.Flock == flock) dived = m; };
            Moth.Dived += onDive;
            try
            {
                float health = apprentice.Health;
                apprentice.Teleport(new Vector3(0.8f, 1.95f, 4.2f));
                yield return WaitFor(() => flock.Chasing, 3f, "the flock coming");
                yield return WaitFor(() => dived != null, 6f, "one diving");
                yield return WaitFor(() => apprentice.Health < health, 2f, "its dive striking");
                Assert.AreEqual(health - dived.diveDamage, apprentice.Health, 0.5f, "a small hurt");
                int diving = flock.Moths.Count(m => m.Diving);
                Assert.LessOrEqual(diving, 1, "one at a time");
            }
            finally { Moth.Dived -= onDive; }
        }

        // One blow scatters a Moth; a heavy one goes on through all it reaches.
        [UnityTest]
        public IEnumerator Moths_OneBlowEach_TheHeavySweepsThroughSeveral()
        {
            var moths = Flock("Moths (middle terrace)").Moths;
            apprentice.Teleport(new Vector3(0.5f, 1.95f, 3.2f));
            apprentice.transform.rotation = Quaternion.LookRotation(Vector3.right);
            for (int i = 0; i < 3; i++)
                moths[i].Pin(apprentice.transform.position + new Vector3(1.3f, 1.0f, (i - 1) * 0.6f));
            for (int i = 4; i < moths.Count; i++)
                moths[i].Pin(apprentice.transform.position + new Vector3(-6f, 3f, i)); // (the rest held out of it: no dive cutting in)
            yield return null;
            input.PressHeavy();
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(3, moths.Take(3).Count(m => !m.IsAlive), "all three, in one heavy swing");
            moths[3].Pin(apprentice.transform.position + new Vector3(1.2f, 1.0f, 0f));
            yield return new WaitForSeconds(0.3f);
            input.PressLight();
            yield return new WaitForSeconds(0.6f);
            Assert.IsFalse(moths[3].IsAlive, "and one light blow, one Moth");
        }

        // Fire takes them like paper, and one alight sets the next alight: a flock goes up together.
        [UnityTest]
        public IEnumerator Moths_OneAlight_SetsTheFlockAlight()
        {
            var flock = Flock("Moths (middle terrace)");
            foreach (var m in flock.Moths)
                m.passive = true; // (circling their lantern, close together)
            yield return new WaitForSeconds(0.5f);
            Burning.Set(flock.Moths[0], 1.5f, 6f);
            yield return WaitFor(() => flock.Alive == 0, 6f, "the whole flock gone up");
        }

        // Everything in the Orchard burns harder: the same fire does more here than in the Drowned City.
        [UnityTest]
        public IEnumerator InTheOrchard_EverythingBurnsHarder()
        {
            Assert.Greater(AreaTraits.FireHarm, 1.4f, "the Orchard's dry");
            var post = UnityEngine.Object.FindAnyObjectByType<TesterPost>();
            var laden = (Laden)post.spawner.SpawnAt("Laden", new Vector3(-4f, 0.55f, -5f), Vector3.forward);
            laden.passive = true;
            yield return new WaitForSeconds(0.3f);
            float before = laden.Health;
            laden.TakeBurn(10f, laden.transform.position);
            Assert.AreEqual(before - 10f * AreaTraits.FireHarm, laden.Health, 0.01f);
        }

        // A dive caught on a perfect block breaks against the oar.
        [UnityTest]
        public IEnumerator Moths_ADivePerfectBlocked_Scatters()
        {
            var flock = Flock("Moths (middle terrace)");
            Moth dived = null;
            Action<Moth> onDive = m => { if (m.Flock == flock) dived = m; };
            Moth.Dived += onDive;
            try
            {
                apprentice.Teleport(new Vector3(0.8f, 1.95f, 4.2f));
                yield return WaitFor(() => dived != null, 8f, "one diving");
                var moth = dived;
                var toIt = moth.transform.position - apprentice.transform.position;
                apprentice.transform.rotation = Quaternion.LookRotation(new Vector3(toIt.x, 0f, toIt.z));
                yield return WaitFor(() => !moth.IsAlive || Vector3.Distance(moth.transform.position, apprentice.transform.position + Vector3.up * 0.6f) < 1.7f, 2f, "it close");
                input.BlockHeld = true;
                yield return WaitFor(() => !moth.IsAlive, 1f, "it broken on the block");
                input.BlockHeld = false;
            }
            finally { Moth.Dived -= onDive; }
        }

        // ---- The Glasshouse (the Gardener's arena)

        // Through the field's far gateway, along the path, in at the Glasshouse's doors: inside, its roof fades.
        [UnityTest]
        public IEnumerator TheGlasshouse_BeyondTheFieldsFarGate_ItsRoofFadesInside()
        {
            var far = UnityEngine.Object.FindObjectsByType<ArenaGate>(FindObjectsSortMode.None).First(g => g.name == "Field Gate (far)");
            var doors = UnityEngine.Object.FindObjectsByType<ArenaGate>(FindObjectsSortMode.None).First(g => g.name == "Glasshouse Doors");
            var house = UnityEngine.Object.FindObjectsByType<Storeys>(FindObjectsSortMode.None).First(st => st.name == "The Glasshouse");
            Assert.IsFalse(far.Shut || doors.Shut, "open: no fight on");
            Vector3 way = far.transform.position;
            apprentice.Teleport(new Vector3(way.x, way.y + 0.05f, way.z - 2f));
            yield return Walk(Vector2.up, 3.6f);
            Assert.Greater(apprentice.transform.position.z, doors.transform.position.z + 1.5f, $"through the gateway, along the path and in at the doors ({apprentice.transform.position})");
            Assert.AreEqual(3.3f, apprentice.transform.position.y, 0.3f, "on its floor");
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(0, house.Level, "inside");
            Assert.IsFalse(house.Shown(1), "the roof gone");
            // Its channels (down its sides): shallow water to wade, which puts out flames.
            apprentice.SetAlight();
            apprentice.Teleport(doors.transform.position + new Vector3(7.4f, 0.05f, 8f));
            yield return Walk(Vector2.right, 0.8f);
            Assert.IsFalse(apprentice.Alight, $"waded in: out ({apprentice.transform.position})");
            Assert.IsTrue(apprentice.IsAlive && apprentice.CurrentState == Apprentice.State.Free, "no drowning in it");
            // And out again, up its far kerb onto the floor.
            float across = doors.transform.position.x + 8.6f + 0.8f;
            yield return Walk(Vector2.right, 1.2f);
            Assert.Greater(apprentice.transform.position.x, across, $"out of it, over the far kerb ({apprentice.transform.position})");
            Assert.AreEqual(3.36f, apprentice.transform.position.y, 0.15f, "back up on the floor");
        }

        // ---- Father Moth, Who Gathered Autumn (the Gardener)

        FatherMoth Gardener() => UnityEngine.Object.FindAnyObjectByType<FatherMoth>();
        ArenaGate GlasshouseDoors() => UnityEngine.Object.FindObjectsByType<ArenaGate>(FindObjectsSortMode.None).First(g => g.name == "Glasshouse Doors");

        // In at the Glasshouse's doors and on a few steps: he wakes (and he's up off the tree, on the wing).
        IEnumerator WakeHim(FatherMoth m)
        {
            var doors = GlasshouseDoors();
            apprentice.Teleport(doors.transform.position + new Vector3(0f, 0.1f, 11.5f));
            yield return WaitFor(() => m.Woken, 1f, "him woken");
            yield return WaitFor(() => m.CurrentState == Soured.State.Chase && m.Height > 2.5f, 4f, "him up on the wing");
        }

        // Waits as WaitFor does, keeping the Apprentice on their feet (he'd wear an idle one down before long).
        IEnumerator WaitUp(Func<bool> done, float seconds, string what)
        {
            for (float t = 0f; t < seconds && !done(); t += Time.deltaTime)
            {
                if (apprentice.Health < apprentice.maxHealth * 0.6f)
                    apprentice.RestoreFully();
                yield return null;
            }
            Assert.IsTrue(done(), $"waited {seconds} s for {what}");
        }

        void Face(Component c)
        {
            Vector3 to = c.transform.position - apprentice.transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f)
                apprentice.transform.rotation = Quaternion.LookRotation(to);
        }

        // Folded on the dead orange tree like a leaf; come in and he wakes, the doors swing shut behind you, and his
        // fight is on.
        [UnityTest]
        public IEnumerator TheGardener_FoldedOnTheTree_WakesWhenYouComeIn_TheDoorsShut()
        {
            var m = Gardener();
            var doors = GlasshouseDoors();
            Assert.IsNotNull(m, "he's in the Glasshouse");
            Assert.IsFalse(m.Woken, "folded on his tree");
            Assert.IsFalse(doors.Shut);
            Assert.AreEqual("Father Moth", m.Title);
            Assert.AreEqual("Who Gathered Autumn", m.Epithet);
            yield return WakeHim(m);
            Assert.IsTrue(doors.Shut, "the doors shut behind you");
            Assert.AreSame(m, BossFight.Current, "his fight is on");
            Assert.IsTrue(m.OutOfReach, "on the wing, out of the oar's reach");
        }

        // On the wing he's above the oar: a swing passes under him.
        [UnityTest]
        public IEnumerator TheGardener_OnTheWing_TheOarPassesUnder()
        {
            var m = Gardener();
            yield return WakeHim(m);
            Vector3 under = m.transform.position;
            apprentice.Teleport(new Vector3(under.x, m.floorY + 0.05f, under.z - 1.2f));
            Face(m);
            input.PressLight();
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(m.maxHealth, m.Health, 0.01f, "nothing landed");
        }

        // He keeps to one place, over the north of the floor, wherever you go.
        [UnityTest]
        public IEnumerator TheGardener_KeepsToOnePlace_OverTheNorthOfTheFloor()
        {
            var m = Gardener();
            yield return WakeHim(m);
            yield return WaitUp(() => (m.transform.position - m.hover).Flat().magnitude < 1.5f, 4f, "him at his place");
            apprentice.Teleport(m.middle + new Vector3(-6f, 0.05f, -4f));
            float furthest = 0f;
            for (float t = 0f; t < 6f; t += Time.deltaTime)
            {
                if (apprentice.Health < apprentice.maxHealth * 0.6f)
                    apprentice.RestoreFully();
                furthest = Mathf.Max(furthest, (m.transform.position - m.hover).Flat().magnitude);
                yield return null;
            }
            Assert.Less(furthest, 1.5f, "he stays put");
        }

        // His beats throw leaves in phase 1's run: a fan, three aimed, a fan, a ring, three aimed, a fan; then he's spent.
        [UnityTest]
        public IEnumerator TheGardener_HisBeats_ThrowLeavesInPatterns_ThenHesSpent()
        {
            var m = Gardener();
            var thrown = new System.Collections.Generic.List<FatherMoth.Pattern>();
            int fanLeaves = -1;
            Action<FatherMoth, FatherMoth.Pattern> onBeat = (_, p) => thrown.Add(p);
            FatherMoth.Beat += onBeat;
            try
            {
                yield return WakeHim(m);
                apprentice.Teleport(m.middle + new Vector3(0f, 0.05f, -5f));
                yield return WaitUp(() => thrown.Count >= 1, 6f, "his first beat");
                yield return null;
                fanLeaves = DriftLeaf.Live;
                yield return WaitUp(() => m.Spent, 30f, "him spent");
                CollectionAssert.AreEqual(new[] { FatherMoth.Pattern.Fan, FatherMoth.Pattern.Volley, FatherMoth.Pattern.Fan,
                                                  FatherMoth.Pattern.Ring, FatherMoth.Pattern.Volley, FatherMoth.Pattern.Fan }, thrown);
                Assert.GreaterOrEqual(fanLeaves, m.fanCount, "a fan of five");
            }
            finally { FatherMoth.Beat -= onBeat; }
        }

        // A leaf strikes you if you stand in its way.
        [UnityTest]
        public IEnumerator TheGardener_HisLeaves_StrikeYouInTheirWay()
        {
            var m = Gardener();
            yield return WakeHim(m);
            apprentice.Teleport(m.hover + new Vector3(0f, 0.05f, -5f));
            float health = apprentice.Health;
            yield return WaitFor(() => apprentice.Health < health, 8f, "a leaf striking you");
        }

        // Spent, he's on the floor a while and the oar reaches him; then he rises and begins again.
        [UnityTest]
        public IEnumerator TheGardener_Spent_OnTheFloor_TheOarReachesHim_ThenHeRises()
        {
            var m = Gardener();
            bool exhausted = false;
            Action<FatherMoth> onSpent = _ => exhausted = true;
            FatherMoth.Exhausted += onSpent;
            try
            {
                yield return WakeHim(m);
                yield return WaitUp(() => m.Spent, 30f, "him spent");
                Assert.IsTrue(exhausted);
                Assert.Less(m.Height, 0.3f, "on the floor");
                Assert.IsFalse(m.OutOfReach);
                apprentice.Teleport(m.transform.position + new Vector3(0f, 0.05f, -2.6f));
                Face(m);
                float before = m.Health;
                input.PressHeavy();
                yield return new WaitForSeconds(1.2f);
                Assert.Less(m.Health, before, "struck");
                yield return WaitUp(() => !m.Spent && m.Height > 2.5f, m.spentTime + 4f, "him up again");
                Assert.GreaterOrEqual(m.BeatsLeft, 5, "his beats begun again");
            }
            finally { FatherMoth.Exhausted -= onSpent; }
        }

        // Brought to his phase's mark, he's untouchable (no blow carries him further) until he's up; then his next
        // phase begins.
        [UnityTest]
        public IEnumerator TheGardener_AtHisPhasesMark_Untouchable_TillHeRises_ThenPhaseTwo()
        {
            var m = Gardener();
            yield return WakeHim(m);
            yield return WaitUp(() => m.Spent, 30f, "him spent");
            m.TakeBurn(m.maxHealth, m.transform.position); // (far more than the phase holds)
            Assert.AreEqual(m.maxHealth * 0.75f, m.Health, 0.5f, "held at the mark");
            Assert.IsTrue(m.Untouchable);
            apprentice.Teleport(m.transform.position + new Vector3(0f, 0.05f, -2.6f));
            Face(m);
            input.PressLight();
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(m.maxHealth * 0.75f, m.Health, 0.5f, "the oar takes nothing off him either");
            Assert.AreEqual(1, m.Phase);
            yield return WaitUp(() => m.Phase == 2, 4f, "his next phase");
            yield return WaitUp(() => m.Height > 2.5f, 4f, "him up");
            Assert.IsFalse(m.Untouchable, "up again: open to harm (when he's next spent)");
        }

        // Phase 2: more at once, and more kinds: a spiral stream, seed pods that burst into rings, oranges from the vault.
        [UnityTest]
        public IEnumerator TheGardener_PhaseTwo_Spirals_SeedPods_FallingFruit()
        {
            var m = Gardener();
            var thrown = new System.Collections.Generic.List<FatherMoth.Pattern>();
            bool pods = false, fruit = false;
            Action<FatherMoth, FatherMoth.Pattern> onBeat = (_, p) => thrown.Add(p);
            FatherMoth.Beat += onBeat;
            try
            {
                yield return WakeHim(m);
                yield return WaitUp(() => m.Spent, 30f, "him spent");
                m.TakeBurn(m.maxHealth, m.transform.position);
                yield return WaitUp(() => m.Phase == 2, 4f, "phase 2");
                thrown.Clear();
                apprentice.Teleport(m.middle + new Vector3(0f, 0.05f, -4f));
                yield return WaitUp(() =>
                {
                    pods |= SeedPod.Live > 0;
                    fruit |= FallingFruit.Live > 0;
                    return m.Spent;
                }, 40f, "him spent again");
                Assert.AreEqual(FatherMoth.Pattern.Spiral, thrown[0], "a spiral first");
                Assert.IsTrue(pods, "seed pods");
                Assert.IsTrue(fruit, "oranges from the vault");
                Assert.Greater(thrown.Count, 6, "more than phase 1 threw");
            }
            finally { FatherMoth.Beat -= onBeat; }
        }

        // Phase 2 brought to its mark: he doesn't fly up again, but heaves himself onto his forelegs (phase 3, afoot).
        [UnityTest]
        public IEnumerator TheGardener_PhaseTwosMark_HeComesAfterYouAfoot()
        {
            var m = Gardener();
            apprentice.Teleport(m.middle + new Vector3(0f, 0.05f, -5f));
            m.BeginAt(2);
            Assert.AreEqual(2, m.Phase);
            yield return WaitUp(() => m.Spent, 45f, "him spent");
            m.TakeBurn(m.maxHealth, m.transform.position);
            Assert.AreEqual(m.maxHealth * 0.5f, m.Health, 0.5f, "held at half");
            yield return WaitUp(() => m.Phase == 3 && m.Afoot, 4f, "phase 3, afoot");
            Assert.Less(m.Height, 0.3f, "on the floor");
        }

        // Afoot, his shears turn your blows; a perfect block on a strike stuns him, and then the oar gets through.
        [UnityTest]
        public IEnumerator TheGardener_Afoot_HisShearsTurnBlows_APerfectBlockStunsHim()
        {
            var m = Gardener();
            apprentice.Teleport(m.middle + new Vector3(0f, 0.05f, -5f));
            m.BeginAt(3);
            yield return WaitUp(() => m.Afoot && m.CurrentState == Soured.State.Chase, 3f, "him afoot");
            apprentice.Teleport(m.transform.position + (apprentice.transform.position - m.transform.position).Flat().normalized * 2.6f + Vector3.up * 0.05f);
            Face(m);
            float before = m.Health;
            input.PressLight();
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(before, m.Health, 0.01f, "turned on his shears");
            // (a strike can miss, or land while the Apprentice is untouchable from the last: try the next)
            for (int tries = 0; tries < 5 && m.CurrentState != Soured.State.Stunned; tries++)
            {
                yield return WaitUp(() => m.CurrentState == Soured.State.Strike, 6f, "a strike coming");
                Face(m);
                input.BlockHeld = true;
                yield return WaitFor(() => m.CurrentState != Soured.State.Strike, 1f, "the strike over");
                input.BlockHeld = false;
                if (m.CurrentState != Soured.State.Stunned)
                {
                    yield return new WaitForSeconds(0.4f);
                    apprentice.Teleport(m.transform.position + (apprentice.transform.position - m.transform.position).Flat().normalized * 2.4f + Vector3.up * 0.05f);
                }
            }
            Assert.AreEqual(Soured.State.Stunned, m.CurrentState, "him stunned on the block");
            yield return new WaitForSeconds(0.25f);
            Face(m);
            before = m.Health;
            input.PressLight();
            yield return new WaitForSeconds(0.5f);
            Assert.Less(m.Health, before, "a riposte gets through");
        }

        // Dodged (or not) through a dozen strikes, he's spent: down, open; then up onto his forelegs again.
        [UnityTest]
        public IEnumerator TheGardener_Afoot_ADozenStrikes_ThenHesSpent_ThenAfootAgain()
        {
            var m = Gardener();
            apprentice.Teleport(m.middle + new Vector3(0f, 0.05f, -5f));
            m.BeginAt(3);
            yield return WaitUp(() => m.Spent, 60f, "him spent");
            Assert.GreaterOrEqual(m.Strikes, m.strikesBeforeSpent);
            Assert.IsFalse(m.OutOfReach);
            yield return WaitUp(() => m.Afoot && !m.Spent, m.spentTime + 4f, "him afoot again");
            Assert.AreEqual(3, m.Phase);
        }

        // Brought to the quarter mark afoot, he takes to the air again: phase 4.
        [UnityTest]
        public IEnumerator TheGardener_Afoot_AtTheQuarterMark_HeTakesWing()
        {
            var m = Gardener();
            apprentice.Teleport(m.middle + new Vector3(0f, 0.05f, -5f));
            m.BeginAt(3);
            yield return WaitUp(() => m.Afoot && m.CurrentState == Soured.State.Chase, 3f, "him afoot");
            m.TakeBurn(m.maxHealth, m.transform.position);
            Assert.AreEqual(m.maxHealth * 0.25f, m.Health, 0.5f, "held at the quarter");
            yield return WaitUp(() => m.Phase == 4 && m.Height > 2.5f, 5f, "phase 4, on the wing");
        }

        // Phase 4: he screams, and every lamp falls at once; it goes dark, far darker than the night outside.
        [UnityTest]
        public IEnumerator TheGardener_PhaseFour_HisScreamBringsTheLampsDown_ItGoesVeryDark()
        {
            var m = Gardener();
            var moon = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l => l.type == LightType.Directional);
            float moonBefore = moon.intensity, ambientBefore = RenderSettings.ambientSkyColor.grayscale;
            apprentice.Teleport(m.middle + new Vector3(0f, 0.05f, -5f));
            m.BeginAt(4);
            Assert.AreEqual(4, m.Phase);
            bool screamed = false;
            Action<FatherMoth> onScream = _ => screamed = true;
            FatherMoth.Screamed += onScream;
            yield return WaitUp(() => m.LampsLeft == 0, 12f, "every lamp down");
            FatherMoth.Screamed -= onScream;
            Assert.IsTrue(screamed, "brought down by his scream");
            yield return new WaitForSeconds(2.5f);
            Assert.Less(moon.intensity, moonBefore * 0.12f, "the moon all but gone");
            Assert.Less(RenderSettings.ambientSkyColor.grayscale, ambientBefore * 0.12f, "and the night's own light");
            Assert.IsTrue(m.lamps.All(l => !l.enabled || l.intensity < 0.05f), "the lamps out");
        }

        // Phase 4: the vault coming down (debris to dodge) while he gathers; one great section crashes in and stays; behind
        // it, his blast can't reach you; then he's down for good.
        [UnityTest]
        public IEnumerator TheGardener_PhaseFour_BehindTheFallenVault_HisBlastCantReachYou_ThenHesDownForGood()
        {
            var m = Gardener();
            bool? sheltered = null;
            Action<FatherMoth, bool> onBlast = (_, safe) => sheltered = safe;
            FatherMoth.Blasted += onBlast;
            try
            {
                apprentice.Teleport(m.middle + new Vector3(0f, 0.05f, -6f));
                m.BeginAt(4);
                yield return WaitUp(() => FallingDebris.Live > 0, 15f, "debris falling");
                yield return WaitUp(() => m.Shelter != null && m.Shelter.Down, 30f, "a section of the vault down, standing");
                Assert.IsTrue(m.Gathers == FatherMoth.Gathering.Drawing, "still gathering");
                Assert.IsFalse(m.Shelter.Shields(m.HollowPoint, apprentice.transform.position + Vector3.up), "it doesn't land shielding you: a run to it");
                Assert.GreaterOrEqual((m.Shelter.transform.position - apprentice.transform.position).Flat().magnitude, 3.5f, "a way off from you");
                // Behind it: it between him and you.
                Vector3 away = (m.Shelter.transform.position - m.transform.position).Flat().normalized;
                yield return WaitUp(() =>
                {
                    apprentice.Teleport(m.Shelter.transform.position + away * 1.3f + Vector3.up * 0.05f);
                    apprentice.RestoreFully();
                    return sheltered.HasValue;
                }, 10f, "his blast");
                Assert.IsTrue(sheltered.Value, "sheltered by the fallen vault");
                Assert.AreEqual(apprentice.maxHealth, apprentice.Health, 0.01f, "untouched by it");
                yield return WaitUp(() => m.Spent, 6f, "him fallen");
                yield return new WaitForSeconds(8f);
                Assert.IsTrue(m.Spent && m.Final, "down for good");
                float before = m.Health;
                apprentice.Teleport(m.transform.position + (apprentice.transform.position - m.transform.position).Flat().normalized * 2.6f + Vector3.up * 0.05f);
                Face(m);
                input.PressHeavy();
                yield return new WaitForSeconds(1.2f);
                Assert.Less(m.Health, before, "and open to the oar");
            }
            finally { FatherMoth.Blasted -= onBlast; }
        }

        // Stand still while the vault comes down, and it finds you.
        [UnityTest]
        public IEnumerator TheGardener_PhaseFour_StandStill_TheDebrisFindsYou()
        {
            var m = Gardener();
            apprentice.Teleport(m.middle + new Vector3(3f, 0.05f, -5f));
            m.BeginAt(4);
            yield return WaitUp(() => FallingDebris.Live > 0, 15f, "the vault coming down");
            apprentice.RestoreFully();
            float before = apprentice.Health;
            yield return WaitFor(() => apprentice.Health < before, 5f, "a piece coming down on you");
        }

        // In the open when he lets go, his blast all but ends you (no dodging it).
        [UnityTest]
        public IEnumerator TheGardener_PhaseFour_InTheOpen_HisBlastAllButEndsYou()
        {
            var m = Gardener();
            bool? sheltered = null;
            float before = 0f;
            Action<FatherMoth, bool> onBlast = (_, safe) => sheltered = safe;
            FatherMoth.Blasted += onBlast;
            try
            {
                apprentice.Teleport(m.middle + new Vector3(0f, 0.05f, -6f));
                m.BeginAt(4);
                yield return WaitUp(() => m.Shelter != null && m.Shelter.Down, 40f, "the section down");
                yield return WaitUp(() =>
                {
                    if (sheltered.HasValue)
                        return true;
                    // In the open: the side of him away from the section; ready to dodge as it goes.
                    Vector3 off = (m.transform.position - m.Shelter.transform.position).Flat().normalized;
                    apprentice.Teleport(m.transform.position.Flat() + Vector3.up * (m.floorY + 0.05f) + off * 4f);
                    apprentice.RestoreFully();
                    before = apprentice.Health;
                    if (m.StateTime > m.gatherTime - 0.15f)
                        input.PressDash();
                    return false;
                }, 10f, "his blast");
                Assert.IsFalse(sheltered.Value);
                Assert.IsTrue(!apprentice.IsAlive || apprentice.Health <= before - m.blastDamage + 0.5f, $"struck: {apprentice.Health}");
            }
            finally { FatherMoth.Blasted -= onBlast; }
        }

        // His music: a track for each of his four phases (Last Autumn grown huge), crossfading in step as they turn.
        [UnityTest]
        public IEnumerator TheGardener_HisMusic_ATrackForEachPhase()
        {
            var m = Gardener();
            var music = UnityEngine.Object.FindAnyObjectByType<MusicPlayer>();
            Assert.AreEqual(4, m.Music.Length, "four tracks");
            Assert.IsTrue(m.Music.All(c => c != null), "every one there");
            Assert.IsNotNull(m.endTune, "and the music box's last phrase, for when he's beaten");
            yield return WakeHim(m);
            yield return WaitUp(() => music.FightPhase == 1, 3f, "his first track");
            yield return WaitUp(() => m.Spent, 30f, "him spent");
            m.TakeBurn(m.maxHealth, m.transform.position);
            yield return WaitUp(() => m.Phase == 2 && music.FightPhase == 2, 6f, "his second track");
            apprentice.Teleport(m.middle + new Vector3(0f, 0.05f, -5f));
            m.BeginAt(4);
            yield return WaitUp(() => music.FightPhase == 4, 4f, "his last track");
        }

        // His fall made a moment of (as every Boss's): time held and slowed, the camera closing in on him as he goes; then
        // back to you.
        [UnityTest]
        public IEnumerator TheGardener_HisFall_TimeSlows_TheCameraClosesIn()
        {
            var m = Gardener();
            yield return WakeHim(m);
            int before = BossFall.Fallen;
            m.Slay(apprentice.transform.position);
            Assert.AreEqual(before + 1, BossFall.Fallen, "his fall framed");
            yield return WaitFor(() => CameraRig.Instance.Zoom < 0.95f, 1.5f, "the camera closing in");
            Assert.IsTrue(BossFall.Framing);
            yield return WaitFor(() => !BossFall.Framing && CameraRig.Instance.Zoom > 0.97f, 8f, "the camera back with you");
        }

        // The Hook glances off him.
        [UnityTest]
        public IEnumerator TheGardener_TheHook_GlancesOff()
        {
            if (!apprentice.HasHook)
                apprentice.Restore(apprentice.Obols, 3, true);
            var m = Gardener();
            yield return WakeHim(m);
            Assert.AreEqual(HookResult.Shrugged, m.OnHooked(apprentice));
            Assert.Greater(m.Height, 2f, "still up there");
        }

        // Beaten: "MOTHBALLED", written in the Ledger, the doors open.
        [UnityTest]
        public IEnumerator TheGardener_Beaten_HisFarewell_TheLedger_TheDoorsOpen()
        {
            var m = Gardener();
            IBoss beaten = null;
            Action<IBoss> onDefeat = b => beaten = b;
            BossFight.Defeated += onDefeat;
            try
            {
                yield return WakeHim(m);
                m.Slay(apprentice.transform.position);
                Assert.AreSame(m, beaten);
                Assert.AreEqual("MOTHBALLED", m.Farewell);
                Assert.AreEqual("Winter is nigh.", m.FarewellLine);
                yield return new WaitForSeconds(4f);
                Assert.IsTrue(apprentice.Equipment.Met(LedgerEntry.FatherMoth), "written in the Ledger");
                Assert.IsFalse(GlasshouseDoors().Shut, "the doors open again");
                Assert.IsNull(BossFight.Current);
                Assert.AreEqual(0, DriftLeaf.Live, "his leaves gone");
            }
            finally { BossFight.Defeated -= onDefeat; }
        }

        // Beaten, his cage cracks and the Drowned Moon pours out of him, pooling on the floor beside him (not in a channel);
        // the sky's moon dims as it does. Full, it can be taken.
        [UnityTest]
        public IEnumerator TheGardener_Beaten_TheDrownedMoon_PoursOut_AndPoolsBesideHim()
        {
            var m = Gardener();
            yield return WakeHim(m);
            var moon = SettingMoon.Instance;
            Assert.IsNotNull(moon, "the Orchard's moon is one that can set");
            Assert.IsFalse(moon.Dimmed);
            float glowBefore = m.chest.intensity;
            m.Slay(apprentice.transform.position);
            yield return WaitUp(() => m.Pouring, 3f, "his cage cracking");
            yield return WaitUp(() => m.Moon != null, 2f, "the pool beginning");
            Assert.IsTrue(moon.Dimmed, "the sky's moon dimming");
            Assert.IsFalse(m.Moon.Available, "not to be taken while it's still filling");
            yield return WaitUp(() => m.Moon.Full && !m.Pouring, 6f, "the pool full, the stream run dry");
            Assert.IsTrue(m.Moon.Available);
            Assert.IsFalse(m.chest.enabled, "no moon left in his ribs");
            Vector3 pool = m.Moon.transform.position;
            Assert.AreEqual(m.floorY, pool.y, 0.01f, "on the floor");
            Assert.Less(Mathf.Abs(pool.x - m.middle.x), 7.5f, "not in a channel");
            float apart = new Vector2(pool.x - m.transform.position.x, pool.z - m.transform.position.z).magnitude;
            Assert.That(apart, Is.InRange(0.5f, 3.5f), "beside him");
            Assert.Greater(glowBefore, 0f);
        }

        // Taken: lifted out like a coin (the key-item ceremony), THE STROKE, set into the oar blade as a restless silver
        // sheen at the flash; on the Abilities page; and the Orchard's harvest moon begins at last to set.
        [UnityTest]
        public IEnumerator TheDrownedMoon_Taken_TheStroke_InTheBlade_AndTheMoonSets()
        {
            var m = Gardener();
            yield return WakeHim(m);
            var sun = SettingMoon.Instance.GetComponent<Light>();
            float pitch = sun.transform.eulerAngles.x;
            m.Slay(apprentice.transform.position);
            yield return WaitUp(() => m.Moon != null && m.Moon.Full, 8f, "the pool full");
            yield return WaitUp(() => !BossFall.Framing, 8f, "the moment of his fall over");
            float intensity = sun.intensity;
            string found = null, hint = null;
            apprentice.Found += (t, h) => { found = t; hint = h; };
            apprentice.Teleport(m.Moon.transform.position + new Vector3(0f, 0.05f, -1f));
            yield return null;
            Assert.IsTrue(m.Moon.Available);
            m.Moon.Interact(apprentice);
            Assert.AreEqual(Apprentice.State.Ceremony, apprentice.CurrentState, "lifted, held up");
            Assert.IsFalse(apprentice.HasStroke, "not yet: it goes in at the flash");
            Assert.IsFalse(m.Moon.Available);
            yield return WaitUp(() => apprentice.HasStroke, 2f, "it set into the blade");
            yield return null; // (the oar's look catches up)
            Assert.Greater(apprentice.GetComponent<OarLook>().Sheen, 1.2f, "flaring as it sets in");
            yield return WaitUp(() => found != null, 2f, "its banner");
            Assert.AreEqual("The Stroke", found);
            StringAssert.Contains("{heavy}", hint);
            yield return WaitUp(() => apprentice.CurrentState == Apprentice.State.Free, 4f, "the ceremony over");
            Assert.IsFalse(m.Moon.gameObject.activeSelf, "the pool gone with it");
            Assert.That(apprentice.GetComponent<OarLook>().Sheen, Is.InRange(0.1f, 1f), "a restless sheen, settled");
            Assert.IsTrue(Ability.Stroke.FoundBy(apprentice), "on the Abilities page");
            Assert.Contains(Ability.Stroke, Ability.All);
            Assert.Greater(SettingMoon.Instance.Setting, 0f, "the harvest moon setting");
            yield return WaitUp(() => SettingMoon.Instance.Setting >= 1f, 20f, "the moon set");
            Assert.Less(sun.intensity, intensity, "darker");
            Assert.Less(sun.transform.eulerAngles.x, pitch, "lower in the sky");
            Assert.Greater(sun.color.b - sun.color.r, 0.15f, "cooler");
        }

        // Fought again with the Stroke already had (the lab): nothing pours out of him.
        [UnityTest]
        public IEnumerator TheGardener_WithTheStrokeHad_NothingPours()
        {
            apprentice.GiveStroke();
            var m = Gardener();
            yield return WakeHim(m);
            m.Slay(apprentice.transform.position);
            yield return new WaitForSeconds(3f);
            Assert.IsNull(m.Moon);
            Assert.IsFalse(m.chest.enabled);
        }

        // ---- The Stroke against the world (the mill, shallows, things afloat and loose)

        // Holds the heavy attack (the Stroke drawn back and charged), then lets go.
        IEnumerator Stroke()
        {
            input.HeavyHeld = true;
            input.PressHeavy();
            yield return WaitUp(() => apprentice.StrokeCharged, 2f, "the Stroke charged");
            yield return null;
            input.HeavyHeld = false;
            yield return WaitUp(() => apprentice.LastWave != null, 1f, "the wave");
        }

        // Stands the Apprentice at `at`, facing `towards` (a direction).
        IEnumerator StandAt(Vector3 at, Vector3 towards)
        {
            apprentice.Teleport(at);
            apprentice.transform.rotation = Quaternion.LookRotation(towards);
            yield return new WaitForSeconds(0.4f);
        }

        // Let go in the mill-race, down it: the wave carries water (wider, further), and a surge runs the length of the
        // race and breaks on the wheel, which turns and winds the sluice gate up a stage; again, and it's open.
        [UnityTest]
        public IEnumerator TheMill_AStrokeDownTheRace_TurnsTheWheel_TwiceOpensTheGate()
        {
            apprentice.GiveStroke();
            var race = UnityEngine.Object.FindAnyObjectByType<MillRace>();
            var wheel = UnityEngine.Object.FindAnyObjectByType<WaterWheel>();
            var gate = UnityEngine.Object.FindAnyObjectByType<SluiceGate>();
            yield return StandAt(race.head.position + new Vector3(0.8f, -0.25f, 0f), Vector3.right);
            Assert.IsTrue(Shallows.In(apprentice.transform.position + Vector3.up * 0.1f), "wading in the race");
            yield return Stroke();
            var wave = apprentice.LastWave;
            Assert.IsTrue(wave.Wet, "the wave carries water");
            Assert.Greater(wave.Reach, apprentice.strokeReach * 1.2f, "and goes further");
            Assert.AreEqual(1, race.Surges, "a surge down the race");
            yield return WaitUp(() => wheel.Turns == 1, 3f, "the wheel taking it");
            Assert.Greater(wheel.Spin, 100f, "turning");
            yield return WaitUp(() => gate.Height >= gate.travel * 0.5f - 0.01f, 4f, "the gate up a stage");
            Assert.AreEqual(1, gate.Stage);
            Assert.IsFalse(gate.Open, "not yet open");
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(gate.travel * 0.5f, gate.Height, 0.01f, "held there (the ratchet)");
            yield return Stroke();
            yield return WaitUp(() => gate.Open, 6f, "open");
            yield return WaitUp(() => wheel.Spin == 0f, 15f, "the wheel still again");
            Assert.IsTrue(gate.Open, "open for good");
            Assert.Greater(wheel.Turned, 360f, "it went round");
        }

        // As a player does it: walk in through the gap in the race's wall, turn down the race, hold, let go.
        [UnityTest]
        public IEnumerator TheMill_WalkedIn_AndLetGoDownTheRace_TheWheelTurns()
        {
            apprentice.GiveStroke();
            var race = UnityEngine.Object.FindAnyObjectByType<MillRace>();
            var wheel = UnityEngine.Object.FindAnyObjectByType<WaterWheel>();
            Vector3 gap = race.head.position + new Vector3(0.85f, 0f, 0f); // (the gap's middle, in the race)
            yield return StandAt(new Vector3(gap.x, 0.55f, gap.z + 2.2f), Vector3.back);
            input.Move = new Vector2(0f, -1f); // (south, through the gap)
            yield return new WaitForSeconds(1.2f);
            Assert.IsTrue(Shallows.In(apprentice.transform.position + Vector3.up * 0.1f), "in the race (through the gap)");
            input.Move = new Vector2(1f, 0f); // (east, down the race)
            input.HeavyHeld = true;
            input.PressHeavy();
            yield return WaitUp(() => apprentice.StrokeCharged, 2.5f, "charged");
            input.Move = Vector2.zero;
            input.HeavyHeld = false;
            yield return WaitUp(() => apprentice.LastWave != null, 1f, "the wave");
            Assert.IsTrue(apprentice.LastWave.Wet, "let go in the water");
            Assert.AreEqual(1, race.Surges, "down the race");
            yield return WaitUp(() => wheel.Turns == 1, 3f, "the wheel turning");
        }

        // Without the Stroke: struck with the oar, the wheel answers (a thump, a creak, a short rock round): something can
        // be done here. It doesn't turn, or wind the gate.
        [UnityTest]
        public IEnumerator TheMill_StruckWithTheOar_TheWheelAnswers()
        {
            Assert.IsFalse(apprentice.HasStroke);
            var race = UnityEngine.Object.FindAnyObjectByType<MillRace>();
            var wheel = UnityEngine.Object.FindAnyObjectByType<WaterWheel>();
            Vector3 yard = race.mouth.position + new Vector3(-0.9f, -0.3f, 1.2f); // (on the yard, at its east edge, by the wheel)
            Vector3 toWheel = wheel.transform.position - yard;
            toWheel.y = 0f;
            yield return StandAt(yard, toWheel);
            input.PressLight();
            yield return WaitUp(() => wheel.Knocks == 1, 1f, "a light blow answered");
            Assert.Greater(wheel.Rocking, 20f, "it rocks");
            yield return new WaitForSeconds(1.2f);
            input.PressHeavy();
            yield return WaitUp(() => wheel.Knocks == 2, 1.5f, "a heavy blow answered");
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(0, wheel.Turns, "not turned");
            Assert.AreEqual(0, UnityEngine.Object.FindAnyObjectByType<SluiceGate>().Stage, "the gate not wound");
        }

        // Up the race: no surge. From the yard at the wheel: it rocks (a creak), but doesn't turn or wind the gate.
        [UnityTest]
        public IEnumerator TheMill_UpTheRace_OrFromTheYard_TheWheelOnlyRocks()
        {
            apprentice.GiveStroke();
            var race = UnityEngine.Object.FindAnyObjectByType<MillRace>();
            var wheel = UnityEngine.Object.FindAnyObjectByType<WaterWheel>();
            yield return StandAt(race.mouth.position + new Vector3(-1.5f, -0.25f, 0f), Vector3.left); // (up it)
            yield return Stroke();
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(0, race.Surges);
            Assert.AreEqual(0, wheel.Lurches, "(the wave went up the race, away from it)");
            Vector3 yard = race.mouth.position + new Vector3(-1.2f, -0.3f, 1.4f); // (on the yard, beside the race's end)
            Vector3 toWheel = wheel.transform.position - yard;
            toWheel.y = 0f;
            yield return StandAt(yard, toWheel);
            Assert.IsFalse(Shallows.In(apprentice.transform.position + Vector3.up * 0.1f));
            yield return Stroke();
            Assert.IsFalse(apprentice.LastWave.Wet, "on dry stone, a dry wave");
            yield return WaitUp(() => wheel.Lurches == 1, 1f, "the wheel rocked");
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(0, wheel.Turns, "but not turned");
            Assert.AreEqual(0, UnityEngine.Object.FindAnyObjectByType<SluiceGate>().Stage, "the gate not wound");
        }

        // From shallows the wave carries water and puts out what burns: a Soured alight, burning pitch.
        [UnityTest]
        public IEnumerator TheStroke_FromShallows_PutsOutFire()
        {
            apprentice.GiveStroke();
            var race = UnityEngine.Object.FindAnyObjectByType<MillRace>();
            Vector3 at = race.head.position + new Vector3(2.5f, -0.25f, 0f);
            var laden = (Laden)post.spawner.SpawnAt("Laden", at + new Vector3(-0.8f, -0.1f, 2.4f), Vector3.back);
            laden.passive = true;
            var pot = PitchPot.Throw(null, at + Vector3.up, at + new Vector3(1.6f, -0.1f, 2.6f));
            yield return WaitUp(() => pot.Aflame, 2f, "the pitch alight");
            Burning.Set(laden, 30f, 0.5f);
            Assert.IsTrue(laden.GetComponent<Burning>().Alight);
            yield return StandAt(at, Vector3.forward);
            yield return Stroke();
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(apprentice.LastWave == null || apprentice.LastWave.Wet);
            Assert.IsFalse(laden.GetComponent<Burning>().Alight, "the Laden put out");
            Assert.IsTrue(pot == null || !pot.Aflame, "the pitch put out");
        }

        // A crate left loose on the yard is shoved along it; a barrel afloat is sent drifting away.
        [UnityTest]
        public IEnumerator TheStroke_ShovesACrate_AndSendsABarrelDrifting()
        {
            apprentice.GiveStroke();
            var crates = UnityEngine.Object.FindObjectsByType<Shovable>(FindObjectsSortMode.None).Where(x => !x.Afloat).ToArray();
            Assert.Greater(crates.Length, 0, "crates loose on the yard");
            var crate = crates.OrderBy(c => -c.transform.position.z).First(); // (the northern one: open yard east of it)
            Vector3 was = crate.transform.position;
            yield return StandAt(was - Vector3.right * 2f, Vector3.right);
            yield return Stroke();
            yield return new WaitForSeconds(1.5f);
            Assert.Greater(crate.transform.position.x - was.x, 0.8f, "shoved along");
            Assert.AreEqual(was.y, crate.transform.position.y, 0.05f, "on the ground still");

            var barrel = UnityEngine.Object.FindObjectsByType<Shovable>(FindObjectsSortMode.None).Where(x => x.Afloat)
                .OrderBy(x => Vector3.Distance(x.transform.position, new Vector3(7.4f, 0f, -10.8f))).First();
            Vector3 from = barrel.transform.position;
            yield return StandAt(new Vector3(from.x, 0.55f, -7.5f), Vector3.back);
            yield return Stroke();
            yield return new WaitForSeconds(2f);
            Assert.IsTrue(barrel.Afloat, "afloat still");
            Assert.Greater(Vector3.Distance(new Vector3(from.x, 0f, from.z), new Vector3(barrel.transform.position.x, 0f, barrel.transform.position.z)), 1.5f, "drifting off");
        }

        // ---- The Stroke on the water (the tailrace)

        Boat TheBoat() => UnityEngine.Object.FindAnyObjectByType<Boat>();
        Current TheCurrent() => UnityEngine.Object.FindAnyObjectByType<Current>();

        // Into the boat at its dock, then put on the water at `at`, its bow along `bow`.
        IEnumerator AfloatAt(Vector3 at, Vector3 bow)
        {
            var boat = TheBoat();
            apprentice.Teleport(boat.MooredAt.ashore.position /* (where you step ashore beside it: its InteractPosition is the boat itself since 2026-11-26) */);
            yield return new WaitForSeconds(0.3f);
            input.PressInteract();
            yield return new WaitForSeconds(apprentice.hopTime + 0.1f);
            Assert.AreEqual(Apprentice.State.Rowing, apprentice.CurrentState, "in the boat");
            boat.PlaceAt(at, bow);
            yield return null;
        }

        // The Stroke from the boat: hold the heavy attack till it's charged, let go.
        IEnumerator RowStroke()
        {
            input.HeavyHeld = true;
            input.PressHeavy();
            yield return WaitUp(() => apprentice.StrokeCharged, 2f, "charged");
            input.HeavyHeld = false;
            yield return null;
        }

        // Walking off the jetty into the moored boat is getting in (nobody steps into the river by it).
        [UnityTest]
        public IEnumerator TheBoat_WalkedInto_YouTakeTheOars()
        {
            var boat = TheBoat();
            Vector3 jetty = boat.MooredAt.ashore.position /* (where you step ashore beside it: its InteractPosition is the boat itself since 2026-11-26) */; // (on the jetty, beside it)
            Vector3 toBoat = boat.transform.position - jetty;
            toBoat.y = 0f;
            yield return StandAt(jetty, toBoat);
            input.Move = new Vector2(toBoat.x, toBoat.z).normalized;
            yield return WaitUp(() => apprentice.CurrentState == Apprentice.State.Rowing, 2f, "in the boat");
            input.Move = Vector2.zero;
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(Apprentice.State.Rowing, apprentice.CurrentState, "rowing, not sinking");
            Assert.IsTrue(boat.Rowing);
        }

        // A dock's bell: the boat tied up elsewhere, ring it, and the boat comes in to this dock.
        [UnityTest]
        public IEnumerator TheBoat_RingTheBell_ItComes()
        {
            var boat = TheBoat();
            var far = boat.docks.First(d => d != boat.home);
            yield return AfloatAt(far.mooring.position, far.mooring.forward);
            yield return WaitUp(() => boat.DockInReach == far, 2f, "the landing in reach");
            input.PressInteract();
            yield return WaitUp(() => apprentice.CurrentState == Apprentice.State.Free, 2f, "ashore at the landing");
            Assert.AreEqual(far, boat.MooredAt);
            var bell = UnityEngine.Object.FindObjectsByType<DockBell>(FindObjectsSortMode.None).First(b => b.dock == boat.home);
            yield return StandAt(bell.transform.position + Vector3.forward * 0.8f, Vector3.back);
            yield return null;
            Assert.AreEqual(bell, apprentice.Nearby, "the bell: Ring for the boat");
            input.PressInteract();
            yield return WaitUp(() => boat.MooredAt == boat.home, 1f, "it comes");
            yield return new WaitForSeconds(2.5f);
            Assert.Less(Vector3.Distance(boat.transform.position, boat.home.mooring.position), 0.1f, "tied up at the jetty");
            Assert.IsFalse(bell.Available, "here already: nothing to ring for");
        }

        // The mill store's Obol cache can't be taken through its wall (only through the doorway, once it's open).
        [UnityTest]
        public IEnumerator TheMill_TheStoresCache_NotThroughTheWall()
        {
            var cache = UnityEngine.Object.FindObjectsByType<ObolCache>(FindObjectsSortMode.None).First(c => c.name.Contains("mill store"));
            yield return StandAt(cache.transform.position + Vector3.forward * 1.35f, Vector3.back); // (outside the store's north wall, in reach)
            Assert.Less((apprentice.transform.position - cache.transform.position).Flat().magnitude, cache.interactRadius, "(in reach)");
            yield return new WaitForSeconds(0.3f);
            Assert.AreNotEqual(cache, apprentice.Nearby as ObolCache, "not through the wall");
            yield return StandAt(cache.transform.position + Vector3.back * 1.2f, Vector3.forward); // (inside the store)
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(cache, apprentice.Nearby as ObolCache, "inside, it's there to take");
        }

        // Rowing alone, the current is too strong: it takes the boat back however hard it's rowed.
        [UnityTest]
        public IEnumerator TheTailrace_RowedAlone_TheCurrentTakesYouBack()
        {
            var current = TheCurrent();
            Vector3 start = current.transform.position + current.transform.forward * 3f; // (in it, near the mouth)
            yield return AfloatAt(start, -current.transform.forward);
            input.Move = new Vector2(0f, -1f); // (rowing up it: south)
            yield return new WaitForSeconds(6f);
            input.Move = Vector2.zero;
            float gained = Vector3.Dot(start - TheBoat().transform.position, current.transform.forward);
            Assert.Less(gained, 0f, "lost ground, rowing as hard as it can");
        }

        // With the Stroke, a surge at a time: the boat climbs the current to the landing.
        [UnityTest]
        public IEnumerator TheTailrace_TheStroke_ClimbsItASurgeAtATime()
        {
            apprentice.GiveStroke();
            var current = TheCurrent();
            var boat = TheBoat();
            Vector3 start = current.transform.position + current.transform.forward * 3f;
            yield return AfloatAt(start, -current.transform.forward);
            input.Move = new Vector2(0f, -1f);
            float top = Vector3.Dot(current.transform.position - current.transform.forward * (current.size.y * 0.5f + 0.5f), current.transform.forward);
            int strokes = 0;
            for (; strokes < 10 && Vector3.Dot(boat.transform.position, current.transform.forward) > top; strokes++)
            {
                yield return RowStroke();
                Assert.Greater(boat.SurgeSpeed, 5f, "the surge");
                Assert.IsTrue(apprentice.LastWave.Wet, "and a wave, carrying water");
                Assert.Less(Vector3.Dot(apprentice.LastWave.Forward, boat.Bow), -0.9f, "astern: the water driven back, the boat on");
                yield return new WaitForSeconds(1.2f);
            }
            input.Move = Vector2.zero;
            Assert.LessOrEqual(Vector3.Dot(boat.transform.position, current.transform.forward), top, "up it, into the pool by the landing");
            Assert.Greater(strokes, 1, "a surge at a time");
            yield return WaitUp(() => boat.DockInReach != null && boat.DockInReach != boat.home, 4f, "the landing in reach");
        }

        // From the boat, the wave knocks a risen Drowned under: its spit broken off, held down a while.
        [UnityTest]
        public IEnumerator TheStroke_FromTheBoat_KnocksADrownedUnder()
        {
            apprentice.GiveStroke();
            apprentice.postHitInvulnerability = 1000f;
            var drowned = UnityEngine.Object.FindObjectsByType<Drowned>(FindObjectsSortMode.None)
                .OrderBy(d => Vector3.Distance(d.transform.position, TheCurrent().transform.position)).First();
            Vector3 at = drowned.transform.position + new Vector3(-3.4f, 0f, 0.2f);
            yield return AfloatAt(at, Vector3.left); // (its stern to it: the wave goes out astern)
            int spat = 0;
            Action<Drowned, Spit> onSpat = (d, _) => { if (d == drowned) spat++; };
            Drowned.Spat += onSpat;
            try
            {
                // Drawn and charged, waiting for it to rise; let go as it does.
                input.HeavyHeld = true;
                input.PressHeavy();
                yield return WaitUp(() => apprentice.StrokeCharged, 2f, "charged");
                yield return WaitUp(() => !drowned.Submerged && drowned.CurrentState == Soured.State.Telegraph, 8f, "the Drowned risen to spit");
                int before = spat;
                input.HeavyHeld = false;
                yield return WaitUp(() => drowned.KnockedUnder, 1f, "knocked under");
                yield return WaitUp(() => drowned.Submerged, 1.5f, "under");
                yield return new WaitForSeconds(drowned.heldUnder - 0.6f);
                Assert.IsTrue(drowned.Submerged, "held under");
                Assert.AreEqual(before, spat, "its spit broken off");
                Assert.IsTrue(drowned.IsAlive, "not drowned for good: it rises again");
            }
            finally { Drowned.Spat -= onSpat; }
        }

        // The current carries what floats: a barrel set in it is taken down to the mouth and out.
        [UnityTest]
        public IEnumerator TheTailrace_CarriesWhatFloats()
        {
            var current = TheCurrent();
            var barrel = UnityEngine.Object.FindObjectsByType<Shovable>(FindObjectsSortMode.None).First(x => x.Afloat);
            Vector3 from = current.transform.position - current.transform.forward * 2f;
            barrel.transform.position = new Vector3(from.x, 0f, from.z);
            yield return new WaitForSeconds(3f);
            float carried = Vector3.Dot(barrel.transform.position - from, current.transform.forward);
            Assert.Greater(carried, 5f, "down it");
            Assert.IsTrue(barrel.Afloat);
        }

        // ---- The Watchman (Abner Wick, Who Merits Flame)

        Watchman Watchman() => UnityEngine.Object.FindAnyObjectByType<Watchman>();

        // Stands the Apprentice `distance` from `figure`, out towards the middle of the field, facing it (or away).
        void StandBy(Component figure, float distance, bool facing)
        {
            Vector3 at = figure.transform.position, centre = new Vector3(-2f, at.y, 26f); // (the field's middle)
            Vector3 out_ = centre - at;
            out_.y = 0f;
            out_ = out_.sqrMagnitude < 0.5f ? Vector3.back : out_.normalized;
            apprentice.Teleport(at + out_ * distance + Vector3.up * 0.05f);
            apprentice.transform.rotation = Quaternion.LookRotation(facing ? -out_ : out_);
        }

        // Stands the Apprentice `distance` from him, facing him, with nothing between (no scarecrow in the line of fire).
        void StandClear(Watchman w, float distance)
        {
            Vector3 at = w.transform.position;
            for (int k = 0; k < 24; k++)
            {
                var dir = Quaternion.Euler(0f, k * 15f, 0f) * Vector3.back;
                Vector3 p = at + dir * distance;
                if (p.x < -12.5f || p.x > 8.5f || p.z < 19f || p.z > 33f)
                    continue;
                bool clear = w.field.All(s => !s.IsAlive || DistanceToSegment(s.transform.position, at, p) > 1.3f);
                if (!clear)
                    continue;
                apprentice.Teleport(p + Vector3.up * 0.05f);
                apprentice.transform.rotation = Quaternion.LookRotation(-dir);
                return;
            }
            Assert.Fail("nowhere clear to stand");
        }

        static float DistanceToSegment(Vector3 point, Vector3 a, Vector3 b)
        {
            point.y = a.y = b.y = 0f;
            Vector3 ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(point - a, ab) / ab.sqrMagnitude);
            return Vector3.Distance(a + ab * t, point);
        }

        // Found: struck once (no harm), he tears free.
        IEnumerator Reveal(Watchman w)
        {
            StandBy(w, 1.6f, true);
            yield return null;
            input.PressLight();
            yield return WaitFor(() => !w.Hidden, 1f, "him found");
            yield return new WaitForSeconds(1.4f); // (tearing free)
        }

        // Scorched (as by his own fire turned back) and lost again among them: found again.
        IEnumerator ScorchAndFind(Watchman w)
        {
            int round = w.Round;
            w.Scorch(apprentice.transform.position);
            if (round == 1)
            {
                yield return WaitFor(() => w.Hidden, 4f, "him hiding again");
                yield return new WaitForSeconds(3.8f); // (the lanterns back)
                yield return Reveal(w);
            }
            else
                yield return new WaitForSeconds(1.5f);
        }

        // The Unreaped Rows: in through the gateway from the orchard; found, he shuts it behind you (the gates swing to,
        // and hold; and the far gateway's, on to the Glasshouse), and his own music plays; beaten, they open again.
        [UnityTest]
        public IEnumerator TheField_FoundHeShutsTheGate_BeatenItOpens()
        {
            var w = Watchman();
            var gate = UnityEngine.Object.FindObjectsByType<ArenaGate>(FindObjectsSortMode.None).First(g => g.name == "Field Gate");
            var far = UnityEngine.Object.FindObjectsByType<ArenaGate>(FindObjectsSortMode.None).First(g => g.name == "Field Gate (far)");
            Assert.IsFalse(gate.Shut || far.Shut);
            Assert.AreEqual(2, w.Music.Length, "his music, both halves");
            Assert.IsTrue(w.Music.All(m => m != null));
            // In from the orchard's top terrace, through the gateway, while it's open.
            Vector3 way = gate.transform.position;
            apprentice.Teleport(new Vector3(way.x, 3.35f, way.z - 2f));
            yield return Walk(Vector2.up, 1.6f);
            Assert.Greater(apprentice.transform.position.z, way.z + 0.8f, $"through the gateway ({apprentice.transform.position})");
            yield return Reveal(w);
            Assert.IsTrue(gate.Shut, "shut behind you");
            Assert.IsTrue(far.Shut, "and the far one");
            Assert.AreEqual(1f, gate.Closed, 0.01f, "swung to");
            // Try to leave: the way's held.
            apprentice.Teleport(new Vector3(way.x, 3.35f, way.z + 1.5f));
            yield return Walk(Vector2.down, 1.6f);
            Assert.Greater(apprentice.transform.position.z, way.z, $"held in ({apprentice.transform.position})");
            int fallen = BossFall.Fallen;
            w.Slay(apprentice.transform.position);
            Assert.AreEqual(fallen + 1, BossFall.Fallen, "his fall made a moment of");
            yield return new WaitForSeconds(2f);
            Assert.IsFalse(gate.Shut || far.Shut, "beaten: open again");
            Assert.AreEqual(0f, gate.Closed, 0.01f);
        }

        // Six scarecrows in the field, all alike: one of them is him, still hidden, his lantern dark; no fight yet.
        [UnityTest]
        public IEnumerator TheWatchman_StandsAmongTheScarecrows_Hidden()
        {
            var w = Watchman();
            Assert.IsNotNull(w);
            Assert.AreEqual(5, w.field.Length);
            Assert.IsTrue(w.Hidden);
            Assert.AreEqual(0, w.Round);
            Assert.IsFalse(w.lantern.enabled, "his lantern dark");
            Assert.IsNull(BossFight.Current);
            foreach (var s in w.field)
            {
                Assert.AreEqual(w.transform.position.y, s.transform.position.y, 0.1f, "in the field with him");
                Assert.AreEqual(w.transform.eulerAngles.y, s.transform.eulerAngles.y, 1f, "facing the same way");
                Assert.Greater(Vector3.Distance(w.transform.position, s.transform.position), 2.5f);
            }
            yield return null;
        }

        // Only one of them turns on its stake to watch you: him.
        [UnityTest]
        public IEnumerator TheWatchman_Hidden_OnlyHeTurnsToWatchYou()
        {
            var w = Watchman();
            var yaws = w.field.Select(s => s.transform.eulerAngles.y).ToArray();
            StandBy(w, 5f, false);
            var a = apprentice.transform.position;
            yield return new WaitForSeconds(4f);
            Vector3 toYou = a - w.transform.position;
            toYou.y = 0f;
            Assert.Less(Vector3.Angle(w.transform.forward, toYou), 10f, "he's watching you");
            for (int i = 0; i < yaws.Length; i++)
                Assert.AreEqual(yaws[i], w.field[i].transform.eulerAngles.y, 0.5f, "the rest stare on as they were");
            Assert.IsTrue(w.Hidden);
        }

        // Strike the wrong one: it catches and goes up in flames, burning you. He stays hidden.
        [UnityTest]
        public IEnumerator AScarecrowStruck_GoesUpInFlames_AndBurnsYou()
        {
            var w = Watchman();
            var s = w.field[0];
            StandBy(s, 1.6f, true);
            yield return null;
            float health = apprentice.Health;
            input.PressLight();
            yield return WaitFor(() => !s.IsAlive, 1f, "it struck");
            yield return WaitFor(() => apprentice.Health < health, 1.5f, "its flames");
            Assert.AreEqual(health - s.burstDamage, apprentice.Health, 0.5f);
            Assert.IsTrue(apprentice.Alight, "and you're alight");
            Assert.IsTrue(w.Hidden, "he's still one of them");
            Assert.IsNull(BossFight.Current);
        }

        // Strike the right one: no harm done, but he's found: he tears free, his lantern lights, the fight is on.
        [UnityTest]
        public IEnumerator TheWatchmanStruck_TearsFree_TheFightBegins()
        {
            var w = Watchman();
            StandBy(w, 1.6f, true);
            yield return null;
            input.PressLight();
            yield return WaitFor(() => !w.Hidden, 1f, "him found");
            Assert.AreEqual(w.maxHealth, w.Health, "the blow that found him did no harm");
            Assert.AreEqual(1, w.Round);
            yield return null;
            yield return null;
            Assert.AreSame(w, BossFight.Current, "his fight");
            Assert.IsTrue(w.lantern.enabled, "his lantern lit");
            yield return new WaitForSeconds(1.4f);
            StandBy(w, 6f, false); // (back turned: he comes)
            yield return new WaitForSeconds(1.2f);
            Assert.Greater(Vector3.Distance(w.transform.position, w.pole.position), 0.3f, "torn free: the stake left standing");
        }

        // He's straw: the oar goes through him. Fire burns him (a little).
        [UnityTest]
        public IEnumerator TheWatchman_TheOarGoesThrough_FireBurns()
        {
            var w = Watchman();
            yield return Reveal(w);
            w.TakeHit(new Hit { Damage = 80f, Heavy = true, From = apprentice.transform.position });
            Assert.AreEqual(w.maxHealth, w.Health, "straw");
            w.TakeBurn(10f, apprentice.transform.position);
            Assert.Less(w.Health, w.maxHealth, "fire");
            Assert.Greater(w.Health, w.maxHealth - 30f, "a little");
        }

        // Faced, he stands still and breathes fire at you; turned back with a perfect block, it scorches a third of
        // him away.
        [UnityTest]
        public IEnumerator TheWatchman_Watched_BreathesFire_TurnedBack_ItScorchesHim()
        {
            var w = Watchman();
            yield return Reveal(w);
            Fireball ball = null;
            Action<Watchman, Fireball> onBreath = (_, f) => ball = f;
            global::MyGame.Watchman.Breathed += onBreath;
            try
            {
                StandClear(w, 7f);
                Vector3 at = w.transform.position;
                yield return WaitFor(() => ball != null, 6f, "his fire");
                Assert.Less(Vector3.Distance(at, w.transform.position), 0.2f, "watched: not a step");
                yield return WaitFor(() => ball == null || Vector3.Distance(ball.transform.position, apprentice.transform.position + Vector3.up * 0.7f) < 1.6f, 3f, "it close");
                input.BlockHeld = true;
                yield return WaitFor(() => ball == null || ball.Deflected, 1f, "it turned back");
                input.BlockHeld = false;
                yield return WaitFor(() => w.Health < w.maxHealth, 2f, "it striking him");
                Assert.AreEqual(w.maxHealth * 2f / 3f, w.Health, 1f, "a third of him gone");
            }
            finally { global::MyGame.Watchman.Breathed -= onBreath; }
        }

        // By the well, before the field's gate: Sodden Sacks to pick up.
        [UnityTest]
        public IEnumerator BytheWell_SoddenSacks()
        {
            var sack = UnityEngine.Object.FindObjectsByType<ProvisionFind>(FindObjectsSortMode.None).FirstOrDefault(f => f.provision == "sodden_sack");
            Assert.IsNotNull(sack, "a Sodden Sack lying by the well");
            apprentice.Teleport(sack.transform.position + Vector3.back * 0.8f);
            yield return new WaitForSeconds(0.3f);
            input.PressInteract();
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(2, apprentice.Equipment.Carried(Provision.SoddenSack), "picked up: two");
        }

        // ---- The Gleaners

        Gleaner MiddleGleaner => UnityEngine.Object.FindObjectsByType<Gleaner>(FindObjectsSortMode.None)
            .Where(g => g.transform.position.y < 2.5f).OrderBy(g => g.transform.position.x).First(); // (the middle terrace's west one)

        // The rows' own Soured (the Gleaners, the Moths) sleep at the start; the Tester's Post wakes them, and sends them
        // back to sleep.
        [UnityTest]
        public IEnumerator TheRowsOwn_AsleepAtTheStart_WokenAtThePost()
        {
            post.SetResidents(false);
            yield return null;
            Assert.AreEqual(0, UnityEngine.Object.FindObjectsByType<Gleaner>(FindObjectsSortMode.None).Length, "asleep: gone");
            Assert.AreEqual(0, UnityEngine.Object.FindObjectsByType<MothFlock>(FindObjectsSortMode.None).Length);
            Assert.IsNotNull(TheThresher, "the Thresher stays");
            apprentice.Teleport(post.InteractPosition + Vector3.forward * 1f);
            yield return new WaitForSeconds(0.3f);
            input.PressInteract();
            yield return null;
            var menu = (TesterMenu)apprentice.OpenMenu;
            menu.Do("The rows' own");
            yield return null;
            Assert.IsTrue(post.ResidentsAwake);
            Assert.AreEqual(4, UnityEngine.Object.FindObjectsByType<Gleaner>(FindObjectsSortMode.None).Length, "awake: back");
            Assert.AreEqual(2, UnityEngine.Object.FindObjectsByType<MothFlock>(FindObjectsSortMode.None).Length);
        }

        // Four in the Orchard: two in the middle rows, two before the field's gate.
        [UnityTest]
        public IEnumerator Gleaners_InTheRows()
        {
            var all = UnityEngine.Object.FindObjectsByType<Gleaner>(FindObjectsSortMode.None);
            Assert.AreEqual(4, all.Length);
            Assert.AreEqual(2, all.Count(g => g.transform.position.y < 2.5f), "two on the middle terrace");
            yield return null;
        }

        // It keeps its distance: close in, and it skips away from the oar.
        [UnityTest]
        public IEnumerator Gleaner_SkipsAwayFromTheOar()
        {
            var g = MiddleGleaner;
            Vector3 at = g.transform.position;
            apprentice.Teleport(at + Vector3.right * 5f);
            apprentice.transform.rotation = Quaternion.LookRotation(Vector3.left);
            yield return WaitFor(() => g.CurrentState != Soured.State.Idle, 3f, "it noticing you");
            int hops = 0;
            Action<Gleaner> onHop = x => { if (x == g) hops++; };
            Gleaner.Hopped += onHop;
            try
            {
                // (not while it's winding up or throwing: it's committed then; wait till it's free to move)
                for (float t = 0f; t < 3f && g.CurrentState != Soured.State.Chase; t += Time.deltaTime)
                    yield return null;
                apprentice.Teleport(g.transform.position + (apprentice.transform.position - g.transform.position).Flat().normalized * 2.2f);
                apprentice.transform.rotation = Quaternion.LookRotation((g.transform.position - apprentice.transform.position).Flat());
                input.PressLight();
                yield return WaitFor(() => hops > 0, 1f, "it skipping away");
                yield return new WaitForSeconds(0.5f);
                Assert.Greater(Vector3.Distance(g.transform.position.Flat(), apprentice.transform.position.Flat()), 3.5f, "out of the oar's reach");
                Assert.AreEqual(g.maxHealth, g.Health, "and unhurt");
            }
            finally { Gleaner.Hopped -= onHop; }
        }

        // Its fire, turned back with a perfect block: it goes up at once.
        [UnityTest]
        public IEnumerator Gleaner_ItsFireTurnedBack_BurnsItUp()
        {
            var g = MiddleGleaner;
            Fireball ball = null;
            Action<Gleaner, Fireball> onFling = (x, f) => { if (x == g && ball == null) ball = f; };
            Gleaner.Flung += onFling;
            try
            {
                apprentice.Teleport(g.transform.position + Vector3.right * 8f);
                apprentice.transform.rotation = Quaternion.LookRotation(Vector3.left);
                yield return WaitFor(() => ball != null, 8f, "its fire");
                yield return Parry(ball, g);
                yield return WaitFor(() => !g.IsAlive, 3f, "it burning up");
                Assert.IsTrue(apprentice.Equipment.Met(LedgerEntry.Gleaners), "written in the Ledger");
            }
            finally { Gleaner.Flung -= onFling; }
        }

        // ---- The Thresher

        Thresher TheThresher => UnityEngine.Object.FindAnyObjectByType<Thresher>();

        // It charges only with a clear run at you. Standing before a tree, step aside once it's committed: it runs on
        // into the tree and stalls; then backs off it.
        [UnityTest]
        public IEnumerator Thresher_Sidestepped_RunsIntoATree_Stalls_BacksOff()
        {
            var t = TheThresher;
            Assert.IsNotNull(t, "a Thresher on the bottom terrace");
            int crashes = 0;
            Action<Thresher> onCrash = x => { if (x == t) crashes++; };
            global::MyGame.Thresher.Crashed += onCrash;
            try
            {
                Vector3 tree = new Vector3(5f, t.transform.position.y, -2.2f);
                Vector3 line = (tree - t.transform.position).Flat().normalized;
                apprentice.Teleport(tree - line * 1.6f + Vector3.up * 0.05f);
                yield return WaitFor(() => t.Charging, 8f, "it charging");
                apprentice.Teleport(apprentice.transform.position + Vector3.Cross(Vector3.up, line) * 3.5f); // (a sidestep)
                yield return WaitFor(() => crashes > 0, 4f, "it running on into the tree");
                Assert.IsTrue(t.Stalled, "stalled");
                Assert.Less(Vector3.Distance(t.transform.position.Flat(), tree.Flat()), 2.2f, "at the tree");
                float near = Vector3.Distance(t.transform.position.Flat(), tree.Flat());
                yield return WaitFor(() => !t.Stalled, 5f, "it coming round");
                yield return new WaitForSeconds(0.6f);
                Assert.Greater(Vector3.Distance(t.transform.position.Flat(), tree.Flat()), near + 0.5f, "backed off it");
            }
            finally { global::MyGame.Thresher.Crashed -= onCrash; }
        }

        // With something solid between, it won't charge into it: it drives round, slowly, for a clear run.
        [UnityTest]
        public IEnumerator Thresher_Blocked_GoesRound_NeverChargesIntoIt()
        {
            var t = TheThresher;
            int crashes = 0;
            Action<Thresher> onCrash = x => { if (x == t) crashes++; };
            global::MyGame.Thresher.Crashed += onCrash;
            try
            {
                Vector3 tree = new Vector3(5f, t.transform.position.y, -2.2f);
                Vector3 line = (tree - t.transform.position).Flat().normalized;
                apprentice.Teleport(tree + line * 2.5f + Vector3.up * 0.05f); // (the tree between)
                Vector3 start = t.transform.position;
                yield return WaitFor(() => t.CurrentState != Soured.State.Idle, 3f, "it noticing you");
                yield return new WaitForSeconds(4f);
                Assert.AreEqual(0, crashes, "it never ran into the tree");
                Assert.Greater(Vector3.Distance(t.transform.position.Flat(), start.Flat()), 1f, "it moved, finding its way round");
            }
            finally { global::MyGame.Thresher.Crashed -= onCrash; }
        }

        // From the front the oar glances off its iron; from behind it reaches the driver; stalled, from anywhere.
        // Fire only stokes it. The Hook wrenches its chain off: stalled.
        [UnityTest]
        public IEnumerator Thresher_FrontGlancesOff_FireStokes_TheHookStallsIt()
        {
            var t = TheThresher;
            t.passive = true;
            yield return null;
            Vector3 front = t.transform.position + t.transform.forward * 2f, back = t.transform.position - t.transform.forward * 2f;
            Assert.AreEqual(HitResult.Blocked, t.TakeHit(new Hit { Damage = 20f, From = front }), "glancing off the front");
            Assert.AreEqual(t.maxHealth, t.Health);
            Assert.AreEqual(HitResult.Landed, t.TakeHit(new Hit { Damage = 20f, From = back }), "the driver, from behind");
            Assert.AreEqual(t.maxHealth - 20f, t.Health, 0.01f);
            float health = t.Health;
            t.TakeBurn(30f, front);
            Assert.AreEqual(health, t.Health, 0.01f, "iron doesn't burn");
            Assert.IsTrue(t.Stoked, "it only stokes its boiler");
            Assert.AreEqual(HookResult.Ripped, t.OnHooked(apprentice), "the chain wrenched off");
            yield return null;
            Assert.IsTrue(t.Stalled);
            Assert.AreEqual(HitResult.Landed, t.TakeHit(new Hit { Damage = 20f, From = front }), "stalled: from the front too");
        }

        // At its back, close: steam blown all round it.
        [UnityTest]
        public IEnumerator Thresher_AtItsBack_SteamBursts()
        {
            var t = TheThresher;
            apprentice.Teleport(t.transform.position - t.transform.forward * 2.2f + Vector3.up * 0.05f);
            t.Alert();
            float health = apprentice.Health;
            yield return WaitFor(() => apprentice.Health < health, 4f, "the steam");
            Assert.AreEqual(health - t.ventDamage, apprentice.Health, 0.5f);
        }

        // His fire taken full (not blocked): you're alight.
        [UnityTest]
        public IEnumerator TheWatchman_HisFireTaken_SetsYouAlight()
        {
            var w = Watchman();
            yield return Reveal(w);
            Fireball ball = null;
            Defence outcome = Defence.Dodged;
            Action<Watchman, Fireball> onBreath = (_, f) => { if (ball == null) { ball = f; f.Done = (b, d) => outcome = d; } };
            global::MyGame.Watchman.Breathed += onBreath;
            try
            {
                StandClear(w, 7f);
                yield return WaitFor(() => ball != null, 6f, "his fire");
                yield return WaitFor(() => ball == null, 3f, "it reaching you");
                Assert.AreEqual(Defence.Taken, outcome);
                Assert.IsTrue(apprentice.Alight, "alight");
            }
            finally { global::MyGame.Watchman.Breathed -= onBreath; }
        }

        // Behind you, he comes, and sweeps his reaping hook.
        [UnityTest]
        public IEnumerator TheWatchman_Unwatched_SweepsHisHook()
        {
            var w = Watchman();
            yield return Reveal(w);
            StandBy(w, 2f, false);
            float health = apprentice.Health;
            yield return WaitFor(() => apprentice.Health < health, 4f, "the hook");
            Assert.AreEqual(health - w.primary.damage, apprentice.Health, 0.5f);
        }

        // Scorched once, he flings himself back among them: in the dark they all move, then they all watch you; he's
        // the one smouldering. Found again: round 2, his fire a fan of three (or held back).
        [UnityTest]
        public IEnumerator TheWatchman_ScorchedOnce_HidesAgain_TheyAllWatch()
        {
            var w = Watchman();
            yield return Reveal(w);
            var places = new[] { w.transform.position }.Concat(w.field.Select(s => s.transform.position)).ToArray();
            int lost = 0;
            Action<Watchman> onLost = _ => lost++;
            global::MyGame.Watchman.Lost += onLost;
            try
            {
                w.Scorch(apprentice.transform.position);
                yield return WaitFor(() => lost > 0, 4f, "him lost among them");
                Assert.IsTrue(w.Hidden);
                Assert.AreEqual(2, w.Round);
                Assert.AreSame(w, BossFight.Current, "the fight goes on (the gate stays shut)");
                Assert.IsTrue(w.field.All(s => s.Follows), "they all watch you now");
                Assert.IsTrue(places.Any(p => Vector3.Distance(new Vector3(p.x, 0f, p.z), new Vector3(w.transform.position.x, 0f, w.transform.position.z)) < 0.2f), "in one of their places");
                Assert.Less(apprentice.GetComponent<BowLantern>().Dimmed, 0.5f, "even your lantern burns low");
                yield return new WaitForSeconds(3.8f);
                Assert.AreEqual(1f, apprentice.GetComponent<BowLantern>().Dimmed, 0.01f, "the light back");
                Assert.Greater(Effects.Instance.LiveSmoke, 0, "a thread of smoke off him");
                Assert.IsFalse(w.GetComponentsInChildren<Light>().Any(l => l.enabled), "and no glow: nothing lit gives him away");
                yield return Reveal(w);
                Assert.AreEqual(2, w.Round);
                int balls = 0;
                Action<Watchman, Fireball> onBreath = (_, f) => balls++;
                global::MyGame.Watchman.Breathed += onBreath;
                try
                {
                    StandClear(w, 7f);
                    yield return WaitFor(() => balls > 0, 6f, "his fire");
                    yield return new WaitForSeconds(0.1f);
                    Assert.IsTrue(balls == 1 || balls == 3, $"a fan of three, or one held back ({balls})");
                }
                finally { global::MyGame.Watchman.Breathed -= onBreath; }
            }
            finally { global::MyGame.Watchman.Lost -= onLost; }
        }

        // A perfect block on `ball`, raised just before it arrives, facing him all the while.
        IEnumerator Parry(Fireball ball, Component w)
        {
            bool done = false;
            var outcome = Defence.Dodged;
            var previous = ball.Done;
            ball.Done = (f, d) => { done = true; outcome = d; previous?.Invoke(f, d); };
            while (!done && ball != null && Vector3.Distance(ball.transform.position, apprentice.transform.position + Vector3.up * 0.7f) > 1.5f)
            {
                Vector3 to = w.transform.position - apprentice.transform.position;
                to.y = 0f;
                apprentice.transform.rotation = Quaternion.LookRotation(to);
                yield return null;
            }
            input.BlockHeld = true;
            for (float t = 0f; t < 1f && !done; t += Time.deltaTime)
                yield return null;
            input.BlockHeld = false;
            Assert.IsTrue(done, "it reached you");
            Assert.AreEqual(Defence.Parried, outcome, "perfect-blocked (not over your head, nor past you)");
        }

        // Scorched twice: he tears free for good, alight, never still (watched or not). His fire comes three small
        // balls at a time: knock all three aside (they glance off, never back at him) and he draws his last great
        // breath; turned back, it ends him.
        [UnityTest]
        public IEnumerator TheWatchman_Round3_KnockThreeAside_ThenTurnBackHisLast()
        {
            var w = Watchman();
            yield return Reveal(w);
            yield return ScorchAndFind(w);
            yield return ScorchAndFind(w);
            Assert.AreEqual(3, w.Round);
            Assert.IsTrue(w.Thrashing);
            StandClear(w, 8f);
            var balls = new System.Collections.Generic.List<Fireball>();
            Action<Watchman, Fireball> onBreath = (_, f) => balls.Add(f);
            global::MyGame.Watchman.Breathed += onBreath;
            IBoss beaten = null;
            Action<IBoss> onDefeat = b => beaten = b;
            BossFight.Defeated += onDefeat;
            try
            {
                Vector3 at = w.transform.position;
                yield return new WaitForSeconds(1.0f);
                Assert.Greater(Vector3.Distance(at, w.transform.position), 0.8f, "coming, though you face him");
                StandClear(w, 9f);
                float health = w.Health;
                for (int i = 0; i < 3; i++)
                {
                    yield return WaitFor(() => balls.Count > i, 6f, $"small fire {i + 1}");
                    Assert.IsTrue(balls[i].glances, "a small one: knocked aside");
                    yield return Parry(balls[i], w); // (each one: parried, not missed)
                    Assert.AreEqual(1f - (i + 1) / 3f, w.Breath, 0.01f, "his breath, spent a step");
                    if (i < 2)
                        Assert.IsTrue(w.lantern.enabled);
                }
                yield return null;
                Assert.IsFalse(w.lantern.enabled, "three: his lantern out, a beat");
                yield return new WaitForSeconds(0.5f);
                Assert.AreEqual(health, w.Health, 0.01f, "they glance off: none back at him");
                Assert.AreEqual(3, w.Knocked);
                if (Vector3.Distance(w.transform.position, apprentice.transform.position) < 5f)
                    StandClear(w, 8f);
                yield return WaitFor(() => balls.Count > 3, 6f, "his last great breath");
                var last = balls[3];
                Assert.IsFalse(last.glances, "the great one: to turn back");
                yield return Parry(last, w);
                yield return WaitFor(() => beaten != null, 3f, "it ending him");
                Assert.AreSame(w, beaten, "his farewell");
                Assert.AreEqual("FLAME MERITED", w.Farewell);
                Assert.AreEqual("Abner Wick", w.Title);
                Assert.IsFalse(w.lantern.enabled);
            }
            finally
            {
                global::MyGame.Watchman.Breathed -= onBreath;
                BossFight.Defeated -= onDefeat;
            }
        }

        // Miss one of the three (it hits you) and there's no great breath: the next is three small ones again.
        [UnityTest]
        public IEnumerator TheWatchman_Round3_MissOne_NoLastBreath()
        {
            var w = Watchman();
            yield return Reveal(w);
            yield return ScorchAndFind(w);
            yield return ScorchAndFind(w);
            var balls = new System.Collections.Generic.List<Fireball>();
            Action<Watchman, Fireball> onBreath = (_, f) => balls.Add(f);
            global::MyGame.Watchman.Breathed += onBreath;
            try
            {
                StandClear(w, 9f);
                for (int i = 0; i < 3; i++)
                {
                    yield return WaitFor(() => balls.Count > i, 6f, $"small fire {i + 1}");
                    if (i < 2)
                        yield return Parry(balls[i], w);
                }
                Assert.AreEqual(1f / 3f, w.Breath, 0.01f);
                yield return WaitFor(() => balls[2] == null, 3f, "the third striking you");
                yield return new WaitForSeconds(0.3f);
                Assert.IsFalse(w.FinaleDrawn, "two of three: not enough");
                Assert.AreEqual(1f, w.Breath, 0.01f, "the row broken: his lantern full again");
                for (float t = 0f; t < 8f && balls.Count <= 3; t += Time.deltaTime)
                {
                    if (Vector3.Distance(w.transform.position, apprentice.transform.position) < 5f)
                        StandClear(w, 9f); // (keeping out of his hook's reach)
                    yield return null;
                }
                Assert.Greater(balls.Count, 3, "his fire again");
                Assert.IsTrue(balls[3].glances, "three small ones again");
            }
            finally { global::MyGame.Watchman.Breathed -= onBreath; }
        }

        // Lock-on never picks a scarecrow, nor him while he's still one of them; found, it does.
        [UnityTest]
        public IEnumerator LockOn_NeverAScarecrow_OnlyHimFighting()
        {
            var w = Watchman();
            StandBy(w.field[0], 2f, true);
            yield return null;
            input.PressLock();
            yield return null;
            yield return null;
            Assert.IsNull(apprentice.LockTarget, "a scarecrow: nothing to lock on to");
            StandBy(w, 2f, true);
            yield return null;
            input.PressLock();
            yield return null;
            yield return null;
            Assert.IsNull(apprentice.LockTarget, "nor him, on his stake");
            yield return Reveal(w);
            StandBy(w, 3f, true);
            input.PressLock();
            yield return null;
            yield return null;
            Assert.AreSame(w, apprentice.LockTarget, "found: him");
        }

        // Nothing that follows you crosses into the field: it stops at the edge and gives you up.
        [UnityTest]
        public IEnumerator AnArena_WhatFollowsYouNeverCrossesIn()
        {
            var gate = UnityEngine.Object.FindObjectsByType<ArenaGate>(FindObjectsSortMode.None).First(g => g.name == "Field Gate");
            Vector3 way = gate.transform.position;
            var post = UnityEngine.Object.FindAnyObjectByType<TesterPost>();
            var laden = (Laden)post.spawner.SpawnAt("Laden", new Vector3(way.x, 3.35f, way.z - 5f), Vector3.forward);
            apprentice.Teleport(new Vector3(way.x, 3.35f, way.z - 2.2f));
            yield return WaitFor(() => laden.CurrentState == Soured.State.Chase, 3f, "it after you");
            float furthest = 0f;
            input.Move = Vector2.up;
            for (float t = 0f; t < 2.5f; t += Time.deltaTime)
            {
                furthest = Mathf.Max(furthest, laden.transform.position.z);
                yield return null;
            }
            input.Move = Vector2.zero;
            Assert.Greater(apprentice.transform.position.z, way.z + 2f, "you're in the field");
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                furthest = Mathf.Max(furthest, laden.transform.position.z);
                yield return null;
            }
            Assert.Less(furthest, way.z + 0.6f, "it never crossed in");
            Assert.AreNotEqual(Soured.State.Chase, laden.CurrentState, "it gave you up");
        }

        // A Rest: he's one of them again, somewhere among them (each spot taken once), the scarecrows whole.
        [UnityTest]
        public IEnumerator TheWatchman_AfterARest_HidesAgainAmongThem()
        {
            var w = Watchman();
            var spots = new[] { w.transform.position }.Concat(w.field.Select(s => s.transform.position)).ToArray();
            w.field[1].Slay(apprentice.transform.position);
            yield return Reveal(w);
            WorldState.Instance.ReformAllSoured();
            yield return null;
            Assert.IsTrue(w.Hidden);
            Assert.AreEqual(0, w.Round);
            Assert.IsFalse(w.lantern.enabled);
            Assert.IsTrue(w.field.All(s => s.IsAlive && !s.Follows), "the scarecrows whole");
            var now = new[] { w }.Cast<Soured>().Concat(w.field).Select(s => s.transform.position).ToArray();
            foreach (var p in spots)
                Assert.AreEqual(1, now.Count(q => Vector3.Distance(new Vector3(p.x, 0f, p.z), new Vector3(q.x, 0f, q.z)) < 0.2f), $"one at {p}");
            Assert.Less(Vector3.Distance(w.transform.position, w.pole.position), 0.3f, "on his stake again");
        }

        // (SHOTS=dir) The Watchman: the field, him creeping, found, faced, the hook, alight.
        [UnityTest]
        public IEnumerator Capture_Watchman()
        {
            string outDir = Environment.GetEnvironmentVariable("SHOTS");
            if (string.IsNullOrEmpty(outDir))
                Assert.Ignore("set SHOTS to capture");
            Directory.CreateDirectory(outDir);
            Time.captureFramerate = 30;
            var cam = Camera.main;
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = rt;
            void Shot(string name)
            {
                var previous = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply();
                RenderTexture.active = previous;
                File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
            }
            IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }
            var w = Watchman();
            foreach (var m in Flock("Moths (middle terrace)").Moths)
                m.Pin(m.transform.position); // (the middle terrace's: kept to their lantern, out of it)
            apprentice.Teleport(new Vector3(-1.7f, 3.35f, 16.2f), true, true);
            yield return Frames(45);
            Shot("watchman-0-the-gateway");
            apprentice.Teleport(new Vector3(-1.7f, 3.35f, 20f), true, true);
            yield return Frames(45);
            Shot("watchman-0-the-field");
            var s = w.field[0];
            StandBy(s, 1.6f, true);
            yield return Frames(5);
            input.PressLight();
            for (int i = 0; i < 60 && s.IsAlive; i++)
                yield return null;
            yield return Frames(6);
            Shot("watchman-1a-a-scarecrow-catches");
            yield return Frames(9);
            Shot("watchman-1b-and-goes-up");
            yield return Frames(30);
            StandBy(w, 1.6f, true);
            yield return Frames(30);
            input.PressLight();
            yield return Frames(14);
            Shot("watchman-2-found");
            yield return Frames(30);
            Shot("watchman-3-torn-free");
            var gate = UnityEngine.Object.FindObjectsByType<ArenaGate>(FindObjectsSortMode.None).First(g => g.name == "Field Gate");
            var gateCam = new GameObject("Gate Camera").AddComponent<Camera>();
            gateCam.CopyFrom(cam);
            gateCam.targetTexture = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            gateCam.transform.SetPositionAndRotation(gate.transform.position + new Vector3(0f, 9f, -7f), Quaternion.Euler(50f, 0f, 0f));
            gateCam.Render();
            var previousRt = RenderTexture.active;
            RenderTexture.active = gateCam.targetTexture;
            var gateTex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            gateTex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            gateTex.Apply();
            RenderTexture.active = previousRt;
            File.WriteAllBytes(Path.Combine(outDir, "watchman-3b-the-gate-shut.png"), gateTex.EncodeToPNG());
            UnityEngine.Object.Destroy(gateCam.gameObject);
            // Faced: he draws breath over his lantern, and breathes fire.
            StandClear(w, 5f);
            for (int i = 0; i < 150 && w.CurrentState != Soured.State.Telegraph; i++)
                yield return null;
            yield return Frames(18);
            Shot("watchman-4-drawing-breath");
            for (int i = 0; i < 60 && Fireball.Live == 0; i++)
                yield return null;
            yield return Frames(5);
            Shot("watchman-5-his-fire");
            yield return Frames(30);
            // Scorched: he hides again in the dark; they all watch you; he smoulders.
            w.Scorch(apprentice.transform.position);
            yield return Frames(8);
            Shot("watchman-6-scorched");
            for (int i = 0; i < 120 && !w.Hidden; i++)
                yield return null;
            yield return Frames(4);
            Shot("watchman-7-the-dark");
            yield return Frames(120);
            apprentice.Teleport(new Vector3(-2f, 3.35f, 24f), true, true);
            yield return Frames(45);
            Shot("watchman-8-they-all-watch");
            StandBy(w, 2.2f, true);
            yield return Frames(45);
            Shot("watchman-8b-up-close-smouldering");
            // Round 3: alight, never still.
            StandBy(w, 1.6f, true);
            yield return Frames(3);
            input.PressLight();
            yield return Frames(45);
            w.Scorch(apprentice.transform.position);
            yield return Frames(60);
            StandBy(w, 7f, true);
            yield return Frames(20);
            Shot("watchman-9-alight");
            for (int i = 0; i < 200 && Fireball.Live == 0; i++)
                yield return null;
            yield return Frames(6);
            Shot("watchman-10-three-small");
        }

        // (SHOTS=dir) A Gleaner: in the rows; drawing back to throw (its lantern flaring); its fire.
        [UnityTest]
        public IEnumerator Capture_Gleaner()
        {
            string outDir = Environment.GetEnvironmentVariable("SHOTS");
            if (string.IsNullOrEmpty(outDir))
                Assert.Ignore("set SHOTS to capture");
            Directory.CreateDirectory(outDir);
            Time.captureFramerate = 30;
            var cam = Camera.main;
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = rt;
            void Shot(string name)
            {
                var previous = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply();
                RenderTexture.active = previous;
                File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
            }
            var g = MiddleGleaner;
            foreach (var m in Flock("Moths (middle terrace)").Moths)
                m.Pin(m.transform.position);
            apprentice.Teleport(g.transform.position + new Vector3(0.5f, 0.05f, -3.6f), true, true);
            for (int i = 0; i < 20; i++)
                yield return null;
            Shot("gleaner-0-in-the-rows");
            for (int i = 0; i < 200 && g.CurrentState != Soured.State.Telegraph; i++)
                yield return null;
            for (int i = 0; i < 18; i++)
                yield return null;
            Shot("gleaner-1-drawing-back");
            for (int i = 0; i < 60 && Fireball.Live == 0; i++)
                yield return null;
            for (int i = 0; i < 6; i++)
                yield return null;
            Shot("gleaner-2-its-fire");
        }

        // (SHOTS=dir) The Thresher: at rest; revving (steam, the reel spinning up); its run; stalled against a tree.
        [UnityTest]
        public IEnumerator Capture_Thresher()
        {
            string outDir = Environment.GetEnvironmentVariable("SHOTS");
            if (string.IsNullOrEmpty(outDir))
                Assert.Ignore("set SHOTS to capture");
            Directory.CreateDirectory(outDir);
            Time.captureFramerate = 30;
            var cam = Camera.main;
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = rt;
            void Shot(string name)
            {
                var previous = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply();
                RenderTexture.active = previous;
                File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
            }
            var t = TheThresher;
            t.passive = true;
            apprentice.Teleport(t.transform.position + new Vector3(-3.5f, 0.05f, 1.5f), true, true);
            for (int i = 0; i < 30; i++)
                yield return null;
            Shot("thresher-0-at-rest");
            t.passive = false;
            Vector3 tree = new Vector3(5f, t.transform.position.y, -2.2f);
            Vector3 line = (tree - t.transform.position).Flat().normalized;
            apprentice.Teleport(tree - line * 1.6f + Vector3.up * 0.05f, true, true);
            for (int i = 0; i < 300 && t.CurrentState != Soured.State.Telegraph; i++)
                yield return null;
            for (int i = 0; i < 20; i++)
                yield return null;
            Shot("thresher-1-revving");
            for (int i = 0; i < 90 && !t.Charging; i++)
                yield return null;
            apprentice.Teleport(apprentice.transform.position + Vector3.Cross(Vector3.up, line) * 3.5f, true, false); // (a sidestep)
            for (int i = 0; i < 6; i++)
                yield return null;
            Shot("thresher-2-charging");
            for (int i = 0; i < 90 && !t.Stalled; i++)
                yield return null;
            for (int i = 0; i < 10; i++)
                yield return null;
            Shot("thresher-3-stalled");
        }

        // (SHOTS=dir) The Glasshouse: from the field's far gateway; at its doors; inside (the roof gone); wide.
        [UnityTest]
        public IEnumerator Capture_Glasshouse()
        {
            string outDir = Environment.GetEnvironmentVariable("SHOTS");
            if (string.IsNullOrEmpty(outDir))
                Assert.Ignore("set SHOTS to capture");
            Directory.CreateDirectory(outDir);
            Time.captureFramerate = 30;
            var cam = Camera.main;
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = rt;
            void Shot(string name, Camera from = null)
            {
                from ??= cam;
                if (from != cam)
                    from.Render();
                var previous = RenderTexture.active;
                RenderTexture.active = from.targetTexture;
                var tex = new Texture2D(from.targetTexture.width, from.targetTexture.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
                tex.Apply();
                RenderTexture.active = previous;
                File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
            }
            IEnumerator At(Vector3 p, string name)
            {
                apprentice.Teleport(p, true, true);
                for (int i = 0; i < 45; i++)
                    yield return null;
                Shot(name);
            }
            yield return At(new Vector3(0f, 3.35f, 31.5f), "glasshouse-0-the-far-gate");
            yield return At(new Vector3(0f, 3.35f, 36.5f), "glasshouse-1-its-doors");
            yield return At(new Vector3(0f, 3.35f, 41f), "glasshouse-2-inside");
            yield return At(new Vector3(-5f, 3.35f, 50f), "glasshouse-3-inside-north");
            yield return At(new Vector3(7.2f, 3.35f, 45f), "glasshouse-5-a-channel");
            apprentice.Teleport(new Vector3(0f, 3.35f, 30f), true, true);
            for (int i = 0; i < 20; i++)
                yield return null;
            var wide = new GameObject("Wide").AddComponent<Camera>();
            wide.CopyFrom(cam);
            wide.targetTexture = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            wide.transform.SetPositionAndRotation(new Vector3(0f, 32f, 24f), Quaternion.Euler(55f, 0f, 0f));
            Shot("glasshouse-4-wide", wide);
        }

        // (SHOTS=dir) Father Moth: folded on his tree; at his place on the wing; a fan of leaves; a ring; spent on the floor.
        [UnityTest]
        public IEnumerator Capture_FatherMoth()
        {
            string outDir = Environment.GetEnvironmentVariable("SHOTS");
            if (string.IsNullOrEmpty(outDir))
                Assert.Ignore("set SHOTS to capture");
            Directory.CreateDirectory(outDir);
            var cam = Camera.main;
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = rt;
            void Shot(string name)
            {
                var previous = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
                tex.Apply();
                RenderTexture.active = previous;
                File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
            }
            var m = Gardener();
            FatherMoth.Pattern? last = null;
            float at = 0f;
            Action<FatherMoth, FatherMoth.Pattern> onBeat = (_, p) => { last = p; at = Time.time; };
            FatherMoth.Beat += onBeat;
            try
            {
                var doors = GlasshouseDoors();
                apprentice.Teleport(doors.transform.position + new Vector3(0f, 0.1f, 10.5f), true, true);
                yield return new WaitForSeconds(1f);
                Shot("father-moth-0-on-his-tree");
                yield return WakeHim(m);
                apprentice.Teleport(m.middle + new Vector3(0f, 0.05f, -4f), true, true);
                yield return new WaitForSeconds(1.5f);
                Shot("father-moth-1-at-his-place");
                yield return WaitUp(() => last == FatherMoth.Pattern.Fan && Time.time - at > 0.5f, 10f, "a fan");
                Shot("father-moth-2-a-fan");
                yield return WaitUp(() => last == FatherMoth.Pattern.Ring && Time.time - at > 0.7f, 20f, "a ring");
                Shot("father-moth-3-a-ring");
                yield return WaitUp(() => m.Tiredness > 0.8f, 20f, "him tired");
                Shot("father-moth-3b-tired");
                yield return WaitUp(() => m.CurrentState == Soured.State.Busy && !m.Spent && m.Height < 2.2f && m.Height > 1.0f, 20f, "him faltering");
                Shot("father-moth-3c-faltering");
                yield return WaitUp(() => m.Spent, 20f, "him spent");
                yield return new WaitForSeconds(1f);
                Shot("father-moth-4-spent");
                m.TakeBurn(m.maxHealth, m.transform.position);
                yield return WaitUp(() => m.Phase == 2 && m.Height > 2.5f, 6f, "phase 2");
                apprentice.Teleport(m.middle + new Vector3(0f, 0.05f, -4f), true, true);
                yield return WaitUp(() => last == FatherMoth.Pattern.Spiral && Time.time - at > 1.2f, 10f, "a spiral");
                Shot("father-moth-5-spiral");
                yield return WaitUp(() => SeedPod.Live > 0 && last == FatherMoth.Pattern.Pods && Time.time - at > 0.9f, 15f, "seed pods down");
                Shot("father-moth-6-seed-pods");
                yield return WaitUp(() => FallingFruit.Live > 0 && Time.time - at > 0.7f, 15f, "oranges falling");
                Shot("father-moth-7-oranges");
                // Phase 3, afoot.
                apprentice.Teleport(m.middle + new Vector3(0f, 0.05f, -5f), true, true);
                m.BeginAt(3);
                yield return new WaitForSeconds(0.8f);
                Shot("father-moth-8-roused");
                yield return WaitUp(() => m.CurrentState == Soured.State.Telegraph && m.CurrentAttack == m.lunge && m.StateTime > 0.5f, 8f, "a lunge drawn");
                Shot("father-moth-9-lunge-drawn");
                yield return WaitUp(() => m.CurrentAttack == m.sweep && m.CurrentState == Soured.State.Strike, 20f, "a sweep");
                Shot("father-moth-10-sweep");
                // Phase 4, in the dark.
                apprentice.Teleport(m.middle + new Vector3(0f, 0.05f, -5f), true, true);
                m.BeginAt(4);
                yield return WaitUp(() => m.LampsLeft == 0 && m.CurrentState == Soured.State.Busy && m.StateTime > 0.75f, 20f, "his scream, the lamps falling");
                Shot("father-moth-11-the-lamps-falling");
                yield return WaitUp(() => m.LampsLeft == 0, 25f, "the lamps down");
                yield return new WaitForSeconds(2.5f);
                Shot("father-moth-12-in-the-dark");
                yield return WaitUp(() => FallingDebris.Live > 1 && m.Gathers == FatherMoth.Gathering.Drawing, 30f, "debris, and his gathering");
                yield return new WaitForSeconds(0.6f);
                Shot("father-moth-13-gathering-debris");
                yield return WaitUp(() => m.Shelter != null && m.Shelter.Down, 30f, "the section down");
                Vector3 away = (m.Shelter.transform.position - m.transform.position).Flat().normalized;
                apprentice.Teleport(m.Shelter.transform.position + away * 1.3f + Vector3.up * 0.05f, true, true);
                yield return new WaitForSeconds(0.5f);
                Shot("father-moth-14-behind-the-section");
                yield return WaitUp(() => m.Final, 10f, "the blast");
                yield return null;
                yield return null;
                Shot("father-moth-15-blast");
                yield return new WaitForSeconds(0.8f);
                Shot("father-moth-16-after");
                yield return WaitUp(() => m.Spent, 6f, "him fallen");
                yield return new WaitForSeconds(1f);
                Shot("father-moth-17-down-for-good");
                // Beaten: the Drowned Moon pours out of him and pools; taken, it sets into the oar; the moon sets.
                apprentice.Teleport(m.transform.position + new Vector3(0f, 0.05f, -4f), true, true);
                m.Slay(apprentice.transform.position);
                yield return WaitUp(() => m.Pouring && m.Moon != null, 4f, "it pouring");
                yield return new WaitForSeconds(0.2f);
                Shot("father-moth-18-the-moon-pouring");
                yield return WaitUp(() => m.Moon.Full && !BossFall.Framing, 10f, "the pool full");
                yield return new WaitForSeconds(0.5f);
                apprentice.Teleport(m.Moon.transform.position + new Vector3(0.4f, 0.05f, -1.6f), true, true);
                yield return new WaitForSeconds(0.6f);
                Shot("father-moth-19-the-drowned-moon");
                m.Moon.Interact(apprentice);
                yield return new WaitForSeconds(apprentice.ceremonyDuration * 0.22f);
                Shot("father-moth-20-lifted-out");
                yield return WaitUp(() => apprentice.CurrentState == Apprentice.State.Free, 4f, "the ceremony over");
                yield return new WaitForSeconds(0.3f);
                Shot("father-moth-21-the-stroke-in-the-blade");
                yield return WaitUp(() => SettingMoon.Instance.Setting >= 1f, 20f, "the moon set");
                apprentice.Teleport(m.middle + new Vector3(0f, 0.05f, -4f), true, true);
                yield return new WaitForSeconds(0.5f);
                Shot("father-moth-22-the-moon-set");
            }
            finally { FatherMoth.Beat -= onBeat; }
        }

        // (SHOTS=dir) The Stroke: drawn back, let go, the wave rolling out through three Laden.
        [UnityTest]
        public IEnumerator Capture_StrokeWave()
        {
            string outDir = Environment.GetEnvironmentVariable("SHOTS");
            if (string.IsNullOrEmpty(outDir))
                Assert.Ignore("set SHOTS to capture");
            Directory.CreateDirectory(outDir);
            var cam = Camera.main;
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = rt;
            void Shot(string name)
            {
                var previous = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
                tex.Apply();
                RenderTexture.active = previous;
                File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
            }
            var input = new ScriptedInput();
            apprentice.Input = input;
            try
            {
                Vector3 at = apprentice.transform.position; // (where the lab begins: open ground)
                apprentice.transform.rotation = Quaternion.LookRotation(Vector3.forward);
                apprentice.GiveStroke();
                foreach (var x in new[] { -1.6f, 0f, 1.6f })
                {
                    var laden = post.spawner.SpawnAt("Laden", at + new Vector3(x, 0f, 2.6f + (x == 0f ? 0.4f : 0f)), Vector3.back);
                    laden.passive = true;
                }
                yield return new WaitForSeconds(2.5f);
                input.HeavyHeld = true;
                input.PressHeavy();
                yield return WaitUp(() => apprentice.StrokeCharged, 2f, "charged");
                yield return null;
                yield return null;
                Shot("stroke-0-charged");
                yield return new WaitForSeconds(0.4f);
                Shot("stroke-1-drawn");
                input.HeavyHeld = false;
                yield return WaitUp(() => apprentice.LastWave != null && apprentice.LastWave.Radius > 1.4f, 2f, "the wave out");
                Shot("stroke-2-wave");
                yield return WaitUp(() => apprentice.LastWave != null && apprentice.LastWave.Radius > 2.8f, 2f, "further");
                Shot("stroke-3-wave-through-them");
                yield return WaitUp(() => apprentice.LastWave != null && apprentice.LastWave.Radius >= apprentice.strokeReach, 2f, "spent");
                Shot("stroke-4-spent");
                yield return new WaitForSeconds(0.4f);
                Shot("stroke-5-after");
            }
            finally { cam.targetTexture = null; }
        }

        // (SHOTS=dir) The mill: the yard, a wave down the race, the wheel turning, the sluice gate rising; barrels afloat
        // sent on their way from the terrace's edge.
        [UnityTest]
        public IEnumerator Capture_Mill()
        {
            string outDir = Environment.GetEnvironmentVariable("SHOTS");
            if (string.IsNullOrEmpty(outDir))
                Assert.Ignore("set SHOTS to capture");
            Directory.CreateDirectory(outDir);
            var cam = Camera.main;
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = rt;
            void Shot(string name)
            {
                var previous = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
                tex.Apply();
                RenderTexture.active = previous;
                File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
            }
            var input = new ScriptedInput();
            apprentice.Input = input;
            IEnumerator Stroke()
            {
                input.HeavyHeld = true;
                input.PressHeavy();
                yield return new WaitForSeconds(1.5f);
                input.HeavyHeld = false;
            }
            try
            {
                apprentice.GiveStroke();
                var race = UnityEngine.Object.FindAnyObjectByType<MillRace>();
                var wheel = UnityEngine.Object.FindAnyObjectByType<WaterWheel>();
                var gate = UnityEngine.Object.FindAnyObjectByType<SluiceGate>();
                apprentice.Teleport(new Vector3(20f, 0.55f, -2f), true, true);
                yield return new WaitForSeconds(2f);
                Shot("mill-0-the-yard");
                apprentice.Teleport(race.head.position + race.head.forward * 0f + new Vector3(0.8f, -0.25f, 0f), true, true);
                apprentice.transform.rotation = Quaternion.LookRotation(Vector3.right);
                yield return new WaitForSeconds(1.5f);
                Shot("mill-1-in-the-race");
                yield return Stroke();
                yield return WaitUp(() => race.Surging, 2f, "the surge");
                yield return new WaitForSeconds(0.3f);
                Shot("mill-2-the-surge");
                yield return WaitUp(() => wheel.Turns > 0, 3f, "the wheel");
                apprentice.Teleport(new Vector3(24.5f, 0.55f, -4.6f), true, true);
                yield return new WaitForSeconds(0.6f);
                Shot("mill-3-the-wheel-turning");
                yield return WaitUp(() => gate.Height >= gate.travel * 0.5f - 0.01f, 5f, "the gate up a stage");
                Shot("mill-4-the-gate-a-stage-up");
                apprentice.Teleport(race.head.position + new Vector3(0.8f, -0.25f, 0f), true, true);
                apprentice.transform.rotation = Quaternion.LookRotation(Vector3.right);
                yield return new WaitForSeconds(1f);
                yield return Stroke();
                yield return WaitUp(() => gate.Open, 8f, "the gate open");
                apprentice.Teleport(new Vector3(24f, 0.55f, -5.3f), true, true);
                yield return new WaitForSeconds(1f);
                Shot("mill-5-the-gate-open");
                // Barrels afloat, from the terrace's edge.
                apprentice.Teleport(new Vector3(6f, 0.55f, -7.5f), true, true);
                apprentice.transform.rotation = Quaternion.LookRotation(Vector3.back);
                yield return new WaitForSeconds(1.5f);
                Shot("mill-6-barrels-afloat");
                yield return Stroke();
                yield return new WaitForSeconds(1.2f);
                Shot("mill-7-barrels-sent");
            }
            finally { cam.targetTexture = null; }
        }

        // (SHOTS=dir) The tailrace: the boat at its mouth, the Stroke drawn in the boat, the surge, up at the landing.
        [UnityTest]
        public IEnumerator Capture_Tailrace()
        {
            string outDir = Environment.GetEnvironmentVariable("SHOTS");
            if (string.IsNullOrEmpty(outDir))
                Assert.Ignore("set SHOTS to capture");
            Directory.CreateDirectory(outDir);
            var cam = Camera.main;
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = rt;
            void Shot(string name)
            {
                var previous = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
                tex.Apply();
                RenderTexture.active = previous;
                File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
            }
            try
            {
                apprentice.GiveStroke();
                apprentice.postHitInvulnerability = 1000f;
                var current = TheCurrent();
                var boat = TheBoat();
                apprentice.Teleport(boat.MooredAt.ashore.position /* (where you step ashore beside it: its InteractPosition is the boat itself since 2026-11-26) */, true, true);
                yield return new WaitForSeconds(1.5f);
                Shot("tailrace-00-the-jetty");
                yield return AfloatAt(current.transform.position + current.transform.forward * 6f, -current.transform.forward);
                yield return new WaitForSeconds(1.5f);
                Shot("tailrace-0-at-the-mouth");
                input.Move = new Vector2(0f, -1f);
                yield return new WaitForSeconds(1.5f);
                Shot("tailrace-1-rowing-against-it");
                input.HeavyHeld = true;
                input.PressHeavy();
                yield return WaitUp(() => apprentice.StrokeCharged, 2f, "charged");
                yield return null;
                yield return null;
                Shot("tailrace-2-drawn-and-charged");
                input.HeavyHeld = false;
                yield return new WaitForSeconds(0.25f);
                Shot("tailrace-3-the-surge");
                yield return new WaitForSeconds(0.4f);
                Shot("tailrace-4-the-wave-ahead");
                float top = Vector3.Dot(current.transform.position - current.transform.forward * (current.size.y * 0.5f + 0.5f), current.transform.forward);
                for (int i = 0; i < 6 && Vector3.Dot(boat.transform.position, current.transform.forward) > top; i++)
                {
                    yield return new WaitForSeconds(1f);
                    yield return RowStroke();
                }
                input.Move = Vector2.zero;
                yield return new WaitForSeconds(1.5f);
                Shot("tailrace-5-at-the-landing");
            }
            finally { cam.targetTexture = null; }
        }

        // (SHOTS=dir) The Stroke on each of the five oars: the Drowned Moon's sheen on the blade, close up in the world
        // and turning on the Oar page.
        [UnityTest]
        public IEnumerator Capture_StrokeOars()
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
                tex.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
                tex.Apply();
                RenderTexture.active = previous;
                File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
            }
            try
            {
                var m = Gardener();
                apprentice.Teleport(m.middle + new Vector3(0f, 0.05f, -3f), true, true);
                apprentice.GiveStroke();
                CameraRig.Instance.SetZoom(0.45f);
                yield return new WaitForSeconds(3f);
                var screen = UnityEngine.Object.FindAnyObjectByType<CharacterScreen>();
                for (int step = 0; step <= Oar.Last; step++)
                {
                    apprentice.Equipment.Restore(step, 0, 0, 0);
                    yield return new WaitForSeconds(0.5f);
                    Shot($"stroke-oar-{step}");
                    screen.Toggle(true);
                    while (screen.Current != CharacterScreen.Tab.Oar)
                        screen.Turn(1);
                    for (int f = 0; f < 20; f++)
                        yield return null;
                    Shot($"stroke-oar-page-{step}");
                    screen.Toggle(false);
                    yield return null;
                }
            }
            finally { cam.targetTexture = null; }
        }

        // (SHOTS=dir) The Moths: round their lantern, come to you, a stall, a dive; and a flock going up.
        [UnityTest]
        public IEnumerator Capture_Moths()
        {
            string outDir = Environment.GetEnvironmentVariable("SHOTS");
            if (string.IsNullOrEmpty(outDir))
                Assert.Ignore("set SHOTS to capture");
            Directory.CreateDirectory(outDir);
            Time.captureFramerate = 30;
            var cam = Camera.main;
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = rt;
            void Shot(string name)
            {
                var previous = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply();
                RenderTexture.active = previous;
                File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
            }
            var flock = Flock("Moths (middle terrace)");
            apprentice.Teleport(new Vector3(-1.5f, 1.95f, 3.4f), true, true);
            for (int i = 0; i < 30; i++)
                yield return null;
            Shot("moths-0-round-their-lantern");
            apprentice.Teleport(new Vector3(0.8f, 1.95f, 4.2f), true, true);
            for (int i = 0; i < 90; i++)
                yield return null;
            Shot("moths-1-come");
            var stalled = flock.Moths.FirstOrDefault(m => m.CurrentState == Soured.State.Telegraph);
            for (int i = 0; i < 150 && stalled == null; i++)
            {
                yield return null;
                stalled = flock.Moths.FirstOrDefault(m => m.CurrentState == Soured.State.Telegraph);
            }
            Shot("moths-2-stall");
            while (stalled != null && stalled.CurrentState == Soured.State.Telegraph)
                yield return null;
            for (int i = 0; i < 3; i++)
                yield return null;
            Shot("moths-3-dive");
            Burning.Set(flock.Moths.First(m => m.IsAlive), 1.5f, 6f);
            for (int i = 0; i < 25; i++)
                yield return null;
            Shot("moths-4-alight");
            for (int i = 0; i < 40; i++)
                yield return null;
            Shot("moths-5-gone-up");
        }

        // (SHOTS=dir) The lab round: coming in, along the rows, the press house, its loft, the top terrace, and wide.
        [UnityTest]
        public IEnumerator Capture_Orchard()
        {
            string outDir = Environment.GetEnvironmentVariable("SHOTS");
            if (string.IsNullOrEmpty(outDir))
                Assert.Ignore("set SHOTS to capture");
            Directory.CreateDirectory(outDir);
            Time.captureFramerate = 30;
            var cam = Camera.main;
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = rt;
            void Shot(string name, Camera from = null)
            {
                from ??= cam;
                var target = from.targetTexture;
                if (from != cam)
                    from.Render();
                var previous = RenderTexture.active;
                RenderTexture.active = target;
                var tex = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                tex.Apply();
                RenderTexture.active = previous;
                File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
            }
            IEnumerator At(Vector3 p, string name)
            {
                apprentice.Teleport(p, true, true);
                for (int i = 0; i < 45; i++)
                    yield return null;
                Shot(name);
            }
            yield return At(new Vector3(-12f, 0.55f, -3.8f), "orchard-0-coming-in");
            yield return At(new Vector3(1f, 0.55f, -3.5f), "orchard-1-bottom-row");
            yield return At(new Vector3(-6f, 1.95f, 6.5f), "orchard-2-middle-rows");
            yield return At(new Vector3(5f, 1.95f, 5.6f), "orchard-3-press-house");
            yield return At(new Vector3(12f, 1.95f, 5f), "orchard-4-inside");
            yield return At(new Vector3(11f, 4.35f, 8f), "orchard-5-loft");
            yield return At(new Vector3(2f, 3.35f, 13f), "orchard-6-top-terrace");
            yield return At(new Vector3(-2f, 3.35f, 25f), "orchard-6b-the-unreaped-rows");
            // Wide, from the south over the water.
            var wide = new GameObject("Wide").AddComponent<Camera>();
            wide.CopyFrom(cam);
            wide.targetTexture = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            wide.transform.SetPositionAndRotation(new Vector3(0f, 28f, -20f), Quaternion.Euler(45f, 0f, 0f));
            yield return null;
            Shot("orchard-7-wide", wide);
        }
    }
}
