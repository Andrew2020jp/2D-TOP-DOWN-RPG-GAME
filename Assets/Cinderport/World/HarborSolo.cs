using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborWorld
    {
        // Keep the movement collider and camera target. The trial owns all temporary stats.
        internal static HarborWorld Solo => Current && Current.soloBody ? Current : null;
        internal int SoloId => Floor / 4;
        internal int SoloLife { get; private set; }
        internal int SoloMax => 14 + HarborGame.Instance.Progress.TrialLevel(SoloId) + (SoloId == 0 ? 5 : 0)
            + (HarborGame.Instance.Progress.Promise(SoloId)==1 ? 4 : 0);
        internal readonly float[] SoloReady = new float[2];
        SpriteRenderer soloBody, traveler;
        CompanionGait soloGait;
        CompanionMotion soloMotion;
        float fallAt;
        Sprite[] soloWalk, soloStrike;
        Vector2 lastSoloPosition;
        float swingUntil, nextSwing, hurtUntil, soloPassiveReady;
        bool facingLeft;
        Vector2 bashDirection;
        int poseSlot, poseRank;
        HarborParty restingParty;
        AudioSource soloSound;
        float soloStride, soloSwingLength;
        int rescueWave;
        internal SpriteRenderer SoloSprite => soloBody;
        internal string SoloTask => SoloId == 0 ? "Protect the ferry crew" : SoloId == 1 ? "Trace the stars" : "Treat the patient";
        internal bool Rescuing => rescueWave > 0;

        internal void ApplyPromise(int choice)
        {
            if (choice==1) SoloLife=Mathf.Min(SoloMax,SoloLife+4);
        }

        void BeginSolo()
        {
            restingParty = HarborGame.Instance.Party;
            if (restingParty) restingParty.gameObject.SetActive(false);
            traveler = player.GetComponent<SpriteRenderer>();
            traveler.forceRenderingOff = true;
            soloSound = depthRoot.AddComponent<AudioSource>();
            soloSound.playOnAwake = false;
            soloWalk = HarborParty.LoadFrames(SoloId);
            soloStrike = HarborParty.LoadAttackFrames(SoloId);
            soloBody = BossArt.NewSprite(depthRoot.transform, HarborCompanions.All[SoloId].name,
                soloWalk[0], Color.white, traveler.sortingOrder);
            soloBody.sharedMaterial = traveler.sharedMaterial;
            soloBody.sortingLayerID = traveler.sortingLayerID;
            lastSoloPosition = player.position;
            soloStride = 0;
            soloGait = default;
            SoloLife = SoloMax;
            soloMotion = new CompanionMotion(SoloMax);
            SoloReady[0] = SoloReady[1] = swingUntil = nextSwing = hurtUntil = soloPassiveReady = 0;
            UpdateSolo();
        }

        void EndSolo()
        {
            if (traveler) traveler.forceRenderingOff = false;
            if (restingParty) restingParty.gameObject.SetActive(true);
            traveler = soloBody = null;
            restingParty = null;
            rescueWave = 0;
        }

        void UpdateSolo()
        {
            Vector2 pos = player.position;
            if(Maze!=null) Drift(pos);
            Vector2 step = pos - lastSoloPosition;
            lastSoloPosition = pos;
            float distance = step.magnitude;
            Vector2 facing = HeroTargetLock.TryDirection(pos, out var locked) ? locked : step;
            soloGait.Advance(facing.x, facing.y, distance, Time.time);
            if (SoloLife<=0 || HarborGame.Blocked || distance>1 || (HeroDefense.Instance && HeroDefense.Instance.Rolling))
                soloStride = 0;
            else if ((soloStride += distance) >= .92f)
            {
                soloStride -= .92f;
                HarborFootfalls.CompanionStep(soloSound,SoloId);
            }
            soloBody.transform.position = pos + Vector2.down * .44f;
            soloBody.enabled = traveler.enabled;
            soloBody.sortingOrder = traveler.sortingOrder;
            bool striking = SoloLife > 0 && Time.time < swingUntil && soloStrike.Length >= 3;
            float strikePhase = striking ? Mathf.Clamp01(1 - (swingUntil-Time.time)/soloSwingLength) : 0;
            if (striking && SoloId == HarborCompanions.Kael)
                soloBody.transform.position += (Vector3)(bashDirection * CompanionFlourish.Dash(.3f * strikePhase));
            if (striking && poseSlot >= 0)
                soloBody.transform.position += (Vector3)CompanionSkillFx.Pose(SoloId * 3 + poseSlot, poseRank,
                    3 * strikePhase, bashDirection);
            soloBody.sprite = striking ? CompanionMotion.Cast(SoloId, soloStrike, poseRank, poseSlot, 3*strikePhase)
                : soloWalk[soloGait.Frame % soloWalk.Length];
            soloBody.flipX = striking ? facingLeft : soloGait.FlipX;
            // Match the defeat menu's real-time delay even at a fixed capture frame rate.
            float elapsed = SoloLife == 0 ? Time.realtimeSinceStartup - fallAt : 0;
            soloBody.transform.position += (Vector3)soloMotion.React(soloBody, SoloId, SoloLife, SoloMax,
                soloGait.Walking, striking, Time.time + elapsed);
            bool flash = SoloLife == 0 ? elapsed < .12f : Time.time < hurtUntil - .38f;
            soloBody.color = HarborSettings.Flashes && flash ? new Color(1,.55f,.55f) : Color.white;
        }

        internal void SoloHurt(int damage)
        {
            if (SoloLife == 0 || Time.time < hurtUntil || damage <= 0) return;
            hurtUntil = Time.time + .65f;
            SoloLife = Mathf.Max(0, SoloLife - damage);
            if (SoloLife > 0) { CombatJuice.HitPlayer(player.position,damage); return; }
            fallAt = Time.realtimeSinceStartup;
            HarborGame.Instance.Interface.TrialFall(this);
        }

        // slot -1 is the basic attack. Slot 2 is always passive.
        internal bool CanSoloSwing => Time.time >= nextSwing;

        internal void SoloCast(int slot, bool heavy = false)
        {
            if (!InlandCombat.CanAct || slot < -1 || slot > 1 || Time.time < nextSwing ||
                (slot >= 0 && Time.time < SoloReady[slot])) return;
            var game = HarborGame.Instance;
            var p = game.Progress;
            int id = SoloId, level = p.TrialLevel(id), passive = Mathf.Max(1,p.CompanionRank(id,2));
            int rank = slot < 0 ? 0 : Mathf.Max(1,p.CompanionRank(id,slot));
            bool heal = id == 2 && slot == 0;
            bool aid = heal && Rescuing && Vector2.Distance(player.position,DepthPoint(2)) < 2.5f;
            float range = slot == 1 ? 4.4f : id == 0 ? (slot == 0 ? 3 : 2.1f) : id == 1 ? 7.8f : 5;
            Vector2 at = player.position;
            WayfarerEnemy nearest = null;
            float distance = range;
            var enemies = depthRoot.GetComponentsInChildren<WayfarerEnemy>();
            var focus = HeroTargetLock.Target;
            foreach (var foe in enemies)
            {
                if (focus && foe != focus) continue;
                float d = Vector2.Distance(at,foe.transform.position);
                if (d > distance || !ArmoryStrike.Visible(at,foe.GetComponent<Collider2D>(),foe)) continue;
                nearest = foe;
                distance = d;
            }
            if (heal && !aid && SoloLife == SoloMax) { game.Notify("Already at full health."); return; }
            if (!heal && !nearest && slot >= 0) { game.Notify("Move closer to a spirit."); return; }
            if (heavy)
            {
                if (!Stamina.Instance || !Stamina.Instance.Spend(HarborArmory.HeavyCost(HarborArmory.Energy(HarborArmory.Sword,0))))
                {
                    game.Notify("Recover stamina before a heavy attack.");
                    return;
                }
                if (HeroDefense.Instance) HeroDefense.Instance.CommitHeavySwing();
            }
            if (slot >= 0) SoloReady[slot] = Time.time + (slot == 1 ? 6 : heal ? 5 : 2.8f)
                - (id == 1 ? .3f * passive : 0);
            nextSwing = Time.time + (heavy ? .78f : id == 0 ? .43f : .52f);
            soloSwingLength = heavy ? .42f : .3f;
            swingUntil = Time.time + soloSwingLength;
            facingLeft = nearest ? nearest.transform.position.x < at.x : soloGait.FlipX;
            // Solo trials use the same three icons, but give different benefits.
            bool bonus = id == HarborCompanions.Luna && slot >= 0 ||
                         heal && SoloLife + 3 + rank < SoloMax;
            if (nearest && id == HarborCompanions.Kael && Stamina.Instance)
            {
                bonus = Stamina.Instance.CurrentStamina < Stamina.Instance.MaxStamina;
                Stamina.Instance.RefreshStamina(2 * passive);
            }
            if (bonus && passive > 0 && Time.time >= soloPassiveReady)
            {
                soloPassiveReady = Time.time + 3f;
                CompanionSkillFx.Play(soloBody.transform, id * 3 + 2, passive, at + Vector2.up * .62f);
            }
            poseSlot = slot;
            poseRank = rank;
            SoloFeedback(at,nearest,slot,heal);
            if (heal)
            {
                int before=SoloLife;
                SoloLife = Mathf.Min(SoloMax,SoloLife + 3 + rank + passive);
                if(SoloLife>before) CombatJuice.Heal(at,SoloLife-before);
                if (aid) AdvanceRescue();
                return;
            }
            int power = (slot < 0 ? 4 : slot == 0 ? 9 : 13) + level/3 + rank*2 + (p.HasCompanionRelic(id) ? 2 : 0) + (p.WonDepth(id) ? 1 : 0);
            if (heavy) power = HarborArmory.HeavyDamage(power);
            if (slot>=0 && p.Promise(id)==2) power+=2;
            if (id == 1 && slot == 0)
            {
                Vector2 dir = ((Vector2)nearest.transform.position-at).normalized;
                var bolt = CompanionStarBolt.Launch(at,dir,nearest,power,HarborCompanions.BoltSpeed(level),rank);
                bolt.PlayerCast = true;
                bolt.transform.SetParent(depthRoot.transform,true);
                return;
            }
            var kind = heavy ? HitKind.Slam : slot < 0 ? HitKind.Normal : id == 1 ? HitKind.Frost : HitKind.Slam;
            foreach (var foe in enemies)
            {
                if (foe != nearest && (slot != 1 || Vector2.Distance(at,foe.transform.position)>range ||
                    !ArmoryStrike.Visible(at,foe.GetComponent<Collider2D>(),foe))) continue;
                ArmoryStrike.Apply(foe,power,kind,0);
                if (HarborGame.Blocked) break;
            }
        }

        void SoloFeedback(Vector2 at,WayfarerEnemy target,int slot,bool heal)
        {
            int id=SoloId;
            var root=depthRoot.transform;
            Vector2 hit=target && !heal ? (Vector2)target.transform.position : at;
            if(!target && slot<0) hit+=Vector2.right*(facingLeft?-1:1)*(id==0?1:1.6f);
            Vector2 dir=(hit-at).normalized;
            if(dir==Vector2.zero) dir=facingLeft?Vector2.left:Vector2.right;
            bashDirection=dir;
            Vector2 path=id==1 && slot==0 ? dir*.6f : hit-at;
            CompanionFlourish.Play(root,id,at,path.sqrMagnitude>.001f?path:dir,slot);
            if (slot >= 0 && !(id == 1 && slot == 0))
                CompanionSkillFx.Play(root, id * 3 + slot, poseRank, slot == 1 || heal ? at : at + dir*.72f,
                    slot == 1 ? 4.4f : 1f, dir);
            if (slot >= 0)
            {
                CompanionCast.Sound(id*3+slot,poseRank);
                if (id == HarborCompanions.Kael)
                    CompanionCast.Impact(root,at-Vector2.up*.4f,slot==1);
                if (heal) CompanionCast.Heal(root,at + dir*.45f,player,at,poseRank);
            }
            var color=Lamps[id];
            float angle=Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg;
            string cue=id==0 ? "buckler" : id==1 ? "starlight" : "handbell";
            soloSound.pitch=slot<0 ? 1.13f : slot==0 ? 1 : .82f;
            soloSound.PlayOneShot(BossArt.Synth(cue),slot<0?.22f:.42f);
            if(slot==1 || heal)
            {
                int count=id==0?8:id==1?6:3;
                for(int i=0;i<count;i++)
                {
                    float theta=i*360f/count;
                    var rot=Quaternion.Euler(0,0,theta);
                    Vector2 axis=rot*Vector3.right;
                    if(id==2)
                        InlandFade.Companion(root,BossArt.FineRing,at,Vector3.one*(.3f+i*.4f),
                            Vector3.one*((heal?3.6f:8.8f)-i*1.4f),color,.73f,.46f+i*.06f,11);
                    else
                        InlandFade.Companion(root,BossArt.Square,at+axis*.65f,new Vector3(.12f,.11f,1),
                            new Vector3(id==0?3:2,.025f,1),color,.87f,.24f,11,rotation:rot);
                }
                if(id!=2) InlandFade.Companion(root,BossArt.Ring,at,Vector3.one*.5f,Vector3.one*8.8f,color,.65f,.35f,11);
            }
            else if(id==0)
            {
                InlandFade.Companion(root,BossArt.Ring,at+dir*.72f,new Vector3(.18f,.52f,1),
                    new Vector3(.68f,1.68f,1),color,.9f,.19f,10,rotation:Quaternion.Euler(0,0,angle));
            }
            else if(slot<0)
            {
                InlandFade.Companion(root,BossArt.Square,(at+hit)*.5f,new Vector3((hit-at).magnitude,.08f,1),
                    new Vector3((hit-at).magnitude,.01f,1),color,.84f,.14f,10,rotation:Quaternion.Euler(0,0,angle));
            }
            if(id==1 && slot==0) return; // The bolt owns its impact.
            CompanionCast.Burst(root,hit,color,Color.white,slot<0?5:12,.8f,3,.05f,.14f,.29f,order:11);
        }

        void AdvanceRescue()
        {
            if (!InDepth || DepthChecked(2)) return;
            var game = HarborGame.Instance;
            if (++rescueWave > 2)
            {
                rescueWave = 0;
                DepthSolved(2);
                return;
            }
            var at = DepthPoint(2);
            if (SoloId == 2)
            {
                game.Notify(rescueWave == 1 ? "Stay by the patient. Cast Mending Chime twice." : "The fever is fading. Ring once more.");
                return;
            }
            var guard = new GameObject("Boarding spirit");
            guard.transform.SetParent(depthRoot.transform,false);
            var raider = guard.AddComponent<WayfarerEnemy>();
            int cell = Maze.sites[2];
            foreach (int offset in new[]{1,-1,Maze.width,-Maze.width})
                if (Maze.path[cell+offset]) { at = Cell(cell+offset); break; }
            raider.BeginKeeper(Floor,at,player,AdvanceRescue,true);
            game.Notify("Guard the ferry crew    /    Wave "+rescueWave+" of 2");
        }
    }
}
