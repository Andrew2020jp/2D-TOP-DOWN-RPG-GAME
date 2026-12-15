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
            bool requireLos, out Component bestTarget, out Vector2 bestPoint, Vector2 preferred = default,
            bool melee = false, Component assist = null, Component locked = null)
        {
            bestTarget = null;
            bestPoint = Vector2.zero;
            int bestPriority = -1;
            float bestDistSq = float.MaxValue;
            int n = Physics2D.OverlapCircleNonAlloc(heroFeet, maxFromHero, ScanHits);
            Seen.Clear();
            for (int i = 0; i < n; i++)
            {
                var col = ScanHits[i];
                if (!col || !col.enabled) continue;
                var target = ArmoryStrike.Target(col);
                if (!target || (!melee && !Seen.Add(target)) || !IsValidHostile(target)) continue;
                Vector2 pt = col.bounds.center;
                // A blade can reach the near side of a large body. Aim through its centre
                // so the direction remains stable even when the two colliders touch.
                Vector2 contact = melee ? col.ClosestPoint(from) : pt;
                float dHeroSq = (contact - heroFeet).sqrMagnitude;
                if (dHeroSq > maxFromHero * maxFromHero) continue;
                float dSelfSq = (contact - from).sqrMagnitude;
                if (dSelfSq > maxFromSelf * maxFromSelf) continue;
                if (requireLos && !ArmoryStrike.Visible(from, col, target)) continue;
                bool aligned = preferred != Vector2.zero && Vector2.Dot(preferred, (pt-from).normalized) > .985f;
                int priority = target == assist ? 3 : target == locked ? 2 : aligned ? 1 : 0;
                if (priority > bestPriority || priority == bestPriority && dSelfSq < bestDistSq)
                {
                    bestPriority = priority;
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
            var progress = HarborGame.Instance ? HarborGame.Instance.Progress : null;
            int compId = frost ? HarborCompanions.Luna : HarborCompanions.Kael;
            bool relic = progress != null && progress.HasCompanionRelic(compId);
            float radius = relic ? 2.95f : 2.2f;
            CompanionSkillFx.Play(InlandCombat.FxRoot, compId * 3 + 1,
                progress?.CompanionRank(compId, 1) ?? 1, at, radius);
            int dmg = rank + (relic ? 1 : 0) + (progress != null ? progress.CampMealAttackBonus : 0);
            float force = (relic ? (frost ? 4.5f : 5.5f) : 3f) + (progress != null ? progress.CampMealKnockbackBonus : 0f);
            var color = frost ? new Color(.5f, .84f, 1f) : new Color(1f, .63f, .21f);
            if (!frost) CompanionCast.Impact(InlandCombat.FxRoot,at-Vector2.up*.25f,true);
            InlandCombat.Play(frost ? "chime" : "thud", relic ? .4f : .32f);
            InlandFade.Companion(InlandCombat.FxRoot, BossArt.FineRing, at, Vector3.one * .35f,
                Vector3.one * radius * 2, color, .9f, .3f, 11);
            if (relic)
                InlandFade.Companion(InlandCombat.FxRoot, BossArt.FineRing, at, Vector3.one * .25f,
                    Vector3.one * radius * 1.45f, Color.white, .75f, .24f, 12);
            CompanionCast.Burst(InlandCombat.FxRoot, at, color, Color.white, relic ? 16 : 12, 1, radius * 2, .04f, .13f, .4f, order:12);
            int count = Physics2D.OverlapCircleNonAlloc(at, radius, ScanHits);
            Seen.Clear();
            for (int i = 0; i < count; i++)
            {
                var col = ScanHits[i];
                if (!col || !col.enabled) continue;
                var target = ArmoryStrike.Target(col);
                if (IsValidHostile(target) && ArmoryStrike.Visible(at, col, target) && Seen.Add(target))
                    ArmoryStrike.Resolve(target, dmg, frost ? HitKind.Frost : HitKind.Slam, force);
            }
            Seen.Clear();
        }

        internal static int ExecuteKaelBash(Vector2 origin, Vector2 dir, int companionLevel, AudioSource sfx, int rank)
        {
            if (dir.sqrMagnitude < .001f) dir = Vector2.right;
            dir.Normalize();
            var progress = HarborGame.Instance ? HarborGame.Instance.Progress : null;
            bool relic = progress != null && progress.HasCompanionRelic(HarborCompanions.Kael);
            int dmg = HarborCompanions.AttackDamage(HarborCompanions.Kael, companionLevel) + rank - 1
                + (relic ? 1 : 0) + (progress != null ? progress.CampMealAttackBonus : 0);
            float force = HarborCompanions.BashForce(companionLevel)
                + (relic ? 2.5f : 0f) + (progress != null ? progress.CampMealKnockbackBonus : 0f);
            float radius = relic ? 1.6f : 1.25f;
            Vector2 hitCenter = origin + dir * .72f + Vector2.up * .25f;
            int n = Physics2D.OverlapCircleNonAlloc(hitCenter, radius, ScanHits);
            int totalDealt = 0;
            Seen.Clear();
            for (int i = 0; i < n; i++)
            {
                var col = ScanHits[i];
                if (!col || !col.enabled) continue;
                var target = ArmoryStrike.Target(col);
                if (!target || !Seen.Add(target) || !IsValidHostile(target)) continue;
                if (!ArmoryStrike.Visible(origin + Vector2.up * .25f, col, target)) continue;
                totalDealt += ArmoryStrike.Resolve(target, dmg, HitKind.Slam, force);
            }
            Seen.Clear();

            if (sfx)
            {
                sfx.pitch = Random.Range(.95f, 1.06f);
                sfx.PlayOneShot(BossArt.Synth(totalDealt > 0 ? "thud" : "whoosh"), totalDealt > 0 ? (relic ? .52f : .45f) : .32f);
            }
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            InlandFade.Companion(InlandCombat.FxRoot, BossArt.Ring, hitCenter,
                Vector3.one * .35f, Vector3.one * (relic ? 1.88f : 1.45f), new Color(1f, .78f, .32f), .9f, .24f, 12,
                rotation: Quaternion.Euler(0, 0, angle));
            if (relic)
                InlandFade.Companion(InlandCombat.FxRoot, BossArt.Ring, hitCenter,
                    Vector3.one * .25f, Vector3.one * 2.25f, new Color(.62f, .92f, 1f), .7f, .28f, 11);
            CompanionCast.Burst(InlandCombat.FxRoot, hitCenter, new Color(1f, .84f, .36f), new Color(.92f, .48f, .18f),
                relic ? 11 : 7, 1.2f, relic ? 3.3f : 2.8f, .05f, .09f, .30f, order: 13);
            if (totalDealt > 0)
            {
                CompanionCast.Impact(InlandCombat.FxRoot,origin,false);
                CompanionSkillFx.Play(InlandCombat.FxRoot, 0, progress?.CompanionRank(0, 0) ?? 1, hitCenter, radius, dir);
            }
            return totalDealt;
        }

        internal static CompanionStarBolt ExecuteLunaCast(Vector2 origin, Vector2 dir, Component lockTarget, int companionLevel, AudioSource sfx, int rank)
        {
            if (dir.sqrMagnitude < .001f) dir = Vector2.right;
            dir.Normalize();
            var progress = HarborGame.Instance ? HarborGame.Instance.Progress : null;
            bool relic = progress != null && progress.HasCompanionRelic(HarborCompanions.Luna);
            int dmg = HarborCompanions.AttackDamage(HarborCompanions.Luna, companionLevel) + rank - 1
                + (relic ? 1 : 0) + (progress != null ? progress.CampMealAttackBonus : 0);
            int visualRank = progress?.CompanionRank(HarborCompanions.Luna, 0) ?? 1;
            float speed = HarborCompanions.BoltSpeed(companionLevel) + (relic ? 2.2f : 0f);
            Vector2 muzzle = origin + dir * .46f + Vector2.up * .36f;
            if (sfx)
            {
                sfx.pitch = Random.Range(1.18f, 1.32f);
                sfx.PlayOneShot(BossArt.Synth("chime"), relic ? .36f : .30f);
            }
            CompanionCast.Burst(InlandCombat.FxRoot, muzzle, new Color(.55f, .96f, 1f), new Color(1f, .92f, .52f),
                relic ? 8 : 5, .6f, 1.9f, .04f, .07f, .24f, order: 13);
            if (relic)
            {
                Vector2 sideDir = Quaternion.Euler(0, 0, 16f) * dir;
                CompanionStarBolt.Launch(muzzle, sideDir, lockTarget, Mathf.Max(1, dmg - 1), speed * .94f, visualRank);
            }
            return CompanionStarBolt.Launch(muzzle, dir, lockTarget, dmg, speed, visualRank);
        }

        internal static bool ExecuteAriaChime(Vector2 origin, Vector2 heroFeet, bool healHero, int companionLevel, AudioSource sfx, int rank)
        {
            var game = HarborGame.Instance;
            var progress = game ? game.Progress : null;
            bool relic = progress != null && progress.HasCompanionRelic(HarborCompanions.Aria);
            Vector2 bellPos = origin + Vector2.up * .38f;
            if (sfx)
            {
                sfx.pitch = healHero ? Random.Range(1.06f, 1.14f) : Random.Range(1.22f, 1.32f);
                sfx.PlayOneShot(BossArt.Synth("chime"), relic ? .42f : .36f);
            }
            InlandFade.Companion(InlandCombat.FxRoot, BossArt.Ring, bellPos,
                Vector3.one * .35f, Vector3.one * (relic ? 2.75f : 2.15f),
                healHero ? new Color(.58f, 1f, .72f) : new Color(1f, .92f, .54f), .85f, .36f, 12);
            if (relic)
                InlandFade.Companion(InlandCombat.FxRoot, BossArt.Ring, bellPos,
                    Vector3.one * .25f, Vector3.one * 1.9f, Color.white, .72f, .28f, 13);
            CompanionCast.Burst(InlandCombat.FxRoot, bellPos, new Color(.65f, 1f, .76f), new Color(1f, .93f, .52f),
                relic ? 12 : 8, .7f, relic ? 2.4f : 1.9f, .04f, .08f, .38f, order: 13);

            var life = PlayerHealth.Instance;
            bool helped = false;
            if (healHero && life && !life.isDead && life.Life < life.MaxLife)
            {
                int heal = HarborCompanions.AriaHealAmount(companionLevel) + rank - 1 + (relic ? 1 : 0);
                for (int i = 0; i < heal; i++) life.HealPlayer();
                if (game) game.RestoreMana(HarborCompanions.AriaManaRestore(companionLevel) + (relic ? 4f : 0f));
                if (relic && Stamina.Instance) Stamina.Instance.RefreshStamina(15);
                Vector2 heroPos = heroFeet + Vector2.up * .40f;
                int level = progress?.CompanionRank(2, 0) ?? 1;
                CompanionCast.Heal(InlandCombat.FxRoot,bellPos,life.transform,heroPos,level);
                CompanionSkillFx.Play(InlandCombat.FxRoot, 6, level, heroPos);
                InlandFade.Companion(InlandCombat.FxRoot, BossArt.Ring, heroPos,
                    Vector3.one * .3f, Vector3.one * (relic ? 1.85f : 1.45f), new Color(.52f, 1f, .68f), .88f, .34f, 12);
                CompanionCast.Burst(InlandCombat.FxRoot, heroPos, new Color(.6f, 1f, .74f), Color.white,
                    relic ? 9 : 6, .6f, 1.7f, .04f, .07f, .35f, order: 13);
                helped = true;
            }
            else if (healHero && game && game.Party)
            {
                helped = game.Party.HealAlly(bellPos, HarborCompanions.AriaHealAmount(companionLevel) + rank - 1 + (relic ? 1 : 0));
            }
            else if (!healHero)
            {
                if (game && game.Mana < game.Growth.MaxMana)
                {
                    game.RestoreMana(HarborCompanions.AriaManaRestore(companionLevel) + 2 * (rank - 1) + (relic ? 4f : 0f));
                    helped = true;
                }
                // Gentle ward pulse repels enemies crowding close to Aria or the Hero.
                int dmg = HarborCompanions.AttackDamage(HarborCompanions.Aria, companionLevel) + rank - 1
                    + (relic ? 1 : 0) + (progress != null ? progress.CampMealAttackBonus : 0);
                float radius = relic ? 3.05f : 2.25f;
                CompanionSkillFx.Play(InlandCombat.FxRoot, 7, progress?.CompanionRank(2, 1) ?? 1, bellPos, radius);
                float force = (relic ? 8.5f : 6.5f) + (progress != null ? progress.CampMealKnockbackBonus : 0f);
                int n = Physics2D.OverlapCircleNonAlloc(bellPos, radius, ScanHits);
                Seen.Clear();
                for (int i = 0; i < n; i++)
                {
                    var col = ScanHits[i];
                    if (!col || !col.enabled) continue;
                    var target = ArmoryStrike.Target(col);
                    if (!target || !Seen.Add(target) || !IsValidHostile(target)) continue;
                    if (ArmoryStrike.Visible(bellPos, col, target) && ArmoryStrike.Resolve(target, dmg, HitKind.Normal, force) > 0) helped = true;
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
        int damage, rank;
        float speed, life, nextSpark;

        internal static CompanionStarBolt Launch(Vector2 start, Vector2 direction, Component target, int dmg, float speed, int rank)
        {
            var go = new GameObject("Companion Starlight Bolt");
            go.transform.SetParent(InlandCombat.FxRoot, false);
            go.transform.position = new Vector3(start.x, start.y, 0);

            var halo = BossArt.NewSprite(go.transform, "Halo", BossArt.SoftDisc, new Color(.45f, .92f, 1f, .55f), 11);
            float power = (rank - 1) * .5f;
            halo.transform.localScale = Vector3.one * (.56f + power * (HarborSettings.Flashes ? .55f : .22f));
            var core = BossArt.NewSprite(go.transform, "Core", BossArt.Square, new Color(1f, .97f, .75f), 12);
            if (rank > 1) core.sprite = CompanionSkillFx.Mark(3);
            core.transform.localScale = Vector3.one * (.18f + power * .27f);
            core.transform.localRotation = Quaternion.Euler(0, 0, 45);

            var trail = go.AddComponent<TrailRenderer>();
            trail.sharedMaterial = core.sharedMaterial;
            trail.sortingOrder = 10;
            trail.time = .16f + power * .12f;
            trail.minVertexDistance = .045f;
            trail.startWidth = .14f + power * .09f;
            trail.endWidth = 0;
            trail.startColor = new Color(.56f,.98f,1f,.92f);
            trail.endColor = new Color(.55f,.27f,1f,0);
            var bolt = go.AddComponent<CompanionStarBolt>();
            bolt.dir = direction.normalized;
            bolt.lockTarget = target;
            bolt.damage = dmg;
            bolt.rank = rank;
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
                InlandFade.Companion(transform.parent, CompanionFlourish.Art(1,1), pos,
                    Vector3.one * .2f, Vector3.zero, new Color(.55f, .95f, 1f), .9f, .23f, 11,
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
                    ArmoryStrike.Resolve(target, damage, HitKind.Spark, 4f);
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
            CompanionSkillFx.Play(transform.parent, 3, rank, at);
            InlandFade.Companion(InlandCombat.FxRoot, BossArt.Ring, at,
                Vector3.one * .2f, Vector3.one * 1.15f, new Color(.55f, .95f, 1f), .88f, .2f, 12);
            CompanionCast.Burst(InlandCombat.FxRoot, at, new Color(.55f, .95f, 1f), new Color(1f, .92f, .52f),
                7, 1.0f, 2.4f, .04f, .08f, .24f, order: 13);
        }
    }
}
