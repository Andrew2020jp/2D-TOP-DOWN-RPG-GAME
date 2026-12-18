using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Cinderport
{
    // Resolve the health owner, not the collider. An enemy with separate body
    // and hurt boxes must still take a single hit from each pass of a blade.
    internal static class ArmoryStrike
    {
        internal static Component Target(Collider2D col)
        {
            if (!col || !col.enabled) return null;
            var world = HarborWorld.Current;
            if (world && world.Yard && world.Yard.postShape == col) return world.Yard;
            var spirit = col.GetComponentInParent<WayfarerEnemy>();
            if (spirit) return spirit.IsFootprint(col) ? null : spirit;
            var boss = col.GetComponentInParent<HarborBoss>();
            if (boss) return boss;
            var health = col.GetComponentInParent<EnemyHealth>();
            if (health) return health;
            return col.GetComponentInParent<SlimeKingAI>();
        }

        internal static int Apply(Component target, int damage, HitKind kind, float thrust, bool ranged = false)
        {
            if (!target || damage <= 0) return 0;
            var guard = BossGuard.For(target);
            bool finisher = guard != null && guard.Open && InlandCombat.CanAct;
            int dealt = finisher ? guard.Finish(target, damage, thrust, ranged) : Resolve(target, damage, kind, thrust, null, ranged);
            if (dealt > 0)
            {
                if (!finisher) guard?.Connect(kind);
                HarborParty.Assist(target);
            }
            return dealt;
        }

        // Ally hits must never overwrite the hero's selected opponent.
        internal static int Resolve(Component target, int damage, HitKind kind, float thrust)
            => Resolve(target, damage, kind, thrust, null);

        internal static int Resolve(Component target, int damage, HitKind kind, float thrust, Vector2? impactOrigin, bool ranged = false)
        {
            if (!target) return 0;
            switch (target)
            {
                case WayfarerEnemy spirit: return spirit.ReceiveHit(damage, kind, ranged);
                case HarborBoss boss: return boss.ReceiveHit(damage, kind);
                case EnemyHealth health: return health.ReceiveHitFrom(damage, kind, thrust, impactOrigin);
                case SlimeKingAI king:
                    int before = king.currentHealth;
                    king.TakeDamage(damage);
                    return before - king.currentHealth;
                case SalvageChest chest: chest.Open(true); break;
                case Destructible scenery: scenery.Break(); break;
            }
            return 0;
        }

        internal static Component Scenery(Collider2D c)
        {
            if (c.TryGetComponent(out SalvageChest chest)) return chest;
            return c.GetComponent<Destructible>();
        }

        internal static bool Visible(Vector2 from, Collider2D col, Component target)
        {
            return InlandCombat.LineOfSight(from, col.ClosestPoint(from), target.transform);
        }
    }

    public abstract class ArmoryWeaponBase : MonoBehaviour, IWeapon
    {
        [SerializeField] protected WeaponInfo weaponInfo;
        [SerializeField] int weaponId;
        protected static readonly Collider2D[] Nearby = new Collider2D[64];
        readonly HashSet<Component> touched = new HashSet<Component>();
        AudioSource sound;
        float posedUntil;

        internal void Configure(WeaponInfo info, int id)
        {
            weaponInfo = info;
            weaponId = id;
        }

        public WeaponInfo GetWeaponInfo() => weaponInfo;
        protected Vector2 Center => (Vector2)PlayerController.Instance.transform.position + InlandCombat.PlayerCenterOffset;
        protected Vector2 Aim => ActiveWeapon.Instance && ActiveWeapon.Instance.Striking
            ? ActiveWeapon.Instance.Direction : AimInput.GetAimDirection(Center);
        protected static float Angle(Vector2 d) => Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        protected static Vector2 Turn(Vector2 d, float angle) => Quaternion.Euler(0, 0, angle) * d;

        void Awake()
        {
            sound = gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
        }

        protected virtual void OnDisable()
        {
            StopAllCoroutines();
            posedUntil = 0;
        }

        void Update()
        {
            if (HarborGame.Blocked || Time.time < posedUntil || !PlayerController.Instance) return;
            Pose(Aim);
        }

        // The classic staff and bow rotate the parent. Use a world-space grip
        // so changing slots never applies that old angle a second time.
        protected void Pose(Vector2 dir, float offset = 0, float turn = 0, float duration = 0)
        {
            float side = dir.x < 0 ? -1 : 1;
            bool book = weaponId == HarborArmory.FrostGrimoire;
            bool small = book || weaponId == HarborArmory.TideBoomerang || weaponId == HarborArmory.TwinDaggers;
            Vector2 grip = Center + new Vector2(.23f * side, -.055f);
            Vector2 point = grip + Turn(dir, turn) * ((small ? .14f : .30f) + offset);
            float angle = book ? -side * 8 : Angle(dir) - 45f + turn;
            transform.SetPositionAndRotation(point, Quaternion.Euler(0, 0, angle));
            posedUntil = Time.time + duration;
        }

        protected void Sound(string kind, float volume, float pitch)
        {
            sound.pitch = pitch * Random.Range(.97f, 1.03f);
            sound.PlayOneShot(BossArt.Synth(kind), volume);
        }

        // One damage event per target per sweep. Breaking a pot or hitting a
        // shielded boss does not advance the dagger chain.
        private protected bool Strike(Vector2 at, float radius, Vector2 line, HitKind kind, float thrust, int damage)
        {
            int count = Physics2D.OverlapCircleNonAlloc(at, radius, Nearby);
            Vector2 origin = Center;
            bool connected = false;
            touched.Clear();
            for (int i = 0; i < count; i++)
            {
                Collider2D col = Nearby[i];
                if (!col || !col.enabled) continue;
                Component target = ArmoryStrike.Target(col);
                if (!target) target = ArmoryStrike.Scenery(col);
                if (!target || touched.Contains(target)) continue;
                if (kind == HitKind.Thrust)
                {
                    Vector2 axis = origin + line * Mathf.Clamp(Vector2.Dot((Vector2)col.bounds.center - origin, line), 0, radius);
                    if ((col.ClosestPoint(axis) - axis).sqrMagnitude > .32f * .32f) continue;
                }
                else if (kind != HitKind.Slam && Vector2.Dot(((Vector2)col.bounds.center - origin).normalized, line) < .15f)
                    continue;
                if (!ArmoryStrike.Visible(origin, col, target)) continue;
                touched.Add(target);
                if (ArmoryStrike.Apply(target, damage, kind, thrust) > 0) connected = true;
            }
            touched.Clear();
            return connected;
        }

        public abstract void Attack();
    }

    public sealed class Oathblade : ArmoryWeaponBase
    {
        internal const float CloseReach = 2.1f;
        internal const float TwinRecovery = 1.02f;
        float followUntil;
        SpriteRenderer charge, core;

        protected override void OnDisable()
        {
            base.OnDisable();
            followUntil = 0;
            if (HeroDefense.Instance) HeroDefense.Instance.BreakMoonChain();
            Glow(0);
        }

        public override void Attack()
        {
            StopAllCoroutines();
            Glow(0);
            if (ActiveWeapon.Instance.HeavyStrike)
            {
                followUntil = 0;
                StartCoroutine(TwinMoons(Aim));
                return;
            }
            bool descending = Time.time < followUntil;
            followUntil = descending ? 0 : Time.time + Mathf.Max(.9f, weaponInfo.Cooldown + .34f);
            StartCoroutine(Cut(Aim, descending, false));
        }

        // Light builds from the crossguard to the tip in the icon's local
        // diagonal. It follows the grip through both cuts and can be interrupted.
        void Glow(float t)
        {
            if (t <= 0)
            {
                if (charge) charge.enabled = core.enabled = false;
                return;
            }
            if (!charge)
            {
                charge = BossArt.NewSprite(transform, "Moonlit point", BossArt.SoftDisc, Color.white, 5);
                core = BossArt.NewSprite(transform, "Silver edge", BossArt.Square, Color.white, 6);
                core.transform.localRotation = Quaternion.Euler(0,0,45);
            }
            charge.enabled = core.enabled = true;
            float k = HarborSettings.Flashes ? 1 : .48f;
            Vector2 start = new Vector2(-.21f,-.21f);
            Vector2 tip = Vector2.Lerp(start,new Vector2(.7f,.7f),t);
            charge.transform.localPosition = tip;
            charge.transform.localScale = Vector3.one * (1.42f*t);
            charge.color = new Color(.34f,.78f,1,.78f*k);
            core.transform.localPosition = (start+tip)*.5f;
            core.transform.localScale = new Vector3((tip-start).magnitude,.15f,1);
            core.color = new Color(.72f,.96f,1,k);
        }

        bool Interrupted => !InlandCombat.CanAct || (HeroDefense.Instance && HeroDefense.Instance.HoldsAttacks);

        IEnumerator TwinMoons(Vector2 dir)
        {
            Sound("moon breath", .48f, 1.18f);
            for (int i=0; i<2; i++)
            {
                bool down = i==1;
                float windup = down ? .14f : .34f;
                float tilt = (down ? 1 : -1) * (dir.x<0 ? -1 : 1);
                for (float t=0; t<windup; t+=Time.deltaTime)
                {
                    if (Time.timeScale==0) { yield return null; continue; }
                    if (Interrupted) { Glow(0); yield break; }
                    float f = t/windup;
                    Pose(dir,.13f,tilt*Mathf.SmoothStep(down?58:20,68,f),.07f);
                    Glow(Mathf.SmoothStep(0,1,f));
                    yield return null;
                }
                yield return Cut(dir,down,true);
                if (Interrupted) { Glow(0); yield break; }
            }
        }

        IEnumerator Cut(Vector2 dir, bool down, bool heavy)
        {
            float sign = (down ? 1 : -1) * (dir.x<0 ? -1 : 1);
            float duration = heavy ? .21f : .24f;
            bool released = false;
            for (float t=0; t<duration || !released; t+=Time.deltaTime)
            {
                if (Time.timeScale==0) { yield return null; continue; }
                if (Interrupted) { Glow(0); yield break; }
                float f = t/duration;
                Pose(dir,.13f,sign*Mathf.SmoothStep(68,-58,f),.075f);
                if (!released && f>=.43f)
                {
                    released = true;
                    Glow(0);
                    Sound("whoosh", heavy ? .49f : .34f, down ? 1.04f : 1.3f);
                    if (heavy)
                        ArmoryProjectile.MoonWave(Center,dir,weaponInfo.Reach,weaponInfo.Damage,down);
                    else
                        Strike(Center,CloseReach,dir,HitKind.Normal,down?6:3,weaponInfo.Damage);
                    InlandFade.Create(InlandCombat.FxRoot, ArmoryArt.Cut, Center + dir*.6f,
                        Vector3.one*1.2f, Vector3.one*2.4f, new Color(.74f,.93f,1), .94f, .15f, 10,
                        rotation:Quaternion.Euler(0,0,Angle(dir)-sign*25));
                }
                yield return null;
            }
        }
    }

    public sealed class HarborSpear : ArmoryWeaponBase
    {
        public override void Attack()
        {
            Vector2 dir = Aim;
            Sound("whoosh", .46f, 1.22f);
            float reach = weaponInfo.Reach;
            Strike(Center, reach, dir, HitKind.Thrust, 10f, weaponInfo.StrikeDamage);
            float tip = InlandCombat.WallDistance(Center, dir, reach, transform.root);
            Pose(dir, .55f, 0, .14f);
            var rotation = Quaternion.Euler(0, 0, Angle(dir));
            InlandFade.Create(InlandCombat.FxRoot, ArmoryArt.SpearTip, Center + dir * Mathf.Max(.2f, tip - 1.1f),
                Vector3.one, new Vector3(1.22f, .7f, 1f), Color.white, 1f, .19f, 11, rotation: rotation);
            InlandFade.Create(InlandCombat.FxRoot, BossArt.Square, Center + dir * tip * .5f,
                new Vector3(tip,.09f,1), new Vector3(tip,.018f,1), new Color(.61f,.95f,1f), .87f, .2f, 10, rotation:rotation);
        }
    }

    public sealed class FlintlockScattergun : ArmoryWeaponBase
    {
        public override void Attack()
        {
            Vector2 dir = Aim;
            Sound("boom", .43f, 1.48f);
            Pose(dir, -.12f, dir.x < 0 ? -12 : 12, .11f);
            BossArt.Burst(InlandCombat.FxRoot, Center + dir * .75f, new Color(1,.76f,.32f), new Color(.7f,.72f,.76f),
                10, 2.2f, 5.5f, .05f, .12f, .24f, 0, .08f, true, 12);
            for (int i = -2; i <= 2; i++)
                ArmoryProjectile.Launch(HitKind.Spark, Center, Turn(dir, i * (weaponInfo.Rank >= 5 ? 6f : 8.5f)), weaponInfo);
        }
    }

    public sealed class TwinDaggers : ArmoryWeaponBase
    {
        int chain;
        int side = 1;

        public override void Attack()
        {
            Vector2 dir = Aim;
            bool ready = chain == 2;
            bool hit = Strike(Center, weaponInfo.weaponRange, dir, ready ? HitKind.Critical : HitKind.Normal,
                ready ? 8f : 2.5f, weaponInfo.StrikeDamage * (ready ? 2 : 1));
            if (hit) chain = (chain + 1) % 3;
            bool critical = ready && hit;
            if (critical && Stamina.Instance) Stamina.Instance.RefreshStamina(weaponInfo.Rank >= 5 ? 8 : 4);
            side = -side;
            Sound(critical ? "chime" : "whoosh", critical ? .54f : .34f, critical ? 1.35f : 1.75f);
            Pose(dir, .31f, 38f * side, .095f);
            var color = critical ? new Color(1f,.81f,.24f) : new Color(.84f,.98f,1f);
            float size = critical ? 2.2f : 1.9f;
            InlandFade.Create(InlandCombat.FxRoot, ArmoryArt.Cut, Center + dir * .48f,
                Vector3.one * size * .72f, Vector3.one * size, color, .98f, critical ? .18f : .135f, 11,
                rotation:Quaternion.Euler(0, 0, Angle(dir) + 20f * side));
        }
    }

    public sealed class KilnHammer : ArmoryWeaponBase
    {
        public override void Attack() => StartCoroutine(Slam(Aim));

        IEnumerator Slam(Vector2 dir)
        {
            Sound("whoosh", .35f, .75f);
            Pose(dir, .14f, dir.x < 0 ? -86 : 86, .15f);
            yield return new WaitForSeconds(.13f);
            if (!InlandCombat.CanAct || (HeroDefense.Instance && HeroDefense.Instance.HoldsAttacks)) yield break;
            Vector2 impact = InlandCombat.Sweep(Center, Center + dir * 1.08f, .1f, transform.root);
            float radius = weaponInfo.Reach;
            Pose(dir, .34f, 0, .2f);
            Sound("boom", .57f, .79f);
            InlandCombat.Shake();
            Strike(impact, radius, dir, HitKind.Slam, 12f, weaponInfo.StrikeDamage);
            BossArt.Burst(InlandCombat.FxRoot, impact, new Color(1,.52f,.15f), new Color(1,.92f,.45f),
                18, 2, 5.8f, .07f, .16f, .4f, 0, .25f, true, 12);
            InlandFade.Create(InlandCombat.FxRoot, BossArt.Ring, impact, Vector3.one * .55f,
                Vector3.one * radius * 2, new Color(1,.62f,.2f), .94f, .32f, 9);
        }
    }

    public sealed class TideBoomerang : ArmoryWeaponBase
    {
        public override void Attack()
        {
            Vector2 dir = Aim;
            Sound("splash", .42f, 1.5f);
            Pose(dir, .26f, 0, .16f);
            ArmoryProjectile.Launch(HitKind.Tide, Center, dir, weaponInfo);
        }
    }

    public sealed class FrostGrimoire : ArmoryWeaponBase
    {
        public override void Attack()
        {
            Vector2 dir = Aim;
            Sound("chime", .42f, 1.53f);
            Pose(dir, .19f, 0, .14f);
            BossArt.Burst(InlandCombat.FxRoot, Center + dir * .5f, new Color(.48f,.92f,1), Color.white,
                8, 1, 2.8f, .05f, .1f, .28f, 0, .15f, true, 12);
            for (int side = -1; side <= 1; side += 2)
                ArmoryProjectile.Launch(HitKind.Frost, Center, Turn(dir, side * 13f), weaponInfo);
        }
    }

    // Sweep the complete step, including point-blank shots. No trigger order
    // dependency at low frame rates or when the blade turns inside an enemy.
    internal sealed class ArmoryProjectile : MonoBehaviour
    {
        static readonly RaycastHit2D[] hits = new RaycastHit2D[48];
        static readonly Collider2D[] candidates = new Collider2D[48];
        HashSet<Component> struck;
        Transform caster;
        Vector2 dir;
        HitKind kind;
        float rangeLeft, radius, speed, age, acquireAt, trailAt;
        int damage;
        bool returning, awakened, moon, fullMoon, counterWave;
        int counterSerial;
        Collider2D focus;

        static ArmoryProjectile Create(Sprite sprite, Vector2 origin, Vector2 direction, float scale, bool flip = false)
        {
            var sr = BossArt.NewSprite(InlandCombat.FxRoot, sprite.name, sprite, Color.white, 11);
            sr.transform.SetPositionAndRotation(origin, Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg));
            sr.transform.localScale = new Vector3(scale, flip ? -scale : scale, 1);
            var p = sr.gameObject.AddComponent<ArmoryProjectile>();
            p.caster = PlayerController.Instance.transform;
            p.dir = direction;
            return p;
        }

        // Every release tracks its own contacts, independent of the melee hit,
        // the other half of a heavy attack and any later weapon swap.
        internal static void MoonWave(Vector2 origin, Vector2 dir, float reach, int damage, bool descending,
            float width = 1.38f, bool fullMoon = false, bool counter = false)
        {
            if (fullMoon)
            {
                width *= 1.8f;
                reach *= 1.4f;
                damage += (damage+1)/2;
            }
            float scale = width / (2 * KnightWave.HalfSpan);
            var p = Create(MoonlightArt.Wave, origin, dir, scale, (dir.x < 0) != descending);
            p.fullMoon = fullMoon;
            p.counterWave = counter;
            if (counter && HeroDefense.Instance) p.counterSerial = HeroDefense.Instance.Counters;
            if (fullMoon)
            {
                p.name = "Full Moon";
                var glow = BossArt.NewSprite(p.transform,"Full moon halo",BossArt.SoftDisc,
                    new Color(.24f,.63f,1,HarborSettings.Flashes?.64f:.32f),9);
                glow.transform.localScale = new Vector3(1.9f,3.6f,1);
                glow.transform.localPosition = Vector3.left*.38f;
            }
            p.kind = HitKind.Normal;
            p.damage = damage;
            p.moon = true;
            p.rangeLeft = reach;
            p.speed = 12f;
            p.radius = width * .42f;
            p.struck = new HashSet<Component>();
        }

        internal static void Launch(HitKind kind, Vector2 origin, Vector2 direction, WeaponInfo info)
        {
            bool blade = kind == HitKind.Tide, ice = kind == HitKind.Frost;
            Sprite sprite = blade ? ArmoryArt.BoomerangBlade : ice ? ArmoryArt.FrostShard : ArmoryArt.Pellet;
            var p = Create(sprite, origin, direction, blade ? .77f : ice ? .95f : .7f);
            p.kind = kind;
            p.damage = info.StrikeDamage;
            p.awakened = info.Rank >= 5;
            p.rangeLeft = info.weaponRange;
            p.speed = blade ? 16.5f : ice ? (p.awakened ? 15.625f : 12.5f) : 19f;
            p.radius = blade ? .34f : ice ? .17f : .095f;
            if (blade) p.struck = new HashSet<Component>();
        }

        void Seek(Vector2 from)
        {
            if (age >= acquireAt)
            {
                acquireAt = age + .12f;
                int count = Physics2D.OverlapCircleNonAlloc(from, 6.5f, candidates);
                float best = float.MaxValue;
                focus = null;
                for (int i = 0; i < count; i++)
                {
                    var c = candidates[i];
                    Component target = ArmoryStrike.Target(c);
                    if (!target || (target is EnemyHealth h && (h.Defeated || h.CurrentHealth <= 0))) continue;
                    Vector2 to = (Vector2)c.bounds.center - from;
                    float alignment = Vector2.Dot(dir, to.normalized);
                    float cost = to.sqrMagnitude * (2 - alignment);
                    if (alignment < -.1f || cost >= best || !ArmoryStrike.Visible(from, c, target)) continue;
                    best = cost;
                    focus = c;
                }
            }
            if (!focus || !focus.enabled) return;
            Vector2 aim = (Vector2)focus.bounds.center - from;
            dir = TurnTowards(dir, aim, 390 * Time.fixedDeltaTime);
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        }

        static Vector2 TurnTowards(Vector2 current, Vector2 goal, float step)
        {
            float degrees = Mathf.Clamp(Vector2.SignedAngle(current, goal), -step, step);
            return Quaternion.Euler(0, 0, degrees) * current;
        }

        void FixedUpdate()
        {
            if (!caster || !InlandCombat.PlayerAlive) { Destroy(gameObject); return; }
            if (HarborGame.Blocked) return;
            age += Time.fixedDeltaTime;
            if (age > 2.4f) { Destroy(gameObject); return; }
            Vector2 from = transform.position;
            bool blade = kind == HitKind.Tide;
            if (kind == HitKind.Frost) Seek(from);
            if (moon && age >= trailAt)
            {
                trailAt = age + (fullMoon ? .025f : .04f);
                InlandFade.Create(InlandCombat.FxRoot, MoonlightArt.Wave, from, transform.localScale,
                    transform.localScale * .68f, fullMoon ? new Color(.76f,.96f,1) : new Color(.46f,.76f,1),
                    HarborSettings.Flashes ? .36f : .16f, fullMoon ? .19f : .11f, 10, rotation:transform.rotation);
            }
            float step = speed * Time.fixedDeltaTime;
            if (returning)
            {
                Vector2 home = (Vector2)caster.position + InlandCombat.PlayerCenterOffset - from;
                rangeLeft = home.magnitude;
                dir = home.normalized;
            }
            if (blade)
            {
                transform.Rotate(0, 0, -760 * Time.fixedDeltaTime);
                if (age >= trailAt)
                {
                    trailAt = age + .067f;
                    InlandFade.Create(InlandCombat.FxRoot, ArmoryArt.BoomerangBlade, from, Vector3.one * .68f,
                        Vector3.one * .34f, new Color(.45f,.97f,1f), .48f, .15f, 10, rotation:transform.rotation);
                }
            }
            step = Mathf.Min(step, rangeLeft);
            int count = Physics2D.CircleCastNonAlloc(from, radius, dir, hits, step);
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                var c = hit.collider;
                if (!c || !c.enabled) continue;
                Component target = ArmoryStrike.Target(c);
                if (!target) target = ArmoryStrike.Scenery(c);
                if (target)
                {
                    if (struck != null && !struck.Add(target)) continue;
                    if (ArmoryStrike.Apply(target, damage, kind, blade ? 0 : 2f, ranged:true) > 0 && counterWave)
                    {
                        HarborGame.RewardFirstCounter();
                        HarborParty.CounterLanded(target, counterSerial);
                    }
                    if (blade || moon) continue;
                    Destroy(gameObject);
                    return;
                }
                if (!InlandCombat.IsWall(c, caster, airborne:true)) continue;
                // Ignore a grazing overlap as a blade travels away from a wall.
                if (hit.distance <= .001f && Vector2.Dot(from - c.ClosestPoint(from), dir) > 0) continue;
                if (!blade || returning)
                {
                    Destroy(gameObject);
                    return;
                }
                step = rangeLeft = Mathf.Max(0, hit.distance - .018f);
                break;
            }
            transform.position = from + dir * step;
            rangeLeft -= step;
            if (rangeLeft > .001f) return;
            if (blade && !returning)
            {
                returning = true;
                speed = awakened ? 31.5f : 21f;
                struck.Clear();
            }
            else
            {
                if (returning && Stamina.Instance) Stamina.Instance.RefreshStamina(8);
                Destroy(gameObject);
            }
        }
    }
}
