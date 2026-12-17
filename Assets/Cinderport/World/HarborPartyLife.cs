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

        internal static bool GiveCounterSpace => HeroDefense.Instance && HeroDefense.Instance.CounterCue && !HarborWorld.Solo;

        // Keep the player's guard chime, boss tells and music on their own sources.
        void MixCompanions()
        {
            float volume = GiveCounterSpace ? .3f : 1f;
            if (sound && sound.volume != volume) sound.volume = volume;
        }

        internal static void PlayCue(string kind, float volume, float pitch = 1f)
        {
            var party = Active;
            if (!party || !party.sound || HarborWorld.Solo)
            {
                InlandCombat.Play(kind, volume, pitch);
                return;
            }
            party.MixCompanions();
            party.sound.pitch = pitch;
            party.sound.PlayOneShot(BossArt.Synth(kind), volume);
        }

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
                float opacity = game.FightingBoss ? (count >= 2 ? .32f : .57f)
                    : count >= 3 ? .55f : count == 2 ? .78f : 1;
                return party && GiveCounterSpace ? opacity * .35f : opacity;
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

        Actor patient;
        float aidTime, victoryAt = float.NegativeInfinity;
        bool warned;
        internal void Celebrate() => victoryAt=Time.time;
        internal void CancelAid() { aidTime=0; patient=null; }

        internal string AidPrompt()
        {
            Actor next=null;
            float best=1.65f*1.65f;
            var p=HarborGame.Instance.Progress;
            foreach(var a in actors)
            {
                if(p.CompanionHp(a.id)>0 || !a.rb) continue;
                float d=(HeroFeet-a.rb.position).sqrMagnitude;
                if(d<best && InlandCombat.LineOfSight(HeroFeet,a.rb.position,a.root))
                {
                    best=d;
                    next=a;
                    if(a==patient) break;
                }
            }
            if(patient!=next) CancelAid();
            patient=next;
            if(next==null) return null;
            var defense=HeroDefense.Instance;
            if(!HarborSettings.UseHeld || (defense && defense.HoldsAttacks) ||
                (ActiveWeapon.Instance && ActiveWeapon.Instance.Striking) ||
                (playerController && playerController.MoveIntent.sqrMagnitude>.01f)) aidTime=0;
            else aidTime+=Time.deltaTime;
            int id=next.id;
            if(aidTime>=1.6f)
            {
                CombatJuice.Heal(next.rb.position+Vector2.up,p.HealCompanion(id,p.CompanionMaxHp(id)/3));
                InlandCombat.Play("chime",.34f);
                CancelAid();
                return null;
            }
            return "Hold [ "+HarborSettings.UseHint+" ]   Help "+HarborCompanions.All[id].name+
                " up   "+Mathf.FloorToInt(aidTime*100/1.6f)+"%";
        }

        void ResetMood()
        {
            CancelAid();
            ResetReactions();
            DropResponse();
            warned=false;
            victoryAt=float.NegativeInfinity;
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
            if(!Critical(PlayerHealth.Instance)) warned=false;
            else if(!warned && danger && game.Progress.FightingFit(1) && HarborSettings.ShowHints && !GiveCounterSpace)
            {
                warned=true;
                game.Interface.Notify("Luna   /   Get clear! You're hurt.");
            }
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
        bool GuardHero(Actor actor, Vector2 feet, ref Vector2 target)
        {
            if (Time.time >= nextThreat)
            {
                nextThreat = Time.time + .16f;
                if (HarborCompanionCombat.FindTarget(feet,feet,7.5f,7.5f,true,
                    out threat,out var point,locked:threat))
                    guardDirection = (point-feet).normalized;
            }
            if (!HarborCompanionCombat.IsValidHostile(threat)) return false;
            // Walk around the hero rather than steering straight through their collider.
            Vector2 radial = actor.rb.position - feet;
            Vector2 front = guardDirection.sqrMagnitude < .01f ? Vector2.right : guardDirection;
            Vector2 exit = playerController ? playerController.MoveIntent.normalized : Vector2.zero;
            Vector2 offset = Vector2.up * BodyRadius;
            Vector2 pos = actor.rb.position;
            target = pos;
            float best = float.PositiveInfinity;
            for (int i = 0; i < 5; i++)
            {
                float angle = ((i + 1) / 2) * (i % 2 == 0 ? 40f : -40f);
                Vector2 direction = Quaternion.Euler(0, 0, angle) * front;
                if (radial.sqrMagnitude > .01f)
                {
                    float turn = Vector2.SignedAngle(radial, direction);
                    direction = Quaternion.Euler(0, 0, Mathf.Clamp(turn, -50f, 50f)) * radial.normalized;
                }
                Vector2 desired = feet + direction * 1.12f;
                if (Vector2.Dot(exit, direction) > .65f || Exposed(desired) ||
                    Exposed((pos + desired) * .5f)) continue;
                float cost = 1f - Vector2.Dot(front, direction) + .1f * (desired - pos).sqrMagnitude;
                for (int j = 0; j < actors.Count; j++)
                    if (actors[j] != actor && (positions[j] - desired).sqrMagnitude < MinSeparation * MinSeparation)
                        cost += 3f;
                if (cost >= best || !InlandCombat.Clear(desired + offset, BodyRadius, actor.root) ||
                    InlandCombat.Sweep(pos + offset, desired + offset, BodyRadius, actor.root) != desired + offset)
                    continue;
                best = cost;
                target = desired;
            }
            actor.covering = radial.sqrMagnitude >= .55f*.55f && radial.sqrMagnitude <= 1.65f*1.65f &&
                InlandCombat.LineOfSight(feet,actor.rb.position,actor.root);
            return true;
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
                InlandFade.Companion(InlandCombat.FxRoot,BossArt.FineRing,point,Vector3.one*.5f,
                    Vector3.one*1.42f,CompanionFlourish.Gold,.83f,.31f,9);
                PlayCue("buckler",.42f);
                party.NoteCover(actor);
                Clash();
                return true;
            }
            return false;
        }

        void RestPose(Actor actor, bool busy)
        {
            float now = Time.time;
            var game=HarborGame.Instance;
            var life=PlayerHealth.Instance;
            if(!busy && game.Progress.FightingFit(actor.id))
            {
                float t=now-victoryAt-.14f*actor.id;
                if(life && life.isDead && !actor.gait.Walking)
                {
                    actor.body.flipX=HeroFeet.x<actor.rb.position.x;
                    actor.body.sprite=actor.id==2 ? CompanionMotion.Frame(2,1) : CompanionMotion.Rest(actor.id,3);
                    return;
                }
                if(!actor.gait.Walking && t>=0 && t<1.85f)
                {
                    actor.body.sprite=CompanionMotion.Rest(actor.id,actor.id==0 ? 2 : actor.id==1 ? 3 : 1);
                    if(actor.id==2) actor.body.flipX=t>.9f;
                    return;
                }
                if(!actor.gait.Walking && actor.id==2 && Critical(life))
                {
                    actor.body.sprite=CompanionMotion.Rest(2,2);
                    return;
                }
                if(!actor.gait.Walking && !danger && !engaged && game.World && game.Progress.Raining &&
                    !game.World.Inside && !game.World.IsSheltered && Mathf.Repeat(now+actor.id,7)<2.6f)
                {
                    actor.body.sprite=CompanionMotion.Rest(actor.id,actor.id==0 ? 2 : actor.id==1 ? 1 : 0);
                    return;
                }
            }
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
