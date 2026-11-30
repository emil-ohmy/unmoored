using System.Collections.Generic;
using UnityEngine;

namespace MyGame
{
    // The Hold, That Would Not Let Go: the Hold's (easy, first) Boss (docs/brief.md). At the way out, the cave itself won't
    // let you go: a great face in the chamber's north wall, high up, and two enormous hands on long arms either side of it.
    // Rooted: a fight of patterns.
    //   Dormant till you come into its chamber; then it wakes (the face swells out, the hands tear free).
    //   The hands: one rears up (the tell) and slams down where you stand (its arm turned at the shoulder to aim); after a
    //     slam it lies stunned on the floor a while: strike it then (it hurts the whole). Or one is drawn out low and swept
    //     across the floor (vault it, or dodge). Wound a hand enough and it withdraws into the wall a while; with both
    //     withdrawn, the face sags down into reach: strike it (it takes harm doubly), until it heaves itself up and the
    //     hands tear out again.
    //   At half, the face joins (a roar first): it draws breath and the cave's breath gusts you back; close under it, it
    //     bites down at you; the hands quicker.
    //   Beaten, it lets go: the face sags to the floor, its mouth opening on the way out (the tunnel behind it, blocked till
    //     then), and the hands sink back into the stone.
    // Its clips play on layers at once: the body (0: Dormant, Wake, Idle, Roar, Death), the face (1), each arm (2, 3); a
    // layer above Idle overrides only the bones its clip keys.
    public sealed class TheHoldWall : MonoBehaviour, IBoss, IBossParts, IBossPhaseIntro
    {
        public string title = "The Hold";
        public string epithet = "That Would Not Let Go";
        public string farewell = "LET GO";
        public string farewellLine = "It held on as long as it could.";
        public AudioClip[] music;

        [Header("Its parts and its place")]
        public HoldPart handL, handR, face;
        public Transform shoulderL, shoulderR, boneHandL, boneHandR, boneFace;
        public Vector3 arenaCentre;
        public float arenaRadius = 8.5f;
        public Collider wayOut;               // the tunnel behind its face, blocked till it's beaten
        [Tooltip("The generated Hold (the_hold_gen): its first form's body, and its turned form's (shown from halfway through the turn)")]
        public Renderer[] firstBody = new Renderer[0];
        public Renderer[] turnedBody = new Renderer[0];
        [Tooltip("The generated Hold stands before the way out: beaten, it crumbles back into the wall and the tunnel shows")]
        public bool crumbles;
        public float crumbleAfter = 2.2f, crumbleTime = 2.8f, crumbleDepth = 7f;
        // While it sleeps (or once it's gone), its arms lie withdrawn 8 m and more back in the rock: where a level's way
        // runs close behind its wall they'd show through the rock's top. Beyond this (from its chamber's middle) they're
        // folded away to nothing; 0: never.
        public float armsHiddenBeyond;
        public float namedAfter = 1.6f; // (its name comes up this long into its waking: once its face has formed)
        public float wakeInset;          // (it wakes this far inside its arena's edge: a step past the way in)
        public SwingTrail[] trails;           // its hands' swipes, each for its own blows (SlamL, SweepR...)

        [Header("Its numbers (first Boss: forgiving)")]
        public float maxHealth = 320f;        // (about two dozen blows of the oar: half of them doubled on the face)
        public float handWound = 56f;         // a hand struck this much (four blows: one stun's worth): it withdraws
        public float withdrawnFor = 12f;
        public float stunnedFor = 3f;
        public float saggedFor = 5f;
        public float faceVulnerability = 2f;
        public float idleVulnerability = 0.5f; // a hand struck hanging idle between blows: half (stunned after a slam: whole)
        public float slamDraw = 1.2f, slamTime = 0.4f, slamRecover = 1.0f, slamImpactAt = 0.55f;
        public float sweepDraw = 0.9f, sweepTime = 0.6f, sweepRecover = 0.8f;
        public float breathDraw = 1.2f, breathTime = 1.5f, breathRecover = 0.8f;
        public float biteDraw = 0.8f, biteTime = 0.5f, biteRecover = 0.8f;
        public float restBetween = 1.4f;      // between one attack and the next (phase two: less)
        public float lateQuicker = 0.75f;     // phase two: tells and rests this much as long
        public float slamDamage = 22f, slamRadius = 1.9f, sweepDamage = 14f, biteDamage = 26f, breathPush = 9f;
        public float inFront = 2f;            // its parts' places on the floor at least this far out from the wall
        public float aimLimit = 55f;          // how far an arm turns at the shoulder to aim a slam
        public float pullBack = 1.6f;        // the camera drawn back while it fights (its face is high in the wall)...
        public float lean = 0.58f;             // ...and leaning towards the wall (the floor before it), to have its face in view

        [Header("The turn (phase two: survive it)")]
        // At half it turns itself inside out (the user's direction, 2026-11-17): the face shrinks back into the stone and
        // a great hand grows out of the hollow where it was; the hands shrink away and a head swells at each arm's end.
        // Then it can't stop: head-first slams at you one after another, a head swept along the floor, the great hand
        // smashing down before the wall. Every time a head strikes the stone it hurts itself; nothing you strike does.
        public Transform boneFaceHand, boneHeadL, boneHeadR;
        public float turnFor = 4.5f;      // (as long as its scream: the_hold_scream.py)
        // Its scream as it turns (the user's, 2026-11-18): the moment the blow lands, everything stops dead, a breath;
        // then it screams on and on in surges, and you can't move for it (braced behind the oar); the cave shakes and
        // the pad shakes with each surge; rings of it burst from its mouth.
        public float screamFreeze = 0.45f;
        public static readonly float[] ScreamSurges = { 0f, 1.15f, 2.3f, 3.3f }; // (the_hold_scream.py's SURGES)
        public AudioClip[] screamSound;
        public AudioClip turnMusic; // the build-up under its scream (music_the_hold_rise), into phase two's music
        public AudioClip PhaseIntro(int phase) => phase == 2 ? turnMusic : null;
        public float headSlamHurt = 16f;  // a head-first slam on the stone: what it takes from itself (about ten of them)
        public float headSweepHurt = 8f;  // a head dragged along the floor
        public float frenzyGap = 0.9f;    // turned: between one blow starting and the next (an arm still busy, the other goes)
        public float headDazed = 0.6f;    // a head after it's struck the stone, before it rises again
        public float smashDraw = 1.1f, smashTime = 0.35f, smashRecover = 1.0f, smashDamage = 22f, smashRadius = 2.3f;
        public float smashReach = 3.4f;   // the great hand's fingertips, from its wrist
        // Turned, it must reach you anywhere in its chamber (standing back, you'd wait while it broke itself): the arms
        // push further out of the wall as a head rears (their roots run 3.5 m back into the rock), and the great hand
        // lunges out of its hollow. (Stretching the forearms like tar was tried: at full reach it looked wrong, the
        // user's play-test 2026-11-17; the chamber was made smaller instead, so this is enough.)
        public float headReach = 4.7f;    // a slam's natural reach (the wrist, from the shoulder, on the floor: the_hold.py's SLAM_AT)
        public float maxSlide = 2.5f;     // an arm pushed out of the wall at most this far
        public float slideSpeed = 5f;     // metres a second, out and back
        public float maxLunge = 3f;       // the great hand, out of its hollow at most this far
        public float maxStretch = 1f;     // (the forearms' tar stretch: off)
        // Reach gained on the floor per forearm-length of stretch: at the blow the forearm points steeply down, so only
        // part of it reaches out (measured: ~1.6 m). Corrected after each blow from where the head really came down.
        public float reachPerStretch = 1.6f;
        public float stretchSpeed = 8f;   // how fast it draws out and back (lengths a second: a snap, within the wind-up)

        [Header("Sounds")]
        public AudioClip[] turnSound, headHitSound;
        public AudioClip[] wakeSound, slamDrawSound, slamSound, sweepSound, withdrawSound, returnSound, breathSound, biteSound,
                           hurtSound, roarSound, deathSound;

        public string Title => title;
        public string Epithet => epithet;
        public bool IsAlive => health > 0f;
        public float HealthFraction => Mathf.Clamp01(health / maxHealth);
        public float[] PhaseMarks => new[] { 0.5f };
        public int Phase => HealthFraction <= 0.5f ? 2 : 1;
        public AudioClip[] Music => music;
        public string Farewell => farewell;
        public string FarewellLine => farewellLine;
        public IReadOnlyList<(string name, float fraction)> Parts { get { parts.Clear(); parts.Add((title, HealthFraction)); return parts; } }
        public bool Owns(Soured soured) => soured == handL || soured == handR || soured == face;

        public enum Mood { Dormant, Waking, Fighting, Dying, Gone }
        public Mood State { get; private set; } = Mood.Dormant;
        public bool Withdrawn(bool left) => (left ? withdrawnL : withdrawnR) > Time.time;
        public bool Stunned(bool left) => (left ? handL : handR).Open;
        public bool Sagged => face != null && face.Open;
        public int Slams { get; private set; }  // (tests)
        public int Sweeps { get; private set; } // (tests)
        public bool Turned { get; private set; }          // inside out (phase two)
        public bool Turning => turning;
        public float TurnedBy => turnK;                   // (tests) 0 as it was .. 1 turned
        public int SelfBlows { get; private set; }        // (tests) times it's struck itself on the stone
        public int Smashes { get; private set; }          // (tests)

        static readonly HashSet<string> FaceClips = new HashSet<string>
            { "BreathDraw", "Breath", "BreathRecover", "BiteDraw", "Bite", "BiteRecover", "Sag", "Sagged", "Rise" };
        readonly List<(string, float)> parts = new List<(string, float)>();
        readonly Dictionary<string, string> names = new Dictionary<string, string>();
        Animation anim;
        Apprentice target;
        float health, nextAttack, withdrawnL, withdrawnR, woundL, woundR;
        float aimL, aimR;             // degrees the arm's turned at the shoulder (to aim a slam)
        float turnK;                  // how far turned inside out (0..1): the parts' scales follow it
        bool turning;
        float smashAngle; Vector3 smashOffset; // the great hand's pose over the clip's (raised, smashed down)
        float stretchL = 1f, stretchR = 1f, wantStretchL = 1f, wantStretchR = 1f;
        float slideL, slideR, wantSlideL, wantSlideR, lunge;
        public float Slide(bool left) => left ? slideL : slideR; // (tests)
        Vector3? aimPointL, aimPointR; // turned: where a slam's aimed (the stretched arm turned to come down there)
        Transform foreL, foreR;
        int stretchAxisL = 1, stretchAxisR = 1;
        Vector3 headInForeL, headInForeR; Quaternion headTurnL, headTurnR;
        float foreLength = 3f;
        public float Stretch(bool left) => left ? stretchL : stretchR; // (tests)
        bool busyL, busyR, busyFace, roared, defeated, framed;
        SkinnedMeshRenderer[] skins; MaterialPropertyBlock flashBlock; float flashUntil; bool flashOn;
        public float flashFor = 0.12f;
        public Color flashColour = new Color(0.55f, 0.5f, 0.6f, 1f); // (a blow landing: its skin lit pale for a moment)
        public int Wounds { get; private set; } // (tests) blows landed that harmed it
        public float ScreamLoud { get; private set; } // (tests) how loud its scream is now (0: not screaming)

        void Awake()
        {
            health = maxHealth;
            anim = GetComponentInChildren<Animation>();
            foreach (AnimationState s in anim)
            {
                int bar = s.name.LastIndexOf('|');
                string clip = bar >= 0 ? s.name.Substring(bar + 1) : s.name;
                names[clip] = s.name;
                // Each clip only on its own bones (the exporter bakes every bone into every clip): the face's on the
                // face, an arm's on its shoulder; the body's (Dormant, Wake, Idle, Roar, Death) on everything.
                if (FaceClips.Contains(clip) && boneFace != null)
                    s.AddMixingTransform(boneFace, true);
                else if (clip.EndsWith("L") && clip != "Idle" && shoulderL != null && !FaceClips.Contains(clip))
                    s.AddMixingTransform(shoulderL, true);
                else if (clip.EndsWith("R") && clip != "Roar" && shoulderR != null && !FaceClips.Contains(clip))
                    s.AddMixingTransform(shoulderR, true);
            }
            Soured.Struck += OnStruck;
            skins = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            flashBlock = new MaterialPropertyBlock();
        }

        void OnDestroy() => Soured.Struck -= OnStruck;

        void Start()
        {
            target = FindAnyObjectByType<Apprentice>();
            // The heads, off the forearms: placed at the (stretched) wrist each frame, so they don't stretch with the arm.
            SetUpStretch(true);
            SetUpStretch(false);
            Layer("Dormant", 0, loop: true);
            if (face != null)
                face.Reformed += Sleep; // (a Rest)
        }

        void SetUpStretch(bool left)
        {
            var head = left ? boneHeadL : boneHeadR;
            var hand = left ? boneHandL : boneHandR;
            var shoulder = left ? shoulderL : shoulderR;
            if (head == null || hand == null || shoulder == null || hand.parent == null)
                return;
            var fore = hand.parent;
            Vector3 along = fore.InverseTransformPoint(hand.position); // (the forearm's length, in its own frame)
            int axis = Mathf.Abs(along.x) > Mathf.Abs(along.y) ? (Mathf.Abs(along.x) > Mathf.Abs(along.z) ? 0 : 2) : (Mathf.Abs(along.y) > Mathf.Abs(along.z) ? 1 : 2);
            foreLength = (hand.position - fore.position).magnitude;
            Vector3 headIn = fore.InverseTransformPoint(head.position);
            Quaternion turn = Quaternion.Inverse(fore.rotation) * head.rotation;
            head.SetParent(shoulder, true);
            if (left) { foreL = fore; stretchAxisL = axis; headInForeL = headIn; headTurnL = turn; }
            else { foreR = fore; stretchAxisR = axis; headInForeR = headIn; headTurnR = turn; }
        }

        // The forearm drawn out along its length (after the clip), and the head where its wrist now is.
        void StretchArm(bool left)
        {
            var fore = left ? foreL : foreR;
            var head = left ? boneHeadL : boneHeadR;
            if (fore == null || head == null)
                return;
            float want = left ? wantStretchL : wantStretchR;
            float now = Mathf.MoveTowards(left ? stretchL : stretchR, want, stretchSpeed * Time.deltaTime);
            if (left) stretchL = now; else stretchR = now;
            Vector3 scale = Vector3.one;
            scale[left ? stretchAxisL : stretchAxisR] = now;
            fore.localScale = scale;
            // Stretched, the forearm's own sideways lean (the elbow's bow) would carry the head off line: turn the arm at
            // its shoulder so the wrist comes down along the line it aimed.
            var aimAt = left ? aimPointL : aimPointR;
            var shoulder = left ? shoulderL : shoulderR;
            var hand = left ? boneHandL : boneHandR;
            if (aimAt.HasValue && now > 1.05f && shoulder != null && hand != null)
            {
                Vector3 toAim = Flat(aimAt.Value - shoulder.position), got = Flat(hand.position - shoulder.position);
                if (toAim.sqrMagnitude > 0.01f && got.sqrMagnitude > 0.01f)
                    shoulder.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(got, toAim, Vector3.up), Vector3.up) * shoulder.rotation;
            }
            head.SetPositionAndRotation(fore.TransformPoint(left ? headInForeL : headInForeR), fore.rotation * (left ? headTurnL : headTurnR));
        }

        // How far to push an arm out of the wall to bring its head down at `at`: along the wall's out, till the natural
        // reach (turned at the shoulder) meets it.
        float SlideFor(bool left, Vector3 at)
        {
            Vector3 outward = Flat(transform.forward).normalized;
            Vector3 v = Flat(at - (left ? shoulderL : shoulderR).position);
            float along = Vector3.Dot(v, outward), across = (v - outward * along).magnitude;
            float reach = Mathf.Sqrt(Mathf.Max(0f, headReach * headReach - across * across));
            return Mathf.Clamp(along - reach, 0f, maxSlide);
        }

        // How far to stretch to bring a head down at `at`: its natural reach and the rest from the forearm.
        float StretchFor(bool left, Vector3 at)
        {
            float d = Flat(at - (left ? shoulderL : shoulderR).position).magnitude;
            return Mathf.Clamp(1f + (d - headReach) / Mathf.Max(0.5f, reachPerStretch), 1f, maxStretch);
        }

        // ---- its clips, on layers

        AnimationState Layer(string clip, int layer, bool loop = false, float duration = 0f, float fade = 0.25f)
        {
            if (!names.TryGetValue(clip, out var full))
                return null;
            var s = anim[full];
            s.layer = layer;
            s.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
            s.speed = !loop && duration > 0f ? s.length / duration : 1f;
            s.time = 0f;
            anim.CrossFade(full, fade, PlayMode.StopSameLayer);
            return s;
        }

        // A layer let go: its bones back to the body's clip.
        void Release(int layer, float fade = 0.3f)
        {
            foreach (AnimationState s in anim)
                if (s.layer == layer && s.enabled)
                    anim.Blend(s.name, 0f, fade);
        }

        // ---- every frame

        void Update()
        {
            if (target == null || State == Mood.Gone)
                return;
            if (State == Mood.Dormant)
            {
                if (target.IsAlive && In(target.transform.position, -wakeInset))
                    StartCoroutine(Wake());
                return;
            }
            bool there = target.IsAlive && In(target.transform.position, 4f);
            bool on = State == Mood.Fighting && there;
            if (on)
                BossFight.Begin(this);
            else if (State == Mood.Fighting)
                BossFight.End(this);
            bool frame = (State == Mood.Fighting || State == Mood.Waking) && there; // (the camera on it as it wakes, too)
            if (frame != framed && State != Mood.Dying)
                Frame(frame);
            if (State != Mood.Fighting)
                return;

            // Turned (or turning): the frenzy, and nothing else.
            if (turning || Turned)
            {
                if (Turned && Time.time >= nextAttack && target.IsAlive && On(target.transform.position))
                    ChooseTurned();
                return;
            }
            // Its hands back out of the wall, in time; the face up again when they are.
            if (!busyL && withdrawnL > 0f && Time.time >= withdrawnL)
                StartCoroutine(Return(true));
            if (!busyR && withdrawnR > 0f && Time.time >= withdrawnR)
                StartCoroutine(Return(false));
            if (!busyFace && withdrawnL > Time.time && withdrawnR > Time.time && !Sagged)
                StartCoroutine(Sag());

            // The phase change: it turns itself inside out (whatever it was doing: it stops).
            if (Phase == 2 && !roared)
            {
                roared = true;
                StopAllCoroutines();
                StartCoroutine(Turn());
                return;
            }

            if (Time.time >= nextAttack && target.IsAlive && On(target.transform.position))
                Choose();
        }

        void LateUpdate()
        {
            // Each arm turned at its shoulder (after the clip has posed it), to aim a slam; the parts on the floor under
            // their bones.
            if (shoulderL != null)
                shoulderL.rotation = Quaternion.AngleAxis(aimL, Vector3.up) * shoulderL.rotation;
            if (shoulderR != null)
                shoulderR.rotation = Quaternion.AngleAxis(aimR, Vector3.up) * shoulderR.rotation;
            // Turned: an arm pushed further out of the wall to reach you.
            Vector3 outward = Flat(transform.forward).normalized;
            slideL = Mathf.MoveTowards(slideL, wantSlideL, slideSpeed * Time.deltaTime);
            slideR = Mathf.MoveTowards(slideR, wantSlideR, slideSpeed * Time.deltaTime);
            if (shoulderL != null && slideL > 0f)
                shoulderL.position += outward * slideL;
            if (shoulderR != null && slideR > 0f)
                shoulderR.position += outward * slideR;
            // Lock-on can choose a hand while it's out of the wall, the face while it fights (struck only when in reach).
            bool fighting = State == Mood.Fighting && !turning && !Turned; // (turned: nothing to strike)
            if (handL != null) handL.Out = fighting && withdrawnL <= Time.time && !withdrawingL;
            if (handR != null) handR.Out = fighting && withdrawnR <= Time.time && !withdrawingR;
            if (face != null) face.Out = fighting;
            // A hand hanging idle (out, not busy at a blow, not lying stunned) can be struck, for less.
            if (handL != null) handL.Idle = fighting && handL.Out && !busyL && !handL.Open;
            if (handR != null) handR.Idle = fighting && handR.Out && !busyR && !handR.Open;
            UpdateFlash();
            if (handL != null && boneHandL != null) handL.Follow(OnFloor(boneHandL.position));
            if (handR != null && boneHandR != null) handR.Follow(OnFloor(boneHandR.position));
            if (face != null && boneFace != null) face.Follow(OnFloor(boneFace.position));
            StretchArm(true);
            StretchArm(false);
            TurnPose();
            if (armsHiddenBeyond > 0f && shoulderL != null && shoulderR != null)
            {
                if (shoulderScale == Vector3.zero)
                    shoulderScale = shoulderL.localScale;
                bool hide = (State == Mood.Dormant || State == Mood.Gone)
                            && (target == null || Flat(target.transform.position - arenaCentre).magnitude > armsHiddenBeyond);
                ArmsHidden = hide;
                shoulderL.localScale = shoulderR.localScale = hide ? Vector3.zero : shoulderScale;
            }
        }

        Vector3 shoulderScale;
        public bool ArmsHidden { get; private set; } // (tests)
        public bool Framed => framed;                // (tests: the camera turned to it)

        // A part's place: on the floor under its bone, but never back in the wall (where lock-on and the camera would lose it).
        Vector3 OnFloor(Vector3 bone)
        {
            Vector3 p = new Vector3(bone.x, arenaCentre.y, bone.z), out_ = Flat(transform.forward).normalized;
            float d = Vector3.Dot(p - transform.position, out_);
            return d < inFront ? p + out_ * (inFront - d) : p;
        }

        bool In(Vector3 p, float more = 0f) => Flat(p - arenaCentre).magnitude < arenaRadius + more && Mathf.Abs(p.y - arenaCentre.y) < 2.5f;
        bool On(Vector3 p) => In(p);
        float Quick => Phase >= 2 ? lateQuicker : 1f;

        // ---- what it does next

        void Choose()
        {
            Vector3 to = target.transform.position;
            float toWall = Flat(to - transform.position).magnitude;
            var options = new List<System.Func<System.Collections.IEnumerator>>();
            bool left = Flat(to - shoulderL.position).magnitude < Flat(to - shoulderR.position).magnitude;
            bool canL = !busyL && withdrawnL < Time.time && !handL.Open, canR = !busyR && withdrawnR < Time.time && !handR.Open;
            if ((left ? canL : canR))
                options.Add(() => Slam(left));
            else if (canL || canR)
                options.Add(() => Slam(canL));
            // (with one hand back in the wall the other only slams: it lies stunned after, so you always get your chance at it)
            bool oneGone = withdrawnL > Time.time || withdrawnR > Time.time;
            if ((canL || canR) && toWall > 3f && !oneGone)
                options.Add(() => Sweep(canR ? false : true));
            if (Phase >= 2 && !busyFace && !Sagged)
            {
                if (toWall < 4.5f)
                    options.Add(Bite);
                else
                    options.Add(Breath);
            }
            if (options.Count == 0)
                return;
            nextAttack = float.MaxValue; // (set again as the attack ends)
            StartCoroutine(options[Random.Range(0, options.Count)]());
        }

        // Turned: it can't stop. The nearer free arm slams its head down at you; now and then a head is swept low; the
        // great hand smashes down before the wall when you're there. A new blow every frenzyGap, whatever's still busy.
        void ChooseTurned()
        {
            Vector3 to = target.transform.position;
            float toWall = Flat(to - transform.position).magnitude;
            bool left = Flat(to - shoulderL.position).magnitude < Flat(to - shoulderR.position).magnitude;
            var options = new List<System.Func<System.Collections.IEnumerator>>();
            if (left ? !busyL : !busyR)
                options.Add(() => Slam(left));
            else if (!busyL || !busyR)
                options.Add(() => Slam(!busyL));
            if ((!busyL || !busyR) && toWall > 3f && Random.value < 0.3f)
                options.Add(() => Sweep(!busyL));
            if (!busyFace)
            {
                options.Add(Smash);
                options.Add(Smash); // (often: it's the one in the middle)
            }
            if (options.Count == 0)
                return;
            nextAttack = Time.time + frenzyGap + Random.Range(0f, 0.3f);
            StartCoroutine(options[Random.Range(0, options.Count)]());
        }

        // Inside out: everything stops; a roar; over turnFor the face shrinks back into the stone as the great hand grows
        // out of the hollow, and the hands shrink away as the heads swell (a shudder through it all); then the frenzy.
        System.Collections.IEnumerator Turn()
        {
            turning = true;
            busyFace = busyL = busyR = true;
            handL.Open = handR.Open = face.Open = false;
            withdrawnL = withdrawnR = 0f;
            withdrawingL = withdrawingR = false;
            woundL = woundR = 0f;
            foreach (var trail in trails ?? new SwingTrail[0])
                if (trail != null) trail.Emitting = false;
            for (int layer = 1; layer <= 3; layer++)
                Release(layer, 0.3f);
            if (screamSound != null && screamSound.Length > 0)
                Sfx.Instance?.Attack(screamSound, boneFace.position, 1f, "the_hold_scream", 1f);
            else
                Sfx.Instance?.Attack(roarSound, boneFace.position, 1f, "the_hold_roar");
            Sfx.Instance?.Attack(turnSound, boneFace.position, 1f, "the_hold_turn");
            HitStop.Trigger(screamFreeze); // (stopped dead: the scream begins in the stillness)
            if (target != null)
                target.Cower(turnFor + 1f); // (released as it ends: StopCowering)
            Layer("Roar", 0, duration: turnFor, fade: 0.2f);
            bool tore = false;
            int surge = 0;
            float nextRing = 0f, began = HitStop.Clock;
            for (float t = 0f; t < turnFor; t += Time.deltaTime)
            {
                // The scream: each surge a hard jolt and a burst of rings; between, it keeps shaking and ringing out.
                // (Its sound isn't held by the freeze: its surges are kept in step by the real clock, not the game's.)
                float heard = HitStop.Clock - began, sinceSurge = 99f;
                while (surge < ScreamSurges.Length && heard >= ScreamSurges[surge])
                    surge++;
                if (surge > 0)
                    sinceSurge = heard - ScreamSurges[surge - 1];
                float loud = Mathf.Clamp01(1f - sinceSurge / 1.1f * 0.45f) * Mathf.Clamp01((turnFor - t) / 0.3f);
                ScreamLoud = loud;
                CameraRig.Instance?.Shake(0.08f + 0.22f * loud + (sinceSurge < 0.15f ? 0.25f : 0f));
                Rumble.Set(0.35f + 0.55f * loud, 0.15f + 0.6f * loud);
                if (heard >= nextRing)
                {
                    nextRing = heard + (sinceSurge < 0.4f ? 0.12f : 0.22f);
                    Vector3 mouth = boneFace.position + Flat(transform.forward).normalized * 0.8f;
                    Effects.Instance?.ScreamRing(mouth, 9f + 7f * loud, 0.35f + 0.65f * loud);
                }
                aimL = Mathf.MoveTowardsAngle(aimL, 0f, 90f * Time.deltaTime);
                aimR = Mathf.MoveTowardsAngle(aimR, 0f, 90f * Time.deltaTime);
                turnK = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.4f) / (turnFor - 0.8f)));
                if (!tore && turnK > 0.4f)
                {
                    tore = true; // (the stone gives as they tear through)
                    CameraRig.Instance?.Shake(0.4f);
                    Effects.Instance?.Rubble(Flat(boneFace.position) + Vector3.up * arenaCentre.y + Flat(transform.forward).normalized * 2f, 2f);
                    Effects.Instance?.Rubble(Flat(boneHandL.position) + Vector3.up * arenaCentre.y, 1.2f);
                    Effects.Instance?.Rubble(Flat(boneHandR.position) + Vector3.up * arenaCentre.y, 1.2f);
                }
                yield return null;
            }
            turnK = 1f;
            ScreamLoud = 0f;
            Rumble.Stop();
            target?.StopCowering();
            Turned = true;
            turning = false;
            Layer("Idle", 0, loop: true, fade: 0.3f);
            busyFace = busyL = busyR = false;
            nextAttack = Time.time + 0.6f;
        }

        // The great hand where the face was: it rears up and back (the tell), then smashes down flat before the wall.
        System.Collections.IEnumerator Smash()
        {
            busyFace = true;
            // (it lunges out of its hollow as far as it must to come down on you: its fingers' natural reach is ~4.5 m out)
            lunge = Mathf.Clamp(Flat(target.transform.position - transform.position).magnitude - 4.5f, 0f, maxLunge);
            for (float t = 0f; t < smashDraw * Quick; t += Time.deltaTime)
            {
                float u = Mathf.SmoothStep(0f, 1f, t / (smashDraw * Quick));
                smashAngle = 75f * u;
                smashOffset = Vector3.up * 0.7f * u;
                yield return null;
            }
            Vector3 outward = Flat(transform.forward).normalized;
            Trail("Smash", true);
            for (float t = 0f; t < smashTime; t += Time.deltaTime)
            {
                float u = t / smashTime;
                u *= u; // (faster and faster)
                smashAngle = Mathf.Lerp(75f, 32f, u);
                smashOffset = Vector3.Lerp(Vector3.up * 0.7f, Vector3.down * 2.5f + outward * (1.0f + lunge), u);
                yield return null;
            }
            smashAngle = 32f;
            smashOffset = Vector3.down * 2.5f + outward * (1.0f + lunge);
            Trail("Smash", false);
            yield return null; // (posed there: where its fingers are)
            Vector3 at = SmashPoint();
            Smashes++;
            Sfx.Instance?.Attack(slamSound, at, 1f, "the_hold_smash", 0.8f);
            CameraRig.Instance?.Shake(0.35f);
            Effects.Instance?.Rubble(at, 2f);
            if (target.IsAlive && Flat(target.transform.position - at).magnitude < smashRadius && !target.Airborne)
                target.TakeHit(smashDamage, Flat(target.transform.position - transform.position).normalized * 7f, face);
            yield return new WaitForSeconds(0.5f);
            Vector3 down = smashOffset;
            for (float t = 0f; t < smashRecover; t += Time.deltaTime)
            {
                float u = Mathf.SmoothStep(0f, 1f, t / smashRecover);
                smashAngle = Mathf.Lerp(32f, 0f, u);
                smashOffset = Vector3.Lerp(down, Vector3.zero, u);
                yield return null;
            }
            smashAngle = 0f;
            smashOffset = Vector3.zero;
            busyFace = false;
        }

        // Where the great hand's fingers come down: out from its wrist along the hand, on the floor.
        public Vector3 SmashPoint()
        {
            Vector3 along = Quaternion.AngleAxis(smashAngle, SmashAxis) * Vector3.down;
            return Flat(boneFaceHand.position + along * smashReach) + Vector3.up * arenaCentre.y;
        }

        Vector3 SmashAxis => Vector3.Cross(Vector3.down, Flat(transform.forward).normalized).normalized; // (down swung out, from the wall)

        // The turn's scales (after the clips: they key every bone's scale at 1) and the great hand's pose.
        void TurnPose()
        {
            float k = turnK, shudder = 1f + 0.22f * Mathf.Sin(Time.time * 37f) * Mathf.Sin(Time.time * 13f) * 4f * k * (1f - k);
            Vector3 Size(float v) => Vector3.one * Mathf.Max(0.0001f, v);
            if (boneFace != null) boneFace.localScale = Size((1f - k) * shudder);
            if (boneHandL != null) boneHandL.localScale = Size((1f - k) * shudder);
            if (boneHandR != null) boneHandR.localScale = Size((1f - k) * shudder);
            if (boneFaceHand != null)
            {
                boneFaceHand.localScale = Size(k * shudder);
                if (smashAngle != 0f || smashOffset != Vector3.zero)
                {
                    boneFaceHand.rotation = Quaternion.AngleAxis(smashAngle, SmashAxis) * boneFaceHand.rotation;
                    boneFaceHand.position += smashOffset;
                }
            }
            if (boneHeadL != null) boneHeadL.localScale = Size(k * shudder);
            if (boneHeadR != null) boneHeadR.localScale = Size(k * shudder);
            // (the generated Hold: its turned body in place of its first from halfway, the scales growing it the rest)
            if (turnedBody.Length > 0 && !crumbled)
            {
                bool turnedNow = k >= 0.5f;
                foreach (var r in firstBody) if (r != null) r.enabled = !turnedNow;
                foreach (var r in turnedBody) if (r != null) r.enabled = turnedNow;
            }
        }

        bool crumbled;
        public bool Crumbled => crumbled; // (tests)

        // Beaten, the generated Hold crumbles: it shudders, and sinks back into the rock it came out of, rubble pouring
        // off it, till it's gone; the tunnel it stood before is open.
        System.Collections.IEnumerator Crumble()
        {
            Vector3 from = transform.position, into = -Flat(transform.forward).normalized;
            float nextRubble = 0f;
            Sfx.Instance?.Attack(turnSound, boneFace.position, 1f, "the_hold_turn", 0.7f);
            for (float t = 0f; t < crumbleTime; t += Time.deltaTime)
            {
                float u = Mathf.SmoothStep(0f, 1f, t / crumbleTime);
                Vector3 shake = new Vector3(Mathf.Sin(t * 41f), 0f, Mathf.Sin(t * 33f)) * 0.06f * (1f - u);
                transform.position = from + into * crumbleDepth * u + Vector3.down * 1.5f * u * u + shake;
                CameraRig.Instance?.Shake(0.12f * (1f - u));
                Rumble.Set(0.4f * (1f - u), 0.3f * (1f - u));
                if (t >= nextRubble)
                {
                    nextRubble = t + 0.25f;
                    Effects.Instance?.Rubble(Flat(from) + Vector3.up * arenaCentre.y + Flat(transform.forward).normalized * 1.5f
                                             + Vector3.Cross(Vector3.up, transform.forward).normalized * Random.Range(-3f, 3f), 1.5f);
                }
                yield return null;
            }
            Rumble.Stop();
            foreach (var r in GetComponentsInChildren<Renderer>())
                r.enabled = false;
            crumbled = true;
            transform.position = from;
        }

        // Its own blow on the stone (a head, turned): it hurts itself. (Public: the tests bring it to a phase with it.)
        public void Harm(float amount)
        {
            if (!IsAlive || amount <= 0f)
                return;
            health = Mathf.Max(0f, health - amount);
            if (!Turned && !turning && health <= maxHealth * 0.5f)
                health = maxHealth * 0.5f; // (not past half before it's turned: the turn always comes)
            if (health <= 0f)
            {
                StopAllCoroutines();
                StartCoroutine(Die());
            }
        }

        System.Collections.IEnumerator Wake()
        {
            State = Mood.Waking;
            Frame(true);
            Sfx.Instance?.Attack(wakeSound, transform.position + Vector3.up * 4f, 1f, "the_hold_wake");
            CameraRig.Instance?.Shake(0.25f);
            Layer("Wake", 0, duration: 4f, fade: 0.1f);
            // Its name (and its bar, its music) once there's something to see: the camera turned to the wall, the face
            // swelled out of the stone.
            yield return new WaitForSeconds(namedAfter);
            if (State == Mood.Waking)
                BossFight.Begin(this);
            yield return new WaitForSeconds(4f - namedAfter);
            Layer("Idle", 0, loop: true, fade: 0.3f);
            State = Mood.Fighting;
            nextAttack = Time.time + 1f;
        }

        System.Collections.IEnumerator Slam(bool left)
        {
            string side = left ? "L" : "R";
            SetBusy(left, true);
            int layer = left ? 2 : 3;
            Sfx.Instance?.Attack(slamDrawSound, (left ? shoulderL : shoulderR).position, 1f, "the_hold_slam_draw");
            Layer("SlamDraw" + side, layer, duration: slamDraw * Quick, fade: 0.2f);
            // Aimed at you as it rears (it follows you most of the draw, then commits).
            float draw = slamDraw * Quick;
            for (float t = 0f; t < draw; t += Time.deltaTime)
            {
                if (t < draw * 0.75f)
                {
                    Aim(left, target.transform.position);
                    if (Turned) // (its arm drawn out like tar, to reach you where you are)
                    {
                        if (left) wantSlideL = SlideFor(true, target.transform.position);
                        else wantSlideR = SlideFor(false, target.transform.position);
                    }
                }
                yield return null;
            }
            bool head = Turned; // (turned: it's a head that comes down)
            Layer("Slam" + side, layer, duration: slamTime, fade: 0.05f);
            Trail((head ? "HeadSlam" : "Slam") + side, true);
            yield return new WaitForSeconds(slamTime * slamImpactAt);
            Trail((head ? "HeadSlam" : "Slam") + side, false);
            // Down: where the hand lands, a blow (a dodge slips it; a block takes it, heavily).
            Vector3 at = Flat((left ? boneHandL : boneHandR).position) + Vector3.up * arenaCentre.y;
            Slams++;
            Sfx.Instance?.Attack(slamSound, at, 1f, "the_hold_slam");
            CameraRig.Instance?.Shake(0.3f);
            Effects.Instance?.Rubble(at, 1.6f);
            if (target.IsAlive && Flat(target.transform.position - at).magnitude < slamRadius && !target.Airborne)
                target.TakeHit(slamDamage, Flat(target.transform.position - at).normalized * 6f, left ? handL : handR);
            if (head)
            {
                // Its own head on the stone: it hurts itself; dazed a moment, then it rises for the next. (And where it came
                // down, for the next reach: how far a stretch of the forearm really carried it.)
                float s = left ? stretchL : stretchR;
                if (s > 1.3f)
                {
                    float seen = (Flat(at - (left ? shoulderL : shoulderR).position).magnitude - headReach) / (s - 1f);
                    reachPerStretch = Mathf.Lerp(reachPerStretch, Mathf.Clamp(seen, 0.6f, 4f), 0.5f);
                }
                SelfBlows++;
                Sfx.Instance?.Attack(headHitSound != null && headHitSound.Length > 0 ? headHitSound : hurtSound, at + Vector3.up, 1f, "the_hold_head_hit");
                Harm(headSlamHurt);
                yield return new WaitForSeconds(slamTime * (1f - slamImpactAt) + headDazed);
                Layer("SlamRecover" + side, layer, duration: slamRecover * 0.7f, fade: 0.15f);
                if (left) wantSlideL = 0f; else wantSlideR = 0f; // (back into the wall as it rises)
                yield return new WaitForSeconds(slamRecover * 0.7f);
                Release(layer);
                yield return EaseAim(left);
                SetBusy(left, false);
                yield break;
            }
            yield return new WaitForSeconds(slamTime * (1f - slamImpactAt));
            // It lies there, stunned: strike it.
            Layer("SlamStunned" + side, layer, loop: true, fade: 0.1f);
            (left ? handL : handR).Open = true;
            float until = Time.time + stunnedFor;
            while (Time.time < until && !(left ? withdrawingL : withdrawingR))
                yield return null;
            (left ? handL : handR).Open = false;
            if (left ? withdrawingL : withdrawingR)
                yield break; // (wounded enough: it's going back into the wall: Withdraw has it)
            Layer("SlamRecover" + side, layer, duration: slamRecover, fade: 0.15f);
            yield return new WaitForSeconds(slamRecover);
            Release(layer);
            yield return EaseAim(left);
            SetBusy(left, false);
            Rest();
        }

        System.Collections.IEnumerator Sweep(bool left)
        {
            string side = left ? "L" : "R";
            SetBusy(left, true);
            int layer = left ? 2 : 3;
            Layer("SweepDraw" + side, layer, duration: sweepDraw * Quick, fade: 0.2f);
            yield return new WaitForSeconds(sweepDraw * Quick);
            Layer("Sweep" + side, layer, duration: sweepTime, fade: 0.05f);
            Sfx.Instance?.Attack(sweepSound, (left ? boneHandL : boneHandR).position, 1f, "the_hold_sweep");
            Trail((Turned ? "HeadSweep" : "Sweep") + side, true);
            // Low along the floor: wherever the hand passes you (not over you in the air), a blow.
            bool struck = false;
            for (float t = 0f; t < sweepTime; t += Time.deltaTime)
            {
                Vector3 hand = (left ? boneHandL : boneHandR).position;
                if (!struck && target.IsAlive && !target.Airborne && Flat(target.transform.position - hand).magnitude < 1.6f
                    && hand.y < arenaCentre.y + 1.2f)
                {
                    struck = true;
                    target.TakeHit(sweepDamage, Flat(target.transform.position - transform.position).normalized * 5f, left ? handL : handR);
                }
                yield return null;
            }
            Trail((Turned ? "HeadSweep" : "Sweep") + side, false);
            Sweeps++;
            if (Turned)
            {
                SelfBlows++;
                Harm(headSweepHurt); // (its head dragged along the stone)
            }
            Layer("SweepRecover" + side, layer, duration: sweepRecover, fade: 0.1f);
            yield return new WaitForSeconds(sweepRecover);
            Release(layer);
            SetBusy(left, false);
            if (!Turned)
                Rest();
        }

        System.Collections.IEnumerator Breath()
        {
            busyFace = true;
            Layer("BreathDraw", 1, duration: breathDraw * Quick, fade: 0.2f);
            yield return new WaitForSeconds(breathDraw * Quick);
            Layer("Breath", 1, duration: breathTime, fade: 0.05f);
            Sfx.Instance?.Attack(breathSound, boneFace.position, 1f, "the_hold_breath");
            // The cave's breath: a gust pushing you back across the chamber (no harm: it's the push that matters), as far
            // as its far side (never out of it).
            for (float t = 0f; t < breathTime * 0.8f; t += Time.deltaTime)
            {
                if (target.IsAlive && In(target.transform.position, -1.5f) && !target.Airborne)
                    target.Wade(0.55f, Flat(target.transform.position - transform.position).normalized * breathPush); // (slowed, and pushed back)
                yield return null;
            }
            yield return new WaitForSeconds(breathTime * 0.2f);
            Layer("BreathRecover", 1, duration: breathRecover, fade: 0.1f);
            yield return new WaitForSeconds(breathRecover);
            Release(1);
            busyFace = false;
            Rest();
        }

        System.Collections.IEnumerator Bite()
        {
            busyFace = true;
            Layer("BiteDraw", 1, duration: biteDraw * Quick, fade: 0.15f);
            yield return new WaitForSeconds(biteDraw * Quick);
            Layer("Bite", 1, duration: biteTime, fade: 0.05f);
            yield return new WaitForSeconds(biteTime * 0.5f - 0.07f);
            Sfx.Instance?.Attack(biteSound, boneFace.position, 1f, "the_hold_bite"); // (its clack 0.07 s in: on the snap)
            yield return new WaitForSeconds(0.07f);
            Vector3 at = Flat(boneFace.position) + Vector3.up * arenaCentre.y;
            if (target.IsAlive && Flat(target.transform.position - at).magnitude < 2.2f)
                target.TakeHit(biteDamage, Flat(target.transform.position - transform.position).normalized * 7f, face);
            yield return new WaitForSeconds(biteTime * 0.5f);
            Layer("BiteRecover", 1, duration: biteRecover, fade: 0.1f);
            yield return new WaitForSeconds(biteRecover);
            Release(1);
            busyFace = false;
            Rest();
        }

        System.Collections.IEnumerator Roar()
        {
            busyFace = busyL = busyR = true;
            Sfx.Instance?.Attack(roarSound, boneFace.position, 1f, "the_hold_roar");
            CameraRig.Instance?.Shake(0.35f);
            Layer("Roar", 0, duration: 1.6f, fade: 0.15f);
            yield return new WaitForSeconds(1.6f);
            Layer("Idle", 0, loop: true, fade: 0.3f);
            busyFace = busyL = busyR = false;
            Rest();
        }

        // ---- wounds

        bool withdrawingL, withdrawingR;

        void OnStruck(Soured s, HitResult result, float dealt)
        {
            if (!IsAlive || result != HitResult.Landed || dealt <= 0f || !Owns(s))
                return;
            if (turning || Turned)
                return; // (inside out: nothing to strike; it breaks itself)
            var part = s as HoldPart;
            bool idle = part != null && part.Idle && !part.Open;
            if (idle)
                dealt *= idleVulnerability;
            float harm = s == face ? dealt * faceVulnerability : dealt;
            Wounded(s, harm);
            if (health - harm <= maxHealth * 0.5f)
                harm = health - maxHealth * 0.5f; // (not past half: the turn always comes, and the rest is its own doing)
            health = Mathf.Max(0f, health - harm);
            Sfx.Instance?.Attack(hurtSound, s.transform.position + Vector3.up, 0.9f, "the_hold_hurt");
            if (health <= 0f)
            {
                StopAllCoroutines(); // (whatever it was doing: it lets go)
                StartCoroutine(Die());
                return;
            }
            if (s == handL && (woundL += dealt) >= handWound)
                StartCoroutine(Withdraw(true));
            else if (s == handR && (woundR += dealt) >= handWound)
                StartCoroutine(Withdraw(false));
        }

        // A blow landing: its skin lit pale for a moment, flakes of it and black ooze burst from where the oar struck.
        void Wounded(Soured s, float harm)
        {
            Wounds++;
            flashUntil = Time.time + flashFor;
            Transform bone = s == face ? boneFace : s == handL ? boneHandL : boneHandR;
            Vector3 at = bone != null ? bone.position : s.transform.position + Vector3.up;
            Vector3 away = target != null ? at - target.transform.position : -transform.forward;
            Effects.Instance?.Wound(at, away, harm >= 20f);
        }

        void UpdateFlash()
        {
            bool on = Time.time < flashUntil;
            if (on == flashOn || skins == null)
                return;
            flashOn = on;
            foreach (var r in skins)
            {
                if (r == null)
                    continue;
                if (on)
                {
                    r.GetPropertyBlock(flashBlock);
                    flashBlock.SetColor("_EmissionColor", flashColour);
                    r.SetPropertyBlock(flashBlock);
                }
                else
                    r.SetPropertyBlock(null);
            }
        }

        System.Collections.IEnumerator Withdraw(bool left)
        {
            if (left ? withdrawingL : withdrawingR)
                yield break;
            if (left) withdrawingL = true; else withdrawingR = true;
            yield return null; // (the slam lets go of it)
            SetBusy(left, true);
            int layer = left ? 2 : 3;
            (left ? handL : handR).Open = false;
            Sfx.Instance?.Attack(withdrawSound, (left ? shoulderL : shoulderR).position, 1f, "the_hold_withdraw");
            Layer("Withdraw" + (left ? "L" : "R"), layer, duration: 1f, fade: 0.15f);
            yield return EaseAim(left);
            yield return new WaitForSeconds(0.8f);
            if (left) { withdrawnL = Time.time + withdrawnFor; woundL = 0f; withdrawingL = false; }
            else { withdrawnR = Time.time + withdrawnFor; woundR = 0f; withdrawingR = false; }
            SetBusy(left, false);
            Rest();
        }

        System.Collections.IEnumerator Return(bool left)
        {
            SetBusy(left, true);
            if (left) withdrawnL = 0f; else withdrawnR = 0f;
            int layer = left ? 2 : 3;
            Sfx.Instance?.Attack(returnSound, (left ? shoulderL : shoulderR).position, 1f, "the_hold_return");
            Layer("Return" + (left ? "L" : "R"), layer, duration: 1.2f, fade: 0.1f);
            yield return new WaitForSeconds(1.2f);
            Release(layer);
            SetBusy(left, false);
        }

        // Both hands in the wall: the face sags down into reach, spent; up again when a hand comes back (or in time).
        System.Collections.IEnumerator Sag()
        {
            busyFace = true;
            Layer("Sag", 1, duration: 1.2f, fade: 0.2f);
            yield return new WaitForSeconds(1.2f);
            Layer("Sagged", 1, loop: true, fade: 0.1f);
            face.Open = true;
            float until = Time.time + saggedFor;
            while (Time.time < until && IsAlive)
                yield return null;
            face.Open = false;
            if (!IsAlive)
                yield break;
            Layer("Rise", 1, duration: 1.2f, fade: 0.1f);
            yield return new WaitForSeconds(1.2f);
            Release(1);
            busyFace = false;
            // (and the hands tear out again, at once)
            if (withdrawnL > 0f) withdrawnL = Time.time;
            if (withdrawnR > 0f) withdrawnR = Time.time;
            Rest();
        }

        System.Collections.IEnumerator Die()
        {
            State = Mood.Dying;
            handL.Open = handR.Open = face.Open = false;
            for (int layer = 1; layer <= 3; layer++)
                Release(layer, 0.4f);
            Layer("Death", 0, duration: 5f, fade: 0.3f);
            Sfx.Instance?.Attack(deathSound, boneFace.position, 1f, "the_hold_death");
            aimL = aimR = 0f;
            smashAngle = 0f;
            smashOffset = Vector3.zero;
            wantStretchL = wantStretchR = 1f;
            wantSlideL = wantSlideR = 0f;
            if (turnK > 0f)
                StartCoroutine(TurnBack()); // (it dies as it was: its face again, its mouth the way out)
            if (!defeated)
            {
                defeated = true;
                BossFight.Defeat(this);
                Frame(true);
                BossFall.Moment(focus, 2.6f); // (the killing blow held, time slowed, the camera closing in on its face)
            }
            if (crumbles)
            {
                yield return new WaitForSeconds(crumbleAfter); // (its fall's moment, then it crumbles away: as long as the old one took to open)
                yield return Crumble();
            }
            else
                yield return new WaitForSeconds(5f);
            if (wayOut != null)
                wayOut.enabled = false; // (its mouth open on the way out; the generated one: crumbled away from before it)
            foreach (var part in new[] { handL, handR, face })
                if (part != null)
                    part.gameObject.SetActive(false); // (where its hands and face were struck: gone, out of the way)
            BossFight.End(this);
            Frame(false);
            State = Mood.Gone;
        }

        System.Collections.IEnumerator TurnBack()
        {
            float from = turnK;
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                turnK = Mathf.Lerp(from, 0f, Mathf.SmoothStep(0f, 1f, t / 1.2f));
                yield return null;
            }
            turnK = 0f;
            Turned = false;
        }

        // ---- helpers

        void Aim(bool left, Vector3 at)
        {
            var shoulder = left ? shoulderL : shoulderR;
            Vector3 straight = transform.forward; // (out of the wall: the way it faces)
            Vector3 to = Flat(at - shoulder.position);
            float want = to.sqrMagnitude > 0.01f ? Mathf.Clamp(Vector3.SignedAngle(Flat(straight).normalized, to.normalized, Vector3.up), -aimLimit, aimLimit) : 0f;
            if (left) aimL = Mathf.MoveTowardsAngle(aimL, want, 90f * Time.deltaTime);
            else aimR = Mathf.MoveTowardsAngle(aimR, want, 90f * Time.deltaTime);
        }

        System.Collections.IEnumerator EaseAim(bool left)
        {
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                if (left) aimL = Mathf.MoveTowardsAngle(aimL, 0f, 120f * Time.deltaTime);
                else aimR = Mathf.MoveTowardsAngle(aimR, 0f, 120f * Time.deltaTime);
                yield return null;
            }
        }

        void SetBusy(bool left, bool on) { if (left) busyL = on; else busyR = on; }

        void Trail(string attack, bool on)
        {
            foreach (var trail in trails ?? new SwingTrail[0])
                if (trail != null && trail.For(attack))
                    trail.Emitting = on;
        }

        public int SwipeSamples { get { int n = 0; foreach (var t in trails ?? new SwingTrail[0]) n += t.Samples; return n; } } // (tests)

        void Rest() => nextAttack = Mathf.Min(nextAttack, Time.time) + restBetween * Quick + Random.Range(0f, 0.6f);

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        // At a Rest (or the Apprentice gone): asleep in the wall again, whole.
        public void Sleep() // (not "Reset": Unity calls that when the component's added in the editor)
        {
            if (State == Mood.Gone || State == Mood.Dying)
                return;
            StopAllCoroutines();
            health = maxHealth;
            woundL = woundR = 0f;
            withdrawnL = withdrawnR = 0f;
            withdrawingL = withdrawingR = false;
            busyL = busyR = busyFace = roared = false;
            aimL = aimR = 0f;
            turnK = 0f;
            Turned = turning = false;
            wantStretchL = wantStretchR = stretchL = stretchR = 1f;
            wantSlideL = wantSlideR = slideL = slideR = lunge = 0f;
            aimPointL = aimPointR = null;
            smashAngle = 0f;
            smashOffset = Vector3.zero;
            handL.Open = handR.Open = face.Open = false;
            for (int layer = 1; layer <= 3; layer++)
                Release(layer, 0.1f);
            Layer("Dormant", 0, loop: true, fade: 0.3f);
            State = Mood.Dormant;
            BossFight.End(this);
            if (framed)
                Frame(false);
        }

        // The camera drawn back and leaning towards the wall while it fights (its face high in it), home again after.
        Transform focus;
        void Frame(bool on)
        {
            framed = on;
            if (focus == null)
            {
                focus = new GameObject("The Hold (where the camera leans)").transform;
                focus.position = new Vector3(transform.position.x, arenaCentre.y, transform.position.z) + Flat(transform.forward).normalized * 2.5f;
            }
            CameraRig.Instance?.SetZoom(on ? pullBack : 1f);
            CameraRig.Instance?.SetFightFocus(on ? focus : null, on ? lean : 0f);
        }
    }
}
