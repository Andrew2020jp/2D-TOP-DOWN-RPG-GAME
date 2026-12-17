using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborParty
    {
        Actor responder;
        Component counterTarget;
        int answeredCounter;
        float followAt, followReady;

        static Vector2 CastOrigin(int id, Vector2 pos) => pos + Vector2.up *
            (id == HarborCompanions.Aria ? .38f : id == HarborCompanions.Luna ? .36f : .25f);

        static float Leash(int id) => HarborCompanions.Combat[id].detectRange + (id == HarborCompanions.Luna ? 1 : 0);

        // Called only for actual counter damage. The close hit and travelling
        // crescent share a serial, even if either one hits several enemies.
        internal static void CounterLanded(Component target, int serial)
        {
            var party = Active;
            var defense = HeroDefense.Instance;
            if (!party || !defense || serial <= 0 || serial != defense.Counters ||
                party.answeredCounter == serial || Time.time < party.followReady || party.responder != null ||
                party.regrouping || HarborWorld.Solo || HarborGame.Instance.InBeginning ||
                !HarborCompanionCombat.CanAttack(target)) return;

            float nearest = float.PositiveInfinity;
            Vector2 feet = party.HeroFeet;
            foreach (var actor in party.actors)
            {
                if (!party.CanRespond(actor) || actor.combatState != CombatState.None) continue;
                int id = actor.id;
                Vector2 from = CastOrigin(id, actor.rb.position);
                if (!HarborCompanionCombat.Aim(id, from, feet, HarborCompanions.Combat[id].engageRange,
                    Leash(id), 0, target, null, out var hit, out var contact, out _) || hit != target) continue;
                float d = (contact - from).sqrMagnitude;
                if (d >= nearest) continue;
                nearest = d;
                party.responder = actor;
            }
            if (party.responder == null) return;
            party.answeredCounter = serial;
            party.counterTarget = target;
            party.followAt = Time.time + CompanionTactics.FollowDelay;
        }

        bool CanRespond(Actor actor)
        {
            if (!Present(actor) || actor.grounded || Time.time < actor.hurtUntil || Time.time < actor.stepUntil)
                return false;
            int id = actor.id;
            int slot = CompanionTactics.Secondary(CompanionTactics.FollowUp(id)) ? 1 : 0;
            if (Time.time < readyAt[id,slot]) return false;
            var life = PlayerHealth.Instance;
            if (id == HarborCompanions.Kael && Critical(life)) return false;
            if (id != HarborCompanions.Aria) return true;
            float healIn = readyAt[id,0] - Time.time;
            return !(Critical(life) && healIn < .6f) &&
                (healIn > 0 || life.Life >= life.MaxLife && WoundedAlly() == null);
        }

        void DropResponse()
        {
            responder = null;
            counterTarget = null;
        }

        void StopMove(Actor actor)
        {
            if (actor == responder) DropResponse();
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
            Vector2 from = CastOrigin(id, pos);
            // Let the responder take the next swing. Other allies can start on
            // a different enemy, heal or finish attacks they already committed.
            bool responding = actor == responder;
            Component defer = !responding && actor.combatState == CombatState.None ? counterTarget : null;
            bool found = HarborCompanionCombat.Aim(id, from, feet, range, Leash(id), area,
                responding ? counterTarget : marked, actor.focus, out actor.combatTarget, out actor.castPoint,
                out crowded, defer);
            distance = float.PositiveInfinity;
            if (responding && actor.combatTarget != counterTarget) return false;
            actor.focus = actor.combatTarget;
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
            var spec = HarborCompanions.Combat[id];
            if (actor == responder)
            {
                if (CanRespond(actor) && HarborCompanionCombat.CanAttack(counterTarget))
                {
                    var response = CompanionTactics.FollowUp(id);
                    if (Time.time + CompanionTactics.Windup(id, response) < followAt) return CompanionMove.None;
                    if (AimAttack(actor, pos, feet, spec.engageRange, 0, out _, out _)) return response;
                }
                DropResponse();
            }
            float primaryIn = readyAt[id, 0] - Time.time;
            bool primary = primaryIn <= 0, secondary = Time.time >= readyAt[id, 1];
            if (!primary && !secondary || guarding && !actor.covering) return CompanionMove.None;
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
            var move = id == HarborCompanions.Luna
                ? CompanionTactics.Staff(distance, primary, secondary, crowded, actor.lastPrimary)
                : CompanionTactics.Shield(distance, radius, primary, secondary, crowded, guarding, actor.lastPrimary);
            if (move is CompanionMove.GroundSlam or CompanionMove.Moonfrost &&
                HeroDefense.Instance && HeroDefense.Instance.HoldAreaAttack) return CompanionMove.None;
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
            if (actor == responder && !CanRespond(actor)) return false;
            float radius = Reach(id);
            float range = actor.move == CompanionMove.GroundSlam ? radius : HarborCompanions.Combat[id].engageRange;
            if (!AimAttack(actor, pos, feet, range, actor.move == CompanionMove.Moonfrost ? radius : 0,
                out float distance, out _)) return false;

            // A guard stays on the player's flank. Never follow a dash into
            // the traveler or spend a close pulse on an enemy who pulled away.
            if (actor.move == CompanionMove.ShieldDrive && (guarding || distance < .92f))
                actor.move = CompanionMove.ShieldLift;
            if (id == HarborCompanions.Aria && actor != responder)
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
            if (actor == responder)
            {
                // One existing attack, with its usual rank, damage and cooldown.
                followReady = Time.time + CompanionTactics.FollowCooldown;
                DropResponse();
                InlandFade.Companion(InlandCombat.FxRoot, BossArt.FineRing, pos + Vector2.up * .46f,
                    Vector3.one * .38f, Vector3.one * 1.36f, CompanionFlourish.Gold,
                    HarborSettings.Flashes ? .72f : .4f, .24f, 9);
            }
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
                    var life = PlayerHealth.Instance;
                    int before = actor.move == CompanionMove.Mend && Critical(life) ? life.Life : -1;
                    HarborCompanionCombat.ExecuteAriaChime(pos, feet, actor.move, actor.combatTarget, actor.castPoint, sound, rank);
                    if (before >= 0 && life.Life > before) NoteRescue(actor);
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
