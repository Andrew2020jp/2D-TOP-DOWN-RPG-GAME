using UnityEngine;

namespace Cinderport
{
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
            public void Hide()
            {
                if(rim.enabled) rim.enabled=metal.enabled=false;
            }
            public void Place(Vector2 at,float angle,float thickness,float light,float glint,float spread=0)
            {
                if(light<=.001f) { Hide(); return; }
                if(!rim.enabled) rim.enabled=metal.enabled=true;
                rim.transform.localPosition=at;
                metal.transform.localPosition=at+Vector2.up*.025f;
                rim.transform.localScale=new Vector3(.49f+spread,thickness+.065f,1);
                metal.transform.localScale=new Vector3(.435f+spread,thickness,1);
                rim.transform.localRotation=metal.transform.localRotation=Quaternion.Euler(0,0,angle);
                rim.color=InlandCombat.A(rim.color,light);
                metal.color=InlandCombat.A(Color.Lerp(new Color(.68f,.62f,.69f),BrassTone,glint),light);
            }
        }

        // The three breaks release 4, 3 and 3 links. Loose metal leaves the
        // moving socket and lands at the same point as its own water jet.
        internal readonly struct FallingLink
        {
            internal readonly float delay,flight;
            internal readonly Vector2 from,to;

            internal FallingLink(Vector2 socket,int side,int index,int order)
            {
                delay=.053f*order;
                flight=.425f+.042f*order;
                from=Stretched(socket,side,index);
                // The free end goes first and furthest. Adjacent arcs fan out
                // instead of overtaking the links that have yet to break.
                to=new Vector2(from.x+side*(2.07f+.47f*Mathf.Max(0,3-order)),-1);
            }

            internal float Landing => delay+flight;
            internal Vector2 Position(float age)
            {
                float t=Mathf.Clamp01((age-delay)/flight);
                // Constant gravity. A later link leaves with more vertical speed.
                return Vector2.Lerp(from,to,t)+Vector2.up*(25*flight*flight*t*(1-t));
            }
        }

        Link[] watchChain;
        FallingLink[] falling;
        SpriteRenderer brokenClasp;
        int snappedTo=-1,looseCount,landed;
        float snappedAt;

        void RigChain()
        {
            watchChain=new Link[10];
            for(int i=0;i<watchChain.Length;i++) watchChain[i]=new Link(transform);
            falling=new FallingLink[watchChain.Length];
            brokenClasp=BossArt.NewSprite(transform,"Broken clasp",CompanionFlourish.Art(1,1),BrassTone,-3);
        }

        static int LinkCount(int phase)=>phase<=1 ? 10 : phase==2 ? 6 : 3;
        static Vector2 Stretched(Vector2 socket,int side,int i) =>
            socket+new Vector2(side*(.13f+.39f*i),.045f*i);

        void ChainPose(int count,float light,float pull=0,float shake=0,int flying=0)
        {
            int side=body.flipX ? -1 : 1;
            var socket=WatchPoint(watchFrame.link);
            float exposed=Mathf.SmoothStep(0,1,Mathf.Abs(heading)*1.6f);
            brokenClasp.enabled=false;
            for(int i=count+flying;i<watchChain.Length;i++) watchChain[i].Hide();
            for(int i=0;i<count;i++)
            {
                float bend=i/9f;
                var at=socket+new Vector2(side*(.13f+.314f*i)*exposed,-.04f-.112f*i);
                at.y+=bend*(.12f*Mathf.Sin(i*.8f+watchTime*3)-socket.y);
                at=Vector2.Lerp(at,Stretched(socket,side,i),pull);
                at.y+=shake*Mathf.Sin(i*.79f+.38f);
                float angle=side*Mathf.Lerp(-19+8*Mathf.Sin(i*.81f),6,pull);
                float glint=aiming ? Mathf.Clamp01(1-windup*1.6f) : .08f;
                watchChain[i].Place(at,angle,i%2==0 ? .23f : .12f,light*exposed,
                    Mathf.Max(glint,pull));
            }
        }

        void BreakChain(int before,int after,float time)
        {
            // In the farewell the whale turns to shore before the bell lifts.
            float snap=after==0 ? .32f : .22f;
            float linkAge=time-snap;
            float pull=Mathf.SmoothStep(0,1,time/(snap*.61f))*(1-Mathf.SmoothStep(0,1,linkAge/.19f));
            float tremor=.115f*pull*Mathf.Sin(time*68);
            if(linkAge<0)
            {
                looseCount=0;
                ChainPose(before,1,pull,tremor);
                return;
            }
            int side=body.flipX ? -1 : 1;
            if(snappedTo!=after)
            {
                snappedTo=after;
                snappedAt=after==0 ? watchTime+snap : watchTime-linkAge;
                landed=0;
                looseCount=before-after;
                var socket=WatchPoint(watchFrame.link);
                for(int j=0;j<looseCount;j++) falling[j]=new FallingLink(socket,side,before-1-j,j);
                voice.PlayOneShot(BossArt.Synth("blade clash"),.36f);
            }
            ChainPose(after,1,pull,tremor,looseCount);
            for(int j=0;j<looseCount;j++)
            {
                var part=falling[j];
                var link=watchChain[before-1-j];
                if(linkAge>=part.Landing)
                {
                    if(j==landed)
                    {
                        link.Hide();
                        landed++;
                        voice.PlayOneShot(BossArt.Synth("splash"),.105f);
                    }
                    continue;
                }
                float t=Mathf.Clamp01((linkAge-part.delay)/part.flight);
                float tilt=side*(6+(j%2==0 ? 395 : -292)*t);
                float weight=Mathf.SmoothStep(0,1,t*5);
                float width=.16f+.21f*Mathf.Abs(Mathf.Sin(7*t+1.57f*j));
                link.Place(part.Position(linkAge),tilt,width,1,1-.44f*t,.14f*weight);
            }
            float flash=Mathf.Clamp01(linkAge/.245f);
            brokenClasp.enabled=flash<1;
            if(brokenClasp.enabled)
            {
                brokenClasp.transform.localPosition=falling[0].from;
                brokenClasp.transform.localScale=Vector3.one*(.28f+Mathf.Sin(flash*Mathf.PI)*.72f);
                brokenClasp.transform.localRotation=Quaternion.Euler(0,0,side*flash*134);
                brokenClasp.color=InlandCombat.A(BrassTone,(1-flash)*(HarborSettings.Flashes ? 1 : .53f));
            }
        }

        void ChainSplashes(float time,float waterline)
        {
            float linkAge=time-snappedAt;
            for(int j=0;j<looseCount;j++)
            {
                var part=falling[j];
                float t=(linkAge-part.Landing)/.35f;
                if(t<=0 || t>=1) continue;
                float x=152+part.to.x*WatchWater.Scale;
                wake.Splash(x,waterline,-10,16,t,j*83,4);
                wake.Splash(x,waterline,13,20,t,j*79+31,5);
                wake.Ripple(x,waterline,3+16*t,2+4*t,linkAge,WatchWater.Fade(WatchWater.Ice,1-t));
            }
        }
    }
}
