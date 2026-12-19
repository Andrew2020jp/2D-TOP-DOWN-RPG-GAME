using System.Collections.Generic;
using UnityEngine;

namespace Cinderport
{
    internal interface ICompanionWarning
    {
        bool Threatens(Vector2 point);
    }

    internal interface ICompanionShot
    {
        bool Incoming(Vector2 center, out Vector2 motion);
    }

    public sealed partial class HarborParty
    {
        Component marked;
        Component formationEnemy;
        float nextFormation;
        float markUntil, aimUntil, awayDistance, regroupUntil, recoveryCheck, safeSince;
        bool regrouping;
        Vector2 retreatDirection;

        static HarborParty Active
        {
            get
            {
                var game = HarborGame.Instance;
                var party = game ? game.Party : null;
                return party && party.isActiveAndEnabled && party.actors.Count > 0 ? party : null;
            }
        }

        // Only the hero can issue a focus order. Keep the aimed target when a
        // sweeping attack also clips other enemies during the same swing.
        internal static void Assist(Component target, bool aimed = false)
        {
            var party = Active;
            if (!party || !HarborCompanionCombat.IsValidHostile(target)) return;
            if (!aimed && (party.regrouping || Time.time < party.aimUntil &&
                HarborCompanionCombat.IsValidHostile(party.marked))) return;
            // Multi-target hits from one cast should only mark once.
            party.aimUntil = Time.time + (aimed ? .45f : .15f);
            if (party.marked != target) party.nextFormation = 0;
            party.marked = target;
            party.markUntil = Time.time + 2f;
            party.awayDistance = 0;
            party.regrouping = false;
        }

        void ClearOrders()
        {
            marked = formationEnemy = null;
            nextFormation = 0;
            markUntil = aimUntil = awayDistance = 0;
            regrouping = false;
        }

        internal static void ResumeCombat()
        {
            var party = Active;
            if (party) party.ClearOrders();
        }

        // Regeneration is continuous. Show its source once when it resumes,
        // instead of spawning a particle every tick or lighting the hero permanently.
        internal static void Passive(int id)
        {
            var party = Active;
            if (!party) return;
            int rank = HarborGame.Instance.Progress.PassiveRank(id);
            if (rank == 0) return;
            foreach (var actor in party.actors)
            {
                if (actor.id != id || Time.time < actor.passiveReady) continue;
                actor.passiveReady = Time.time + 3f;
                CompanionSkillFx.Play(actor.root, id * 3 + 2, rank,
                    (Vector2)actor.root.position + Vector2.up * 1.06f);
            }
        }

        void CancelCombat(Actor actor)
        {
            StopMove(actor);
            actor.nextDecision = 0;
            actor.stepUntil = 0;
            actor.focus = null;
            actor.battleSlot = null;
        }

        internal static readonly List<ICompanionShot> Shots = new List<ICompanionShot>();
        internal static bool InPath(Vector2 delta, Vector2 velocity, float radius, float remaining)
            => CompanionTactics.Incoming(delta.x, delta.y, velocity.x, velocity.y, radius, remaining);

        static Vector2 Incoming(Vector2 pos)
        {
            Vector2 center = pos + Vector2.up * BodyRadius;
            foreach (var shot in Shots)
                if (shot.Incoming(center, out var motion)) return motion.normalized;
            return Vector2.zero;
        }

        // Use live floor hit shapes so a moving circle, a rotated lane or a canceled attack cannot leave
        // a stale forbidden tile. No scene-wide searches or extra colliders.
        internal static readonly List<ICompanionWarning> Warnings = new List<ICompanionWarning>();

        static bool Exposed(Vector2 feet)
        {
            Vector2 center = feet + Vector2.up * BodyRadius;
            foreach (var warning in Warnings)
                if (warning.Threatens(center)) return true;
            return false;
        }

        bool TrySidestep(Actor actor, Vector2 pos, Vector2 feet, ref Vector2 target)
        {
            if (Warnings.Count == 0 && Shots.Count == 0)
            {
                actor.stepUntil = 0;
                return false;
            }
            if (actor.id == HarborCompanions.Aria && Critical(PlayerHealth.Instance) &&
                Time.time >= readyAt[actor.id,0]) return false;
            bool floor = Exposed(pos);
            // At ordinary walking speed a short sidestep can finish before a
            // bolt crosses the old position. Do not immediately step back into it.
            if (Time.time < actor.stepUntil && !Exposed(actor.stepGoal) &&
                (floor || (actor.stepGoal - pos).sqrMagnitude > .04f ||
                 Shots.Count > 0 && Time.time < actor.holdSideUntil))
            {
                target = actor.stepGoal;
                return true;
            }
            actor.stepUntil = 0;
            if (Time.time < actor.stepReady) return false;
            Vector2 incoming = floor ? Vector2.zero : Incoming(pos);
            if (!floor && incoming == Vector2.zero) return false;
            actor.stepReady = Time.time + .16f;
            float best = float.PositiveInfinity;
            Vector2 offset = Vector2.up * BodyRadius;
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4;
                var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                for (float distance = .85f; distance <= 2.4f; distance += .75f)
                {
                    Vector2 spot = pos + dir * distance;
                    float gap = (spot - feet).sqrMagnitude;
                    if (gap < HeroClearance * HeroClearance || gap > 5.25f * 5.25f ||
                        Exposed(spot) || Exposed(spot - dir * .18f)) continue;
                    if (!floor && (Mathf.Abs(Vector2.Dot(dir, incoming)) > .5f ||
                        Exposed((pos + spot) * .5f) || Incoming(spot) != Vector2.zero)) continue;
                    float cost = distance * distance + .15f * (spot - target).sqrMagnitude;
                    for (int j = 0; j < actors.Count; j++)
                        if (actors[j] != actor && (positions[j] - spot).sqrMagnitude < MinSeparation * MinSeparation)
                            cost += 6;
                    if (cost >= best || InlandCombat.Sweep(pos + offset, spot + offset, BodyRadius, actor.root) != spot + offset)
                        continue;
                    best = cost;
                    actor.stepGoal = spot;
                }
            }
            if (float.IsPositiveInfinity(best)) return false;
            // This is ordinary movement with a reaction delay and cooldown.
            // No teleport, invulnerability, or interrupt after committing a hit.
            actor.stepReady = Time.time + CompanionTactics.SidestepCooldown;
            actor.stepUntil = Time.time + .52f;
            actor.holdSideUntil = floor ? 0 : Time.time + CompanionTactics.ShotHorizon + .08f;
            target = actor.stepGoal;
            return true;
        }

        // All three read the same line of battle, even between attacks. Their actual
        // casts still check their own reach, line of sight and the player's orders.
        void PlanBattleLine(HarborGame game, Vector2 feet)
        {
            if (Time.time < nextFormation) return;
            nextFormation = Time.time + .16f;
            Component enemy = null;
            Vector2 point = default;
            if (danger || marked)
            {
                float sight = game.FightingBoss ? 18f : HarborCompanions.Combat[HarborCompanions.Luna].detectRange;
                HarborCompanionCombat.FindTarget(feet, feet, sight, sight, true,
                    out enemy, out point, assist: marked, locked: formationEnemy);
            }
            formationEnemy = enemy;
            foreach (var actor in actors)
                actor.battleSlot = enemy && !actor.grounded ? BattleSlot(actor, feet, point) : null;
        }

        Vector2? BattleSlot(Actor actor, Vector2 feet, Vector2 point)
        {
            Vector2 foe = point - Vector2.up * .25f;
            Vector2 toFoe = foe - feet;
            float distance = toFoe.magnitude;
            Vector2 forward = distance > .1f ? toFoe / distance : lastMoveDir;
            Vector2 side = new Vector2(-forward.y, forward.x);
            CompanionSpacing.BattleOffset(actor.id, distance, out float advance, out float lateral);
            Vector2 desired = feet + forward * advance + side * lateral;

            // Let the player sidestep without dragging the back line along with them.
            if (actor.battleSlot is Vector2 held && CompanionSpacing.HoldPosition(actor.id, distance,
                Vector2.Distance(held, feet), Vector2.Distance(held, foe), Vector2.Distance(held, desired)) &&
                !Exposed(held) && CanFireFrom(actor, held, point)) return held;

            Vector2? spot = Flank(actor, feet, desired);
            // A walkable flank can still leave a crate between the staff or bell
            // and the enemy. Look behind the hero before crossing to the other side.
            if (actor.id != HarborCompanions.Kael && (!spot.HasValue || !CanFireFrom(actor, spot.Value, point)))
            {
                Vector2 rear = feet - forward * 2.35f;
                Vector2 offset = side * (Mathf.Sign(lateral) * .95f);
                return ClearShot(actor, feet, rear + offset, point) ??
                       ClearShot(actor, feet, rear - offset, point) ?? spot;
            }
            // A wall on Kael's side shouldn't put the shield bash out of reach.
            if (actor.id == HarborCompanions.Kael && distance <= HarborCompanions.Combat[actor.id].detectRange)
            {
                float reach = HarborCompanions.Combat[actor.id].engageRange;
                if (!spot.HasValue || (spot.Value - foe).sqrMagnitude > reach * reach)
                {
                    var other = Flank(actor, feet, feet + forward * advance - side * lateral);
                    if (other.HasValue && (other.Value - foe).sqrMagnitude <= reach * reach) return other;
                }
            }
            return spot;
        }

        static bool CanFireFrom(Actor actor, Vector2 spot, Vector2 point)
        {
            Vector2 from = CastOrigin(actor.id, spot);
            // Luna's star can graze a corner even if the centre ray clears it.
            return actor.id == HarborCompanions.Luna
                ? InlandCombat.Sweep(from, point, CompanionStarBolt.HitRadius, actor.root, airborne:true) == point
                : InlandCombat.LineOfSight(from, point, actor.root);
        }

        Vector2? ClearShot(Actor actor, Vector2 feet, Vector2 desired, Vector2 point)
        {
            if (Flank(actor, feet, desired) is not Vector2 spot || Exposed(spot) ||
                (spot - feet).sqrMagnitude < HeroClearance * HeroClearance) return null;
            float range = HarborCompanions.Combat[actor.id].engageRange;
            if ((CastOrigin(actor.id, spot) - point).sqrMagnitude > range * range ||
                !CanFireFrom(actor, spot, point)) return null;
            foreach (var ally in actors)
                if (ally != actor && (ally.rb.position - spot).sqrMagnitude < MinSeparation * MinSeparation)
                    return null;
            return spot;
        }

        // Shorten the flank beside a wall, or follow the trail through a doorway.
        static Vector2? Flank(Actor actor, Vector2 feet, Vector2 desired)
        {
            Vector2 offset = Vector2.up * BodyRadius;
            Vector2 spot = InlandCombat.Sweep(feet + offset, desired + offset, BodyRadius, actor.root) - offset;
            if ((spot - feet).sqrMagnitude < 1.4f * 1.4f ||
                !InlandCombat.LineOfSight(actor.rb.position + offset, spot + offset, actor.root))
                return null;
            return spot;
        }

        // A melee approach from behind, a U-turn and a recall can all put the
        // traveler on the segment to the next slot. Walk around their boots.
        static Vector2 PassHero(Actor actor, Vector2 pos, Vector2 feet, Vector2 target)
        {
            float passingSide = actor.passingSide;
            actor.passingSide = 0;
            Vector2 radial = pos - feet;
            Vector2 goal = target - feet;
            if (radial.sqrMagnitude < .01f) return target;
            if (goal.sqrMagnitude < HeroClearance * HeroClearance)
                target = feet + (goal.sqrMagnitude < .01f ? radial : goal).normalized * HeroClearance;
            Vector2 step = target - pos;
            float along = -Vector2.Dot(radial, step);
            if (along <= 0 || (radial + step * Mathf.Clamp01(along / step.sqrMagnitude)).sqrMagnitude > 1.35f * 1.35f)
                return target;

            float turn = Vector2.SignedAngle(radial, target - feet);
            if (Mathf.Abs(turn) < 55f) return target;
            // If a wall forces the longer route, keep that side until the path clears.
            float side = passingSide != 0 ? passingSide : Mathf.Sign(turn);
            Vector2 offset = Vector2.up * BodyRadius;
            for (int i = 0; i < 2; i++, side = -side)
            {
                Vector2 around = Quaternion.Euler(0, 0, side * 55f) * radial.normalized;
                Vector2 waypoint = feet + around * 1.8f;
                if (InlandCombat.Sweep(pos + offset, waypoint + offset, BodyRadius, actor.root) != waypoint + offset) continue;
                actor.passingSide = side;
                return waypoint;
            }
            // In single file let the hero pass us using the normal corridor yield.
            return pos;
        }

        void UpdateOrders(Vector2 feet, Vector2 delta, Vector2 intent, float dt)
        {
            if (regrouping)
            {
                if (intent.sqrMagnitude > .04f && delta.sqrMagnitude > .00001f &&
                    Vector2.Dot(intent, retreatDirection) > 0)
                    regroupUntil = Time.time + .65f;
                regrouping = Time.time < regroupUntil;
                return;
            }
            if (Time.time > markUntil || !HarborCompanionCombat.IsValidHostile(marked)) marked = null;
            Component threat = marked;
            float closest = float.MaxValue;
            foreach (var actor in actors)
            {
                if (!HarborCompanionCombat.IsValidHostile(actor.focus)) actor.focus = null;
                if (marked || !actor.focus) continue;
                float distance = ((Vector2)actor.focus.transform.position - feet).sqrMagnitude;
                if (distance < closest) { closest = distance; threat = actor.focus; }
            }
            // Measure intentional retreat, excluding knockback and orbiting.
            if (threat && intent.sqrMagnitude > .04f)
            {
                Vector2 away = (feet - (Vector2)threat.transform.position).normalized;
                if (Vector2.Dot(away, intent.normalized) > .55f)
                {
                    awayDistance += Mathf.Max(0, Vector2.Dot(away, delta));
                    if (awayDistance >= .9f)
                    {
                        ClearOrders();
                        regrouping = true;
                        retreatDirection = away;
                        regroupUntil = Time.time + .65f;
                    }
                    return;
                }
            }
            awayDistance = Mathf.Max(0, awayDistance - dt * 3);
        }

        Actor WoundedAlly()
        {
            var p = HarborGame.Instance.Progress;
            Actor patient = null;
            float lowest = 1;
            foreach (var actor in actors)
            {
                if (!p.FightingFit(actor.id)) continue;
                float fraction = (float)p.CompanionHp(actor.id) / p.CompanionMaxHp(actor.id);
                if (fraction < lowest) { lowest = fraction; patient = actor; }
            }
            return patient;
        }

        internal bool HealAlly(Vector2 from, int amount)
        {
            Actor patient = WoundedAlly();
            if (patient == null) return false;
            int healed = HarborGame.Instance.Progress.HealCompanion(patient.id, amount);
            if (healed > 0)
            {
                CombatJuice.Heal(patient.rb.position + Vector2.up, healed);
                int rank = HarborGame.Instance.Progress.CompanionRank(2,0);
                Vector2 to = patient.rb.position + Vector2.up * .4f;
                CompanionCast.Heal(InlandCombat.FxRoot,from,patient.root,to,rank);
                CompanionSkillFx.Play(InlandCombat.FxRoot,6,rank,to);
            }
            return healed > 0;
        }

        void RecoverAllies(HarborGame game, Vector2 feet)
        {
            if (Time.time < recoveryCheck) return;
            recoveryCheck = Time.time + .25f;
            var p = game.Progress;
            bool down = false;
            foreach (var a in actors) if (p.CompanionHp(a.id) == 0) down = true;
            if (!down || game.FightingBoss || HarborEncounterSafety.EnemiesNearby(feet, 8f))
            {
                safeSince = Time.time;
                return;
            }
            if (Time.time - safeSince < 8f) return;
            foreach (var a in actors)
                if (p.CompanionHp(a.id) == 0)
                    CombatJuice.Heal(a.rb.position + Vector2.up, p.HealCompanion(a.id, p.CompanionMaxHp(a.id) / 3));
        }

        static void AddHealthBar(Actor actor)
        {
            actor.healthBar = BossArt.NewSprite(actor.root, "Companion HP", BossArt.Square,
                new Color(.09f,.06f,.14f), 0);
            actor.healthBar.transform.localPosition = Vector3.up * 1.31f;
            actor.healthBar.transform.localScale = new Vector3(.81f,.085f,1);
            actor.healthFill = BossArt.NewSprite(actor.healthBar.transform, "HP", BossArt.Square, Color.white, 1);
            actor.healthBar.gameObject.SetActive(false);
        }

        static void DisplayHealth(Actor actor, int layer, int order)
        {
            var p = HarborGame.Instance.Progress;
            int hp = p.CompanionHp(actor.id), max = p.CompanionMaxHp(actor.id);
            actor.body.color = hp == 0 ? new Color(.63f,.63f,.72f) :
                HarborSettings.Flashes && Time.time < actor.hurtUntil - .58f ? new Color(1,.52f,.48f) : Color.white;
            var bar = actor.healthBar;
            bool show = hp < max;
            if (bar.gameObject.activeSelf != show) bar.gameObject.SetActive(show);
            if (!show) return;
            var fill = actor.healthFill;
            bar.sortingLayerID = fill.sortingLayerID = layer;
            bar.sortingOrder = order + 4;
            fill.sortingOrder = order + 5;
            float width = .94f * hp / max;
            fill.transform.localScale = new Vector3(width,.61f,1);
            fill.transform.localPosition = new Vector3((width - .94f) * .5f,0,0);
            fill.color = hp * 3 <= max ? new Color(1,.55f,.32f) : new Color(.35f,.94f,.76f);
        }

        // Followers don't physically block monsters. Sample overlapping solid
        // bodies separately so contact damage still respects stuns and boss phases.
        float nextContact;
        void CheckContact(Actor actor, Vector2 feet)
        {
            if (Time.time < actor.hurtUntil) return;
            Vector2 center = feet + Vector2.up * BodyRadius;
            int count = Physics2D.OverlapCircleNonAlloc(center, BodyRadius, probeHits);
            for (int i = 0; i < count; i++)
            {
                var col = probeHits[i];
                if (!col || col.isTrigger) continue;
                bool enemy = col.TryGetComponent<EnemyAI>(out _);
                var king = enemy ? null : col.GetComponent<SlimeKingAI>();
                if (!enemy && !king) continue;
                if (col.TryGetComponent<EnemyHealth>(out var health) &&
                    (health.Defeated || health.CurrentHealth <= 0 || EnemyStatus.StunnedOn(health))) continue;
                if (col.TryGetComponent<InlandBoss>(out var boss) && boss.SuppressContact) continue;
                ApplyDamage(actor, enemy ? 1 : king.slimeKingContactDamage);
                return;
            }
        }

        internal static void Trigger(Collider2D other, int damage)
        {
            if (!other.TryGetComponent<HarborCompanionBody>(out var body) || !body.following) return;
            var party = Active;
            if (!party || !InlandCombat.CanAct) return;
            foreach (var actor in party.actors)
                if (actor.collider == other) party.ApplyDamage(actor, damage);
        }

        void ApplyDamage(Actor actor, int damage)
        {
            if (Time.time < actor.hurtUntil || damage <= 0) return;
            var game = HarborGame.Instance;
            var p = game.Progress;
            int raw = game.FightingBoss ? HarborProgress.BossImpact(damage) : HarborProgress.FieldImpact(damage);
            int lost = p.HurtCompanion(actor.id, raw);
            if (lost == 0) return;
            Clash();
            actor.hurtUntil = Time.time + .75f;
            safeSince = Time.time;
            bool down = p.CompanionHp(actor.id) == 0;
            if (down) SetDown(actor,true);
            CombatJuice.HitCompanion(actor.rb.position + Vector2.up * 1.26f, lost, down);
        }

        // Each hazard owns its own hit mask. A companion never consumes the
        // player's hit, blocks a projectile, or takes damage from a warning.
        internal struct Strike
        {
            int hitMask;
            public void Disc(Vector2 center, float radius, int damage, Transform source = null)
                => Test(damage, null, center, radius, source);

            public void Test(int damage, System.Predicate<Vector2> contains, Vector2 center = default,
                float radius = 0, Transform source = null)
            {
                var party = Active;
                if (!party || damage <= 0 || !InlandCombat.CanAct) return;
                var game = HarborGame.Instance;
                var p = game.Progress;
                foreach (var actor in party.actors)
                {
                    int bit = 1 << actor.id;
                    if ((hitMask & bit) != 0 || !p.FightingFit(actor.id)) continue;
                    Vector2 at = actor.rb.position + Vector2.up * BodyRadius;
                    if (contains != null ? !contains(at) : (at - center).sqrMagnitude > radius * radius) continue;
                    if (source && !InlandCombat.LineOfSight(source.position, at, source)) continue;
                    hitMask |= bit;
                    party.ApplyDamage(actor, damage);
                }
            }
        }
    }
}
