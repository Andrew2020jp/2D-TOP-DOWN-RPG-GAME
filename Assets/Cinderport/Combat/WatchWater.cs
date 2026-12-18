using UnityEngine;

namespace Cinderport
{
    // A pixel layer in the same 16 px/unit grid as the quay. Its lifetime follows
    // the gate or the whale, which stays in the scene longer for the farewell.
    internal sealed class WatchWater : MonoBehaviour
    {
        internal const int Scale=16;
        internal static readonly Color32 Shadow=new Color32(11,42,94,213),
            Deep=new Color32(20,75,143,244), Blue=new Color32(21,127,187,249),
            Teal=new Color32(33,176,207,250), Aqua=new Color32(70,211,219,251),
            Ice=new Color32(142,240,231,252), Foam=new Color32(232,255,246,255),
            Honey=new Color32(255,183,70,250), Sun=new Color32(255,244,170,255);
        internal SpriteRenderer Layer { get; private set; }
        internal Color32[] Pixels { get; private set; }
        Texture2D texture;
        Sprite sprite;
        int width,height;

        internal static WatchWater Create(Transform root,string label,int w,int h,int order)
        {
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false)
                {name=label,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
            var art=Sprite.Create(tex,new Rect(0,0,w,h),Vector2.one*.5f,Scale,0,SpriteMeshType.FullRect);
            art.hideFlags=HideFlags.DontSave;
            var layer=BossArt.NewSprite(root,label,art,Color.white,order);
            layer.enabled=false;
            var water=layer.gameObject.AddComponent<WatchWater>();
            water.Layer=layer;
            water.texture=tex;
            water.sprite=art;
            water.width=w;
            water.height=h;
            water.Pixels=new Color32[w*h];
            return water;
        }

        void OnDestroy()
        {
            if(sprite) Destroy(sprite);
            if(texture) Destroy(texture);
        }

        internal void Clear()=>System.Array.Clear(Pixels,0,Pixels.Length);
        internal void Show(float opacity=1)
        {
            texture.SetPixels32(Pixels);
            texture.Apply(false);
            Layer.color=InlandCombat.A(Color.white,opacity);
            Layer.enabled=true;
        }

        // Stable random samples. Neither the fight RNG nor the rendering frame
        // rate changes a drop's speed, launch time or landing point.
        internal static float Seed(int i)
        {
            uint h=unchecked((uint)i*2654435761u+11213u);
            h=unchecked((h^(h>>16))*0x7feb352du);
            return ((h^(h>>15))&65535)*(1f/65536);
        }

        internal static float Noise(float x)
        {
            int a=Mathf.FloorToInt(x);
            float f=x-a;
            return Mathf.LerpUnclamped(Seed(a),Seed(a+1),f*f*(3-2*f));
        }

        // Bilinear value noise stretches into streamlines when sampled at
        // different rates across and along the direction of flow.
        internal static float Field(float x,float y)
        {
            int a=Mathf.FloorToInt(x), b=Mathf.FloorToInt(y);
            float u=x-a, v=y-b;
            int n=a+193*b;
            return Mathf.LerpUnclamped(Mathf.LerpUnclamped(Seed(n),Seed(n+1),u),
                Mathf.LerpUnclamped(Seed(n+193),Seed(n+194),u),v);
        }

        internal static Color32 Fade(Color32 ink,float opacity)
        {
            ink.a=(byte)(ink.a*Mathf.Clamp01(opacity));
            return ink;
        }

        internal void Dot(int x,int y,Color32 ink)
        {
            if((uint)x<width && (uint)y<height) Pixels[x+y*width]=ink;
        }

        internal void Disc(float x,float y,float r,Color32 ink)
        {
            int x0=Mathf.Max(0,Mathf.CeilToInt(x-r)),x1=Mathf.Min(width-1,(int)(x+r));
            int y0=Mathf.Max(0,Mathf.CeilToInt(y-r)),y1=Mathf.Min(height-1,(int)(y+r));
            for(int v=y0;v<=y1;v++)
            for(int u=x0;u<=x1;u++)
                if((u-x)*(u-x)+(v-y)*(v-y)<=r*r) Pixels[u+v*width]=ink;
        }

        // Interrupted, flattened rings where droplets touch the surface.
        internal void Ripple(float x,float y,float rx,float ry,float phase,Color32 ink)
        {
            int count=Mathf.CeilToInt(rx*5);
            for(int i=0;i<count;i++)
            {
                float a=i*(2*Mathf.PI/count);
                float chop=Noise(a*3+phase);
                if(chop<.29f) continue;
                int u=Mathf.RoundToInt(x+rx*Mathf.Cos(a));
                int v=Mathf.RoundToInt(y+ry*Mathf.Sin(a)+chop);
                Dot(u,v,ink);
                if(chop>.6f) Dot(u+1,v,ink);
            }
        }

        // Roll from the point of contact towards the shoulders. As the whale
        // rises, the crest spreads out and leaves gaps in the foam.
        internal void BowWave(float age,float side,float shoulderY)
        {
            if(age<=0 || age>=WatchMotion.TailSettle) { Layer.enabled=false; return; }
            Clear();
            // A stagger can put the head lower than a normal tail sweep.
            // Part the water around the snout and keep the eye visible.
            transform.localPosition=Vector2.down*(1.43f+Mathf.Max(0,-shoulderY-.72f));
            float t=age/WatchMotion.TailSettle;
            float push=Mathf.SmoothStep(0,1,age/.23f);
            float centre=width*.5f+side*(19-25*push);
            float span=12+42*Mathf.Sqrt(t);
            float force=Mathf.SmoothStep(0,1,age/.16f)*(1-Mathf.SmoothStep(0,1,(t-.35f)/.65f));
            for(int x=0;x<width;x++)
            {
                float u=(x-centre)/span;
                if(Mathf.Abs(u)>1) continue;
                float chop=Noise(Mathf.Abs(x-centre)*.21f-t*6);
                float snout=Mathf.Clamp01((width*.5f-x)*side/17);
                float crest=8+4*u*u+chop*3+force*(3+2*Noise(x*.09f+t)-6*snout)+2*Field(x*.5f,t*6);
                float depth=(1-u*u)*(4+force*10);
                for(int y=(int)crest;y>crest-depth;y--)
                {
                    float d=(crest-y)/depth;
                    float foam=Field(x*.32f-t*side*4,y*.7f+t*4);
                    if(foam<t*.48f) continue;
                    var ink=d<.12f || foam>.83f ? Foam : d<.32f ? Ice : foam>.53f ? Aqua : Blue;
                    Dot(x,y,Fade(ink,1-d));
                }
                if(chop>.63f && Seed(x)>.45f) Dot(x,(int)crest+2,Foam);
            }
            Show(force*(HarborSettings.Flashes ? .93f : .67f));
        }

        // A sheet first leaves the water in connected fingers. The trailing
        // liquid falls short while the faster tips separate into spray.
        internal void Splash(float x,float y,float span,float lift,float age,int seed,int jets)
        {
            if(age<=0 || age>=1) return;
            for(int i=0;i<jets;i++)
            {
                int id=seed+i*17;
                float spread=(i+Seed(id))/jets;
                float rise=lift*(1-.68f*spread)*(.68f+Seed(id+1)*.44f);
                float run=span*(.12f+.88f*spread);
                float t=(age-.12f*Seed(id+2))/(.66f+.2f*Seed(id+3));
                if(t<=0) continue;
                if(t>=1)
                {
                    if(t<1.28f && i%3==0)
                        Ripple(x+run,y,2+(t-1)*35,1+(t-1)*6,id,Fade(Ice,1-(t-1)*3.57f));
                    continue;
                }
                // Successive parcels start more slowly as the pressure
                // falls. The detached tip keeps its full ballistic arc.
                float widthAtBase=Mathf.Min(3,Mathf.Abs(span)*.63f/jets);
                float step=.49f/(rise+Mathf.Abs(run)*.35f);
                float lag=Mathf.Min(t,.32f);
                for(float s=t-lag;s<=t;s+=step)
                {
                    float d=t-s, speed=1-d*1.68f;
                    if(s>speed) continue;
                    float sx=x+run*s*speed;
                    float sy=y+rise*4*s*(speed-s);
                    float r=.71f+widthAtBase*Mathf.Clamp01(d*4)*(1-t);
                    Disc(sx,sy,r+.54f,d<.041f ? Foam : Ice);
                    Disc(sx,sy,r,d<.04f ? Ice : d<.14f ? Aqua : d<.22f ? Teal : Blue);
                    if(d>.069f && i%3!=1) Dot(Mathf.RoundToInt(sx),Mathf.RoundToInt(sy),Teal);
                }
                for(int j=0;j<3;j++)
                {
                    float p=t*(1.02f+.27f*Seed(id+5+j));
                    if(p>=1) continue;
                    float dx=x+run*p+span*.18f*(Seed(id+10+j)-.5f)*p;
                    float dy=y+rise*4*p*(1-p)*(1+.26f*Seed(id+6+j));
                    Disc(dx,dy,.72f+.68f*Seed(id+12+j),j==0 ? Ice : Foam);
                }
            }
        }
    }
}
