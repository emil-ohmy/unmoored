using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyGame
{
    // A trip from the Bestiary (Lab_Bestiary) to a Boss in its own arena: a Boss can't be set down on the Bestiary's
    // floor (each needs its arena: the Hold its wall, the Widow her engine, the One Who Waits its chamber), so its statue
    // carries you into the scene it's fought in, sets you down at the arena's edge (made whole, every Ability given) and
    // brings you back to the Bestiary when it falls or you do; or when you choose ("Back to the Bestiary", where you came in).
    public static class BestiaryTrip
    {
        public enum Boss { TheHold, Anchoress, Watchman, FatherMoth, Widow, TheHourStopped, TheHourRunning }

        public const string Home = "Lab_Bestiary";
        public static Boss? Pending { get; private set; }
        public static bool Away { get; private set; }

        public static string SceneOf(Boss boss) => boss switch
        {
            Boss.TheHold => "Lab_HoldLayout",
            Boss.Anchoress => "BossArena",
            Boss.Watchman => "Lab_Orchard",
            Boss.FatherMoth => "Lab_Orchard",
            Boss.Widow => "Lab_LastHour",
            _ => "Lab_OneWhoWaits",
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init()
        {
            Pending = null;
            Away = false;
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
        }

        public static void Go(Boss boss)
        {
            Pending = boss;
            SaveSystem.Instance?.Cross(SceneOf(boss)); // (what you carry goes with you: what the Tester's Post gave you)
            SceneFader.Load(SceneOf(boss), 0.8f);
        }

        public static void ComeHome()
        {
            Pending = null;
            SaveSystem.Instance?.Cross(Home);
            SceneFader.Load(Home, 0.8f);
        }

        static void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            Away = false;
            if (Pending is Boss boss && scene.name == SceneOf(boss))
            {
                Away = true;
                new GameObject("Bestiary Trip").AddComponent<BestiaryTripHere>().boss = boss;
            }
            Pending = null;
        }
    }

    // In the Boss's scene, for the trip: sets the Apprentice down at its arena and watches for the end.
    public sealed class BestiaryTripHere : MonoBehaviour, IInteractable
    {
        public BestiaryTrip.Boss boss;
        public float backAfterFall = 7f, backAfterDeath = 3f;

        Apprentice apprentice;
        Soured foe;
        Vector3 arrived;
        bool going;

        public static event System.Action<BestiaryTripHere> Arrived; // (tests)
        public Soured Foe => foe;
        public Component BossComponent { get; private set; }

        IEnumerator Start()
        {
            yield return null; // (everything in the scene started)
            yield return null;
            apprentice = FindAnyObjectByType<Apprentice>();
            if (apprentice == null)
                yield break;
            FindAnyObjectByType<TheOpening>()?.Skip();
            apprentice.GiveHook();
            apprentice.GiveStroke();
            apprentice.GiveVault();
            apprentice.RestoreFully();
            apprentice.Died += OnDied;

            Vector3 at = apprentice.transform.position, look = Vector3.forward;
            bool exact = false; // (a spot on the arena's floor as it is: not looked for below)
            switch (boss)
            {
                case BestiaryTrip.Boss.TheHold:
                {
                    // (its Boss: the First of the Kept since 2026-11-23; the shelved Hold, That Would Not Let Go, before)
                    var first = FindAnyObjectByType<FirstKept>();
                    if (first != null)
                    {
                        BossComponent = foe = first;
                        at = first.arenaCentre + Vector3.back * Mathf.Max(2f, first.arenaRadius - 2f);
                        look = first.transform.position - at;
                        break;
                    }
                    var hold = FindAnyObjectByType<TheHoldWall>();
                    BossComponent = hold;
                    at = hold.arenaCentre + Vector3.back * Mathf.Max(2f, hold.arenaRadius - 2f);
                    look = hold.arenaCentre - at;
                    break;
                }
                case BestiaryTrip.Boss.Anchoress:
                {
                    var a = FindAnyObjectByType<Anchoress>();
                    BossComponent = foe = a;
                    at = a.transform.position + a.transform.forward * 10f;
                    look = a.transform.position - at;
                    break;
                }
                case BestiaryTrip.Boss.Watchman:
                {
                    var w = FindAnyObjectByType<Watchman>();
                    BossComponent = foe = w;
                    at = ClearOf(w, 8f);
                    look = w.transform.position - at;
                    QuietTheRows();
                    break;
                }
                case BestiaryTrip.Boss.FatherMoth:
                {
                    var m = FindAnyObjectByType<FatherMoth>();
                    BossComponent = foe = m;
                    at = m.middle + new Vector3(0f, 0.05f, -5f); // (on his floor: as the Orchard's Tester's Post sets you there)
                    look = m.middle - at;
                    QuietTheRows();
                    m.BeginAt(1);
                    exact = true;
                    break;
                }
                case BestiaryTrip.Boss.Widow:
                {
                    var w = FindAnyObjectByType<Widow>();
                    BossComponent = foe = w;
                    at = w.transform.position + w.transform.forward * 7f;
                    look = w.transform.position - at;
                    break;
                }
                default:
                {
                    var h = FindAnyObjectByType<TheHour>();
                    BossComponent = foe = h;
                    if (boss == BestiaryTrip.Boss.TheHourRunning)
                        HallTime.Instance?.RunAtOnce();
                    at = h.middle + new Vector3(0f, 0.05f, -6.5f); // (as the Hall's Tester's Post sets you there)
                    look = h.middle - at;
                    h.BeginAt(1);
                    exact = true;
                    break;
                }
            }
            if (!exact)
                at = Ground(at) + Vector3.up * 0.05f;
            apprentice.Teleport(at);
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f)
                apprentice.transform.rotation = Quaternion.LookRotation(look.normalized);
            arrived = at;
            transform.position = at - look.normalized * 1.2f; // ("Back to the Bestiary": just behind where you came in)
            var glow = new GameObject("Way back (light)").AddComponent<Light>();
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = Vector3.up * 1.2f;
            glow.type = LightType.Point;
            glow.range = 3f;
            glow.intensity = 2f;
            glow.color = new Color(0.8f, 0.88f, 1f);
            Arrived?.Invoke(this);
        }

        // Everything else in the Orchard keeps still: the rows' own Soured asleep, the Thresher calm.
        static void QuietTheRows()
        {
            FindAnyObjectByType<TesterPost>()?.SetResidents(false);
            foreach (var t in FindObjectsByType<Thresher>(FindObjectsSortMode.None))
                t.passive = true;
        }

        // A spot `distance` from the Watchman, clear of his scarecrows (a straight walk to him).
        static Vector3 ClearOf(Watchman w, float distance)
        {
            Vector3 c = w.transform.position;
            for (int k = 0; k < 24; k++)
            {
                Vector3 dir = Quaternion.Euler(0f, k * 15f, 0f) * Vector3.back;
                Vector3 p = c + dir * distance;
                bool clear = true;
                foreach (var s in w.field)
                    if (s != null && s.IsAlive && DistanceToSegment(s.transform.position, c, p) < 1.3f)
                        clear = false;
                if (clear && Physics.Raycast(p + Vector3.up * 4f, Vector3.down, 8f, ~0, QueryTriggerInteraction.Ignore))
                    return p;
            }
            return c + Vector3.back * distance;
        }

        static float DistanceToSegment(Vector3 point, Vector3 a, Vector3 b)
        {
            point.y = a.y = b.y = 0f;
            Vector3 ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(point - a, ab) / Mathf.Max(ab.sqrMagnitude, 0.0001f));
            return Vector3.Distance(a + ab * t, point);
        }

        static Vector3 Ground(Vector3 p)
        {
            // (the nearest floor under it, not just any: RaycastAll's hits come in no order, and a Glasshouse stands on a terrace)
            float best = float.MaxValue;
            Vector3 found = p;
            foreach (var hit in Physics.RaycastAll(p + Vector3.up * 1.5f, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore))
                if (!(hit.collider is CharacterController) && hit.distance < best)
                {
                    best = hit.distance;
                    found = hit.point;
                }
            return found;
        }

        void OnDestroy()
        {
            if (apprentice != null)
                apprentice.Died -= OnDied;
        }

        void OnDied() => Back(backAfterDeath);

        void Update()
        {
            if (going)
                return;
            bool fallen = foe != null ? !foe.IsAlive
                : BossComponent is TheHoldWall hold && (hold.State == TheHoldWall.Mood.Dying || hold.State == TheHoldWall.Mood.Gone);
            if (fallen)
                Back(backAfterFall);
        }

        void Back(float after)
        {
            if (going)
                return;
            going = true;
            StartCoroutine(BackIn(after));
        }

        IEnumerator BackIn(float after)
        {
            yield return new WaitForSeconds(after);
            while (SceneFader.Busy)
                yield return null; // (still fading in from the way here: a load now would be refused)
            BestiaryTrip.ComeHome();
        }

        void OnEnable() => Interactables.Register(this);
        void OnDisable() => Interactables.Unregister(this);
        public Vector3 InteractPosition => transform.position;
        public float InteractRadius => 1.6f;
        public bool Available => !going;
        public string PromptLabel => "Back to the Bestiary";
        public void Interact(Apprentice a) => Back(0f);
    }
}
