using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace Cinderport
{
    // One transparent mesh between the unmodified illustration and its caption.
    // Anchors use a 640 x 360 proof of the full image, measured from the top left.
    internal sealed class HarborLoadingMotion : Graphic
    {
        internal string illustration;
        double began;
        float t;
        VertexHelper mesh;
        static readonly Color Gold=new Color(1,.69f,.20f), Warm=new Color(1,.95f,.69f),
            Ice=new Color(.72f,.96f,1), Rose=new Color(1,.63f,.83f), Fire=new Color(1,.35f,.04f);
        static readonly Vector2 Center=new Vector2(.5f,.5f);

        // Sample the whole sprite for halos, just its solid centre for pixel strokes.
        public override Texture mainTexture => BossArt.SoftDisc.texture;

        protected override void OnEnable()
        {
            began=Time.unscaledTimeAsDouble;
            base.OnEnable();
        }

        void Update() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            mesh=vh;
            t=(float)(Time.unscaledTimeAsDouble-began);
            switch(illustration)
            {
                case "LoadingHarbor": Harbor(); break;
                case "LoadingWood": Wood(); break;
                case "LoadingCoast": case "LoadingAtoll": Coast(); break;
                case "LoadingGrove": Grove(); break;
                case "LoadingBriar": Briar(); break;
                case "LoadingRuins": Ruins(); break;
                case "LoadingForge": Forge(); break;
                case "LoadingStars": Stars(); break;
                case "LoadingInn": Inn(); break;
                case "LoadingReeds": Reeds(); break;
                case "LoadingTrail": Camp(); break;
            }
            mesh=null;
        }

        static Color Fade(Color c,float opacity) { c.a=Clamp01(opacity); return c; }
        static float Wave(float angle) => .5f+.5f*Sin(angle);
        // Stagger cycles so even a short gate transition opens mid-action.
        float Phase(int i,float speed) => Repeat(t*speed+i*.618034f+.17f,1);
        static float Seed(int i) => Repeat(i*.381966f+i*i*.0721f,1);
        static Vector2 Local(Vector2 p) => new Vector2(2*Clamp(p.x,0,640)-640,360-2*Clamp(p.y,0,360));

        void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color start,Color end,bool soft=false)
        {
            int n=mesh.currentVertCount;
            mesh.AddVert(Local(a),start,soft ? Vector2.zero : Center);
            mesh.AddVert(Local(b),start,soft ? Vector2.up : Center);
            mesh.AddVert(Local(c),end,soft ? Vector2.one : Center);
            mesh.AddVert(Local(d),end,soft ? Vector2.right : Center);
            mesh.AddTriangle(n,n+1,n+2);
            mesh.AddTriangle(n,n+2,n+3);
        }

        void Glow(Vector2 p,float radius,Color tint,float alpha)
        {
            var x=Vector2.right*radius;
            var y=Vector2.up*radius;
            var c=Fade(tint,alpha);
            Quad(p-x-y,p-x+y,p+x+y,p+x-y,c,c,true);
        }

        void Line(Vector2 a,Vector2 b,float thickness,Color c,bool trail=false)
        {
            var v=Vector2.Perpendicular(b-a).normalized*(thickness*.5f);
            Quad(a-v,a+v,b+v,b-v,trail ? Fade(c,0) : c,c);
        }

        void Spark(Vector2 p,float size,Color hue,float light)
        {
            Glow(p,5*size,hue,.65f*light);
            Line(p-Vector2.right*size*.5f,p+Vector2.right*size*.5f,size,Fade(Warm,light));
        }

        void Glint(float x,float y,float size,float phase,Color hue)
        {
            if(!HarborSettings.Flashes) return;
            float a=Pow(Wave(t*4.8f+phase),5);
            if(a<.02f) return;
            var p=new Vector2(x,y);
            Glow(p,size*2,hue,a*.7f);
            for(int i=0;i<4;i++)
            {
                var dir=(i%2==0 ? Vector2.right : Vector2.up)*(i<2 ? 1 : -1);
                Line(p+dir*size*a,p,1.2f,Fade(Color.white,a),true);
            }
        }

        void Lamp(float x,float y,float radius)
        {
            float flicker=HarborSettings.Flashes ? .13f*Sin(7*t+x)+.08f*Sin(13*t+y) : 0;
            Glow(new Vector2(x,y),radius*(1+flicker),Gold,.47f+flicker);
        }

        // Light catches short moving wave crests. The shore and its silhouettes stay fixed.
        void Water(float x,float y,float width,float height,Color tint)
        {
            for(int i=0;i<24;i++)
            {
                float u=Phase(i,.6f+.5f*Seed(i));
                float px=x+Seed(i+14)*width+7*Sin(i+t*3);
                float py=y+Seed(i+7)*height+u*2;
                float half=(1+Seed(i+2)*7)*Sin(PI*u);
                Line(new Vector2(px-half,py),new Vector2(px+half,py),.9f,Fade(tint,.83f*Sin(PI*u)));
            }
        }

        void Ripples(float x,float y,float radius,Color tint)
        {
            for(int i=0;i<2;i++)
            {
                float u=Repeat(t*.92f+i*.5f+.09f,1);
                float r=radius*(.22f+.78f*u);
                for(int j=0;j<32;j++)
                {
                    float a=j*PI/16;
                    float light=Sin(PI*u)*(.46f+.4f*Sin(5*a+t*4));
                    if(light<.1f) continue;
                    Vector2 Ring(float angle) => new Vector2(x+r*Cos(angle),y+r*.13f*Sin(angle));
                    Line(Ring(a),Ring(a+.19f),.95f,Fade(tint,light));
                }
            }
        }

        // Fan of droplets with separate flight times, descending under gravity.
        void Spray(float x,float y,float reach,float height)
        {
            for(int i=0;i<19;i++)
            {
                float h=height*(.2f+.8f*Seed(i+4));
                float u=Phase(i,Sqrt(90/h));
                float dx=reach*(.15f+.85f*Seed(i+7))*(i%2==0 ? 1 : -1);
                var p=new Vector2(x+dx*u,y-4*h*u*(1-u));
                var tangent=new Vector2(dx,4*h*(2*u-1)).normalized;
                float light=Sin(PI*u);
                Glow(p,4,Ice,light*.6f);
                Line(p-tangent*(2+Seed(i)*3),p,1.4f,Fade(Ice,light),true);
            }
        }

        void Fireflies(float x,float y,float width,float height)
        {
            for(int i=0;i<13;i++)
            {
                float a=t*(1.2f+Seed(i))+i*2.4f;
                var p=new Vector2(x+width*Seed(i+2)+15*Cos(a),y+height*Seed(i+9)+10*Sin(a*1.6f));
                float light=.25f+.75f*Wave(2*a);
                Glow(p,10+7*light,Gold,.75f*light);
                Spark(p,1.4f+Seed(i)*1.8f,Gold,light);
            }
        }

        void Petals(float x,float width,Color tint)
        {
            for(int i=0;i<12;i++)
            {
                float u=Phase(i,.28f+.18f*Seed(i+3));
                float a=i*5+t*4;
                var p=new Vector2(x+width*Seed(i+4)+18*Sin(a*.65f)+25*u,12+243*u);
                float size=2+Seed(i)*2;
                var axis=new Vector2(Cos(a),Sin(a))*size;
                var fold=Vector2.Perpendicular(axis)*(.13f+.6f*Wave(a*.72f));
                float light=Sin(PI*u);
                Quad(p-axis,p-fold,p+axis,p+fold,Fade(tint,light),Fade(Warm,.86f*light));
            }
        }

        void Birds(float x,float y,float span,Color tint)
        {
            for(int i=0;i<4;i++)
            {
                float u=Phase(i,.29f);
                var p=new Vector2(x+span*u,y+i*7+4*Sin(6*u+i));
                float size=4+Seed(i+1)*3;
                float lift=Sin(10*t+i*3);
                var wing=Fade(tint,Clamp01(5*Sin(PI*u)));
                for(int side=-1;side<=1;side+=2)
                {
                    var elbow=p+new Vector2(side*size*.52f,-size*(.32f+.38f*lift));
                    var tip=p+new Vector2(side*size,-size*lift);
                    Line(p,elbow,1.55f,wing);
                    Line(tip,elbow,1,wing,true);
                }
            }
        }

        void Flames(float x,float y,float height)
        {
            Lamp(x,y-height*.45f,height*1.8f);
            for(int i=0;i<7;i++)
            {
                float u=Phase(i,.9f+.7f*Seed(i));
                float h=height*(.6f+.35f*Sin(i*2+t*7));
                float drift=5*Sin(t*6+i);
                var p=new Vector2(x+(i-3)*height*.085f+u*drift,y-u*h);
                var d=new Vector2(drift,-h*.44f);
                var w=Vector2.right*(height*.085f*Sin(PI*u));
                Quad(p-w,p-d,p+w,p+d,Fade(Warm,.8f*Sin(PI*u)),Fade(Gold,.45f*Sin(PI*u)));
                Glow(p,h*.38f,Fire,.4f*Sin(PI*u));
            }
        }

        void Embers(float x,float y,float rise,float wind)
        {
            for(int i=0;i<32;i++)
            {
                float u=Phase(i,.52f+.64f*Seed(i+5));
                float dx=(Seed(i)-.5f)*(23+u*54)+wind*u+u*13*Sin(4*t+i);
                var p=new Vector2(x+dx,y-rise*u*(.46f+.54f*Seed(i+11)));
                float light=Sin(PI*Pow(u,.65f));
                Line(p+new Vector2(-wind*.05f,6),p,1.2f,Fade(Fire,light),true);
                Spark(p,1+1.8f*Seed(i+3),Fire,light);
            }
        }

        void Harbor()
        {
            Lamp(92,125,52);
            // The two lighthouse pulses echo the chapter's goodnight signal.
            float phase=Repeat(t+.12f,2.7f);
            float signal=HarborSettings.Flashes && phase<1.2f ? Pow(Sin(phase*PI/.6f),2) : 0;
            var light=new Vector2(573,34);
            var end=new Vector2(288,76+18*Sin(t*2.3f));
            Glow(light,32+18*signal,Gold,.35f+.54f*signal);
            for(int i=-8;i<8;i++)
            {
                float a=i/8f, b=(i+1)/8f;
                float alpha=(1-Abs((a+b)*.5f))*(.17f+.43f*signal);
                Quad(light+Vector2.up*(4*a),light+Vector2.up*(4*b),
                     end+Vector2.up*(32*b),end+Vector2.up*(32*a),Fade(Warm,alpha),Fade(Gold,0));
            }
            Water(325,175,54,77,Gold);
            Water(393,180,200,62,Ice);
            Ripples(310,223,37,Warm);
            Glint(175,231,8,.3f,Rose);
        }

        void Wood()
        {
            Lamp(123,75,43);
            Lamp(299,131,28);
            Fireflies(286,78,174,91);
            Petals(330,216,Gold);
            Water(427,216,125,22,Ice);
            Glint(187,217,8,0,Rose);
        }

        void Coast()
        {
            Birds(233,58,123,new Color(.15f,.25f,.42f));
            Water(158,161,193,28,Ice);
            Water(58,285,359,14,Warm);
            Spray(335,244,57,42);
            Spray(558,226,41,31);
            Glint(481,165,10,.1f,Rose);
            Glint(290,182,9,3,Ice);
        }

        void Grove()
        {
            // Both tiers of the cascade end in short, bright streaks of foam.
            for(int i=0;i<26;i++)
            {
                float u=Phase(i,1.6f);
                var p=i%2==0 ? new Vector2(14+33*Seed(i)+13*u,96+59*u*u) :
                               new Vector2(54+38*Seed(i)+18*u,158+50*u*u);
                Line(p-new Vector2(1+2*u,4+12*u),p,1.4f,Fade(Ice,.85f*Sin(PI*u)),true);
            }
            Water(127,209,211,47,Ice);
            Spray(451,290,92,53);
            Ripples(451,290,108,Ice);
            Glint(570,204,8,0,Rose);
        }

        void Briar()
        {
            Petals(83,216,Rose);
            Fireflies(192,124,137,72);
            Lamp(187,161,18);
            Glint(132,169,7,-1,Rose);
            Glint(447,271,8,.2f,Rose);
            Glint(280,59,6,2,Warm);
        }

        void Ruins()
        {
            Birds(480,126,115,Warm);
            Petals(165,112,Gold);
            // A pair of curved echoes propagates from each lip of the bell.
            for(int side=-1;side<=1;side+=2)
            for(int i=0;i<2;i++)
            {
                float u=Repeat(t*1.12f+.18f+i*.5f,1);
                float radius=12+u*41;
                Vector2 Echo(float a) => new Vector2(356+side*(56+radius*Cos(a)),91+side*14+radius*Sin(a));
                for(int j=-6;j<6;j++)
                {
                    float light=Sin(PI*u)*Cos(j*.26f);
                    Line(Echo(j*.12f),Echo((j+1)*.12f),1.5f,Fade(Warm,light));
                }
            }
            Glint(357,93,10,.6f,Gold);
            Glint(120,257,8,-1,Rose);
        }

        void Forge()
        {
            Lamp(66,59,31);
            Flames(559,234,58);
            Embers(533,222,190,-43);
            Glint(129,194,8,-.5f,Rose);
        }

        // Trace the bends already painted into the observatory sky.
        static readonly Vector2[] Starlight={
            new Vector2(139,279), new Vector2(165,270), new Vector2(218,262),
            new Vector2(244,250), new Vector2(221,240), new Vector2(202,211),
            new Vector2(199,185), new Vector2(229,171), new Vector2(267,159),
            new Vector2(277,148), new Vector2(260,140), new Vector2(202,128),
            new Vector2(181,116), new Vector2(196,104), new Vector2(242,92),
            new Vector2(267,81), new Vector2(248,63), new Vector2(189,43)
        };

        void Stars()
        {
            // Follow the painted spiral from the pool up into the night sky.
            for(int i=0;i<22;i++)
            {
                float u=Repeat(.29f*t-i*.007f+.59f,1);
                float index=u*(Starlight.Length-1);
                int j=FloorToInt(index);
                var p=Vector2.Lerp(Starlight[j],Starlight[j+1],index-j);
                Spark(p,2.6f-i*.08f,Rose,(1-i/22f)*Sin(PI*u));
            }
            float phase=Repeat(t*.72f+.14f,1);
            var star=new Vector2(288-160*phase,20+56*phase);
            Line(star+new Vector2(56,-19),star,1.6f,Fade(Ice,Sin(phase*PI)),true);
            Spark(star,4,Ice,Sin(phase*PI));
            Glint(159,36,12,.2f,Ice);
            Glint(534,184,9,-1,Rose);
            Water(53,245,287,35,Rose);
        }

        void Inn()
        {
            // Leave gaps for the three vertical mullions and both horizontal bars.
            for(int i=0;i<66;i++)
            {
                float x=459+Seed(i)*177;
                float top=x<501 ? 85 : x<596 ? 30 : 44;
                float u=Phase(i,1.1f+Seed(i+2));
                float y=top+(189-top)*u;
                x-=u*8;
                if(Abs(x-501)<4 || Abs(x-557)<4 || Abs(x-622)<4 ||
                   Abs(y-(124-.06f*(x-550)))<10 || Abs(y-(56-.12f*(x-550)))<10) continue;
                var p=new Vector2(x,y);
                Line(p,p+new Vector2(-2,11),.9f,Fade(Ice,.67f*Sin(PI*u)),true);
            }
            Lamp(413,71,52);
            Flames(63,242,25);
            for(int i=0;i<14;i++)
            {
                float u=Phase(i,.82f);
                var p=new Vector2(320+64*Seed(i)+6*Sin(t*4+i),155-87*u);
                Spark(p,1.6f,Gold,.94f*Sin(PI*u));
            }
            Glint(186,251,8,.2f,Rose);
        }

        void Reeds()
        {
            Water(455,138,55,85,Warm);
            Water(497,197,108,29,Ice);
            Ripples(466,255,129,Warm);
            Ripples(548,181,38,Ice);
            Spray(465,254,67,58);
            Glint(140,183,9,0,Rose);
        }

        void Camp()
        {
            Lamp(118,61,27);
            Flames(168,158,52);
            Embers(168,140,122,28);
            Glint(360,196,6,-.3f,Rose);
        }
    }
}
