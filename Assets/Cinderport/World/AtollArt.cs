#if UNITY_EDITOR
using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborWorld
    {
        // The painted shore and the water colliders share the same grid. Only
        // the intertidal line is stepped. Paving, surf and inlays are sub-cell.
        static bool WatchLand(int x,int y)
        {
            int a=Mathf.Abs(x);
            if(a>20 || y>WatchPattern.NorthRow || y< -13) return false;
            if(y>=1 && a<=WatchPattern.HalfTiles) return true;
            if(a<=2 && y>=-5 && y<2 || a<=1 && y<=-9) return true;
            if(a<9 && y<=-3 && y>=-9 && a+Mathf.Abs(y+6)<=10) return true;
            if(a>9 && y>=-7 && y<=2 && Mathf.Abs(a-15)+Mathf.Abs(y+3)<=8) return true;
            return a>=7 && a<=11 && y>=-6 && y<=-4;
        }

        static Sprite WatchGround()
        {
            const int step=16,w=49*step,h=31*step;
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false) { filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp };
            var pixels=new Color32[w*h];
            var dice=new System.Random(1703);
            Color32 Tint(int rgb,int v)=>new Color32((byte)Mathf.Clamp((rgb>>16)+v,0,255),
                (byte)Mathf.Clamp(((rgb>>8)&255)+v,0,255),(byte)Mathf.Clamp((rgb&255)+v,0,255),255);
            for(int j=0;j<h;j++)
            for(int i=0;i<w;i++)
            {
                int x=i/step-24,y=j/step-15,a=Mathf.Abs(x),u=i%step,v=j%step;
                float dx=i-w*.5f,dy=j-h*.5f;
                float sea=Mathf.PerlinNoise(i*.021f,j*.033f);
                float tide=Mathf.PerlinNoise(i*.047f,j*.171f);
                int col, tone=dice.Next(-4,5)+(int)(sea*18)-9;
                int line=17;
                bool land=WatchLand(x,y);
                if(WatchLand(x-1,y)!=land) line=Mathf.Min(line,u);
                if(WatchLand(x+1,y)!=land) line=Mathf.Min(line,15-u);
                if(WatchLand(x,y-1)!=land) line=Mathf.Min(line,v);
                if(WatchLand(x,y+1)!=land) line=Mathf.Min(line,15-v);
                if(!land)
                {
                    float f=sea+.38f*tide+.17f*(1-Mathf.Abs(dx)/400);
                    col=f<.54f?0x14285d:f<.74f?0x1a4072:f<.9f?0x155989:0x1e7798;
                    if(tide>.69f && j%3!=0) col=0x308da8;
                    if(y>WatchPattern.NorthRow && a<=11)
                    {
                        // Keep the silhouette of the whale against deep, quiet water.
                        float depth=(dy-WatchPattern.Waterline*step)/step;
                        col=depth<1.1f+sea ? 0x217e98 : depth<2.1f+sea ? 0x1b648b :
                            f<.68f ? 0x152f61 : f<.89f ? 0x193f73 : 0x165480;
                        if(tide>.66f && j%3!=0) col=depth<1.68f ? 0x65cfca : 0x297698;
                        if(depth<1.6f && Mathf.Abs(depth-.78f-.36f*sea)<.09f && tide>.36f) col=0xafe8d7;
                    }
                    if(line<17)
                    {
                        col=line<5?0x71d7c6:line<10?0x299ca8:0x217b99;
                        if(line<1+4*tide || line>6 && line<8 && tide>.51f) col=0xc5fee6;
                        if(WatchLand(x,y+1) && v>=12) col=0x322844;
                    }
                    else if(dice.Next(366)==0) col=0x96ebde;
                }
                else if(y>=1)
                {
                    // Salt-worn paving and an inlaid wind rose lead to the watch bell.
                    float py=(dy-WatchPattern.BellY*step)*2.96f;
                    float r=Mathf.Sqrt(dx*dx+py*py);
                    float arg=Mathf.Atan2(py,dx);
                    float blade=Mathf.Abs(Mathf.Sin(4*arg));
                    col=sea>.56f?0x9c8789:sea>.37f?0x90808a:0x817383;
                    int row=(j/11);
                    int seam=(i+row*13)%27;
                    if(seam==0 || j%11==0) col=0x61576b;
                    else if(j%11==10 || seam==1) tone+=17;
                    if(r<94 && blade<.34f*(1-r/95)) col=Mathf.Sin(8*arg)<0?0x6c647c:0xb39885;
                    if(Mathf.Abs(r-100)<2 || Mathf.Abs(r-94)<1.6f || Mathf.Abs(r-30)<2 ||
                        r>84 && r<91 && Mathf.Abs(Mathf.Sin(24*arg))<.28f) col=0xd2a671;
                    if(r<26) col=r<12 ? 0x73bfaf:0x4f5472;
                    if(Mathf.Abs(dx)>109 && Mathf.Abs(dy-WatchPattern.BellY*step)<2) col=0xb5957b;
                    if(line<5)
                    {
                        col=line==0 || line==4 ? 0x4b425d : line==1 ? 0xf1c58d : 0xbe8468;
                        if((line==1 || line==2) && (v==0 && a==9 || u==0 && (y==1 || y==5))) col=0x634961;
                    }
                }
                else if(y<=-10 || a>=8 && a<=10)
                {
                    bool pier=y<=-10;
                    int plank=pier?j:i,grain=pier?i:j;
                    col=plank%8==0?0x482d43:plank%8==7?0xe4a164:plank%16<8?0x925043:0xac6246;
                    if((grain+plank/8*13)%33==0) tone-=15;
                    if(line==1 || line==3) col=0x473348;
                    if(line==2) col=0xf7bf67;
                    if(line==5 && plank%8==4) col=0x542838;
                }
                else
                {
                    bool path=(Mathf.Abs(y+5)<2 && a<16) || a<=1 || a==15;
                    col=path ? 0xd39672 : sea<.40f?0x448575:sea<.54f?0x639970:0x83a466;
                    if(!path && dice.Next(32)==0) col=0xc4cf6c;
                    if(!path && dice.Next(57)==0) col=0xf38275;
                    if(path && (j%9==0 || (i+j/9*11)%22==0)) col=0xc68862;
                    if(a<=2 && y>=-2) col=j%8==0?0x43354e:j%8<3?0x686177:j%8==7?0xf1c485:0xb39c86;
                    if(line<9+6*tide && !(a<=2 && y>=-2))
                        col=line<2?0xffdc93:line<6?0xeda870:0xe4a56d;
                }
                pixels[i+j*w]=Tint(col,tone);
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex,new Rect(0,0,w,h),Vector2.one*.5f,step,0,SpriteMeshType.FullRect);
        }

        static Sprite AnchorLine()
        {
            const int w=192,h=64;
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
            var pixels=new Color32[w*h];
            for(int x=0;x<w;x++)
            {
                int u=x%12;
                int cy=Mathf.RoundToInt(14+33*x/(float)w-8*Mathf.Sin(x*Mathf.PI/w));
                for(int y=-4;y<=4;y++)
                {
                    float d=Mathf.Pow((u-5.5f)/6,2)+y*y/12f;
                    if(d<.36f && u>3 && u<8 || d>1.18f && Mathf.Abs(y)>1) continue;
                    pixels[x+w*(cy+y)]=d>1 || y< -1 ? new Color32(41,25,52,255) :
                        y>=2 ? new Color32(244,176,87,255) : new Color32(106,75,83,255);
                }
            }
            tex.SetPixels32(pixels);tex.Apply();
            return Sprite.Create(tex,new Rect(0,0,w,h),Vector2.one*.5f,16,0,SpriteMeshType.FullRect);
        }

        public ExplorationStage AuthorAtoll()
        {
            name=AtollName;
            var map=gameObject.AddComponent<ExplorationStage>();
            map.id=ExplorationStage.Atoll;
            map.walkArea=new Rect(-WatchPattern.HalfWidth,WatchPattern.BellY-WatchPattern.HalfDepth,
                2*WatchPattern.HalfWidth,10.7f);
            Transform layer=transform;
            SpriteRenderer Put(string title,Sprite art,float x,float y,float scale,int sort=-12)=>
                HarborArt.Place(layer,title,art,new Vector2(x,y),scale,sort);
            SpriteRenderer PropAt(string title,Sprite art,float x,float y,float scale)
            {
                var r=Put(title,art,x,y,scale);
                Solidify(r);
                return r;
            }
            map.terrain=Put("Watch reef",WatchGround(),0,0,1,-50);
            // Walking and rolling stop exactly at the lip. Only shots and sight
            // lines may cross this collider, never the other island walls.
            map.offshore=gameObject.AddComponent<BoxCollider2D>();
            map.offshore.size=new Vector2(43,8);
            map.offshore.offset=Vector2.up*(WatchPattern.Waterline+map.offshore.size.y*.5f);
            for(int y=-14;y<=WatchPattern.NorthRow;y++)
            {
                int x=-21;
                while(x<=21)
                {
                    if(WatchLand(x,y)) { x++; continue; }
                    int start=x;
                    while(x<=21 && !WatchLand(x,y)) x++;
                    Block((start+x-1)*.5f,y,x-start,1);
                }
            }
            map.arrival=Put("Arrival",HarborArt.Trail(10),0,-10.2f,.68f).transform;
            map.markers=new[]{
                PropAt("West winch",HarborArt.AtollProp(1),-15,-2.7f,3.32f),
                PropAt("East bell",HarborArt.AtollProp(2),15,-2.7f,3.32f),
                PropAt("Nia",HarborArt.Pilot,-1.6f,-7.22f,1.05f),
                PropAt("Watch bell",HarborRebirthArt.DawnPedestal,0,WatchPattern.BellY,.79f),
                PropAt("Return boat",HarborArt.Prop(2),0,-13.54f,1.66f),
                PropAt("Signal mast",HarborArt.Prop(6),2.34f,-8.5f,1.93f),
                PropAt("Crimson flag",HarborRebirthArt.SilkBanner,-18,.03f,.78f),
                PropAt("Azure flag",HarborRebirthArt.SilkBanner,18,-6,.78f),
                PropAt("Amber flag",HarborRebirthArt.SilkBanner,6.3f,-8.1f,.78f)
            };
            map.sites=System.Array.ConvertAll(map.markers,s=>s.transform);
            map.exit=map.sites[Boarding];
            map.halos=new SpriteRenderer[map.markers.Length];
            for(int i=0;i<map.sites.Length;i++)
            {
                var pt=map.Point(i);
                map.halos[i]=Put("Beacon",BossArt.SoftDisc,pt.x,pt.y+.46f,i<2?4.8f:2.64f,-19);
                map.halos[i].color=i>=Mast ? new Color(.23f,.69f,1,.83f) : new Color(1,.74f,.19f,.8f);
            }
            map.approaches=new[]{
                Put("Shell runner",HarborArt.SeaActor(0,false),-11.88f,-4.72f,1.16f).transform,
                Put("Mist gull",HarborArt.SeaActor(1,false),-16.24f,-5.74f,1.16f).transform,
                Put("Reef wisp",HarborArt.SeaActor(2,false),-17.62f,-2.13f,1.16f).transform
            };
            map.lamps=new SpriteRenderer[6];
            layer=new GameObject("Local landmarks").transform;
            layer.SetParent(transform,false);
            Sprite chain=AnchorLine();
            for(int side=-1;side<=1;side+=2)
            {
                bool left=side<0;
                var link=Put("Tether",chain,side*8.62f,-.42f,1,-26);
                link.flipX=!left;
                map.lamps[left?0:1]=link;
                for(int i=0;i<3;i++)
                {
                    float x=side*(3.66f+i*2.89f);
                    Put("Drowned arcade",HarborArt.AtollProp(3),x,11.9f-i*.45f,2.7f,-23);
                    Put("Surf",HarborRebirthArt.ShipWake,x,12-i*.45f,.74f,-22);
                }
                for(int i=0;i<2;i++)
                {
                    float x=side*(i==0 ? 7.2f : 10.75f);
                    PropAt("Bridge lantern",HarborArt.Prop(6),x,-3.96f,1.36f);
                    Glow(new Vector2(x,-2.95f),1.9f,new Color(1,.75f,.43f,.66f));
                }
                for(int i=0;i<6;i++)
                {
                    float x=side*(10.2f+i*1.83f);
                    float y=-8.5f-Mathf.Sin(i*4);
                    Put("Foam",HarborRebirthArt.ShipWake,x,y,.74f,-30);
                    Put("Sea glass",HarborArt.Supply(2),x,y+.02f,.54f+i%3*.23f,-28);
                }
                for(int i=0;i<3;i++)
                {
                    PropAt("Coral",HarborArt.Supply(2),side*(12.4f+i*2.3f),1.18f-i%2*.42f,1.15f+i%2*.4f);
                    PropAt("Sea flowers",HarborArt.Prop(5),side*(3.13f+i*1.32f),-3.58f+i%2*.26f,.64f+i%2*.32f);
                }
                PropAt("Jetty lamp",HarborArt.Prop(6),side*1.36f,-10.28f,1.3f);
                PropAt("Salt pine",HarborArt.Prop(4),side*19.12f,-3.02f,2.47f);
                PropAt("Mooring",HarborArt.Prop(7),side*10.68f,-6.7f,1.04f);
                Put("Channel buoy",HarborRebirthArt.SeaBuoy,side*4.5f,-11.8f,1,-24);
            }
            layer=transform;
            map.lamps[2]=PropAt("The red skiff",HarborArt.AtollProp(0),-4.38f,-8.44f,2.87f);
            for(int i=0;i<3;i++)
            {
                var tint=i==0 ? new Color(1,.55f,.51f) : i==1 ? new Color(.43f,.8f,1) : new Color(1,.87f,.26f);
                map.markers[Flag+i].color=tint;
                var flag=map.lamps[i+3]=Put("Signal flag",HarborRebirthArt.SilkBanner,2.58f+i*.37f,-7.69f+i*.12f,.45f,-10);
                flag.color=tint;
                flag.enabled=false;
            }
            return map;
        }
    }
}
#endif
