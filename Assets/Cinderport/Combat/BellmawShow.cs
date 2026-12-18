using UnityEngine;

namespace Cinderport
{
    // World-space choreography for B17. The three authored poses all retain
    // the same scale. The entrance and farewell advance on the UI clock.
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

        Link[] watchChain;
        SpriteRenderer[] fountain, glints, ripples;
        SpriteRenderer chime,answerBeam,answerStar,brokenClasp;
        Vector2 answerFrom,answerTo;
        float answerAge=1;
        float splashTime=1, surgeSize;
        int revealBeat;

        void RigWatch()
        {
            watchChain=new Link[10];
            for(int i=0;i<watchChain.Length;i++) watchChain[i]=new Link(transform);
            fountain=new SpriteRenderer[4];
            for(int i=0;i<fountain.Length;i++)
                fountain[i]=BossArt.NewSprite(transform,"Whale spray",WatchBreakers.Plume,Color.white,-12);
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
            chime.enabled=answerBeam.enabled=answerStar.enabled=brokenClasp.enabled=false;
            CastSpray(1,1);
            ChainPose(10,10,0,1);
        }

        // The counter has already landed. A single gold line draws the eye
        // from the guard to the bell and then collapses towards the impact.
        void SendEcho(Vector2 from)
        {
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
            // The last painted iron link is in a different place in each PNG.
            Vector2 socket=body.sprite==whaleCall ? new Vector2(1.55f,.32f) :
                body.sprite==whaleRise ? new Vector2(1.08f,-.02f) : new Vector2(1.33f,-.16f);
            socket.x*=side;
            socket=(Vector2)(body.transform.localRotation*(Vector3)socket+body.transform.localPosition);
            float spark=Mathf.Sin(Mathf.PI*Mathf.Min(1,release*1.9f));
            brokenClasp.enabled=before>after && spark>.01f;
            for(int i=0;i<watchChain.Length;i++)
            {
                bool loose=i>=after;
                float t=loose ? Mathf.Clamp01(release*1.35f-.08f*(i-after)) : 0;
                float bend=i/9f;
                var at=socket+new Vector2(side*(.13f+.314f*i),-.04f-.112f*i);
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
                watchChain[i].Place(at,angle,i%2==0 ? .23f : .12f,i>=before ? 0 : light*(1-t*t),glint);
            }
        }

        void CastSpray(float t,float force)
        {
            float height=Mathf.Sin(Mathf.PI*t);
            float bright=HarborSettings.Flashes ? 1 : .62f;
            for(int i=0;i<fountain.Length;i++)
            {
                var fan=fountain[i];
                fan.enabled=t<1 && t>0;
                if(!fan.enabled) continue;
                int side=i%2==0 ? -1 : 1, tier=i/2;
                float h=(tier==0 ? 3.08f : 1.71f)*force*height*(side>0 ? 1 : .88f);
                float w=(tier==0 ? 2.38f : 2.76f)*force;
                fan.flipX=side<0;
                fan.transform.localScale=new Vector3(w,h,1);
                fan.transform.localPosition=new Vector2(side*(1.26f+t*force*(1.65f+tier*1.54f)),
                    -1.13f+h*.5f+tier*.09f);
                fan.color=InlandCombat.A(tier==0 ? Color.white : new Color(.69f,.98f,1),
                    Mathf.Min(1,height*3)*(.52f+.48f*bright));
            }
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
            bool call=body.sprite==whaleCall;
            var mouth=body.sprite==whaleRest ? new Vector2(-.19f,.08f) :
                call ? new Vector2(-.27f,.29f) : new Vector2(-.13f,.34f);
            if(body.flipX) mouth.x=-mouth.x;
            resonance.transform.localPosition=body.transform.localPosition+body.transform.localRotation*(Vector3)mouth;
            resonance.transform.localScale=Vector3.one*(2.45f+2.08f*light);
            float alpha=HarborSettings.Flashes ? 1 : .51f;
            resonance.color=InlandCombat.A(BrassTone,light*alpha);
            chime.enabled=light>.36f && call;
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
                float trailing=-Mathf.Sign(tide.slope);
                Vector2 tail=transform.position+body.transform.localPosition+
                    body.transform.localRotation*new Vector3(trailing*1.26f,1.02f);
                InlandFade.Create(transform.parent,WatchBreakers.Plume,tail,
                    new Vector3(1.3f,1.2f,1),new Vector3(4.75f,3.85f,1),Color.white,.94f,.46f,-6,
                    trailing<0,Quaternion.Euler(0,0,-trailing*27));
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

        void FloatOnTide()
        {
            float roll=Mathf.Sin(watchTime*3.4f);
            foam.transform.localPosition=Vector2.down*.94f;
            foam.transform.localScale=new Vector3(3.8f+.33f*roll,.97f-.16f*roll,1);
            foam.color=InlandCombat.A(Surf,.52f-.13f*roll);
            body.transform.localRotation=Quaternion.identity;
            body.transform.localPosition=Vector2.up*(.13f*roll);
            body.sprite=whaleRest;
            LightBell(.18f);
            ChainPose(LinkCount(verse),LinkCount(verse),0,1);
            if(splashTime<1)
            {
                splashTime=Mathf.Min(1,splashTime+Time.deltaTime*1.32f);
                CastSpray(splashTime,surgeSize);
            }
        }

        void SingToll(float k,bool gold,Color signal)
        {
            float lift=Mathf.Sin(k*Mathf.PI);
            body.sprite=k>.67f ? whaleCall : whaleRise;
            body.transform.localPosition+=Vector3.up*(.41f*lift);
            if(note==Toll.Crosswake)
            {
                // The tail rises as the nose dips, then slaps the surface.
                float sign=Mathf.Sign(tide.slope);
                float sweep=Mathf.SmoothStep(0,1,(k-.23f)/.69f);
                float slap=Mathf.SmoothStep(0,1,(k-.77f)/.23f);
                transform.position=Vector2.Lerp(origin,surfacing,sweep);
                body.sprite=k<.23f ? whaleRest : k<.78f ? whaleRise : whaleCall;
                body.transform.localRotation=Quaternion.Euler(0,0,sign*(-22*lift+31*slap));
                body.transform.localPosition=Vector2.up*(.48f*lift-.32f*slap);
                foam.transform.localPosition=new Vector2(-sign*lift*.68f,-.97f);
                foam.transform.localScale=new Vector3(3.8f+lift*2.5f,1.12f,1);
            }
            else if(note==Toll.TwinTide)
            {
                body.sprite=k>.47f ? whaleCall : whaleRise;
                body.transform.localPosition=Vector2.up*(lift*(tide.returning ? .32f : .62f));
                foam.transform.localScale=new Vector3(4.2f+lift*2,1.6f-lift*.53f,1);
            }
            else if(note==Toll.Sound)
            {
                float move=Mathf.SmoothStep(0,1,(k-.19f)/.55f);
                transform.position=Vector2.Lerp(origin,surfacing,move);
                Dive(k>=.19f && k<.74f);
                float under=Mathf.SmoothStep(0,1,lift*1.3f);
                body.transform.localPosition=Vector2.down*(1.1f*under);
                body.color=InlandCombat.A(new Color(.74f,.95f,1),1-.89f*under);
                foam.transform.localScale=new Vector3(4.4f+lift,1.1f+lift,1);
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
            body.sprite=t<.26f || t>.8f ? whaleRise : whaleCall;
            body.transform.localPosition=Vector2.up*(.49f*Mathf.Sin(Mathf.PI*t));
            LightBell(Mathf.Sin(Mathf.PI*t));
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
            foam.transform.localPosition=Vector2.down*.95f;
            foam.transform.localScale=new Vector3(3.4f+5.3f*lift-4.9f*land,1+.74f*lift-.75f*land,1);
            foam.color=InlandCombat.A(Surf,.6f);
            body.sprite=t<.18f ? whaleRest : t<.34f ? whaleRise : t<.72f ? whaleCall : whaleRest;
            float pass=1-Mathf.SmoothStep(0,1,t/.24f);
            body.transform.localPosition=new Vector2(4.6f*pass,-1.16f+1.99f*lift-.83f*land+.76f*pass);
            body.color=Color.Lerp(new Color(.02f,.18f,.38f,.66f),Color.white,fade);
            ChainPose(10,10,0,fade);
            LightBell(call);
            CastSpray(Mathf.Clamp01((t-.16f)/.52f),1.06f);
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
            body.transform.localRotation=Quaternion.identity;
            body.sprite=t<.52f ? whaleCall : whaleRise;
            float peak=Mathf.Sin(Mathf.Clamp01(t/1.84f)*Mathf.PI);
            float dive=Mathf.SmoothStep(0,1,(t-.8f)/1.12f);
            body.transform.localPosition=Vector2.up*(peak*1.1f-dive*1.52f);
            body.color=InlandCombat.A(Color.Lerp(Color.white,Surf,dive),1-dive);
            shade.color=InlandCombat.A(Color.black,(1-dive)*.36f);
            LightBell(peak);
            ChainPose(LinkCount(verse),0,Mathf.Clamp01(t/.91f),1-dive);
            CastSpray(Mathf.Clamp01((t-.68f)/1.37f),1.18f);
            foam.transform.localScale=new Vector3(3.3f+4*dive,1.05f+2*dive,1);
            foam.color=InlandCombat.A(Surf,Mathf.Clamp01(2.1f-t)*.75f);
        }
    }
}
