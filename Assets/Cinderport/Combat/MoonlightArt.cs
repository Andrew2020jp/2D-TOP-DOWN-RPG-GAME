using UnityEngine;

namespace Cinderport
{
    // B16 uses the same knight atlas in both phases. Everything here is light,
    // kept under the encounter root and reused across casts.
    internal sealed class MoonlightArt
    {
        internal static readonly Color Ember=new Color(1,.08f,.04f);
        static readonly Color Ice=new Color(.38f,.83f,1);
        static readonly Color Silver=new Color(.89f,.98f,1);
        static Sprite moon, glint, lane, beam;
        internal static Sprite Lane => lane;
        internal static Sprite Wave => moon ? moon : (moon=Crescent());
        readonly Transform knight;
        readonly SpriteRenderer blade, edge, halo, star, ray, pool, wave, reflection, crest;
        readonly SpriteRenderer[] motes=new SpriteRenderer[8], trail=new SpriteRenderer[2], traces=new SpriteRenderer[3];
        readonly SpriteRenderer[] visible=new SpriteRenderer[22];
        int count;

        internal MoonlightArt(Transform root,Material water)
        {
            knight=root;
            SpriteRenderer Make(string name,Sprite sprite,int order)
            {
                var sr=BossArt.NewSprite(root,name,sprite,Color.white,order);
                sr.enabled=false;
                return sr;
            }
            if(!lane) lane=LightTexture("Moonlit path",true);
            if(!beam) beam=LightTexture("Moonbeam",false);
            if(!glint) glint=CompanionFlourish.Glyph("Moon glint",
                "....#....","....#....","...###...","...###...","#########","...###...","...###...","....#....","....#....");
            blade=Make("Moonlit edge",BossArt.Square,-2);
            edge=Make("Moonlit core",BossArt.Square,-1);
            star=Make("Tip light",glint,-1);
            halo=Make("Moon halo",BossArt.SoftDisc,-3);
            ray=Make("Moonbeam",beam,-16);
            pool=Make("Light on water",BossArt.SoftDisc,-19);
            wave=Make("Moonlight crescent",Wave,-1);
            crest=Make("Crescent spark",glint,-1);
            reflection=Make("Moonlight wake",moon,-21);
            for(int i=0;i<motes.Length;i++) motes[i]=Make("Silver glint",i%3==0?glint:BossArt.Square,-2);
            for(int i=0;i<trail.Length;i++) trail[i]=Make("Crescent trail",moon,-9-i);
            for(int i=0;i<traces.Length;i++)
            {
                var trace=traces[i]=Make("Moonrush echo",null,-10-i);
                if(water) trace.sharedMaterial=water;
            }
        }

        // A pair of broken water lines shows the width without hiding the
        // reflection. The shaft fades towards the moon at the top of the pier.
        static Sprite LightTexture(string name,bool path)
        {
            const int size=96;
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,false) {
                name=name, filterMode=FilterMode.Point, hideFlags=HideFlags.DontSave
            };
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++) for(int x=0;x<size;x++)
            {
                float u=(x+.5f)/size, v=(y+.5f)/size;
                float a;
                if(path)
                {
                    int edge=Mathf.Min(y,size-1-y);
                    a=edge<2 && x%9<6 ? .83f : edge<5 ? .18f : .036f;
                    a*=Mathf.Clamp01(Mathf.Min(u,1-u)*14);
                }
                else
                {
                    float r=Mathf.Abs(u-.5f)*2;
                    float shaft=Mathf.Clamp01(1-r/(.38f+v*.62f));
                    a=shaft*shaft*(1-v)*(.72f+.28f*Mathf.Cos(u*52));
                }
                pixels[y*size+x]=new Color(1,1,1,a);
            }
            tex.SetPixels32(pixels);
            tex.Apply(false,true);
            var sprite=Sprite.Create(tex,new Rect(0,0,size,size),Vector2.one*.5f,size,0,SpriteMeshType.FullRect);
            sprite.name=name;
            return sprite;
        }

        // The outer edge is the gameplay parabola. The feathered blue pixels
        // behind its silver core are the wake, not an additional hit.
        static Sprite Crescent()
        {
            const int ppu=32,w=52,h=80,front=44;
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false) {
                name="Moonlight crescent",filterMode=FilterMode.Point,
                wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave
            };
            var pixels=new Color32[w*h];
            for(int y=0;y<h;y++)
            {
                float side=(y+.5f-h*.5f)/ppu;
                float thickness=KnightWave.Thickness(side)*ppu;
                int lip=front-Mathf.RoundToInt(KnightWave.Edge(side,1)*ppu);
                for(int x=0;x<w;x++)
                {
                    float d=(lip-x)/thickness;
                    pixels[y*w+x]=d<-.28f || d>2.3f ? default :
                        d<0 ? new Color32(102,194,255,115) :
                        d<.2f ? new Color32(168,246,255,255) :
                        d<.67f ? new Color32(248,255,255,255) :
                        d<.86f ? new Color32(166,228,255,255) :
                        d<1 ? new Color32(81,185,255,245) :
                        d<1.45f ? new Color32(75,135,255,128) : new Color32(58,119,252,54);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false,true);
            var sprite=Sprite.Create(tex,new Rect(0,0,w,h),new Vector2((front+.5f)/w,.5f),ppu,0,SpriteMeshType.FullRect);
            sprite.name=tex.name;
            return sprite;
        }

        internal void Clear()
        {
            while(count>0) visible[--count].enabled=false;
        }

        void Show(SpriteRenderer s,Vector2 at,float w,float h,Color tint,float alpha,float degrees=0)
        {
            if(alpha<=0) return;
            s.transform.localPosition=at;
            s.transform.localScale=new Vector3(w,h,1);
            s.transform.localRotation=Quaternion.Euler(0,0,degrees);
            s.color=InlandCombat.A(tint,alpha);
            s.enabled=true;
            visible[count++]=s;
        }

        internal void Vow(Vector2 hand,Vector2 mask,float time)
        {
            Clear();
            float light=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.15f,.48f,time))*
                Mathf.SmoothStep(1,0,Mathf.InverseLerp(.9f,1.23f,time));
            var at=Vector2.Lerp(hand,mask,Mathf.InverseLerp(.5f,.68f,time));
            float k=HarborSettings.Flashes?1:.52f;
            float ignite=Mathf.InverseLerp(.53f,.68f,time);
            Show(halo,at,1.85f,1.85f,Color.Lerp(Ice,Ember,ignite),.82f*light*k);
            Show(star,at,.56f,.56f,Silver,.82f*light*k*(1-ignite));
            Show(pool,Vector2.down*1.12f,4,.75f,Ice,light*.68f*k);
            Show(blade,mask,1.2f,.04f,Ember,Mathf.Clamp01(1-Mathf.Abs(time-.72f)/.22f)*.78f*k);
        }

        internal void Charge(Vector2 guard,Vector2 tip,float t)
        {
            float strength=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.09f,.72f,t))*
                Mathf.Clamp01((1.09f-t)/.13f);
            if(strength<=0) return;
            float accent=HarborSettings.Flashes?1:.53f;
            Vector2 point=Vector2.Lerp(guard,tip,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.14f,.73f,t)));
            var line=point-guard;
            float angle=Mathf.Atan2(line.y,line.x)*Mathf.Rad2Deg;
            Show(blade,(point+guard)*.5f,line.magnitude,.26f,Ice,.87f*strength*accent,angle);
            Show(edge,(point+guard)*.5f,line.magnitude,.113f,Silver,strength,angle);
            Show(halo,point,2.05f,2.05f,Ice,strength*.84f*accent);
            Show(star,point,.42f*strength,.63f*strength,Silver,strength*accent);
            Show(pool,new Vector2(point.x,-1.12f),3.4f,.65f,Ice,.73f*strength*accent);
            var light=Vector2.up*5.3f-(Vector2)knight.localPosition-point;
            Show(ray,point+light*.5f,2.2f,light.magnitude,Ice,.54f*strength*accent,
                Mathf.Atan2(light.y,light.x)*Mathf.Rad2Deg-90);
            for(int i=0;i<motes.Length;i++)
            {
                float p=Mathf.Repeat(t*1.44f+i*.37f,1);
                float side=i%2==0 ? -1 : 1;
                float size=i%3==0 ? .16f : .06f;
                var at=point+new Vector2((.52f+i*.19f)*side,1.8f+(i%3)*.61f)*(1-p);
                Show(motes[i],at,size,size,Silver,Mathf.Sin(p*Mathf.PI)*strength*accent,45);
            }
        }

        internal void Fly(Vector2 aim,float distance,KnightWave shot)
        {
            float angle=Mathf.Atan2(aim.y,aim.x)*Mathf.Rad2Deg;
            float extra=HarborSettings.Flashes?1:.42f;
            Vector2 at=aim*distance,across=Vector2.Perpendicular(aim);
            float travelled=distance-shot.start;
            float scale=shot.scale;
            Show(wave,at,scale,scale*shot.sweep,Color.white,1,angle);
            // A spark runs along the cutting edge in the same direction as
            // the sword. The opposite trails stay behind the live crescent.
            float side=shot.sweep*scale*Mathf.Lerp(-1.09f,1.09f,Mathf.SmoothStep(0,1,travelled/2.25f));
            var point=at+across*side-aim*shot.Lip(side);
            Show(crest,point,.39f,.58f,Silver,.97f*extra,angle);
            for(int i=0;i<trail.Length;i++)
            {
                float lag=.39f*scale*(i+1);
                float fade=Mathf.Clamp01(travelled/lag);
                Show(trail[i],at-aim*lag-across*(shot.sweep*lag*.26f),scale,scale*shot.sweep,Ice,
                    fade*extra*(.52f-i*.25f),angle);
            }
            Show(reflection,at+Vector2.down*.92f,.98f*scale,-.38f*scale*shot.sweep,Ice,.43f*extra,-angle);
        }

        internal void Trace(int index,Sprite sprite,Vector2 offset,bool left,float opacity)
        {
            var image=traces[index];
            image.sprite=sprite;
            image.flipX=left;
            Show(image,offset,FerryStage.Scale,FerryStage.Scale,Ice,
                opacity*(.54f-index*.12f)*(HarborSettings.Flashes?1:.42f));
        }
    }
}
