using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MyGame.Tests
{
    // The Bestiary (Lab_Bestiary): every creature on a plinth round the arena; "Fight" at one sets it down in the middle,
    // alone, and it comes for you.
    public class BestiaryTests
    {
        Apprentice apprentice;
        ScriptedInput input;

        [UnitySetUp]
        public IEnumerator LoadIt()
        {
            Application.targetFrameRate = -1;
            Time.timeScale = 1f;
            Time.captureDeltaTime = 1f / 60f;
            yield return SceneManager.LoadSceneAsync("Lab_Bestiary");
            yield return null;
            apprentice = Object.FindAnyObjectByType<Apprentice>();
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

        static BestiaryStatue[] All => Object.FindObjectsByType<BestiaryStatue>(FindObjectsSortMode.None);
        static BestiaryStatue[] Statues => All.Where(s => !s.trip).ToArray();   // (set down here)
        static BestiaryStatue[] Bosses => All.Where(s => s.trip).ToArray();     // (fought in their own arenas)

        [UnityTest]
        public IEnumerator EveryCreature_StandsOnItsPlinth_InView()
        {
            var statues = All;
            Assert.GreaterOrEqual(Statues.Length, 13, "every Soured has a plinth");
            Assert.GreaterOrEqual(Bosses.Length, 6, "and every Boss, behind them");
            foreach (var s in statues)
            {
                Assert.IsNotNull(s.model, $"{s.title}: a model with its clips");
                Assert.IsTrue(s.model.isPlaying, $"{s.title}: standing in its idle");
                Assert.Greater(s.transform.position.z, apprentice.transform.position.z + 4f, $"{s.title}: north, ahead of the camera");
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Fight_SetsDownOnlyThatOne_AndItComesForYou()
        {
            BestiaryStatue last = null;
            foreach (var s in Statues)
            {
                var foe = s.Fight(apprentice);
                yield return null;
                yield return null;
                Assert.IsNotNull(foe, $"{s.title}: set down");
                Assert.IsTrue(foe.IsAlive, $"{s.title}: alive");
                var alive = WorldState.AllSoured.Where(x => x != null && x.isActiveAndEnabled).ToList();
                Assert.IsTrue(alive.All(x => x.transform.root == foe.transform.root), $"{s.title}: alone (found {string.Join(", ", alive.Select(x => x.name))})");
                last = s;
            }
            // The last fought, and one that walks: it closes in on you.
            var laden = Statues.First(s => s.kind == "Laden").Fight(apprentice);
            float far = Vector3.Distance(laden.transform.position, apprentice.transform.position);
            yield return new WaitForSeconds(4f);
            Assert.Less(Vector3.Distance(laden.transform.position, apprentice.transform.position), far - 2f, "the Laden comes for you");
        }

        [UnityTest]
        public IEnumerator TheKept_TearsUpOutOfTheFloor_AndComesForYou()
        {
            var kept = (Kept)Statues.First(s => s.kind == "The Kept").Fight(apprentice);
            yield return new WaitForSeconds(3f);
            Assert.IsTrue(kept.Emerged && !kept.Emerging, "torn free");
            Assert.Greater(kept.transform.position.y, 0.3f, "standing on the floor");
            float far = Vector3.Distance(kept.transform.position, apprentice.transform.position);
            yield return new WaitForSeconds(3f);
            Assert.Less(Vector3.Distance(kept.transform.position, apprentice.transform.position), far - 1.5f, "it comes for you");
        }

        // The First of the Kept (the Hold's Boss): held to its wall, it tears free at half and steps out; free, it walks
        // after you, alone (nothing shed: the user found that annoying); beaten, it falls (the way out behind it opens:
        // HoldLayoutTests).
        [UnityTest]
        public IEnumerator TheFirstOfTheKept_TearsFreeAtHalf_ComesAfterYou_AndFalls()
        {
            var boss = (FirstKept)Statues.First(s => s.kind == "The First of the Kept").Fight(apprentice);
            apprentice.Teleport(boss.transform.position + boss.transform.forward * 7f + Vector3.up * 0.05f);
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(boss.IsAlive);
            Assert.IsFalse(boss.Free, "held to its wall");
            Vector3 held = boss.transform.position;
            boss.TakeHit(new Hit { Damage = boss.maxHealth * 0.55f, From = apprentice.transform.position });
            for (float t = 0f; t < 8f && !boss.Free; t += Time.deltaTime)
                yield return null;
            Assert.IsTrue(boss.Free, "torn free at half");
            Assert.Greater(Vector3.Distance(held, boss.transform.position), 2f, "stepped out from its wall");
            Assert.AreEqual(2, boss.Phase);
            apprentice.Teleport(boss.transform.position + boss.transform.forward * 9f + Vector3.up * 0.05f);
            yield return new WaitForSeconds(0.5f);
            float far = Vector3.Distance(boss.transform.position, apprentice.transform.position);
            yield return new WaitForSeconds(3f);
            Assert.Less(Vector3.Distance(boss.transform.position, apprentice.transform.position), far - 1.5f, "free, it walks after you");
            var alive = WorldState.AllSoured.Where(x => x != null && x.isActiveAndEnabled).ToList();
            Assert.AreEqual(1, alive.Count, $"alone: nothing shed (found {string.Join(", ", alive.Select(x => x.name))})");
            boss.TakeHit(new Hit { Damage = boss.maxHealth, From = apprentice.transform.position });
            for (float t = 0f; t < 6f && boss.IsAlive; t += Time.deltaTime)
                yield return null;
            Assert.IsFalse(boss.IsAlive, "beaten");
        }

        // Its blows: the arm on your side comes for you (the Swipe, its right, when you're to its right; the Backhand, its
        // left, when you're to its left), and before it, now and then, the Slam.
        [UnityTest]
        public IEnumerator TheFirstOfTheKept_StrikesWithTheArmOnYourSide_AndSlams()
        {
            var boss = (FirstKept)Statues.First(s => s.kind == "The First of the Kept").Fight(apprentice);
            apprentice.Teleport(boss.transform.position + boss.transform.forward * 7f + Vector3.up * 0.05f);
            yield return new WaitForSeconds(1f);
            Vector3 setDown = boss.transform.position;
            IEnumerator Await(string blow, Vector3 offset, float within)
            {
                bool seen = false;
                for (float t = 0f; t < within && !seen; t += Time.deltaTime)
                {
                    apprentice.RestoreFully();   // (its blows land: you stay standing)
                    if (boss.CurrentState == Soured.State.Telegraph && boss.CurrentAttack != null)
                        seen = boss.CurrentAttack.name == blow;
                    // (held where you stand: to its side or before it, as it turns)
                    var tr = boss.transform;
                    Vector3 want = tr.position + tr.right * offset.x + tr.forward * offset.z + Vector3.up * 0.05f;
                    if (Vector3.Distance(apprentice.transform.position, want) > 0.6f && boss.CurrentState != Soured.State.Telegraph
                        && boss.CurrentState != Soured.State.Strike && boss.CurrentState != Soured.State.Recover)
                        apprentice.Teleport(want);
                    yield return null;
                }
                Assert.IsTrue(seen, $"the {blow}");
            }
            yield return Await("Backhand", new Vector3(-2.4f, 0f, 1.2f), 12f);
            yield return Await("Swipe", new Vector3(2.4f, 0f, 1.2f), 12f);
            yield return Await("Slam", new Vector3(0f, 0f, 2.6f), 25f);
            Vector3 drift = boss.transform.position - setDown;
            Assert.Less(new Vector2(drift.x, drift.z).magnitude, 0.05f, "held to its wall, its blows never carry it off its place");
        }

        // A Boss's statue carries you to its arena (the Anchoress: the chapel), made whole, with every Ability; and
        // "Back to the Bestiary" brings you home.
        [UnityTest]
        public IEnumerator ABoss_TakesYouToItsArena_AndBack()
        {
            var statue = Bosses.First(s => s.tripTo == BestiaryTrip.Boss.Anchoress);
            BestiaryTripHere trip = null;
            System.Action<BestiaryTripHere> arrived = t => trip = t;
            BestiaryTripHere.Arrived += arrived;
            statue.Interact(apprentice);
            for (float t = 0f; trip == null && t < 15f; t += Time.unscaledDeltaTime)
                yield return null;
            BestiaryTripHere.Arrived -= arrived;
            Assert.IsNotNull(trip, "arrived in the Boss's scene");
            Assert.AreEqual("BossArena", SceneManager.GetActiveScene().name);
            var here = Object.FindAnyObjectByType<Apprentice>();
            Assert.IsTrue(here.HasHook && here.HasStroke, "every Ability given");
            Assert.Less(Vector3.Distance(here.transform.position, trip.Foe.transform.position), 14f, "set down at the arena, before her");
            trip.Interact(here);
            for (float t = 0f; SceneManager.GetActiveScene().name != BestiaryTrip.Home && t < 15f; t += Time.unscaledDeltaTime)
                yield return null;
            Assert.AreEqual(BestiaryTrip.Home, SceneManager.GetActiveScene().name, "back in the Bestiary");
        }
    }
}
