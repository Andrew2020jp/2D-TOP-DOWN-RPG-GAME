using UnityEngine;
using static Cinderport.WatchWater;

namespace Cinderport
{
    internal sealed partial class WatchBreakers
    {
        static float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,(t-a)/(b-a));

        void DrawSea(float time)
        {
            bool rising=floor.enabled && pattern.note!=Toll.Sound;
            bool breaking=impact<.68f && spent.note!=Toll.Sound;
            bool splitting=time>=splitAt && time-splitAt<.92f;
            if(!rising && !breaking && !splitting) { sea.Layer.enabled=false; return; }
            sea.Clear();
            if(breaking)
            {
                if(impact<.24f) Swell(spent,wetCells,1,impact,false,time);
                SprayAlongLip();
            }
            if(splitting) PartCrest(time-splitAt,time);
            if(rising) Swell(pattern,hitCells,charge,0,gold,time);
            sea.Show(HarborSettings.Flashes ? 1 : .78f);
        }

        // This is the cancelled second crest, drawn entirely beyond the lip.
        // Keep the first hit's drainage mask and clock intact. The bell may
        // move again before its echo reaches the original lane.
        float splitAt=-2;
        Vector2 splitBell;
        internal bool Splitting => splitAt>=0;

        public void Split(float time,Vector2 bell)
        {
            splitAt=time;
            splitBell=(bell-centre)*Scale+new Vector2(Margin+Width*.5f,-Height*.5f);
        }

        void PartCrest(float age,float time)
        {
            float centreX=Margin+Width*.5f+pattern.x*Scale;
            float travel=Ease(0,.21f,age);
            float burst=Mathf.Clamp01((age-.18f)/.74f);
            // Even an immediate answer catches the beginnings of the curl.
            // Start at its actual height if the hero fired late.
            float swell=Mathf.Lerp(charge,Mathf.Max(.63f,charge),travel);
            if(age<.32f) Swell(pattern,hitCells,swell,Mathf.Max(0,age-.2f)*2,false,time);
            var hit=new Vector2(centreX,12);
            if(age<.35f)
            {
                Vector2 ray=hit-splitBell;
                Vector2 p=splitBell+ray*travel;
                float radius=ray.magnitude*travel;
                float fade=1-Ease(.2f,.35f,age);
                sea.Ripple(splitBell.x,splitBell.y,radius,radius,age*11,Fade(Honey,fade*.9f));
                sea.Ripple(splitBell.x,splitBell.y,radius*.93f,radius*.93f,age*8,Fade(Sun,fade));
                for(int j=0;j<18;j++)
                {
                    float f=j/18f;
                    Vector2 at=p-ray*(.46f*f*travel);
                    sea.Disc(at.x,at.y,3.3f-2.4f*f,Fade(Honey,fade*(1-f)));
                    sea.Disc(at.x,at.y,2-1.8f*f,Fade(Sun,fade*(1-f)));
                }
            }
            if(burst<=0) return;
            float speed=burst*(2-burst);
            float lift=Ease(0,.15f,burst)*(1-Ease(.17f,.82f,burst));
            for(int side=-1;side<=1;side+=2)
            {
                int seed=side<0 ? 43 : 72;
                float distance=side*(.24f+5.1f*speed);
                Roller(pattern.x+distance,side,1.81f*lift,.7f+.3f*burst,
                    burst*.26f,false,time,seed);
                // The upturned lips carry the base of the spray apart. Open
                // a wedge of dark water along the line struck by the bell.
                float root=centreX+side*21*speed;
                sea.Splash(root,5,side*69,41,burst,seed,15);
                // Warm fragments lead the two fans outwards and turn white
                // as they fall back into the sea.
                for(int i=0;i<24;i++)
                {
                    int id=seed+19*i;
                    float t=(burst-.105f*Seed(id))/(.54f+.34f*Seed(id+2));
                    if(t<=0 || t>=1) continue;
                    float x=centreX+side*t*(53+57*Seed(id+1));
                    float y=3+4*t*(1-t)*(12+32*Seed(id+3));
                    float r=1.66f-.96f*t;
                    if(t<.54f) sea.Disc(x-side*2,y-1,r+.63f,Honey);
                    sea.Disc(x,y,r,t<.54f ? Sun : Foam);
                }
            }
            sea.Ripple(centreX,6,4+speed*92,2+speed*12,age*7,Fade(Sun,1-burst));
        }

        // Freeze the shape of the breaking front at contact. The spray and
        // the run-up on the stones share each section's arrival time.
        float Arrival(int x)
        {
            float along=x/(float)Width;
            float sweep=spent.slope>0 ? along : spent.slope<0 ? 1-along : 0;
            return .082f*sweep+.045f*Noise(x*.029f-contact*.71f)+.014f*Noise(x*.086f+contact);
        }

        void SprayAlongLip()
        {
            for(int x=0;x<Width;x++)
            {
                if(!wetCells[(Height-1)*Width+x]) continue;
                float drift=Noise(.042f*x+contact), tuft=Noise(.147f*x-contact);
                float t=(impact-Arrival(x))/(.24f+.17f*drift+.067f*tuft);
                if(t<0 || t>1) continue;
                float arc=4*t*(1-t);
                float h=arc*(2+drift*drift*24+tuft*7+Seed(x)*3);
                float lean=(Noise(.024f*x-contact)-.57f)*.72f;
                int u=Margin+x;
                for(int y=0;y<h;y++)
                {
                    float spray=Field(x*.29f,(y-h)*.38f+contact);
                    if(spray<.7f*t) continue;
                    float edge=h-y+spray*3;
                    sea.Dot(u+(int)(y*lean),y,Fade(edge<3 || spray>.76f ? Foam :
                        edge<6 ? Ice : spray<.36f ? Blue : Aqua,Mathf.Min(1,3*(1-t))));
                }
                float f=t*(.97f+Seed(x+11)*.38f);
                if(f<1 && Seed(x-29)>.47f)
                    sea.Disc(u+f*(lean*37+Seed(x+8)*10-5),4*f*(1-f)*(9+drift*15+Seed(x+35)*15),
                        .76f+.72f*Seed(x+26),Foam);
            }
        }

        void Swell(WatchPattern wave,bool[] mask,float k,float fall,bool lit,float time)
        {
            float rise=Ease(0,.33f,k);
            float drop=1-Ease(0,.24f,fall);
            float mass=rise*drop;
            float path=time*13;
            float front=24*(1-k)*(1-k);
            float height=(6+25*k)*mass;
            if(wave.note==Toll.Crosswake || wave.note==Toll.TwinTide) height*=.63f;
            int row=(Height-1)*Width;
            for(int x=0;x<Width;x++)
            {
                if(!mask[row+x]) continue;
                // Taper the front at the ends of a flooded stretch. Long rolls
                // travel under short, wind-blown patches of aerated water.
                float taper=1;
                for(int d=1;d<=10;d++)
                    if(x<d || x+d>=Width || !mask[row+x-d] || !mask[row+x+d]) { taper=d*.09f; break; }
                float longRoll=Noise((x-path)*.032f);
                float chop=Noise((x+path)*.143f+17);
                float froth=Noise(x*.37f-path*.19f);
                float gust=Noise((x+path*.52f)*.057f+9);
                float h=height*(.29f+.74f*longRoll+.23f*chop+.27f*gust)*taper;
                if(wave.note==Toll.TwinTide)
                    h*=.1f+.9f*Ease(wave.radius,wave.radius+4.25f,
                        Mathf.Abs((x+.5f)/Scale-WatchPattern.HalfWidth-wave.x));
                if(h<1) continue;
                float toe=front*(.71f+.49f*longRoll)+2*chop;
                float spill=Ease(.54f,.94f,k+fall+.31f*(gust-.5f)+.16f*(chop-.5f));
                float cap=toe+h+mass*(froth*3-1);
                float run=spill*h*(.08f+.64f*gust*gust+.29f*Noise(x*.21f-path*.18f));
                float kick=(chop*.67f+froth*.33f)*Mathf.Min(5,h*.25f);
                int drift=(int)(time*26+run);
                int u=x+Margin;
                for(int y=(int)toe-3;y<=cap;y++)
                {
                    float v=(y-toe)/h;
                    float curl=Noise((x+y*.32f-path)*.14f+longRoll*2);
                    float vein=Noise((x+curl*6)*.33f+v*v*1.7f);
                    float d=cap-y;
                    // Narrow fingers fall ahead of the lip. The backflow
                    // at the foot stretches into broken horizontal lines.
                    int air=Current(x*2+(int)(6*vein),y*3+drift);
                    int backwash=Current(x-drift,y*5+(int)(4*chop));
                    float plunge=d-run*.79f;
                    float depth=y-toe;
                    Color32 ink=v<0 ? Fade(Shadow,.16f*(3+depth)) :
                        d<1+froth*2 ? (lit ? Sun : Foam) :
                        d<2+chop*3+vein*2 ? (lit ? Honey : Ice) :
                        plunge<1+curl*2 && air>119 ? Foam :
                        plunge<3+vein*3 && air>82 ? Ice :
                        plunge<4+curl*3 ? Aqua :
                        depth<kick && backwash>153 ? Ice :
                        depth<kick+2 && backwash>103 ? Teal :
                        v+.26f*vein+.16f*curl+air*.001f>.96f ? Teal :
                        v+.23f*vein+air*.00064f>.59f ? Blue : Deep;
                    sea.Dot(u,y,ink);
                }
                if(froth+.28f*gust>.79f)
                {
                    float f=Mathf.Repeat(time*(1.62f+.81f*Seed(x+7))+Seed(x),1);
                    sea.Disc(u-(4+10*gust)*f,cap+mass*f*(1-f)*(11+33*gust),.85f+chop*.62f,lit ? Sun : Foam);
                }
                if(chop>.45f) sea.Dot(u,(int)toe,Ice);
            }
            if(wave.note==Toll.TwinTide)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    bool back=wave.returning;
                    float beat=Ease(side<0 ? 0 : .084f,side<0 ? .91f : 1,k);
                    float room=WatchPattern.HalfWidth-wave.x*side-wave.radius;
                    float size=back ? 2.15f : Mathf.Min(side<0 ? 3.71f : 3.41f,room+.26f);
                    float end=wave.x+side*(wave.radius+size*.76f);
                    float at=back ? wave.x+side*(.08f+beat*1.26f) : Mathf.Lerp(side*9.5f,end,beat);
                    Roller(at,back ? side : -side,size*mass*(.48f+.52f*beat),k,fall,lit,time,side<0 ? 43 : 72);
                }
            }
            else if(wave.note==Toll.Crosswake)
            {
                int sign=wave.slope>0 ? 1 : -1;
                float at=sign*Mathf.Lerp(-8.76f,7.68f,Ease(.04f,1,k));
                Roller(at,sign,mass*(2.52f+1.12f*Mathf.Sin(Mathf.PI*k)),k,fall,lit,time,27);
            }
        }

        static Vector2 Curve(Vector2 a,Vector2 b,Vector2 c,Vector2 d,float t)
        {
            float w=1-t;
            return a*(w*w*w)+b*(3*w*w*t)+c*(3*w*t*t)+d*(t*t*t);
        }

        // Sample the leading edge first. Each visible pixel needs shading
        // only once, even where the ribbon folds back over itself.
        readonly bool[] painted=new bool[(Width+2*Margin)*SeaHeight];

        // Loft a ribbon between the back of the swell and the hollow face.
        // The lip outruns the base, pitches forward and finally drops into the trough.
        void Roller(float at,int dir,float size,float k,float fall,bool lit,float time,int seed)
        {
            float h=size*Scale;
            if(h<3) return;
            float x=Margin+Width*.5f+at*Scale;
            float flow=time*1.65f+seed;
            float gust=Noise(time*1.13f+seed)-.5f;
            float pour=Ease(.59f,1.07f,k+fall+(dir>0 ? .066f : -.054f)+.08f*gust);
            float length=.54f+.46f*Ease(.11f,.80f,k);
            float tip=.65f-.48f*pour+.19f*gust;
            float lean=.56f+.19f*pour+.24f*gust;
            float scale=Mathf.Min(1,h/30);
            System.Array.Clear(painted,0,painted.Length);
            const int steps=184;
            for(int i=steps;i>=0;i--)
            {
                float u=i*length/steps;
                Vector2 back,face;
                if(u<.59f)
                {
                    float t=u/.59f;
                    back=Curve(new Vector2(-1.64f,0),new Vector2(-.86f,.14f),
                        new Vector2(-1.02f,.72f),new Vector2(-.44f,.9f),t);
                    face=Curve(new Vector2(.72f,0),new Vector2(-.08f,.02f),
                        new Vector2(-.27f,.36f),new Vector2(0,.54f),t);
                }
                else
                {
                    float t=(u-.59f)/.41f;
                    back=Curve(new Vector2(-.44f,.9f),new Vector2(-.02f,1.06f),
                        new Vector2(lean+.09f+.24f*pour,1.09f),new Vector2(lean,tip),t);
                    face=Curve(new Vector2(0,.54f),new Vector2(.26f,.76f),
                        new Vector2(lean-.06f,.58f),new Vector2(lean-.11f,tip+.06f),t);
                }
                float tuft=Noise(u*29-flow*1.4f);
                float streak=Noise(u*13-flow);
                float fringe=Ease(.18f,.7f,u);
                back.y+=fringe*((tuft-.4f)*.10f+(streak-.5f)*.12f);
                back.x+=fringe*(streak-.5f)*.12f;
                float flowU=u*18-flow*2;
                Vector2 span=face-back;
                int depth=Mathf.CeilToInt(Mathf.Max(Mathf.Abs(span.x),Mathf.Abs(span.y))*h*1.18f);
                float edge=(.06f+.17f*tuft+.09f*streak)*fringe+.05f;
                for(int j=0;j<=depth;j++)
                {
                    float v=(float)j/depth;
                    int px=(int)(x+dir*h*(back.x+span.x*v)+.5f);
                    int py=(int)(h*(back.y+span.y*v)+1.5f);
                    if((uint)px>=Width+2*Margin || (uint)py>=SeaHeight) continue;
                    int cell=py*(Width+2*Margin)+px;
                    if(painted[cell]) continue;
                    painted[cell]=true;
                    float vein=Noise(v*17+.83f*streak-u*2);
                    float ripple=Field(v*27+u*3,flowU*.38f);
                    float level=v+.15f*(vein-.5f)+.15f*(ripple-.5f)-.098f*streak;
                    float jet=Field(v*38+streak*2,flowU);
                    float gleam=vein*.36f+jet*.64f;
                    Color32 ink=v<edge*.48f || v<edge && vein>.71f || u>.99f ? (lit ? Sun : Foam) :
                        v<edge || u>length-.016f ? (lit ? Honey : Ice) :
                        gleam>.84f ? Ice : gleam>.75f ? Aqua :
                        level<.21f ? Aqua : level<.38f ? Teal :
                        level<.54f ? Blue : level<.87f ? Deep : Shadow;
                    if(py<.19f*h && Noise(py*.76f+time*2+Noise(px*.09f)*.57f)>.79f)
                        ink=vein>.48f ? Aqua : Teal;
                    if(py<3) ink=Fade(ink,.21f*py);
                    sea.Pixels[cell]=ink;
                    if(u>.66f && v>.04f && py>0 && !painted[cell-Width-2*Margin])
                        sea.Pixels[cell-Width-2*Margin]=ink;
                }
                if(u<.26f || i%3!=0) continue;
                float a=Mathf.Repeat(Seed(seed+i)+time*(1.4f+Seed(i)),1);
                float dx=back.x+a*(u>.74f ? .23f : -.31f)*Seed(i+4);
                float dy=back.y+a*(.3f+.42f*Seed(i+1)-.87f*a);
                if(tuft>.45f)
                    sea.Disc(x+dir*h*back.x,h*back.y,scale*(tuft*2.9f+.2f),lit ? Sun : Foam);
                sea.Disc(x+dir*h*dx,h*dy,scale*(1.68f-1.02f*a),lit ? Sun : Foam);
            }
            // Water detaches along the edge of the curl. A shorter stream
            // falls back down the face while the faster tips fan out.
            if(length>.90f)
            {
                float spill=Ease(.90f,1,length);
                for(int i=0;i<24;i++)
                {
                    float f=Mathf.Repeat(time*(1.25f+Seed(seed+i))+.37f*i,1);
                    float u=Seed(i*7+seed);
                    float jx=x+dir*h*(lean+.075f-.17f*u);
                    float jy=h*(tip+.12f+.05f*u);
                    float run=h*(.08f-.41f*u+.09f*Noise(i+flow));
                    float dy=f*(.75f*f+.07f)*spill;
                    float dx=run*f;
                    float radius=scale*(.84f+1.55f*(1-f));
                    sea.Disc(jx+dir*dx,jy-h*dy,radius,f>.45f ? Foam : lit ? Sun : Ice);
                    if(f<.55f)
                        sea.Disc(jx+dir*dx*.78f,jy-h*dy*.65f,radius,lit ? Honey : Foam);
                }
            }
            // Turbulence at the foot curls over the returning current.
            for(int i=0;i<116;i++)
            {
                float f=Mathf.Repeat(Seed(i*13)+time*.85f,1);
                float u=Seed(i+seed)*2.16f-1.4f;
                float dx=x+dir*h*(u+.32f*f);
                float y=1+4*f*(1-f)*(2.1f+4*Noise(u*3+time));
                sea.Disc(dx,y,scale*(.81f+(1-f)*1.62f),i%4==0 ? Foam : i%3==0 ? Ice : Aqua);
            }
        }

        void DrawQuay(float time)
        {
            // Put wash from the last note underneath the incoming warning.
            // It is cosmetic. Only the gold beat resolves damage.
            bool drawing=floor.enabled && (pattern.note==Toll.Sound || pattern.note==Toll.Undertow);
            bool ebb=impact<WashTime && spent.note!=Toll.Sound;
            if(ebb || drawing)
            {
                flood.Clear();
                if(ebb) Wash(time);
                if(drawing) Currents(time);
                flood.Layer.sortingOrder=floor.enabled ? -26 : -18;
                flood.Show((HarborSettings.Flashes ? 1 : .65f)*(floor.enabled && !drawing ? .31f : 1));
            }
            else flood.Layer.enabled=false;

            if(impact>=.81f || spent.note!=Toll.Sound) { jets.Layer.enabled=false; return; }
            jets.Clear();
            for(int i=0;i<WatchPattern.Spouts;i++)
            {
                float x=Margin+Width*.5f+spent.SpoutX(i)*Scale;
                float y=Height*.5f+(i==0 ? spent.y*Scale : 0);
                float p=impact/(.79f-i*.034f);
                for(int side=-1;side<=1;side+=2)
                    jets.Splash(x,y,side*38,64,p,303+i*29+side*37,14);
                jets.Ripple(x,y,5+34*p,3+12*p,time*2+i,Fade(Foam,1-p));
            }
            jets.Show(HarborSettings.Flashes ? .94f : .63f);
        }

        void Currents(float time)
        {
            bool vents=pattern.note==Toll.Sound;
            if(!vents) Whirlpool(pattern.x,pattern.radius,time,.35f+.54f*charge,hitCells);
            for(int j=0;j<(vents ? WatchPattern.Spouts : 1);j++)
            {
                Vector2 at=(vents ? Jet(j)-centre : Vector2.right*pattern.x)*Scale;
                for(int i=0;i<160;i++)
                {
                    float t=Mathf.Repeat(time*.8f+Seed(i+12),1);
                    float a=Seed(i)*6.28f+t*(vents ? 1.25f : 2.55f);
                    float r=pattern.radius*Scale*(vents ? .11f+.78f*(1-t) : 1.1f+.77f*(1-t));
                    int x=Mathf.RoundToInt(Width*.5f+at.x+Mathf.Cos(a)*r);
                    int y=Mathf.RoundToInt(Height*.5f+at.y+Mathf.Sin(a)*r);
                    if((uint)x>=Width || (uint)y>=Height || !hitCells[y*Width+x]) continue;
                    float light=t*(1-t)*(1+2*charge);
                    flood.Dot(x,y,Fade(i%3==0 ? Foam : Ice,light));
                    if(vents && i%9==0) flood.Ripple(x,y,1+3*t,2*t,i,Fade(Foam,light));
                }
            }
        }

        // Tangential lines pull inwards and disperse just outside the mint
        // circle. The same flow is visible through the sheet as it recedes.
        void Whirlpool(float x,float radius,float time,float light,bool[] mask)
        {
            float cx=Width*.5f+x*Scale, cy=Height*.5f;
            for(int i=0;i<13;i++)
            {
                float turn=i*2.4f+time*2.75f;
                float edge=radius*Scale+2.45f;
                float span=6+15*Seed(i);
                float arc=.62f+.86f*Seed(i+18);
                for(int j=0;j<68;j++)
                {
                    float t=j/68f;
                    float cut=Noise(i*11+j*.13f-time*6);
                    if(cut<.16f) continue;
                    float d=edge+span*(1-t)*(1-t)+2*cut;
                    float theta=turn+t*arc;
                    int u=Mathf.RoundToInt(cx+Mathf.Cos(theta)*d);
                    int v=Mathf.RoundToInt(cy+Mathf.Sin(theta)*d);
                    if((uint)u>=Width || (uint)v>=Height || !mask[u+v*Width]) continue;
                    var ink=cut>.68f ? Foam : i%2==0 ? Ice : Aqua;
                    flood.Dot(u,v,Fade(ink,4*t*(1-t)*light));
                }
            }
        }

        // Reuse a small sheet of broken foam and currents. The two channels
        // travel at different speeds, so the eddies stretch on the retreat.
        const int Tile=128;
        static readonly byte[] turbulence=MakeTurbulence();

        static byte[] MakeTurbulence()
        {
            var tile=new byte[Tile*Tile];
            for(int j=0;j<Tile;j++)
            for(int i=0;i<Tile;i++)
            {
                // Match opposing edges for seamless advection.
                const int cols=9,rows=15,count=cols*rows;
                float x=(float)i*cols/Tile,y=(float)j*rows/Tile;
                int u=(int)x,v=(int)y;
                int a=u+v*cols,b=(u+1)%cols+v*cols;
                float lo=Mathf.SmoothStep(Seed(a),Seed(b),x-u);
                float hi=Mathf.SmoothStep(Seed((a+cols)%count),Seed((b+cols)%count),x-u);
                float flow=Mathf.SmoothStep(lo,hi,y-v);
                tile[i+j*Tile]=(byte)(flow*255);
            }
            return tile;
        }

        static int Current(int x,int y)=>turbulence[(x&(Tile-1))+(y&(Tile-1))*Tile];

        // Water runs up the stones in lobes. The shallows drain first and
        // the deeper channels carry long streaks of foam back out to sea.
        const float WashTime=.94f;
        void Wash(float time)
        {
            float strength=1-Ease(.44f,WashTime,impact);
            bool undertow=spent.note==Toll.Undertow;
            for(int x=0;x<Width;x++)
            {
                float age=impact-Arrival(x);
                if(age<0) continue;
                float channel=Noise(x*.035f+contact*.8f);
                float bend=Noise(x*.061f-time*1.4f);
                float scallop=Noise(x*.135f+time);
                float rush=Ease(0,.226f-.024f*channel,age);
                float ebb=Ease(.23f+.079f*channel,.59f+.19f*channel,age);
                float pulse=rush-ebb;
                int reach=(int)(pulse*(Height+8+channel*10)+bend*13+scallop*6-14);
                int drift=(int)(rush*58-ebb*48);
                int slide=(int)(pulse*26*spent.slope+time*4+ebb*(channel-.5f)*16);
                int u=x-slide, off=(int)(8*bend+5*scallop);
                int fringe=(int)(ebb*(1-ebb)*96);
                if(undertow) u+=(int)((x-Width*.5f-spent.x*Scale)*pulse*.19f);
                int end=Mathf.Min(Height,reach+11+fringe);
                for(int j=0;j<end;j++)
                {
                    int index=(Height-1-j)*Width+x;
                    if(!wetCells[index]) continue;
                    int v=j-drift;
                    int roll=Current(u,v+off);
                    int froth=Current(u+roll/18,v*2+roll/37+off);
                    // The trailing strands move more slowly than the main
                    // sheet. Gaps open in the foam around the exposed stone.
                    int pool=Current(u*2+roll/24,(j+Height-drift/2)/2+off);
                    int d=reach-j+froth/31+fringe*(pool-132)/148;
                    if(d< -9 || d<0 && pool<116) continue;
                    int lacing=Current(u*3+froth/19,j*4-3*drift+off);
                    int eddy=Current(u*2+froth/26,v+roll/23);
                    bool bubbles=lacing>211 || Mathf.Abs(froth-136)<11 && eddy>115;
                    bool crest=Mathf.Abs(roll-146)<14 && froth>126;
                    if(d<0 && !bubbles && !crest) continue;
                    Color32 ink=d<2 || d<9 && (froth>144 || bubbles) ? Foam :
                        d<5 || bubbles || crest ? Ice :
                        lacing>178 || froth>179 || roll>190 ? Aqua :
                        roll>158 || eddy>168 ? Teal : froth>72 ? Blue : Deep;
                    flood.Pixels[index]=Fade(ink,strength*(d<9 ? .96f : ink.r>130 ? .78f : .54f));
                }
            }
            if(impact>.3f) FoamTrails(strength);
            if(undertow) Whirlpool(spent.x,spent.radius,time,strength*.94f,wetCells);
        }

        // A few disconnected curls lag behind the retreating edge. They
        // stretch towards the sea as they drain and never cross a dry tile.
        void FoamTrails(float strength)
        {
            for(int i=0;i<36;i++)
            {
                int id=i+Mathf.FloorToInt(contact*37);
                int x=(int)((i+Seed(id))*Width/36);
                float t=(impact-Arrival(x)-.3f-.11f*Seed(id+52))/.46f;
                if(t<=0 || t>=1) continue;
                float side=Seed(id+82)>.5f ? 1 : -1;
                float width=side*(5+10*Seed(id+66));
                float length=5+(14+12*Seed(id+14))*t;
                float light=strength*4*t*(1-t);
                float u=x+width*t-spent.slope*t*17;
                float v=Height*(.08f+.17f*Seed(id+34)+.77f*t*t);
                for(int j=1;j<39;j++)
                {
                    float s=j/39f;
                    float froth=Noise(j*.23f+id*19-t*3);
                    if(froth<.25f) continue;
                    var p=Curve(new Vector2(0,1),new Vector2(-.24f,-.83f),
                        new Vector2(1.65f,-.75f),new Vector2(.8f,.15f),s);
                    int px=Mathf.RoundToInt(u+width*p.x+froth*2);
                    int py=Mathf.RoundToInt(v+length*p.y);
                    if((uint)px>=Width || (uint)py>=Height || !wetCells[py*Width+px]) continue;
                    var ink=Fade(froth>.6f ? Foam : Ice,light*4*s*(1-s));
                    if(ink.a>flood.Pixels[py*Width+px].a) flood.Dot(px,py,ink);
                }
            }
        }
    }
}
