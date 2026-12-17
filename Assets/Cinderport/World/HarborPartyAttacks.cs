using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborParty
    {
        static void StopMove(Actor actor)
        {
            if (actor.combatState == CombatState.Windup && actor.flourish)
                Destroy(actor.flourish.gameObject);
            actor.flourish = null;
            actor.move = CompanionMove.None;
            actor.combatState = CombatState.None;
            actor.stateTimer = 0;
            actor.combatTarget = null;
        }

        void Face(Actor actor, Vector2 delta)
        {
            actor.combatDir = delta.sqrMagnitude > .001f ? delta.normalized : lastMoveDir;
        }

        bool AimHeal(Actor actor, Vector2 pos, Vector2 feet)
        {
            var life = PlayerHealth.Instance;
            if (life.Life < life.MaxLife) Face(actor, feet - pos);
            else
            {
                var ally = WoundedAlly();
                if (ally == null) return false;
                Face(actor, ally.rb.position - pos);
            }
            actor.combatTarget = null;
            return true;
        }

        // Re-scan only on decisions and release, never between rendered frames.
        // A visible replacement can inherit the cast if the first target fell.
        bool AimAttack(Actor actor, Vector2 pos, Vector2 feet, float range, float area,
            out float distance, out bool crowded)
        {
            int id = actor.id;
            Vector2 from = pos + Vector2.up * (id == HarborCompanions.Aria ? .38f : id == HarborCompanions.Luna ? .36f : .25f);
            float leash = HarborCompanions.Combat[id].detectRange + (id == HarborCompanions.Luna ? 1 : 0);
            bool found = HarborCompanionCombat.Aim(id, from, feet, range, leash, area, marked,
                actor.focus, out actor.combatTarget, out actor.castPoint, out crowded);
            actor.focus = actor.combatTarget;
            distance = float.PositiveInfinity;
            if (!found) return false;
            Vector2 delta = actor.castPoint - from;
            distance = delta.magnitude;
            Face(actor, delta);
            return true;
        }

        static float Reach(int id) => CompanionTactics.Radius(id, HarborGame.Instance.Progress.HasCompanionRelic(id));

        CompanionMove ChooseMove(Actor actor, Vector2 pos, Vector2 feet, bool guarding, ref Vector2 target)
        {
            int id = actor.id;
            float primaryIn = readyAt[id, 0] - Time.time;
            bool primary = primaryIn <= 0, secondary = Time.time >= readyAt[id, 1];
            if (!primary && !secondary || guarding && !actor.covering) return CompanionMove.None;
            var spec = HarborCompanions.Combat[id];
            float radius = Reach(id);
            if (id == HarborCompanions.Aria)
            {
                bool wounded = primary && AimHeal(actor, pos, feet);
                float rangeToFoe = float.PositiveInfinity;
                if (!wounded && secondary && Time.time >= actor.nextDecision &&
                    !AimAttack(actor, pos, feet, spec.detectRange, 0, out rangeToFoe, out _))
                    actor.nextDecision = Time.time + .1f;
                return CompanionTactics.Bell(wounded, primaryIn, Critical(PlayerHealth.Instance), secondary, rangeToFoe, radius);
            }
            if (Time.time < actor.nextDecision) return CompanionMove.None;
            float range = id == HarborCompanions.Kael ? (primary ? spec.detectRange + 1.2f : radius) : spec.detectRange;
            if (!AimAttack(actor, pos, feet, range, secondary ? radius : 0, out float distance, out bool crowded))
            {
                actor.nextDecision = Time.time + .1f;
                return CompanionMove.None;
            }
            if (id == HarborCompanions.Luna)
                return CompanionTactics.Staff(distance, primary, secondary, crowded, actor.lastPrimary);
            var move = CompanionTactics.Shield(distance, radius, primary, secondary, crowded, guarding, actor.lastPrimary);
            if (move == CompanionMove.None && !guarding && actor.combatTarget != formationEnemy)
                target = BattleSlot(actor, feet, actor.castPoint) ?? target;
            return move;
        }

        static void StartMove(Actor actor, CompanionMove move, Vector2 pos)
        {
            actor.move = move;
            actor.combatState = CombatState.Windup;
            actor.stateTimer = CompanionTactics.Windup(actor.id, move);
            actor.flourish = CompanionFlourish.Play(InlandCombat.FxRoot, actor.id, pos + Vector2.up * .48f,
                actor.id == HarborCompanions.Luna ? actor.combatDir * .6f : actor.combatDir,
                CompanionTactics.Secondary(move) ? 1 : 0, move);
        }

        bool ConfirmMove(Actor actor, Vector2 pos, Vector2 feet, bool guarding)
        {
            int id = actor.id;
            if (actor.move == CompanionMove.Mend) return AimHeal(actor, pos, feet);
            float radius = Reach(id);
            float range = actor.move == CompanionMove.GroundSlam ? radius : HarborCompanions.Combat[id].engageRange;
            if (!AimAttack(actor, pos, feet, range, actor.move == CompanionMove.Moonfrost ? radius : 0,
                out float distance, out _)) return false;

            // A guard stays on the player's flank. Never follow a dash into
            // the traveler or spend a close pulse on an enemy who pulled away.
            if (actor.move == CompanionMove.ShieldDrive && (guarding || distance < .92f))
                actor.move = CompanionMove.ShieldLift;
            if (id == HarborCompanions.Aria)
                actor.move = distance <= radius ? CompanionMove.BellSweep : CompanionMove.BellEcho;
            if (actor.flourish) actor.flourish.Aim(actor.move, actor.combatDir);
            return true;
        }

        void Release(Actor actor, Vector2 pos, Vector2 feet)
        {
            int id = actor.id;
            var spec = HarborCompanions.Combat[id];
            var progress = HarborGame.Instance.Progress;
            int level = progress.CompanionLevel(id);
            int slot = CompanionTactics.Secondary(actor.move) ? 1 : 0;
            int rank = progress.CompanionRank(id, slot);
            actor.combatState = CombatState.Active;
            actor.stateTimer = spec.active;
            actor.flourish = null;
            if (slot == 0) actor.lastPrimary = actor.move;
            readyAt[id, slot] = Time.time + spec.active + spec.recover +
                (slot == 1 ? HarborCompanions.SecondaryCooldown : HarborCompanions.ActionCooldown(id, level));
            CompanionCast.Sound(id * 3 + slot, rank);
            switch (actor.move)
            {
                case CompanionMove.GroundSlam:
                    HarborCompanionCombat.ExecutePulse(pos + Vector2.up * .25f, false, rank);
                    break;
                case CompanionMove.Moonfrost:
                    HarborCompanionCombat.ExecutePulse(actor.castPoint, true, rank);
                    break;
                case CompanionMove.ShieldDrive:
                case CompanionMove.ShieldLift:
                    HarborCompanionCombat.ExecuteKaelBash(pos, actor.combatDir, level, sound, rank);
                    break;
                case CompanionMove.StarShot:
                case CompanionMove.VaultShot:
                    HarborCompanionCombat.ExecuteLunaCast(pos, actor.combatDir, actor.combatTarget, level, sound, rank);
                    break;
                default:
                    HarborCompanionCombat.ExecuteAriaChime(pos, feet, actor.move, actor.combatTarget, actor.castPoint, sound, rank);
                    break;
            }
        }

        // Return true while the attack owns movement. Recovery can blend back
        // into walking. Only Release spends a cooldown or resolves a hit.
        bool StepCombat(Actor actor, Vector2 pos, Vector2 feet, bool guarding, float dt,
            ref Vector2 target, out Vector2 velocity)
        {
            velocity = Vector2.zero;
            if (actor.combatState == CombatState.None)
            {
                var move = ChooseMove(actor, pos, feet, guarding, ref target);
                if (move == CompanionMove.None) return false;
                StartMove(actor, move, pos);
                return true;
            }
            actor.stateTimer -= dt;
            if (actor.combatState == CombatState.Windup)
            {
                if (actor.id == HarborCompanions.Aria && actor.move != CompanionMove.Mend &&
                    Time.time >= readyAt[actor.id, 0] && AimHeal(actor, pos, feet))
                {
                    float left = actor.stateTimer;
                    StopMove(actor);
                    StartMove(actor, CompanionMove.Mend, pos);
                    actor.stateTimer = left;
                }
                if (actor.stateTimer > 0) return true;
                if (!ConfirmMove(actor, pos, feet, guarding))
                {
                    StopMove(actor);
                    actor.nextDecision = Time.time + .08f;
                    return false;
                }
                Release(actor, pos, feet);
                if (actor.move == CompanionMove.ShieldDrive) velocity = actor.combatDir * 5.2f;
                return true;
            }
            if (actor.combatState == CombatState.Active)
            {
                var spec = HarborCompanions.Combat[actor.id];
                if (actor.move == CompanionMove.ShieldDrive && !guarding)
                    velocity = actor.combatDir * (4.6f * Mathf.Clamp01(actor.stateTimer / spec.active));
                if (actor.stateTimer <= 0)
                {
                    actor.combatState = CombatState.Recover;
                    actor.stateTimer = spec.recover;
                }
                return true;
            }
            if (actor.stateTimer <= 0) StopMove(actor);
            return false;
        }
    }
}
