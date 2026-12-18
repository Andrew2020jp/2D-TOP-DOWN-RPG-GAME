using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

namespace Cinderport
{
    // Two original Harbor bosses driven entirely from code:
    //   index 0  Kiln Warden  - heavy furnace colossus: lane charges, jump stomps with gapped shockwaves,
    //                           radial magma fissures, ember mortar rain (orange / red).
    //   index 1  Tide Oracle  - floating jellyfish mage: bubble rings, arena-wide tidal sweeps with a safe lane,
    //                           checkerboard riptides, mist-step teleports with droplet fans, homing wisps (cyan / blue).
    // Every attack is announced (Hint text + ground telegraph + sound) before it can hurt the player.
    [DisallowMultipleComponent]
    public sealed class HarborBoss : MonoBehaviour
    {
        [Tooltip("Set to false before Begin() if the supplied frames are drawn facing left.")]
        public bool framesFaceRight = true;

        public int Health => health;
        public int MaxHealth => maxHealth;
        internal BossGuard Guard { get; } = new BossGuard();
        public string Title => title;
        private enum Cue { None, Attack, Roll, Move }
        private Cue cue;
        public string Hint
        {
            get
            {
                if (hint.Length==0 || cue==Cue.None) return hint;
                string button=cue==Cue.Attack ? HarborSettings.AttackHint :
                    cue==Cue.Roll ? HarborSettings.RollHint : HarborSettings.MoveHint;
                return "[ "+button+" ]   "+hint;
            }
        }
        public int Phase => phase;
        public bool IsDefeated => dead;
        internal bool DeathSequencePlaying => dead && onVictory != null;

        internal Rect Arena => arena;
        internal Transform HazardRoot { get { EnsureRoot(); return hazardRoot; } }

        private static readonly Vector2 PlayerCenterOffset = new Vector2(0f, -0.11f);

        // configuration
        private int index;
        private BossCast castArt;

        void WindUp(BossCast.Motif motif,float seconds,Vector2 direction=default)
        {
            if(castArt==null) castArt=new BossCast(HazardRoot,bodySr);
            castArt.Begin(motif,seconds,themeMain,direction);
        }

        // The meteor and its fading embers follow the same flight time as the
        // ground marker. Interrupting the attack destroys the whole hazard root.
        IEnumerator EmberArc(Vector2 target,float seconds)
        {
            Vector2 start=(Vector2)bodySr.bounds.center+Vector2.up*.66f;
            var coal=BossArt.NewSprite(HazardRoot,"Airborne ember",BossArt.Disc,themeHot,-4);
            var trail=new SpriteRenderer[5];
            for(int i=0;i<trail.Length;i++)
                trail[i]=BossArt.NewSprite(coal.transform,"Cinder",BossArt.Square,themeMain,-5);
            coal.transform.localScale=Vector3.one*.35f;
            Vector2 Flight(float k)=>Vector2.Lerp(start,target,k)+Vector2.up*(9*k*(1-k));
            for(float t=0;coal && t<seconds;t+=Time.deltaTime)
            {
                float k=t/seconds;
                coal.transform.position=Flight(k);
                for(int i=0;i<trail.Length;i++)
                {
                    float f=(i+1f)/6;
                    var tip=trail[i];
                    tip.transform.position=Flight(Mathf.Max(0,k-f*.19f));
                    tip.transform.localRotation=Quaternion.Euler(0,0,45+180*k);
                    tip.transform.localScale=Vector3.one*(1-f);
                    tip.color=A(themeMain,(HarborSettings.Flashes?.86f:.46f)*(1-f));
                }
                yield return null;
            }
            if(coal) Destroy(coal.gameObject);
        }
        private Rect arena;
        private Sprite[] frames;
        private Action onVictory;
        private int health = 1, maxHealth = 1;
        private string title = string.Empty, hint = string.Empty;
        private float hintUntil;
        private int phase = 1, pendingPhase = 1;
        private bool begun, dead, invulnerable, bodyHurts = true, charging, playerLostHandled;
        private Color themeMain, themeHot, themeDeep;

        // parts
        private Transform body;
        private SpriteRenderer bodySr, shadow, aura;
        private ParticleSystem ambient;
        private CapsuleCollider2D col;
        private Rigidbody2D rb;
        private AudioSource audioSrc;
        private Transform hazardRoot, knockSource;
        private float bodyHeight = 2.2f, bodyWidth = 1.6f, contactRadius = 0.5f;
        private Vector3 baseScale = Vector3.one;

        // animation state
        private float animTime, animFps = 7f, lift, lean, flashTimer, alpha = 1f, auraBoost, stepPhase;
        private Vector2 squashPose, punch, jitter, lastPos, velocity;
        private bool faceLocked, facingRight = true, walking;

        // control
        private Coroutine attack;
        private bool attackRunning, interrupted;
        private string lastAttack;

        private float Tempo => (index == 0 ? .96f : 1f) * (phase == 1 ? 1f : phase == 2 ? 1.14f : 1.26f);
        private Vector2 FeetOffset => new Vector2(0f, -bodyHeight * 0.32f);

        // =====================================================================
        // public API
        // =====================================================================

        public void Begin(int index, Rect walkableBounds, Sprite[] frames, Action onVictory)
        {
            if (begun)
            {
                Debug.LogWarning("HarborBoss.Begin called twice; ignored.", this);
                return;
            }
            begun = true;
            this.index = Mathf.Clamp(index, 0, 1);
            this.onVictory = onVictory;

            arena = walkableBounds;
            if (arena.width < 4f || arena.height < 3f)
            {
                arena = new Rect((Vector2)transform.position - new Vector2(8f, 4.5f), new Vector2(16f, 9f));
            }

            List<Sprite> list = new List<Sprite>();
            if (frames != null) { foreach (Sprite f in frames) { if (f != null) { list.Add(f); } } }
            if (list.Count == 0) { list.Add(BossArt.FallbackBody(this.index)); }
            this.frames = list.ToArray();

            if (this.index == 0)
            {
                title = "Kiln Warden";
                maxHealth = 76;
                themeMain = new Color(1f, 0.45f, 0.12f);
                themeHot = new Color(1f, 0.85f, 0.35f);
                themeDeep = new Color(0.88f, 0.16f, 0.08f);
            }
            else
            {
                title = "Tide Oracle";
                maxHealth = 120;
                themeMain = new Color(0.25f, 0.9f, 1f);
                themeHot = new Color(0.85f, 1f, 1f);
                themeDeep = new Color(0.15f, 0.42f, 1f);
            }
            if (HarborGame.Instance) maxHealth = HarborGame.Instance.Progress.BossHealth(maxHealth);
            health = maxHealth;

            BuildBody();
            transform.position = ClampToInner(transform.position);
            lastPos = transform.position;
            StartCoroutine(Brain(true));
        }

        public void TakeDamage(int damage) => ReceiveHit(damage, HitKind.Normal);

        internal int ReceiveHit(int damage, HitKind kind)
        {
            if (!begun || dead || damage <= 0) { return 0; }
            if (invulnerable || pendingPhase > phase)
            {
                BossArt.Burst(HazardRoot, (Vector2)transform.position + Random.insideUnitCircle * 0.3f, Color.white, Color.gray, 4, 1f, 2f, 0.04f, 0.08f, 0.2f);
                return 0;
            }

            // Burst damage still has to respect the encounter's phase thresholds.
            int floor = HarborProgress.HarborPhaseFloor(maxHealth, phase);
            damage = Mathf.Min(health - floor, Mathf.Min(damage, HarborProgress.BossHitLimit(maxHealth)));
            health -= damage;
            if(health<=0) LastStand.Cancel(this);
            else LastStand.TryBegin(this,health,maxHealth,index,themeHot);
            CombatJuice.HitEnemy(transform.position, damage, kind);
            flashTimer = 0.12f;
            punch += new Vector2(0.1f, -0.08f);
            BossArt.Burst(HazardRoot, (Vector2)transform.position + Random.insideUnitCircle * 0.45f, themeHot, Color.white, 7, 1.5f, 3.5f, 0.05f, 0.12f, 0.3f);
            PlaySfx(BossArt.Synth(index == 0 ? "thud" : "blip"), 0.35f);

            if (health <= 0)
            {
                Die();
                return damage;
            }
            if (health == floor) pendingPhase = phase + 1;
            return damage;
        }

        // =====================================================================
        // shared helpers used by hazards
        // =====================================================================

        internal static bool TryGetPlayerPoint(out Vector2 p)
        {
            global::PlayerHealth ph = global::PlayerHealth.Instance;
            if (ph == null || ph.isDead)
            {
                p = default;
                return false;
            }
            p = (Vector2)ph.transform.position + PlayerCenterOffset;
            return true;
        }

        internal void HurtPlayer(int damage, Vector2 from, bool canParry=true, bool contact=false)
        {
            if (dead || damage <= 0) { return; }
            global::PlayerHealth ph = global::PlayerHealth.Instance;
            if (ph == null || ph.isDead) { return; }
            EnsureRoot();
            knockSource.position = from;
            try
            {
                ph.ResolveHit(damage, knockSource, canParry, contact);
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
            }
        }

        internal void PlaySfx(AudioClip clip, float volume)
        {
            if (clip != null && audioSrc != null) { audioSrc.PlayOneShot(clip, volume); }
        }

        // =====================================================================
        // setup / teardown
        // =====================================================================

        private void BuildBody()
        {
            int layer = LayerMask.NameToLayer("Enemy");
            if (layer < 0) { layer = 0; }

            if (!TryGetComponent(out rb)) { rb = gameObject.AddComponent<Rigidbody2D>(); }
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            rb.useFullKinematicContacts = false;

            Sprite s0 = frames[0];
            float rawH = s0.bounds.size.y;
            float scale = rawH > 0.01f ? Mathf.Clamp(2.2f / rawH, 0.2f, 5f) : 1f;
            bodyHeight = rawH * scale;
            bodyWidth = Mathf.Max(0.8f, s0.bounds.size.x * scale);
            baseScale = new Vector3(scale, scale, 1f);

            col = gameObject.AddComponent<CapsuleCollider2D>();
            col.isTrigger = false;
            col.direction = CapsuleDirection2D.Vertical;
            col.size = new Vector2(bodyWidth * 0.55f, bodyHeight * 0.68f);
            col.offset = new Vector2(0f, -bodyHeight * 0.08f);
            contactRadius = Mathf.Min(bodyWidth * 0.3f, bodyHeight * 0.28f);

            body = new GameObject("Body").transform;
            body.SetParent(transform, false);
            bodySr = body.gameObject.AddComponent<SpriteRenderer>();
            bodySr.sprite = s0;
            bodySr.sortingLayerName = "Default";
            bodySr.sortingOrder = -6;
            BossArt.Apply(bodySr);
            body.localScale = baseScale;

            shadow = BossArt.NewSprite(transform, "Shadow", BossArt.Ellipse, new Color(0f, 0f, 0f, 0.35f), -8);
            shadow.transform.localPosition = new Vector3(0f, -bodyHeight * 0.45f, 0f);
            aura = BossArt.NewSprite(transform, "Aura", BossArt.SoftDisc, A(themeMain, 0.25f), -7);
            aura.transform.localScale = Vector3.one * bodyHeight * 1.2f;

            ambient = index == 0
                ? BossArt.Loop(transform, transform.position, themeHot, themeDeep, 9f, 0.8f, 0.05f, 0.12f, 1.1f, -0.3f, new Vector2(bodyWidth * 0.6f, bodyHeight * 0.5f))
                : BossArt.Loop(transform, transform.position, themeHot, themeMain, 7f, 0.5f, 0.06f, 0.16f, 1.4f, -0.15f, new Vector2(bodyWidth * 0.7f, bodyHeight * 0.4f), true);

            audioSrc = gameObject.AddComponent<AudioSource>();
            audioSrc.playOnAwake = false;
            audioSrc.spatialBlend = 0f;
            audioSrc.volume = 0.8f;

            SetLayerRecursive(transform, layer);
            EnsureRoot();
        }

        private static void SetLayerRecursive(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            for (int i = 0; i < t.childCount; i++) { SetLayerRecursive(t.GetChild(i), layer); }
        }

        private void EnsureRoot()
        {
            if (hazardRoot != null) { return; }
            GameObject go = new GameObject("HarborBoss Hazards");
            try
            {
                if (gameObject.scene.IsValid() && gameObject.scene.isLoaded && gameObject.scene != go.scene)
                {
                    SceneManager.MoveGameObjectToScene(go, gameObject.scene);
                }
            }
            catch (Exception) { /* keep it in the active scene */ }
            hazardRoot = go.transform;
            knockSource = new GameObject("Knock Source").transform;
            knockSource.SetParent(hazardRoot, false);
        }

        private void ClearHazards()
        {
            if (hazardRoot != null) { Destroy(hazardRoot.gameObject); }
            castArt=null;
            hazardRoot = null;
            knockSource = null;
        }

        private void OnDisable()
        {
            LastStand.Cancel(this);
            if (!begun) { return; }
            StopAllCoroutines();
            attackRunning = false;
            ClearHazards();
            if (!dead) { ResetPose(); hint = string.Empty; }
        }

        private void OnEnable()
        {
            if (begun && !dead && body != null) { StartCoroutine(Brain(false)); }
        }

        private void OnDestroy()
        {
            ClearHazards();
        }

        // =====================================================================
        // brain
        // =====================================================================

        private IEnumerator Brain(bool intro)
        {
            if (intro) { yield return Intro(); }
            while (!dead)
            {
                if (!TryGetPlayerPoint(out _))
                {
                    if (!playerLostHandled)
                    {
                        playerLostHandled = true;
                        ClearHazards();
                        ResetPose();
                        hint = string.Empty;
                    }
                    yield return null;
                    continue;
                }
                playerLostHandled = false;

                if (pendingPhase > phase)
                {
                    yield return PhaseShift();
                    continue;
                }

                yield return RunInterruptible(Reposition());
                if (interrupted || dead) { continue; }
                string next = PickAttack();
                lastAttack = next;
                yield return RunInterruptible(AttackRoutine(next));
                if (!interrupted && !dead && pendingPhase <= phase)
                    yield return RunInterruptible(Recovery());
            }
        }

        private IEnumerator Recovery()
        {
            float window = Guard.Recovery(this, phase == 1 ? 1.55f : phase == 2 ? 1.4f : 1.25f);
            bodyHurts = false;
            SetHint(index == 0 ? "Furnace cooling! Strike now." : "Tide receding! Strike now.",window,Cue.Attack);
            yield return new WaitForSeconds(window);
            bodyHurts = true;
        }

        // Runs one routine as its own coroutine so it can be cut short by a phase change or player death.
        private IEnumerator RunInterruptible(IEnumerator routine)
        {
            interrupted = false;
            attackRunning = true;
            attack = StartCoroutine(Drive(routine));
            while (attackRunning)
            {
                if (dead) { yield break; }
                if (!TryGetPlayerPoint(out _) || pendingPhase > phase)
                {
                    if (attack != null) { StopCoroutine(attack); }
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

        // Steps the routine manually so stopping this coroutine always stops the routine too.
        private IEnumerator Drive(IEnumerator routine)
        {
            while (routine.MoveNext()) { yield return routine.Current; }
            attackRunning = false;
        }

        private void ResetPose()
        {
            lift = 0f;
            squashPose = Vector2.zero;
            jitter = Vector2.zero;
            alpha = 1f;
            auraBoost = 0f;
            animFps = 7f;
            faceLocked = false;
            walking = false;
            charging = false;
            bodyHurts = true;
            if (!dead)
            {
                invulnerable = false;
                if (col != null) { col.enabled = true; }
            }
        }

        private string PickAttack()
        {
            List<(string name, float weight)> options = new List<(string, float)>();
            if (index == 0)
            {
                options.Add(("rush", 3f));
                options.Add(("stomp", 3f));
                options.Add(("fissures", 2f));
                options.Add(("mortar", 2f));
            }
            else
            {
                options.Add(("bubbles", 3f));
                options.Add(("tide", 2f));
                options.Add(("riptide", 2f));
                options.Add(("mist", 3f));
                if (phase >= 2) { options.Add(("wisps", 2f)); }
            }
            float total = 0f;
            foreach ((string name, float weight) o in options) { if (o.name != lastAttack) { total += o.weight; } }
            float roll = Random.value * total;
            foreach ((string name, float weight) o in options)
            {
                if (o.name == lastAttack) { continue; }
                roll -= o.weight;
                if (roll <= 0f) { return o.name; }
            }
            return options[0].name;
        }

        private IEnumerator AttackRoutine(string name)
        {
            return name switch
            {
                "rush" => FurnaceRush(),
                "stomp" => QuakeStomp(),
                "fissures" => MagmaFissures(),
                "mortar" => EmberMortar(),
                "bubbles" => BubbleRings(),
                "tide" => TidalSweep(),
                "riptide" => Riptide(),
                "mist" => MistStep(),
                "wisps" => JellyWisps(),
                _ => Reposition()
            };
        }

        private void SetHint(string text, float seconds, Cue action=Cue.None)
        {
            cue=action;
            hint = text ?? string.Empty;
            hintUntil = Time.time + seconds;
        }

        // =====================================================================
        // intro / phases / death
        // =====================================================================

        private IEnumerator Intro()
        {
            invulnerable = true;
            bodyHurts = false;
            if (index == 0)
            {
                SetHint("The Kiln Warden awakens!", 2.2f);
                alpha = 1f;
                lift = 6f;
                float t = 0f;
                while (t < 0.55f)
                {
                    t += Time.deltaTime;
                    float k = Mathf.Clamp01(t / 0.55f);
                    lift = Mathf.Lerp(6f, 0f, k * k);
                    squashPose = new Vector2(-0.08f, 0.14f) * k;
                    yield return null;
                }
                lift = 0f;
                squashPose = Vector2.zero;
                punch += new Vector2(0.35f, -0.3f);
                Shake();
                PlaySfx(BossArt.Load("45_Landing_01"), 1f);
                PlaySfx(BossArt.Synth("boom"), 0.7f);
                BossArt.Burst(HazardRoot, (Vector2)transform.position + FeetOffset, new Color(0.55f, 0.45f, 0.4f), themeMain, 30, 1.5f, 4f, 0.08f, 0.2f, 0.6f, 0.2f, 0.6f);
            }
            else
            {
                SetHint("The Tide Oracle rises from the deep!", 2.2f);
                PlaySfx(BossArt.Synth("splash"), 0.9f);
                float t = 0f;
                while (t < 1.2f)
                {
                    t += Time.deltaTime;
                    float k = Mathf.Clamp01(t / 1.2f);
                    alpha = k;
                    lift = Mathf.Lerp(-0.8f, 0f, Mathf.SmoothStep(0f, 1f, k));
                    if (Random.value < 0.25f)
                    {
                        BossArt.Burst(HazardRoot, (Vector2)transform.position + Random.insideUnitCircle * 0.8f + FeetOffset, themeHot, themeMain, 3, 0.4f, 1.2f, 0.06f, 0.14f, 0.7f, -0.2f, 0.1f, true);
                    }
                    yield return null;
                }
                alpha = 1f;
                lift = 0f;
                BossArt.Burst(HazardRoot, transform.position, themeHot, themeMain, 26, 1f, 3f, 0.07f, 0.18f, 0.8f, -0.1f, 0.6f, true);
            }
            yield return new WaitForSeconds(0.6f);
            invulnerable = false;
            bodyHurts = true;
        }

        private IEnumerator PhaseShift()
        {
            Guard.Close();
            phase = Mathf.Clamp(pendingPhase, 1, 3);
            ClearHazards();
            ResetPose();
            // The Kiln Warden plants both feet until the phase change is over.
            bodyHurts = index != 0;
            invulnerable = true;
            string text = index == 0
                ? (phase == 2 ? "The furnace is heating up. Recover stamina." : "Meltdown! Watch for three rushes.")
                : (phase == 2 ? "The tide is rising..." : "Riptide frenzy! The Oracle is enraged.");
            SetHint(text, 2.4f);
            PlaySfx(BossArt.Load("SkillSfx/thunder"), 0.55f);
            PlaySfx(BossArt.Synth(index == 0 ? "boom" : "splash"), 0.7f);
            Shake();

            float t = 0f, next = 0f;
            while (t < 1.3f)
            {
                t += Time.deltaTime;
                next -= Time.deltaTime;
                jitter = Random.insideUnitCircle * 0.07f;
                squashPose = new Vector2(0.08f, -0.06f) * Mathf.Sin(t * 14f);
                auraBoost = 0.35f + 0.2f * Mathf.Sin(t * 20f);
                if (next <= 0f)
                {
                    next = 0.2f;
                    BossArt.Burst(HazardRoot, (Vector2)transform.position + Random.insideUnitCircle * 0.6f, themeHot, themeDeep, 8, 1f, 3f, 0.06f, 0.15f, 0.5f, index == 0 ? -0.3f : -0.1f, 0.2f, index == 1);
                }
                yield return null;
            }
            jitter = Vector2.zero;
            squashPose = Vector2.zero;
            auraBoost = 0f;
            punch += new Vector2(0.25f, 0.2f);
            BossArt.Burst(HazardRoot, transform.position, themeHot, themeMain, 40, 3f, 6f, 0.08f, 0.2f, 0.6f, 0f, 0.8f, index == 1);
            if (ambient != null)
            {
                ParticleSystem.EmissionModule em = ambient.emission;
                em.rateOverTime = (index == 0 ? 9f : 7f) * (1f + 0.7f * (phase - 1));
            }
            // Mark a fresh target after the transformation. Movement clears the strike
            // and the boss is vulnerable throughout the warning.
            invulnerable = false;
            if (TryGetPlayerPoint(out Vector2 target))
            {
                float warn=phase==2 ? 1.15f : .95f;
                if (index==0)
                {
                    SetHint("Emberfall! Leave the ring.",warn,Cue.Move);
                    TelegraphStrike.Circle(this,target,1.8f,warn,.12f,3,themeHot,falling:true);
                }
                else
                {
                    SetHint("Cross tide! Move diagonally.",warn,Cue.Move);
                    TelegraphStrike.Line(this,new Vector2(arena.xMin,target.y),0,arena.width,1.5f,warn,.12f,3,themeMain);
                    TelegraphStrike.Line(this,new Vector2(target.x,arena.yMin),90,arena.height,1.5f,warn,.12f,3,themeMain);
                }
                yield return new WaitForSeconds(warn+.15f);
            }
            bodyHurts = true;
        }

        private void Die()
        {
            dead = true;
            hint = string.Empty;
            invulnerable = true;
            StopAllCoroutines();
            attackRunning = false;
            ClearHazards();
            lift = 0f;
            alpha = 1f;
            squashPose = Vector2.zero;
            if (col != null) { col.enabled = false; }
            StartCoroutine(DeathRoutine());
        }

        private IEnumerator DeathRoutine()
        {
            faceLocked = true;
            animFps = 16f;
            PlaySfx(BossArt.Load("SkillSfx/thunder"), 0.7f);
            Shake();
            float t = 0f, next = 0f;
            while (t < 2.1f)
            {
                t += Time.deltaTime;
                next -= Time.deltaTime;
                jitter = Random.insideUnitCircle * Mathf.Lerp(0.03f, 0.12f, t / 2.1f);
                flashTimer = Mathf.Repeat(t, 0.22f) < 0.09f ? 0.05f : 0f;
                if (next <= 0f)
                {
                    next = 0.14f;
                    Vector2 at = (Vector2)transform.position + new Vector2(Random.Range(-bodyWidth, bodyWidth) * 0.4f, Random.Range(-bodyHeight, bodyHeight) * 0.35f);
                    BossArt.Burst(HazardRoot, at, themeHot, themeDeep, 10, 1.5f, 4f, 0.06f, 0.16f, 0.5f, index == 0 ? 0.4f : -0.2f, 0.15f, index == 1);
                    PlaySfx(BossArt.Synth(index == 0 ? "sizzle" : "blip"), 0.4f);
                }
                yield return null;
            }

            Shake();
            PlaySfx(BossArt.Load("45_Landing_01"), 1f);
            PlaySfx(BossArt.Synth(index == 0 ? "boom" : "splash"), 0.9f);
            BossArt.Burst(HazardRoot, transform.position, themeHot, themeMain, 60, 2f, 7f, 0.08f, 0.24f, 0.9f, index == 0 ? 0.5f : -0.2f, 0.7f, index == 1);
            BossArt.Burst(HazardRoot, transform.position, Color.white, themeHot, 25, 4f, 9f, 0.05f, 0.1f, 0.4f);
            if (ambient != null)
            {
                ParticleSystem.EmissionModule em = ambient.emission;
                em.enabled = false;
            }

            t = 0f;
            while (t < 0.7f)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / 0.7f);
                alpha = 1f - k;
                squashPose = index == 0 ? new Vector2(0.25f * k, -0.45f * k) : new Vector2(-0.3f * k, 0.35f * k);
                lift = index == 0 ? -0.3f * k : 0.8f * k;
                yield return null;
            }
            alpha = 0f;
            jitter = Vector2.zero;

            Action callback = onVictory;
            onVictory = null;
            try
            {
                callback?.Invoke();
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
            }
            Destroy(gameObject, 1.2f);
        }

        // =====================================================================
        // movement between attacks
        // =====================================================================

        private IEnumerator Reposition()
        {
            float duration = phase == 1 ? .85f : phase == 2 ? .62f : .45f;
            float t = 0f;
            if (index == 0)
            {
                walking = true;
                animFps = 8f;
                float speed = 1.5f + 0.25f * (phase - 1);
                while (t < duration)
                {
                    t += Time.deltaTime;
                    if (TryGetPlayerPoint(out Vector2 p))
                    {
                        Vector2 to = p - (Vector2)transform.position;
                        if (to.magnitude > 2.2f)
                        {
                            transform.position = BossBody.Advance(col, ClampToInner((Vector2)transform.position + to.normalized * speed * Time.deltaTime), out _);
                        }
                    }
                    yield return null;
                }
                walking = false;
            }
            else
            {
                animFps = 6f;
                float speed = 2.4f + 0.3f * (phase - 1);
                Vector2 side = Random.value < 0.5f ? Vector2.left : Vector2.right;
                while (t < duration)
                {
                    t += Time.deltaTime;
                    if (TryGetPlayerPoint(out Vector2 p))
                    {
                        Vector2 away = (Vector2)transform.position - p;
                        if (away.sqrMagnitude < 0.01f) { away = side; }
                        Vector2 orbit = new Vector2(-away.y, away.x).normalized * (side.x > 0f ? 1f : -1f) * 1.5f;
                        Vector2 goal = ClampToInner(p + away.normalized * 4.5f + orbit);
                        transform.position = BossBody.Advance(col, Vector2.MoveTowards(transform.position, goal, speed * Time.deltaTime), out _);
                    }
                    yield return null;
                }
            }
            animFps = 7f;
        }

        // =====================================================================
        // Kiln Warden
        // =====================================================================

        private IEnumerator FurnaceRush()
        {
            int count = phase;
            for (int i = 0; i < count; i++)
            {
                if (!TryGetPlayerPoint(out Vector2 target)) { yield break; }
                SetHint(i == 0 ? "Rush! Leave the marked lane." : "Next rush! Cross out of the new lane.", 1.5f,Cue.Move);
                Vector2 from = transform.position;
                float warn = Mathf.Max(.84f, (i == 0 ? 1.12f : 1.02f) / Tempo);
                WindUp(BossCast.Motif.Furnace,warn);
                float lockAt = warn - .48f;
                faceLocked = false;
                animFps = 12f;
                squashPose = new Vector2(0.1f, -0.12f);
                Vector2 dir = SafeDir(target - from);
                TelegraphStrike lane = TelegraphStrike.Line(this, from, Ang(dir), EdgeDistance(arena, from, dir), 1.4f, warn, 0f, 0, themeMain).Hold();
                PlaySfx(BossArt.Synth("chime"), 0.45f);
                PlaySfx(BossArt.Synth("sizzle"), 0.35f);

                float t = 0f;
                while (t < warn)
                {
                    t += Time.deltaTime;
                    if (t < lockAt && TryGetPlayerPoint(out target))
                    {
                        dir = SafeDir(target - from);
                        if (lane != null) { lane.SetLine(from, Ang(dir), EdgeDistance(arena, from, dir)); }
                    }
                    if (lane != null && t >= lockAt) { lane.Recolor(themeHot); }
                    facingRight = dir.x >= 0f;
                    auraBoost = 0.4f * t / warn;
                    jitter = Random.insideUnitCircle * 0.035f * (t / warn);
                    yield return null;
                }

                jitter = Vector2.zero;
                auraBoost = 0.3f;
                squashPose = new Vector2(-0.08f, 0.1f);
                faceLocked = true;
                facingRight = dir.x >= 0f;
                PlaySfx(BossArt.Synth("whoosh"), 0.9f);

                float distance = EdgeDistance(Inner(), from, dir);
                float speed = 12f + 1.5f * (phase - 1);
                float travelled = 0f, ghost = 0f, trail = 0f;
                charging = true;
                while (travelled < distance)
                {
                    float step = Mathf.Min(speed * Time.deltaTime, distance - travelled);
                    travelled += step;
                    transform.position = BossBody.Advance(col, from + dir * travelled, out bool stopped);
                    if (stopped) distance = travelled;
                    ghost -= Time.deltaTime;
                    if (ghost <= 0f)
                    {
                        ghost = 0.035f;
                        Afterimage.Create(HazardRoot, bodySr, A(themeMain, 0.55f), 0.28f);
                    }
                    if (phase >= 3)
                    {
                        trail += step;
                        if (trail >= 1.1f)
                        {
                            trail = 0f;
                            LingeringPatch.Create(this, (Vector2)transform.position + FeetOffset, 0.5f, 2.4f, 1, themeDeep);
                        }
                    }
                    yield return null;
                }
                charging = false;
                if (lane != null) { lane.Release(); }

                Shake();
                PlaySfx(BossArt.Load("45_Landing_01"), 0.9f);
                punch += new Vector2(0.25f, -0.2f);
                Vector2 impact = (Vector2)transform.position + dir * bodyWidth * 0.4f;
                BossArt.Burst(HazardRoot, impact, themeHot, themeDeep, 22, 2f, 5f, 0.06f, 0.16f, 0.5f, 0.6f, 0.3f);
                if (phase >= 2)
                {
                    for (int k = -2; k <= 2; k++)
                    {
                        BossProjectile.Fire(this, impact, Rotate(-dir, k * 18f) * 3.2f, 0.17f, 1, themeMain, 4f);
                    }
                }
                squashPose = Vector2.zero;
                auraBoost = 0f;
                animFps = 8f;
                yield return new WaitForSeconds(0.5f / Tempo);
            }
            faceLocked = false;
        }

        private IEnumerator QuakeStomp()
        {
            if (!TryGetPlayerPoint(out Vector2 target)) { yield break; }
            SetHint("Stomp! Roll out of the circle.", 1.6f,Cue.Roll);
            squashPose = new Vector2(0.14f, -0.16f);
            animFps = 10f;
            PlaySfx(BossArt.Synth("chime"), 0.45f);
            yield return new WaitForSeconds(0.3f);

            if (TryGetPlayerPoint(out Vector2 newer)) { target = newer; }
            Vector2 bodyLand = ClampToInner(target - FeetOffset);
            Vector2 impact = bodyLand + FeetOffset;
            float radius = phase >= 3 ? 1.9f : 1.7f;
            float warn = Mathf.Max(0.8f, 1.1f / Tempo);
            WindUp(BossCast.Motif.Quake,warn);
            TelegraphStrike.Circle(this, impact, radius, warn, 0.15f, 2, themeMain);

            Vector2 from = transform.position;
            invulnerable = true;
            bodyHurts = false;
            col.enabled = false;
            squashPose = new Vector2(-0.1f, 0.16f);
            PlaySfx(BossArt.Synth("whoosh"), 0.7f);
            float t = 0f;
            while (t < warn)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / warn);
                transform.position = Vector2.Lerp(from, bodyLand, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k / 0.8f)));
                lift = k < 0.75f ? Mathf.Sin(k / 0.75f * Mathf.PI * 0.5f) * 3.2f : 3.2f * (1f - Mathf.Pow((k - 0.75f) / 0.25f, 2f));
                if (k > 0.75f) { squashPose = new Vector2(-0.12f, 0.2f); }
                yield return null;
            }
            transform.position = BossBody.Land(col, bodyLand, from, Inner());
            lift = 0f;
            col.enabled = true;
            invulnerable = false;
            bodyHurts = true;

            Shake();
            PlaySfx(BossArt.Load("45_Landing_01"), 1f);
            PlaySfx(BossArt.Synth("boom"), 0.6f);
            punch += new Vector2(0.32f, -0.3f);
            squashPose = Vector2.zero;
            BossArt.Burst(HazardRoot, impact, new Color(0.55f, 0.45f, 0.4f), themeMain, 30, 2f, 5f, 0.08f, 0.2f, 0.6f, 0.3f, radius * 0.6f);

            if (phase >= 2 && TryGetPlayerPoint(out Vector2 p))
            {
                float toPlayer = Ang(SafeDir(p - impact));
                float gap = toPlayer + Random.Range(-60f, 60f);
                SetHint("Shockwave! Walk through the bright gap.", 1.8f,Cue.Move);
                RingWave.Emit(this, impact, 4.2f, 0.4f, gap, 80f, 1, themeHot);
                if (phase >= 3)
                {
                    yield return new WaitForSeconds(0.75f);
                    RingWave.Emit(this, impact, 4.2f, 0.4f, gap + (Random.value < 0.5f ? -45f : 45f), 80f, 1, themeDeep);
                    PlaySfx(BossArt.Synth("boom"), 0.4f);
                }
            }
            yield return new WaitForSeconds(0.65f / Tempo);
        }

        private IEnumerator MagmaFissures()
        {
            SetHint("Magma Fissures! Stand between the cracks.", 1.8f,Cue.Move);
            int n = phase == 1 ? 5 : phase == 2 ? 6 : 8;
            animFps = 12f;
            squashPose = new Vector2(0.1f, -0.12f);
            PlaySfx(BossArt.Synth("sizzle"), 0.6f);
            Vector2 c = transform.position;
            float baseAng = TryGetPlayerPoint(out Vector2 p) ? Ang(SafeDir(p - c)) : Random.Range(0f, 360f);
            int volleys = phase >= 3 ? 2 : 1;
            for (int v = 0; v < volleys; v++)
            {
                float warn = Mathf.Max(0.8f, (v == 0 ? 1.05f : 0.9f) / Tempo);
                WindUp(BossCast.Motif.Fissures,warn);
                for (int k = 0; k < n; k++)
                {
                    float ang = baseAng + v * 180f / n + k * 360f / n;
                    Vector2 dir = Dir(ang);
                    float len = EdgeDistance(arena, c, dir);
                    bool first = k == 0;
                    TelegraphStrike.Line(this, c, ang, len, 0.75f, warn, 0.35f, 2, themeMain, origin =>
                    {
                        for (float d = 0.8f; d < len; d += 1.3f)
                        {
                            BossArt.Burst(HazardRoot, origin + dir * d, themeHot, themeDeep, 5, 1f, 3f, 0.06f, 0.14f, 0.45f, -0.4f, 0.2f);
                        }
                        if (first)
                        {
                            PlaySfx(BossArt.Synth("boom"), 0.6f);
                            Shake();
                        }
                    });
                }
                if (v > 0) { SetHint("Again! Shift between the new cracks.", 1.2f,Cue.Move); }
                auraBoost = 0.35f;
                yield return new WaitForSeconds(warn + 0.25f);
                auraBoost = 0f;
            }
            squashPose = Vector2.zero;
            animFps = 7f;
            yield return new WaitForSeconds(0.45f / Tempo);
        }

        private IEnumerator EmberMortar()
        {
            SetHint("Ember Mortar! Keep out of the targets.", 1.8f,Cue.Move);
            int n = phase == 1 ? 4 : phase == 2 ? 6 : 8;
            animFps = 14f;
            squashPose = new Vector2(-0.05f, 0.1f);
            Rect safe = Inset(arena, 0.5f, 0.5f);
            float warn = Mathf.Max(0.85f, 1.15f / Tempo);
            for (int i = 0; i < n; i++)
            {
                if (!TryGetPlayerPoint(out Vector2 p)) { yield break; }
                Vector2 target = i == 0 ? p : p + Random.insideUnitCircle * 2.8f;
                target = new Vector2(Mathf.Clamp(target.x, safe.xMin, safe.xMax), Mathf.Clamp(target.y, safe.yMin, safe.yMax));
                BossArt.Burst(HazardRoot, (Vector2)transform.position + new Vector2(0f, bodyHeight * 0.4f), themeHot, themeMain, 6, 2f, 4f, 0.06f, 0.14f, 0.4f, -0.8f, 0.1f);
                PlaySfx(BossArt.Synth("whoosh"), 0.35f);
                punch += new Vector2(-0.05f, 0.08f);
                StartCoroutine(EmberArc(target,warn));
                TelegraphStrike.Circle(this, target, 0.9f, warn, 0.15f, 1, themeMain, pos =>
                {
                    BossArt.Burst(HazardRoot, pos, themeHot, themeDeep, 14, 1.5f, 4f, 0.06f, 0.16f, 0.5f, 0.3f, 0.3f);
                    PlaySfx(BossArt.Load("45_Landing_01"), 0.45f);
                    if (phase >= 2) { LingeringPatch.Create(this, pos, 0.6f, 1.8f, 1, themeDeep); }
                }, true);
                yield return new WaitForSeconds(0.22f / Tempo);
            }
            yield return new WaitForSeconds(warn);
            squashPose = Vector2.zero;
            animFps = 7f;
            yield return new WaitForSeconds(0.4f / Tempo);
        }

        // =====================================================================
        // Tide Oracle
        // =====================================================================

        private IEnumerator BubbleRings()
        {
            WindUp(BossCast.Motif.Bubbles,.6f);
            SetHint("Bubble Rings! Slip between the bubbles.", 2f,Cue.Move);
            animFps = 12f;
            PlaySfx(BossArt.Synth("chime"), 0.45f);
            float t = 0f;
            while (t < 0.6f)
            {
                t += Time.deltaTime;
                auraBoost = t;
                squashPose = new Vector2(-0.06f, 0.08f) * (t / 0.6f);
                if (Random.value < 0.3f)
                {
                    BossArt.Burst(HazardRoot, (Vector2)transform.position + Random.insideUnitCircle.normalized * 1.4f, themeHot, themeMain, 2, 0.1f, 0.3f, 0.05f, 0.1f, 0.4f, 0f, 0.05f, true);
                }
                yield return null;
            }
            squashPose = Vector2.zero;
            auraBoost = 0.2f;

            int rings = phase == 1 ? 5 : phase == 2 ? 6 : 7;
            int perRing = phase == 1 ? 10 : phase == 2 ? 12 : 14;
            float speed = 2.8f + 0.3f * (phase - 1);
            float step = 360f / perRing;
            float offset = Random.Range(0f, 360f);
            for (int r = 0; r < rings; r++)
            {
                Vector2 c = (Vector2)transform.position + new Vector2(0f, 0.2f);
                float ringOffset = offset + (r % 2 == 0 ? 0f : step * 0.5f) + r * 4f;
                Color color = r % 2 == 0 ? themeMain : themeDeep;
                for (int k = 0; k < perRing; k++)
                {
                    BossProjectile.Fire(this, c, Dir(ringOffset + k * step) * speed, 0.17f, 1, color, 7f);
                }
                if (phase >= 3 && r % 2 == 1)
                {
                    for (int k = 0; k < perRing / 2; k++)
                    {
                        BossProjectile.Fire(this, c, Dir(ringOffset + step * 0.25f + k * step * 2f) * speed * 0.6f, 0.15f, 1, themeHot, 7f);
                    }
                }
                punch += new Vector2(0.08f, -0.08f);
                PlaySfx(BossArt.Synth("blip"), 0.35f);
                yield return new WaitForSeconds(0.45f / Tempo);
            }
            auraBoost = 0f;
            animFps = 7f;
            yield return new WaitForSeconds(0.5f / Tempo);
        }

        private IEnumerator TidalSweep()
        {
            SetHint("Tidal Wave! Get into the bright lane.", 2.2f,Cue.Move);
            animFps = 10f;
            squashPose = new Vector2(-0.08f, 0.12f);
            auraBoost = 0.3f;
            PlaySfx(BossArt.Synth("splash"), 0.5f);
            int waves = phase >= 3 ? 2 : 1;
            bool alongX = Random.value < 0.5f;
            bool positive = Random.value < 0.5f;
            for (int w = 0; w < waves; w++)
            {
                if (!TryGetPlayerPoint(out Vector2 p)) { yield break; }
                float across = alongX ? p.y : p.x;
                float lo = alongX ? arena.yMin : arena.xMin, hi = alongX ? arena.yMax : arena.xMax;
                float gapSize = alongX ? 2.4f : 2.6f;
                float gap = Mathf.Clamp(across + Random.Range(-3.5f, 3.5f), lo + gapSize * 0.5f, hi - gapSize * 0.5f);
                float warn = Mathf.Max(1.1f, 1.5f / Tempo);
                WindUp(BossCast.Motif.Wave,warn,alongX?Vector2.right:Vector2.up);
                SweepWave wave = SweepWave.Launch(this, alongX, positive, gap, gapSize, 1f, 5f + 0.6f * (phase - 1), warn, 2, themeDeep);
                if (w > 0) { SetHint("A second wave! Find the new lane.", 1.6f,Cue.Move); }
                while (wave != null && !wave.Finished) { yield return null; }
                alongX = !alongX;
                positive = Random.value < 0.5f;
            }
            squashPose = Vector2.zero;
            auraBoost = 0f;
            animFps = 7f;
            yield return new WaitForSeconds(0.4f / Tempo);
        }

        private IEnumerator Riptide()
        {
            SetHint("Riptide! Stand on the calm squares.", 2f,Cue.Move);
            animFps = 10f;
            auraBoost = 0.3f;
            PlaySfx(BossArt.Synth("chime"), 0.45f);
            int cols = Mathf.Max(2, Mathf.RoundToInt(arena.width / 2f));
            int rows = Mathf.Max(2, Mathf.RoundToInt(arena.height / 2.25f));
            float cw = arena.width / cols, ch = arena.height / rows;
            int waves = phase >= 3 ? 3 : 2;
            int parity = Random.Range(0, 2);
            for (int w = 0; w < waves; w++)
            {
                float warn = Mathf.Max(w == 0 ? 0.95f : 0.85f, (w == 0 ? 1.25f : 1.05f) / Tempo);
                WindUp(BossCast.Motif.Riptide,warn);
                bool sound = true;
                for (int cx = 0; cx < cols; cx++)
                {
                    for (int cy = 0; cy < rows; cy++)
                    {
                        if ((cx + cy) % 2 != parity) { continue; }
                        Vector2 origin = new Vector2(arena.xMin + cx * cw + 0.06f, arena.yMin + (cy + 0.5f) * ch);
                        Vector2 centre = origin + new Vector2(cw * 0.5f - 0.06f, 0f);
                        bool playIt = sound;
                        sound = false;
                        TelegraphStrike.Line(this, origin, 0f, cw - 0.12f, ch - 0.12f, warn, 0.35f, 1, themeMain, _ =>
                        {
                            BossArt.Burst(HazardRoot, centre, themeHot, themeMain, 9, 1f, 3f, 0.06f, 0.15f, 0.55f, 0.6f, 0.4f, true);
                            if (playIt) { PlaySfx(BossArt.Synth("splash"), 0.7f); }
                        });
                    }
                }
                if (w > 0) { SetHint("Switch squares!", 1f,Cue.Move); }
                squashPose = new Vector2(0.06f, -0.08f);
                yield return new WaitForSeconds(warn + 0.15f);
                squashPose = Vector2.zero;
                parity ^= 1;
            }
            auraBoost = 0f;
            animFps = 7f;
            yield return new WaitForSeconds(0.6f / Tempo);
        }

        private IEnumerator MistStep()
        {
            SetHint("Mist Step! Watch where she reappears.", 1.8f);
            PlaySfx(BossArt.Synth("splash"), 0.6f);
            invulnerable = true;
            bodyHurts = false;
            col.enabled = false;
            Afterimage.Create(HazardRoot, bodySr, A(themeHot, 0.6f), 0.45f);
            BossArt.Burst(HazardRoot, transform.position, themeHot, themeMain, 18, 0.8f, 2.5f, 0.06f, 0.16f, 0.7f, -0.2f, 0.5f, true);
            float t = 0f;
            while (t < 0.35f)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / 0.35f);
                alpha = 1f - k;
                squashPose = new Vector2(0.2f, -0.3f) * k;
                yield return null;
            }
            alpha = 0f;

            Vector2 dest = PickFarPoint();
            WindUp(BossCast.Motif.Mist,.55f);
            TelegraphStrike.Circle(this, dest + FeetOffset, 1f, 0.55f, 0f, 0, themeHot);
            transform.position = dest;
            yield return new WaitForSeconds(0.55f);

            t = 0f;
            PlaySfx(BossArt.Synth("splash"), 0.5f);
            BossArt.Burst(HazardRoot, dest, themeHot, themeMain, 18, 0.8f, 2.5f, 0.06f, 0.16f, 0.7f, -0.2f, 0.5f, true);
            while (t < 0.3f)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / 0.3f);
                alpha = k;
                squashPose = new Vector2(-0.15f, 0.2f) * (1f - k);
                yield return null;
            }
            alpha = 1f;
            squashPose = Vector2.zero;
            transform.position = BossBody.Land(col, dest, arena.center, Inner());
            col.enabled = true;
            invulnerable = false;
            bodyHurts = true;

            int volleys = phase >= 2 ? 2 : 1;
            int count = phase == 1 ? 5 : phase == 2 ? 7 : 9;
            float spread = 56f + 8f * (phase - 1);
            float speed = 4.6f + 0.3f * (phase - 1);
            for (int v = 0; v < volleys; v++)
            {
                if (!TryGetPlayerPoint(out Vector2 p)) { yield break; }
                Vector2 c = (Vector2)transform.position + new Vector2(0f, 0.2f);
                float aim = Ang(SafeDir(p - c));
                TelegraphStrike.Line(this, c, aim, 2.6f, 0.14f, 0.45f, 0f, 0, themeHot);
                animFps = 12f;
                auraBoost = 0.4f;
                PlaySfx(BossArt.Synth("chime"), 0.35f);
                yield return new WaitForSeconds(0.45f);
                float half = spread * 0.5f;
                float stagger = v % 2 == 1 ? spread / (count - 1) * 0.5f : 0f;
                for (int i = 0; i < count; i++)
                {
                    float a = aim - half + spread * i / (count - 1) + stagger;
                    BossProjectile.Fire(this, c, Dir(a) * speed, 0.16f, 1, themeMain, 6f);
                }
                PlaySfx(BossArt.Synth("blip"), 0.5f);
                PlaySfx(BossArt.Synth("whoosh"), 0.3f);
                punch += new Vector2(0.12f, -0.1f);
                auraBoost = 0f;
                yield return new WaitForSeconds(0.55f / Tempo);
            }
            animFps = 7f;
        }

        private IEnumerator JellyWisps()
        {
            WindUp(BossCast.Motif.Wisps,.5f);
            SetHint("Jelly Wisps! Keep moving until they burst.", 2f,Cue.Move);
            int n = phase >= 3 ? 3 : 2;
            animFps = 11f;
            auraBoost = 0.3f;
            squashPose = new Vector2(-0.05f, 0.1f);
            PlaySfx(BossArt.Synth("chime"), 0.4f);
            yield return new WaitForSeconds(0.5f);
            float baseAng = Random.Range(0f, 360f);
            for (int i = 0; i < n; i++)
            {
                float a = baseAng + i * 360f / n;
                Vector2 pos = (Vector2)transform.position + Dir(a) * 1f;
                BossProjectile.Fire(this, pos, Dir(a) * 2.3f, 0.26f, 1, themeHot, 5.5f, 85f);
                BossArt.Burst(HazardRoot, pos, themeHot, themeMain, 8, 0.5f, 1.5f, 0.06f, 0.14f, 0.5f, -0.1f, 0.2f, true);
                PlaySfx(BossArt.Synth("blip"), 0.4f);
                yield return new WaitForSeconds(0.3f);
            }
            squashPose = Vector2.zero;
            auraBoost = 0f;
            animFps = 7f;
            yield return new WaitForSeconds(1.4f / Tempo);
        }

        // =====================================================================
        // per-frame visuals and contact damage
        // =====================================================================

        private void LateUpdate()
        {
            if (!begun || body == null) { return; }
            float dt = Time.deltaTime;
            // A pause requested in Update does not zero this frame's deltaTime.
            if (Time.timeScale == 0f || dt <= 0f) { return; }

            if (hint.Length > 0 && Time.time >= hintUntil) { hint = string.Empty; }

            Vector2 pos = transform.position;
            velocity = (pos - lastPos) / dt;
            lastPos = pos;

            // frame animation (independent sprites, looped)
            animTime += dt * animFps;
            if (frames.Length > 1) { bodySr.sprite = frames[(int)animTime % frames.Length]; }

            if (!faceLocked && !dead && TryGetPlayerPoint(out Vector2 player))
            {
                float dx = player.x - pos.x;
                if (Mathf.Abs(dx) > 0.25f) { facingRight = dx > 0f; }
            }
            bodySr.flipX = framesFaceRight ? !facingRight : facingRight;

            // procedural life so even a single frame feels animated
            float now = Time.time;
            float breathe = Mathf.Sin(now * (index == 0 ? 2.2f : 1.6f));
            Vector2 idle = index == 0 ? new Vector2(0.02f * breathe, -0.025f * breathe) : new Vector2(-0.035f * breathe, 0.045f * breathe);
            punch = Vector2.Lerp(punch, Vector2.zero, 1f - Mathf.Exp(-10f * dt));
            Vector2 sq = squashPose + idle + punch;
            body.localScale = new Vector3(baseScale.x * (1f + sq.x), baseScale.y * (1f + sq.y), 1f);

            float bob = 0f;
            if (index == 0 && walking)
            {
                float before = stepPhase;
                stepPhase += dt * 6f;
                bob = Mathf.Abs(Mathf.Sin(stepPhase)) * 0.09f;
                if (Mathf.Floor(before / Mathf.PI) != Mathf.Floor(stepPhase / Mathf.PI))
                {
                    PlaySfx(BossArt.Synth("thud"), 0.3f);
                    BossArt.Burst(HazardRoot, pos + FeetOffset + new Vector2(Random.Range(-0.3f, 0.3f), -0.1f), new Color(0.5f, 0.42f, 0.38f), themeMain, 4, 0.4f, 1.2f, 0.05f, 0.12f, 0.4f, 0.1f, 0.15f);
                }
            }
            float hover = index == 1 ? 0.35f + 0.18f * Mathf.Sin(now * 2.1f) : 0f;
            body.localPosition = new Vector3(jitter.x, hover + lift + bob + jitter.y, 0f);

            float targetLean = Mathf.Clamp(-velocity.x * 1.6f, -14f, 14f) + (index == 1 ? Mathf.Sin(now * 1.3f) * 4f : 0f);
            lean = Mathf.Lerp(lean, targetLean, 1f - Mathf.Exp(-8f * dt));
            body.localRotation = Quaternion.Euler(0f, 0f, lean);

            Color tint = phase >= 3 && !dead ? (index == 0 ? new Color(1f, 0.82f, 0.74f) : new Color(0.8f, 0.95f, 1f)) : Color.white;
            if (flashTimer > 0f)
            {
                flashTimer -= dt;
                tint = Color.Lerp(tint, new Color(1f, 0.4f, 0.4f), 0.75f);
            }
            tint.a = alpha;
            bodySr.color = tint;

            float height = Mathf.Max(0f, lift) + hover * 0.4f;
            float shadowK = Mathf.Clamp01(1f - height / 4.5f);
            shadow.transform.localScale = new Vector3(bodyWidth * 0.75f * shadowK, 0.38f * shadowK, 1f);
            shadow.color = new Color(0f, 0f, 0f, 0.35f * shadowK * Mathf.Max(alpha, 0.3f));
            float auraA = 0.22f + 0.06f * Mathf.Sin(now * 3f) + 0.06f * (phase - 1) + auraBoost;
            aura.color = A(themeMain, Mathf.Clamp01(auraA) * alpha);
            aura.transform.localPosition = body.localPosition;
            castArt?.Tick(dt);

            if (!dead && bodyHurts && alpha > 0.5f && lift < 0.4f && TryGetPlayerPoint(out Vector2 pp))
            {
                Vector2 centre = pos + col.offset;
                float reach = contactRadius + BossHazard.PlayerRadius + (charging ? 0.45f : 0f);
                new HarborParty.Strike().Disc(centre, reach, charging ? 2 : 1);
                if (Vector2.Distance(pp, centre) <= reach)
                {
                    HurtPlayer(charging ? 2 : 1, centre, contact:!charging);
                }
            }
        }

        // =====================================================================
        // math helpers
        // =====================================================================

        private static Color A(Color c, float a) { c.a = a; return c; }
        private static Vector2 Dir(float deg) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));
        private static float Ang(Vector2 v) => Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
        private static Vector2 SafeDir(Vector2 v) => v.sqrMagnitude > 1e-4f ? v.normalized : Vector2.right;
        private static Vector2 Rotate(Vector2 v, float deg) => Dir(Ang(v) + deg) * v.magnitude;

        private static Rect Inset(Rect r, float x, float y)
        {
            x = Mathf.Min(x, r.width * 0.45f);
            y = Mathf.Min(y, r.height * 0.45f);
            return new Rect(r.xMin + x, r.yMin + y, r.width - 2f * x, r.height - 2f * y);
        }

        private Rect Inner() => Inset(arena, bodyWidth * 0.45f + 0.2f, bodyHeight * 0.45f);

        private Vector2 ClampToInner(Vector2 p)
        {
            Rect r = Inner();
            return new Vector2(Mathf.Clamp(p.x, r.xMin, r.xMax), Mathf.Clamp(p.y, r.yMin, r.yMax));
        }

        private static float EdgeDistance(Rect r, Vector2 o, Vector2 d)
        {
            float t = float.MaxValue;
            if (d.x > 1e-4f) { t = Mathf.Min(t, (r.xMax - o.x) / d.x); }
            else if (d.x < -1e-4f) { t = Mathf.Min(t, (r.xMin - o.x) / d.x); }
            if (d.y > 1e-4f) { t = Mathf.Min(t, (r.yMax - o.y) / d.y); }
            else if (d.y < -1e-4f) { t = Mathf.Min(t, (r.yMin - o.y) / d.y); }
            return t == float.MaxValue ? 0f : Mathf.Max(0f, t);
        }

        private Vector2 PickFarPoint()
        {
            Rect r = Inner();
            Vector2 best = transform.position;
            float bestScore = float.MinValue;
            bool havePlayer = TryGetPlayerPoint(out Vector2 p);
            for (int i = 0; i < 14; i++)
            {
                Vector2 c = new Vector2(Random.Range(r.xMin, r.xMax), Random.Range(r.yMin, r.yMax));
                float fromPlayer = havePlayer ? Vector2.Distance(c, p) : 5f;
                float fromSelf = Vector2.Distance(c, transform.position);
                // prefer 4-7 units from the player and a real jump from the old spot
                float score = -Mathf.Abs(fromPlayer - 5.5f) + Mathf.Min(fromSelf, 4f) * 0.5f;
                if (fromPlayer < 3f) { score -= 10f; }
                if (score > bestScore) { bestScore = score; best = c; }
            }
            return best;
        }

        private static void Shake()
        {
            global::ScreenShakeManager s = global::ScreenShakeManager.Instance;
            if (s == null) { return; }
            try { s.ShakeScreen(); } catch (Exception) { /* no impulse source in this scene */ }
        }
    }
}
