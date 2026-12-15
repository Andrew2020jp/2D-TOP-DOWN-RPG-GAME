using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborParty
    {
        float coverReady, nextThreat, quietCheck, lastClash, settleAt, nextRemark;
        bool engaged, danger;
        Component threat;
        Vector2 guardDirection;
        int speaker;
        readonly float[] castingUntil = new float[HarborCompanions.Count];

        internal static void CastStarted(int id)
        {
            var party = Active;
            if (party) party.castingUntil[id] = Time.time + .72f;
        }

        // Re-evaluate while particles are alive: another caster may join mid-effect.
        internal static float EffectOpacity
        {
            get
            {
                var game = HarborGame.Instance;
                if (!game) return 1;
                var party = Active;
                int count = 0;
                if (party)
                    foreach (float until in party.castingUntil)
                        if (until > Time.time) count++;
                if (game.FightingBoss) return count >= 2 ? .32f : .57f;
                return count >= 3 ? .55f : count == 2 ? .78f : 1;
            }
        }

        static bool Critical(PlayerHealth life) => life && !life.isDead && life.Life * 3 <= life.MaxLife;

        internal static void Clash()
        {
            var party = Active;
            if (!party) return;
            party.engaged = true;
            party.lastClash = Time.time;
            party.settleAt = float.NegativeInfinity;
        }

        void ResetMood()
        {
            danger = engaged = false;
            threat = null;
            System.Array.Clear(castingUntil,0,castingUntil.Length);
            nextThreat = quietCheck = 0;
            settleAt = float.NegativeInfinity;
        }

        void CheckSurroundings(HarborGame game, Vector2 feet, bool canFight)
        {
            if (Time.time < quietCheck) return;
            quietCheck = Time.time + .25f;
            danger = canFight && (game.FightingBoss || HarborEncounterSafety.EnemiesNearby(feet, 7.8f));
            if (!engaged || danger || Time.time-lastClash < 1.4f) return;
            engaged = false;
            if (!canFight || regrouping || Time.time-lastClash > 12f) return;
            settleAt = Time.time;
            if (Time.time < nextRemark) return;
            for (int n=0; n<3; n++)
            {
                int id = (speaker+n)%3;
                if (!game.Progress.FightingFit(id)) continue;
                if (game.Interface.AfterFight(id))
                {
                    nextRemark = Time.time+38f;
                    speaker = (id+1)%3;
                }
                break;
            }
        }

        // Approach the exposed side without chasing a target away from the hero.
        // Continue to use ordinary movement, separation and corridor yielding.
        void GuardHero(Actor actor, Vector2 feet, ref Vector2 target)
        {
            if (Time.time >= nextThreat)
            {
                nextThreat = Time.time + .16f;
                if (HarborCompanionCombat.FindTarget(feet,feet,7.5f,7.5f,true,
                    out threat,out var point,locked:threat))
                    guardDirection = (point-feet).normalized;
            }
            if (!HarborCompanionCombat.IsValidHostile(threat)) return;
            // Walk around the hero rather than steering straight through their collider.
            Vector2 radial = actor.rb.position - feet;
            Vector2 direction = guardDirection;
            if (direction.sqrMagnitude < .01f) direction = Vector2.right;
            if (radial.sqrMagnitude > .01f)
            {
                float turn = Vector2.SignedAngle(radial,direction);
                if (Mathf.Abs(turn) > 165f) turn = 180f;
                direction = Quaternion.Euler(0,0,Mathf.Clamp(turn,-50f,50f)) * radial.normalized;
            }
            Vector2 desired = feet + direction*1.12f;
            if (InlandCombat.Clear(desired + Vector2.up*BodyRadius,BodyRadius,actor.root) &&
                InlandCombat.LineOfSight(actor.rb.position,desired,actor.root))
                target = desired;
            actor.covering = radial.sqrMagnitude >= .55f*.55f && radial.sqrMagnitude <= 1.65f*1.65f &&
                InlandCombat.LineOfSight(feet,actor.rb.position,actor.root);
        }

        internal static bool CoverHero(PlayerHealth life)
        {
            var party = Active;
            if (!party || !Critical(life) || Time.time < party.coverReady || party.regrouping ||
                !HarborGame.Instance.Progress.FightingFit(HarborCompanions.Kael)) return false;
            foreach (var actor in party.actors)
            {
                if (actor.id != HarborCompanions.Kael || !actor.covering ||
                    (actor.rb.position-party.HeroFeet).sqrMagnitude > 1.65f*1.65f) continue;
                party.coverReady = Time.time + 12;
                actor.braceUntil = Time.time + .31f;
                var point = actor.rb.position + Vector2.up*.52f;
                InlandFade.Create(InlandCombat.FxRoot,BossArt.FineRing,point,Vector3.one*.5f,
                    Vector3.one*1.42f,CompanionFlourish.Gold,.83f,.31f,9);
                InlandCombat.Play("buckler",.42f);
                Clash();
                return true;
            }
            return false;
        }

        void RestPose(Actor actor, bool busy)
        {
            float now = Time.time;
            if (busy || danger || engaged || actor.gait.Walking || actor.covering ||
                !HarborGame.Instance.Progress.FightingFit(actor.id))
            {
                actor.stillSince = now;
                return;
            }
            float age = now - settleAt - .1f*actor.id;
            if (age >= 0 && age < 1.26f)
            {
                var frames = actor.attackFrames;
                actor.body.sprite = age < .24f && frames.Length >= 6
                    ? frames[age < .11f ? 4 : 5] : CompanionMotion.Rest(actor.id,3);
                actor.stillSince = now;
                return;
            }
            float idle = now-actor.stillSince-3.2f-actor.id*1.94f;
            if (idle < 0) return;
            var pose = CompanionMotion.Idle(actor.id,Mathf.Repeat(idle,10.5f+actor.id*.75f));
            if (pose) actor.body.sprite = pose;
        }
    }
}
