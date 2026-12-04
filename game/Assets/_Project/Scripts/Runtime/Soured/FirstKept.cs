using UnityEngine;

namespace MyGame
{
    // The First of the Kept (the Hold's Boss, since 2026-11-23; first_kept_gen: a Kept grown huge, rigged on the Kept's
    // own skeleton and clips, 3.6 m): the first soul the Ferryman ever kept, grown huge from all the others that clung
    // to it. It stands pressed into the chamber's north wall, over the way out.
    // - Its blows: the arm on your side comes for you. The Swipe (its right arm: from high on its right, down across in
    //   front) when you're to its right or before it; the Backhand (its left: the Swipe's mirror) when you're to its left;
    //   the Slam (both arms lifted to its head and brought down on the floor in front, where they stay a moment: your
    //   opening) when you're before it. Never the same blow three times running.
    // - Held to the wall (phase one): it can't walk, only turn after you, slowly: get round it, under its arms.
    // - At half, it tears itself free (the Kept's Emerge: the tar stretched back to the wall, snapping) and steps out.
    // - Free (phase two): it walks after you through the chamber, and its Slam lunges after you from further off.
    // - Beaten, it buckles and melts into the floor (the Kept's Death): the way out behind it is open.
    // (It shed smaller Kept as it went, at first: the user, 2026-11-23: "just annoying as first boss". Gone.)
    public sealed class FirstKept : Soured, IBoss
    {
        [Header("The Boss")]
        public string title = "The First of the Kept";
        public string epithet = "Who Would Not Let Go";
        public string farewell = "KEPT NO LONGER"; // (the user, 2026-12-04; was "LET GO")
        public string farewellLine = "It let them all go.";
        public AudioClip[] music;
        public float fightRange = 11f;    // with no arena (a lab): the fight's on while you're this near it
        public Vector3 arenaCentre;       // its chamber: the fight's on while you're in it (the Hold: from a step past the seal)
        public float arenaRadius;         // (0: no arena)
        public float pullBack = 1.7f;     // in its arena: the camera drawn back (from the seal, 11 m off: it and you both in view)
        [Range(0f, 1f)] public float lean = 0.6f;    // ...and leaning towards it

        [Header("Its blows (primary: the Swipe, its right arm)")]
        public SouredAttack backhand = new SouredAttack();   // its left arm: the Swipe's mirror
        public SouredAttack slam = new SouredAttack();       // both arms, down on the floor in front
        public float sideAngle = 20f;     // you're to one side of it past this (degrees off its facing)
        public float slamAngle = 40f;     // before it, within this, it may slam
        [Range(0f, 1f)] public float slamChance = 0.35f, freeSlamChance = 0.5f;
        public float freeSlamLunge = 3f;  // free, how far its Slam lunges after you

        [Header("Held to the wall, then torn free")]
        public float tearFreeAt = 0.5f;   // its health's fraction when it tears free
        public float tearTime = 2f;       // the Emerge clip, at its size
        public float stepOut = 2.7f;      // how far out from the wall it comes as it tears free
        public float freeSpeed = 1.3f;    // walking after you, free
        public AudioClip[] tearSound;

        [Header("The way out")]
        public Collider wayOut;           // the tunnel behind it, blocked till it falls
        public AudioClip[] hurtSound, deathSound;

        public string Title => title;
        public string Epithet => epithet;
        public float[] PhaseMarks => new[] { tearFreeAt };
        public int Phase => Free || tearing ? 2 : 1;
        public AudioClip[] Music => music;
        public string Farewell => farewell;
        public string FarewellLine => farewellLine;

        public bool Free { get; private set; }               // torn from the wall (phase two)
        public bool Fighting => fightOn;                     // (its arena's seal: shut while it's on)

        Vector3 home;
        Quaternion homeRotation;
        bool tearing, fightOn, named;
        Transform focus;
        SouredAttack last, beforeLast;
        float heldSlamLunge;

        protected override void Awake()
        {
            base.Awake();
            home = transform.position;
            homeRotation = transform.rotation;
            heldSlamLunge = slam.maxLunge;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        protected override string ChaseClip(float distance) => Free ? "Walk" : "Idle";
        protected override float ChaseSpeed(float distance) => Free ? freeSpeed : 0f; // (held to the wall: it only turns)
        public override HookResult OnHooked(Apprentice by) => HookResult.Shrugged; // (far too heavy)

        // The arm on your side; before it, now and then, the Slam; never one blow three times running.
        protected override SouredAttack ChooseAttack(Vector3 toTarget, float distance)
        {
            float side = Vector3.SignedAngle(Flat(transform.forward), Flat(toTarget), Vector3.up); // (+: to its right)
            bool before = Mathf.Abs(side) < slamAngle;
            float slamReach = slam.reach + (Free ? freeSlamLunge : 0f);
            SouredAttack pick = null;
            if (before && distance <= slamReach && Random.value < (Free ? freeSlamChance : slamChance))
                pick = slam;
            else if (distance <= attackRange)
                pick = side < -sideAngle ? backhand : side > sideAngle ? primary : (Random.value < 0.5f ? primary : backhand);
            if (pick == null)
                return null;
            if (pick == last && pick == beforeLast)
                pick = pick == slam ? (side < 0f ? backhand : primary) : before && distance <= slamReach ? slam : pick == primary ? backhand : primary;
            beforeLast = last;
            last = pick;
            return pick;
        }

        protected override void Tick(float dt)
        {
            if (!IsAlive)
                return;
            if (!Free && !tearing && HealthFraction <= tearFreeAt)
                StartCoroutine(TearFree());
        }

        // It tears itself out of the wall: carried through the Emerge (its back to the wall, out over the clip), then free.
        System.Collections.IEnumerator TearFree()
        {
            tearing = true;
            SetCarried(true);
            Sfx.Instance?.Attack(tearSound, transform.position + Vector3.up * 2f, 1f, "first_kept_tear");
            CameraRig.Instance?.Shake(0.3f);
            PlayThrough("Emerge", tearTime);
            Vector3 from = transform.position, to = from + Flat(transform.forward).normalized * stepOut;
            for (float t = 0f; t < tearTime; t += Time.deltaTime)
            {
                transform.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / tearTime));
                yield return null;
            }
            transform.position = to;
            Effects.Instance?.Rubble(from + Vector3.up * 0.1f, 2f);
            SetCarried(false);
            tearing = false;
            Free = true;
            slam.maxLunge = freeSlamLunge;
            Alert();
        }

        // The Slam lands: the floor shakes under you.
        protected override void OnImpact(SouredAttack attack)
        {
            if (attack == slam)
                CameraRig.Instance?.Shake(0.25f);
        }

        protected override void OnEntered(State state)
        {
            if (state == State.Staggered || state == State.Stunned)
                Sfx.Instance?.Attack(hurtSound, transform.position + Vector3.up * 2f, 1f, "first_kept_hurt");
            if (state == State.Dying)
            {
                Sfx.Instance?.Attack(deathSound, transform.position + Vector3.up * 1.5f, 1f, "first_kept_death");
                BossFight.Defeat(this);
                BossFight.End(this);
                // (the fight ends, the camera let go and the seal sunk, in LateUpdate: it's no longer alive)
                StartCoroutine(OpenTheWay());
            }
        }

        // Beaten: the way out behind it is open.
        System.Collections.IEnumerator OpenTheWay()
        {
            yield return new WaitForSeconds(deathDuration);
            if (wayOut != null)
                wayOut.enabled = false;
        }

        void LateUpdate()
        {
            // Held to the wall it only turns: its blows' lunges never carry it off its place (they did: blow by blow it
            // crept out after you).
            if (!Free && !tearing && IsAlive)
                transform.position = new Vector3(home.x, transform.position.y, home.z);
            // The fight's on while you're in its arena (its chamber; in a lab, near it): it wakes, and the camera draws back
            // and leans towards it (in its chamber); its name comes up once it's there to see.
            Vector3 middle = arenaRadius > 0f ? arenaCentre : home;
            float within = arenaRadius > 0f ? arenaRadius : fightRange;
            // (once on, it stays on till you're well out: back at the seal you're still in it; the seal holds you there)
            bool on = IsAlive && !passive && target != null && target.IsAlive
                      && Flat(target.transform.position - middle).magnitude < within + (fightOn ? 4f : 0f);
            if (on)
            {
                if (CurrentState == State.Idle)
                    Alert();
                if (named || OnScreen())
                {
                    named = true;
                    BossFight.Begin(this);
                }
            }
            else if (fightOn)
            {
                BossFight.End(this);
                named = false;
            }
            if (on != fightOn && arenaRadius > 0f)
                Frame(on);
            fightOn = on;
        }

        // In its chamber, the camera drawn back and leaning towards it (it's tall, at the chamber's far side).
        void Frame(bool on)
        {
            if (focus == null)
            {
                focus = new GameObject($"{name} (where the camera leans)").transform;
                focus.SetParent(transform.parent, true);
            }
            focus.position = transform.position + Flat(transform.forward).normalized * 1.5f;
            CameraRig.Instance?.SetZoom(on ? pullBack : 1f);
            CameraRig.Instance?.SetFightFocus(on ? focus : null, on ? lean : 0f);
        }

        // Its chest in the camera's view.
        bool OnScreen()
        {
            var cam = Camera.main;
            if (cam == null)
                return true;
            Vector3 v = cam.WorldToViewportPoint(transform.position + Vector3.up * eyeHeight * 0.8f);
            return v.z > 0f && v.x > 0.05f && v.x < 0.95f && v.y > 0.05f && v.y < 0.95f;
        }

        public override void Reform()
        {
            StopAllCoroutines();
            tearing = false;
            Free = false;
            slam.maxLunge = heldSlamLunge;
            last = beforeLast = null;
            SetCarried(false);
            transform.SetPositionAndRotation(home, homeRotation);
            base.Reform();
            BossFight.End(this);
            if (fightOn && arenaRadius > 0f)
                Frame(false);
            fightOn = named = false;
        }
    }
}
