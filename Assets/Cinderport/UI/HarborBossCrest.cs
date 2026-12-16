using UnityEngine;
using UnityEngine.UI;

namespace Cinderport
{
    // A single UI mesh for the gilded lines, moving emblems and drifting sparks.
    // Drawn in canvas units, independent of scene lighting and the world camera.
    internal sealed class HarborBossCrest : Graphic
    {
        internal int boss;
        internal float gap;
        float time, reveal;
        Color ink, gold;
        VertexHelper mesh;

        internal void Draw(float seconds, float open)
        {
            time=seconds;
            reveal=open;
            SetVerticesDirty();
        }

        static Vector2 Polar(float angle,float radius) =>
            new Vector2(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius);

        static Color Fade(Color c,float a) { c.a*=a; return c; }

        void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color near,Color far)
        {
            int n=mesh.currentVertCount;
            mesh.AddVert(a,near,Vector2.zero);
            mesh.AddVert(b,near,Vector2.zero);
            mesh.AddVert(c,far,Vector2.zero);
            mesh.AddVert(d,far,Vector2.zero);
            mesh.AddTriangle(n,n+1,n+2);
            mesh.AddTriangle(n,n+2,n+3);
        }

        void Stroke(Vector2 a,Vector2 b,float width,Color tint)
        {
            Vector2 normal=Vector2.Perpendicular(b-a).normalized*(width*.5f);
            Quad(a+normal,a-normal,b-normal,b+normal,tint,tint);
        }

        void Jewel(Vector2 p,float angle,float length,float width,Color tint)
        {
            Vector2 u=Polar(angle,length), v=Vector2.Perpendicular(Polar(angle,width));
            Quad(p-u,p+v,p+u,p-v,Fade(tint,.32f),tint);
            Stroke(p-u,p+u,1,tint);
        }

        void Arc(Vector2 p,float radius,float angle,float span,Color tint,float width=2)
        {
            Vector2 a=p+Polar(angle,radius);
            int steps=Mathf.Max(4,Mathf.CeilToInt(Mathf.Abs(span)*radius/11));
            for(int i=1;i<=steps;i++)
            {
                Vector2 b=p+Polar(angle+span*i/steps,radius);
                Stroke(a,b,width,tint);
                a=b;
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            mesh=vh;
            ink=color;
            gold=new Color(1,.81f,.45f);
            if(gap>0) Flourish();
            else
            {
                const float turn=2*Mathf.PI;
                for(int i=0;i<8;i++)
                {
                    float a=i*turn/8+time*.12f;
                    Arc(Vector2.zero,199,a,.72f*reveal,Fade(gold,.72f));
                    Arc(Vector2.zero,205,a,.33f*reveal,Fade(ink,.55f),1);
                    Jewel(Polar(a-.03f,199),a,10,4,gold);
                }
                Arc(Vector2.zero,169,-time*.3f,turn*reveal,Fade(ink,.42f));
                Motif();
                for(int i=0;i<70;i++)
                {
                    float s=Mathf.Repeat(time*(.24f+i%5*.035f)+i*.618f,1);
                    float a=i*2.4f+time*.09f;
                    float size=(2+i%6)*Mathf.Sin(s*Mathf.PI);
                    Vector2 p=Polar(a,140+150*(boss==10?1-s:s));
                    Jewel(p,a,size,size*.42f,i%3==0?gold:ink);
                }
            }
            mesh=null;
        }

        void Motif()
        {
            float t=time;
            const float turn=2*Mathf.PI;
            switch(boss)
            {
                case 0: // Furnace vents flare in sequence.
                    for(int i=0;i<30;i++)
                    {
                        float a=turn*i/30;
                        float h=52+38*Mathf.Sin(i*7.5f-t*6);
                        Vector2 p=Polar(a,171);
                        Quad(p+Polar(a-1.57f,11),p+Polar(a+1.57f,11),Polar(a+.034f,181+h),
                            Polar(a+.034f,181+h),ink,Fade(gold,.05f));
                    }
                    break;
                case 1: // A succession of curling breakers.
                    for(int i=0;i<9;i++)
                    {
                        float a=turn*i/9-t*.21f;
                        Arc(Polar(a,198),49,a-1.4f,3.8f,ink,5);
                        Arc(Polar(a,210),31,a-1.4f,4.4f,Fade(ink,.65f));
                        Jewel(Polar(a+.27f,243),a+.7f,11,5,gold);
                    }
                    break;
                case 2: // Crown and bouncing pearls.
                    for(int i=-6;i<=6;i++)
                    {
                        float a=1.571f+i*.22f;
                        float r=241+17*Mathf.Cos(i*1.57f+t*2);
                        Stroke(Polar(a-.11f,198),Polar(a,r),4,gold);
                        Stroke(Polar(a,r),Polar(a+.11f,198),4,gold);
                        Jewel(Polar(a,r),a,12,8,ink);
                        Arc(Polar(-a,r-20),6+i%3,0,turn,ink,3);
                    }
                    break;
                case 3: // Mausoleum lanterns trail long tongues of ghost fire.
                    for(int i=0;i<9;i++)
                    {
                        float a=turn*i/9;
                        Vector2 p=Polar(a,213)+Vector2.up*14*Mathf.Sin(t*4+i);
                        Arc(p,15,0,turn,ink,3);
                        Jewel(p,1.57f,14,9,gold);
                        for(int j=0;j<8;j++)
                        {
                            Vector2 q=p+new Vector2(10*Mathf.Sin(t*4+j*.52f+i),j*8);
                            Jewel(q,1.57f,12,9-j,Fade(ink,1-j*.12f));
                        }
                    }
                    break;
                case 12:
                case 4: // Alternating facets catch the light.
                    for(int i=0;i<16;i++)
                    {
                        float a=turn*i/16+t*.09f;
                        float l=36+i%2*28+9*Mathf.Sin(4*t+i);
                        Jewel(Polar(a,202),a,l,17,ink);
                        Stroke(Polar(a,202+l),Polar(a+.084f,202),2,Color.white);
                    }
                    break;
                case 5: // Two staggered whorls of barbed briar.
                    for(int i=0;i<28;i++)
                    {
                        float a=turn*i/28;
                        Vector2 Vine(float x)=>Polar(x,211+27*Mathf.Sin(4*x+t*3));
                        Stroke(Vine(a),Vine(a+turn/28),5,ink);
                        Jewel(Vine(a)+Polar(a+.65f,18),a+.65f,23,7,i%3==0?gold:ink);
                    }
                    break;
                case 6: // Draw the spokes first, then stitch the rings.
                    for(int i=0;i<12;i++)
                    {
                        float a=turn*i/12;
                        Stroke(Vector2.zero,Polar(a,280),2,ink);
                        for(int j=0;j<4;j++)
                        {
                            float r=132+41*j;
                            Vector2 knot=Polar(a+.262f,r*.89f);
                            Color silk=Fade(ink,Mathf.Clamp01(t*4-j*.52f));
                            Stroke(Polar(a,r),knot,2,silk);
                            Stroke(knot,Polar(a+turn/12,r),2,silk);
                        }
                    }
                    break;
                case 7: // Counter-rotating copper escapement.
                    for(int i=0;i<24;i++)
                    {
                        float a=turn*i/24-t*.32f;
                        Stroke(Polar(a,209),Polar(a,238),24,ink);
                        Stroke(Polar(-a,152),Polar(-a,175),9,gold);
                    }
                    Arc(Vector2.zero,208,0,turn,ink,10);
                    break;
                case 8: // Orbiting eclipses.
                    for(int i=0;i<7;i++)
                    {
                        float a=turn*i/7+t*.21f;
                        Vector2 moon=Polar(a,218);
                        Arc(moon,26,a-2,4,ink,6);
                        Arc(moon-Polar(a,17),29,a-1.35f,2.7f,gold);
                        Jewel(moon-Polar(a,20),a,9,4,Color.white);
                    }
                    break;
                case 9: // A ship's wheel in driving rain.
                    for(int i=0;i<10;i++)
                    {
                        float a=turn*i/10+.4f*Mathf.Sin(t*2);
                        Stroke(Polar(a,134),Polar(a,245),8,ink);
                        Jewel(Polar(a,247),a,19,10,gold);
                    }
                    for(int i=0;i<40;i++)
                    {
                        Vector2 p=new Vector2(Mathf.Repeat(i*79-t*125,500)-250,260-Mathf.Repeat(i*59+t*400,520));
                        Stroke(p,p+new Vector2(8,26),2,Fade(ink,.6f));
                    }
                    break;
                case HarborAftermath.Knight: // Broken crown over ripples.
                    for(int side=-1;side<=1;side+=2)
                    {
                        Vector2 point=new Vector2(0,210);
                        for(int k=1;k<=6;k++)
                        {
                            var next=new Vector2(side*k*29,(k%2==0?210:172)-k*k*2);
                            if(k!=4 || side<0) Stroke(point,next,5,gold);
                            Jewel(next,1.57f,9,4,ink);
                            point=next;
                        }
                    }
                    for(int k=0;k<4;k++)
                    {
                        float w=174-31*k+10*Mathf.Sin(t*5+k);
                        float y=-164-15*k;
                        Stroke(new Vector2(-w,y),new Vector2(w,y),3,Fade(ink,1-k*.2f));
                    }
                    break;
                case 14:
                case 10: // A collapsing constellation.
                    for(int i=0;i<9;i++)
                    {
                        float a=turn*i/9+t*.32f;
                        float r=238+15*Mathf.Sin(t*4);
                        Stroke(Polar(a,r),Polar(a+turn*4/9,r),2,Fade(ink,.8f));
                        Jewel(Polar(a,r),1.57f,21,6,gold);
                        Jewel(Polar(a,r),0,15,4,Color.white);
                    }
                    break;
                case 13:
                case 11: // Two layers of unfolding petals.
                    for(int i=0;i<18;i++)
                    {
                        float a=turn*i/18+t*.13f;
                        float l=44+16*Mathf.Sin(i*3.14f+t*3);
                        Jewel(Polar(a,202),a,l,26,ink);
                        Jewel(Polar(a+.17f,189),a+.17f,35,11,gold);
                    }
                    break;
            }
        }

        void Flourish()
        {
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=-2;i<=2;i++)
                {
                    Vector2 tip=new Vector2(side*(68-12*Mathf.Abs(i)),i*10);
                    Vector2 origin=Vector2.right*side*gap;
                    Stroke(origin,origin+tip*reveal,2,i==0?gold:ink);
                    Jewel(origin+tip*reveal,0,7,3,gold);
                }
                for(int i=0;i<16;i++)
                {
                    float s=Mathf.Repeat(time*.84f+i*.618f,1);
                    Vector2 p=new Vector2(side*(gap+28+98*s),Mathf.Sin(i*8)*s*52);
                    Jewel(p,i,6*(1-s),3*(1-s),i%2==0?ink:gold);
                }
            }
        }
    }
}
