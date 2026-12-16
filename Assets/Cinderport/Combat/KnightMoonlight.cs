using UnityEngine;
using Clip = Cinderport.KnightMotion.Clip;

namespace Cinderport
{
    public sealed partial class WayfarerEnemy
    {
        const float VowDuration=1.24f;
        static Sprite redEyes;
        float vowTime, previousWaveTime;
        Vector2 previousTarget;
        bool wave, heavy, returnCut, followThrough, descending;
        KnightWave crescent;
        HarborParty.Strike waveStrike;
        System.Predicate<Vector2> waveContact;
        MoonlightArt moonlight;

        void PrepareMoonlight()
        {
            moonlight=new MoonlightArt(transform,waterMaterial);
            waveContact=WaveContact;
        }

        void BeginMoonlight()
        {
            // A late riposte can cross half health during the following wind-up.
            // Only the vow interrupts it. Retire the guard meter and its HUD pips
            // for the rest of the duel so ripostes never stop a red-eye combo.
            ClearTelegraph();
            Guard=null;
            moonlit=true;
            // Keep the same eye anchor and occlusion as the blue visor in every pose.
            if(!redEyes) redEyes=SeasonArt.Paint("Ember eyes",new[]{
                "..aaa...aaa..",
                ".abbba.abbba.",
                "abrrrbbbrrrba",
                "abrhhrbrhhrba",
                ".abrrr.rrrba.",
                "..abbaaabba..",
                "...aa...aa..."
            },"abrh",new Color32[]{new Color32(255,0,0,38),new Color32(223,0,0,124),
                new Color32(255,16,12,255),new Color32(255,117,75,255)},.5f,16);
            visor.sprite=redEyes;
            visor.color=Color.white;
            visor.transform.localScale=restingScale;
            visor.sortingOrder=fracture.sortingOrder+1;
            huntDrink=false;
            NextChain(true);
            recoil=rising=0;
            vowTime=VowDuration;
            step=Footwork.Approach;
            ferryArt.Dim(true);
            voice.PlayOneShot(BossArt.Synth("handbell"),.45f);
            Ripple(transform.position);
        }

        static Vector2 MirrorPoint(Vector2 p,bool left) => left ? new Vector2(-p.x,p.y) : p;

        void VowPose(float dt,Vector2 player)
        {
            float before=VowDuration-vowTime;
            vowTime=Mathf.Max(0,vowTime-dt);
            float t=VowDuration-vowTime;
            if(before<.64f && t>=.64f)
            {
                cracked=true;
                voice.PlayOneShot(BossArt.Synth("moon breath"),.62f);
                Ripple(transform.position);
            }
            // Drop to one knee, clasp the pendant, look up, then stand.
            var pose=KnightMotion.At(Clip.Vow,t<.4f ? .55f*t/.4f :
                t<.72f ? .55f : .6f+.4f*(t-.72f)/(VowDuration-.72f));
            body.color=Color.white;
            body.sprite=pose.sprite;
            body.flipX=facingLeft;
            body.transform.localRotation=Quaternion.identity;
            body.transform.localPosition=Vector3.up*.22f;
            shade.transform.localScale=new Vector3(1.84f,.39f,1);
            reflection.enabled=bentLegs.enabled=false;
            visor.enabled=true;
            visor.transform.localPosition=body.transform.localPosition+(Vector3)MirrorPoint(pose.eye,facingLeft);
            fracture.enabled=cracked;
            fracture.transform.localPosition=visor.transform.localPosition+Vector3.up*.05f;
            fracture.color=Color.Lerp(CandleGold,MoonlightArt.Ember,Mathf.InverseLerp(.57f,.72f,t));
            locket.enabled=t>=.14f && t<1.04f;
            locket.transform.localPosition=body.transform.localPosition+(Vector3)MirrorPoint(pose.hand,facingLeft)+Vector3.down*.06f;
            locket.transform.localScale=Vector3.one*.35f;
            moonlight.Vow(locket.transform.localPosition,visor.transform.localPosition,t);
            if(vowTime>0) return;
            moonlight.Clear();
            locket.enabled=false;
            ready=.32f;
            DrawBack(player);
        }

        // Make space for a travelling wave. A wall can shorten the backstep,
        // but never move the knight through the player to the opposite side.
        void DrawBack(Vector2 player)
        {
            stepFrom=transform.position;
            stepTime=ready;
            var delta=stepFrom-player;
            float side=delta.x<0 ? -1 : 1;
            var target=KeepOnLanding(player+new Vector2(side*5.35f,.18f));
            if(Mathf.Abs(target.x-player.x)<2.6f)
            {
                float dy=Mathf.Abs(delta.y)>.3f ? Mathf.Sign(delta.y) : player.y<landing.center.y ? 1 : -1;
                var alongWall=KeepOnLanding(target+Vector2.up*(dy*4));
                target=Mathf.Abs(alongWall.y-player.y)>=3 ? alongWall :
                    KeepOnLanding(target-Vector2.up*(dy*4));
            }
            stepTo=Vector2.MoveTowards(stepFrom,target,4.2f);
            step=Footwork.Retreat;
        }

        void SignalGuard()
        {
            if(guardBeat) return;
            guardBeat=true;
            dial.color=CandleGold;
            voice.PlayOneShot(BossArt.Synth("buckler"),.42f);
        }

        void BeginWave(Vector2 player)
        {
            float Wall(float p,float d,float min,float max) =>
                Mathf.Abs(d)<.0001f ? float.PositiveInfinity : ((d>0?max:min)-p)/d;
            float wall=Mathf.Min(Wall(origin.x,aim.x,landing.xMin,landing.xMax),
                Wall(origin.y,aim.y,landing.yMin,landing.yMax));
            descending=followThrough;
            crescent=new KnightWave(Vector2.Distance(origin,player),wall,Frenzy,aim.y,strikeLeft,descending,eclipse==4);
            previousTarget=new Vector2(crescent.range,0);
            waveStrike=default;
            duration=windup=crescent.Duration;
            impact=player;
            hue=MoonBlue;
            // The pale strip is the locked direction only. Its length includes
            // the distance the crescent can still travel after a sidestep.
            warning.sprite=MoonlightArt.Lane;
            warning.transform.position=origin+aim*(crescent.end*.5f);
            warning.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(aim.y,aim.x)*Mathf.Rad2Deg);
            warning.transform.localScale=new Vector3(crescent.end,2*crescent.Span,1);
            dial.transform.position=impact;
            dial.color=Color.Lerp(MoonBlue,Color.white,.35f);
            aiming=warning.enabled=dial.enabled=true;
            voice.PlayOneShot(BossArt.Synth(descending?"handbell":"frost chord"),.48f);
        }

        bool WaveContact(Vector2 point)
        {
            var delta=point-origin;
            return crescent.Swept(Vector2.Dot(delta,aim),Vector2.Dot(delta,Vector2.Perpendicular(aim)),previousWaveTime,windup);
        }

        void TickWave(float dt,Vector2 player)
        {
            // Zero is the arrival at the original target. A dodged crest keeps
            // travelling beyond that point, along exactly the same heading.
            previousWaveTime=windup;
            windup-=dt;
            var delta=player-origin;
            float along=Vector2.Dot(delta,aim),side=Vector2.Dot(delta,Vector2.Perpendicular(aim));
            var prior=previousTarget;
            previousTarget=new Vector2(along,side);
            float contact=crescent.UntilContact(along,side,windup);
            if(Mathf.Abs(side)<=crescent.Span && along>=-.01f && along<=crescent.end &&
                contact<=HeroDefense.PerfectWindow && contact>=-dt)
                SignalGuard();
            else if(guardBeat)
            {
                guardBeat=false;
                dial.color=Color.Lerp(MoonBlue,Color.white,.35f);
            }
            warning.color=InlandCombat.A(MoonBlue,windup>crescent.Travel?.62f:.32f);
            dial.transform.localScale=Vector3.one*(guardBeat ? 1.65f : 1.9f*Mathf.Clamp01(windup/duration)+.28f);
            if(windup>crescent.Travel) return;

            if(previousWaveTime>crescent.Travel)
            {
                voice.PlayOneShot(BossArt.Synth(descending?"trail wind":"whoosh"),.62f);
                Ripple(origin+aim*crescent.start);
            }
            waveStrike.Test(3,waveContact);
            bool hit=crescent.Crossed(prior.x,prior.y,along,side,previousWaveTime,windup);
            if(!hit && crescent.Front(windup)<crescent.end) return;
            impact=hit ? player : origin+aim*crescent.end;
            ClearTelegraph();
            facingLeft=strikeLeft;
            // Keep the knight as the source so a perfect guard earns one
            // riposte even when the blade itself is several steps away.
            FinishStrike(player,!hit,3);
        }

        KnightMotion.Frame WavePose(float remaining)
        {
            float elapsed=duration-remaining;
            float release=crescent.focus;
            if(descending)
            {
                // Lift straight out of the first follow-through. Hold the blade
                // overhead, sweep through horizontal on release, finish low.
                float frame=elapsed<.24f ? 4.5f*elapsed/.24f :
                    elapsed<release-.12f ? 4.5f : elapsed<release ? 7-(release-elapsed)*16.67f :
                    7+(elapsed-release)*23;
                return KnightMotion.At(Clip.MoonDescent,frame/11);
            }
            // Hold the tip at the waterline while the light reaches it. The
            // crescent leaves the blade on the horizontal frame of the upswing.
            float progress=elapsed<.36f ? Mathf.Lerp(0,.45f,elapsed/.36f) :
                elapsed<release-.12f ? .45f : elapsed<release ? .5f :
                .6f+(elapsed-release)*2.5f;
            return KnightMotion.At(Clip.RisingCut,progress);
        }

        void UpdateMoonlight()
        {
            moonlight.Clear();
            if(rising>0) return;
            if(aiming && eclipse==1 && windup>RushTime)
            {
                var raised=ActionPose(windup);
                Vector2 hilt=Vector2.up*.22f;
                moonlight.Charge(hilt+MirrorPoint(raised.guard,facingLeft),hilt+MirrorPoint(raised.tip,facingLeft),
                    (duration-windup)/(duration-RushTime));
            }
            if(aiming && wave)
            {
                var pose=WavePose(windup);
                float t=(duration-windup)/crescent.focus;
                Vector2 pivot=Vector2.up*.22f;
                moonlight.Charge(pivot+MirrorPoint(pose.guard,facingLeft),pivot+MirrorPoint(pose.tip,facingLeft),t);
                if(windup<=crescent.Travel)
                    moonlight.Fly(aim,crescent.Front(windup),crescent);
            }
            if(!charge || (!aiming && recoil<=0)) return;
            // Time samples of the actual dash. No attack colliders or callbacks
            // live on these three fixed-size silhouettes.
            float remaining=aiming ? windup : recoil-.32f;
            for(int i=0;i<3;i++)
            {
                float lag=remaining+.057f*(i+1);
                if(lag<0 || lag>RushTime) continue;
                var offset=GroundAt(lag)-(Vector2)transform.position+Vector2.up*.22f;
                moonlight.Trace(i,ActionPose(lag).sprite,offset,strikeLeft,Mathf.Clamp01(lag/.05f));
            }
        }
    }
}
