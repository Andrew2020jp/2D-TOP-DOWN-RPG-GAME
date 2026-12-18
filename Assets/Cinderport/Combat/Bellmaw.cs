using UnityEngine;

namespace Cinderport
{
    // B17 stays beyond the quay. Each toll commits to its footprint at the
    // first warning, even when Bellmaw changes position during a dive.
    public sealed partial class WayfarerEnemy : ICompanionWarning
    {
        static readonly Color BrassTone=new Color(1,.76f,.22f);
        static readonly Color Surf=new Color(.31f,.93f,.93f);
        static readonly Toll[][] Phrases={
            new[]{Toll.Peal,Toll.Breach,Toll.Sound},
            new[]{Toll.Crosswake,Toll.Peal,Toll.Undertow,Toll.Sound,Toll.Breach},
            new[]{Toll.TwinTide,Toll.Sound,Toll.Crosswake,Toll.Peal,Toll.Undertow,Toll.Breach}
        };
        internal bool IsBellmaw { get; private set; }
        internal bool Submerged { get; private set; }
        Vector2 quay, surfacing;
        WatchPattern tide;
        WatchBreakers breakers;
        WatchStorm storm;
        CircleCollider2D watchTarget;
        Toll note;
        int phrase,verse,echoes;
        float watchTime, changingTide;
        const float ChainBreakTime=1.18f;
        // The camera finishes moving before the first Twin tide warning.
        // Use the combat clock so a pause or camera restore keeps the framing.
        internal float WatchPullback => verse==3 ? Mathf.SmoothStep(0,1,1-changingTide/ChainBreakTime) : 0;
        bool portSide;
        SpriteRenderer resonance;
        GameObject tideGate;
        internal bool CanAnswerWatch => HeroDefense.Instance &&
            (HarborArmory.RangedWeapon(HeroDefense.Instance.CounterWeapon) ||
             HeroDefense.Instance.CounterWeapon==HarborArmory.Oathblade);

        string ShoreCue()
        {
            var active=ActiveWeapon.Instance;
            var inv=ActiveInventory.Instance;
            if(inv && (!CanAnswerWatch || active && active.CurrentActiveWeapon is GoldGun gun && !gun.CanAfford))
            {
                int other=inv.IdAt(1-inv.SelectedSlot);
                if((HarborArmory.RangedWeapon(other) || other==HarborArmory.Oathblade) &&
                    HarborGame.Instance.CanWield(other))
                    return "[ "+HarborSettings.SwapHint+" ]   Switch to "+HarborArmory.Catalog[other].title;
                return HarborSettings.UsingPad ? "Pause   /   Armory   /   Equip the bow" :
                    "[ "+HarborSettings.KeyName(10)+" ]   Armory   /   Equip the bow";
            }
            if(HeroDefense.Instance && HeroDefense.Instance.CounterWeapon==HarborArmory.Oathblade)
                return "[ "+HarborSettings.MoonHint+" ]   Send a moon wave";
            if(Guard.Open) return "[ "+HarborSettings.AttackHint+" ]   Guard broken!   Shoot now";
            if(OpenToCounter) return "The chain is slack. Shoot now!";
            return HeroTargetLock.Target==this ? "[ "+HarborSettings.AttackHint+" ]   Shoot from shore" :
                "[ "+HarborSettings.LockHint+" ]   Lock on   /   Shoot from shore";
        }

        string WatchCue => !aiming ? ShoreCue() :
            note==Toll.TwinTide ? (tide.returning ? "Twin tide   /   2   /   Move out of the gap" :
                "Twin tide   /   1   /   Enter the gap") :
            note==Toll.Crosswake ? "Tail sweep   /   Follow the mint stripes" :
            note==Toll.Undertow ? "Undertow   /   Enter the mint circle" :
            note==Toll.Breach ? "Breakers   /   Find the open lane" :
            note==Toll.Sound ? "Blowholes   /   Leave the red circles" :
            "[ "+HarborSettings.GuardHint+" ]   Guard on gold"+(echoes>0?"   /   Two notes":"   /   or roll");

        Vector2 OutAtSea(float offset)=>quay+new Vector2(Mathf.Clamp(offset,-5.75f,5.75f),
            WatchPattern.Offshore-WatchPattern.BellY);

        internal void BeginBellmaw(Rect bounds,Transform target,System.Action<int> won,SpriteRenderer water=null)
        {
            IsBellmaw=true;
            quay=new Vector2(bounds.center.x,bounds.yMin+WatchPattern.HalfDepth);
            BeginGuardian(0,OutAtSea(0),target,won);
            maximum=health=HarborGame.Instance.Progress.BossHealth(HarborProgress.WatchHealth);
            SetLife();
            watchFrame=WatchMotion.Get(WatchMotion.Pose.Rest);
            body.sprite=watchFrame.sprite;
            restingScale=body.transform.localScale=Vector3.one*WatchMotion.Scale;
            watchTarget=GetComponent<CircleCollider2D>();
            watchTarget.radius=1.34f;
            shade.transform.localPosition=Vector3.down*.97f;
            shade.transform.localScale=new Vector3(3.45f,.62f,1);
            hue=Surf;
            resonance=BossArt.NewSprite(transform,"Watch bell",BossArt.SoftDisc,BrassTone,-7);
            // Close only the south causeway. The other three edges are solid
            // parts of the island before, during and after the encounter.
            tideGate=new GameObject("Surge");
            tideGate.transform.SetParent(transform.parent,false);
            tideGate.transform.position=quay-Vector2.up*WatchPattern.HalfDepth;
            tideGate.AddComponent<BoxCollider2D>().size=new Vector2(5.7f,.54f);
            for(int i=-3;i<=3;i++)
            {
                var crest=BossArt.NewSprite(tideGate.transform,"Whitecap",HarborRebirthArt.ShipWake,Surf,-13);
                crest.transform.localPosition=Vector2.right*i*.78f;
                crest.transform.localScale=Vector3.one*.92f;
            }
            breakers=new WatchBreakers(tideGate.transform,quay);
            storm=gameObject.AddComponent<WatchStorm>();
            storm.Rig(water,quay);
            RigWatch();
            HarborParty.Warnings.Add(this);
            ready=1.3f;
            verse=1;
        }

        void EndWatch()
        {
            HarborParty.Warnings.Remove(this);
            breakers=null;
            if(tideGate) { tideGate.SetActive(false); Destroy(tideGate); }
            if(dial) dial.enabled=false;
            if(answerBeam) answerBeam.enabled=answerStar.enabled=false;
            if(HarborGame.Instance) HarborGame.Instance.ReturnWatchBow(this);
        }

        void BeginToll(Vector2 target,bool answer)
        {
            origin=transform.position;
            aiming=true;
            OpenToCounter=false;
            if(!answer)
            {
                var line=Phrases[verse-1];
                note=line[phrase++%line.Length];
                echoes=verse>1 && (note==Toll.Peal || note==Toll.TwinTide) ? 1 : 0;
                if(note!=Toll.Peal && note!=Toll.Sound) portSide=!portSide;
            }
            float pace=1-.09f*(verse-1);
            duration=windup=note switch {
                Toll.TwinTide => answer ? 1.26f : 1.86f,
                Toll.Crosswake => pace*1.77f,
                Toll.Undertow => pace*1.78f,
                Toll.Breach => pace*1.48f,
                Toll.Sound => pace*1.52f,
                _ => answer ? .94f : pace*1.32f
            };
            Vector2 foot=target-quay;
            if(note==Toll.Crosswake && Mathf.Abs(origin.x-quay.x)>2.3f) portSide=origin.x>quay.x;
            tide=answer && note==Toll.TwinTide ? tide.ReturnTide() :
                new WatchPattern(note,verse,foot.x,foot.y,portSide);
            breakers.Mark(tide);
            surfacing=OutAtSea(foot.x+(origin.x>target.x ? -3.6f : 3.6f));
            dial.enabled=true;
            dial.sprite=BossArt.FineRing;
            faceRight=target.x>origin.x;
            if(note==Toll.Crosswake)
            {
                faceRight=tide.slope>0;
                surfacing=OutAtSea(origin.x-quay.x+Mathf.Sign(tide.slope)*4.65f);
            }
            string cue=note==Toll.TwinTide ? (answer ? "handbell" : "bell peal") :
                note==Toll.Crosswake ? "tail rush" : note==Toll.Peal ? "handbell" : "splash";
            voice.PlayOneShot(BossArt.Synth(cue),.42f);
        }

        bool ICompanionWarning.Threatens(Vector2 point)=>IsBellmaw && aiming && WatchHit(point);
        bool WatchHit(Vector2 point)=>tide.Hits(point.x-quay.x,point.y-quay.y);

        void WatchTick(float dt,Vector2 player)
        {
            watchTime+=dt;
            AdvanceWatch(dt);
            if(TrialPhase!=verse)
            {
                verse=TrialPhase;
                echoes=phrase=0;
                CancelToll(1.27f);
                changingTide=ChainBreakTime;
                RingOut(true);
            }
            if(!aiming)
            {
                ready-=dt;
                if(ready<=.27f) OpenToCounter=false;
                if(changingTide>0)
                {
                    changingTide=Mathf.Max(0,changingTide-dt);
                    TurnTide(1-changingTide/ChainBreakTime);
                }
                else
                {
                    var pos=(Vector2)transform.position;
                    float lead=player.x-quay.x;
                    // Lateral passes only. Ease back towards the bow's range
                    // if the player has crossed to the far end of the quay.
                    float drift=Mathf.Sin(watchTime*1.07f)*2.9f;
                    var goal=OutAtSea(lead+drift);
                    float speed=Mathf.Abs(player.x-pos.x)>5.5f ? 5.8f : 1.46f+verse*.4f;
                    transform.position=Vector2.MoveTowards(pos,goal,dt*speed);
                    if(Mathf.Abs(player.x-pos.x)>.36f) faceRight=player.x>pos.x;
                    if(ready>0) FloatOnTide(dt);
                }
                if(ready>0) return;
                BeginToll(player,false);
            }

            windup-=dt;
            float k=1-Mathf.Clamp01(windup/duration);
            bool gold=windup<=.19f;
            Color signal=gold ? BrassTone : new Color(1,.39f,.36f);
            breakers.Rise(k,gold,signal);
            SingToll(k,gold,signal,dt);
            if(windup>0) return;
            int harm=verse==1 ? 2 : 3;
            voice.PlayOneShot(BossArt.Synth(note==Toll.Peal ? "bell peal" : "breaker"),.53f);
            if(note==Toll.TwinTide)
                voice.PlayOneShot(BossArt.Synth(tide.returning ? "bell song" : "bell peal"),.41f);
            breakers.Break(watchTime);
            RingOut(false);
            new HarborParty.Strike().Test(harm,WatchHit);
            if(WatchHit(player)) PlayerHealth.Instance.TakeDamage(harm,transform);
            if(!isActiveAndEnabled || breakers==null) return;
            if(echoes>0)
            {
                echoes--;
                BeginToll(player,true);
            }
            else CancelToll(Guard.Recovery(this,verse==1 ? 1.12f : verse==2 ? .86f : .68f));
        }

        void Dive(bool submerged)
        {
            if(Submerged==submerged) return;
            Submerged=submerged;
            solidBody.enabled=watchTarget.enabled=!submerged;
        }

        void CancelToll(float rest)
        {
            Dive(false);
            breakers.Hide();
            dial.enabled=aiming=false;
            OpenToCounter=true;
            ready=rest;
        }

        // The returning note is a single ranged riposte. Its source is the
        // perfect guard against this whale, never an ally or a held shield.
        internal void AnswerToll(Vector2 from)
        {
            if(!IsBellmaw || Submerged || health<=0 || HarborGame.Blocked ||
                !ArmoryStrike.Visible(from,watchTarget,this)) return;
            SendEcho(from);
            // Only the first beat can leave a second crest to interrupt.
            if(aiming && tide.returning) breakers.Split(watchTime,answerTo);
            echoes=0;
            voice.PlayOneShot(BossArt.Synth("bell song"),.52f);
            Guard.AddPressure(3);
            CancelToll(Guard.Recovery(this,1.38f));
            ApplyHit(32,HitKind.Critical);
        }
    }
}
