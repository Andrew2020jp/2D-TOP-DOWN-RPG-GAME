using UnityEngine;

namespace Cinderport
{
    // Same contact and hit dispatch as route keepers. The crab charges a marked
    // lane, the moth alternates target blasts with a close-in safe zone.
    public sealed partial class WayfarerEnemy
    {
        System.Action<int> defeated;
        internal const float CopperSize = 3.6f;
        int guardian, cast, coast=-1;
        bool sanctuary, charge, seaActor;
        SpriteRenderer safeRing;
        float duration;

        internal bool ChapterBoss => trial >= 0 || (guardian < 2 && defeated != null);
        internal int EncounterId => coast >= 0 ? HarborAftermath.CoastOffset + coast :
            trial >= 0 ? HarborAftermath.TrialOffset + trial : HarborAftermath.SecretOffset + guardian;
        internal string EncounterName => coast>=0 ? HarborWorld.CoastBosses[coast] : trial >= 0 ? HarborDepths.Bosses[trial] : HarborWorld.Guardians[guardian];
        internal int EncounterPhase => trial >= 0 ? TrialPhase : health * 2 <= maximum ? 2 : 1;
        internal int MaxHealth => maximum;
        internal bool OpenToCounter { get; private set; }
        internal BossGuard Guard { get; private set; }
        internal string AttackCue
        {
            get
            {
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
            if (ChapterBoss) Guard = new BossGuard();
            maximum=health=foe==0?280:foe==1?360:65;
            hue=foe==0 ? new Color(1,.55f,.23f) : new Color(.68f,.47f,1);
            if(foe<2)
            {
                maximum=health=HarborGame.Instance.Progress.BossHealth(maximum);
                body.sprite=HarborArt.Full(foe==0?"CopperHeart":"MoonEater");
                float size = foe==0 ? CopperSize : 2.75f;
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
                    transform.position=Vector2.MoveTowards(at,p,dt*speed*(furious?2.9f:2));
                ready-=dt;
                if(ready>0) return;
                cast++;
                sanctuary=guardian==1 && cast%2==0;
                charge=coast==0 ? cast%3==0 : coast==1 ? cast%3!=0 :
                    coast==2 ? cast%4==3 : guardian==0 && cast%2==1;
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
                voice.PlayOneShot(BossArt.Synth("blip"),.35f);
            }
            windup-=dt;
            float urgency=Mathf.Clamp01(1-windup/duration);
            warning.color=InlandCombat.A(hue,.25f+.34f*urgency);
            dial.color=InlandCombat.A(Color.Lerp(hue,Color.white,urgency*urgency),BossAccent.WarningOpacity(urgency));
            warning.transform.position=charge?(origin+impact)*.5f:impact;
            dial.transform.position=impact;
            dial.transform.localScale=Vector3.one*(radius*2*(sanctuary?1+windup/duration:Mathf.Max(0,windup/duration)));
            if (charge) transform.position=Vector2.Lerp(origin,impact,1-windup/.25f);
            if(windup>0) return;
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
