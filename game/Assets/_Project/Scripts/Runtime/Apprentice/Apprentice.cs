using UnityEngine;

namespace MyGame
{
    // The player character. Tuning defaults are the "Middle" pace from the combat-feel prototype (docs/brief.md).
    // Verbs: move, i-frame dash (cancels attack recovery), 2-swing light combo, heavy, block (a perfect block in its
    // first 0.2 s stuns the attacker; hits on a stunned Soured are double-damage ripostes); stamina; Healing charges;
    // Rest at Mooring posts. Falling in the water washes the Apprentice ashore with damage (no death on water).
    [RequireComponent(typeof(CharacterController))]
    public sealed class Apprentice : MonoBehaviour
    {
        public enum State { Free, Dashing, Attacking, Healing, Blocking, Staggered, Dead, Hooking, PickingUp, Ceremony, Sinking, Rowing, Provision, Stroke, Vaulting, Waking }
        enum Act { None, Dash, Light, Heavy, Vault }

        [Header("Movement")]
        public float moveSpeed = 4f; // play-test: 6 blasted through the level; the user, 2026-12-04: 5 "going too fast", 20% slower
        const float RunClipSpeed = 6f; // the speed the Run clip's stride was animated for
        public float turnSpeed = 1440f;

        [Header("Dash")]
        public float dashDuration = 0.38f;
        public float dashDistance = 2.8f; // short enough that the Laden can track an early dash: dodging is timing (play-test)
        public float iFrameStart = 0f; // from the first frame: a dash pressed just before the blow must work (play-test)
        public float iFrameEnd = 0.28f;
        public float dashRecovery = 0.12f; // (standing still after it, only if you don't steer or strike: a second dash waits it out)
        [Range(0f, 1f)] public float dashEaseFrom = 0.55f; // of its time at full speed; then it eases down (to a run if you steer)
        public float dashStaminaCost = 20f;

        [Header("Stamina")]
        public float maxStamina = 50f; // (play-tests 2026-11-16: 100, then 60, too forgiving; now two dashes and a swing)
        public float staminaRegenPerSecond = 25f; // (play-test 2026-11-16: 45/s after 0.5 s let you spam dodges and swings;
        public float staminaRegenDelay = 0.9f;    //  now ~2.4 s from empty to full, as in the Souls games: running dry costs you)

        [Header("Light attack")]
        public float lightWindup = 0.13f;
        public float lightActive = 0.10f;
        public float lightRecovery = 0.28f;
        public int lightComboLength = 2;
        public float lightDamage = 14f;
        public float lightStagger = 20f;
        public float lightStaminaCost = 15f;
        public float lightReach = 1.8f;   // from the target's surface: about as far as the swung oar really reaches
        [Range(0f, 1f)] public float lightContact = 0.4f; // share of the active window when the oar meets its target
        public float lightArc = 70f;
        public float lightLunge = 0.5f;
        public float lightKnockback = 4f;
        public float lightHitStop = 0.06f;

        [Header("Heavy attack")]
        public float heavyWindup = 0.5f;
        public float heavyActive = 0.12f;
        public float heavyRecovery = 0.5f;
        public float heavyDamage = 35f;
        public float heavyStagger = 55f;
        public float heavyStaminaCost = 30f;
        public float heavyReach = 1.9f;   // from the target's surface, after the lunge: where the slammed blade lands
        [Range(0f, 1f)] public float heavyContact = 0.85f; // the blade comes down late in the active window (the clip)
        public float heavyArc = 55f;
        public float heavyLunge = 0.9f;
        public float heavyKnockback = 10f;
        public float heavyHitStop = 0.14f;

        [Header("Health")]
        public float maxHealth = 40f;    // (its start; each Warm Stone found adds healthPerStone. Play-tests 2026-11-16: 100,
                                         //  then 50, too forgiving; now two of the Hold's bites kill, and one Grieve unblocked)
        public float healthPerStone = 10f;
        public float staminaPerBreath = 10f; // each Held Breath found
        public float staggerDuration = 0.35f;
        public float recoilDuration = 0.35f; // when a hit bounces off a Laden's heap
        public float recoilPush = 14f; // ~1.4 m shove: knockback decays at 10/s
        public float postHitInvulnerability = 0.5f;
        public float respawnDelay = 4.4f; // the fall, the lantern going out, the phrase, then the sink to black (Hud)
        public float deathDuration = 2.2f; // the Death clip: reel, knees, the oar dropped, the slump
        public float snuffDelay = 0.8f;    // kneeling: then the bow lantern gutters out
        public float snuffDuration = 1.1f;

        [Header("Block")]
        public float perfectWindow = 0.2f;       // a blow landing this soon after raising the block is perfect-blocked
        public float blockSpamCooldown = 0.4f;   // re-raising sooner than this after lowering gives no perfect window
        public float blockMoveFactor = 0.35f;
        public float blockChip = 0.3f;           // share of damage that gets through a normal block
        public float blockStaminaCost = 25f;
        public float guardBreakDuration = 0.8f;  // blocking with no stamina left breaks the guard
        [Range(0f, 180f)] public float blockHalfAngle = 100f;

        [Header("Healing charges")]
        public int maxHealingCharges = 1; // (one at the start: the user's, 2026-11-18; Embers and the merchant's upgrade add more)
        public float healAmount = 18f;   // (45% of the starting health, as it was at 100)
        public float healDuration = 0.7f;

        [Header("Lock-on")]
        public float lockRange = 10f;
        public float lockBreakRange = 12f;
        public float lockOffScreenTime = 0.6f; // off the screen this long, and the lock lets go (the camera comes back)
        public float lockedMoveSpeedFactor = 0.85f; // a little slower while circling a target

        [Header("Hook (an Ability: pull yourself to a hook post, over water too)")]
        public float hookRange = 9f;
        public float hookAimAngle = 70f;   // posts this far either side of where you face (or steer) can be aimed at
        public float hookAimMoveFactor = 0.5f; // walking slower while aiming
        public float hookThrowTime = 0.15f; // the tether flying out
        public float hookSpeed = 13f;
        public float hookArc = 0.6f;       // the pull lifts you a little, like a leap
        public float hookFoeStamina = 20f; // thrown at a Soured (yank, rip): it costs, like a heavy blow
        public float hookFoeCooldown = 0.8f;

        [Header("Hook visuals")]
        public GameObject hookHeadModel; // the Hook's head in flight (spawned per throw)

        [Header("Alight (fire that lands: the Watchman's, a scarecrow going up, burning pitch): health and stamina burn away")]
        public float alightTime = 9f;                  // caught: this long (more fire: longer, up to alightMost)
        public float alightMore = 3f;                  // more fire, while alight: this much longer
        public float alightMost = 14f;
        public float alightHealthPerSecond = 2f, alightStaminaPerSecond = 8f; // (about 18 health, slowly: time to put it out; no breath back meanwhile)
        public AudioClip[] catchSound, burningSound, sackSound;

        [Header("Poison (a Drowned's spit): it builds up; full, you're poisoned a while")]
        public float poisonMax = 100f;
        public float poisonDecayDelay = 2.5f, poisonDecayPerSecond = 8f; // (the build-up ebbs if you keep clear)
        public float poisonedTime = 20f, poisonPerSecond = 2f;             // poisoned: about 40 health, unless cured

        [Header("Provisions (the belt)")]
        public GameObject pitchPotModel;      // a Pitch Pot in flight
        public float throwRange = 5.5f;       // a Pitch Pot lands this far ahead (or on what's locked on to, if nearer)
        public float throwTime = 0.4f, drinkTime = 0.7f, wayBackTime = 1.4f;
        public float tarDuration = 30f, tarDamage = 1.3f, tarBurnSeconds = 2.5f, tarBurnPerSecond = 5f;
        public float brothAmount = 30f, brothDuration = 10f;

        [Header("The Stroke (an Ability: hold the heavy attack, let go: a wave)")]
        public float strokeHold = 0.3f;       // the heavy held this far into its windup: drawn back as the Stroke instead
        public float strokeCharge = 1f;       // drawn this long, it's charged (a ring, a flash on the blade); let go sooner: just the heavy
        public float strokeLaunch = 0.17f;    // from letting go to the wave leaving the blade (the clip's sweep)
        public float strokeRecovery = 0.45f;
        public float strokeStaminaCost = 40f; // in all (the heavy's share is spent as it starts)
        public float strokeReach = 4.2f, strokeArc = 110f, strokeSpeed = 12f;
        public float strokeDamage = 6f, strokePush = 26f, strokeStagger = 0.9f; // the wave's
        public float strokeBladeDamage = 55f, strokeBladeArc = 75f; // the blade's own, as it sweeps through (more than a heavy)
        public float strokeWetReach = 1.45f, strokeWetArc = 130f, strokeWetPush = 1.25f; // from shallows: it carries water
        public float strokeSurge = 12f;       // in the boat: the surge's speed (more than any rowing), dying away
        public AudioClip[] strokeDrawSound, strokeChargedSound, strokeSound, douseSound, boatSurgeSound;

        [Header("The Vault (an Ability: plant the oar and leap)")]
        public float vaultPlant = 0.12f;     // the oar planted, then up
        public float vaultFlight = 0.55f;    // the arc: from leaving the ground to coming down at the height it left
        public float vaultDistance = 4f;     // how far it carries you, always (misjudge a gap and you fall short)
        public float vaultHeight = 1.75f;    // the arc's top above where it was planted (clear of a 1.5 m wall)
        [Range(0.1f, 0.9f)] public float vaultPeakAt = 0.35f; // share of the arc to its top: up quickly, over the oar
        public float vaultSkid = 0.45f;      // landing, the leap's speed carried on a little (this share of it, dying away)
        public float vaultStaminaCost = 30f;
        public float vaultLockReach = 6f;    // locked on to a Soured within this: it carries you to its feet instead
        public float airborneAbove = 0.8f;   // this far off the ground, low things pass under (rings, a sweep, a charge)
        public AudioClip[] vaultPlantSound, vaultLandSound;
        public Material vaultShadowMaterial; // the shadow under you in the air (a soft dark disc: how high, and over what)

        [Header("Taking things")]
        public float pickupDuration = 0.6f;  // the stoop to pick an item up; it's taken at the bottom
        public float ceremonyDuration = 2.4f; // a key item held up

        [Header("Clung to (a Clinger on your back)")]
        public float clingStaminaDrain = 25f; // per second, each: and it doesn't come back meanwhile
        public float clingHealthDrain = 3f;   // per second, each
        public float clingMoveFactor = 0.7f;

        [Header("Feel")]
        public float inputBuffer = 0.2f;

        [Header("Water")]
        public float waterLevel = -0.35f;
        [Range(0f, 1f)] public float waterDamage = 1f / 3f; // of max health: a hard lesson at full, the end when low
        public float washAshoreStagger = 0.9f;             // coughing up the river before you can move
        public float sinkTime = 0.5f;                      // gone under, before you wash ashore (behind a dip to black)

        public IApprenticeInput Input { get; set; }
        public State CurrentState { get; private set; }
        public float Health { get; private set; }
        public float Stamina { get; private set; }
        public int HealingCharges { get; private set; }
        public IInteractable Nearby { get; private set; } // what Interact would use now (its prompt shows)
        public MooringPost NearbyPost => Nearby as MooringPost;
        public Merchant NearbyMerchant => Nearby as Merchant;
        public Equipment Equipment { get; private set; }
        public Menu OpenMenu { get; private set; } // while open, the Apprentice stands still and input drives the menu
        public float DashCost => dashStaminaCost * (Equipment.IsFitted(Charm.EelSkin) ? 0.5f : 1f);
        // Its blows: the oar's strength (its step), and the Tester's Knot (a development Charm).
        public float DamageFactor => Equipment.Oar.Strength * (Equipment.IsFitted(Charm.TestersKnot) ? 4f : 1f) * (Tarred ? tarDamage : 1f);
        public Soured LockTarget { get; private set; }
        public string LastEvent { get; private set; } = ""; // what just happened, for debugging (not shown)
        public float LastEventTime { get; private set; } = -10f;
        public bool IsAlive => CurrentState != State.Dead;
        public bool HasHook { get; private set; }
        public bool HasStroke { get; private set; } // the Drowned Moon, set into the oar blade (Father Moth's)
        public bool HasVault { get; private set; }  // the Ferrule on the oar's foot (a secret in the Drowned City)
        public HookPost HookTarget { get; private set; } // with the Hook: the post it would pull to (ringed; brighter while aiming)
        public Soured HookFoe { get; private set; }      // ...or the Soured it would catch (a Soured in reach wins over a post)
        // Where the Hook's marker goes (the HUD): the post's ring, or the Soured's chest; null with nothing to aim at.
        public Vector3? HookMark => HookFoe != null ? HookFoe.transform.position + Vector3.up * (HookFoe.barHeight * 0.55f)
                                  : HookTarget != null ? HookTarget.RingPosition : (Vector3?)null;
        public bool HookShown => hookBone != null && hookBone.localScale.x > 0.5f; // at the hip (not before it's found, nor in flight)
        public bool AimingHook { get; private set; }
        public event System.Action<string, string> Found; // something gained for good: a title and a hint (HUD banner)
        public event System.Action<string, string> Warned; // something wrong with you (poisoned, alight): a title and a hint (HUD banner, in red)
        public event System.Action Died, Woke; // woke: back at the Mooring post after dying
        public event System.Action Healed;      // a Healing charge took effect (the end of the heal)
        public int Obols { get; private set; }
        public event System.Action<int> ObolsChanged; // by how much (+ gained, - spent or dropped)
        public bool Invulnerable =>
            CurrentState == State.Dead
            || Time.time < invulnerableUntil
            || (CurrentState == State.Dashing && stateTime >= iFrameStart && stateTime <= iFrameEnd)
            || (CurrentState == State.Hooking && stateTime >= hookThrowTime && hookFoe == null) // pulled clear of harm (not when it's thrown at a Soured)
            || CurrentState == State.Ceremony
            || CurrentState == State.Waking // (the opening: lying in the dark, rising)
            || CurrentState == State.Sinking
            || CurrentState == State.Rowing; // nothing on the water can hurt you (the brief)

        // How dark the screen dips around washing ashore: to black as you go under, back as you come up (the HUD).
        public float Dip => CurrentState == State.Sinking
            ? UiKit.Smooth(0.05f, sinkTime * 0.9f, stateTime)
            : CurrentState == State.Provision && usingProvision == MyGame.Provision.WayBack
            ? UiKit.Smooth(0.35f, wayBackTime * 0.95f, stateTime) // (the cord pulled: to black, and back at the post)
            : 1f - UiKit.Smooth(0.1f, 0.7f, Time.time - washedAt);

        CharacterController controller;
        ClipPlayer clips;
        GameInput ownInput;
        State stateAfterStagger;
        Act buffered;
        float bufferedAt;
        float stateTime;
        public float StateTime => stateTime; // (how long in the current state: captures)
        float stateDuration;
        bool snuffSounded;
        float lastStaminaUse = -10f;
        float invulnerableUntil;
        float verticalVelocity;
        Vector3 knockback;
        Vector3 dashDirection;
        float dashPeak, dashEnd;
        bool isHeavy;
        int comboStep;
        bool hitLanded;
        bool swingSounded;
        float blockStartedAt;
        float lastBlockRelease = -10f;
        bool perfectArmed;
        float blockClipUntil;
        Vector3 lastSafeGround;
        float safeGroundTimer;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            var animation = GetComponentInChildren<Animation>();
            // (always animated, seen or not: things follow its bones, the opening's lantern in its hand; and it's always
            //  on screen anyway. Culled "based on renderers", nothing moved where nothing is drawn: the tests)
            animation.cullingType = AnimationCullingType.AlwaysAnimate;
            clips = new ClipPlayer(animation);
            TakeBase();
            Health = maxHealth;
            Stamina = maxStamina;
            HealingCharges = maxHealingCharges;
            lastSafeGround = transform.position;
            Equipment = GetComponent<Equipment>();
            if (Equipment == null)
                Equipment = gameObject.AddComponent<Equipment>();
            foreach (var t in GetComponentsInChildren<Transform>())
                if (t.name == "Hook")
                    hookBone = t; // the rig's Hook bone (the Hook at the hip, whirled, held up)
                else if (t.name == "Lantern")
                    lanternBone = t;
            swingTrail = GetComponent<SwingTrail>();
            bodyRenderer = GetComponentInChildren<SkinnedMeshRenderer>();
            if (bodyRenderer != null)
                hookSlot = System.Array.FindIndex(bodyRenderer.sharedMaterials, m => m != null && m.name.StartsWith("HookIron"));
            hookGlow = new MaterialPropertyBlock();
        }

        public void ShowMenu(Menu menu)
        {
            OpenMenu?.Close();
            OpenMenu = menu;
        }

        void CloseMenu()
        {
            OpenMenu?.Close();
            OpenMenu = null;
        }

        void Start()
        {
            if (Input == null)
                Input = ownInput = new GameInput();
        }

        void OnDestroy()
        {
            ownInput?.Dispose();
            if (HeldInTime || slowedUntil > 0f)
                Shader.SetGlobalFloat(HeldId, 0f);
        }

        void Update()
        {
            if (Pause.IsPaused)
                return; // (the pause menu has the controls)
            float dt = Time.deltaTime;
            if (HeldInTime && CurrentState != State.Staggered)
                ReleaseFromTime(); // (its moment over, or ended some other way)
            if (slowedUntil > 0f && !HeldInTime)
            {
                // Slowed in the stillness (the Widow's veil): drained half grey while it holds, the colour back as it lets go.
                float left = Mathf.Clamp01((slowedUntil - Time.time) / 0.4f);
                Shader.SetGlobalFloat(HeldId, 0.55f * left);
                if (left <= 0f)
                    slowedUntil = 0f;
            }
            UpdateProvisionEffects(dt);
            if (OpenMenu != null && (!OpenMenu.IsOpen || CurrentState != State.Free && CurrentState != State.Rowing))
                CloseMenu(); // (a talk on the water stays open)
            bool inMenu = OpenMenu != null;
            if (!inMenu && CurrentState != State.Rowing)
            {
                ReadInput();
                UpdateLockOn();
                int beltStep = IsAlive ? Input.BeltStep : 0; // (choosing along the belt: whenever, even mid-swing)
                if (beltStep != 0 && !Equipment.BeltEmpty)
                {
                    Equipment.ChooseOnBelt(beltStep);
                    Sfx.Instance?.UiTick();
                }
            }
            stateTime += dt;
            Vector3 planar = Vector3.zero;

            switch (CurrentState)
            {
                case State.Free when inMenu:
                    clips.Loop("Idle", 0.1f);
                    OpenMenu.Tick(Input);
                    if (OpenMenu != null && !OpenMenu.IsOpen) // (a choice in it may close it: the oar strengthened)
                        OpenMenu = null;
                    break;

                case State.Free:
                    Vector3 move = MoveDirection();
                    bool wasAiming = AimingHook;
                    AimingHook = HasHook && Input.HookHeld;
                    planar = move * moveSpeed * (LockTarget != null ? lockedMoveSpeedFactor : 1f) * (AimingHook ? hookAimMoveFactor : 1f)
                           * (clingers.Count > 0 ? clingMoveFactor : 1f) * SlowFactor;
                    Vector3 face = LockTarget != null ? ToLockTarget() : move; // locked: strafe, always facing it
                    if (face.sqrMagnitude > 0.001f)
                        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(face), turnSpeed * dt);
                    if (AimingHook)
                        clips.Loop("HookAim", 0.1f); // the Hook whirled on its chain
                    else
                    {
                        clips.Loop(move.sqrMagnitude > 0.001f ? "Run" : "Idle", 0.1f);
                        if (move.sqrMagnitude > 0.001f)
                            clips.SetLoopSpeed(Mathf.Max(0.35f, planar.magnitude / RunClipSpeed)); // no foot-sliding
                    }
                    Nearby = Interactables.Nearest(transform.position);
                    if (Nearby != null && Input.InteractPressed)
                    {
                        Nearby.Interact(this);
                        break;
                    }
                    // With the Hook, the post in reach ahead (on other ground) is ringed; hold to aim, let go to throw
                    // (a quick tap too).
                    if (wasAiming && !AimingHook && HookFoe != null && Time.time >= hookFoeReadyAt && Stamina > 0f)
                    {
                        StartHookFoe(HookFoe);
                        break;
                    }
                    if (wasAiming && !AimingHook && HookTarget != null)
                    {
                        StartHook(HookTarget);
                        break;
                    }
                    Vector3 aim = move.sqrMagnitude > 0.01f ? move : transform.forward;
                    HookFoe = HasHook ? FoeInReach(aim) : null;
                    HookTarget = HasHook && HookFoe == null ? HookPost.Best(transform.position, aim, hookRange, hookAimAngle) : null;
                    if (Input.BeltUsePressed && TryUseBelt())
                        break;
                    if (Input.HealPressed)
                        TryHeal();
                    else if (Input.BlockHeld)
                        StartBlock();
                    TryConsumeBuffer();
                    break;

                case State.Blocking:
                    if (!Input.BlockHeld)
                    {
                        lastBlockRelease = Time.time;
                        Enter(State.Free);
                        break;
                    }
                    Vector3 step = MoveDirection();
                    planar = step * moveSpeed * blockMoveFactor;
                    Vector3 faceBlock = LockTarget != null ? ToLockTarget() : step;
                    if (faceBlock.sqrMagnitude > 0.001f)
                        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(faceBlock), turnSpeed * 0.5f * dt);
                    if (Time.time >= blockClipUntil)
                        clips.Loop("Block", 0.05f);
                    TryConsumeBuffer(); // attacking or dashing lowers the block
                    break;

                case State.Dashing:
                    if (stateTime < dashDuration)
                    {
                        // Full speed, then easing down: to a run if you're steering (it hands straight on to running),
                        // else to a stop. (The same distance either way.)
                        float u = stateTime / dashDuration;
                        float ease = u <= dashEaseFrom ? 0f : Mathf.SmoothStep(0f, 1f, (u - dashEaseFrom) / (1f - dashEaseFrom));
                        planar = dashDirection * Mathf.Lerp(dashPeak, dashEnd, ease);
                    }
                    else
                    {
                        // Its recovery: steering or striking ends it at once (only another dash waits it out); stood
                        // still, settling onto the oar over it (not snapped onto it).
                        bool steering = MoveDirection().sqrMagnitude > 0.001f;
                        if (!steering)
                            clips.Loop("Idle", 0.3f);
                        if (stateTime >= dashDuration + dashRecovery)
                            ToFreeAndConsume();
                        else if (steering || HasBuffered(Act.Light) || HasBuffered(Act.Heavy) || HasBuffered(Act.Vault))
                        {
                            Enter(State.Free);
                            TryConsumeBuffer();
                            if (CurrentState == State.Free) // (on the move this very frame, as a run would be)
                                planar = MoveDirection() * moveSpeed * (LockTarget != null ? lockedMoveSpeedFactor : 1f) * SlowFactor;
                        }
                    }
                    break;

                case State.Attacking:
                    planar = UpdateAttack();
                    break;

                case State.Stroke:
                    UpdateStroke(dt);
                    break;

                case State.Vaulting:
                    planar = UpdateVault(dt);
                    break;

                case State.Healing:
                    if (stateTime >= healDuration)
                    {
                        Health = Mathf.Min(maxHealth, Health + healAmount);
                        Announce("healed");
                        Healed?.Invoke();
                        ToFreeAndConsume();
                    }
                    break;

                case State.Provision:
                    UpdateProvision();
                    break;

                case State.Staggered:
                    if (stateTime >= stateDuration)
                    {
                        Cowering = false;
                        Enter(stateAfterStagger);
                    }
                    break;

                case State.Sinking:
                    if (stateTime >= sinkTime)
                        WashAshore(); // behind the black
                    break;

                case State.Dead:
                    if (!snuffSounded && stateTime >= snuffDelay)
                    {
                        snuffSounded = true;
                        Sfx.Instance?.LanternSnuff(transform.position + Vector3.up * 0.6f);
                    }
                    if (stateTime >= respawnDelay)
                        Respawn();
                    break;

                case State.Hooking:
                    UpdateHook();
                    break;

                case State.PickingUp:
                    if (pendingTake != null && stateTime >= pickupDuration * 0.5f)
                    {
                        var take = pendingTake;
                        pendingTake = null;
                        Sfx.Instance?.ItemTake(transform.position + Vector3.up * 0.4f);
                        take();
                    }
                    if (stateTime >= pickupDuration)
                        ToFreeAndConsume();
                    break;

                case State.Ceremony:
                    UpdateCeremony();
                    break;

                case State.Waking:
                    UpdateWaking();
                    break;

                case State.Rowing:
                    UpdateRowing(dt, inMenu);
                    break;
            }
            if (!DrawingStroke && strokeVoice != null && strokeVoice.isPlaying)
                StopStrokeVoice(); // (the draw broken off: a blow, a fall)
            if (CurrentState != State.Free && CurrentState != State.Rowing || inMenu)
            {
                Nearby = null;
                if (CurrentState != State.Hooking)
                {
                    HookTarget = null;
                    HookFoe = null;
                    AimingHook = false;
                }
            }
            if (CurrentState != State.Hooking)
            {
                if (tether != null)
                    tether.enabled = false;
                if (hookHead != null)
                    Destroy(hookHead); // (a throw cut short by a blow)
                hookInFlight = false;
                hookFoe = null;
            }
            UpdateWhirl();
            if (swingTrail != null)
            {
                // The smear shows through the swing's active part (a touch either side, so it reads as one arc).
                float windup = isHeavy ? heavyWindup : lightWindup, active = isHeavy ? heavyActive : lightActive;
                swingTrail.Emitting = CurrentState == State.Attacking && stateTime >= windup * 0.8f && stateTime <= windup + active + 0.05f
                                      || CurrentState == State.Stroke && strokeLoosed && stateTime >= 0.03f && stateTime <= strokeLaunch + 0.08f; // (the Stroke's sweep)
                swingTrail.lifetime = isHeavy ? 0.18f : 0.16f;
            }
            FrameHookTarget();

            UpdateClung(dt);
            RegenerateStamina(dt);
            knockback *= Mathf.Exp(-10f * dt);
            if (CurrentState == State.Rowing)
                verticalVelocity = 0f; // (sat in the boat: it carries the Apprentice)
            else if (CurrentState == State.Hooking)
            {
                verticalVelocity = 0f;
                if (hookFoe == null && hookPost != null)
                {
                    // Pulled to a post: along its path, clear of whatever's under it (railings, a parapet's chain). The
                    // line to the post was checked clear before the throw.
                    controller.enabled = false;
                    transform.position += hookStep;
                    controller.enabled = true;
                }
                else
                    controller.Move(hookStep); // (yanking a Soured: collisions apply)
                hookStep = Vector3.zero;
            }
            else
            {
                verticalVelocity = controller.isGrounded ? -2f : verticalVelocity - 20f * dt;
                if (CurrentState == State.Vaulting && vaultPhase == VaultPhase.Flight)
                    verticalVelocity = vaultVertical; // (the arc, not gravity, while it's in it)
                if (CurrentState == State.Sinking)
                {
                    planar = knockback = Vector3.zero; // going under, slowly
                    verticalVelocity = -1.2f;
                }
                if (Wading && CurrentState != State.Dashing && CurrentState != State.Dead && CurrentState != State.Vaulting)
                    planar = planar * wadeFactor + wadeDrift; // (a dash cuts through it)
                lastPlanar = planar;
                controller.Move((planar + knockback + Vector3.up * verticalVelocity) * dt);
            }
            TrackSafeGround(dt);
            if (transform.position.y < waterLevel && IsAlive && CurrentState != State.Hooking && CurrentState != State.Sinking && CurrentState != State.Rowing)
                GoUnder();
        }

        void ReadInput()
        {
            if (Input.DashPressed) Buffer(Act.Dash);
            if (Input.LightPressed) Buffer(Act.Light);
            if (Input.HeavyPressed) Buffer(Act.Heavy);
            if (Input.VaultPressed && HasVault && CurrentState != State.Vaulting) Buffer(Act.Vault); // (not again till it's down)
        }

        Vector3 MoveDirection()
        {
            // The camera never rotates and looks along +Z, so stick directions map straight onto the world.
            Vector2 v = Input.Move;
            return Vector3.ClampMagnitude(new Vector3(v.x, 0f, v.y), 1f);
        }

        // ------------------------------------------------------------ attacks

        Vector3 UpdateAttack()
        {
            float windup = isHeavy ? heavyWindup : lightWindup;
            float active = isHeavy ? heavyActive : lightActive;
            float recovery = isHeavy ? heavyRecovery : lightRecovery;
            // With the Stroke, a heavy still held partway up its windup is drawn back instead (a tap is just the heavy).
            if (isHeavy && HasStroke && Input.HeavyHeld && stateTime >= strokeHold && stateTime < windup)
            {
                DrawStroke();
                return Vector3.zero;
            }

            if (stateTime >= windup && stateTime < windup + active)
            {
                if (!swingSounded)
                {
                    swingSounded = true; // the whoosh starts as the oar starts to move
                    Sfx.Instance?.OarSwing(transform.position + Vector3.up, isHeavy);
                }
                // The blow lands at the clip's contact moment (after most of the lunge), not the first active frame.
                if (stateTime >= windup + active * (isHeavy ? heavyContact : lightContact))
                    CheckHit();
                return transform.forward * ((isHeavy ? heavyLunge : lightLunge) / active);
            }
            if (stateTime >= windup + active && stateTime < windup + active + recovery)
            {
                bool comboAvailable = !isHeavy && comboStep < lightComboLength - 1;
                if (HasBuffered(Act.Light) && comboAvailable)
                    StartAttack(false, comboStep + 1);
                else if (HasBuffered(Act.Dash))
                    TryConsumeBuffer(); // a dash may cancel recovery
            }
            else if (stateTime >= windup + active + recovery)
                ToFreeAndConsume();
            return Vector3.zero;
        }

        void CheckHit()
        {
            if (hitLanded)
                return;
            float reach = isHeavy ? heavyReach : lightReach;
            float arc = isHeavy ? heavyArc : lightArc;
            foreach (var collider in Physics.OverlapSphere(transform.position, reach + 1f))
            {
                if (!collider.TryGetComponent(out Soured soured) || !soured.Targetable || soured.OutOfReach)
                    continue;
                Vector3 to = soured.transform.position - transform.position;
                to.y = 0f;
                if (to.magnitude > reach + soured.radius || Vector3.Angle(transform.forward, to) > arc)
                    continue;

                hitLanded = true;
                bool riposte = soured.CurrentState == Soured.State.Stunned;
                var result = soured.TakeHit(new Hit
                {
                    Damage = (isHeavy ? heavyDamage : lightDamage) * DamageFactor,
                    Stagger = (isHeavy ? heavyStagger : lightStagger) * Equipment.Oar.Strength,
                    Knockback = to.normalized * (isHeavy ? heavyKnockback : lightKnockback),
                    From = transform.position,
                    Heavy = isHeavy,
                });
                if (result == HitResult.Blocked)
                    Recoil(to.normalized);
                else
                {
                    if (Tarred)
                        Burning.Set(soured, tarBurnSeconds, tarBurnPerSecond); // (the tar's flames catch)
                    HitStop.Trigger(riposte ? 0.16f : isHeavy ? heavyHitStop : lightHitStop);
                    CameraRig.Instance?.Shake(riposte || isHeavy ? 0.25f : 0.1f);
                    Announce(riposte ? "RIPOSTE" : isHeavy ? "HEAVY HIT" : "hit");
                }
                if (isHeavy && soured is Moth)
                    continue; // (a heavy swing goes on through Moths: as many as it reaches)
                return; // one target per swing
            }
            if (hitLanded)
                return;
            // No Soured: something else in reach that answers a blow (a water wheel).
            foreach (var s in Strikables.All)
            {
                Vector3 to = s.StrikePoint - transform.position;
                if (Mathf.Abs(to.y) > 2f)
                    continue;
                to.y = 0f;
                if (to.magnitude > reach + s.StrikeRadius || Vector3.Angle(transform.forward, to) > arc)
                    continue;
                hitLanded = true;
                s.Struck(this, isHeavy);
                HitStop.Trigger(0.05f);
                return;
            }
        }

        void Recoil(Vector3 towardsBlocker)
        {
            knockback = -towardsBlocker * recoilPush;
            HitStop.Trigger(0.12f);
            CameraRig.Instance?.Shake(0.22f);
            Announce("blocked");
            EnterStagger(recoilDuration, isHeavy ? "RecoilHeavy" : "RecoilLight"); // from the contact pose: seen to land, then bounce
        }

        void StartAttack(bool heavy, int step)
        {
            buffered = Act.None;
            float cost = heavy ? heavyStaminaCost : lightStaminaCost;
            if (!CanSpend(cost))
            {
                Announce("no stamina");
                return;
            }
            Spend(cost);
            Vector3 aim = LockTarget != null ? ToLockTarget() : MoveDirection(); // locked: every swing goes at the target
            if (aim.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(aim); // otherwise attacks go where the stick points
            isHeavy = heavy;
            comboStep = step;
            hitLanded = false;
            swingSounded = false;
            Enter(State.Attacking);
            float total = heavy ? heavyWindup + heavyActive + heavyRecovery : lightWindup + lightActive + lightRecovery;
            clips.PlayOnce(heavy ? "Heavy" : (step % 2 == 0 ? "Light1" : "Light2"), total);
        }

        // ------------------------------------------------------------ the Stroke

        bool strokeLoosed, waveSent;
        AudioSource strokeVoice;

        public bool DrawingStroke => CurrentState == State.Stroke && !strokeLoosed || rowDrawing; // (on foot, or in the boat)
        public bool StrokeCharged => DrawingStroke && strokeCharged; // drawn long enough: let go for the wave
        bool strokeCharged, rowDrawing;
        float strokeDrawTime;
        public float StrokeChargedAt { get; private set; } = -10f;
        public StrokeWave LastWave { get; private set; } // (tests)

        // How far it's drawn (0..1 until it's charged; the blade's sheen brightens with it).
        public float StrokeDrawn => DrawingStroke ? Mathf.Clamp01(strokeDrawTime / strokeCharge) : 0f;

        // About the middle of the oar's blade, wherever the swing has it.
        public Vector3 BladePoint => swingTrail != null && swingTrail.tip != null && swingTrail.inner != null
            ? Vector3.Lerp(swingTrail.inner.position, swingTrail.tip.position, 0.6f) : transform.position + transform.forward + Vector3.up;

        // Drawn back low on the oar's side, the blade turned to the water that isn't there; held, it gathers.
        void DrawStroke()
        {
            Enter(State.Stroke);
            strokeLoosed = waveSent = false;
            clips.Loop("StrokeDraw", 0.12f);
            BeginDraw();
        }

        // The draw, on foot or in the boat: from nothing, the tide-pull sound rising.
        void BeginDraw()
        {
            strokeCharged = false;
            strokeDrawTime = 0f;
            if (strokeVoice == null)
            {
                strokeVoice = gameObject.AddComponent<AudioSource>();
                strokeVoice.playOnAwake = false;
                strokeVoice.spatialBlend = 0.6f;
                strokeVoice.minDistance = 4f;
            }
            if (strokeDrawSound != null && strokeDrawSound.Length > 0)
            {
                strokeVoice.clip = strokeDrawSound[Random.Range(0, strokeDrawSound.Length)];
                strokeVoice.volume = Settings.Effects;
                strokeVoice.Play();
            }
        }

        void UpdateStroke(float dt)
        {
            if (!strokeLoosed)
            {
                // Rooted, turning (slowly) to aim it.
                Vector3 aim = LockTarget != null ? ToLockTarget() : MoveDirection();
                if (aim.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(aim), turnSpeed * 0.5f * dt);
                if (HasBuffered(Act.Dash))
                {
                    StopStrokeVoice();
                    Enter(State.Free); // (a dash lets it go unspent)
                    TryConsumeBuffer();
                    return;
                }
                TickDraw(dt);
                if (!Input.HeavyHeld)
                {
                    if (StrokeCharged)
                        LooseStroke();
                    else
                        ChopAfterAll();
                }
                return;
            }
            if (!waveSent && stateTime >= strokeLaunch)
                SendWave();
            if (waveSent && HasBuffered(Act.Dash))
                TryConsumeBuffer(); // a dash may cancel its recovery
            else if (stateTime >= strokeLaunch + strokeRecovery)
                ToFreeAndConsume();
        }

        // Drawn a little longer; charged at strokeCharge: the Drowned Moon in the blade answers (a ring, a flash): let go now.
        void TickDraw(float dt)
        {
            strokeDrawTime += dt;
            if (strokeCharged || strokeDrawTime < strokeCharge)
                return;
            strokeCharged = true;
            StrokeChargedAt = Time.time;
            Effects.Instance?.StrokeCharged(BladePoint);
            Sfx.Instance?.Attack(strokeChargedSound, BladePoint, 0.9f, "stroke_charged");
        }

        float rowSurgeUntil;

        // The Stroke from the boat: the blade dug in and hauled through, the boat driven on, the water driven back in a
        // wave astern (it carries water: it puts out what burns, and knocks the Drowned under).
        void RowSurge()
        {
            Spend(strokeStaminaCost);
            Boat.Surge(strokeSurge);
            clips.PlayOnce("RowSurge", 0.7f, 0.06f);
            rowSurgeUntil = Time.time + 0.7f;
            // (the water driven back, the boat on: the wave rolls out astern)
            Vector3 bow = Boat.Bow, at = Boat.transform.position;
            LastWave = StrokeWave.Send(at - bow * 1.3f, -bow, strokeReach * strokeWetReach, strokeWetArc, strokeSpeed,
                                       strokeDamage * DamageFactor, strokePush * strokeWetPush, strokeStagger, wet: true);
            LastWave.douseSound = douseSound;
            Vector3 blade = at + Boat.transform.right * 0.95f + Vector3.up * 0.05f;
            Effects.Instance?.Splash(blade);
            Sfx.Instance?.Splash(blade);
            Sfx.Instance?.Attack(boatSurgeSound, at, 1f, "boat_surge");
            Sfx.Instance?.Attack(strokeSound, at + bow * 1.5f, 0.8f, "stroke_wave");
            CameraRig.Instance?.Shake(0.25f);
        }

        // Let go before it was charged: just the heavy, picked up a moment before it comes down (no more stamina).
        void ChopAfterAll()
        {
            StopStrokeVoice();
            isHeavy = true;
            comboStep = 0;
            hitLanded = swingSounded = false;
            Enter(State.Attacking);
            stateTime = heavyWindup - 0.15f;
            float total = heavyWindup + heavyActive + heavyRecovery;
            clips.PlayOnce("Heavy", total, 0.08f, stateTime / total);
        }

        // Let go: the sweep, low across the front.
        void LooseStroke()
        {
            Enter(State.Stroke);
            strokeLoosed = true;
            Spend(Mathf.Max(0f, strokeStaminaCost - heavyStaminaCost));
            StopStrokeVoice();
            clips.PlayOnce("Stroke", strokeLaunch + strokeRecovery);
            Sfx.Instance?.OarSwing(transform.position + Vector3.up, true);
        }

        void SendWave()
        {
            waveSent = true;
            SweepBlade();
            ThrowOffClingers(transform.forward); // (shrugged off the back as the oar sweeps round)
            bool wet = Shallows.In(transform.position + Vector3.up * 0.1f); // (in the water: the wave carries it)
            LastWave = StrokeWave.Send(transform.position + transform.forward * 0.5f, transform.forward,
                                       strokeReach * (wet ? strokeWetReach : 1f), wet ? strokeWetArc : strokeArc, strokeSpeed,
                                       strokeDamage * DamageFactor, strokePush * (wet ? strokeWetPush : 1f), strokeStagger, wet);
            LastWave.douseSound = douseSound;
            MillRace.Carry(LastWave); // (let go down a mill-race: carried the length of it)
            if (wet)
            {
                Effects.Instance?.Splash(transform.position + transform.forward * 0.8f);
                Sfx.Instance?.Splash(transform.position + transform.forward * 0.8f);
            }
            Sfx.Instance?.Attack(strokeSound, transform.position + transform.forward * 1.5f + Vector3.up * 0.5f, 1f, "stroke_wave");
            CameraRig.Instance?.Shake(0.3f);
            HitStop.Trigger(0.05f);
        }

        // The blade itself, sweeping through whatever's in reach across the front: harder than a heavy (a guard stops
        // it, though not the wave behind it).
        void SweepBlade()
        {
            bool landed = false;
            foreach (var collider in Physics.OverlapSphere(transform.position, heavyReach + 1.5f))
            {
                if (!collider.TryGetComponent(out Soured soured) || !soured.Targetable || soured.OutOfReach)
                    continue;
                Vector3 to = soured.transform.position - transform.position;
                to.y = 0f;
                if (to.magnitude > heavyReach + soured.radius || Vector3.Angle(transform.forward, to) > strokeBladeArc)
                    continue;
                var result = soured.TakeHit(new Hit
                {
                    Damage = strokeBladeDamage * DamageFactor,
                    Stagger = heavyStagger * 1.2f * Equipment.Oar.Strength,
                    Knockback = to.normalized * heavyKnockback,
                    From = transform.position,
                    Heavy = true,
                });
                if (result == HitResult.Landed)
                {
                    landed = true;
                    if (Tarred)
                        Burning.Set(soured, tarBurnSeconds, tarBurnPerSecond);
                }
            }
            if (landed)
            {
                HitStop.Trigger(heavyHitStop + 0.04f);
                Announce("STROKE");
            }
        }

        void StopStrokeVoice()
        {
            if (strokeVoice != null)
                strokeVoice.Stop();
        }

        // ------------------------------------------------------------ lock-on

        void UpdateLockOn()
        {
            if (!IsAlive)
            {
                SetLockTarget(null);
                return;
            }
            if (Input.LockPressed)
                SetLockTarget(LockTarget != null ? null : BestTarget(null));

            int direction = Input.SwitchTarget;
            if (direction != 0 && LockTarget != null)
                SetLockTarget(Neighbour(direction) ?? LockTarget);

            if (LockTarget != null)
            {
                if (!LockTarget.Lockable || !LockTarget.isActiveAndEnabled)
                    SetLockTarget(BestTarget(LockTarget)); // it scattered: move on to the next one nearby, if any
                else if (ToLockTarget().magnitude > lockBreakRange + LockTarget.LockReachExtra || OffScreenTooLong())
                    SetLockTarget(null);
            }
        }

        float offScreenFor;

        // A lock on something that has left the screen lets go after a moment, so the camera comes back to you.
        bool OffScreenTooLong()
        {
            var cam = Camera.main;
            if (cam == null || LockTarget == null)
                return false;
            Vector3 v = cam.WorldToViewportPoint(LockTarget.transform.position + Vector3.up);
            bool off = v.z <= 0f || v.x < -0.02f || v.x > 1.02f || v.y < -0.02f || v.y > 1.02f;
            offScreenFor = off ? offScreenFor + Time.deltaTime : 0f;
            if (offScreenFor < lockOffScreenTime)
                return false;
            offScreenFor = 0f;
            return true;
        }

        void SetLockTarget(Soured target)
        {
            LockTarget = target;
            framedHook = null; // lock-on framing takes over (and hands back to the Hook's when released)
            CameraRig.Instance?.SetSecondary(target != null ? target.transform : null);
        }

        Vector3 ToLockTarget()
        {
            Vector3 to = LockTarget.transform.position - transform.position;
            to.y = 0f;
            return to;
        }

        // The Soured most likely meant: close, and in the direction the Apprentice is heading or facing.
        Soured BestTarget(Soured exclude)
        {
            Vector3 heading = MoveDirection().sqrMagnitude > 0.001f ? MoveDirection() : transform.forward;
            Soured best = null;
            float bestScore = float.MaxValue;
            foreach (var s in WorldState.AllSoured)
            {
                if (s == exclude || !s.Lockable || !s.isActiveAndEnabled)
                    continue;
                Vector3 to = s.transform.position - transform.position;
                to.y = 0f;
                if (to.magnitude > lockRange + s.LockReachExtra)
                    continue;
                float score = to.magnitude + Vector3.Angle(heading, to) / 45f;
                if (score < bestScore)
                {
                    best = s;
                    bestScore = score;
                }
            }
            return best;
        }

        // The next target clockwise (+1, to the right on screen) or anticlockwise (-1) from the current one.
        Soured Neighbour(int direction)
        {
            Vector3 current = ToLockTarget();
            Soured best = null;
            float bestAngle = float.MaxValue;
            foreach (var s in WorldState.AllSoured)
            {
                if (s == LockTarget || !s.Lockable || !s.isActiveAndEnabled)
                    continue;
                Vector3 to = s.transform.position - transform.position;
                to.y = 0f;
                if (to.magnitude > lockRange + s.LockReachExtra)
                    continue;
                float angle = Vector3.SignedAngle(current, to, Vector3.up) * direction;
                if (angle > 0f && angle < bestAngle)
                {
                    best = s;
                    bestAngle = angle;
                }
            }
            return best;
        }

        // ------------------------------------------------------------ buffer, stamina, healing

        void Buffer(Act act)
        {
            buffered = act;
            bufferedAt = Time.time;
        }

        bool HasBuffered(Act act) => buffered == act && Time.time - bufferedAt <= inputBuffer;

        void ToFreeAndConsume()
        {
            Enter(State.Free);
            TryConsumeBuffer();
        }

        void TryConsumeBuffer()
        {
            if (buffered == Act.None || Time.time - bufferedAt > inputBuffer)
                return;
            Act act = buffered;
            buffered = Act.None;
            switch (act)
            {
                case Act.Dash:
                    if (!CanSpend(DashCost) && clingers.Count == 0) // (clung to: a desperate shrug works even spent)
                    {
                        Announce("no stamina");
                        return;
                    }
                    Spend(DashCost);
                    Vector3 move = MoveDirection();
                    if (move.sqrMagnitude > 0.001f)
                        dashDirection = move.normalized;
                    else
                        dashDirection = LockTarget != null ? -ToLockTarget().normalized : transform.forward; // locked: backstep
                    transform.rotation = Quaternion.LookRotation(dashDirection);
                    // Its speed: full, then down to a run (steering) or a stop over its last part; the same distance.
                    dashEnd = move.sqrMagnitude > 0.001f ? moveSpeed * (LockTarget != null ? lockedMoveSpeedFactor : 1f) * SlowFactor : 0f;
                    float held = dashEaseFrom + (1f - dashEaseFrom) * 0.5f; // (the share of its time at full speed, counting the ease's half)
                    dashPeak = Mathf.Max(dashEnd, (dashDistance / dashDuration - (1f - held) * dashEnd) / held);
                    Enter(State.Dashing);
                    Sfx.Instance?.Dash(transform.position);
                    clips.PlayOnce("Dash", dashDuration);
                    ThrowOffClingers(dashDirection);
                    break;
                case Act.Light:
                    StartAttack(false, 0);
                    break;
                case Act.Heavy:
                    StartAttack(true, 0);
                    break;
                case Act.Vault:
                    StartVault();
                    break;
            }
        }

        // Souls rule: any stamina left lets you act; the cost may take you down to zero.
        bool CanSpend(float cost) => cost <= 0f || Stamina > 0f;

        void Spend(float cost)
        {
            Stamina = Mathf.Max(0f, Stamina - cost);
            lastStaminaUse = Time.time;
        }

        void RegenerateStamina(float dt)
        {
            bool busy = CurrentState == State.Dashing || CurrentState == State.Attacking || CurrentState == State.Stroke
                        || CurrentState == State.Vaulting;
            float rate = CurrentState == State.Blocking ? 0.4f : 1f; // holding a block slows recovery
            if (!busy && Time.time - lastStaminaUse >= staminaRegenDelay)
                Stamina = Mathf.Min(maxStamina, Stamina + staminaRegenPerSecond * rate * dt);
        }

        // ---- clung to

        readonly System.Collections.Generic.List<Clinger> clingers = new System.Collections.Generic.List<Clinger>();
        public int ClungBy => clingers.Count;
        public System.Collections.Generic.IReadOnlyList<Clinger> Clingers => clingers;

        // A Clinger has caught hold (it rides on your back); it lets go by itself, or you dash it off.
        public void Cling(Clinger clinger)
        {
            if (!clingers.Contains(clinger))
                clingers.Add(clinger);
        }

        public void LetGo(Clinger clinger) => clingers.Remove(clinger);

        // Each Clinger on your back drains stamina (none comes back meanwhile) and a little health.
        void UpdateClung(float dt)
        {
            clingers.RemoveAll(c => c == null || !c.Clinging);
            if (clingers.Count == 0 || !IsAlive)
                return;
            Stamina = Mathf.Max(0f, Stamina - clingStaminaDrain * clingers.Count * dt);
            lastStaminaUse = Time.time;
            if (CurrentState == State.Ceremony || CurrentState == State.Rowing)
                return;
            Health = Mathf.Max(0f, Health - clingHealthDrain * clingers.Count * dt);
            if (Health <= 0f)
            {
                Announce("drained");
                Die();
            }
        }

        void ThrowOffClingers(Vector3 direction)
        {
            if (clingers.Count == 0)
                return;
            foreach (var c in clingers.ToArray())
                c.ThrowOff(direction);
            clingers.Clear();
            CameraRig.Instance?.Shake(0.15f);
            Announce("threw them off");
        }

        // ------------------------------------------------------------ Provisions (the belt)

        MyGame.Provision usingProvision;
        bool provisionDone;
        float tarUntil = -1f, brothUntil = -1f, nextMote;

        public MyGame.Provision UsingProvision => CurrentState == State.Provision ? usingProvision : null;
        public bool Tarred => Time.time < tarUntil;       // the oar burning (Ember Tar)
        public bool Mending => Time.time < brothUntil;    // mending slowly (Warm Broth)
        public float TarLeft => Mathf.Max(0f, tarUntil - Time.time);
        public event System.Action<PitchPot> Threw;       // (tests)

        // The belt's chosen one, used (one used up); false if there's nothing to use, or it can't be used here (then a
        // word says why).
        public bool TryUseBelt()
        {
            var p = Equipment.Chosen;
            if (p == null)
            {
                Announce("nothing on the belt");
                return false;
            }
            if (Equipment.Carried(p) <= 0)
            {
                Announce($"no {p.Name} left");
                return false;
            }
            if (p == MyGame.Provision.WayBack && (BossFight.Current != null || WorldState.Instance == null))
            {
                Found?.Invoke(p.Name, "It won't take you back from here");
                return false;
            }
            if (p.Lasting)
            {
                // (taken in at once, as a breath: no stopping to drink)
                UseLasting(p);
                return true;
            }
            Equipment.SpendProvision(p);
            usingProvision = p;
            provisionDone = false;
            buffered = Act.None;
            Enter(State.Provision);
            if (p == MyGame.Provision.PitchPot)
            {
                Vector3 aim = LockTarget != null ? ToLockTarget() : MoveDirection().sqrMagnitude > 0.01f ? MoveDirection() : transform.forward;
                aim.y = 0f;
                if (aim.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.LookRotation(aim);
                clips.PlayOnce("Toss", throwTime);
                Sfx.Instance?.HookThrow(transform.position + Vector3.up);
            }
            else
            {
                clips.PlayOnce("Heal", p == MyGame.Provision.WayBack ? wayBackTime * 0.6f : drinkTime);
                if (p == MyGame.Provision.WarmBroth || p == MyGame.Provision.BitterRoot)
                    Sfx.Instance?.Drink(transform.position + Vector3.up * 0.8f);
                else if (p == MyGame.Provision.SoddenSack)
                    Sfx.Instance?.Attack(sackSound, transform.position + Vector3.up, 0.9f, "sodden_sack");
                else if (p == MyGame.Provision.EmberTar)
                    Sfx.Instance?.TarSizzle(transform.position + Vector3.up);
                else
                    Sfx.Instance?.WayBack(transform.position + Vector3.up);
            }
            return true;
        }

        float ProvisionTime => usingProvision == MyGame.Provision.PitchPot ? throwTime
            : usingProvision == MyGame.Provision.WayBack ? wayBackTime : drinkTime;

        void UpdateProvision()
        {
            float time = ProvisionTime;
            if (!provisionDone && stateTime >= time * (usingProvision == MyGame.Provision.PitchPot ? 0.45f : 0.7f))
            {
                provisionDone = true;
                if (usingProvision == MyGame.Provision.PitchPot)
                {
                    float range = throwRange;
                    if (LockTarget != null)
                        range = Mathf.Min(range, Vector3.Distance(Flat(LockTarget.transform.position), Flat(transform.position)));
                    var pot = PitchPot.Throw(pitchPotModel, transform.position + Vector3.up * 1.2f + transform.forward * 0.3f,
                        transform.position + transform.forward * Mathf.Max(1.5f, range));
                    Threw?.Invoke(pot);
                }
                else if (usingProvision == MyGame.Provision.EmberTar)
                {
                    tarUntil = Time.time + tarDuration;
                    BurstAlongOar(24);
                }
                else if (usingProvision == MyGame.Provision.WarmBroth)
                    brothUntil = Time.time + brothDuration;
                else if (usingProvision == MyGame.Provision.SoddenSack)
                {
                    bool was = Alight;
                    Douse();
                    Found?.Invoke(usingProvision.Name, was ? "Out. You're steaming, but out" : "Nothing to put out. You're just wet now");
                }
                else if (usingProvision == MyGame.Provision.BitterRoot)
                {
                    bool was = Poisoned || Poison > 0f;
                    CurePoison();
                    Found?.Invoke(usingProvision.Name, was ? "The poison's gone. So is the taste of anything else" : "Nothing to cure. Still tastes awful");
                }
            }
            if (stateTime < time)
                return;
            if (usingProvision == MyGame.Provision.WayBack && WorldState.Instance != null)
            {
                SetLockTarget(null);
                Teleport(WorldState.Instance.RespawnPosition, true, true);
                washedAt = Time.time; // (and up out of the black)
                Found?.Invoke(usingProvision.Name, "Back where you last Rested");
            }
            ToFreeAndConsume();
        }

        // ------------------------------------------------------------ alight

        float alightUntil = -1f, nextCrackle, flameDebt;
        Light alightGlow;
        bool warnedAlight;

        public bool Alight => Time.time < alightUntil && IsAlive;
        public float AlightLeft => Mathf.Max(0f, alightUntil - Time.time);

        // Caught by fire: alight for alightTime (already alight: `more` longer, alightMore if not said; never past
        // alightMost from now).
        public void SetAlight(float more = -1f)
        {
            if (!IsAlive || CurrentState == State.Sinking)
                return;
            bool was = Alight;
            alightUntil = was ? Mathf.Min(Time.time + alightMost, alightUntil + (more >= 0f ? more : alightMore)) : Time.time + alightTime;
            if (was)
                return;
            Sfx.Instance?.Attack(catchSound, transform.position + Vector3.up, 0.9f, "apprentice_catch");
            nextCrackle = Time.time + 0.3f;
            if (!warnedAlight)
            {
                warnedAlight = true; // (said once: after that, the flames say it)
                Warned?.Invoke("Alight", "Water puts it out. So does a Sodden Sack, or a Rest");
            }
        }

        // The flames out (a Sodden Sack, the water, a Rest).
        public void Douse()
        {
            bool was = Alight;
            alightUntil = -1f;
            if (alightGlow != null)
                alightGlow.enabled = false;
            if (was)
                for (int i = 0; i < 12; i++) // (a hiss of steam)
                    Effects.Instance?.Smoke(transform.position + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.4f, 1.4f), Random.Range(-0.3f, 0.3f)), 0.5f);
        }

        void UpdateAlight(float dt)
        {
            bool on = Alight;
            if (alightGlow == null && on)
            {
                alightGlow = new GameObject("Alight Glow").AddComponent<Light>();
                alightGlow.transform.SetParent(transform, false);
                alightGlow.transform.localPosition = Vector3.up * 1.0f;
                alightGlow.type = LightType.Point;
                alightGlow.color = new Color(1f, 0.55f, 0.2f);
                alightGlow.range = 4f;
                alightGlow.shadows = LightShadows.None;
            }
            if (alightGlow != null)
                alightGlow.enabled = on;
            if (!on)
                return;
            if (Shallows.In(transform.position + Vector3.up * 0.1f))
            {
                Douse(); // (into the water: out)
                return;
            }
            Health = Mathf.Max(0f, Health - alightHealthPerSecond * dt);
            Stamina = Mathf.Max(0f, Stamina - alightStaminaPerSecond * dt);
            lastStaminaUse = Time.time; // (no breath back while you burn)
            alightGlow.intensity = 1.6f + 0.6f * Mathf.PerlinNoise(Time.time * 9f, 0.5f);
            flameDebt += dt * 34f;
            for (; flameDebt >= 1f; flameDebt -= 1f)
                Effects.Instance?.Flame(transform.position + new Vector3(Random.Range(-0.28f, 0.28f), Random.Range(0.2f, 1.3f), Random.Range(-0.28f, 0.28f)),
                    Vector3.up * Random.Range(1.2f, 2.0f), Random.Range(0.3f, 0.5f), Random.Range(0.13f, 0.22f));
            if (Time.time >= nextCrackle)
            {
                nextCrackle = Time.time + 0.55f;
                Sfx.Instance?.Attack(burningSound, transform.position + Vector3.up, 0.55f, "apprentice_burning");
            }
            if (Health <= 0f)
                Die();
        }

        // ------------------------------------------------------------ poison

        float poisonedUntil = -1f, lastPoisonAt = -10f, nextPoisonMote;

        public float Poison { get; private set; }                 // the build-up, 0 .. poisonMax
        public bool Poisoned => Time.time < poisonedUntil;          // full: losing health until it wears off (or is cured)
        public float PoisonFraction => Mathf.Clamp01(Poison / poisonMax);

        // Poison taken in (a Drowned's spit). Full, you're poisoned. (Already poisoned, more changes nothing.)
        public void AddPoison(float amount)
        {
            if (!IsAlive || amount <= 0f || Poisoned)
                return;
            lastPoisonAt = Time.time;
            Poison = Mathf.Min(poisonMax, Poison + amount);
            if (Poison >= poisonMax)
            {
                poisonedUntil = Time.time + poisonedTime;
                Warned?.Invoke("Poisoned", "A Bitter Root cures it. So does a Rest");
            }
        }

        public void CurePoison()
        {
            Poison = 0f;
            poisonedUntil = -1f;
        }

        void UpdatePoison(float dt)
        {
            if (Poisoned)
            {
                Health = Mathf.Max(0f, Health - poisonPerSecond * dt);
                Poison = poisonMax * Mathf.Clamp01((poisonedUntil - Time.time) / poisonedTime); // (draining as it wears off)
                if (Time.time >= nextPoisonMote)
                {
                    nextPoisonMote = Time.time + 0.18f;
                    Effects.Instance?.Wisp(transform.position + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.3f, 1f), Random.Range(-0.3f, 0.3f)),
                        new Color(0.55f, 0.9f, 0.3f), Vector3.up * 0.6f, 0.7f);
                }
                if (Health <= 0f)
                    Die();
                else if (!Poisoned)
                    CurePoison();
            }
            else if (Poison > 0f && Time.time - lastPoisonAt > poisonDecayDelay)
                Poison = Mathf.Max(0f, Poison - poisonDecayPerSecond * dt);
        }

        // What lasts after a Provision: the tar's flames along the blade, the broth's slow mending.
        void UpdateProvisionEffects(float dt)
        {
            if (!IsAlive)
            {
                tarUntil = brothUntil = -1f;
                return;
            }
            UpdatePoison(dt);
            UpdateAlight(dt);
            if (Mending)
            {
                Health = Mathf.Min(maxHealth, Health + brothAmount / brothDuration * dt);
                if (Time.time >= nextMote)
                {
                    nextMote = Time.time + 0.2f;
                    Effects.Instance?.Wisp(transform.position + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.3f, 0.9f), Random.Range(-0.3f, 0.3f)),
                        new Color(1f, 0.72f, 0.4f), Vector3.up * 0.8f, 0.8f);
                }
            }
            if (Tarred)
                BurstAlongOar(Time.deltaTime * 22f);
        }

        float oarEmitDebt;

        // Flames licking along the oar's blade (and up its neck).
        void BurstAlongOar(float count)
        {
            if (swingTrail == null || swingTrail.tip == null || swingTrail.inner == null)
                return;
            oarEmitDebt += count;
            for (; oarEmitDebt >= 1f; oarEmitDebt -= 1f)
            {
                Vector3 at = Vector3.Lerp(swingTrail.inner.position, swingTrail.tip.position, Random.Range(0.35f, 1f));
                Effects.Instance?.Flame(at, Vector3.up * Random.Range(0.6f, 1.4f), Random.Range(0.2f, 0.4f), Random.Range(0.08f, 0.16f));
            }
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        void TryHeal()
        {
            if (HealingCharges <= 0)
            {
                Announce("no Healing charges");
                return;
            }
            HealingCharges--;
            Enter(State.Healing);
            clips.PlayOnce("Heal", healDuration);
            Sfx.Instance?.Heal(transform.position + Vector3.up * 0.7f);
        }

        // ------------------------------------------------------------ damage, death, rest

        float wadeFactor = 1f;
        Vector3 wadeDrift;
        int wadeFrame = -10;
        bool Wading => Time.frameCount - wadeFrame <= 1;

        // Wading through something that drags at you (the Anchoress's Undertow), for this frame: slower, and pulled.
        public void Wade(float factor, Vector3 drift)
        {
            wadeFactor = factor;
            wadeDrift = drift;
            wadeFrame = Time.frameCount;
        }

        // Harm over time (standing in something that hurts): no stagger, no knockback, and no blocking it; only a
        // dash's i-frames slip it. True if it hurt.
        public bool TakeTickDamage(float damage)
        {
            if (!IsAlive || CurrentState == State.Ceremony || CurrentState == State.Waking
                || (CurrentState == State.Dashing && stateTime >= iFrameStart && stateTime <= iFrameEnd))
                return false;
            Health = Mathf.Max(0f, Health - damage);
            Sfx.Instance?.Hurt(transform.position + Vector3.up, 0.4f);
            CameraRig.Instance?.Shake(0.05f);
            Announce($"-{damage:0} (over time)");
            if (Health <= 0f)
                Die();
            return true;
        }

        // `blockable` false: no guard stops it (a gout of fire; only a dodge or a sidestep escapes it).
        public Defence TakeHit(float damage, Vector3 knock, Soured attacker = null, bool blockable = true, bool unavoidable = false)
        {
            if (unavoidable && CurrentState != State.Dead && CurrentState != State.Rowing && CurrentState != State.Sinking)
                blockable = false; // (no dodging it either: only cover saves you)
            else if (Invulnerable)
            {
                if (CurrentState == State.Dashing)
                    Announce("dodged");
                return Defence.Dodged;
            }
            if (blockable && CurrentState == State.Blocking && Facing(attacker != null ? attacker.transform.position : transform.position - knock))
                return Block(damage, knock, attacker);
            Health = Mathf.Max(0f, Health - damage);
            CloseMenu(); // a blow ends any browsing
            Sfx.Instance?.Hurt(transform.position + Vector3.up);
            knockback = knock;
            invulnerableUntil = Time.time + postHitInvulnerability;
            buffered = Act.None;
            HitStop.Trigger(0.08f);
            CameraRig.Instance?.Shake(0.3f);
            Announce($"-{damage:0}");
            if (Health <= 0f)
                Die();
            else
                EnterStagger(staggerDuration, "Hit");
            return Defence.Taken;
        }

        void StartBlock()
        {
            Enter(State.Blocking);
            blockStartedAt = Time.time;
            perfectArmed = Time.time - lastBlockRelease >= blockSpamCooldown; // no mashing your way to a parry
            clips.Loop("Block", 0.05f);
        }

        bool Facing(Vector3 from)
        {
            Vector3 to = from - transform.position;
            to.y = 0f;
            return to.sqrMagnitude < 0.001f || Vector3.Angle(transform.forward, to) <= blockHalfAngle;
        }

        Defence Block(float damage, Vector3 knock, Soured attacker)
        {
            Vector3 towards = attacker != null ? attacker.transform.position - transform.position : -knock;
            towards.y = 0f;
            Vector3 contact = transform.position + towards.normalized * 0.6f + Vector3.up * 0.9f;
            if (perfectArmed && Time.time - blockStartedAt <= perfectWindow)
            {
                HitStop.Trigger(0.18f);
                CameraRig.Instance?.Shake(0.25f);
                Effects.Instance?.ParryFlash(contact, towards.normalized);
                Sfx.Instance?.Parry(contact);
                clips.PlayOnce("Parry", 0.3f);
                blockClipUntil = Time.time + 0.3f;
                invulnerableUntil = Time.time + 0.2f;
                Announce("PERFECT BLOCK");
                return Defence.Parried; // the attacker is stunned by the caller
            }

            Stamina = Mathf.Max(0f, Stamina - blockStaminaCost);
            lastStaminaUse = Time.time;
            Health = Mathf.Max(0f, Health - damage * blockChip);
            knockback = knock * 0.6f;
            HitStop.Trigger(0.06f);
            CameraRig.Instance?.Shake(0.12f);
            Effects.Instance?.BlockSpark(contact, towards.normalized);
            Sfx.Instance?.BlockClang(contact, 0.7f);
            if (Health <= 0f)
                Die();
            else if (Stamina <= 0f)
            {
                Announce("guard broken");
                EnterStagger(guardBreakDuration, "Hit");
            }
            else
                Announce("blocked");
            return Defence.Blocked;
        }

        // Stopped in time (the Hour's doing): held where they stand, mid-motion, drained grey like the stopped Hall, a
        // moment; nothing they press does anything. A dodge's moment of grace (or a blow's) slips it. True if it took.
        public bool StopInTime(float duration)
        {
            if (!IsAlive || Invulnerable || CurrentState == State.Ceremony || CurrentState == State.Rowing || CurrentState == State.Sinking)
                return false;
            stateAfterStagger = State.Free;
            Enter(State.Staggered);
            stateDuration = duration;
            buffered = Act.None;
            knockback = Vector3.zero;
            HeldInTime = true;
            clips.SetTempo(0f);
            Shader.SetGlobalFloat(HeldId, 1f);
            return true;
        }

        public bool HeldInTime { get; private set; }

        // Cowed (a Boss's scream, the Hold's as it turns): braced behind the oar where they stand, a while; nothing
        // they press does anything. Not a blow: no harm, nothing to slip. True if it took.
        public bool Cower(float duration)
        {
            if (!IsAlive || CurrentState == State.Ceremony || CurrentState == State.Rowing || CurrentState == State.Sinking
                || CurrentState == State.Waking)
                return false;
            stateAfterStagger = State.Free;
            Enter(State.Staggered);
            stateDuration = duration;
            buffered = Act.None;
            knockback = Vector3.zero;
            clips.PlayOnce("Block", 0.3f); // (the guard up, held)
            Cowering = true;
            return true;
        }

        public bool Cowering { get; private set; }

        // The scream over: free again at once.
        public void StopCowering()
        {
            if (Cowering && CurrentState == State.Staggered)
                stateDuration = 0f;
            Cowering = false;
        }

        // Slowed a while (caught in the Widow's veil, held in the stillness): walking `factor` as fast, `duration` long.
        public void Slow(float factor, float duration)
        {
            if (!IsAlive)
                return;
            slowFactor = Mathf.Clamp01(factor);
            slowedUntil = Mathf.Max(slowedUntil, Time.time + duration);
        }

        public bool Slowed => Time.time < slowedUntil;
        float SlowFactor => Slowed ? slowFactor : 1f;
        float slowedUntil, slowFactor = 1f;
        static readonly int HeldId = Shader.PropertyToID("_HallHeld");

        void ReleaseFromTime()
        {
            HeldInTime = false;
            clips.SetTempo(1f);
            Shader.SetGlobalFloat(HeldId, 0f);
        }

        void EnterStagger(float duration, string clip)
        {
            Cowering = false;
            if (HeldInTime)
                ReleaseFromTime(); // (struck: knocked back into time)
            stateAfterStagger = State.Free;
            Enter(State.Staggered);
            stateDuration = duration;
            clips.PlayOnce(clip, duration);
        }

        // The fall: the killing blow freezes, then time slows as the Apprentice reels, drops to their knees and lets the
        // oar go; the camera closes in on them alone; the bow lantern flares, gutters and goes out, its light drifting
        // away; they slump, and their Shade rises from the body. Then the phrase, and the dark.
        void Die()
        {
            CurePoison();
            Douse();
            Enter(State.Dead);
            snuffSounded = false;
            clips.PlayOnce("Death", deathDuration);
            Sfx.Instance?.DeathToll(transform.position);
            HitStop.Trigger(0.22f);
            HitStop.Slow(0.3f, 1.6f);
            CameraRig.Instance?.Mourn(true);
            CameraRig.Instance?.Shake(0.4f);
            GetComponent<BowLantern>()?.Snuff(snuffDelay, snuffDuration);
            // Every Obol stays behind with the Shade (and an older Shade, never reached, is lost).
            int carried = Obols;
            Obols = 0;
            var ghosts = GetComponent<DashGhosts>();
            Shade.Leave(this, carried, ghosts != null ? ghosts.ghostMaterial : null, deathDuration);
            if (carried > 0)
                ObolsChanged?.Invoke(-carried);
            Announce("the Apprentice fell");
            Died?.Invoke();
        }

        void Respawn()
        {
            Vector3 point = WorldState.Instance != null ? WorldState.Instance.RespawnPosition : lastSafeGround;
            Teleport(point);
            RestoreFully();
            CameraRig.Instance?.Mourn(false);
            GetComponent<BowLantern>()?.Relight();
            WorldState.Instance?.ReformAllSoured();
            Announce("woke at the Mooring post");
            Woke?.Invoke();
        }

        // ------------------------------------------------------------ the Hook

        HookPost hookPost;
        Vector3 hookFrom, hookStep;
        float hookDuration;
        LineRenderer tether;

        public const string HookHint = "Hold {hook} to aim, let go to throw: pull yourself to a hook post, or yank a Soured to you";

        public void GrantHook()
        {
            GiveHook();
            Found?.Invoke("The Hook", HookHint);
        }

        public void GiveHook() => HasHook = true; // (no fanfare: see ReceiveKeyItem)

        // ------------------------------------------------------------ the Stroke

        public const string StrokeHint = "Hold {heavy} and let go: the oar pulls like the tide, and what it meets is moved";

        public void GiveStroke() => HasStroke = true; // (no fanfare: see ReceiveKeyItem)

        // ------------------------------------------------------------ the Vault

        public const string VaultHint = "Press {vault}: plant the oar and leap. Over gaps and low walls, and over what's low";

        public void GiveVault() => HasVault = true; // (no fanfare: see ReceiveKeyItem)

        enum VaultPhase { Plant, Flight, Fall }
        VaultPhase vaultPhase;
        Vector3 vaultDirection;
        float vaultSpeed, vaultFloor, vaultVertical, vaultCarry;
        bool vaultOnto;
        Vector3 lastPlanar;

        public event System.Action Landed; // (tests)

        // Where the camera looks: you, but in a vault the ground you're over (it doesn't leap with you: the world
        // would bob; it eases to a higher ledge once you're down on it).
        public Vector3 CameraFocus
        {
            get
            {
                Vector3 at = transform.position;
                if (CurrentState == State.Vaulting)
                    at.y = Mathf.Min(at.y, vaultFloor);
                return at;
            }
        }

        // Off the ground in a vault, high enough that what's low passes under (a ring, a sweep, a charge).
        public bool Airborne => CurrentState == State.Vaulting && (vaultPhase == VaultPhase.Flight || vaultPhase == VaultPhase.Fall)
                                && !Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, airborneAbove + 0.1f, ~0, QueryTriggerInteraction.Ignore);

        // Plant the oar and leap: always the same distance, where you steer (or face); locked on to a Soured in reach,
        // onto it, to land at its feet.
        void StartVault()
        {
            if (!HasVault)
                return;
            if (!CanSpend(vaultStaminaCost))
            {
                Announce("no stamina");
                return;
            }
            Spend(vaultStaminaCost);
            Vector3 move = MoveDirection();
            Vector3 direction = move.sqrMagnitude > 0.001f ? move.normalized : transform.forward;
            float distance = vaultDistance;
            if (LockTarget != null)
            {
                Vector3 to = ToLockTarget();
                if (to.sqrMagnitude > 0.01f)
                {
                    direction = to.normalized;
                    if (to.magnitude <= vaultLockReach)
                        distance = Mathf.Max(0.5f, to.magnitude - LockTarget.radius - 0.6f);
                }
            }
            vaultDirection = direction;
            vaultSpeed = distance / vaultFlight;
            vaultFloor = transform.position.y;
            vaultOnto = LockTarget != null && distance < vaultDistance;
            vaultCarry = Mathf.Min(new Vector3(lastPlanar.x, 0f, lastPlanar.z).magnitude, moveSpeed); // (planted on the run: still going)
            knockback = Vector3.zero;
            Enter(State.Vaulting);
            vaultPhase = VaultPhase.Plant;
            clips.PlayOnce("VaultPlant", vaultPlant);
            Sfx.Instance?.Attack(vaultPlantSound, transform.position + direction * 0.6f, 1f, "vault_plant");
            Announce("vault");
        }

        // The arc's height above where it was planted, `u` of the way through: up smoothly (lifted on the oar, no snap
        // off the ground) to its top, then falling as anything falls.
        float VaultArc(float u) => u < vaultPeakAt
            ? vaultHeight * Mathf.SmoothStep(0f, 1f, u / vaultPeakAt)
            : vaultHeight * (1f - Mathf.Pow((u - vaultPeakAt) / (1f - vaultPeakAt), 2f));

        void TurnToVault(float dt)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(vaultDirection), turnSpeed * dt);
        }

        Vector3 UpdateVault(float dt)
        {
            switch (vaultPhase)
            {
                case VaultPhase.Plant:
                    TurnToVault(dt);
                    if (stateTime >= vaultPlant)
                    {
                        vaultPhase = VaultPhase.Flight;
                        stateTime = 0f;
                        clips.PlayOnce("Vault", vaultFlight);
                    }
                    return vaultDirection * vaultCarry;

                case VaultPhase.Flight:
                {
                    float u = Mathf.Clamp01(stateTime / vaultFlight);
                    if (u > vaultPeakAt && controller.isGrounded)
                    {
                        Touchdown(); // (on a ledge higher than it left from)
                        return Vector3.zero;
                    }
                    TurnToVault(dt);
                    vaultVertical = (vaultFloor + VaultArc(u) - transform.position.y) / Mathf.Max(dt, 1e-4f);
                    if (u >= 1f)
                    {
                        vaultPhase = VaultPhase.Fall; // (still in the air: lower ground, or the water)
                        vaultVertical = Mathf.Min(vaultVertical, -2f * vaultHeight / ((1f - vaultPeakAt) * vaultFlight));
                        verticalVelocity = vaultVertical;
                    }
                    return vaultDirection * vaultSpeed;
                }

                default: // Fall
                    if (controller.isGrounded)
                    {
                        Touchdown();
                        return Vector3.zero;
                    }
                    return vaultDirection * vaultSpeed;
            }
        }

        // Down, and straight on: no hold. The leap's speed carries on a little as momentum you can steer out of (none
        // onto a target: you meant to stop there), and whatever was pressed just before landing happens now.
        void Touchdown()
        {
            verticalVelocity = -2f;
            knockback = vaultOnto ? Vector3.zero : vaultDirection * vaultSpeed * vaultSkid;
            clips.PlayOnce("VaultLand", 0.2f);
            Sfx.Instance?.Attack(vaultLandSound, transform.position, 0.8f, "vault_land");
            Landed?.Invoke();
            ToFreeAndConsume();
        }

        // ------------------------------------------------------------ taking things

        System.Action pendingTake;
        string ceremonyTitle, ceremonyHint;
        bool ceremonyAnnounced, ceremonyFlashed, ceremonyOar;
        System.Action ceremonyGrant; // (given at the flash: the oar changes in the light)
        Light ceremonyLight;

        // Stoop to pick an item up; it's taken (`take`) at the bottom of the stoop. A blow before then leaves it there.
        public void PickUp(Transform item, System.Action take)
        {
            Vector3 to = item.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(to);
            pendingTake = take;
            buffered = Act.None;
            Enter(State.PickingUp);
            clips.PlayOnce("Pickup", pickupDuration);
        }

        // A key item (an Ability): held up high for a moment, the world dimming and the camera easing in, a cold burst
        // of light and its motif; then its banner. Untouchable meanwhile.
        // grantAtFlash: it's given at the flash at the top (the Drowned Moon going into the blade), not as it's lifted.
        public void ReceiveKeyItem(string title, string hint, System.Action grant, bool grantAtFlash = false) =>
            Ceremony(title, hint, grant, false, grantAtFlash);

        // Where an item held up in the ceremony is: the hand.
        public Vector3 HeldPoint => hookBone != null ? hookBone.position : transform.position + Vector3.up * 1.4f;

        // At a Mooring post, with the Ferry Nails for it: the oar's next step, as a key item is received. It's hoisted
        // high, and in the flash at the top it becomes the next oar; then its name.
        public bool StrengthenOar()
        {
            var next = Equipment.NextOar;
            if (!Equipment.CanStrengthen || !IsAlive)
                return false;
            CloseMenu();
            Ceremony(next.Name, next.FoundLine, () => Equipment.Strengthen(), true);
            return true;
        }

        void Ceremony(string title, string hint, System.Action grant, bool oar, bool grantAtFlash = false)
        {
            ceremonyOar = oar;
            ceremonyGrant = null;
            if (oar || grantAtFlash)
                ceremonyGrant = grant;
            else
                grant();
            ceremonyTitle = title;
            ceremonyHint = hint;
            ceremonyAnnounced = ceremonyFlashed = false;
            buffered = Act.None;
            SetLockTarget(null);
            Enter(State.Ceremony);
            clips.PlayOnce(oar ? "RaiseOar" : "RaiseItem", ceremonyDuration);
            Sfx.Instance?.KeyItem(transform.position + Vector3.up);
            CameraRig.Instance?.SetZoom(0.72f);
            if (ceremonyLight == null)
            {
                ceremonyLight = new GameObject("Key Item Light").AddComponent<Light>();
                ceremonyLight.transform.SetParent(transform, false);
                ceremonyLight.type = LightType.Point;
                ceremonyLight.color = new Color(0.62f, 0.77f, 1f);
                ceremonyLight.range = 6f;
                ceremonyLight.shadows = LightShadows.None;
            }
            ceremonyLight.intensity = 0f;
            ceremonyLight.enabled = true;
        }

        void UpdateCeremony()
        {
            float t = stateTime / ceremonyDuration;
            Vector3 held = ceremonyOar ? transform.position + Vector3.up * 2.6f // (the blade, held high)
                : HeldPoint;
            ceremonyLight.transform.position = held + Vector3.up * 0.2f;
            // The light swells as it's lifted, flares at the top, and eases away as it's lowered.
            ceremonyLight.intensity = t < 0.3f ? 6f * (t / 0.3f) * (t / 0.3f) : 6f * Mathf.Clamp01((0.95f - t) / 0.65f);
            if (!ceremonyFlashed && t >= 0.28f)
            {
                ceremonyFlashed = true;
                Effects.Instance?.KeyItemRing(held);
                ceremonyGrant?.Invoke();
                ceremonyGrant = null;
            }
            if (!ceremonyAnnounced && t >= 0.4f)
            {
                ceremonyAnnounced = true;
                Found?.Invoke(ceremonyTitle, ceremonyHint);
            }
            if (t >= 1f)
            {
                ceremonyLight.enabled = false;
                CameraRig.Instance?.SetZoom(1f);
                ToFreeAndConsume();
            }
        }

        // Something found for good, announced (the HUD's banner): a title and a hint.
        public void AnnounceFind(string title, string hint) => Found?.Invoke(title, hint);

        // Loading a save: the Obols carried, the most Healing charges they can carry, the Abilities; health and charges full.
        public void Restore(int obols, int healingChargeMax, bool hook, bool stroke = false, bool vault = false)
        {
            HasStroke = stroke;
            HasVault = vault;
            ApplyUpgrades(); // (the Warm Stones and Held Breaths its Equipment was given back)
            Obols = Mathf.Max(0, obols);
            maxHealingCharges = Mathf.Max(1, healingChargeMax);
            HasHook = hook;
            RestoreFully();
        }

        // Found: a lasting thing (a Warm Stone, a Held Breath, an Ember), into the Satchel (and onto the belt, if there's
        // room) till it's used.
        public void FindLasting(Provision p)
        {
            Equipment.AddProvision(p);
            Found?.Invoke(p == MyGame.Provision.WarmStone ? "A Warm Stone" : p == MyGame.Provision.HeldBreath ? "A Held Breath" : "An Ember",
                p == MyGame.Provision.WarmStone ? "More health, for good" : p == MyGame.Provision.HeldBreath ? "More stamina, for good"
                : "One more flame to heal with");
        }

        // A lasting thing used (from the Satchel page, or the belt): taken in, for good. False if there's none.
        public bool UseLasting(Provision p)
        {
            if (p == null || !p.Lasting || !Equipment.SpendProvision(p))
                return false;
            if (p == MyGame.Provision.WarmStone)
                AddWarmStone();
            else if (p == MyGame.Provision.HeldBreath)
                AddHeldBreath();
            else
                AddHealingCharge();
            return true;
        }

        public void AddHealingCharge()
        {
            maxHealingCharges++;
            HealingCharges = Mathf.Min(HealingCharges + 1, maxHealingCharges);
            Found?.Invoke("An Ember", "One more flame to heal with");
        }

        float baseHealth = -1f, baseStamina = -1f; // (the start, before any Warm Stone or Held Breath)

        public float BaseHealth { get { TakeBase(); return baseHealth; } }
        public float BaseStamina { get { TakeBase(); return baseStamina; } }

        void TakeBase()
        {
            if (baseHealth < 0f)
            {
                baseHealth = maxHealth;
                baseStamina = maxStamina;
            }
        }

        // What's been found, in health and stamina (and the lot, whole).
        void ApplyUpgrades()
        {
            TakeBase();
            maxHealth = baseHealth + Equipment.WarmStones * healthPerStone;
            maxStamina = baseStamina + Equipment.HeldBreaths * staminaPerBreath;
        }

        public void AddWarmStone()
        {
            Equipment.AddWarmStone();
            ApplyUpgrades();
            Health = Mathf.Min(maxHealth, Health + healthPerStone);
            Found?.Invoke("A Warm Stone", "More health, for good");
        }

        public void AddHeldBreath()
        {
            Equipment.AddHeldBreath();
            ApplyUpgrades();
            Stamina = Mathf.Min(maxStamina, Stamina + staminaPerBreath);
            Found?.Invoke("A Held Breath", "More stamina, for good");
        }

        public void AddFerryNail()
        {
            Equipment.AddFerryNail();
            var next = Equipment.NextOar;
            Found?.Invoke("A Ferry Nail", next == null ? "The oar will grow no stronger. You keep it anyway."
                : Equipment.CanStrengthen ? "Enough to strengthen the oar, at a Mooring post"
                : $"{Equipment.FerryNails} of the {next.Cost} the oar's next step asks");
        }

        // The Soured the Hook would catch: the one locked on to (in reach), or the nearest in reach ahead, in the open.
        Soured FoeInReach(Vector3 facing)
        {
            facing.y = 0f;
            bool Reachable(Soured s)
            {
                if (s == null || !s.Targetable || !s.isActiveAndEnabled)
                    return false;
                Vector3 to = s.transform.position - transform.position;
                to.y = 0f;
                return to.magnitude <= hookRange && to.magnitude > 0.8f && ClearTo(s);
            }
            if (Reachable(LockTarget))
                return LockTarget;
            Soured best = null;
            float bestScore = float.MaxValue;
            foreach (var s in WorldState.AllSoured)
            {
                if (!Reachable(s))
                    continue;
                Vector3 to = s.transform.position - transform.position;
                to.y = 0f;
                float angle = Vector3.Angle(facing, to);
                if (angle > hookAimAngle)
                    continue;
                float score = to.magnitude + angle * 0.05f;
                if (score < bestScore)
                {
                    best = s;
                    bestScore = score;
                }
            }
            return best;
        }

        // Nothing solid between the Apprentice and it (characters don't count).
        bool ClearTo(Soured s)
        {
            Vector3 from = transform.position + Vector3.up * 1f, to = s.transform.position + Vector3.up * 1f;
            foreach (var hit in Physics.RaycastAll(from, (to - from).normalized, Vector3.Distance(from, to), ~0, QueryTriggerInteraction.Ignore))
                if (!(hit.collider is CharacterController))
                    return false;
            return true;
        }

        Soured hookFoe;
        HookResult hookResult;
        float hookFoeReadyAt, hookCaughtAt;

        // The Hook thrown at a Soured: it flies out, catches, and yanks it over (or tears its guard away).
        void StartHookFoe(Soured foe)
        {
            hookFoe = foe;
            hookPost = null;
            hookFrom = transform.position;
            hookStep = Vector3.zero;
            hookCaughtAt = -1f;
            Vector3 to = foe.transform.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(to);
            hookDuration = Mathf.Clamp(to.magnitude / 30f, 0.12f, 0.3f); // (the throw's flight)
            Stamina = Mathf.Max(0f, Stamina - hookFoeStamina);
            lastStaminaUse = Time.time;
            hookFoeReadyAt = Time.time + hookFoeCooldown;
            buffered = Act.None;
            Enter(State.Hooking);
            clips.PlayOnce("HookThrow", hookDuration);
            Sfx.Instance?.HookThrow(transform.position + Vector3.up);
            if (tether == null)
                tether = BuildTether();
            tether.enabled = true;
            if (hookHeadModel != null)
            {
                hookHead = Instantiate(hookHeadModel);
                foreach (var c in hookHead.GetComponentsInChildren<Collider>())
                    Destroy(c);
                hookHeadRest = hookHeadModel.transform.localRotation;
            }
            hookInFlight = true;
        }

        void UpdateHookFoe()
        {
            Vector3 hand = hookBone != null ? hookBone.position : transform.position + Vector3.up * 0.75f + transform.right * 0.3f;
            Vector3 chest = hookFoe != null ? hookFoe.transform.position + Vector3.up * (hookFoe.barHeight * 0.5f) : hand;
            if (hookCaughtAt < 0f)
            {
                Vector3 end = Vector3.Lerp(hand, chest, Mathf.Clamp01(stateTime / hookDuration));
                tether.SetPosition(0, hand);
                tether.SetPosition(1, end);
                PlaceHookHead(end, chest - hand);
                if (stateTime < hookDuration)
                    return;
                // It catches.
                hookCaughtAt = stateTime;
                hookResult = hookFoe != null ? hookFoe.OnHooked(this) : HookResult.Shrugged;
                if (hookResult == HookResult.Shrugged)
                {
                    Sfx.Instance?.BlockClang(chest, 0.7f); // it glances off
                    Effects.Instance?.BlockSpark(chest, (hand - chest).normalized);
                }
                else
                {
                    Sfx.Instance?.HookCatch(chest);
                    clips.Loop("HookPull", 0.05f);
                    CameraRig.Instance?.Shake(0.12f);
                }
            }
            tether.SetPosition(0, hand);
            tether.SetPosition(1, chest);
            PlaceHookHead(chest, chest - hand);
            // Held on while it's pulled over (a yank), a quick tug for a rip, a moment for a glance.
            float hold = hookResult == HookResult.Yanked ? 0.6f : hookResult == HookResult.Ripped ? 0.35f : 0.2f;
            bool done = stateTime - hookCaughtAt >= hold && (hookResult != HookResult.Yanked || hookFoe == null || !hookFoe.Yanked);
            if (done)
            {
                hookFoe = null;
                ToFreeAndConsume();
            }
        }

        void StartHook(HookPost post)
        {
            hookFoe = null;
            hookPost = post;
            hookFrom = transform.position;
            hookDuration = Mathf.Max(0.2f, Vector3.Distance(hookFrom, post.LandingPosition) / hookSpeed);
            Vector3 to = post.LandingPosition - hookFrom;
            to.y = 0f;
            if (to.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(to);
            buffered = Act.None;
            Enter(State.Hooking);
            clips.PlayOnce("HookThrow", hookThrowTime);
            Sfx.Instance?.HookThrow(transform.position + Vector3.up);
            if (tether == null)
                tether = BuildTether();
            tether.enabled = true;
            // The Hook itself flies out along the tether (the one at the hip hides meanwhile).
            if (hookHeadModel != null)
            {
                hookHead = Instantiate(hookHeadModel);
                foreach (var c in hookHead.GetComponentsInChildren<Collider>())
                    Destroy(c);
                hookHeadRest = hookHeadModel.transform.localRotation;
            }
            hookInFlight = true;
        }

        // The tether flies out to the ring, catches, and pulls the Apprentice along a low arc to the post's platform.
        void UpdateHook()
        {
            if (hookFoe != null || hookPost == null)
            {
                UpdateHookFoe();
                return;
            }
            Vector3 hand = hookBone != null ? hookBone.position : transform.position + Vector3.up * 0.75f + transform.right * 0.3f;
            Vector3 ring = hookPost.RingPosition;
            if (stateTime < hookThrowTime)
            {
                Vector3 end = Vector3.Lerp(hand, ring, stateTime / hookThrowTime);
                tether.SetPosition(0, hand);
                tether.SetPosition(1, end);
                PlaceHookHead(end, ring - hand);
                return;
            }
            float before = stateTime - Time.deltaTime;
            if (before < hookThrowTime)
            {
                Sfx.Instance?.HookCatch(ring); // it catches: the pull starts
                clips.Loop("HookPull", 0.05f);
            }
            PlaceHookHead(ring, ring - hand);
            float u = Mathf.Clamp01((stateTime - hookThrowTime) / hookDuration);
            float eased = u * u * (3f - 2f * u);
            float arc = hookPost.arc >= 0f ? hookPost.arc : hookArc; // (a post can ask for a higher arc: over a railing)
            Vector3 target = Vector3.Lerp(hookFrom, hookPost.LandingPosition, eased) + Vector3.up * (arc * Mathf.Sin(u * Mathf.PI));
            hookStep = target - transform.position;
            tether.SetPosition(0, hand);
            tether.SetPosition(1, ring);
            if (u >= 1f)
            {
                lastSafeGround = hookPost.LandingPosition;
                ToFreeAndConsume();
            }
        }

        GameObject hookHead;
        Quaternion hookHeadRest;
        bool hookInFlight;
        Transform hookBone;
        AudioSource whirl;

        void PlaceHookHead(Vector3 at, Vector3 towards)
        {
            if (hookHead == null)
                return;
            towards.y = 0f;
            hookHead.transform.SetPositionAndRotation(at,
                (towards.sqrMagnitude > 0.001f ? Quaternion.LookRotation(towards) : transform.rotation) * hookHeadRest);
        }

        SwingTrail swingTrail;
        SkinnedMeshRenderer bodyRenderer;
        int hookSlot = -1;
        MaterialPropertyBlock hookGlow;
        static readonly Color HookColour = new Color(0.62f, 0.77f, 1f);

        // In the air, a soft dark disc on the ground under you: smaller and fainter the higher you are; none over the
        // water (nothing to land on).
        Transform vaultShadow;
        Mesh vaultShadowMesh;
        float vaultShadowFade;
        public bool VaultShadowShown => vaultShadow != null && vaultShadow.gameObject.activeSelf; // (tests)

        void UpdateVaultShadow()
        {
            if (vaultShadowMaterial == null)
                return;
            bool aloft = CurrentState == State.Vaulting;
            vaultShadowFade = Mathf.MoveTowards(vaultShadowFade, aloft ? 1f : 0f, Time.deltaTime / (aloft ? 0.08f : 0.12f));
            bool over = Physics.Raycast(transform.position + Vector3.up * 0.2f, Vector3.down, out var hit, 8f, ~0, QueryTriggerInteraction.Ignore)
                        && hit.point.y > waterLevel;
            if (vaultShadow == null)
            {
                if (vaultShadowFade <= 0f)
                    return;
                var go = new GameObject("Vault Shadow", typeof(MeshFilter), typeof(MeshRenderer));
                vaultShadow = go.transform;
                vaultShadowMesh = new Mesh { name = "Vault Shadow" };
                vaultShadowMesh.vertices = new[] { new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f) };
                vaultShadowMesh.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
                vaultShadowMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                vaultShadowMesh.colors = new Color[4];
                go.GetComponent<MeshFilter>().sharedMesh = vaultShadowMesh;
                var r = go.GetComponent<MeshRenderer>();
                r.sharedMaterial = vaultShadowMaterial;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            bool show = vaultShadowFade > 0f && over;
            if (vaultShadow.gameObject.activeSelf != show)
                vaultShadow.gameObject.SetActive(show);
            if (!show)
                return;
            float high = Mathf.Clamp01((transform.position.y - hit.point.y) / Mathf.Max(0.1f, vaultHeight));
            vaultShadow.position = hit.point + Vector3.up * 0.03f;
            vaultShadow.localScale = Vector3.one * Mathf.Lerp(1.4f, 0.9f, high); // (the dot's alpha falls off fast: bigger than the Apprentice)
            var c = new Color(0f, 0f, 0f, Mathf.Lerp(0.85f, 0.6f, high) * vaultShadowFade);
            vaultShadowMesh.colors = new[] { c, c, c, c };
        }

        // The Hook at the hip: shown once it's been found, hidden while it's out on the tether. Whenever it's out
        // (whirled, flying, held up) its dark iron glows faint cold blue so it reads at night; brightly when held up.
        void LateUpdate()
        {
            if (hookBone != null)
                hookBone.localScale = HasHook && !hookInFlight ? Vector3.one : Vector3.one * 0.0001f;
            if (lanternBone != null) // on the boat's bow while rowing, not at the hip; on the floor in the opening, till taken
                lanternBone.localScale = LanternOnTheBow || lanternOnTheFloor ? Vector3.one * 0.0001f : Vector3.one;
            float glow = CurrentState == State.Ceremony ? 1.6f + 0.5f * Mathf.Sin(Time.time * 6f)
                       : AimingHook && CurrentState == State.Free || CurrentState == State.Hooking ? 0.7f : 0f;
            UpdateVaultShadow();
            if (hookSlot >= 0)
            {
                hookGlow.SetColor("_EmissionColor", HookColour * glow);
                bodyRenderer.SetPropertyBlock(hookGlow, hookSlot);
            }
            if (hookHead != null)
            {
                hookGlow.SetColor("_EmissionColor", HookColour * 0.9f);
                foreach (var r in hookHead.GetComponentsInChildren<Renderer>())
                    r.SetPropertyBlock(hookGlow);
            }
        }

        // The chain's whoosh while the Hook is whirled (aiming).
        void UpdateWhirl()
        {
            bool whirling = AimingHook && CurrentState == State.Free;
            if (whirl == null)
            {
                if (!whirling || Sfx.Instance == null || Sfx.Instance.hookWhirl == null || Sfx.Instance.hookWhirl.Length == 0)
                    return;
                whirl = gameObject.AddComponent<AudioSource>();
                whirl.clip = Sfx.Instance.hookWhirl[0];
                whirl.loop = true;
                whirl.playOnAwake = false;
                whirl.spatialBlend = 0.7f;
                whirl.volume = 0.5f;
            }
            if (whirling && !whirl.isPlaying)
                whirl.Play();
            else if (!whirling && whirl.isPlaying)
                whirl.Stop();
        }

        Transform framedHook;

        // While aiming the Hook: the camera leans towards where the post leads, so you see what it would reach
        // (lock-on framing takes precedence).
        void FrameHookTarget()
        {
            Transform frame = LockTarget == null && AimingHook && HookTarget != null
                ? (HookTarget.landing != null ? HookTarget.landing : HookTarget.transform) : null;
            if (frame == framedHook)
                return;
            framedHook = frame;
            if (LockTarget == null)
                CameraRig.Instance?.SetSecondary(frame, 0.45f);
        }

        LineRenderer BuildTether()
        {
            var line = new GameObject("Hook Tether").AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.positionCount = 2;
            line.widthMultiplier = 0.06f;
            line.useWorldSpace = true;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.sharedMaterial = Effects.Instance != null ? Effects.Instance.sparkMaterial : null;
            var colour = new Color(0.62f, 0.77f, 1f);
            line.startColor = colour;
            line.endColor = new Color(0.85f, 0.92f, 1f);
            line.enabled = false;
            return line;
        }

        public void GainObols(int amount)
        {
            if (amount <= 0)
                return;
            Obols += amount;
            ObolsChanged?.Invoke(amount);
        }

        public bool SpendObols(int amount)
        {
            if (amount > Obols)
                return false;
            Obols -= amount;
            ObolsChanged?.Invoke(-amount);
            return true;
        }

        public void RestoreFully()
        {
            CurePoison();
            Douse();
            Health = maxHealth;
            Stamina = maxStamina;
            HealingCharges = maxHealingCharges;
            knockback = Vector3.zero;
            buffered = Act.None;
            Enter(State.Free);
        }

        // Moves the Apprentice instantly. `onSafeGround`: the spot is solid, so washing ashore may return here.
        // Carried by something they stand on (a lift climbing): moved with it, through nothing.
        public void Carry(Vector3 delta)
        {
            controller.enabled = false;
            transform.position += delta;
            controller.enabled = true;
        }

        public void Teleport(Vector3 position, bool onSafeGround = true, bool snapCamera = true)
        {
            controller.enabled = false; // CharacterController overrides direct position changes
            transform.position = position;
            controller.enabled = true;
            verticalVelocity = 0f;
            if (onSafeGround)
                lastSafeGround = position;
            if (snapCamera)
                CameraRig.Instance?.SnapToTarget();
        }

        // ------------------------------------------------------------ the boat

        public Boat Boat { get; private set; }
        public bool LanternOnTheBow => CurrentState == State.Rowing && Boat != null && Boat.Rowing;
        public float hopTime = 0.45f; // stepping into the boat, or out of it
        enum RowPhase { Boarding, Rowing, Landing }
        RowPhase rowPhase;
        Vector3 hopFrom;
        Quaternion hopFromRotation;
        Dock landingAt;
        Transform lanternBone;

        // Into the boat (its "Row"): a hop down onto the seat, and the stick rows.
        public void Board(Boat boat)
        {
            if (CurrentState != State.Free && CurrentState != State.Dashing || boat.Rowing)
                return;
            SetLockTarget(null);
            CloseMenu();
            buffered = Act.None;
            Boat = boat;
            hopFrom = transform.position;
            hopFromRotation = transform.rotation;
            controller.enabled = false; // the boat carries the Apprentice now
            rowPhase = RowPhase.Boarding;
            Enter(State.Rowing);
            clips.Loop("RowIdle", 0.15f);
            boat.TakeRower(this);
            Announce("took the oars");
        }

        // Out of the boat at a dock (its "Step ashore"): the boat is tied up, and a hop up onto the jetty.
        public void StepAshore(Dock dock)
        {
            if (CurrentState != State.Rowing || rowPhase != RowPhase.Rowing || Boat == null)
                return;
            landingAt = dock;
            rowDrawing = false; // (the draw let go unspent)
            hopFrom = transform.position;
            hopFromRotation = transform.rotation;
            rowPhase = RowPhase.Landing;
            stateTime = 0f;
            clips.Loop("Idle", 0.1f);
            Boat.ReleaseRower(dock);
            Announce("stepped ashore");
        }

        void UpdateRowing(float dt, bool inMenu)
        {
            Nearby = null;
            switch (rowPhase)
            {
                case RowPhase.Boarding:
                {
                    float t = Mathf.Clamp01(stateTime / HopTime(hopFrom, Boat.seat.position));
                    transform.SetPositionAndRotation(Hop(hopFrom, Boat.seat.position, t), Quaternion.Slerp(hopFromRotation, Boat.seat.rotation, t));
                    if (t >= 1f)
                        rowPhase = RowPhase.Rowing;
                    break;
                }
                case RowPhase.Rowing:
                    if (inMenu)
                    {
                        OpenMenu.Tick(Input); // (a talk on the water: the oar rests meanwhile)
                        if (!OpenMenu.IsOpen)
                            OpenMenu = null;
                    }
                    // With the Stroke: the heavy held draws the oar back (no rowing meanwhile: fast water takes you back),
                    // let go charged it's the surge and the wave ahead of the bow; let go sooner, nothing.
                    if (HasStroke && !inMenu && !rowDrawing && !Boat.Coasting && Input.HeavyPressed && Stamina > 0f)
                    {
                        rowDrawing = true;
                        BeginDraw();
                        clips.Loop("RowDraw", 0.15f);
                    }
                    if (rowDrawing)
                    {
                        Boat.Tick(inMenu ? Vector3.zero : MoveDirection(), dt, drawing: true);
                        TickDraw(dt);
                        if (!Input.HeavyHeld || inMenu)
                        {
                            bool charged = strokeCharged;
                            rowDrawing = false;
                            StopStrokeVoice();
                            if (charged && !inMenu)
                                RowSurge();
                        }
                    }
                    else
                        Boat.Tick(inMenu ? Vector3.zero : MoveDirection(), dt);
                    transform.SetPositionAndRotation(Boat.seat.position, Boat.seat.rotation);
                    if (rowDrawing || Time.time < rowSurgeUntil)
                    {
                        // (drawn, or the surge's pull: their own clips)
                    }
                    else if (Boat.Effort > 0.05f)
                    {
                        clips.Loop("Row", 0.2f);
                        clips.SetLoopSpeed(Boat.StrokeSpeed);
                    }
                    else
                        clips.Loop("RowIdle", 0.3f);
                    if (!inMenu && Boat.DockInReach is Dock dock)
                    {
                        Nearby = dock;
                        if (Input.InteractPressed)
                            dock.Interact(this);
                    }
                    break;
                case RowPhase.Landing:
                {
                    float t = Mathf.Clamp01(stateTime / HopTime(hopFrom, landingAt.ashore.position));
                    Vector3 to = landingAt.ashore.position;
                    Vector3 face = to - hopFrom;
                    face.y = 0f;
                    transform.SetPositionAndRotation(Hop(hopFrom, to, t),
                        face.sqrMagnitude > 0.01f ? Quaternion.Slerp(hopFromRotation, Quaternion.LookRotation(face), t) : transform.rotation);
                    if (t >= 1f)
                    {
                        Boat = null;
                        Teleport(to, snapCamera: false); // (the controller's back; solid ground for washing ashore)
                        buffered = Act.None;
                        Enter(State.Free);
                    }
                    break;
                }
            }
        }

        // (a longer hop goes higher: from the boat round the far side of a landing, up over the jetty's edge, 2026-11-26)
        static Vector3 Hop(Vector3 from, Vector3 to, float t) =>
            Vector3.Lerp(from, to, UiKit.Smooth(0f, 1f, t))
            + Vector3.up * ((0.45f + 0.12f * Mathf.Max(0f, Vector3.Distance(from, to) - 1.5f)) * Mathf.Sin(t * Mathf.PI));

        // How long a hop takes: hopTime, a little longer for a longer one (0.8 s at most).
        float HopTime(Vector3 from, Vector3 to) => Mathf.Clamp(Vector3.Distance(from, to) / 5f, hopTime, 0.8f);

        // Into the water: a splash, and you go under while the screen dips to black; then you wash ashore.
        void GoUnder()
        {
            Douse(); // (the water puts it out, at least)
            Vector3 surface = new Vector3(transform.position.x, waterLevel + 0.1f, transform.position.z);
            Effects.Instance?.Splash(surface);
            Sfx.Instance?.Splash(surface);
            SetLockTarget(null);
            CloseMenu();
            Enter(State.Sinking);
            clips.PlayOnce("Hit", sinkTime);
        }

        float washedAt = -100f;

        // Behind the black: on solid ground near where you fell, coughing, a third of your health gone.
        void WashAshore()
        {
            Health = Mathf.Max(0f, Health - maxHealth * waterDamage);
            washedAt = Time.time;
            Teleport(SafeGroundNear(lastSafeGround));
            Sfx.Instance?.Hurt(transform.position + Vector3.up);
            Announce("washed ashore");
            if (Health <= 0f)
                Die();
            else
                EnterStagger(washAshoreStagger, "Hit");
        }

        // The remembered safe ground, if it's still there (a floor can break away under it); otherwise the nearest solid
        // ground around it, clear of any edge, or the Mooring post.
        Vector3 SafeGroundNear(Vector3 point)
        {
            if (Solid(point))
                return point;
            for (float r = 1f; r <= 9f; r += 0.75f)
                for (int i = 0; i < 16; i++)
                {
                    Vector3 p = point + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * r;
                    if (Solid(p))
                        return p;
                }
            return WorldState.Instance != null ? WorldState.Instance.RespawnPosition : point;
        }

        static bool Solid(Vector3 point)
        {
            foreach (var offset in new[] { Vector3.zero, Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
                if (!Physics.Raycast(point + Vector3.up * 0.5f + offset * 0.5f, Vector3.down, 1.5f, ~0, QueryTriggerInteraction.Ignore))
                    return false;
            return true;
        }

        // Remember solid ground well away from any edge, so washing ashore never lands on the brink.
        void TrackSafeGround(float dt)
        {
            safeGroundTimer -= dt;
            if (safeGroundTimer > 0f || !controller.isGrounded || CurrentState != State.Free)
                return;
            safeGroundTimer = 0.25f;
            Vector3 p = transform.position + Vector3.up * 0.5f;
            // 0.5 m keeps the point clear of the brink while still fitting the 1.7 m boardwalk.
            foreach (var offset in new[] { Vector3.zero, Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
                if (!Physics.Raycast(p + offset * 0.5f, Vector3.down, 1.5f))
                    return;
            lastSafeGround = transform.position;
        }

        // ---------------------------------------------------------------- the opening (TheOpening)

        [Header("The opening")]
        public float wakeDuration = 6.63f; // the Wake clip: reaching for the lantern, taking it, rising (200 frames, slow)
        public float wakeTakeAt = 3.3f;    // the hand closes on the lantern's ring (its f100): TheOpening carries it in the hand
        public float wakeStowAt = 6.37f;   // the hand hangs it at the hip (its f192): the hip's is there, the carried one gone

        // Lying in the dark, the lantern lit on the floor before you and the word given: Interact takes it.
        public bool AwaitingLight { get; private set; }
        public bool LanternAtTheHip => !lanternOnTheFloor; // (in the opening: on the floor, then in the hand, then here)
        public event System.Action LightTaken, LightStowed, Risen;
        bool lanternOnTheFloor, wakeRising, wakeTaken, wakeStowed;

        // Lie still where you are (Death's last pose, breathing), the lantern not at the hip but on the floor.
        public void LieStill()
        {
            SetLockTarget(null);
            buffered = Act.None;
            AimingHook = false;
            Enter(State.Waking);
            lanternOnTheFloor = true;
            wakeRising = wakeTaken = wakeStowed = AwaitingLight = false;
            clips.Loop("Lie", 0f, true);
        }

        // "Take light": from now an Interact rises.
        public void BidTakeLight() => AwaitingLight = CurrentState == State.Waking && !wakeRising;

        // Reach for the lantern, take it, rise (Wake): free at its end.
        public void Rise()
        {
            if (CurrentState != State.Waking || wakeRising)
                return;
            AwaitingLight = false;
            wakeRising = true;
            wakeTaken = wakeStowed = false;
            stateTime = 0f;
            clips.PlayOnce("Wake", wakeDuration, 0.25f); // (from Lie's breathing: eased into, not snapped)
        }

        // Straight up and free, the lantern at the hip (the tests; a skipped opening).
        public void EndWaking()
        {
            lanternOnTheFloor = false;
            AwaitingLight = wakeRising = false;
            if (CurrentState != State.Waking)
                return;
            buffered = Act.None;
            Enter(State.Free);
            clips.Loop("Idle", 0.1f, true);
        }

        void UpdateWaking()
        {
            if (!wakeRising)
            {
                bool pressed = Input.InteractPressed; // (read even unbidden: a press before the word is spent, not kept for it)
                if (AwaitingLight && pressed)
                    Rise();
                return;
            }
            if (!wakeTaken && stateTime >= wakeTakeAt)
            {
                wakeTaken = true; // (in the hand now: TheOpening carries the floor's lantern by its ring)
                Sfx.Instance?.ItemTake(transform.position + Vector3.up * 0.4f);
                LightTaken?.Invoke();
            }
            if (wakeTaken && !wakeStowed && stateTime >= wakeStowAt)
            {
                wakeStowed = true; // (hung at the hip: the hip's lantern is there, where the carried one was)
                lanternOnTheFloor = false;
                LightStowed?.Invoke();
            }
            if (stateTime >= wakeDuration)
            {
                wakeRising = false;
                buffered = Act.None; // (nothing pressed while rising carries over)
                Enter(State.Free);
                Risen?.Invoke();
            }
        }

        void Enter(State state)
        {
            CurrentState = state;
            stateTime = 0f;
        }

        void Announce(string text)
        {
            LastEvent = text;
            LastEventTime = Time.unscaledTime;
        }
    }
}
