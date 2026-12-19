using System.Collections;
using System.Reflection;
using UnityEngine;

namespace Cinderport
{
    // Polishes a legacy field enemy (Blue Slime, Ghost, ...) without replacing its body:
    // a ground shadow, a crisp health bar, scene-tier toughness and glow, and one readable,
    // telegraphed special move that respects roll, guard, perfect parry and counter.
    public sealed partial class InlandEnemy : MonoBehaviour, IEnemyHooks
    {
        const float AggroRange = 6f;
        const float BarRange = 5.5f;
        const float HopRange = 4.5f;
        const float HopWindup = 0.72f;
        const float OrbCharge = 0.65f;

        EnemyHealth health;
        SpriteRenderer body;
        Rigidbody2D rb;
        EnemyAI ai;
        EnemyPathfinding path;
        Shooter shooter;
        Knockback knockback;
        Collider2D col;
        internal OpeningSlime Opening { get; private set; }

        string scene;
        int tier, maxHealth, lastHealth;
        bool ranged, begun, dead, busy, steering, tinted, passive;
        bool showNearbyBar;
        float ready, barShownUntil, blink, bodyRadius, barHeight, footDepth;
        Color hue, barHue;

        GameObject holder;
        Transform hazards, knock;
        SpriteRenderer shadow, glow, barBack, barFill, barEdge;
        AudioSource voice;
        Coroutine special;

        static readonly FieldInfo AttackRangeField =
            typeof(EnemyAI).GetField("attackRange", BindingFlags.Instance | BindingFlags.NonPublic);

        internal void Begin(string sceneName, OpeningSlime opening = null)
        {
            if (begun) return;
            begun = true;
            scene = sceneName ?? string.Empty;
            health = GetComponent<EnemyHealth>();
            body = GetComponent<SpriteRenderer>();
            if (body == null) body = GetComponentInChildren<SpriteRenderer>();
            rb = GetComponent<Rigidbody2D>();
            ai = GetComponent<EnemyAI>();
            path = GetComponent<EnemyPathfinding>();
            shooter = GetComponent<Shooter>();
            knockback = GetComponent<Knockback>();
            col = GetComponent<Collider2D>();
            Opening = opening;
            if (Opening) Opening.Bind(body, rb, path);

            tier = InlandCombat.Tier(scene);
            ranged = name.Contains("Ghost") || shooter != null;
            // A legacy boss body met outside its own hall keeps its authored brain: polish only.
            passive = GetComponent<CrystalKnightAI>() != null || GetComponent<SlimeKingAI>() != null ||
                      GetComponent<SpiderBossAI>() != null || GetComponent<BigGhostAi>() != null ||
                      GetComponent<GrapeBossAI>() != null || GetComponent<BossShrink>() != null;
            hue = InlandCombat.SceneHue(scene);
            barHue = tier == 0 ? new Color(1f, 0.36f, 0.3f) : Color.Lerp(hue, new Color(1f, 0.35f, 0.3f), 0.35f);

            if (health && !passive)
            {
                int hp = scene switch {
                    HarborPlaces.Beginning => 3,
                    HarborPlaces.Eastwatch => 4,
                    HarborPlaces.WaystoneHall => 6,
                    HarborPlaces.BellRuins => 8,
                    HarborPlaces.SunkenGrove => 9,
                    HarborPlaces.BriarHollow => 7, // large packs
                    HarborPlaces.LanternBridge => 9,
                    HarborPlaces.OldCrossing => 10,
                    HarborPlaces.ChapelYard => 11,
                    HarborPlaces.ClockHouse => 10,
                    HarborPlaces.IvyMaze => 12,
                    HarborPlaces.ThornMaze => 14,
                    _ => tier == 2 ? 8 : health.StartingHealth
                };
                health.RaiseFieldHealth(hp);
            }
            maxHealth = health != null ? Mathf.Max(1, health.StartingHealth) : 1;
            lastHealth = health != null ? health.CurrentHealth : maxHealth;

            // The legacy Shooter fires untelegraphed sprays; ranged enemies use the charged orb instead.
            if (!passive && ranged && ai != null && shooter != null && AttackRangeField != null)
            {
                try { AttackRangeField.SetValue(ai, 0f); } catch (System.Exception) { /* keep legacy */ }
            }

            BindMotion();
            MeasureBody();
            BuildDecor();
            if (body != null && tier > 0) body.color = RestColor;
            ready = Random.Range(1.2f, 2.6f);
        }

        void MeasureBody()
        {
            Vector2 pos = transform.position;
            if (body != null && body.sprite != null)
            {
                Bounds b = body.bounds;
                barHeight = Mathf.Clamp(b.max.y - pos.y + 0.22f, 0.5f, 3f);
                footDepth = Mathf.Clamp(pos.y - b.min.y - 0.06f, 0f, 2f);
                bodyRadius = Mathf.Clamp(Mathf.Max(b.extents.x, b.extents.y) * 0.75f, 0.25f, 1.5f);
            }
            else
            {
                barHeight = 0.9f;
                footDepth = 0.4f;
                bodyRadius = 0.45f;
            }
        }

        void BuildDecor()
        {
            holder = new GameObject("Inland Enemy · " + name);
            holder.transform.SetParent(InlandCombat.FxRoot, false);
            holder.transform.position = transform.position;
            Transform h = holder.transform;

            shadow = BossArt.NewSprite(h, "Shadow", BossArt.Ellipse, new Color(0.04f, 0.02f, 0.1f, 0.4f), -18);
            shadow.transform.localScale = new Vector3(bodyRadius * 2.4f, bodyRadius * 0.7f, 1f);
            if (tier > 0)
            {
                glow = BossArt.NewSprite(h, "Glow", BossArt.SoftDisc, InlandCombat.A(hue, 0.22f), -17);
                glow.transform.localScale = Vector3.one * bodyRadius * 3.4f;
            }

            // The old maps draw actors at -1..1 and the tree canopy at 5.
            // Keep all three parts of the bar under branches that hide its owner.
            const int order = 2;
            barBack = BossArt.NewSprite(h, "Health", BossArt.Square, new Color(0.07f, 0.05f, 0.12f, 0.92f), order);
            barBack.transform.localScale = new Vector3(1.05f, 0.14f, 1f);
            barFill = BossArt.NewSprite(barBack.transform, "Remaining", BossArt.Square, barHue, order + 1);
            barEdge = BossArt.NewSprite(barBack.transform, "Shine", BossArt.Square, new Color(1f, 1f, 1f, 0.28f), order + 2);
            barEdge.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            if (body != null) barBack.sortingLayerID = barFill.sortingLayerID = barEdge.sortingLayerID = body.sortingLayerID;
            SetBar(false);

            hazards = new GameObject("Hazards").transform;
            hazards.SetParent(InlandCombat.FxRoot, false);
            knock = new GameObject("Knock Source").transform;
            // Keep the actual attacker discoverable when its hop or orb is parried.
            knock.SetParent(transform, false);

            voice = holder.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0f;
        }

        void SetBar(bool show)
        {
            if (barBack == null) return;
            barBack.gameObject.SetActive(show);
            if (!show) return;
            float amount = Mathf.Clamp01(lastHealth / (float)Mathf.Max(1, maxHealth));
            barFill.transform.localScale = new Vector3(0.94f * amount, 0.6f, 1f);
            barFill.transform.localPosition = new Vector3((amount - 1f) * 0.47f, 0f, 0f);
            barFill.color = amount > 0.5f ? barHue : Color.Lerp(new Color(1f, 0.25f, 0.2f), barHue, amount * 2f);
            barEdge.transform.localScale = new Vector3(0.94f * amount, 0.18f, 1f);
            barEdge.transform.localPosition = new Vector3((amount - 1f) * 0.47f, 0.22f, 0f);
        }

        void Play(string kind, float volume, float pitch = 1f)
        {
            if (voice == null) return;
            voice.pitch = pitch;
            voice.PlayOneShot(BossArt.Synth(kind), volume);
        }

        // =====================================================================
        // update
        // =====================================================================

        void Update()
        {
            if (!begun || dead) return;
            if (health != null)
            {
                if (health.Defeated) { Cleanup(); return; }
                lastHealth = health.CurrentHealth;
            }
            if (blink > 0f) blink -= Time.deltaTime;
            if (!InlandCombat.CanAct)
            {
                if (!InlandCombat.PlayerAlive)
                {
                    showNearbyBar = false;
                    if (special != null) CancelSpecial();
                }
                ReleaseSteering();
                return;
            }
            if (!InlandCombat.TryGetPlayerPoint(out Vector2 p)) return;

            Vector2 at = transform.position;
            float dist = Vector2.Distance(at, p);
            bool aggro = dist <= AggroRange && InlandCombat.LineOfSight(at, p, transform);
            if (Opening)
            {
                showNearbyBar = Opening.Approach(p, aggro && !EnemyStatus.StunnedOn(this));
                return;
            }
            // Use the same sight check for the bar, including during a special move.
            showNearbyBar = aggro && dist <= BarRange;
            if (passive || busy || EnemyStatus.StunnedOn(this)) return;
            if (!aggro)
            {
                ReleaseSteering();
                ready = Mathf.Max(ready, 0.8f);
                return;
            }
            Steer(p, dist);
            ready -= Time.deltaTime;
            if (ready > 0f) return;
            if (ranged)
            {
                special = StartCoroutine(SpectralOrb());
            }
            else if (dist <= HopRange)
            {
                special = StartCoroutine(ImpactHop());
            }
        }

        // While aggroed the enemy closes in (melee) or keeps a comfortable range (ranged).
        void Steer(Vector2 p, float dist)
        {
            if (path == null || !path.enabled && !steering) return;
            if (knockback != null && knockback.GettingKnockedBack) return;
            if (ai != null && ai.enabled) { ai.enabled = false; }
            steering = true;
            if (!path.enabled) path.enabled = true;
            Vector2 at = transform.position;
            Vector2 to = (p - at).normalized;
            if (ranged)
            {
                Vector2 side = new Vector2(-to.y, to.x) * (Mathf.Sin(Time.time * 0.8f + GetInstanceID()) > 0f ? 1f : -1f);
                if (dist < 3.2f) path.MoveTo((-to + side * 0.4f).normalized);
                else if (dist > 4.8f) path.MoveTo((to + side * 0.3f).normalized);
                else path.MoveTo(side);
            }
            else
            {
                if (dist > 1.7f) path.MoveTo(to);
                else if (dist < 1.05f && dist > 0.01f) path.MoveTo(-to);
                else path.StopMoving();
            }
        }

        void ReleaseSteering()
        {
            if (!steering) return;
            steering = false;
            if (path != null) path.StopMoving();
            if (ai != null && !busy) ai.enabled = true;
        }

        void Freeze(bool on)
        {
            if (on)
            {
                if (path != null) { path.StopMoving(); path.enabled = false; }
                if (ai != null) ai.enabled = false;
                if (rb != null && rb.bodyType == RigidbodyType2D.Dynamic) rb.velocity = Vector2.zero;
            }
            else
            {
                if (path != null) path.enabled = true;
                if (ai != null && !steering) ai.enabled = true;
            }
        }

        // =====================================================================
        // special moves
        // =====================================================================

        IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                if (!HarborGame.Blocked) t += Time.deltaTime;
                yield return null;
            }
        }

        // Melee: a telegraphed impact circle, then a hop onto it.
        Vector3? hopScale;
        IEnumerator ImpactHop()
        {
            busy = true;
            Freeze(true);
            Color c = tier > 0 ? hue : new Color(0.45f, 0.75f, 1f);
            float radius = 0.95f + 0.1f * tier;
            Vector2 origin = transform.position;
            InlandCombat.TryGetPlayerPoint(out Vector2 target);
            target = origin + Vector2.ClampMagnitude(target - origin, 3.6f);
            target = InlandCombat.Sweep(origin, target, Mathf.Min(bodyRadius, 0.4f), transform);
            InlandStrike strike = InlandStrike.Circle(hazards, knock, target, radius, HopWindup, SpecialPower, c, at =>
            {
                BossArt.Burst(hazards, at, c, Color.white, 14, 1.6f, 4f, 0.06f, 0.13f, 0.36f, 0f, radius * 0.4f);
                Play("thud", 0.42f, 0.9f);
            });
            Play("blip", 0.28f, 0.85f);

            // Track the player during the first part of the windup, then lock.
            float t = 0f;
            Vector3 baseScale = body != null ? body.transform.localScale : Vector3.one;
            hopScale = baseScale;
            while (t < HopWindup - 0.26f)
            {
                if (!HarborGame.Blocked)
                {
                    t += Time.deltaTime;
                    if (t < 0.3f && strike != null && InlandCombat.TryGetPlayerPoint(out Vector2 p))
                    {
                        Vector2 want = origin + Vector2.ClampMagnitude(p - origin, 3.6f);
                        target = InlandCombat.Sweep(origin, want, Mathf.Min(bodyRadius, 0.4f), transform);
                        strike.Move(target);
                    }
                    Brace(t / (HopWindup - .26f),target);
                    if (body != null && body.transform != transform)
                        body.transform.localScale = new Vector3(baseScale.x * 1.1f, baseScale.y * 0.88f, baseScale.z);
                }
                yield return null;
            }
            if (body != null && body.transform != transform) body.transform.localScale = baseScale;
            hopScale = null;

            // The circle strikes at the marked point. Land short of the centre so
            // a successful guard does not leave the enemy covering the hero.
            Vector2 from = transform.position;
            Vector2 approach = target - from;
            Vector2 landing = target - Vector2.ClampMagnitude(approach, .88f);
            landing = InlandCombat.Sweep(from, landing, Mathf.Min(bodyRadius, .4f), transform);
            float hop = 0f;
            while (hop < 0.26f)
            {
                if (!HarborGame.Blocked)
                {
                    hop += Time.deltaTime;
                    float k = Mathf.Clamp01(hop / 0.26f);
                    HopFrame(k);
                    Vector2 ground = Vector2.Lerp(from, landing, k);
                    Place(ground);
                }
                yield return null;
            }
            Place(landing);
            InlandCombat.Shake();
            yield return Wait(0.4f);
            ReleaseMotion();
            Freeze(false);
            busy = false;
            special = null;
            ready = Random.Range(2.9f, 3.5f) - 0.45f * tier;
        }

        void Place(Vector2 p)
        {
            if (rb != null)
            {
                rb.velocity = Vector2.zero;
                rb.position = p;
            }
            transform.position = new Vector3(p.x, p.y, transform.position.z);
        }

        // Charged specials escalate along the route. Keep crowded Briar Hollow at two.
        int SpecialPower => scene == HarborPlaces.LanternWood || scene == HarborPlaces.BriarHollow ? 1 :
            scene == HarborPlaces.ThornMaze || scene == HarborPlaces.ChapelYard ? 3 : 2;

        // Ranged: a spectral orb charges, then fires one aimed glowing bolt.
        IEnumerator SpectralOrb()
        {
            busy = true;
            Freeze(true);
            Color c = tier > 0 ? hue : new Color(0.7f, 0.6f, 1f);
            Vector2 muzzle = (Vector2)transform.position + Vector2.up * (barHeight * 0.35f);
            SpriteRenderer orb = BossArt.NewSprite(hazards, "Charging Orb", BossArt.SoftDisc, InlandCombat.A(c, 0f), BossArt.FxOrder);
            SpriteRenderer core = BossArt.NewSprite(orb.transform, "Core", BossArt.Disc, Color.Lerp(c, Color.white, 0.6f), BossArt.FxOrder + 1);
            SpriteRenderer dial = BossArt.NewSprite(hazards, "Charge Ring", BossArt.Ring, InlandCombat.A(c, 0f), BossArt.FxOrder);
            orb.transform.position = dial.transform.position = muzzle;
            InlandStrike aim = null;
            if (InlandCombat.TryGetPlayerPoint(out Vector2 p0))
            {
                Vector2 d = p0 - muzzle;
                aim = InlandStrike.Line(hazards, knock, muzzle, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg,
                    Mathf.Min(d.magnitude + 1.5f, 7f), 0.22f, OrbCharge, 0, c).Hold();
            }
            Play("blip", 0.26f, 1.3f);
            float t = 0f;
            while (t < OrbCharge)
            {
                if (!HarborGame.Blocked)
                {
                    t += Time.deltaTime;
                    float k = Mathf.Clamp01(t / OrbCharge);
                    muzzle = (Vector2)transform.position + Vector2.up * (barHeight * 0.35f);
                    orb.transform.position = dial.transform.position = muzzle;
                    orb.transform.localScale = Vector3.one * Mathf.Lerp(0.2f, 0.9f, k);
                    orb.color = InlandCombat.A(c, 0.6f * k);
                    core.transform.localScale = Vector3.one * 0.35f;
                    dial.transform.localScale = Vector3.one * Mathf.Lerp(1.8f, 0.4f, k);
                    dial.color = InlandCombat.A(k > 0.85f ? Color.white : c, 0.3f + 0.6f * k);
                    if (aim != null && InlandCombat.TryGetPlayerPoint(out Vector2 p))
                    {
                        Brace(k,p);
                        Vector2 d = p - muzzle;
                        aim.SetLine(muzzle, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, Mathf.Min(d.magnitude + 1.5f, 7f));
                    }
                }
                yield return null;
            }
            if (orb != null) Destroy(orb.gameObject);
            if (dial != null) Destroy(dial.gameObject);
            if (aim != null) Destroy(aim.gameObject);
            if (InlandCombat.TryGetPlayerPoint(out Vector2 target))
            {
                Vector2 dir = (target - muzzle).normalized;
                if (dir.sqrMagnitude < 0.01f) dir = Vector2.right;
                float speed = 5.2f + 0.4f * tier;
                if(family==FieldBody.Ghost) pose=3;
                InlandBolt.Fire(hazards, knock, transform, muzzle, dir * speed, 0.16f, SpecialPower, c, 3.2f);
                BossArt.Burst(hazards, muzzle, c, Color.white, 8, 0.8f, 2.4f, 0.04f, 0.09f, 0.25f);
                Play("whoosh", 0.3f, 1.4f);
            }
            yield return Wait(0.3f);
            ReleaseMotion();
            Freeze(false);
            busy = false;
            special = null;
            ready = Random.Range(2.6f, 3.2f) - 0.38f * tier;
        }

        internal void Interrupt()
        {
            if (dead || !begun || passive) return;
            if (Opening) Opening.Cancel();
            CancelSpecial();
            if (path) path.StopMoving();
        }

        void CancelSpecial()
        {
            if (hopScale.HasValue && body && body.transform != transform) body.transform.localScale = hopScale.Value;
            hopScale = null;
            ReleaseMotion();
            if (special != null) StopCoroutine(special);
            special = null;
            InlandCombat.ClearChildren(hazards);
            if (busy)
            {
                busy = false;
                Freeze(false);
            }
            ready = 1.5f;
        }

        // =====================================================================
        // visuals
        // =====================================================================

        void LateUpdate()
        {
            if (!begun || dead || holder == null) return;
            Vector2 pos = transform.position;
            holder.transform.position = pos;
            shadow.transform.localPosition = new Vector3(0f, -footDepth, 0f);
            if (glow != null)
            {
                glow.transform.localPosition = new Vector3(0f, -footDepth * 0.3f, 0f);
                glow.color = InlandCombat.A(hue, 0.16f + 0.08f * Mathf.Sin(Time.time * 3f + GetInstanceID()));
            }
            barBack.transform.localPosition = new Vector3(0f, barHeight, 0f);
            bool show = showNearbyBar || Time.time < barShownUntil;
            if (show) SetBar(true);
            else if (barBack.gameObject.activeSelf) SetBar(false);
            if (body != null)
            {
                DrawMotion();
                if (blink > 0f && HarborSettings.Flashes)
                {
                    body.color = Color.Lerp(Color.white, hue, 0.6f);
                    tinted = true;
                }
                else if (tinted || tier > 0)
                {
                    body.color = RestColor;
                    tinted = false;
                }
            }
        }

        Color RestColor => tier > 0 ? Color.Lerp(Color.white, hue, tier == 1 ? 0.12f : 0.18f) : Color.white;

        // =====================================================================
        // IEnemyHooks
        // =====================================================================

        public void OnDamaged(int amount)
        {
            if (!begun || dead) return;
            if (health != null) lastHealth = health.CurrentHealth;
            if (Opening)
            {
                Opening.Cancel();
                if (lastHealth <= 0) HarborGame.Instance.Progress.openingSlimeCleared = true;
            }
            barShownUntil = Time.time + 3f;
            blink = 0.09f;
            SetBar(true);
            Vector2 at = (Vector2)transform.position + Vector2.up * (barHeight * 0.3f);
            Color c = tier > 0 ? hue : new Color(1f, 0.85f, 0.6f);
            BossArt.Burst(InlandCombat.FxRoot, at, c, Color.white, 6 + Mathf.Min(amount, 6), 1f, 3f, 0.04f, 0.09f, 0.3f, 0f, 0.15f);
            Play(lastHealth > 0 ? "thud" : "blip", 0.34f, Random.Range(0.95f, 1.15f));
        }

        public void OnKilled()
        {
            if (dead) return;
            Vector2 at = transform.position;
            Color c = tier > 0 ? hue : new Color(1f, 0.75f, 0.45f);
            BossArt.Burst(InlandCombat.FxRoot, at, c, Color.white, 18 + 6 * tier, 1.4f, 4.2f, 0.05f, 0.13f, 0.5f, 0f, 0.3f);
            BossArt.Burst(InlandCombat.FxRoot, at, new Color(1f, 0.86f, 0.3f), new Color(1f, 0.98f, 0.7f), 6, 0.6f, 1.8f,
                0.05f, 0.09f, 0.6f, -0.25f, 0.15f, true);
            int gold = tier == 0 ? 1 : tier == 1 ? Random.Range(1, 3) : 2;
            if (EconomyManager.Instance) EconomyManager.Instance.AddGold(gold);
            InlandCombat.Play("chime", 0.22f, 1.35f);
            if (Opening) HarborGame.Instance.Save();
            Cleanup();
        }

        void Cleanup()
        {
            if (dead) return;
            dead = true;
            ReleaseMotion();
            if (special != null) StopCoroutine(special);
            special = null;
            StopAllCoroutines();
            if (hazards != null) Destroy(hazards.gameObject);
            if (holder != null) Destroy(holder);
            hazards = null;
            holder = null;
        }

        void OnDisable()
        {
            if (!begun) return;
            if (Opening) Opening.Cancel();
            ReleaseMotion();
            if (special != null) StopCoroutine(special);
            special = null;
            if (busy)
            {
                busy = false;
                if (path != null) path.enabled = true;
            }
            InlandCombat.ClearChildren(hazards);
            if (holder != null) holder.SetActive(false);
        }

        void OnEnable()
        {
            if (begun && !dead && holder != null) holder.SetActive(true);
        }

        void OnDestroy()
        {
            if (knock) Destroy(knock.gameObject);
            if (hazards != null) Destroy(hazards.gameObject);
            if (holder != null) Destroy(holder);
        }
    }
}
