using UnityEngine;
using Stroke = Cinderport.WatchMotion.Clip;

namespace Cinderport
{
    // B17's attacks follow the combat clock. Only the entrance and farewell
    // advance on the UI clock. Poses never change the hit target.
    public sealed partial class WayfarerEnemy
    {
        readonly struct Link
        {
            readonly SpriteRenderer rim,metal;
            public Link(Transform root)
            {
                rim=BossArt.NewSprite(root,"Iron",BossArt.Ring,new Color(.13f,.12f,.21f),-8);
                metal=BossArt.NewSprite(root,"Chain highlight",BossArt.Ring,Color.white,-7);
            }
            public void Place(Vector2 at,float angle,float thickness,float light,float glint)
            {
                rim.enabled=metal.enabled=light>.001f;
                if(!rim.enabled) return;
                rim.transform.localPosition=at;
                metal.transform.localPosition=at+Vector2.up*.025f;
                rim.transform.localScale=new Vector3(.49f,thickness+.065f,1);
                metal.transform.localScale=new Vector3(.435f,thickness,1);
                rim.transform.localRotation=metal.transform.localRotation=Quaternion.Euler(0,0,angle);
                rim.color=InlandCombat.A(rim.color,light);
                metal.color=InlandCombat.A(Color.Lerp(new Color(.68f,.62f,.69f),BrassTone,glint),light);
            }
        }

        WatchMotion.Frame watchFrame;
        bool faceRight;
        float heading=-1, wince, repel, strokeTime;
        SpriteRenderer looseBell;
        Link[] watchChain;
        SpriteRenderer[] glints, ripples;
        WatchWater wake, bowWave;
        float lastSwimX,trail,tailSide,tailX,tailHitTime=-1;
        int wakeFrame=-1;
        SpriteRenderer chime,answerBeam,answerStar,brokenClasp;
        Vector2 answerFrom,answerTo;
        float answerAge=1;
        float splashTime=1, surgeSize;
        int revealBeat;

        void RigWatch()
        {
            watchChain=new Link[10];
            for(int i=0;i<watchChain.Length;i++) watchChain[i]=new Link(transform);
            wake=WatchWater.Create(transform,"Whale wake",304,124,-12);
            // The whale's waterline sits 22 logical pixels above this layer's base.
            wake.transform.localPosition=Vector2.up*(40f/WatchWater.Scale-1);
            // A narrow strip in front of the belly puts the plunge below the
            // surface without obscuring the eye, the bell or the timing ring.
            bowWave=WatchWater.Create(transform,"Bow wave",120,24,-4);
            lastSwimX=transform.position.x;
            glints=new SpriteRenderer[28];
            for(int i=0;i<glints.Length;i++)
                glints[i]=BossArt.NewSprite(transform,"Spindrift",i%5==0 ? CompanionFlourish.Art(1,1) : BossArt.Square,Surf,-4);
            ripples=new SpriteRenderer[3];
            for(int i=0;i<ripples.Length;i++)
                ripples[i]=BossArt.NewSprite(transform,"Echo",BossArt.FineRing,Surf,-17);
            chime=BossArt.NewSprite(transform,"Clapper",CompanionFlourish.Art(1,1),BrassTone,-3);
            answerBeam=BossArt.NewSprite(transform,"Answering note",BossArt.Square,BrassTone,4);
            answerStar=BossArt.NewSprite(transform,"Returning light",CompanionFlourish.Art(1,1),BrassTone,5);
            brokenClasp=BossArt.NewSprite(transform,"Broken clasp",CompanionFlourish.Art(1,1),BrassTone,-3);
            looseBell=BossArt.NewSprite(transform,"Freed bell",WatchMotion.Bell,Color.white,-4);
            looseBell.transform.localScale=Vector3.one*WatchMotion.Scale;
            looseBell.enabled=chime.enabled=answerBeam.enabled=answerStar.enabled=brokenClasp.enabled=false;
            CastSpray(1,1);
            ChainPose(10,10,0,1);
        }

        // The counter has already landed. A single gold line draws the eye
        // from the guard to the bell and then collapses towards the impact.
        void SendEcho(Vector2 from)
        {
            repel=.72f;
            wince=0;
            answerFrom=from;
            answerTo=resonance.transform.position;
            answerAge=0;
            EchoFlight(0);
            BossArt.Burst(transform.parent,answerTo,BrassTone,Surf,12,.9f,2.7f,.06f,.12f,.34f);
        }

        void EchoFlight(float dt)
        {
            if(answerAge>=1) return;
            answerAge=Mathf.Min(1,answerAge+dt/.32f);
            float k=answerAge;
            Vector2 path=answerTo-answerFrom;
            answerBeam.enabled=answerStar.enabled=k<1;
            float tail=k*k;
            answerBeam.transform.position=Vector2.Lerp(answerFrom,answerTo,.5f+.5f*tail);
            answerBeam.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(path.y,path.x)*Mathf.Rad2Deg);
            answerBeam.transform.localScale=new Vector3(path.magnitude*(1-tail),.105f-.08f*k,1);
            float alpha=(HarborSettings.Flashes ? 1 : .52f)*(1-k);
            answerBeam.color=InlandCombat.A(BrassTone,.84f*alpha);
            answerStar.transform.position=Vector2.Lerp(answerFrom,answerTo,1-(1-k)*(1-k)*(1-k));
            answerStar.transform.localScale=Vector3.one*(.43f+.64f*Mathf.Sin(k*Mathf.PI));
            answerStar.color=InlandCombat.A(new Color(1,.96f,.71f),alpha);
        }

        // Each phase tears away the far end. The final three links come off
        // only after victory, as the bell sounds for the last time.
        static int LinkCount(int phase)=>phase<=1 ? 10 : phase==2 ? 6 : 3;
        void ChainPose(int before,int after,float release,float light)
        {
            int side=body.flipX ? -1 : 1;
            Vector2 socket=WatchPoint(watchFrame.link);
            // The trailing length disappears behind the back during a turn.
            float exposed=Mathf.SmoothStep(0,1,Mathf.Abs(heading)*1.6f);
            float spark=Mathf.Sin(Mathf.PI*Mathf.Min(1,release*1.9f));
            brokenClasp.enabled=before>after && spark>.01f;
            for(int i=0;i<watchChain.Length;i++)
            {
                bool loose=i>=after;
                float t=loose ? Mathf.Clamp01(release*1.35f-.08f*(i-after)) : 0;
                float bend=i/9f;
                var at=socket+new Vector2(side*(.13f+.314f*i)*exposed,-.04f-.112f*i);
                at.y+=bend*(.12f*Mathf.Sin(i*.8f+watchTime*3)-socket.y);
                at+=new Vector2(side*t*(1+i*.23f),t*((6+i%3)-9*t));
                if(i==after && brokenClasp.enabled)
                {
                    brokenClasp.transform.localPosition=at;
                    brokenClasp.transform.localScale=Vector3.one*(.47f+spark*.88f);
                    brokenClasp.transform.localRotation=Quaternion.Euler(0,0,side*t*197);
                    brokenClasp.color=InlandCombat.A(BrassTone,spark*(HarborSettings.Flashes ? 1 : .55f));
                }
                float angle=side*(-19+8*Mathf.Sin(i*.81f)+t*(i%2==0 ? 378 : -296));
                float glint=loose ? 1 : aiming ? Mathf.Clamp01(1-windup*1.6f) : .08f;
                watchChain[i].Place(at,angle,i%2==0 ? .23f : .12f,i>=before ? 0 : light*exposed*(1-t*t),glint);
            }
        }

        void Swim(float dt)
        {
            float x=transform.position.x;
            float motion=(x-lastSwimX)/Mathf.Max(dt,.001f);
            lastSwimX=x;
            trail=Mathf.Lerp(trail,Mathf.Clamp(motion,-10,10),dt*6);
            int tick=Mathf.FloorToInt(watchTime*30+.001f);
            if(wakeFrame==tick) return;
            wakeFrame=tick;
            Wake(watchTime,trail,1,splashTime,surgeSize);
        }

        // A bow wave parts at the whale's shoulders. Its trailing foam leans
        // away from the direction of travel and settles after the whale stops.
        void Wake(float time,float speed,float light,float age,float force,float offset=0,float bellDrop=0)
        {
            wake.Clear();
            float x=152+offset*WatchWater.Scale;
            float y=22+Mathf.Sin(time*3.4f)*1.4f;
            for(int i=0;i<5;i++)
            {
                float t=Mathf.Repeat(time*.71f+i*.2f,1);
                float alpha=(1-t)*light;
                float radius=19+t*(35+Mathf.Abs(speed)*2);
                wake.Ripple(x-speed*t*5,y,radius,4+t*9,time*2+i*7,
                    WatchWater.Fade(i%3==0 ? WatchWater.Ice : WatchWater.Teal,alpha));
            }
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=0;i<60;i++)
                {
                    int id=side*91+i;
                    float t=Mathf.Repeat(time*(.53f+.57f*WatchWater.Seed(id))+WatchWater.Seed(id+73),1);
                    float turn=t*(1-t)*4;
                    float dx=x+side*(14+t*(18+27*WatchWater.Seed(id+19)))-speed*t*t*4;
                    float dy=y+7*turn*(WatchWater.Seed(id+6)-.57f)+Mathf.Sin(dx*.19f-time*5)*1.45f;
                    wake.Disc(dx,dy,.84f+.96f*(1-t),
                        WatchWater.Fade(i%4==0 ? WatchWater.Foam : WatchWater.Aqua,light*(1-t)));
                }
                if(age<1)
                {
                    wake.Splash(x+side*15,y,side*force*78,52*force,age,side*71,20);
                    wake.Splash(x+side*25,y-1,side*force*89,24*force,age-.073f,side*83,16);
                }
            }
            if(bellDrop>0 && bellDrop<1)
            {
                float hit=x-heading*2.65f*WatchWater.Scale;
                wake.Splash(hit,y,-24,21,bellDrop,441,7);
                wake.Splash(hit,y,24,21,bellDrop,917,7);
                wake.Ripple(hit,y,4+bellDrop*26,2+bellDrop*6,bellDrop,WatchWater.Fade(WatchWater.Foam,1-bellDrop));
            }
            // The splash stays where the flukes struck, even as Bellmaw
            // swims on or breaks a chain. A lower wave follows the shoulders.
            float sinceHit=time-tailHitTime;
            bowWave.BowWave(sinceHit,tailSide,body.transform.localPosition.y);
            if(sinceHit>=0 && sinceHit<.765f)
            {
                float strike=152+(tailX-transform.position.x)*WatchWater.Scale;
                wake.Splash(strike,y,tailSide*83,67,sinceHit/.64f,19,19);
                float swell=(sinceHit-.095f)/.67f;
                if(swell>0)
                {
                    wake.Splash(strike-tailSide*21,y,-tailSide*53,19,swell,137,11);
                    wake.Ripple(strike,y,6+swell*68,2+swell*12,time*2,
                        WatchWater.Fade(WatchWater.Foam,Mathf.Sin(swell*Mathf.PI)));
                }
            }
            if(aiming && breakers!=null && note==Toll.Sound)
                DiveTrail(1-windup/duration,y);
            // The moving bell catches on short lengths of the surface.
            if(chime.enabled)
            {
                float cx=x+resonance.transform.localPosition.x*WatchWater.Scale;
                for(int i=0;i<16;i++)
                {
                    float glint=WatchWater.Noise(time*5+i*1.85f);
                    int u=(int)(cx+(glint-.5f)*21);
                    int v=(int)y-4-i;
                    var ink=WatchWater.Fade(i%4==0 ? WatchWater.Sun : WatchWater.Honey,
                        (1-i/16f)*glint*light);
                    for(int j=0;j<3+glint*9;j++) wake.Dot(u+j,v,ink);
                }
            }
            wake.Show(HarborSettings.Flashes ? 1 : .65f);
        }

        void DiveTrail(float progress,float y)
        {
            // When the head breaks the surface the first spray falls back
            // just as the vents on the quay answer.
            if(progress>.65f)
                for(int side=-1;side<=1;side+=2)
                    wake.Splash(152+side*19,y,side*47,26,(progress-.65f)/.35f,471+side*113,9);
            // Reconstruct the point where each bubble left the submerged
            // whale. The trail floats in place as she glides away from it.
            for(int i=0;i<78;i++)
            {
                float launch=WatchWater.Seed(i);
                float t=(progress-.14f-.56f*launch)/.35f;
                if(t<=0 || t>=1) continue;
                float from=Mathf.SmoothStep(origin.x,surfacing.x,(.56f*launch-.05f)/.55f);
                float x=152+(from-transform.position.x)*WatchWater.Scale;
                x+=(WatchWater.Seed(i+87)-.5f)*38+3*Mathf.Sin(i+4*t);
                float v=y-7+16*WatchWater.Seed(i+163)+t*(5+11*WatchWater.Seed(i+41));
                float alpha=Mathf.Sin(Mathf.PI*t);
                if(t<.69f)
                {
                    float size=.92f+t*(1.12f+2*WatchWater.Seed(i+22));
                    wake.Disc(x,v,size,WatchWater.Fade(WatchWater.Ice,alpha*.86f));
                    wake.Disc(x,v,size-.8f,WatchWater.Fade(WatchWater.Blue,alpha*.83f));
                    wake.Dot(Mathf.RoundToInt(x),Mathf.RoundToInt(v+size*.53f),WatchWater.Fade(WatchWater.Foam,alpha));
                }
                else wake.Ripple(x,v,2+(t-.69f)*21,1.3f,i,WatchWater.Fade(WatchWater.Ice,alpha));
            }
        }

        void CastSpray(float t,float force)
        {
            float bright=HarborSettings.Flashes ? 1 : .62f;
            for(int i=0;i<glints.Length;i++)
            {
                var star=glints[i];
                float p=Mathf.Clamp01((t-.016f*(i%7))*1.16f);
                star.enabled=p>0 && p<1;
                if(!star.enabled) continue;
                var dir=i%2==0 ? -1 : 1;
                float arc=4*p*(1-p);
                star.transform.localPosition=new Vector2(dir*(.91f+p*force*(1.84f+(i*23%17)*.28f)),
                    -.93f+arc*force*(1.13f+(i*19%13)*.24f));
                star.transform.localRotation=Quaternion.Euler(0,0,dir*(i%5==0 ? p*85 : 28-56*p));
                star.transform.localScale=Vector3.one*(i%5==0 ? .33f : .07f+.024f*(i%3))*Mathf.Min(1,arc*3);
                star.color=InlandCombat.A(i%5==0 ? BrassTone : i%3==0 ? Color.white : Surf,bright);
            }
            for(int i=0;i<ripples.Length;i++)
            {
                float p=Mathf.Clamp01((t-i*.11f)*1.32f);
                var echo=ripples[i];
                echo.enabled=p>0 && p<1;
                echo.transform.localPosition=Vector2.down*.94f;
                echo.transform.localScale=new Vector3(2.8f+12*force*p,1.1f+3.25f*p,1);
                echo.color=InlandCombat.A(i==0 ? BrassTone : Surf,(1-p)*bright);
            }
        }

        void LightBell(float light)
        {
            resonance.transform.localPosition=looseBell.enabled ? looseBell.transform.localPosition :
                (Vector3)WatchPoint(watchFrame.bell);
            resonance.transform.localScale=Vector3.one*(2.45f+2.08f*light);
            float alpha=HarborSettings.Flashes ? 1 : .51f;
            resonance.color=InlandCombat.A(BrassTone,light*alpha);
            chime.enabled=light>.57f;
            chime.transform.localPosition=resonance.transform.localPosition;
            chime.transform.localScale=Vector3.one*(.32f+.57f*light);
            chime.color=InlandCombat.A(new Color(1,1,.76f),alpha*light);
        }

        void RingOut(bool phase)
        {
            splashTime=0;
            surgeSize=phase ? 1.25f : note==Toll.Sound ? .73f : note==Toll.TwinTide ? 1.1f : 1;
            if(!phase && note==Toll.Crosswake)
            {
                surgeSize=.64f;
                // At contact the Slap drawing has its flukes at the waterline.
                Vector2 tail=(Vector2)transform.position+WatchPoint(new Vector2(1.51f,-1.28f));
                tailHitTime=watchTime;
                tailX=tail.x;
                tailSide=-Mathf.Sign(tide.slope);
                BossArt.Burst(transform.parent,tail,Surf,Color.white,24,2,5,.04f,.13f,.46f,.65f);
            }
            if(phase)
            {
                voice.PlayOneShot(BossArt.Synth("bell peal"),.49f);
                voice.PlayOneShot(BossArt.Synth("buckler"),.32f);
                voice.PlayOneShot(BossArt.Synth("whale song"),.44f);
            }
            for(int i=0;i<2;i++)
                InlandFade.Create(transform.parent,BossArt.FineRing,resonance.transform.position,
                    Vector3.one*(1+i*.8f),Vector3.one*(phase ? 13+i*3 : 6+i*2),i==0 ? Surf : BrassTone,
                    HarborSettings.Flashes ? .7f : .36f,phase ? .88f : .47f,-10);
        }

        Vector2 WatchPoint(Vector2 offset)
        {
            if(body.flipX) offset.x=-offset.x;
            return body.transform.localPosition+body.transform.localRotation*(Vector3)offset;
        }

        void StrokePose(Stroke move,float k,float y,float pitch,float dx=0,float releaseTime=0)
        {
            watchFrame=WatchMotion.Sample(move,k);
            body.sprite=watchFrame.sprite;
            WatchMotion.TailRecoil(watchTime+releaseTime-tailHitTime,ref y,ref pitch,ref dx);
            int side=body.flipX ? -1 : 1;
            body.transform.localPosition=new Vector2(side*dx,y);
            body.transform.localRotation=Quaternion.Euler(0,0,side*pitch);
        }

        bool BankToFace(float dt)
        {
            // Cross a head-on frame before showing the other flank. Reversing
            // mid-turn simply retraces the same frames, even at low frame rates.
            heading=Mathf.MoveTowards(heading,faceRight ? 1 : -1,dt*5.8f);
            body.flipX=heading>0;
            if(Mathf.Abs(heading)>=1) return false;
            float t=1-Mathf.Abs(heading);
            StrokePose(Stroke.Turn,t*.5f,-.18f*t,5*Mathf.Sin(Mathf.PI*t));
            return true;
        }

        const float FlinchLength=.23f;
        void FlinchOnHit()
        {
            if(repel<=0 && wince<=0 && changingTide<=0) wince=FlinchLength;
        }

        void AdvanceWatch(float dt)
        {
            EchoFlight(dt);
            wince=Mathf.Max(0,wince-dt);
            repel=Mathf.Max(0,repel-dt);
            if(splashTime<1)
            {
                splashTime=Mathf.Min(1,splashTime+dt*1.32f);
                CastSpray(splashTime,surgeSize);
            }
        }

        void FloatOnTide(float dt)
        {
            float roll=Mathf.Sin(watchTime*3.4f);
            float light=.18f;
            if(repel>0)
            {
                float t=1-repel/.72f;
                float kick=Mathf.Sin(Mathf.Clamp01(t*1.9f)*Mathf.PI);
                StrokePose(Stroke.Counter,t,kick*.32f-.15f*t,-11*kick,.31f*kick);
                light+=.8f*(1-t);
            }
            else if(Guard.Open)
            {
                StrokePose(Stroke.Broken,1-Guard.Remaining,-.25f+.05f*roll,3+2*roll);
            }
            else if(wince>0)
            {
                float t=1-wince/FlinchLength;
                float kick=Mathf.Sin(Mathf.PI*t);
                StrokePose(Stroke.Flinch,t,.13f*kick,-4*kick,.13f*kick);
            }
            else if(watchTime-tailHitTime<WatchMotion.TailSettle)
            {
                float t=Mathf.SmoothStep(0,1,(watchTime-tailHitTime)/WatchMotion.TailSettle);
                StrokePose(Stroke.FollowThrough,t,.13f*roll*t,0);
            }
            else if(splashTime<1 && note!=Toll.Crosswake)
            {
                float settle=1-splashTime;
                float pitch=Mathf.Sin(splashTime*2*Mathf.PI)*settle;
                bool slap=note==Toll.Breach;
                bool front=note==Toll.Undertow || note==Toll.TwinTide || (note==Toll.Peal && verse==1);
                var recovery=slap ? Stroke.FollowThrough : front ? Stroke.Exhale : Stroke.Settle;
                StrokePose(recovery,splashTime,.13f*roll-.34f*pitch,slap ? -6*settle : 6*pitch);
            }
            else if(!BankToFace(dt))
            {
                strokeTime=Mathf.Repeat(strokeTime+dt*(.64f+.07f*Mathf.Abs(trail)),1);
                StrokePose(Stroke.Swim,strokeTime,.13f*roll,3*Mathf.Sin(strokeTime*2*Mathf.PI));
            }
            LightBell(light);
            ChainPose(LinkCount(verse),LinkCount(verse),0,1);
        }

        Stroke TollMove()=>note switch {
            Toll.Peal => verse>1 && echoes==0 ? Stroke.Echo : Stroke.Peal,
            Toll.Breach => Stroke.Breakers,
            Toll.Sound => Stroke.Dive,
            Toll.Undertow => Stroke.Undertow,
            Toll.Crosswake => Stroke.Sweep,
            _ => tide.returning ? Stroke.TwinOut : Stroke.TwinIn
        };

        void SingToll(float k,bool gold,Color signal,float dt)
        {
            float lift=Mathf.Sin(k*Mathf.PI);
            float y=.41f*lift, pitch=0;
            // Movement, diving and gold timing use the original combat clock
            // even if the whale is still turning when the warning starts.
            switch(note)
            {
                case Toll.Crosswake:
                    float sweep=Mathf.SmoothStep(0,1,(k-.23f)/.69f);
                    float slap=Mathf.SmoothStep(0,1,(k-.77f)/.23f);
                    transform.position=Vector2.Lerp(origin,surfacing,sweep);
                    pitch=9*lift-6*slap;
                    y=.46f*lift-.13f*slap;
                    break;
                case Toll.TwinTide:
                    y=lift*(tide.returning ? .32f : .56f);
                    pitch=tide.returning ? -8*lift : 3*lift;
                    break;
                case Toll.Sound:
                    float move=Mathf.SmoothStep(0,1,(k-.19f)/.55f);
                    transform.position=Vector2.Lerp(origin,surfacing,move);
                    Dive(k>=.19f && k<.74f);
                    float under=Mathf.SmoothStep(0,1,(k-.08f)/.22f)*(1-Mathf.SmoothStep(0,1,(k-.63f)/.22f));
                    float surface=Mathf.Sin(Mathf.Clamp01((k-.74f)/.26f)*Mathf.PI);
                    y=.35f*surface-1.1f*under;
                    pitch=8*under-6*surface;
                    body.color=InlandCombat.A(new Color(.74f,.95f,1),1-.89f*under);
                    break;
                case Toll.Breach:
                    y=.66f*Mathf.Sin(Mathf.PI*Mathf.Clamp01((k-.34f)/.66f))-.18f*lift;
                    pitch=-7*lift;
                    break;
                case Toll.Undertow:
                    y=-.31f*lift+.14f*Mathf.Sin(k*4*Mathf.PI);
                    break;
            }
            // Arrow hits can rock the whale, but cannot replace a committed
            // attack drawing, obscure the guard cue or postpone a strike.
            if(!BankToFace(dt))
            {
                float kick=gold || Submerged ? 0 : Mathf.Sin(wince*Mathf.PI/FlinchLength);
                StrokePose(TollMove(),k,y+.057f*kick,pitch-3*kick,.076f*kick);
            }
            ChainPose(LinkCount(verse),LinkCount(verse),0,body.color.a);
            LightBell((gold ? 1 : .22f+.62f*k)*body.color.a);
            dial.transform.localPosition=resonance.transform.localPosition;
            dial.transform.localScale=Vector3.one*(4.9f-4.1f*k);
            dial.sortingOrder=-4;
            dial.color=InlandCombat.A(signal,gold ? 1 : .74f);
        }

        void TurnTide(float t)
        {
            heading=body.flipX ? 1 : -1;
            float lift=Mathf.Sin(Mathf.PI*t);
            StrokePose(verse==2 ? Stroke.FirstChain : Stroke.LastChain,t,
                .49f*lift,(verse==2 ? -8 : 11)*Mathf.Sin(Mathf.PI*2*t));
            LightBell(lift);
            ChainPose(LinkCount(verse-1),LinkCount(verse),t,1);
        }

        internal void WatchReveal(float t)
        {
            float lift=Mathf.SmoothStep(0,1,(t-.17f)/.23f);
            float land=Mathf.SmoothStep(0,1,(t-.45f)/.37f);
            float fade=Mathf.SmoothStep(0,1,(t-.195f)/.135f);
            float call=Mathf.Sin(Mathf.PI*Mathf.Clamp01((t-.28f)/.56f));
            shade.transform.localPosition=Vector2.down*(.32f+.65f*lift);
            shade.transform.localScale=new Vector3(3.45f+(1-lift)*3.8f,.62f+1.45f*(1-lift),1);
            shade.color=InlandCombat.A(new Color(.025f,.04f,.18f),.52f-.12f*lift);
            float pass=1-Mathf.SmoothStep(0,1,t/.24f);
            StrokePose(Stroke.Entrance,t,-1.16f+1.99f*lift-.83f*land+.76f*pass,-6*call,4.6f*pass);
            body.color=Color.Lerp(new Color(.02f,.18f,.38f,.66f),Color.white,fade);
            ChainPose(10,10,0,fade);
            LightBell(call);
            float age=Mathf.Clamp01((t-.16f)/.52f);
            Wake(t*3,-pass*6,.67f+.33f*fade,age,1.06f,4.6f*pass);
            CastSpray(age,1.06f);
            if(t>=1) return;
            if(revealBeat==0 && t>=.1f)
            {
                revealBeat++;
                voice.PlayOneShot(BossArt.Synth("whale song"),.5f);
                voice.PlayOneShot(BossArt.Synth("breaker"),.61f);
            }
            if(revealBeat==1 && t>=.36f) { revealBeat++; voice.PlayOneShot(BossArt.Synth("bell peal"),.54f); }
            if(revealBeat==2 && t>=.61f) { revealBeat++; voice.PlayOneShot(BossArt.Synth("handbell"),.31f); }
        }

        internal void SurfaceFree(float t)
        {
            const float release=.26f*2.1f;
            heading=body.flipX ? 1 : -1;
            float peak=Mathf.Sin(Mathf.Clamp01(t/1.84f)*Mathf.PI);
            float dive=Mathf.SmoothStep(0,1,(t-.92f)/1.05f);
            StrokePose(Stroke.Farewell,t/2.1f,peak*.94f-dive*1.52f,7*dive,-.74f*dive,t);
            body.color=InlandCombat.A(Color.Lerp(Color.white,Surf,dive),1-dive);
            shade.color=InlandCombat.A(Color.black,(1-dive)*.36f);

            // The brass separates at the first unburdened drawing. Fly it
            // from the old clapper socket to the sea, behind the near fin.
            float fall=Mathf.Clamp01((t-release)/.84f);
            looseBell.enabled=t>=release && fall<1;
            if(looseBell.enabled)
            {
                Vector2 start=WatchMotion.Get(WatchMotion.Pose.Lift).bell;
                start.y+=.94f*Mathf.Sin(release*Mathf.PI/1.84f);
                float y=Mathf.Lerp(start.y,-1.24f,fall)+4*fall*(1-fall)*1.61f;
                looseBell.transform.localPosition=new Vector2(heading*(-start.x-2.65f*fall),y);
                looseBell.flipX=body.flipX;
                looseBell.transform.localRotation=Quaternion.Euler(0,0,heading*fall*157);
                looseBell.color=InlandCombat.A(Color.white,Mathf.Clamp01((1-fall)*6));
            }
            LightBell(peak*(1-fall));
            ChainPose(t<release ? LinkCount(verse) : 0,0,Mathf.Clamp01(t/release),1-dive);
            float age=Mathf.Clamp01((t-.68f)/1.37f);
            Wake(watchTime+t,0,Mathf.Clamp01(2.1f-t),age,1.18f,0,(t-release-.76f)/.71f);
            CastSpray(age,1.18f);
        }
    }
}
