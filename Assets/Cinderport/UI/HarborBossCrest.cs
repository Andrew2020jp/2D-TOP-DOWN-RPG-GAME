using UnityEngine;
using UnityEngine.UI;

namespace Cinderport
{
    // A single UI mesh for the gilded lines, moving emblems and drifting sparks.
    // Drawn in canvas units, independent of scene lighting and the world camera.
    internal sealed class HarborBossCrest : Graphic
    {
        internal int boss;
        internal bool awakening;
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

        // The dial and eclipse line up with the corresponding 16:9 key art.
        void Awakening()
        {
            bool copper=boss==HarborAftermath.SecretOffset;
            // Shade the full title area, even where a claw or wing catches light.
            Vector2 title=-(Vector2)rectTransform.anchoredPosition;
            Color shade=new Color(.027f,.035f,.116f,.76f);
            for(int i=0;i<16;i++)
            {
                float top=360-i*45, bottom=top-45;
                float alpha=Mathf.SmoothStep(1,0,(Mathf.Abs(top-20)-102)/244);
                float next=Mathf.SmoothStep(1,0,(Mathf.Abs(bottom-20)-102)/244);
                for(int j=0;j<2;j++)
                {
                    float x0=j==0 ? -640 : -108, x1=j==0 ? -108 : 112;
                    int n=mesh.currentVertCount;
                    mesh.AddVert(title+new Vector2(x0,bottom),Fade(shade,next),Vector2.zero);
                    mesh.AddVert(title+new Vector2(x0,top),Fade(shade,alpha),Vector2.zero);
                    mesh.AddVert(title+new Vector2(x1,top),Fade(shade,j==0 ? alpha : 0),Vector2.zero);
                    mesh.AddVert(title+new Vector2(x1,bottom),Fade(shade,j==0 ? next : 0),Vector2.zero);
                    mesh.AddTriangle(n,n+1,n+2);
                    mesh.AddTriangle(n,n+2,n+3);
                }
            }
            float t=time;
            float power=HarborSettings.Flashes ? 1 : .46f;
            float beat=Mathf.Max(0,t-.57f);
            if(copper)
            {
                float angle=1.57f+Mathf.Max(0,1-t*1.75f)*5;
                Stroke(Vector2.zero,Polar(angle,96),3,Fade(Color.cyan,Mathf.Clamp01(1-beat*2)));
                for(int i=0;i<12;i++)
                {
                    float a=Mathf.PI*i/6;
                    Jewel(Polar(a,143),a,7,3,Fade(gold,power*reveal));
                }
                if(beat<=0) return;
                for(int i=0;i<70;i++)
                {
                    float u=beat-.008f*(i%15);
                    if(u<0 || u>.94f) continue;
                    Vector2 p=new Vector2(85,-294);
                    Vector2 v=Polar(.22f+Mathf.Repeat(i*2.16f,2.9f),185+i%7*63);
                    Vector2 Pos(float s)=>p+s*v+Vector2.down*(452*s*s);
                    Stroke(Pos(u),Pos(u+.025f),2+i%3,Fade(i%3>0?gold:ink,power*(1-u)));
                }
            }
            else
            {
                for(int i=0;i<18;i++)
                {
                    float a=i*Mathf.PI/9+t*.45f;
                    Arc(Vector2.zero,100+5*Mathf.Sin(t*3+i),a,.24f*reveal,Fade(ink,.74f*power));
                    Jewel(Polar(a,110),a,3+reveal*(13+8*Mathf.Sin(4*t+i)),2,Fade(gold,power));
                }
                for(int i=0;i<74;i++)
                {
                    float u=Mathf.Repeat(.4f*t+i*.619f,1);
                    Vector2 at=Polar(i*2.39f+u*1.6f,98+375*u)+Vector2.down*(u*204);
                    float size=(3+i%7)*Mathf.Sin(u*Mathf.PI);
                    Color c=Fade(i%2==0?ink:Color.white,power*reveal);
                    Jewel(at,0,size,.9f,c);
                    Jewel(at,1.57f,size*1.65f,1.7f,c);
                }
            }
            if(beat>0 && beat<.78f)
                Arc(Vector2.zero,(copper?135:98)+beat*365,0,Mathf.PI*2,Fade(ink,power*(1-beat/.78f)),3);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            mesh=vh;
            ink=color;
            gold=new Color(1,.81f,.45f);
            if(awakening) Awakening();
            else if(gap>0) Flourish();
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
                case HarborAftermath.Bellmaw: // Chain links split over two wave crests.
                    for(int s=-1;s<=1;s+=2)
                    {
                        for(int k=0;k<7;k++)
                        {
                            float angle=turn*(.25f+s*(.023f+k*.048f));
                            Jewel(Polar(angle,213),angle+(k%2)*1.57f,23,7,k%2==0 ? gold : ink);
                        }
                        for(int k=0;k<12;k++)
                        {
                            Vector2 Breaker(int j)=>new Vector2(s*(j*14),-172+Mathf.Sin(j*.6f+t*3)*15);
                            Stroke(Breaker(k),Breaker(k+1),4,ink);
                        }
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
