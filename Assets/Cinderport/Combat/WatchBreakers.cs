using UnityEngine;

namespace Cinderport
{
    // One 16 px/unit mask per encounter, redrawn only when a note locks.
    // World space keeps the warning on the stones while Bellmaw swims.
    internal sealed class WatchBreakers
    {
        // Paint a fan of curved jets at pixel scale. The same crest is used
        // on either side of the whale and for the vents in the paving.
        static Sprite plume,curl,sunlit;
        internal static Sprite Plume => plume ? plume : plume=MakePlume();
        static void Stamp(Color32[] dots,int n,float x,float y,float r,Color32 ink)
        {
            for(int v=Mathf.Max(0,(int)(y-r));v<=Mathf.Min(n-1,y+r);v++)
            for(int u=Mathf.Max(0,(int)(x-r));u<=Mathf.Min(n-1,x+r);u++)
                if((u-x)*(u-x)+(v-y)*(v-y)<=r*r) dots[u+v*n]=ink;
        }

        static Sprite WaterShape(Color32[] dots,int n)
        {
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,hideFlags=HideFlags.DontSave};
            tex.SetPixels32(dots);
            tex.Apply(false,true);
            return Sprite.Create(tex,new Rect(0,0,n,n),Vector2.one*.5f,n,0,SpriteMeshType.FullRect);
        }

        // Layer indigo currents along the face, then carry the whitecap
        // around the hollow centre of a curling breaker. Mirror for port.
        static Sprite MakeCurl(bool gold)
        {
            const int n=96;
            var dots=new Color32[n*n];
            var rng=new System.Random(1719);
            var inks=new Color32[]{
                new Color32(17,61,130,252),new Color32(23,108,190,250),
                new Color32(31,160,216,252),new Color32(40,199,224,252),
                new Color32(107,239,239,255),new Color32(222,255,247,255)
            };
            if(gold)
            {
                inks[3]=new Color32(115,192,205,255);
                inks[4]=new Color32(255,178,66,255);
                inks[5]=new Color32(255,240,143,255);
            }
            void Dot(float x,float y,float r,Color32 ink)=>Stamp(dots,n,x,y,r,ink);
            for(int layer=0;layer<inks.Length;layer++)
            {
                float fraction=layer/5f;
                var ink=inks[layer];
                for(int i=0;i<=160;i++)
                {
                    float t=i/160f;
                    float r=17-15.1f*fraction;
                    float x=2+t*(78-37*t)-fraction*12*t;
                    float y=2+35*t*t+4*(1-t)*fraction;
                    Dot(x,y,r*(.46f+.54f*t),ink);
                    // A crest leans forward, thinning as it rolls into the barrel.
                    float a=Mathf.PI-4.31f*t;
                    float swell=(18+12*fraction)*(1-.57f*t*t)+t*Mathf.Sin(11*t+layer);
                    x=61+Mathf.Cos(a)*swell;
                    y=37+Mathf.Sin(a)*swell;
                    Dot(x,y,r*(1-.87f*t),ink);
                    if(layer==5 && i%5==0)
                    {
                        Dot(x,y,rng.Next(1,5),ink);
                        Dot(x+rng.Next(-3,5),y+rng.Next(3,11),rng.Next(1,3),ink);
                    }
                }
            }
            // Fingers of foam bend down into the barrel. A few smaller
            // currents trace the face, broken up into short pixel runs.
            for(int i=0;i<8;i++)
            {
                float at=44+i*4;
                for(int j=0;j<=20;j++)
                {
                    float t=j*.05f;
                    float x=at+t*(13+i%3);
                    float y=63-.023f*(at-59)*(at-59)+t*(24+i%3*4)-t*t*(21+i*1.27f);
                    Dot(x,y,3.08f-2.53f*t,inks[5]);
                    if(j==20) Dot(x+1,y-3,1.27f,inks[5]);
                }
            }
            for(int i=0;i<84;i++)
            {
                float t=(float)rng.NextDouble(), bias=(float)rng.NextDouble();
                float x=3+t*(68-31*t)+bias*16-5;
                float y=4+30*t*t-bias*8;
                for(int j=0;j<7;j++) Dot(x+j*(1.12f-.63f*t),y+t*j,.64f,inks[i%9==0 ? 5 : 2+i%3]);
            }
            for(int i=0;i<94;i++)
            {
                float y=3+Mathf.Sin(.28f*i)*1.5f;
                Dot(i,y,3.2f,inks[3]);
                Dot(i,y+2,rng.Next(1,4),inks[5]);
            }
            return WaterShape(dots,n);
        }

        static Sprite MakePlume()
        {
            const int n=64;
            var dots=new Color32[n*n];
            var random=new System.Random(1708);
            var white=new Color32(224,255,249,255);
            var ice=new Color32(116,238,237,255);
            var water=new Color32(38,180,220,245);
            var deep=new Color32(22,112,187,222);
            void Dot(float x,float y,float r,Color32 ink)=>Stamp(dots,n,x,y,r,ink);
            for(int ray=0;ray<9;ray++)
            {
                float turn=ray/8f;
                float reach=turn*39+13+random.Next(9);
                float lift=57-turn*33+random.Next(-5,6);
                float foot=10+turn*27;
                for(int k=0;k<=48;k++)
                {
                    float t=k/48f;
                    float x=Mathf.Lerp(foot,reach,t*t);
                    float y=6+lift*t*(1.67f-.67f*t);
                    float r=.47f+5.2f*(1-t);
                    Dot(x,y,r+.94f,t>.64f ? white : ice);
                    Dot(x,y-.48f,r,t>.8f ? ice : water);
                    if(t<.8f) Dot(x-.7f,y-.74f,r*.68f,deep);
                    if(k%6==0) Dot(x+r,y,r*.4f,white);
                }
                for(int j=0;j<5;j++)
                    Dot(reach+random.Next(-5,8),lift+random.Next(2,12),random.Next(8,21)*.1f,j%2==0 ? white : ice);
            }
            for(int i=0;i<40;i++)
            {
                int x=random.Next(3,49), y=random.Next(1,8);
                Dot(x,y,random.Next(2,6),i%3==0 ? ice : water);
                Dot(x,y+2,random.Next(1,4),white);
            }
            return WaterShape(dots,n);
        }

        const int Scale=16, Width=(int)(WatchPattern.HalfWidth*2*Scale),
            Height=(int)(WatchPattern.HalfDepth*2*Scale), CrestHeight=20;
        static readonly Color Mint=new Color(.35f,1,.83f);
        readonly SpriteRenderer floor, crest, flood;
        readonly SpriteRenderer[] rollers=new SpriteRenderer[2];
        readonly Color32[] sheet=new Color32[Width*Height], washFrame=new Color32[Width*Height];
        float wash;
        int lastRow;
        readonly SpriteRenderer[] rings=new SpriteRenderer[WatchPattern.Spouts];
        readonly Color32[] cells=new Color32[Width*Height], spray=new Color32[Width*CrestHeight];
        readonly Vector2 centre;
        readonly Transform root;
        WatchPattern pattern;

        public WatchBreakers(Transform owner,Vector2 origin)
        {
            root=owner;
            centre=origin;
            floor=Layer("Tide mark",Height,-25);
            floor.transform.position=centre;
            crest=Layer("Breaker",CrestHeight,-19);
            flood=Layer("White water",Height,-18);
            flood.transform.position=centre;
            flood.enabled=false;
            if(!curl) curl=MakeCurl(false);
            if(!sunlit) sunlit=MakeCurl(true);
            for(int i=0;i<rollers.Length;i++)
                rollers[i]=BossArt.NewSprite(root,"Curling wave",curl,Color.white,-15);
            for(int i=0;i<rings.Length;i++)
                rings[i]=BossArt.NewSprite(root,"Sounding",BossArt.FineRing,Mint,-21);
            Hide();
        }

        SpriteRenderer Layer(string label,int height,int order)
        {
            var tex=new Texture2D(Width,height,TextureFormat.RGBA32,false)
                {filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            var sprite=Sprite.Create(tex,new Rect(0,0,Width,height),Vector2.one*.5f,Scale,0,SpriteMeshType.FullRect);
            return BossArt.NewSprite(root,label,sprite,Color.white,order);
        }

        public void Dispose()
        {
            // The renderers belong to the gate and are removed with it.
            foreach(var layer in new[]{floor,crest,flood})
            {
                if(!layer || !layer.sprite) continue;
                Object.Destroy(layer.sprite.texture);
                Object.Destroy(layer.sprite);
            }
        }

        public void Hide()
        {
            floor.enabled=crest.enabled=false;
            foreach(var ring in rings) ring.enabled=false;
            foreach(var wave in rollers) wave.enabled=false;
        }

        Vector2 Jet(int i)=>centre+new Vector2(pattern.SpoutX(i),i==0 ? pattern.y : 0);

        public void Mark(WatchPattern next)
        {
            pattern=next;
            bool sound=next.note==Toll.Sound;
            bool safe=next.note==Toll.Undertow;
            floor.enabled=true;
            crest.enabled=!sound;
            foreach(var wave in rollers) wave.enabled=false;
            for(int i=0;i<rings.Length;i++)
            {
                rings[i].enabled=sound || i==0 && safe;
                rings[i].transform.position=sound ? Jet(i) : centre+Vector2.right*next.x;
            }

            for(int i=0;i<Width;i++)
            {
                float x=(i+.5f)/Scale-WatchPattern.HalfWidth;
                for(int j=0;j<Height;j++)
                {
                    float y=(j+.5f)/Scale-WatchPattern.HalfDepth;
                    bool hit=next.Hits(x,y);
                    bool rim=hit && (i==0 || i==Width-1 || j==0 || j==Height-1);
                    // A solid border and diagonal hatching distinguish the flooded
                    // stones even when hue alone is hard to read.
                    bool edge=next.note==Toll.Crosswake ?
                        Mathf.Abs(next.WakeDistance(x,y)-next.radius)<.10f :
                        (next.note==Toll.Breach || next.note==Toll.TwinTide) && Mathf.Abs(Mathf.Abs(x-next.x)-next.radius)<.07f;
                    bool hatch=(i+j)%14<2;
                    cells[j*Width+i]=edge ? new Color32(178,255,225,250) :
                        rim ? new Color32(255,181,97,232) :
                        hit ? new Color32(245,60,68,(byte)(hatch ? 165 : 94)) :
                        sound ? default : new Color32(31,232,180,102);
                }
                if(sound) continue;
                // Stagger the whitecaps and let the open channel split the swell.
                bool gap=next.note!=Toll.Undertow && !next.Hits(x,WatchPattern.HalfDepth);
                int top=12+Mathf.RoundToInt(2*Mathf.Sin(i*.17f)+1.7f*Mathf.Sin(i*.44f));
                for(int j=0;j<CrestHeight;j++)
                {
                    bool foam=j>top-3 || j<2 || (i+3*j)%23==0;
                    spray[j*Width+i]=gap || j>top ? default :
                        foam ? new Color32(225,255,242,246) :
                        j>=top-5 ? new Color32(97,239,219,230) :
                        j>=4 ? new Color32(21,173,204,228) : new Color32(24,93,154,226);
                }
            }
            Paint(floor,cells);
            if(!sound) Paint(crest,spray);
        }

        static void Paint(SpriteRenderer layer,Color32[] colors)
        {
            var tex=layer.sprite.texture;
            tex.SetPixels32(colors);
            tex.Apply(false);
        }

        // The curls stay on the water side of the stone lip. Telegraph the
        // first gap by racing towards it, then peel away for the return.
        void Curl(int id,float x,float size,bool flip,bool gold,float opacity)
        {
            var wave=rollers[id];
            wave.enabled=opacity>.005f;
            if(!wave.enabled) return;
            wave.flipX=flip;
            wave.sprite=gold ? sunlit : curl;
            wave.transform.localScale=Vector3.one*(1.12f*size);
            wave.transform.position=centre+new Vector2(x,WatchPattern.HalfDepth+size*.55f);
            wave.color=InlandCombat.A(Color.white,opacity);
        }

        void DrawCurls(float k,bool gold)
        {
            float p=Mathf.SmoothStep(0,1,k);
            float strength=Mathf.SmoothStep(0,1,k/.21f);
            if(pattern.note==Toll.TwinTide)
            {
                for(int i=0;i<2;i++)
                {
                    int side=i==0 ? -1 : 1;
                    bool back=pattern.returning;
                    float room=WatchPattern.HalfWidth-pattern.x*side-pattern.radius;
                    float size=back ? 2.85f : Mathf.Min(5.25f,room+1.86f);
                    float lip=pattern.x+side*(pattern.radius+.43f*size);
                    float at=back ? pattern.x+side*(.67f+p*1.35f) : Mathf.Lerp(side*9.45f,lip,p);
                    Curl(i,at,size*(.57f+.43f*p),back ? side<0 : side>0,gold,strength);
                }
            }
            else if(pattern.note==Toll.Crosswake)
            {
                int sign=pattern.slope>0 ? 1 : -1;
                Curl(0,sign*Mathf.Lerp(-8.2f,7.45f,p),3.48f+1.45f*Mathf.Sin(Mathf.PI*p),sign<0,gold,strength);
            }
        }

        public void Rise(float k,bool gold,Color signal)
        {
            floor.color=InlandCombat.A(Color.white,.72f+.28f*k);
            DrawCurls(k,gold);
            if(crest.enabled)
            {
                float h=.3f+1.46f*k;
                crest.transform.localScale=new Vector3(1,h,1);
                crest.transform.position=centre+Vector2.up*(WatchPattern.HalfDepth+.52f*h+1.55f*(1-k));
                crest.color=gold ? new Color(1,.82f,.36f) : Color.white;
            }
            foreach(var ring in rings)
            {
                if(!ring.enabled) continue;
                bool safe=pattern.note==Toll.Undertow;
                ring.color=safe ? Mint : signal;
                ring.transform.localScale=Vector3.one*pattern.radius*2*(safe ? 1 : 1-k*.88f);
            }
        }

        public void Break()
        {
            if(pattern.note==Toll.Sound)
            {
                for(int i=0;i<rings.Length;i++)
                {
                    var at=Jet(i);
                    InlandFade.Create(root,BossArt.Ring,at,Vector3.one*.54f,Vector3.one*(pattern.radius*2),Mint,.82f,.32f,-14);
                    for(int side=-1;side<=1;side+=2)
                    {
                        var jet=InlandFade.Create(root,Plume,at+Vector2.right*(side*.47f)+Vector2.up*.78f,
                            new Vector3(.7f,1,1),new Vector3(2.2f,4.34f,1),Color.white,.91f,.56f,-11,side<0);
                        jet.transform.localRotation=Quaternion.Euler(0,0,-side*12);
                    }
                    BossArt.Burst(root,at,Mint,Color.white,16,1,5,.055f,.12f,.46f,0,pattern.radius*.62f);
                }
                return;
            }
            // Save the splash separately. A second peal can start charging
            // immediately without moving the water from the first impact.
            for(int i=0;i<Width;i++)
            for(int j=0;j<Height;j++)
            {
                if(!pattern.Hits((i+.5f)/Scale-WatchPattern.HalfWidth,(j+.5f)/Scale-WatchPattern.HalfDepth))
                {
                    sheet[j*Width+i]=default;
                    continue;
                }
                int slope=pattern.note==Toll.Crosswake ? (int)(pattern.slope*i) : 0;
                int line=(j+Mathf.RoundToInt(3*Mathf.Sin(i*.15f)+2*Mathf.Sin(i*.37f+j*.16f))-slope)%17;
                if(line<0) line+=17;
                sheet[j*Width+i]=line==1 ? new Color32(220,255,250,240) :
                    line<4 ? new Color32(90,235,236,200) : new Color32(16,146,222,175);
            }
            wash=pattern.note==Toll.TwinTide && !pattern.returning ? .43f : .55f;
            lastRow=Height;
            flood.enabled=true;
            Recede(0);
            for(int i=-9;i<=9;i++)
            {
                var at=new Vector2(i,Mathf.Sin(i*4.31f)*1.7f);
                if(!pattern.Hits(at.x,at.y)) continue;
                InlandFade.Create(root,HarborRebirthArt.ShipWake,centre+at,Vector3.one*.46f,
                    new Vector3(1.86f,3.45f,1),Mint,.9f,.44f,-12,i%2==0);
            }
            BossArt.Burst(root,centre+Vector2.up*WatchPattern.HalfDepth,Mint,Color.white,32,1,4,.04f,.12f,.42f,0,2);
        }

        public void Recede(float dt)
        {
            if(!flood.enabled) return;
            wash-=dt;
            if(wash<=0) { flood.enabled=false; return; }
            // The hit happens on gold. The following spray has no hitbox.
            int row=Mathf.RoundToInt(Height*Mathf.Clamp01((wash-.3f)/.35f));
            if(row!=lastRow)
            {
                var tex=flood.sprite.texture;
                if(lastRow==Height) System.Array.Clear(washFrame,0,washFrame.Length);
                System.Array.Copy(sheet,row*Width,washFrame,row*Width,(lastRow-row)*Width);
                tex.SetPixels32(washFrame);
                tex.Apply(false);
                lastRow=row;
            }
            flood.color=InlandCombat.A(Color.white,Mathf.Min(1,wash*3.7f)*(HarborSettings.Flashes ? 1 : .62f));
        }
    }
}
