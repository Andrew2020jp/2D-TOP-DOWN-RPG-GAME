using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Cinderport
{
    // Turns one of the five legacy keep bosses into a three-phase encounter with the same
    // readable telegraphs, synthesized voice and roll / guard / perfect-parry / counter rules
    // as the Harbor bosses. The legacy body, health pool, rewards and flags are kept.
    public sealed class InlandBoss : MonoBehaviour, IBossEncounter
    {
        static readonly int[] HealthPools = { 65, 70, 80, 80, 85 };

        internal static Color ThemeMain(int id)
        {
            switch (id)
            {
                case 0: return new Color(0.25f, 0.95f, 0.85f);  // cyan tide
                case 1: return new Color(0.68f, 0.48f, 1f);     // spectral violet
                case 2: return new Color(0.32f, 0.58f, 1f);     // sapphire
                case 3: return new Color(1f, 0.36f, 0.76f);     // briar magenta
                default: return new Color(0.58f, 1f, 0.26f);   // toxic green
            }
        }

        static Color ThemeHot(int id)
        {
            switch (id)
            {
                case 0: return new Color(0.55f, 1f, 0.6f);      // emerald
                case 1: return new Color(0.78f, 0.96f, 1f);     // ice
                case 2: return new Color(1f, 0.85f, 0.35f);     // gold
                case 3: return new Color(0.45f, 1f, 0.55f);     // emerald
                default: return new Color(1f, 0.72f, 0.2f);     // amber
            }
        }

        static Color ThemeDeep(int id)
        {
            switch (id)
            {
                case 0: return new Color(0.08f, 0.45f, 0.4f);
                case 1: return new Color(0.28f, 0.14f, 0.52f);
                case 2: return new Color(0.1f, 0.2f, 0.55f);
                case 3: return new Color(0.42f, 0.08f, 0.34f);
                default: return new Color(0.16f, 0.36f, 0.08f);
            }
        }

        // configuration
        int bossId = -1;
        string sceneName;
        Color main, hot, deep, baseColor;

        // legacy body
        EnemyHealth health;
        Rigidbody2D rb;
        SpriteRenderer body;
        Collider2D col;
        SpiderBossAI spider;
        Animator spiderAnim;
        Transform spiderVisual;
        float spiderOffset;
        bool animWalking, animSpit, animLeap;
        Vector3 baseScale;

        // geometry
        Rect arena;
        Vector2 home, ground, centerOffset;
        float bodyRadius = 0.6f, footDepth = 0.5f;

        // state
        int phase = 1, pendingPhase = 1, maxHealth = 1, lastHealth = 1;
        bool begun, defeated, invulnerable, awake, introDone, attackRunning, interrupted, playerLost, walking, faceLocked;
        string hint = string.Empty, lastAttack = string.Empty;
        float hintUntil, flashT, alphaMul = 1f, lift, bob, auraBoost, nextTing;
        Vector2 squash;
        Coroutine brain, attack;

        // presentation
        GameObject fx;
        Transform hazards, knock;
        SpriteRenderer shadow, aura;
        ParticleSystem ambient;
        AudioSource voice;

        // =====================================================================
        // IBossEncounter
        // =====================================================================

        public string Title => bossId >= 0 && bossId < HarborMarket.InlandBosses.Length
            ? HarborMarket.InlandBosses[bossId].title : "Keep Guardian";
        public string Hint => defeated || Time.time > hintUntil ? string.Empty : hint;
        public int Phase => phase;
        public int Health => defeated ? 0 : Mathf.Max(0, health != null ? health.CurrentHealth : lastHealth);
        public int MaxHealth => Mathf.Max(1, maxHealth);
        public bool IsDefeated => defeated;
        internal bool SuppressContact => defeated || invulnerable;

        public int FilterDamage(int rawDamage)
        {
            if (!begun) return rawDamage;
            if (defeated || rawDamage <= 0) return 0;
            awake = true;
            if (invulnerable)
            {
                Ting();
                return 0;
            }
            int cap = Mathf.Max(1, Mathf.CeilToInt(MaxHealth * 0.16f));
            int dmg = Mathf.Min(rawDamage, cap);
            int current = health != null ? health.CurrentHealth : lastHealth;
            float frac = (current - dmg) / (float)MaxHealth;
            int want = frac <= 0.33f ? 3 : frac <= 0.66f ? 2 : 1;
            if (want > pendingPhase) pendingPhase = want;
            flashT = 0.1f;
            squash += new Vector2(0.1f, -0.08f);
            Vector2 at = Center + Random.insideUnitCircle * bodyRadius * 0.4f;
            BossArt.Burst(InlandCombat.FxRoot, at, hot, Color.white, 8 + Mathf.Min(dmg, 8), 1.2f, 3.6f, 0.05f, 0.11f, 0.32f, 0f, 0.15f);
            Play("thud", 0.5f, Random.Range(0.9f, 1.1f));
            return dmg;
        }

        public void OnBossDefeated()
        {
            if (defeated) return;
            defeated = true;
            invulnerable = true;
            hint = string.Empty;
            StopAllCoroutines();
            brain = attack = null;
            attackRunning = false;
            ClearHazards();
            Vector2 at = Center;
            Transform root = InlandCombat.FxRoot;
            BossArt.Burst(root, at, main, Color.white, 60, 2.5f, 7f, 0.08f, 0.22f, 0.8f, 0f, bodyRadius);
            BossArt.Burst(root, at, hot, deep, 30, 1f, 3.5f, 0.1f, 0.25f, 1.2f, -0.2f, bodyRadius * 0.6f, true);
            BossArt.Burst(root, at, new Color(1f, 0.88f, 0.35f), new Color(1f, 1f, 0.75f), 18, 0.8f, 2.4f, 0.06f, 0.12f, 1.1f, -0.35f, 0.3f, true);
            InlandFade.Create(root, BossArt.Ring, at, Vector3.one * 0.5f, Vector3.one * 9f, Color.white, 0.9f, 0.6f, BossArt.FxOrder + 2);
            InlandFade.Create(root, BossArt.SoftDisc, at, Vector3.one * 1f, Vector3.one * 6f, hot, 0.7f, 0.5f, BossArt.FxOrder + 1);
            InlandCombat.Play("boom", 0.85f, 0.9f);
            InlandCombat.Play("chime", 0.5f, 1f);
            InlandCombat.Shake();

            HarborGame game = HarborGame.Instance;
            if (game != null)
            {
                if (ReferenceEquals(game.ActiveInlandBoss, this)) game.ActiveInlandBoss = null;
                try { game.RecordInlandVictory(bossId); }
                catch (Exception e) { Debug.LogException(e, this); }
            }
            // The Grape Boss had no FlagRaiser; its respawn timer was recorded by BossShrink.
            if (GetComponent<FlagRaiser>() == null && TryGetComponent(out BossCD cd) &&
                !string.IsNullOrEmpty(cd.bossId) && FlagHolder.Instance != null)
                FlagHolder.Instance.RecordBossDefeat(cd.bossId);
            if (fx != null) Destroy(fx);
            fx = null;
        }

        // =====================================================================
        // setup
        // =====================================================================

        internal void Begin(int id, string scene)
        {
            if (begun) return;
            bossId = Mathf.Clamp(id, 0, 4);
            sceneName = scene;
            main = ThemeMain(bossId);
            hot = ThemeHot(bossId);
            deep = ThemeDeep(bossId);

            health = GetComponent<EnemyHealth>();
            rb = GetComponent<Rigidbody2D>();
            col = GetComponent<Collider2D>();
            body = GetComponent<SpriteRenderer>();
            if (body == null) body = GetComponentInChildren<SpriteRenderer>();
            baseColor = body != null ? body.color : Color.white;
            baseColor.a = 1f;
            baseScale = transform.localScale;
            spider = GetComponent<SpiderBossAI>();
            if (spider != null)
            {
                spiderAnim = spider.anim;
                spiderVisual = spider.visual;
                spiderOffset = spider.facingAngleOffset;
                if (spiderAnim != null && spiderAnim.runtimeAnimatorController != null)
                {
                    foreach (AnimatorControllerParameter ap in spiderAnim.parameters)
                    {
                        if (ap.name == "Walking" && ap.type == AnimatorControllerParameterType.Bool) animWalking = true;
                        else if (ap.name == "Spit" && ap.type == AnimatorControllerParameterType.Trigger) animSpit = true;
                        else if (ap.name == "Leap" && ap.type == AnimatorControllerParameterType.Trigger) animLeap = true;
                    }
                }
            }
            if (TryGetComponent(out SlimeKingAI king)) king.slimeKingContactDamage = 1;

            if (health != null) health.ScaleHealth(HealthPools[bossId]);
            maxHealth = health != null ? Mathf.Max(1, health.StartingHealth) : HealthPools[bossId];
            lastHealth = health != null ? health.CurrentHealth : maxHealth;

            if (rb != null)
            {
                rb.velocity = Vector2.zero;
                rb.angularVelocity = 0f;
                rb.bodyType = RigidbodyType2D.Kinematic;
                rb.gravityScale = 0f;
                rb.freezeRotation = true;
            }

            home = ground = transform.position;
            Measure();
            arena = InlandCombat.ArenaAround(home, bodyRadius + 0.25f, transform);
            BuildFx();
            begun = true;
            brain = StartCoroutine(Brain());
        }

        void Measure()
        {
            Vector2 pos = transform.position;
            if (body != null && body.sprite != null)
            {
                Bounds b = body.bounds;
                centerOffset = (Vector2)b.center - pos;
                footDepth = Mathf.Clamp(pos.y - b.min.y - 0.08f, 0f, 3f);
                bodyRadius = Mathf.Clamp(Mathf.Min(b.extents.x, b.extents.y) * 0.85f, 0.35f, 1.6f);
            }
            if (col != null)
            {
                Bounds cb = col.bounds;
                float r = Mathf.Min(cb.extents.x, cb.extents.y);
                if (r > 0.05f) bodyRadius = Mathf.Clamp(r, 0.3f, 1.6f);
            }
        }

        void BuildFx()
        {
            fx = new GameObject("Inland Boss · " + Title);
            fx.transform.SetParent(InlandCombat.FxRoot, false);
            Transform r = fx.transform;
            hazards = new GameObject("Hazards").transform;
            hazards.SetParent(r, false);
            knock = new GameObject("Knock Source").transform;
            knock.SetParent(r, false);

            shadow = BossArt.NewSprite(r, "Shadow", BossArt.Ellipse, new Color(0.03f, 0.02f, 0.08f, 0.45f), -18);
            aura = BossArt.NewSprite(r, "Aura", BossArt.SoftDisc, InlandCombat.A(main, 0.2f), -17);
            ambient = BossArt.Loop(r, ground, main, hot, 6f, 0.6f, 0.05f, 0.12f, 1.4f, -0.05f,
                new Vector2(bodyRadius * 2f, bodyRadius), true);

            voice = fx.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0f;
        }

        // =====================================================================
        // brain
        // =====================================================================

        IEnumerator Brain()
        {
            // Sleep until the hero walks in (or lands a hit from range).
            while (!defeated && !awake)
            {
                if (!HarborGame.Blocked && InlandCombat.TryGetPlayerPoint(out Vector2 p) && Vector2.Distance(p, ground) < 10.5f)
                    awake = true;
                yield return null;
            }
            if (!introDone) yield return Intro();
            while (!defeated)
            {
                if (!InlandCombat.PlayerAlive)
                {
                    if (!playerLost)
                    {
                        playerLost = true;
                        ClearHazards();
                        ResetPose();
                        hint = string.Empty;
                    }
                    yield return null;
                    continue;
                }
                playerLost = false;
                if (HarborGame.Blocked)
                {
                    yield return null;
                    continue;
                }
                if (pendingPhase > phase)
                {
                    yield return PhaseShift();
                    continue;
                }
                yield return RunInterruptible(Reposition());
                if (interrupted || defeated) continue;
                string next = PickAttack();
                lastAttack = next;
                yield return RunInterruptible(AttackRoutine(next));
                if (interrupted || defeated) continue;
                yield return RunInterruptible(Rest(phase == 1 ? 0.9f : phase == 2 ? 0.7f : 0.5f));
            }
        }

        // Runs one routine as its own coroutine so a phase change or the hero's death can cut it short.
        IEnumerator RunInterruptible(IEnumerator routine)
        {
            interrupted = false;
            attackRunning = true;
            attack = StartCoroutine(Drive(routine));
            while (attackRunning)
            {
                if (defeated) yield break;
                if (!InlandCombat.PlayerAlive || pendingPhase > phase)
                {
                    if (attack != null) StopCoroutine(attack);
                    attack = null;
                    attackRunning = false;
                    interrupted = true;
                    ClearHazards();
                    ResetPose();
                    hint = string.Empty;
                    yield break;
                }
                yield return null;
            }
        }

        IEnumerator Drive(IEnumerator routine)
        {
            while (routine.MoveNext()) yield return routine.Current;
            attackRunning = false;
        }

        // Waits only while the game is running (menus, dialogue and transitions pause the fight).
        IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                if (!HarborGame.Blocked) t += Time.deltaTime;
                yield return null;
            }
        }

        string PickAttack()
        {
            List<(string name, float weight)> options = new List<(string name, float weight)>();
            switch (bossId)
            {
                case 0:
                    options.Add(("slam", 3f));
                    options.Add(("volley", 3f));
                    if (phase >= 2) options.Add(("surge", 3f));
                    break;
                case 1:
                    options.Add(("step", 3f));
                    options.Add(("sweep", 3f));
                    options.Add(("orbs", 3f));
                    break;
                case 2:
                    options.Add(("lance", 3f));
                    options.Add(("nova", 2.5f));
                    options.Add(("shards", 3f));
                    break;
                case 3:
                    options.Add(("mortar", 3f));
                    options.Add(("bramble", 3f));
                    options.Add(("venom", 2.5f));
                    break;
                default:
                    options.Add(("pounce", 3f));
                    options.Add(("spit", 3f));
                    options.Add(("web", 2.5f));
                    break;
            }
            float total = 0f;
            foreach ((string name, float weight) o in options) if (o.name != lastAttack) total += o.weight;
            float roll = Random.value * total;
            foreach ((string name, float weight) o in options)
            {
                if (o.name == lastAttack) continue;
                roll -= o.weight;
                if (roll <= 0f) return o.name;
            }
            return options[0].name;
        }

        IEnumerator AttackRoutine(string name)
        {
            switch (name)
            {
                case "slam": return QuakeSlam();
                case "volley": return OozeVolley();
                case "surge": return SlimeSurge();
                case "step": return PhantomStep();
                case "sweep": return SpectralSweep();
                case "orbs": return SoulOrbs();
                case "lance": return PrismLance();
                case "nova": return ShatterNova();
                case "shards": return ShardFan();
                case "mortar": return ThornMortar();
                case "bramble": return BrambleWave();
                case "venom": return VenomPatches();
                case "pounce": return PredatorPounce();
                case "spit": return VenomSpit();
                case "web": return WebShockwave();
            }
            return Rest(0.5f);
        }

        void SetHint(string text, float seconds)
        {
            hint = text ?? string.Empty;
            hintUntil = Time.time + seconds;
        }

        void ResetPose()
        {
            lift = 0f;
            squash = Vector2.zero;
            alphaMul = 1f;
            auraBoost = 0f;
            walking = false;
            faceLocked = false;
            if (!defeated) invulnerable = false;
        }

        void ClearHazards()
        {
            InlandCombat.ClearChildren(hazards);
        }

        // =====================================================================
        // intro / phases
        // =====================================================================

        static readonly string[] IntroLines =
        {
            "The Tide-Crowned Slime King rises from the ooze!",
            "The Dread Magistrate calls the court to order...",
            "The Crystal Warden awakens!",
            "The Briar Sovereign uncoils its thorns!",
            "The Brood Weaver descends from the dark!"
        };

        static readonly string[] Phase2Lines =
        {
            "The tide swells! The King bounces faster.",
            "Order! Order! The Magistrate grows restless.",
            "The Warden's prism flares brighter!",
            "The briars thicken across the keep.",
            "The Brood Weaver hisses and quickens!"
        };

        static readonly string[] Phase3Lines =
        {
            "Royal frenzy! The Slime King is enraged.",
            "Final verdict! The Magistrate is enraged.",
            "Prism overload! The Warden is enraged.",
            "Thorn storm! The Sovereign is enraged.",
            "Brood frenzy! The Weaver is enraged."
        };

        IEnumerator Intro()
        {
            invulnerable = true;
            SetHint(IntroLines[bossId], 2.6f);
            Play("boom", 0.6f, 0.9f);
            Roar(main, 7f);
            InlandCombat.Shake();
            float t = 0f, next = 0f;
            while (t < 1.4f)
            {
                if (!HarborGame.Blocked)
                {
                    t += Time.deltaTime;
                    next -= Time.deltaTime;
                    auraBoost = 0.3f + 0.2f * Mathf.Sin(t * 12f);
                    squash = new Vector2(0.06f, -0.05f) * Mathf.Sin(t * 10f);
                    if (next <= 0f)
                    {
                        next = 0.25f;
                        BossArt.Burst(hazards, Center + Random.insideUnitCircle * bodyRadius * 0.6f, hot, main, 8,
                            0.8f, 2.6f, 0.05f, 0.13f, 0.5f, -0.15f, 0.2f, true);
                    }
                }
                yield return null;
            }
            auraBoost = 0f;
            squash = Vector2.zero;
            introDone = true;
            invulnerable = false;
        }

        IEnumerator PhaseShift()
        {
            phase = Mathf.Clamp(pendingPhase, 1, 3);
            ClearHazards();
            ResetPose();
            invulnerable = true;
            SetHint(phase == 2 ? Phase2Lines[bossId] : Phase3Lines[bossId], 2.6f);
            AudioClip thunder = BossArt.Load("SkillSfx/thunder");
            if (thunder != null && voice != null) voice.PlayOneShot(thunder, 0.5f);
            Play("boom", 0.7f, phase == 2 ? 1f : 0.85f);
            InlandCombat.Shake();
            float t = 0f, next = 0f;
            while (t < 1.25f)
            {
                if (!HarborGame.Blocked)
                {
                    t += Time.deltaTime;
                    next -= Time.deltaTime;
                    squash = new Vector2(0.08f, -0.06f) * Mathf.Sin(t * 14f);
                    auraBoost = 0.35f + 0.2f * Mathf.Sin(t * 20f);
                    if (next <= 0f)
                    {
                        next = 0.2f;
                        BossArt.Burst(hazards, Center + Random.insideUnitCircle * bodyRadius * 0.6f, hot, deep, 8,
                            1f, 3f, 0.06f, 0.15f, 0.5f, -0.2f, 0.2f, true);
                    }
                }
                yield return null;
            }
            squash = Vector2.zero;
            auraBoost = 0f;
            Roar(hot, 9f);
            BossArt.Burst(hazards, Center, hot, main, 40, 3f, 6f, 0.08f, 0.2f, 0.6f, 0f, bodyRadius * 0.8f);
            Play("chime", 0.45f, phase == 2 ? 0.9f : 0.75f);
            if (ambient != null)
            {
                ParticleSystem.EmissionModule em = ambient.emission;
                em.rateOverTime = 6f * (1f + 0.7f * (phase - 1));
            }
            yield return Wait(0.35f);
            invulnerable = false;
        }

        // =====================================================================
        // movement
        // =====================================================================

        Vector2 Center => ground + Vector2.up * (lift + bob) + centerOffset;
        float Tempo => phase == 1 ? 1f : phase == 2 ? 0.86f : 0.74f;
        float Warn(float seconds) => Mathf.Max(0.5f, seconds * Tempo);
        float MaxRingRadius => Mathf.Sqrt(arena.width * arena.width + arena.height * arena.height) + 2f;

        Vector2 PlayerAim()
        {
            return InlandCombat.TryGetPlayerPoint(out Vector2 p) ? p : ground + Vector2.down * 2f;
        }

        Rect Reach
        {
            get
            {
                Rect r = arena;
                r.xMin -= 1.2f; r.xMax += 1.2f; r.yMin -= 1.2f; r.yMax += 1.2f;
                return r;
            }
        }

        // Where the body can actually stand: inside the arena and not past a wall.
        Vector2 Landing(Vector2 want)
        {
            return InlandCombat.Sweep(ground, InlandCombat.ClampTo(arena, want), bodyRadius * 0.8f, transform);
        }

        void Step(Vector2 toward, float maxDelta)
        {
            Vector2 next = Vector2.MoveTowards(ground, InlandCombat.ClampTo(arena, toward), maxDelta);
            ground = InlandCombat.Sweep(ground, next, bodyRadius * 0.8f, transform);
        }

        static float AngleTo(Vector2 from, Vector2 to)
        {
            Vector2 d = to - from;
            return Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        }

        static Vector2 Dir(float deg) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));

        IEnumerator Reposition()
        {
            Vector2 p = PlayerAim();
            float preferred = bossId == 0 ? 2.6f : bossId == 1 ? 4.2f : bossId == 2 ? 4.4f : bossId == 3 ? 0f : 3.6f;
            Vector2 goal;
            if (bossId == 3)
            {
                goal = home + Random.insideUnitCircle * 1.8f;
            }
            else
            {
                Vector2 away = ground - p;
                if (away.sqrMagnitude < 0.01f) away = Random.insideUnitCircle.normalized;
                Vector2 side = new Vector2(-away.y, away.x).normalized * Random.Range(-1.4f, 1.4f);
                goal = p + away.normalized * preferred + side;
            }
            goal = InlandCombat.ClampTo(arena, goal);
            float speed = (bossId == 1 ? 2.8f : bossId == 3 ? 1.4f : 2.3f) + 0.4f * (phase - 1);
            float limit = phase == 1 ? 0.9f : 0.7f;
            float t = 0f;
            walking = true;
            while (t < limit && Vector2.Distance(ground, goal) > 0.08f)
            {
                if (!HarborGame.Blocked)
                {
                    t += Time.deltaTime;
                    Step(goal, speed * Time.deltaTime);
                    if (bossId == 0) lift = Mathf.Abs(Mathf.Sin(t * 9f)) * 0.14f;
                }
                yield return null;
            }
            lift = 0f;
            walking = false;
        }

        IEnumerator Rest(float seconds)
        {
            yield return Wait(seconds);
        }

        // A leap is invulnerable while airborne and always lands inside the arena.
        IEnumerator Leap(Vector2 target, float duration, float height)
        {
            Vector2 from = ground;
            Vector2 to = Landing(target);
            invulnerable = true;
            faceLocked = true;
            Play("whoosh", 0.4f, 0.9f);
            float t = 0f;
            while (t < duration)
            {
                if (!HarborGame.Blocked)
                {
                    t += Time.deltaTime;
                    float k = Mathf.Clamp01(t / duration);
                    ground = Vector2.Lerp(from, to, k);
                    lift = Mathf.Sin(k * Mathf.PI) * height;
                    squash = new Vector2(-0.08f, 0.12f) * Mathf.Sin(k * Mathf.PI);
                }
                yield return null;
            }
            ground = to;
            lift = 0f;
            squash = new Vector2(0.18f, -0.16f);
            invulnerable = false;
            faceLocked = false;
        }

        // Body crouches before a jump or a lunge.
        IEnumerator Crouch(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                if (!HarborGame.Blocked)
                {
                    t += Time.deltaTime;
                    squash = new Vector2(0.12f, -0.12f) * Mathf.Clamp01(t / seconds);
                }
                yield return null;
            }
        }

        // A gathering orb and a closing ring announce every projectile attack.
        IEnumerator Charge(float seconds, Color c)
        {
            SpriteRenderer orb = BossArt.NewSprite(hazards, "Charge Orb", BossArt.SoftDisc, InlandCombat.A(c, 0f), BossArt.FxOrder);
            SpriteRenderer core = BossArt.NewSprite(orb.transform, "Core", BossArt.Disc, Color.Lerp(c, Color.white, 0.6f), BossArt.FxOrder + 1);
            SpriteRenderer ring = BossArt.NewSprite(hazards, "Charge Ring", BossArt.Ring, InlandCombat.A(c, 0f), BossArt.FxOrder);
            core.transform.localScale = Vector3.one * 0.3f;
            Play("blip", 0.4f, 0.8f);
            float t = 0f;
            while (t < seconds)
            {
                if (!HarborGame.Blocked)
                {
                    t += Time.deltaTime;
                    float k = Mathf.Clamp01(t / seconds);
                    Vector2 at = Center;
                    orb.transform.position = ring.transform.position = at;
                    orb.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, bodyRadius * 2.4f, k);
                    orb.color = InlandCombat.A(c, 0.55f * k);
                    float rs = Mathf.Lerp(bodyRadius * 6f, bodyRadius * 1.6f, k);
                    ring.transform.localScale = new Vector3(rs, rs, 1f);
                    ring.color = InlandCombat.A(k > 0.85f ? Color.white : c, 0.25f + 0.65f * k);
                    auraBoost = 0.4f * k;
                    squash = new Vector2(-0.05f, 0.06f) * k;
                }
                yield return null;
            }
            if (orb != null) Destroy(orb.gameObject);
            if (ring != null) Destroy(ring.gameObject);
            auraBoost = 0f;
            squash = Vector2.zero;
            Play("chime", 0.3f, 1.2f);
        }

        InlandStrike Circle(Vector2 c, float radius, float warn, int damage, Color color, bool falling = false,
                            Action<Vector2> after = null)
        {
            return InlandStrike.Circle(hazards, knock, c, radius, warn, damage, color, at =>
            {
                BossArt.Burst(hazards, at, color, Color.white, 14, 1.5f, 4f, 0.06f, 0.14f, 0.4f, 0f, radius * 0.4f);
                Play("thud", 0.45f, Random.Range(0.85f, 1.05f));
                after?.Invoke(at);
            }, falling);
        }

        void Fan(Vector2 origin, float aimDeg, int count, float stepDeg, float speed, float radius, int damage, Color c,
                 float life = 4.5f, float turnRate = 0f, float accel = 0f)
        {
            for (int i = 0; i < count; i++)
            {
                float a = aimDeg + (i - (count - 1) * 0.5f) * stepDeg;
                InlandBolt.Fire(hazards, knock, transform, origin, Dir(a) * speed, radius, damage, c, life, turnRate, accel);
            }
            BossArt.Burst(hazards, origin, c, Color.white, 10, 1f, 3f, 0.05f, 0.1f, 0.3f);
        }

        // A full ring of bolts with a readable gap around `gapDeg`.
        void Radial(Vector2 origin, int count, float offsetDeg, float speed, float radius, int damage, Color c,
                    float gapDeg = 0f, float gapHalf = 0f)
        {
            for (int i = 0; i < count; i++)
            {
                float a = offsetDeg + 360f * i / count;
                if (gapHalf > 0f && Mathf.Abs(Mathf.DeltaAngle(a, gapDeg)) <= gapHalf) continue;
                InlandBolt.Fire(hazards, knock, transform, origin, Dir(a) * speed, radius, damage, c, 5f);
            }
            if (gapHalf > 0f)
                InlandFade.Create(hazards, BossArt.SoftDisc, origin + Dir(gapDeg) * 1.6f, Vector3.one * 0.8f,
                    Vector3.one * 1.8f, Color.white, 0.8f, 0.7f, BossArt.GroundOrder + 7);
        }

        void Roar(Color c, float size)
        {
            InlandFade.Create(hazards, BossArt.Ring, Center, Vector3.one * bodyRadius * 2f, Vector3.one * size, c, 0.85f, 0.55f, BossArt.FxOrder + 2);
            InlandFade.Create(hazards, BossArt.SoftDisc, Center, Vector3.one * bodyRadius * 2f, Vector3.one * size * 0.6f, c, 0.4f, 0.45f, BossArt.FxOrder + 1);
        }

        void Afterimage(Color c)
        {
            if (body == null || body.sprite == null) return;
            Transform b = body.transform;
            InlandFade.Create(hazards, body.sprite, b.position, b.lossyScale, b.lossyScale * 1.04f, c, 0.5f, 0.32f,
                body.sortingOrder - 1, body.flipX, b.rotation);
        }

        void SpiderAnim(string trigger)
        {
            if (spiderAnim == null || !spiderAnim.isActiveAndEnabled || spiderAnim.runtimeAnimatorController == null) return;
            if ((trigger == "Spit" && animSpit) || (trigger == "Leap" && animLeap)) spiderAnim.SetTrigger(trigger);
        }

        // =====================================================================
        // 0 - Tide-Crowned Slime King
        // =====================================================================

        IEnumerator QuakeSlam()
        {
            SetHint("Quake Slam! Leave the ring before it lands.", 2.6f);
            yield return Crouch(0.3f * Tempo);
            Vector2 target = Landing(PlayerAim());
            float warn = Warn(1.0f);
            float radius = 1.5f + 0.15f * (phase - 1);
            Circle(target, radius, warn, phase >= 3 ? 2 : 1, main);
            yield return Leap(target, warn, 2.2f);
            InlandCombat.Shake();
            Play("boom", 0.6f, 1f);
            BossArt.Burst(hazards, ground, main, hot, 24, 2f, 5f, 0.08f, 0.18f, 0.5f, 0f, radius * 0.5f, true);
            InlandRing.Emit(hazards, knock, ground, 5.2f + 0.4f * phase, 0.34f, Random.Range(0f, 360f),
                78f - 10f * phase, 1, main, MaxRingRadius, 0.3f);
            yield return Wait(0.6f);
        }

        IEnumerator OozeVolley()
        {
            SetHint("Ooze Volley! Weave between the globs.", 2.6f);
            yield return Charge(Warn(0.7f), main);
            int count = phase == 1 ? 5 : 7;
            float aim = AngleTo(Center, PlayerAim());
            Fan(Center, aim, count, 15f, 4.2f + 0.4f * phase, 0.21f, 1, main);
            Play("splash", 0.5f, 1.1f);
            if (phase >= 3)
            {
                yield return Wait(0.45f);
                Fan(Center, AngleTo(Center, PlayerAim()) + 7.5f, count, 15f, 4.6f, 0.21f, 1, hot);
                Play("splash", 0.45f, 1.25f);
            }
            yield return Wait(0.5f);
        }

        IEnumerator SlimeSurge()
        {
            SetHint("Slime Surge! Three bounces incoming.", 3.2f);
            for (int i = 0; i < 3; i++)
            {
                Vector2 target = Landing(PlayerAim());
                float warn = Warn(0.78f - 0.06f * i);
                Circle(target, 1.25f, warn, 1, hot);
                yield return Leap(target, warn, 1.6f);
                Play("splash", 0.45f, 0.9f + 0.1f * i);
                BossArt.Burst(hazards, ground, hot, main, 14, 1.5f, 4f, 0.06f, 0.14f, 0.4f, 0f, 0.5f, true);
                if (phase >= 3 && i == 2)
                    InlandRing.Emit(hazards, knock, ground, 5.6f, 0.3f, Random.Range(0f, 360f), 60f, 1, hot, MaxRingRadius, 0.25f);
                yield return Wait(0.14f);
            }
            yield return Wait(0.5f);
        }

        // =====================================================================
        // 1 - Dread Magistrate
        // =====================================================================

        IEnumerator PhantomStep()
        {
            SetHint("Phantom Step! Watch where the mist gathers.", 2.8f);
            invulnerable = true;
            Play("whoosh", 0.45f, 0.75f);
            BossArt.Burst(hazards, Center, main, deep, 18, 0.6f, 2f, 0.12f, 0.28f, 0.8f, -0.1f, bodyRadius * 0.6f, true);
            float t = 0f;
            while (t < 0.35f)
            {
                if (!HarborGame.Blocked)
                {
                    t += Time.deltaTime;
                    alphaMul = Mathf.Lerp(1f, 0.12f, t / 0.35f);
                }
                yield return null;
            }

            Vector2 p = PlayerAim();
            Vector2 dest = ground;
            for (int i = 0; i < 10; i++)
            {
                Vector2 c = InlandCombat.ClampTo(arena, p + Dir(Random.Range(0f, 360f)) * Random.Range(2.4f, 3.4f));
                if (InlandCombat.Clear(c, bodyRadius * 0.8f, transform)) { dest = c; break; }
            }
            float warn = Warn(0.85f);
            Circle(dest, 1.15f, warn, 1, main);
            BossArt.Burst(hazards, dest, main, hot, 14, 0.3f, 1.2f, 0.15f, 0.3f, warn, -0.1f, 0.8f, true);
            yield return Wait(warn);
            ground = dest;
            t = 0f;
            while (t < 0.2f)
            {
                if (!HarborGame.Blocked)
                {
                    t += Time.deltaTime;
                    alphaMul = Mathf.Lerp(0.12f, 1f, t / 0.2f);
                }
                yield return null;
            }
            alphaMul = 1f;
            invulnerable = false;
            int count = 8 + 2 * (phase - 1);
            float offset = Random.Range(0f, 360f);
            Radial(Center, count, offset, 3.4f, 0.18f, 1, hot);
            Play("chime", 0.4f, 0.8f);
            if (phase >= 3)
            {
                yield return Wait(0.4f);
                Radial(Center, count, offset + 180f / count, 3.6f, 0.18f, 1, main);
                Play("chime", 0.35f, 0.9f);
            }
            yield return Wait(0.6f);
        }

        IEnumerator SpectralSweep()
        {
            SetHint("Spectral Sweep! Step out of the lane.", 2.8f);
            int lanes = phase;
            float warn = Warn(0.9f);
            if (lanes < 3)
            {
                for (int i = 0; i < lanes; i++)
                {
                    SweepLane(AngleTo(Center, PlayerAim()), warn);
                    yield return Wait(i < lanes - 1 ? warn * 0.6f : 0f);
                }
            }
            else
            {
                float aim = AngleTo(Center, PlayerAim());
                SweepLane(aim - 28f, warn);
                SweepLane(aim, warn);
                SweepLane(aim + 28f, warn);
            }
            float t = 0f;
            while (t < warn)
            {
                if (!HarborGame.Blocked)
                {
                    t += Time.deltaTime;
                    auraBoost = 0.4f * (t / warn);
                }
                yield return null;
            }
            auraBoost = 0f;
            yield return Wait(0.5f);
        }

        void SweepLane(float angle, float warn)
        {
            Vector2 origin = Center;
            Vector2 dir = Dir(angle);
            float len = InlandCombat.WallDistance(origin, dir, 13f, transform) + 0.4f;
            InlandStrike.Line(hazards, knock, origin, angle, len, 1.4f, warn, 1, main, at =>
            {
                for (int i = 1; i <= 5; i++)
                    BossArt.Burst(hazards, at + dir * (len * i / 6f), hot, main, 6, 0.8f, 2.4f, 0.06f, 0.14f, 0.4f, 0f, 0.4f, true);
                Play("whoosh", 0.5f, 1.2f);
            });
            Play("blip", 0.3f, 0.7f);
        }

        IEnumerator SoulOrbs()
        {
            SetHint("Soul Orbs! They curve after you - keep moving.", 2.8f);
            yield return Charge(Warn(0.75f), hot);
            int count = 3 + (phase - 1);
            Fan(Center, AngleTo(Center, PlayerAim()), count, 32f, 2.9f, 0.22f, 1, hot, 5f, 50f + 15f * phase);
            Play("chime", 0.4f, 0.7f);
            yield return Wait(0.8f);
        }

        // =====================================================================
        // 2 - Crystal Warden
        // =====================================================================

        IEnumerator PrismLance()
        {
            SetHint("Crystal Lance! Step out of the lane.", 2.8f);
            int charges = phase;
            for (int i = 0; i < charges; i++)
            {
                float warn = Warn(i == 0 ? 1.05f : 0.8f);
                float ang = AngleTo(ground, PlayerAim());
                Vector2 end = LanceEnd(ang);
                InlandStrike lane = InlandStrike.Line(hazards, knock, ground, ang, (end - ground).magnitude + bodyRadius,
                    bodyRadius * 2f + 0.2f, warn, 0, main).Hold();
                Play("blip", 0.35f, 0.7f);
                float t = 0f;
                faceLocked = false;
                while (t < warn)
                {
                    if (!HarborGame.Blocked)
                    {
                        t += Time.deltaTime;
                        if (t < warn * 0.65f)
                        {
                            ang = Mathf.MoveTowardsAngle(ang, AngleTo(ground, PlayerAim()), 160f * Time.deltaTime);
                            end = LanceEnd(ang);
                            if (lane != null) lane.SetLine(ground, ang, (end - ground).magnitude + bodyRadius);
                        }
                        else faceLocked = true;
                        squash = new Vector2(0.1f, -0.08f) * (t / warn);
                        auraBoost = 0.4f * (t / warn);
                    }
                    yield return null;
                }
                if (lane != null) lane.Release();
                squash = Vector2.zero;
                auraBoost = 0f;
                Play("whoosh", 0.55f, 1.1f);
                bool hit = false;
                float trail = 0f;
                int damage = phase >= 3 ? 2 : 1;
                while (Vector2.Distance(ground, end) > 0.05f)
                {
                    if (!HarborGame.Blocked)
                    {
                        Vector2 before = ground;
                        Step(end, 13f * Time.deltaTime);
                        if ((ground - before).sqrMagnitude < 0.00001f) break; // blocked by geometry
                        trail -= Time.deltaTime;
                        if (trail <= 0f) { trail = 0.045f; Afterimage(main); }
                        if (!hit && InlandCombat.TryGetPlayerPoint(out Vector2 p) &&
                            Vector2.Distance(p, ground + centerOffset * 0.5f) <= bodyRadius + 0.4f)
                        {
                            hit = true;
                            InlandCombat.Hurt(knock, damage, ground, true);
                        }
                    }
                    yield return null;
                }
                faceLocked = false;
                InlandCombat.Shake();
                Play("thud", 0.6f, 0.8f);
                BossArt.Burst(hazards, ground, hot, main, 18, 1.5f, 4.5f, 0.06f, 0.14f, 0.45f, 0f, bodyRadius * 0.6f);
                squash = new Vector2(0.16f, -0.14f);
                yield return Wait(i < charges - 1 ? 0.3f : 0.6f);
            }
        }

        Vector2 LanceEnd(float ang)
        {
            Vector2 want = ground + Dir(ang) * 9f;
            return InlandCombat.Sweep(ground, InlandCombat.ClampTo(arena, want), bodyRadius * 0.8f, transform);
        }

        IEnumerator ShatterNova()
        {
            SetHint("Shatter Nova! Run for the bright gap.", 2.8f);
            yield return Charge(Warn(0.9f), hot);
            float gap = 72f - 10f * (phase - 1);
            float gapAt = Random.Range(0f, 360f);
            EmitNova(gapAt, gap);
            if (phase >= 3)
            {
                yield return Wait(0.8f);
                EmitNova(gapAt + Random.Range(100f, 160f) * (Random.value < 0.5f ? 1f : -1f), gap);
            }
            yield return Wait(0.9f);
        }

        void EmitNova(float gapAt, float gap)
        {
            InlandRing.Emit(hazards, knock, Center, 4.8f + 0.5f * phase, 0.42f, gapAt, gap, 1, main, MaxRingRadius, 0.5f);
            BossArt.Burst(hazards, Center, main, hot, 26, 2f, 5f, 0.06f, 0.14f, 0.5f, 0f, bodyRadius * 0.6f);
            Play("boom", 0.55f, 1.3f);
            Play("chime", 0.4f, 1.5f);
            InlandCombat.Shake();
        }

        IEnumerator ShardFan()
        {
            SetHint("Shard Fan! Slip between the crystals.", 2.6f);
            int volleys = phase >= 3 ? 2 : 1;
            int count = phase == 1 ? 3 : 5;
            for (int v = 0; v < volleys; v++)
            {
                float aim = AngleTo(Center, PlayerAim()) + (v == 1 ? 10f : 0f);
                float warn = Warn(v == 0 ? 0.65f : 0.5f);
                List<InlandStrike> previews = new List<InlandStrike>();
                for (int i = 0; i < count; i++)
                {
                    float a = aim + (i - (count - 1) * 0.5f) * 20f;
                    previews.Add(InlandStrike.Line(hazards, knock, Center, a, 6.5f, 0.2f, warn, 0, hot).Hold());
                }
                yield return Charge(warn, hot);
                foreach (InlandStrike s in previews) if (s != null) Destroy(s.gameObject);
                Fan(Center, aim, count, 20f, 6.4f, 0.18f, 1, hot, 3.5f);
                Play("chime", 0.45f, 1.6f);
                yield return Wait(0.35f);
            }
            yield return Wait(0.5f);
        }

        // =====================================================================
        // 3 - Briar Sovereign
        // =====================================================================

        IEnumerator ThornMortar()
        {
            SetHint("Thorn Mortar! Watch the falling shadows.", 3f);
            yield return Crouch(0.25f);
            squash = Vector2.zero;
            int count = 4 + 2 * (phase - 1);
            Vector2 p = PlayerAim();
            Play("whoosh", 0.4f, 0.8f);
            for (int i = 0; i < count; i++)
            {
                Vector2 at = i == 0 ? p : p + Random.insideUnitCircle * 3.2f;
                at = InlandCombat.ClampTo(Reach, at);
                Circle(at, 0.95f, Warn(1.05f), 1, main, true);
                BossArt.Burst(hazards, Center + Vector2.up * 0.4f, main, hot, 4, 1.5f, 3f, 0.05f, 0.1f, 0.3f, -0.5f, 0.1f);
                yield return Wait(0.17f);
            }
            yield return Wait(Warn(1.05f));
        }

        IEnumerator BrambleWave()
        {
            SetHint("Bramble Wave! Find the gap in the thorns.", 2.8f);
            yield return Charge(Warn(0.75f), hot);
            int count = 12 + 4 * (phase - 1);
            float gapAt = AngleTo(Center, PlayerAim()) + Random.Range(-70f, 70f);
            float gapHalf = phase == 1 ? 32f : 26f;
            Radial(Center, count, Random.Range(0f, 360f), 3.6f, 0.2f, 1, hot, gapAt, gapHalf);
            Play("sizzle", 0.5f, 1f);
            if (phase >= 3)
            {
                yield return Wait(0.6f);
                Radial(Center, count, Random.Range(0f, 360f), 3.8f, 0.2f, 1, main, gapAt + 180f, gapHalf);
                Play("sizzle", 0.45f, 1.2f);
            }
            yield return Wait(0.8f);
        }

        IEnumerator VenomPatches()
        {
            SetHint("Venom Patches! Don't linger in the poison.", 3f);
            Color venom = hot;
            int count = 3 + (phase - 1);
            Vector2 p = PlayerAim();
            float duration = 3.2f + 0.4f * phase;
            Play("splash", 0.45f, 0.8f);
            for (int i = 0; i < count; i++)
            {
                Vector2 at = i == 0 ? p : p + Random.insideUnitCircle * 3f;
                at = InlandCombat.ClampTo(Reach, at);
                Circle(at, 1f, Warn(0.85f), 1, venom, true,
                    c => InlandPatch.Create(hazards, knock, c, 1.05f, duration, 1, venom));
                yield return Wait(0.2f);
            }
            yield return Wait(Warn(0.85f) + 0.4f);
        }

        // =====================================================================
        // 4 - Brood Weaver
        // =====================================================================

        IEnumerator PredatorPounce()
        {
            SetHint("Predator Pounce! Dodge the landing.", 2.6f);
            int pounces = phase >= 3 ? 2 : 1;
            for (int i = 0; i < pounces; i++)
            {
                Vector2 target = Landing(PlayerAim());
                float warn = Warn(0.95f);
                Vector2 d = target - ground;
                InlandStrike lane = InlandStrike.Line(hazards, knock, ground, AngleTo(ground, target), Mathf.Max(0.2f, d.magnitude),
                    bodyRadius * 1.4f, warn, 0, main).Hold();
                Circle(target, 1.35f, warn, phase >= 2 ? 2 : 1, main, false, at =>
                {
                    InlandCombat.Shake();
                    Play("boom", 0.5f, 1.15f);
                });
                Play("blip", 0.35f, 0.6f);
                walking = false;
                yield return Crouch(Mathf.Max(0.1f, warn - 0.35f));
                if (lane != null) Destroy(lane.gameObject);
                SpiderAnim("Leap");
                yield return Leap(target, 0.35f, 1.4f);
                BossArt.Burst(hazards, ground, main, hot, 20, 1.8f, 4.5f, 0.06f, 0.15f, 0.45f, 0f, 0.6f, true);
                yield return Wait(0.3f);
            }
            yield return Wait(0.45f);
        }

        IEnumerator VenomSpit()
        {
            SetHint("Venom Spit! Mind the puddles.", 2.6f);
            int volleys = phase >= 3 ? 2 : 1;
            for (int v = 0; v < volleys; v++)
            {
                yield return Charge(Warn(v == 0 ? 0.6f : 0.45f), main);
                SpiderAnim("Spit");
                int count = phase == 1 ? 3 : 5;
                Vector2 p = PlayerAim();
                Fan(Center, AngleTo(Center, p), count, 18f, 5.6f, 0.19f, 1, main, 3.5f);
                Play("splash", 0.45f, 1.3f);
                Vector2 puddle = InlandCombat.ClampTo(Reach, p);
                Color venom = main;
                Circle(puddle, 1f, Warn(0.8f), 0, venom, true,
                    c => InlandPatch.Create(hazards, knock, c, 1.05f, 3f + 0.3f * phase, 1, venom));
                yield return Wait(0.35f);
            }
            yield return Wait(0.6f);
        }

        IEnumerator WebShockwave()
        {
            SetHint("Web Shockwave! Run through the gap.", 2.8f);
            Color silk = Color.Lerp(Color.white, main, 0.35f);
            yield return Charge(Warn(0.85f), silk);
            int rings = phase >= 2 ? 2 : 1;
            float gap = 66f - 8f * (phase - 1);
            float gapAt = Random.Range(0f, 360f);
            for (int i = 0; i < rings; i++)
            {
                InlandRing.Emit(hazards, knock, ground, 4.6f + 0.5f * phase, 0.36f, gapAt, gap, 1, silk, MaxRingRadius, 0.45f);
                BossArt.Burst(hazards, ground, silk, main, 20, 1.6f, 4f, 0.05f, 0.12f, 0.45f, 0f, 0.5f);
                Play("whoosh", 0.5f, 0.8f);
                InlandCombat.Shake();
                if (i < rings - 1)
                {
                    yield return Wait(0.75f);
                    gapAt += Random.Range(110f, 170f) * (Random.value < 0.5f ? 1f : -1f);
                }
            }
            yield return Wait(0.9f);
        }

        // =====================================================================
        // per-frame presentation
        // =====================================================================

        void Update()
        {
            if (!begun) return;
            if (health != null) lastHealth = health.CurrentHealth;
            if (flashT > 0f) flashT -= Time.deltaTime;
            squash = Vector2.Lerp(squash, Vector2.zero, Time.deltaTime * 6f);
        }

        void LateUpdate()
        {
            if (!begun || defeated) return;
            float now = Time.time;
            bob = bossId == 1 ? 0.14f + 0.1f * Mathf.Sin(now * 2.2f) : 0f;
            Vector2 pos = ground + Vector2.up * (lift + bob);
            transform.position = new Vector3(pos.x, pos.y, transform.position.z);
            if (rb != null)
            {
                rb.position = pos;
                rb.velocity = Vector2.zero;
            }
            transform.localScale = new Vector3(baseScale.x * (1f + squash.x), baseScale.y * (1f + squash.y), baseScale.z);

            if (body != null)
            {
                Color c = flashT > 0f && HarborSettings.Flashes ? Color.Lerp(baseColor, hot, 0.55f) : baseColor;
                if (invulnerable && introDone && !defeated) c = Color.Lerp(c, Color.white, 0.15f + 0.1f * Mathf.Sin(now * 20f));
                c.a = alphaMul;
                body.color = c;
            }

            bool hasPlayer = InlandCombat.TryGetPlayerPoint(out Vector2 p);
            if (hasPlayer && !faceLocked)
            {
                if (spider != null)
                {
                    Vector2 d = p - ground;
                    if (d.sqrMagnitude > 0.0001f)
                    {
                        float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + spiderOffset;
                        Transform turn = spiderVisual != null ? spiderVisual : transform;
                        turn.rotation = Quaternion.RotateTowards(turn.rotation, Quaternion.AngleAxis(ang, Vector3.forward), 540f * Time.deltaTime);
                    }
                }
                else if (body != null && Mathf.Abs(p.x - ground.x) > 0.2f)
                {
                    body.flipX = p.x < ground.x;
                }
            }
            if (animWalking && spiderAnim != null && spiderAnim.isActiveAndEnabled)
                spiderAnim.SetBool("Walking", walking);

            if (fx != null)
            {
                float air = Mathf.Clamp01(lift / 2.4f);
                shadow.transform.position = ground + Vector2.down * footDepth;
                shadow.transform.localScale = new Vector3(bodyRadius * 2.6f, bodyRadius * 0.75f, 1f) * Mathf.Lerp(1f, 0.6f, air);
                shadow.color = new Color(0.03f, 0.02f, 0.08f, Mathf.Lerp(0.45f, 0.22f, air) * Mathf.Max(0.3f, alphaMul));
                aura.transform.position = ground + Vector2.down * (footDepth * 0.5f);
                float pulse = 0.18f + 0.06f * Mathf.Sin(now * 3f) + auraBoost * 0.5f + 0.04f * (phase - 1);
                aura.color = InlandCombat.A(main, pulse * Mathf.Max(0.3f, alphaMul));
                aura.transform.localScale = Vector3.one * bodyRadius * (3.6f + auraBoost * 2f);
                if (ambient != null) ambient.transform.position = Center;
            }
        }

        void Ting()
        {
            if (Time.time < nextTing) return;
            nextTing = Time.time + 0.15f;
            InlandFade.Create(hazards != null ? hazards : InlandCombat.FxRoot, BossArt.Ring, Center,
                Vector3.one * bodyRadius * 1.6f, Vector3.one * bodyRadius * 3f, Color.white, 0.7f, 0.22f, BossArt.FxOrder + 2);
            Play("blip", 0.3f, 1.8f);
        }

        void Play(string kind, float volume, float pitch = 1f)
        {
            if (voice == null) { InlandCombat.Play(kind, volume, pitch); return; }
            voice.pitch = pitch;
            AudioClip clip = BossArt.Synth(kind);
            if (clip != null) voice.PlayOneShot(clip, volume);
        }

        // =====================================================================
        // lifecycle
        // =====================================================================

        void OnEnable()
        {
            if (!begun || defeated) return;
            if (fx != null) fx.SetActive(true);
            if (HarborGame.Instance != null) HarborGame.Instance.ActiveInlandBoss = this;
            if (brain == null) brain = StartCoroutine(Brain());
        }

        void OnDisable()
        {
            if (!begun) return;
            StopAllCoroutines();
            brain = attack = null;
            attackRunning = false;
            ClearHazards();
            ResetPose();
            if (!introDone) invulnerable = false;
            hint = string.Empty;
            if (fx != null) fx.SetActive(false);
            HarborGame game = HarborGame.Instance;
            if (game != null && ReferenceEquals(game.ActiveInlandBoss, this)) game.ActiveInlandBoss = null;
        }

        void OnDestroy()
        {
            if (fx != null) Destroy(fx);
            fx = null;
            HarborGame game = HarborGame.Instance;
            if (game != null && ReferenceEquals(game.ActiveInlandBoss, this)) game.ActiveInlandBoss = null;
        }
    }
}
