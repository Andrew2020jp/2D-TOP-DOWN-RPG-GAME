using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Cinderport
{
    // Dodge roll, guard, perfect guard and counter attack for the persistent player.
    // PlayerController asks for rolls and movement scale, PlayerHealth routes every hit
    // through Absorb, and ActiveWeapon offers each attack press to TryCounter first.
    // No serialized fields: the component is added at runtime, so the player prefab and
    // the older demo player keep their serialized layouts.
    [DisallowMultipleComponent]
    public sealed partial class HeroDefense : MonoBehaviour
    {
        public static HeroDefense Instance { get; private set; }

        // ---- tuning ----
        const float RollTime = .3f;            // full tumble
        const float RollSafe = .20f;           // invulnerable part of the roll
        const float PerfectRollWindow = .12f;
        const int RollRefund = 8;
        const float RollRecover = .12f;        // gap before the next roll
        const float RollDistanceScale = .85f;  // of the original dash distance
        const float RollMinDistance = 1.6f;
        const float Skin = .02f;

        internal const float PerfectWindow = .16f;
        const float MashLockout = .7f;         // a press this soon after the last one cannot be perfect
        const float GuardShare = .6f;          // part of a hit a normal guard absorbs (rounded up)
        const float GuardMoveScale = .45f;
        const float GuardKnockScale = .3f;
        const float GuardBreakTime = 1.45f;

        const float CounterWindow = 1f;        // time to press attack after a perfect guard
        const float CounterTime = .3f;         // Countering is true (and the hero untouchable)
        const float PerfectSafe = .45f;        // untouchable after a perfect guard
        static readonly Color GuardColor = new Color(.55f, .9f, 1f);
        static readonly Color EmptyColor = new Color(1f, .45f, .4f);
        static readonly Color PerfectColor = new Color(1f, .84f, .34f);
        static readonly Color CounterColor = new Color(1f, .62f, .22f);
        static readonly Color GhostColor = new Color(.5f, .85f, 1f);

        // ---- public state ----
        public bool Rolling => rolling;
        public bool Guarding => guarding;
        bool releaseGuard;
        internal bool BreakFacingLeft { get; private set; }
        internal bool Staggered => Time.time < guardBrokenUntil;
        internal float StaggerProgress => Mathf.Clamp01(1-(guardBrokenUntil-Time.time)/GuardBreakTime);
        public bool CounterReady => counterUntil > Time.time && Alive;
        internal float CounterFraction => Mathf.Clamp01((counterUntil - Time.time) / CounterWindow);
        internal bool CounterCue => !practiceGuard && (CounterReady || Countering);
        internal bool HoldAreaAttack => !practiceGuard && CounterReady && counterUntil - Time.time > CounterWindow - .3f;
        internal bool ReservedForCounter(Component target) => parriedFoe && target == parriedFoe && CounterReady;
        public bool Countering => counteringUntil > Time.time;
        internal float CounterProgress => Mathf.Clamp01(1 - (counteringUntil - Time.time) / CounterTime);
        internal Vector2 CounterDirection { get; private set; }
        public int Rolls => rolls;
        public int PerfectGuards => perfectGuards;
        public int Counters => counters;

        internal Vector2 RollDirection => rollDir;
        internal float MoveScale => Staggered ? 0 : Drinking ? .25f : guarding ? GuardMoveScale :
            Countering ? .3f : Time.time < heavyUntil ? .4f : 1f;
        internal bool HoldsAttacks => Staggered || rolling || guarding || Countering || Drinking;
        internal bool BlocksBuffer => guarding || Staggered || Drinking || RollPending;
        float rollQueuedUntil = -1;
        Vector2 queuedDirection;
        float queuedDistance;
        TrailRenderer queuedTrail;
        internal bool RollPending => Time.time <= rollQueuedUntil;
        internal bool HoldsSkills => Staggered || rolling || Countering || Drinking;
        internal void CommitHeavySwing() => heavyUntil = Time.time + .32f;

        const float DrinkTime = .8f;
        float drinkEnds, heavyUntil;
        internal int DrinkKind { get; private set; } = -1;
        internal bool Drinking => DrinkKind >= 0;
        internal float DrinkRemaining => Mathf.Clamp01((drinkEnds - Time.time) / DrinkTime);

        // ---- parts ----
        Rigidbody2D rb;
        Collider2D body;
        internal Collider2D BodyShape => body;
        SpriteRenderer main;
        Knockback knockback;
        PlayerController controller;
        PlayerHealth life;
        TrailRenderer trail;
        ContactFilter2D solids;
        readonly RaycastHit2D[] casts = new RaycastHit2D[12];

        // ---- state ----
        bool rolling, guarding, wasDead, rollRewarded;
        float rollStart, rollElapsed, rollDone, rollDistance, nextRollAt, nextGhostAt;
        Vector2 rollDir = Vector2.right;
        float guardPressedAt = -10, previousPressAt = -10, guardBrokenUntil;
        int pressFrame = -1;
        float counterUntil, counteringUntil, safeUntil;
        int rolls, perfectGuards, counters;
        int moonChain;
        bool moonGuard;

        internal void BreakMoonChain()
        {
            moonChain=0;
            moonGuard=false;
        }
        float nextBreakNote, nextTiredNote;

        // ---- visuals ----
        GameObject fxRoot;
        Transform rollPivot;
        SpriteRenderer rollSprite, guardRing;
        TextMeshPro label;
        float labelBorn = -10;
        Color labelColor;
        readonly AudioSource[] voices = new AudioSource[3];
        int voice;
        readonly List<Pulse> pulses = new List<Pulse>();
        // A timed guard earns one answer against this exact attacker. A spell
        // or arrow already in flight must not inherit the counter animation.
        WayfarerEnemy parriedKnight, parriedWatch;
        Component parriedFoe;
        bool practiceGuard;
        readonly HashSet<Component> struck = new HashSet<Component>();
        readonly List<Component> targets = new List<Component>();

        sealed class Pulse
        {
            internal SpriteRenderer sr;
            internal float born, life, alpha;
            internal Vector3 posA, posB, scaleA, scaleB;
            internal Quaternion rotation;
            internal Color color;
            internal bool fadeSlow;
            internal float fragmentSpin;
        }

        bool Alive => life && !life.isDead;
        static bool Bright => HarborSettings.Flashes;

        // =====================================================================
        // lifecycle
        // =====================================================================

        void Awake()
        {
            // The previous player survives a map change. A second prefab can
            // run Awake before its PlayerController is discarded.
            if (Instance && Instance != this)
            {
                enabled = false;
                return;
            }
            Instance = this;
            rb = GetComponent<Rigidbody2D>();
            main = GetComponent<SpriteRenderer>();
            knockback = GetComponent<Knockback>();
            controller = GetComponent<PlayerController>();
            life = GetComponent<PlayerHealth>();
            foreach (var shape in GetComponents<Collider2D>())
                if (!shape.isTrigger) { body = shape; break; }
            solids = new ContactFilter2D { useTriggers = false };
            solids.SetLayerMask(Physics2D.GetLayerCollisionMask(gameObject.layer));
            SceneManager.sceneLoaded += OnScene;
        }

        void OnDisable() => Cancel();

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnScene;
            if (Instance == this) Instance = null;
            if (fxRoot) Destroy(fxRoot);
        }

        void OnScene(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single) Cancel();
        }

        // Clears every action and effect; used on death, scene changes and when disabled.
        internal void Cancel()
        {
            if (controller) controller.ClearPendingSpell();
            rollQueuedUntil = -1;
            if (rolling) EndRoll();
            releaseGuard = false;
            guarding = false;
            DrinkKind = -1;
            heavyUntil = 0;
            counterUntil = counteringUntil = safeUntil = guardBrokenUntil = 0;
            BreakMoonChain();
            parriedKnight = parriedWatch = null;
            parriedFoe = null;
            guardPressedAt = previousPressAt = -10;
            if (main) main.enabled = true;
            if (rollPivot) rollPivot.gameObject.SetActive(false);
            if (guardRing) guardRing.enabled = false;
            ClearFeedback();
        }

        internal void ClearFeedback(bool cutaway=false)
        {
            if (cutaway && fxRoot) InlandFade.FinishEffects(fxRoot.transform);
            if (label) label.gameObject.SetActive(false);
            labelBorn = -10;
            foreach (var p in pulses) if (p.sr) p.sr.enabled = false;
        }

        void Update()
        {
            if (HarborGame.Blocked || Staggered || (knockback && knockback.GettingKnockedBack))
                rollQueuedUntil = -1;
            // A paused game keeps the roll, guard and windows exactly where they were.
            if (Time.timeScale == 0) return;
            if (!Alive)
            {
                if (!wasDead) Cancel();
                wasDead = true;
                return;
            }
            wasDead = false;
            if (moonGuard && !CounterReady) BreakMoonChain();
            if (HarborGame.Blocked)
            {
                if (rolling) EndRoll();
                guarding = false;
                return;
            }
            if (!HarborSettings.GuardHeld) releaseGuard = false;
            if (Staggered || releaseGuard) return;
            if (RollPending && !rolling && !Countering && Time.time >= nextRollAt)
            {
                rollQueuedUntil = -1;
                if (TryRoll(queuedDirection, queuedDistance, queuedTrail)) return;
            }
            PollGuardPress();
            if (rolling && Time.time - rollStart > RollTime + .15f) EndRoll();
            guarding = HarborSettings.GuardHeld && !rolling && !Countering && Time.time >= guardBrokenUntil;
            if (guarding) InterruptDrink();
        }

        internal bool BeginDrink(int kind)
        {
            if (!Alive || HoldsAttacks || Time.time < heavyUntil || (knockback && knockback.GettingKnockedBack))
                return false;
            DrinkKind = kind;
            if (moonGuard) BreakMoonChain();
            drinkEnds = Time.time + DrinkTime;
            counterUntil = 0;
            return true;
        }

        internal void InterruptDrink()
        {
            if (!Drinking) return;
            DrinkKind = -1;
            Popup("INTERRUPTED", EmptyColor);
        }

        void PollGuardPress()
        {
            if (pressFrame == Time.frameCount || !HarborSettings.GuardPressed || HarborGame.Blocked) return;
            InterruptDrink();
            pressFrame = Time.frameCount;
            previousPressAt = guardPressedAt;
            guardPressedAt = Time.time;
        }

        // =====================================================================
        // roll
        // =====================================================================

        // Remember one dodge through the end of a tumble or counter. Pay on launch only.
        internal void RequestRoll(Vector2 input, float distance, TrailRenderer dashTrail)
        {
            if (TryRoll(input, distance, dashTrail)) return;
            if (!Alive || HarborGame.Blocked || Staggered || (knockback && knockback.GettingKnockedBack)
                || (!rolling && !Countering && Time.time >= nextRollAt)
                || !Stamina.Instance || Stamina.Instance.CurrentStamina < Stamina.RollCost) return;
            rollQueuedUntil = Time.time + .18f;
            queuedDirection = input;
            queuedDistance = distance;
            queuedTrail = dashTrail;
        }

        internal bool TryRoll(Vector2 input, float dashDistance, TrailRenderer dashTrail)
        {
            if (!Alive || HarborGame.Blocked || Staggered || rolling || Countering || Time.time < nextRollAt) return false;
            if (knockback && knockback.GettingKnockedBack) return false;
            var stamina = Stamina.Instance;
            if (!stamina || !stamina.Spend(Stamina.RollCost))
            {
                Tell("Out of stamina. It refills over time.", ref nextTiredNote, 8);
                return false;
            }
            Vector2 dir = input.sqrMagnitude > .04f ? input.normalized : AimInput.GetAimDirection(transform.position);
            if (dir.sqrMagnitude < .0001f) dir = controller && controller.FacingLeft ? Vector2.left : Vector2.right;

            InterruptDrink();
            rollQueuedUntil = -1;
            if (controller) controller.ClearPendingSpell();
            if (ActiveWeapon.Instance) ActiveWeapon.Instance.ClearPending();
            rolling = true;
            rollRewarded = false;
            if (HarborGame.Instance && HarborGame.Instance.Party)
                HarborGame.Instance.Party.SetRollPassThrough(true);
            guarding = false;
            rollDir = dir.normalized;
            rollStart = Time.time;
            rollElapsed = rollDone = 0;
            rollDistance = Mathf.Max(RollMinDistance, dashDistance * RollDistanceScale);
            nextGhostAt = 0;
            rolls++;
            trail = dashTrail ? dashTrail : GetComponentInChildren<TrailRenderer>();
            if (trail) trail.emitting = true;
            if (rb) rb.velocity = Vector2.zero;

            EnsureFx();
            if (main) main.enabled = false;
            rollPivot.gameObject.SetActive(true);
            UpdateRollSprite();
            Play("whoosh", .32f, 1.25f);
            Vector2 feet = Feet;
            BossArt.Burst(fxRoot.transform, feet, new Color(.86f, .8f, .7f, .8f), new Color(.6f, .55f, .5f, .5f),
                8, .6f, 1.6f, .05f, .1f, .3f, 0, .15f, false, SortOrder - 1);
            return true;
        }

        // Called from PlayerController.FixedUpdate while rolling instead of normal walking.
        internal void RollStep(float dt)
        {
            if (!rolling || !rb) return;
            rollElapsed += dt;
            float u = Mathf.Clamp01(rollElapsed / RollTime);
            float target = u * (2 - u) * rollDistance; // fast start, soft landing
            float step = target - rollDone;
            rollDone = target;
            rb.velocity = Vector2.zero;
            if (step > 0) rb.MovePosition(rb.position + Sweep(rollDir * step));
            if (u >= 1) EndRoll();
        }

        void EndRoll()
        {
            rolling = false;
            // Preserve the last .18s of dodge input through the mandatory recovery gap.
            if (RollPending) rollQueuedUntil += RollRecover;
            if (HarborGame.Instance && HarborGame.Instance.Party)
                HarborGame.Instance.Party.SetRollPassThrough(false);
            nextRollAt = Time.time + RollRecover;
            if (rb && !(knockback && knockback.GettingKnockedBack)) rb.velocity = Vector2.zero;
            if (trail) trail.emitting = false;
            if (main) main.enabled = true;
            if (rollPivot) rollPivot.gameObject.SetActive(false);
        }

        // Clip a roll step against walls and other solid colliders, sliding along them.
        // Keep the original dynamic enemies on the solver. Bosses also get a
        // sweep, so rolls and walking cannot push a heavy body across the room.
        internal Vector2 WalkStep(Vector2 delta)
        {
            var game = HarborGame.Instance;
            if (game && game.FightingBoss) return Sweep(delta, bossesOnly:true);
            var world=HarborWorld.Current;
            return world ? world.ApproachSeal(body,delta) : delta;
        }

        Vector2 Sweep(Vector2 delta, bool bossesOnly = false)
        {
            float distance = delta.magnitude;
            if (!body || distance < 1e-5f) return delta;
            Vector2 dir = delta / distance;
            float allowed = Clear(dir, distance, bossesOnly, out Vector2 normal);
            Vector2 move = dir * allowed;
            float rest = distance - allowed;
            if (rest > 1e-3f && normal != Vector2.zero)
            {
                Vector2 along = dir - Vector2.Dot(dir, normal) * normal;
                float length = along.magnitude;
                if (length > .05f)
                {
                    along /= length;
                    move += along * Clear(along, rest * length, bossesOnly, out _);
                }
            }
            return move;
        }

        float Clear(Vector2 dir, float distance, bool bossesOnly, out Vector2 normal)
        {
            normal = Vector2.zero;
            float best = distance;
            int count = body.Cast(dir, solids, casts, distance + Skin, true);
            for (int i = 0; i < count; i++)
            {
                var hit = casts[i];
                var other = hit.collider;
                if (!other || other.isTrigger || other.transform.IsChildOf(transform)) continue;
                var owner = other.attachedRigidbody;
                bool boss = owner && (owner.TryGetComponent<InlandBoss>(out _) ||
                    owner.TryGetComponent<HarborBoss>(out _) || owner.TryGetComponent<WayfarerEnemy>(out _));
                if (!boss)
                {
                    if (bossesOnly || (owner && owner.bodyType == RigidbodyType2D.Dynamic)) continue;
                    var companion = other.GetComponentInParent<HarborCompanionBody>();
                    if (companion && companion.following) continue;
                }
                Vector2 surface = hit.normal;
                if (hit.distance <= 1e-4f)
                {
                    // A cast starting inside a collider can return -dir even when
                    // backing out. Recover a real outward normal for a boss contact.
                    if (boss)
                    {
                        Vector2 centre = body.bounds.center;
                        surface = centre - other.ClosestPoint(centre);
                        if (surface.sqrMagnitude < 1e-6f) surface = centre - (Vector2)other.bounds.center;
                        surface.Normalize();
                    }
                    if (Vector2.Dot(surface, dir) > -.1f) continue;
                }
                float free = Mathf.Max(0, hit.distance - Skin);
                if (free < best)
                {
                    best = free;
                    normal = surface;
                }
            }
            return best;
        }

        // =====================================================================
        // guard
        // =====================================================================

        // Every hit on the hero passes through here. Returns -1 when the hit is
        // ignored entirely, otherwise the damage that remains after guarding.
        internal int Absorb(int damage, Transform source, out bool blocked, bool canParry=true, bool contact=false)
        {
            blocked = false;
            if (damage <= 0 || !Alive) return damage;
            float now = Time.time;
            if (rolling && now - rollStart <= RollSafe)
            {
                // Only a timed dodge of an incoming strike counts. Overlapping
                // hazards, body contact and a previous parry cannot pay twice.
                if (!rollRewarded && canParry && !contact && now >= safeUntil &&
                    now - rollStart <= PerfectRollWindow && !HarborWorld.Solo)
                    PerfectRoll();
                return -1;
            }
            if (Countering || now < safeUntil) return -1;
            if (rolling) EndRoll(); // caught in the landing
            if (Staggered || releaseGuard)
            {
                HarborParty.NoteMissedGuard();
                return damage;
            }
            PollGuardPress();

            bool ready = now >= guardBrokenUntil && !HarborGame.Blocked;
            if (ready && canParry && now - guardPressedAt <= PerfectWindow && guardPressedAt - previousPressAt >= MashLockout)
            {
                Perfect(source);
                return -1;
            }
            BreakMoonChain();
            HarborParty.NoteMissedGuard();
            if (!ready || !(guarding || HarborSettings.GuardHeld)) return damage;

            var stamina = Stamina.Instance;
            // A timed guard above still refunds stamina. Bracing through a heavy hit costs more.
            if (!stamina || !stamina.Brace(damage))
            {
                GuardBreak(source);
                return damage;
            }
            int absorbed = Mathf.Max(1, Mathf.CeilToInt(damage * GuardShare));
            int rest = Mathf.Max(0, damage - absorbed);
            blocked = true;
            Blocked(source, rest == 0);
            return rest;
        }

        internal static float KnockScale(bool blocked) => blocked ? GuardKnockScale : 1f;

        void PerfectRoll()
        {
            rollRewarded = true;
            if (Stamina.Instance) Stamina.Instance.RefreshStamina(RollRefund);
            if (controller) controller.Charge(5);
            var mint = new Color(.45f, 1f, .85f);
            Vector2 at = Centre;
            Spawn(BossArt.FineRing, at, .75f, 2f, mint, Bright ? .9f : .45f, .24f, 5);
            if (Bright)
                BossArt.Burst(fxRoot.transform, at, mint, Color.white, 7, 1.3f, 3f, .04f, .08f, .24f, order:SortOrder+5);
            Popup("PERFECT ROLL", mint);
            Play("chime", .38f, 1.45f);
        }

        // A contact proxy may belong to a hop, a bolt or a child hurtbox.
        // Only reserve its known owner. Never guess by proximity or aim.
        static Component OrdinaryAttacker(Transform source)
        {
            if (!source) return null;
            // Detached projectiles keep their own contact position for guard
            // direction, while the reservation belongs to their living shooter.
            if (source.TryGetComponent(out Projectile shot)) source = shot.FiredBy;
            else if (source.TryGetComponent(out GrapeLandSplatter splash)) source = splash.FiredBy;
            if (!source) return null;
            var spirit = source.GetComponentInParent<WayfarerEnemy>();
            if (spirit) return spirit.CounterOnly || spirit.ChapterBoss ? null : spirit;
            var enemy = source.GetComponentInParent<EnemyHealth>();
            return enemy && !enemy.TryGetComponent<IBossEncounter>(out _) && !enemy.TryGetComponent<SlimeKingAI>(out _)
                ? enemy : null;
        }

        void Perfect(Transform source)
        {
            float now = Time.time;
            perfectGuards++;
            // A guard alone earns no charge. Replacing an unused counter
            // window, even before it expires, interrupts the sequence.
            if (moonGuard) BreakMoonChain();
            moonGuard=CounterWeapon==HarborArmory.Oathblade;
            if (controller) controller.Charge(15);
            if (Stamina.Instance) Stamina.Instance.RefreshStamina(18);
            var attacker=source ? source.GetComponent<WayfarerEnemy>() : null;
            parriedKnight=attacker && attacker.CounterOnly ? attacker : null;
            parriedWatch=attacker && attacker.IsBellmaw ? attacker : null;
            var world = HarborWorld.Current;
            practiceGuard = world && source && (world.Yard && source == world.Yard.transform || world.PracticePost == source);
            bool withParty = !practiceGuard && !HarborWorld.Solo && HarborGame.Instance && !HarborGame.Instance.InBeginning;
            parriedFoe = withParty ? OrdinaryAttacker(source) : null;
            if (withParty) HarborParty.NotePerfectGuard();
            counterUntil = now + CounterWindow;
            safeUntil = now + PerfectSafe;
            // The knight's next gold cue can start less than 0.7 s after a
            // late parry. Spend that successful press completely. Any extra
            // tap still starts the usual mash lockout.
            if (parriedKnight) guardPressedAt = -10;
            previousPressAt = guardPressedAt;
            EnsureFx();
            Vector2 centre = Centre;
            Vector2 contact = Contact(source, centre);
            CounterDirection = (contact - centre).normalized;
            Spawn(BossArt.Ring, centre, 1.1f, 2.6f, PerfectColor, Bright ? .95f : .45f, .32f, 6);
            if (Bright) Spawn(BossArt.SoftDisc, contact, .3f, 1.3f, Color.white, .7f, .16f, 6);
            BossArt.Burst(fxRoot.transform, contact, PerfectColor, Bright ? Color.white : PerfectColor,
                Bright ? 14 : 7, 1.5f, 4f, .05f, .1f, .3f, 0, .08f, false, SortOrder + 6);
            Popup("PERFECT", PerfectColor);
            Play("chime", .6f, 1.15f);
            Play("blip", .35f, 1.6f);
        }

        void Blocked(Transform source, bool full)
        {
            EnsureFx();
            Vector2 centre = Centre;
            Vector2 contact = Contact(source, centre);
            Spawn(BossArt.Ring, centre, 1.35f, 1.75f, GuardColor, Bright ? .75f : .4f, .2f, 4);
            BossArt.Burst(fxRoot.transform, contact, GuardColor, Color.white, full ? 6 : 4,
                1f, 2.6f, .04f, .08f, .22f, 0, .06f, false, SortOrder + 5);
            Play("thud", .45f, full ? 1.35f : 1.1f);
        }

        void GuardBreak(Transform source)
        {
            guarding = false;
            releaseGuard = true;
            guardPressedAt = -10;
            counterUntil = 0;
            InterruptDrink();
            guardBrokenUntil = Time.time + GuardBreakTime;
            BreakFacingLeft = controller && controller.FacingLeft;
            EnsureFx();
            Vector2 centre = Centre;
            ShatterGuard(centre + new Vector2(BreakFacingLeft ? -.46f : .46f, .14f));
            Spawn(BossArt.Ring, centre, 1.35f, 2f, EmptyColor, Bright ? .8f : .45f, .3f, 4);
            BossArt.Burst(fxRoot.transform, Contact(source, centre), EmptyColor, new Color(.5f, .2f, .2f),
                6, .8f, 2.2f, .05f, .09f, .3f, 0, .1f, false, SortOrder + 5);
            Popup("GUARD BREAK", EmptyColor);
            Play("thud", .6f, .7f);
            Play("buckler", .37f, 1.32f);
            Tell("Guard broken! Release guard, then brace again.", ref nextBreakNote, 8);
        }

        // All six facets start on the same pixel grid. Hold the cracked crest for
        // a beat before the pieces spin out, leaving the body readable underneath.
        static readonly Sprite[] facets = new Sprite[6];
        void ShatterGuard(Vector2 at)
        {
            if (!facets[0])
            {
                string[] shield = {
                    "       ###       ",
                    "    ###www###    ",
                    " ###wwwcccwww### ",
                    "#wwwcccaaccccwww#",
                    "#wccaaabbaaacccw#",
                    "#wcaaabbbaaabbcw#",
                    "#wcaaabbbbbbbbcw#",
                    "#wcaaaawbbbbbbcw#",
                    "#wcaaawwwbbbbbcw#",
                    "#wcawwwwwwwbbbcw#",
                    "#wcbaawwwbbbbbcw#",
                    " #wcbbbwbbbbbcw# ",
                    " #wcbbbbbbbbbcw# ",
                    "  #wcbbbbbbbcw#  ",
                    "   #wcbbbbbcw#   ",
                    "    #wcbbbcw#    ",
                    "     #wcbcw#     ",
                    "      #wcw#      ",
                    "       #w#       ",
                    "        #        "
                };
                Color32[] colors = { new Color32(21,50,94,255), new Color32(235,255,255,255),
                    new Color32(96,226,255,255), new Color32(43,166,225,235), new Color32(49,94,186,230) };
                int[] crack = { 10,10,9,9,8,7,8,9,10,9,8,7,6,7,8,9,8,8,7,7 };
                for (int i=0;i<facets.Length;i++)
                {
                    var rows = new string[shield.Length];
                    for (int y=0;y<rows.Length;y++)
                    {
                        var row = shield[y].ToCharArray();
                        for (int x=0;x<row.Length;x++)
                        {
                            int cut = 9-Mathf.Abs(8-x)/2 + x%2;
                            int band = y<cut ? 0 : y<18-cut ? 1 : 2;
                            if (band*2+(x<crack[y]?0:1)!=i) row[x]=' ';
                            else if (row[x]!=' ' && (x==crack[y] || y==cut || y==18-cut)) row[x]='#';
                        }
                        rows[y]=new string(row);
                    }
                    facets[i]=SeasonArt.Paint("Guard facet "+i,rows,"#wcab",colors,.5f,21);
                }
            }
            for (int i=0;i<facets.Length;i++)
            {
                int sign = i%2==0 ? -1 : 1;
                Vector2 end = at + new Vector2(sign*(i/2==1 ? 1.12f : .68f), .42f-.4f*(i/2));
                var piece=Spawn(facets[i],at,end,Vector3.one,Vector3.one*.72f,Quaternion.identity,
                    Color.white,Bright ? 1f : .78f,.46f+i*.018f,6);
                piece.fragmentSpin=sign*(i/2==1 ? -95 : 72);
                piece.fadeSlow=true;
            }
        }

        // =====================================================================
        // counter
        // =====================================================================

        // During a window, show the current equipment. Commit it on the press
        // so swapping during recovery cannot change the strike already in flight.
        int committedWeapon;
        internal int CounterWeapon
        {
            get
            {
                if (Countering) return committedWeapon;
                var active = ActiveWeapon.Instance;
                if (active && active.CurrentActiveWeapon is IWeapon weapon)
                {
                    var info = weapon.GetWeaponInfo();
                    if (info && (uint)info.Id < HarborArmory.WeaponCount) return info.Id;
                }
                return HarborArmory.Sword;
            }
        }

        internal bool TryCounter(bool pad)
        {
            if (!CounterReady || HarborGame.Blocked || rolling) return false;
            committedWeapon = CounterWeapon;
            var move = HarborArmory.Riposte(committedWeapon);
            counterUntil = 0;
            counteringUntil = Time.time + CounterTime;
            safeUntil = Mathf.Max(safeUntil, counteringUntil);
            guarding = false;
            counters++;
            var knight = parriedKnight;
            var watch = parriedWatch;
            var source = knight ? knight : watch;
            Vector2 toward = source ? (Vector2)source.transform.position - Centre : Vector2.zero;
            CounterDirection = toward.sqrMagnitude>.001f ? toward.normalized :
                AimInput.AttackDirection(Centre, Mathf.Max(move.radius, move.reach), true, pad);
            if (controller) controller.FaceAttack(CounterDirection, CounterTime);
            parriedWatch=null;
            Strike(move, CounterDirection, knight);
            if(watch && watch.isActiveAndEnabled && HarborArmory.RangedWeapon(committedWeapon)) watch.AnswerToll(Centre);
            return true;
        }

        // Spend the guard at the damage boundary. Even a second callback in
        // the same counter animation cannot deal damage or add another pip.
        internal bool ConsumeKnightParry(WayfarerEnemy attacker)
        {
            if (!Countering || !attacker || attacker != parriedKnight) return false;
            parriedKnight = null;
            return true;
        }

        void Strike(HarborArmory.Counter move, Vector2 dir, WayfarerEnemy knight)
        {
            EnsureFx();
            Vector2 origin = Centre;
            int damage = PlayerStatManager.Instance
                ? Mathf.RoundToInt(PlayerStatManager.Instance.GetAdjustedDamage(move.damage))
                : move.damage + HarborGame.HarborBonus;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            Color color = CounterTint(committedWeapon);
            var kind = committedWeapon switch {
                HarborArmory.Spear => HitKind.Thrust,
                HarborArmory.KilnHammer => HitKind.Slam,
                HarborArmory.FrostGrimoire => HitKind.Frost,
                HarborArmory.TideBoomerang => HitKind.Tide,
                HarborArmory.TwinDaggers => HitKind.Critical,
                HarborArmory.Scattergun => HitKind.Spark,
                _ => HitKind.Normal
            };

            struck.Clear();
            targets.Clear();
            Gather(Physics2D.OverlapCircleAll(origin, move.radius), origin);
            // Moonrise resolves its close parry now. Its traveling crescent owns
            // the second hit, so distant targets never take an instant lane hit.
            bool moonrise = committedWeapon == HarborArmory.Oathblade;
            bool fullMoon=moonrise && moonGuard && ++moonChain==3;
            if (!moonrise || !moonGuard || fullMoon) BreakMoonChain();
            moonGuard=false;
            if (moonrise)
            {
                // Upgrade the existing traveling hit. Never add a third damage callback.
                ArmoryProjectile.MoonWave(origin,dir,move.reach,damage,false,move.width,fullMoon,counter:!practiceGuard);
                if (fullMoon)
                {
                    Spawn(BossArt.FineRing,origin,.46f,3.2f,color,Bright?.82f:.48f,.34f,4);
                    Play("bell peal",.57f,1.3f);
                }
            }
            for (int i = 0; !moonrise && i < move.lanes; i++)
            {
                float heading = angle + move.Angle(i);
                var rotation = Quaternion.Euler(0, 0, heading);
                Vector2 axis = rotation * Vector2.right;
                Gather(Physics2D.OverlapBoxAll(origin + axis * (move.reach * .5f),
                    new Vector2(move.reach, move.width), heading), origin);
                CounterLane(origin, axis, rotation, move.reach, color);
            }
            // The knight can already be on his next step when attack is pressed.
            // Keep the parried knight in reach, even for a short or radial counter.
            if (knight && knight.isActiveAndEnabled && struck.Add(knight)) targets.Add(knight);
            Component followTarget = null;
            foreach (var target in targets)
            {
                if (!target) continue;
                Vector2 at = target.transform.position;
                try
                {
                    if (target==knight) knight.AnswerParry(damage);
                    else if (target is TheBeginning yard) yard.CounterHit(this);
                    else if (ArmoryStrike.Apply(target, damage, kind, moonrise ? 0 : kind == HitKind.Thrust ? 18f : -1f) > 0 &&
                             !practiceGuard)
                    {
                        HarborGame.RewardFirstCounter();
                        // Physics query order can put a bystander ahead of the attacker.
                        if (!knight && (!followTarget || target == parriedFoe) && HarborCompanionCombat.CanAttack(target))
                            followTarget = target;
                    }
                }
                catch (Exception e) { Debug.LogException(e, this); }
                BossArt.Burst(fxRoot.transform, at, color, Bright ? Color.white : PerfectColor,
                    Bright ? 12 : 6, 1.6f, 4.2f, .05f, .11f, .32f, 0, .2f, false, SortOrder + 6);
            }

            if (followTarget) HarborParty.CounterLanded(followTarget, counters);
            CounterEffects(move, origin, dir, angle, color);
            Popup(fullMoon ? "FULL MOON!" : moonChain>0 ? "MOONRISE  "+moonChain+"/3" : "COUNTER!", color);
            if (ScreenShakeManager.Instance) ScreenShakeManager.Instance.ShakeScreen();
        }

        void Gather(Collider2D[] found, Vector2 origin)
        {
            foreach (var other in found)
            {
                if (!other || other.transform.IsChildOf(transform)) continue;
                Component target = ArmoryStrike.Target(other);
                if (target is HarborBoss guardian && guardian.IsDefeated) continue;
                // Only the returning note or a traveling moon wave crosses the channel.
                if (target is WayfarerEnemy whale && whale.IsBellmaw) continue;
                if (!target) target = other.GetComponent<SalvageChest>();
                if (!target && other.TryGetComponent<Destructible>(out var box) && box.IsChest) target = box;
                if (!target || struck.Contains(target) || !ArmoryStrike.Visible(origin, other, target)) continue;
                struck.Add(target);
                targets.Add(target);
            }
        }

        // =====================================================================
        // visuals
        // =====================================================================

        int SortOrder => main ? main.sortingOrder : 0;
        Vector2 Centre => body ? (Vector2)body.bounds.center : (Vector2)transform.position;
        Vector2 Feet => body ? new Vector2(body.bounds.center.x, body.bounds.min.y) : (Vector2)transform.position;

        static Vector2 Contact(Transform source, Vector2 centre)
        {
            if (!source) return centre;
            Vector2 away = (Vector2)source.position - centre;
            return away.sqrMagnitude < .0001f ? centre : centre + away.normalized * .55f;
        }

        void EnsureFx()
        {
            if (fxRoot) return;
            fxRoot = new GameObject("Hero Defense FX");
            DontDestroyOnLoad(fxRoot);
            for (int i = 0; i < voices.Length; i++)
            {
                voices[i] = fxRoot.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
                voices[i].spatialBlend = 0;
            }

            guardRing = BossArt.NewSprite(fxRoot.transform, "Guard ring", BossArt.Ring, GuardColor, 3);
            guardRing.enabled = false;

            var text = new GameObject("Defense label", typeof(RectTransform));
            text.transform.SetParent(fxRoot.transform, false);
            label = text.AddComponent<TextMeshPro>();
            if (TMP_Settings.defaultFontAsset) label.font = TMP_Settings.defaultFontAsset;
            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = 3.2f;
            label.fontStyle = FontStyles.Bold;
            label.richText = false;
            label.enableWordWrapping = false;
            label.rectTransform.sizeDelta = new Vector2(6, 1);
            label.outlineWidth = .22f;
            label.outlineColor = new Color32(20, 12, 30, 255);
            // World-space TMP sets depth testing on the shared UI font in Awake.
            // The outline now has its own material. Restore overlay text before
            // a canvas resize can hide the victory caption and menu labels.
            if (label.font && label.font.material && label.fontSharedMaterial != label.font.material)
                label.font.material.SetFloat(ShaderUtilities.ShaderTag_ZTestMode, (float)UnityEngine.Rendering.CompareFunction.Disabled);
            var textRenderer = label.GetComponent<MeshRenderer>();
            textRenderer.sortingOrder = 60;
            text.SetActive(false);

            // The tumbling copy lives on the player so it follows the body every frame.
            rollPivot = new GameObject("Roll pivot").transform;
            rollPivot.SetParent(transform, false);
            rollSprite = new GameObject("Roll sprite").AddComponent<SpriteRenderer>();
            rollSprite.transform.SetParent(rollPivot, false);
            rollPivot.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            // Resolve after incoming hits. A pause freezes the sip and a scene change cancels it.
            if (Drinking && Alive && !HarborGame.Blocked && Time.time >= drinkEnds)
            {
                var game = HarborGame.Instance;
                int kind = DrinkKind;
                DrinkKind = -1;
                if (game) game.Notify(game.UseConsumable(kind, finishingDrink:true));
            }
            if (!fxRoot) return;
            float now = Time.time;
            if (rolling) UpdateRollSprite();
            UpdateRing(now);
            UpdateLabel(now);
            foreach (var p in pulses)
            {
                if (!p.sr || !p.sr.enabled) continue;
                float u = (now - p.born) / p.life;
                if (u >= 1) { p.sr.enabled = false; continue; }
                if (p.fragmentSpin!=0) u=Mathf.InverseLerp(.14f,1,u);
                float ease = 1 - (1 - u) * (1 - u);
                var position = Vector3.Lerp(p.posA, p.posB, ease);
                p.sr.transform.localScale = Vector3.Lerp(p.scaleA, p.scaleB, ease);
                if (p.fragmentSpin!=0)
                {
                    position.y+=u*(1.05f-2f*u);
                    p.sr.transform.rotation=Quaternion.Euler(0,0,p.fragmentSpin*u);
                }
                else p.sr.transform.rotation = p.rotation;
                p.sr.transform.position = position;
                var c = p.color;
                c.a = p.alpha * (p.fadeSlow ? 1 - u * u : (1 - u) * (1 - u));
                p.sr.color = c;
            }
        }

        void UpdateRollSprite()
        {
            if (!rollPivot || !main) return;
            var source = HarborWorld.Solo ? HarborWorld.Solo.SoloSprite : main;
            var sprite = source.sprite;
            rollSprite.sprite = sprite;
            rollSprite.flipX = source.flipX;
            rollSprite.flipY = main.flipY;
            rollSprite.color = main.color;
            rollSprite.sharedMaterial = main.sharedMaterial;
            rollSprite.sortingLayerID = main.sortingLayerID;
            rollSprite.sortingOrder = main.sortingOrder;

            // Spin about the middle of the frame in quarter turns, so every frame keeps
            // whole pixels: crouch, three tucked quarter turns, then the landing.
            Vector2 centre = Vector2.zero;
            float ppu = 16;
            if (sprite)
            {
                centre = sprite.bounds.center;
                if (source.flipX) centre.x = -centre.x;
                ppu = sprite.pixelsPerUnit;
            }
            centre = new Vector2(Mathf.Round(centre.x * ppu) / ppu, Mathf.Round(centre.y * ppu) / ppu);
            rollPivot.localPosition = centre + (source == main ? Vector2.zero : Vector2.down * .44f);
            rollSprite.transform.localPosition = -centre;

            float u = Mathf.Clamp01((Time.time - rollStart) / RollTime);
            float spin = Mathf.Abs(rollDir.x) > .05f ? (rollDir.x > 0 ? -1 : 1) : (controller && controller.FacingLeft ? 1 : -1);
            Vector3 scale;
            float angle;
            if (u < .12f) { angle = 0; scale = new Vector3(1.03f, .96f, 1); }
            else
            {
                int quarter = Mathf.Min(3, Mathf.FloorToInt((u - .12f) / .88f * 4));
                angle = spin * 90 * (quarter + 1);
                scale = quarter < 3 ? new Vector3(.86f, .86f, 1) : Vector3.one;
            }
            rollPivot.localRotation = Quaternion.Euler(0, 0, angle);
            rollPivot.localScale = scale;

            if (Time.time >= nextGhostAt && sprite)
            {
                nextGhostAt = Time.time + .045f;
                var t = rollSprite.transform;
                var ghost = Spawn(sprite, t.position, t.position, t.lossyScale, t.lossyScale, t.rotation,
                    GhostColor, Bright ? .5f : .32f, .22f, -1);
                ghost.sr.flipX = rollSprite.flipX;
                ghost.sr.flipY = rollSprite.flipY;
                ghost.sr.sortingLayerID = main.sortingLayerID;
            }
        }

        void UpdateRing(float now)
        {
            if (!guardRing) return;
            bool ready = CounterReady;
            if (!Alive || !(guarding || ready))
            {
                guardRing.enabled = false;
                return;
            }
            guardRing.enabled = true;
            guardRing.sortingLayerID = main ? main.sortingLayerID : 0;
            guardRing.sortingOrder = SortOrder + 3;
            guardRing.transform.position = Centre;
            guardRing.transform.rotation = Quaternion.identity;
            float size;
            Color c;
            if (ready)
            {
                // Gold, shrinking as the counter window runs out.
                float left = CounterFraction;
                size = Mathf.Lerp(1.15f, 1.7f, left);
                c = PerfectColor;
                c.a = Bright ? .6f + .3f * Mathf.Sin(now * 22) : .65f;
            }
            else
            {
                // A ring that closes in over the perfect window after each press.
                float since = now - guardPressedAt;
                bool closing = since <= PerfectWindow;
                size = closing ? Mathf.Lerp(1.9f, 1.35f, since / PerfectWindow) : 1.35f;
                bool tired = !Stamina.Instance || Stamina.Instance.CurrentStamina <= HeroGrowth.GuardDrain(2);
                c = tired ? EmptyColor : GuardColor;
                c.a = closing ? .65f : .42f;
            }
            guardRing.color = c;
            guardRing.transform.localScale = new Vector3(size, size, 1);
        }

        void UpdateLabel(float now)
        {
            if (!label) return;
            float u = (now - labelBorn) / .7f;
            bool show = u >= 0 && u < 1 && Alive;
            if (label.gameObject.activeSelf != show) label.gameObject.SetActive(show);
            if (!show) return;
            Vector2 centre = Centre;
            label.transform.position = new Vector3(centre.x, centre.y + .95f + .3f * (1 - (1 - u) * (1 - u)), 0);
            float pop = u < .15f ? Mathf.Lerp(1.35f, 1f, u / .15f) : 1f;
            label.transform.localScale = new Vector3(pop, pop, 1);
            var c = labelColor;
            c.a = u < .6f ? 1 : 1 - (u - .6f) / .4f;
            label.color = c;
        }

        void Popup(string text, Color color)
        {
            EnsureFx();
            label.text = text;
            label.GetComponent<MeshRenderer>().sortingLayerID = main ? main.sortingLayerID : 0;
            labelColor = color;
            labelBorn = Time.time;
            UpdateLabel(labelBorn);
        }

        Pulse Spawn(Sprite sprite, Vector2 at, float from, float to, Color color, float alpha, float duration, int order) =>
            Spawn(sprite, at, at, new Vector3(from, from, 1), new Vector3(to, to, 1), Quaternion.identity,
                color, alpha, duration, order);

        Pulse Spawn(Sprite sprite, Vector3 posA, Vector3 posB, Vector3 scaleA, Vector3 scaleB, Quaternion rotation,
            Color color, float alpha, float duration, int order)
        {
            EnsureFx();
            Pulse p = null;
            foreach (var item in pulses)
                if (item.sr && !item.sr.enabled) { p = item; break; }
            if (p == null)
            {
                pulses.RemoveAll(item => !item.sr);
                p = new Pulse { sr = BossArt.NewSprite(fxRoot.transform, "Defense pulse", sprite, color, 0) };
                pulses.Add(p);
            }
            p.sr.sprite = sprite;
            p.sr.flipX = p.sr.flipY = false;
            p.sr.sortingLayerID = main ? main.sortingLayerID : 0;
            p.sr.sortingOrder = SortOrder + order;
            p.born = Time.time;
            p.life = duration;
            p.alpha = alpha;
            p.posA = new Vector3(posA.x, posA.y, 0);
            p.posB = new Vector3(posB.x, posB.y, 0);
            p.scaleA = scaleA;
            p.scaleB = scaleB;
            p.rotation = rotation;
            p.fragmentSpin = 0;
            p.color = color;
            p.fadeSlow = sprite == BossArt.Ring;
            var c = color;
            c.a = alpha;
            p.sr.color = c;
            p.sr.transform.SetPositionAndRotation(p.posA, rotation);
            p.sr.transform.localScale = scaleA;
            p.sr.enabled = true;
            return p;
        }

        void Play(string kind, float volume, float pitch)
        {
            var source = voices[voice];
            voice = (voice + 1) % voices.Length;
            if (!source) return;
            var clip = BossArt.Synth(kind);
            if (!clip) return;
            // The volume setting is applied to every source through AudioListener.volume.
            source.pitch = pitch;
            source.PlayOneShot(clip, volume);
        }

        static void Say(string text)
        {
            if (HarborGame.Instance) HarborGame.Instance.Notify(text);
        }

        static void Tell(string text, ref float next, float gap)
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + gap;
            Say(text);
        }
    }
}
