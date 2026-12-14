using System.Collections.Generic;
using UnityEngine;

namespace Cinderport
{
    // Combat helpers and Starlight Bolt projectile for Kael, Luna, and Aria.
    // Reuses ArmoryStrike so companion hits respect boss damage caps, shields,
    // knockback, XP rewards, and combat juice without harming chests or NPCs.
    internal static class HarborCompanionCombat
    {
        static readonly Collider2D[] ScanHits = new Collider2D[64];
        static readonly HashSet<Component> Seen = new HashSet<Component>();

        internal static bool IsValidHostile(Component target)
        {
            if (!target || !target.gameObject.activeInHierarchy) return false;
            switch (target)
            {
                case WayfarerEnemy spirit:
                    return spirit.isActiveAndEnabled;
                case HarborBoss boss:
                    return boss.isActiveAndEnabled && !boss.IsDefeated;
                case EnemyHealth health:
                    return health.isActiveAndEnabled && !health.Defeated &&
                           health.CurrentHealth > 0 && health.StartingHealth != int.MinValue;
                case SlimeKingAI king:
                    return king.isActiveAndEnabled && king.currentHealth > 0;
                default:
                    return false;
            }
        }

        internal static bool FindTarget(Vector2 from, Vector2 heroFeet, float maxFromSelf, float maxFromHero,
            bool requireLos, out Component bestTarget, out Vector2 bestPoint)
        {
            bestTarget = null;
            bestPoint = Vector2.zero;
            float bestDistSq = float.MaxValue;
            int n = Physics2D.OverlapCircleNonAlloc(heroFeet, maxFromHero, ScanHits);
            Seen.Clear();
            for (int i = 0; i < n; i++)
            {
                var col = ScanHits[i];
                if (!col || !col.enabled) continue;
                var target = ArmoryStrike.Target(col);
                if (!target || !Seen.Add(target) || !IsValidHostile(target)) continue;
                Vector2 pt = col.bounds.center;
                float dHeroSq = (pt - heroFeet).sqrMagnitude;
                if (dHeroSq > maxFromHero * maxFromHero) continue;
                float dSelfSq = (pt - from).sqrMagnitude;
                if (dSelfSq > maxFromSelf * maxFromSelf) continue;
                if (requireLos && !ArmoryStrike.Visible(from, col, target)) continue;
                if (dSelfSq < bestDistSq)
                {
                    bestDistSq = dSelfSq;
                    bestTarget = target;
                    bestPoint = pt;
                }
            }
            Seen.Clear();
            return bestTarget != null;
        }

        internal static void ExecutePulse(Vector2 at, bool frost, int rank)
        {
            const float radius = 2.2f;
            var color = frost ? new Color(.5f, .84f, 1f) : new Color(1f, .63f, .21f);
            InlandCombat.Play(frost ? "chime" : "thud", .32f);
            InlandFade.Create(InlandCombat.FxRoot, BossArt.Ring, at, Vector3.one * .35f,
                Vector3.one * radius * 2, color, .9f, .3f, 11);
            BossArt.Burst(InlandCombat.FxRoot, at, color, Color.white, 12, 1, radius * 2, .04f, .13f, .4f, order:12);
            int count = Physics2D.OverlapCircleNonAlloc(at, radius, ScanHits);
            Seen.Clear();
            for (int i = 0; i < count; i++)
            {
                var col = ScanHits[i];
                if (!col || !col.enabled) continue;
                var target = ArmoryStrike.Target(col);
                if (IsValidHostile(target) && ArmoryStrike.Visible(at, col, target) && Seen.Add(target))
                    ArmoryStrike.Apply(target, rank, frost ? HitKind.Frost : HitKind.Slam, 3);
            }
            Seen.Clear();
        }

        internal static int ExecuteKaelBash(Vector2 origin, Vector2 dir, int companionLevel, AudioSource sfx, int rank)
        {
            if (dir.sqrMagnitude < .001f) dir = Vector2.right;
            dir.Normalize();
            int dmg = HarborCompanions.AttackDamage(HarborCompanions.Kael, companionLevel) + rank - 1;
            Vector2 hitCenter = origin + dir * .72f + Vector2.up * .25f;
            int n = Physics2D.OverlapCircleNonAlloc(hitCenter, 1.25f, ScanHits);
            int totalDealt = 0;
            Seen.Clear();
            for (int i = 0; i < n; i++)
            {
                var col = ScanHits[i];
                if (!col || !col.enabled) continue;
                var target = ArmoryStrike.Target(col);
                if (!target || !Seen.Add(target) || !IsValidHostile(target)) continue;
                if (!ArmoryStrike.Visible(origin + Vector2.up * .25f, col, target)) continue;
                totalDealt += ArmoryStrike.Apply(target, dmg, HitKind.Slam, HarborCompanions.BashForce(companionLevel));
            }
            Seen.Clear();

            if (sfx)
            {
                sfx.pitch = Random.Range(.95f, 1.06f);
                sfx.PlayOneShot(BossArt.Synth(totalDealt > 0 ? "thud" : "whoosh"), totalDealt > 0 ? .45f : .32f);
            }
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            InlandFade.Create(InlandCombat.FxRoot, BossArt.Ring, hitCenter,
                Vector3.one * .35f, Vector3.one * 1.45f, new Color(1f, .78f, .32f), .9f, .22f, 12,
                rotation: Quaternion.Euler(0, 0, angle));
            BossArt.Burst(InlandCombat.FxRoot, hitCenter, new Color(1f, .84f, .36f), new Color(.92f, .48f, .18f),
                7, 1.2f, 2.8f, .05f, .09f, .28f, order: 13);
            return totalDealt;
        }

        internal static CompanionStarBolt ExecuteLunaCast(Vector2 origin, Vector2 dir, Component lockTarget, int companionLevel, AudioSource sfx, int rank)
        {
            if (dir.sqrMagnitude < .001f) dir = Vector2.right;
            dir.Normalize();
            int dmg = HarborCompanions.AttackDamage(HarborCompanions.Luna, companionLevel) + rank - 1;
            Vector2 muzzle = origin + dir * .46f + Vector2.up * .36f;
            if (sfx)
            {
                sfx.pitch = Random.Range(1.18f, 1.32f);
                sfx.PlayOneShot(BossArt.Synth("chime"), .30f);
            }
            BossArt.Burst(InlandCombat.FxRoot, muzzle, new Color(.55f, .96f, 1f), new Color(1f, .92f, .52f),
                5, .6f, 1.7f, .04f, .07f, .22f, order: 13);
            return CompanionStarBolt.Launch(muzzle, dir, lockTarget, dmg, HarborCompanions.BoltSpeed(companionLevel));
        }

        internal static bool ExecuteAriaChime(Vector2 origin, Vector2 heroFeet, bool healHero, int companionLevel, AudioSource sfx, int rank)
        {
            Vector2 bellPos = origin + Vector2.up * .38f;
            if (sfx)
            {
                sfx.pitch = healHero ? Random.Range(1.06f, 1.14f) : Random.Range(1.22f, 1.32f);
                sfx.PlayOneShot(BossArt.Synth("chime"), .36f);
            }
            InlandFade.Create(InlandCombat.FxRoot, BossArt.Ring, bellPos,
                Vector3.one * .35f, Vector3.one * 2.15f,
                healHero ? new Color(.58f, 1f, .72f) : new Color(1f, .92f, .54f), .85f, .36f, 12);
            BossArt.Burst(InlandCombat.FxRoot, bellPos, new Color(.65f, 1f, .76f), new Color(1f, .93f, .52f),
                8, .7f, 1.9f, .04f, .08f, .38f, order: 13);

            var game = HarborGame.Instance;
            var life = PlayerHealth.Instance;
            bool helped = false;
            if (healHero && life && !life.isDead && life.Life < life.MaxLife)
            {
                int heal = HarborCompanions.AriaHealAmount(companionLevel) + rank - 1;
                for (int i = 0; i < heal; i++) life.HealPlayer();
                if (game) game.RestoreMana(HarborCompanions.AriaManaRestore(companionLevel));
                Vector2 heroPos = heroFeet + Vector2.up * .40f;
                InlandFade.Create(InlandCombat.FxRoot, BossArt.Ring, heroPos,
                    Vector3.one * .3f, Vector3.one * 1.45f, new Color(.52f, 1f, .68f), .88f, .34f, 12);
                BossArt.Burst(InlandCombat.FxRoot, heroPos, new Color(.6f, 1f, .74f), Color.white,
                    6, .6f, 1.5f, .04f, .07f, .35f, order: 13);
                helped = true;
            }
            else if (!healHero)
            {
                if (game && game.Mana < game.Growth.MaxMana)
                {
                    game.RestoreMana(HarborCompanions.AriaManaRestore(companionLevel) + 2 * (rank - 1));
                    helped = true;
                }
                // Gentle ward pulse repels enemies crowding close to Aria or the Hero.
                int dmg = HarborCompanions.AttackDamage(HarborCompanions.Aria, companionLevel) + rank - 1;
                int n = Physics2D.OverlapCircleNonAlloc(bellPos, 2.25f, ScanHits);
                Seen.Clear();
                for (int i = 0; i < n; i++)
                {
                    var col = ScanHits[i];
                    if (!col || !col.enabled) continue;
                    var target = ArmoryStrike.Target(col);
                    if (!target || !Seen.Add(target) || !IsValidHostile(target)) continue;
                    if (ArmoryStrike.Visible(bellPos, col, target) && ArmoryStrike.Apply(target, dmg, HitKind.Normal, 6.5f) > 0) helped = true;
                }
                Seen.Clear();
            }
            return helped;
        }
    }

    // Homing cyan-gold starlight orb launched by Luna.
    public sealed class CompanionStarBolt : MonoBehaviour
    {
        static readonly Collider2D[] Hits = new Collider2D[16];
        Vector2 dir;
        Component lockTarget;
        int damage;
        float speed, life, nextSpark;

        internal static CompanionStarBolt Launch(Vector2 start, Vector2 direction, Component target, int dmg, float speed)
        {
            var go = new GameObject("Companion Starlight Bolt");
            go.transform.SetParent(InlandCombat.FxRoot, false);
            go.transform.position = new Vector3(start.x, start.y, 0);

            var halo = BossArt.NewSprite(go.transform, "Halo", BossArt.SoftDisc, new Color(.45f, .92f, 1f, .55f), 11);
            halo.transform.localScale = Vector3.one * .56f;
            var core = BossArt.NewSprite(go.transform, "Core", BossArt.Square, new Color(1f, .97f, .75f), 12);
            core.transform.localScale = Vector3.one * .18f;
            core.transform.localRotation = Quaternion.Euler(0, 0, 45);

            var bolt = go.AddComponent<CompanionStarBolt>();
            bolt.dir = direction.normalized;
            bolt.lockTarget = target;
            bolt.damage = dmg;
            bolt.speed = speed;
            bolt.life = 1.2f;
            return bolt;
        }

        void Update()
        {
            if (Time.timeScale <= 0) return;
            float dt = Time.deltaTime;
            life -= dt;
            if (life <= 0) { Destroy(gameObject); return; }

            Vector2 pos = transform.position;
            if (HarborCompanionCombat.IsValidHostile(lockTarget))
            {
                Vector2 toTarget = (Vector2)lockTarget.transform.position - pos;
                if (toTarget.sqrMagnitude > .01f)
                {
                    Vector2 want = toTarget.normalized;
                    dir = Vector3.RotateTowards(dir, want, 3.0f * dt, 0).normalized;
                }
            }

            float step = speed * dt;
            Vector2 next = pos + dir * step;
            transform.position = new Vector3(next.x, next.y, 0);
            transform.Rotate(0, 0, 360f * dt);

            if (Time.time >= nextSpark)
            {
                nextSpark = Time.time + .045f;
                InlandFade.Create(InlandCombat.FxRoot, BossArt.Square, pos,
                    Vector3.one * .11f, Vector3.zero, new Color(.55f, .95f, 1f), .8f, .16f, 11,
                    rotation: Quaternion.Euler(0, 0, 45));
            }

            int n = Physics2D.OverlapCircleNonAlloc(next, .28f, Hits);
            for (int i = 0; i < n; i++)
            {
                var col = Hits[i];
                if (!col || !col.enabled) continue;
                var target = ArmoryStrike.Target(col);
                if (target && HarborCompanionCombat.IsValidHostile(target))
                {
                    ArmoryStrike.Apply(target, damage, HitKind.Spark, 4f);
                    Burst(next);
                    Destroy(gameObject);
                    return;
                }
                if (InlandCombat.IsWall(col, null))
                {
                    Burst(next);
                    Destroy(gameObject);
                    return;
                }
            }
        }

        void Burst(Vector2 at)
        {
            InlandFade.Create(InlandCombat.FxRoot, BossArt.Ring, at,
                Vector3.one * .2f, Vector3.one * 1.15f, new Color(.55f, .95f, 1f), .88f, .2f, 12);
            BossArt.Burst(InlandCombat.FxRoot, at, new Color(.55f, .95f, 1f), new Color(1f, .92f, .52f),
                7, 1.0f, 2.4f, .04f, .08f, .24f, order: 13);
        }
    }
}
