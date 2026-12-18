using UnityEngine;

namespace Cinderport
{
    // B17 lives only on the north pool of Last Watch Atoll. The gold beat is
    // the same clock used by the damage test, including when a frame runs long.
    public sealed partial class WayfarerEnemy : ICompanionWarning
    {
        enum Toll { Peal, Breach, Sound, Undertow }
        static readonly Color BrassTone=new Color(1,.76f,.22f);
        static readonly Color Surf=new Color(.31f,.93f,.93f);
        static readonly Toll[][] Phrases={
            new[]{Toll.Peal,Toll.Breach,Toll.Sound},
            new[]{Toll.Breach,Toll.Peal,Toll.Undertow,Toll.Sound},
            new[]{Toll.Sound,Toll.Breach,Toll.Peal,Toll.Undertow,Toll.Breach}
        };
        internal bool IsBellmaw { get; private set; }
        Rect pool;
        Toll note;
        int phrase,verse,echoes;
        float watchTime;
        SpriteRenderer resonance, foam;
        GameObject tideGate;
        Sprite whaleRest, whaleRise, whaleCall;
        string WatchCue => !aiming ? (OpenToCounter ? "The chain is slack. Strike now!" : null) :
            note==Toll.Undertow ? "Undertow   /   Enter the mint circle" :
            note==Toll.Breach ? "Breach   /   Dodge across the wake" :
            note==Toll.Sound ? "A shadow below   /   Leave the pool mark" :
            "[ "+HarborSettings.GuardHint+" ]   Guard on gold"+(echoes>0?"   /   Two notes":"");

        internal void BeginBellmaw(Rect bounds,Transform target,System.Action<int> won)
        {
            IsBellmaw=true;
            pool=bounds;
            BeginGuardian(0,pool.center+Vector2.up*1.62f,target,won);
            maximum=health=HarborGame.Instance.Progress.BossHealth(HarborProgress.WatchHealth);
            SetLife();
            whaleRest=HarborArt.Full("Bellmaw");
            whaleRise=HarborArt.Full("BellmawRise");
            whaleCall=HarborArt.Full("BellmawCall");
            body.sprite=whaleRest;
            restingScale=body.transform.localScale=Vector3.one*4.1f;
            GetComponent<CircleCollider2D>().radius=1.34f;
            shade.transform.localPosition=Vector3.down*.97f;
            shade.transform.localScale=new Vector3(3.45f,.62f,1);
            hue=Surf;
            resonance=BossArt.NewSprite(transform,"Watch bell",BossArt.SoftDisc,BrassTone,-7);
            foam=BossArt.NewSprite(transform,"Wake",BossArt.FineRing,Surf,-9);
            // A visible, solid surge seals the only causeway while the bell is ringing.
            tideGate=new GameObject("Surge");
            tideGate.transform.SetParent(transform.parent,false);
            tideGate.transform.position=pool.center+Vector2.down*(pool.height*.5f+.87f);
            tideGate.AddComponent<BoxCollider2D>().size=new Vector2(5.7f,.54f);
            for(int i=-3;i<=3;i++)
            {
                var crest=BossArt.NewSprite(tideGate.transform,"Whitecap",HarborRebirthArt.ShipWake,Surf,-13);
                crest.transform.localPosition=Vector2.right*i*.78f;
                crest.transform.localScale=Vector3.one*.92f;
            }
            HarborParty.Warnings.Add(this);
            ready=1.05f;
            verse=1;
        }

        void EndWatch()
        {
            HarborParty.Warnings.Remove(this);
            if(tideGate) { tideGate.SetActive(false); Destroy(tideGate); }
            if(warning) warning.enabled=dial.enabled=safeRing.enabled=false;
        }

        Vector2 InPool(Vector2 at)=>new Vector2(Mathf.Clamp(at.x,pool.xMin+.7f,pool.xMax-.7f),
            Mathf.Clamp(at.y,pool.yMin+.5f,pool.yMax-.6f));

        void BeginToll(Vector2 target,bool answer)
        {
            origin=transform.position;
            rushStopped=false;
            aiming=true;
            OpenToCounter=false;
            if(!answer)
            {
                var line=Phrases[verse-1];
                note=line[phrase++%line.Length];
                echoes=verse>1 && note==Toll.Peal ? 1 : 0;
            }
            float pace=1-.09f*(verse-1);
            duration=windup=answer ? .87f : pace*(note==Toll.Undertow ? 1.64f : note==Toll.Breach ? 1.24f : 1.13f);
            radius=note==Toll.Sound ? 2.03f : note==Toll.Undertow ? 3.16f : note==Toll.Peal ? 4.35f : .9f;
            Vector2 dir=(target-origin).normalized;
            impact=note==Toll.Breach ? InPool(target+dir*1.58f) : note==Toll.Sound ? InPool(target) : origin;
            warning.enabled=dial.enabled=true;
            warning.transform.rotation=Quaternion.identity;
            warning.sprite=note==Toll.Breach?BossArt.Square:note==Toll.Undertow?BossArt.FineRing:BossArt.Disc;
            warning.transform.localScale=Vector3.one*(radius*2);
            safeRing.enabled=note==Toll.Undertow;
            safeRing.transform.localScale=Vector3.one*radius*2;
            if(note==Toll.Breach)
            {
                Vector2 lane=impact-origin;
                warning.transform.localScale=new Vector3(lane.magnitude+radius*2,radius*2,1);
                warning.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(lane.y,lane.x)*Mathf.Rad2Deg);
            }
            body.flipX=target.x>origin.x;
            voice.PlayOneShot(BossArt.Synth(note==Toll.Peal?"handbell":"splash"),.42f);
        }

        bool ICompanionWarning.Threatens(Vector2 point)=>IsBellmaw && aiming && WatchHit(point);

        bool WatchHit(Vector2 point)
        {
            if(note==Toll.Breach)
            {
                Vector2 lane=impact-origin;
                float t=Mathf.Clamp01(Vector2.Dot(point-origin,lane)/Mathf.Max(.001f,lane.sqrMagnitude));
                return Vector2.Distance(point,origin+lane*t)<=radius;
            }
            float d=Vector2.Distance(point,impact);
            return note==Toll.Undertow ? d>radius : d<=radius;
        }

        void WatchTick(float dt,Vector2 player)
        {
            watchTime+=dt;
            float roll=Mathf.Sin(watchTime*3.4f);
            foam.transform.localPosition=Vector2.down*.81f;
            foam.transform.localScale=new Vector3(3.8f+.33f*roll,.97f-.16f*roll,1);
            foam.color=InlandCombat.A(Surf,.48f-.13f*roll);
            resonance.transform.localPosition=Vector2.up*.58f;
            resonance.transform.localScale=Vector3.one*2.34f;
            resonance.color=InlandCombat.A(BrassTone,.18f);
            body.transform.localPosition=Vector2.up*(.13f*roll);
            body.sprite=whaleRest;
            if(TrialPhase!=verse)
            {
                verse=TrialPhase;
                echoes=phrase=0;
                CancelToll(.95f);
                voice.PlayOneShot(BossArt.Synth("bell peal"),.55f);
                BossArt.Burst(transform.parent,transform.position,Surf,BrassTone,18,1,4,.07f,.16f,.43f);
            }
            if(!aiming)
            {
                ready-=dt;
                if(ready<=.27f) OpenToCounter=false;
                if(!OpenToCounter)
                {
                    Vector2 at=transform.position;
                    body.flipX=player.x>at.x;
                    var goal=InPool(player+(at-player).normalized*2.6f);
                    transform.position=BossBody.Advance(solidBody,Vector2.MoveTowards(at,goal,dt*(2.6f+verse*.4f)),out _);
                }
                if(ready>0) return;
                BeginToll(player,false);
            }

            windup-=dt;
            float k=1-Mathf.Clamp01(windup/duration);
            bool gold=windup<=.19f;
            Color signal=gold ? BrassTone : new Color(1,.39f,.36f);
            var centre=note==Toll.Breach ? .5f*(origin+impact) : impact;
            warning.color=InlandCombat.A(signal,.17f+.19f*k);
            dial.transform.localScale=Vector3.one*(radius*2*(note==Toll.Undertow ? 2-k : 1-k)+.1f);
            dial.color=signal;
            body.sprite=k>.67f ? whaleCall : whaleRise;
            body.transform.localPosition+=Vector3.up*(.39f*Mathf.Sin(k*Mathf.PI));
            resonance.color=InlandCombat.A(gold ? BrassTone : Surf,HarborSettings.Flashes ? .38f+.42f*k : .32f);
            if(note==Toll.Breach || note==Toll.Sound)
            {
                float move=note==Toll.Breach ? Mathf.SmoothStep(0,1,(.32f-windup)/.32f) :
                    Mathf.SmoothStep(0,1,(k-.26f)/.55f);
                var point=Vector2.Lerp(origin,impact,move);
                if(note==Toll.Breach) RushTo(point);
                else
                {
                    if(k>=.26f && k<.81f)
                    {
                        solidBody.enabled=false;
                        transform.position=point;
                    }
                    else Surface(point);
                    body.color=InlandCombat.A(Color.white,1-.82f*Mathf.Sin(Mathf.PI*k));
                    body.transform.localPosition-=Vector3.up*(1.23f*Mathf.Sin(Mathf.PI*k));
                }
            }
            // Child cues stay on the locked world positions even as the whale dives.
            warning.transform.position=centre;
            dial.transform.position=safeRing.transform.position=impact;
            if(windup>0) return;
            int harm=verse==1 ? 2 : 3;
            voice.PlayOneShot(BossArt.Synth(note==Toll.Peal ? "bell peal" : "splash"),.53f);
            BossArt.Burst(transform.parent,impact,Surf,Color.white,16,1,5,.055f,.12f,.46f,0,radius*.78f);
            new HarborParty.Strike().Test(harm,WatchHit);
            if(WatchHit(player)) PlayerHealth.Instance.TakeDamage(harm,transform);
            if(echoes>0)
            {
                echoes--;
                BeginToll(player,true);
            }
            else CancelToll(Guard.Recovery(this,verse==1 ? 1.12f : verse==2 ? .82f : .59f));
        }

        void Surface(Vector2 point)
        {
            if (solidBody.enabled) return;
            transform.position=BossBody.Land(solidBody,point,origin,pool);
            solidBody.enabled=true;
        }

        void CancelToll(float rest)
        {
            // A phase change may interrupt the dive before the splash.
            Surface(transform.position);
            warning.enabled=dial.enabled=safeRing.enabled=aiming=false;
            OpenToCounter=true;
            ready=rest;
        }

        // Only a real counter to this particular whale earns the answering
        // note. Allies, damage-over-time and a held shield cannot ring it.
        internal void AnswerToll(Vector2 from)
        {
            if(!IsBellmaw || health<=0 || HarborGame.Blocked) return;
            var to=(Vector2)transform.position;
            for(int i=0;i<6;i++)
                BossArt.Burst(transform.parent,Vector2.Lerp(from,to,i*.2f),BrassTone,Surf,3,.5f,1,.05f,.1f,.34f);
            echoes=0;
            voice.PlayOneShot(BossArt.Synth("bell song"),.52f);
            Guard.AddPressure(3);
            CancelToll(Guard.Recovery(this,1.38f));
            ApplyHit(32,HitKind.Critical);
        }

        internal void SurfaceFree(float t)
        {
            body.sprite=t<.52f ? whaleCall : whaleRise;
            float crest=Mathf.Sin(Mathf.Clamp01(t/1.84f)*Mathf.PI);
            float dive=Mathf.SmoothStep(0,1,(t-.8f)/1.12f);
            body.transform.localPosition=Vector2.up*(crest*1.1f-dive*1.52f);
            body.color=InlandCombat.A(Color.Lerp(Color.white,Surf,dive),1-dive);
            shade.color=InlandCombat.A(Color.black,(1-dive)*.36f);
            resonance.color=InlandCombat.A(BrassTone,crest*(HarborSettings.Flashes ? .75f : .32f));
            resonance.transform.localScale=Vector3.one*(3+2*crest);
            foam.transform.localScale=new Vector3(3.3f+4*dive,1.05f+2*dive,1);
            foam.color=InlandCombat.A(Surf,Mathf.Clamp01(2.1f-t)*.75f);
        }
    }
}
