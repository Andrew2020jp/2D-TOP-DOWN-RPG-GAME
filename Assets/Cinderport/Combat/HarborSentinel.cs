using UnityEngine;

namespace Cinderport
{
    // Same contact and hit dispatch as route keepers. The crab charges a marked
    // lane, the moth alternates target blasts with a close-in safe zone.
    public sealed partial class WayfarerEnemy
    {
        System.Action<int> defeated;
        public const float CopperSize = 3.6f, MoonSize = 2.75f;
        int guardian, cast, coast=-1;
        CapsuleCollider2D solidBody;
        bool rushStopped;

        internal bool IsFootprint(Collider2D shape) => shape == solidBody;

        // Once a rush meets the hero, do not jump to its old endpoint if the
        // hero steps aside a frame later. The next attack picks a new lane.
        void RushTo(Vector2 point)
        {
            if (!rushStopped) transform.position=BossBody.Advance(solidBody,point,out rushStopped);
        }
        bool sanctuary, charge, seaActor;
        SpriteRenderer safeRing;
        float duration;
        BossCast castArt;
        float recoil;
        Vector2 aim;
        static readonly Color[] CastColors={
            new Color(1,.57f,.2f), new Color(.87f,.6f,1), new Color(.38f,.92f,1), new Color(.77f,.58f,1),
            new Color(.58f,1,.49f), new Color(1,.72f,.18f), new Color(1,.89f,.66f), new Color(.43f,.8f,1)
        };

        void BeginCast()
        {
            int art=EncounterId-HarborAftermath.SecretOffset;
            if(castArt==null) castArt=new BossCast(transform,body);
            aim=(impact-origin).normalized;
            recoil=0;
            castArt.Begin(BossCast.Motif.Copper+art,duration,CastColors[art],aim);
        }

        void CastPose(float dt)
        {
            float progress=aiming ? Mathf.Clamp01(1-windup/duration) : 0;
            GuardianFrame(progress);
            if(castArt==null) return;
            bool rush=trial>=0?dash:charge;
            float prepare=aiming?Mathf.Sin(progress*Mathf.PI):0;
            float kick=0;
            if(!aiming && recoil>0)
            {
                float k=1-recoil/.32f;
                kick=Mathf.Sin(k*Mathf.PI)*(1-k);
                recoil=Mathf.Max(0,recoil-dt);
            }
            // The body leans back before a rush. Only the actual controller can
            // move the collision root, the marked lane or the safe circle.
            float lift=guardian==1 || trial==1 || coast==1 ? .32f : -.19f;
            body.transform.localPosition+=(Vector3)(Vector2.up*(lift*prepare-.17f*kick)
                +aim*((rush?-.29f:-.1f)*prepare+.31f*kick));
            body.transform.localRotation=Quaternion.Euler(0,0,aim.x*(prepare*10-kick*16));
            float squash=(lift>0?-.06f:.11f)*prepare-.075f*kick;
            body.transform.localScale=Vector3.Scale(restingScale,new Vector3(1+squash,1-squash,1));
            castArt.Tick(dt,aiming?(float?)windup:null);
        }

        void ReleaseCast()
        {
            recoil=.32f;
            castArt.Tick(Time.deltaTime,0);
            if((trial>=0?dash:charge) && HarborSettings.Flashes)
            {
                for(int i=1;i<=3;i++)
                {
                    var pos=Vector2.Lerp(origin,impact,i*.25f);
                    InlandFade.Create(transform,body.sprite,pos,restingScale,restingScale*.8f,
                        CastColors[EncounterId-HarborAftermath.SecretOffset],.1f+.045f*i,.12f+i*.05f,-8,body.flipX);
                }
            }
        }

        internal bool ChapterBoss => trial >= 0 || (guardian < 2 && defeated != null);
        internal int EncounterId => IsBellmaw ? HarborAftermath.Bellmaw : ferryArt ? HarborAftermath.Knight : coast >= 0 ? HarborAftermath.CoastOffset + coast :
            trial >= 0 ? HarborAftermath.TrialOffset + trial : HarborAftermath.SecretOffset + guardian;
        internal string EncounterName => IsBellmaw ? HarborWorld.WatchBoss : ferryArt ? HarborWorld.KnightTitle : coast>=0 ? HarborWorld.CoastBosses[coast] : trial >= 0 ? HarborDepths.Bosses[trial] : HarborWorld.Guardians[guardian];
        internal int EncounterPhase => IsBellmaw || trial >= 0 ? TrialPhase : health * 2 <= maximum ? 2 : 1;
        internal int MaxHealth => maximum;
        internal bool OpenToCounter { get; private set; }
        internal BossGuard Guard { get; private set; }
        internal string AttackCue
        {
            get
            {
                if (IsBellmaw) return WatchCue;
                if (ferryArt) return KnightCue;
                if (!aiming) return null;
                if (trial >= 0) return dash ? "Step out of the charge lane." : "Move clear of the marked ground.";
                if (sanctuary) return "Moonfall! Get inside the green ring.";
                return charge ? "Move sideways to dodge the charge." : "Step out of the impact ring.";
            }
        }

        internal void BeginGuardian(int foe,Vector2 room,Transform target,System.Action<int> finish)
        {
            guardian=foe;
            defeated=finish;
            Begin(foe==0?1:foe==1?2:foe,room,target,true);
            if (ChapterBoss)
            {
                Guard = new BossGuard();
                solidBody = BossBody.Attach(transform, EncounterId);
            }
            maximum=health=foe==0?280:foe==1?360:65;
            hue=foe==0 ? new Color(1,.55f,.23f) : new Color(.68f,.47f,1);
            if(foe<2)
            {
                maximum=health=HarborGame.Instance.Progress.BossHealth(maximum);
                body.sprite=HarborArt.Full(foe==0?"CopperHeart":"MoonEater");
                float size = foe==0 ? CopperSize : MoonSize;
                body.transform.localScale=Vector3.one*size;
                GetComponent<CircleCollider2D>().radius=size*.33f;
                life.gameObject.SetActive(false); // The encounter bar stays visible even off camera.
                if (foe==0)
                {
                    shade.transform.localPosition=Vector3.down*(size*.36f);
                    shade.transform.localScale=new Vector3(size*.82f,.54f,1);
                }
            }
            else body.transform.localScale=Vector3.one*1.6f;
            // A slam restores this scale when it interrupts a charge.
            restingScale=body.transform.localScale;
            safeRing=BossArt.NewSprite(transform,"Safe centre",BossArt.Ring,new Color(.25f,1,.84f),-26);
            safeRing.enabled=false;
            fill.color=dial.color=hue;
            warning.color=new Color(hue.r,hue.g,hue.b,.38f);
            SetLife();
        }

        internal void BeginShorePatrol(int zone,Vector2 at,Transform target)
        {
            BeginKeeper(zone+1,at,target,()=>HarborGame.AwardExperience(8),true);
            maximum=health=10+4*zone;
            body.sprite=HarborArt.SeaActor(zone,false);
            seaActor=true;
            SetLife();
        }

        internal void BeginCoastBoss(int zone,Vector2 at,Transform target,System.Action<int> won)
        {
            coast=zone;
            seaActor=true;
            BeginGuardian(zone==2?1:0,at,target,_=>won(zone));
            body.sprite=HarborArt.SeaActor(zone,true);
            body.transform.localScale=restingScale=Vector3.one*2.9f;
            shade.transform.localPosition=Vector3.down*1.05f;
            shade.transform.localScale=new Vector3(2.35f,.52f,1);
            GetComponent<CircleCollider2D>().radius=.95f;
            maximum=health=HarborGame.Instance.Progress.BossHealth(220+zone*42);
            SetLife();
        }

        void GuardianTick(float dt,Vector2 at,Vector2 p,float speed)
        {
            bool furious=EncounterPhase==2;
            bool major=guardian<2;
            if(!aiming)
            {
                if(ready<=.35f) OpenToCounter=false;
                safeRing.enabled=false;
                Vector2 delta=p-at;
                if(!OpenToCounter && delta.magnitude>(guardian==0 ? 2.05f : flowing ? 3.6f : 1.6f))
                    transform.position=BossBody.Advance(solidBody,Vector2.MoveTowards(at,p,dt*speed*(furious?2.9f:2)),out _);
                ready-=dt;
                if(ready>0) return;
                cast++;
                sanctuary=guardian==1 && cast%2==0;
                charge=coast==0 ? cast%3==0 : coast==1 ? cast%3!=0 :
                    coast==2 ? cast%4==3 : guardian==0 && cast%2==1;
                rushStopped=false;
                origin=transform.position;
                impact=sanctuary?origin:p;
                radius=sanctuary?2.55f:coast==0?2.38f:major?(furious?2.15f:1.78f):1.4f;
                duration=windup=sanctuary?1.65f:furious?.82f:major?1f:1.15f;
                warning.enabled=dial.enabled=aiming=true;
                safeRing.enabled=sanctuary;
                warning.sprite=sanctuary ? BossArt.Ring : charge ? BossArt.Square : BossArt.Disc;
                warning.transform.localScale=Vector3.one*radius*2;
                warning.transform.rotation=Quaternion.identity;
                if(charge)
                {
                    Vector2 lane=impact-origin;
                    warning.transform.localScale=new Vector3(lane.magnitude+1.5f,1.5f,1);
                    warning.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(lane.y,lane.x)*Mathf.Rad2Deg);
                }
                if(sanctuary)
                {
                    safeRing.transform.position=origin;
                    safeRing.transform.localScale=Vector3.one*radius*2;
                }
                if(major) BeginCast();
                else PrepareFieldMove();
                voice.PlayOneShot(BossArt.Synth("blip"),.35f);
            }
            windup-=dt;
            float urgency=Mathf.Clamp01(1-windup/duration);
            warning.color=InlandCombat.A(hue,.25f+.34f*urgency);
            dial.color=InlandCombat.A(Color.Lerp(hue,Color.white,urgency*urgency),BossAccent.WarningOpacity(urgency));
            warning.transform.position=charge?(origin+impact)*.5f:impact;
            dial.transform.position=impact;
            dial.transform.localScale=Vector3.one*(radius*2*(sanctuary?1+windup/duration:Mathf.Max(0,windup/duration)));
            if (charge) RushTo(Vector2.Lerp(origin,impact,1-windup/.25f));
            if(windup>0) return;
            if(major) ReleaseCast();
            else fieldRecovery=RecoveryTime;
            aiming=warning.enabled=dial.enabled=safeRing.enabled=false;
            voice.PlayOneShot(BossArt.Synth(flowing?"splash":"thud"),.5f);
            BossArt.Burst(transform.parent,impact,hue,Color.white,20,1,4,.08f,.14f,.4f,0,radius*.65f);
            bool InDanger(Vector2 at)
            {
                bool hit = Vector2.Distance(at,impact)<radius;
                if (charge)
                {
                    Vector2 lane=impact-origin;
                    float u=Vector2.Dot(at-origin,lane)/Mathf.Max(.01f,lane.sqrMagnitude);
                    hit=Vector2.Distance(at,origin+Mathf.Clamp01(u)*lane)<.75f;
                }
                return sanctuary ? !hit : hit;
            }
            int harm = major ? (furious ? 3 : 2) : 1;
            new HarborParty.Strike().Test(harm, InDanger);
            if (InDanger(p)) PlayerHealth.Instance.TakeDamage(harm,transform);
            // Chain a second marked attack, then leave a longer opening.
            OpenToCounter=major && (!furious || cast%2==0);
            ready=major ? (OpenToCounter ? Guard.Recovery(this,1.35f) : .24f) : furious ? .82f : 1.34f;
        }
    }
}
