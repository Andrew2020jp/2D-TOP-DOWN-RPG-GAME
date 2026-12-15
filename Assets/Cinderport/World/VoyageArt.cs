using UnityEngine;

namespace Cinderport
{
    internal static class VoyageArt
    {
#if UNITY_EDITOR
        // One-unit cells define the shoreline and its collision strips together.
        internal static bool Land(int zone,int x,int y)
        {
            int u=Mathf.Abs(x),v=Mathf.Abs(y);
            if(u>18 || v>11) return false;
            if(u<7 && y>=1 || u<3 && y<0) return true;
            if(zone==0) return u+v<25 && !(u>=8 && u<=11 && y>3);
            if(zone==1) return u+v<26 && !(u>5 && u<11 && y<0 && y>-5);
            return u+v<24 && !(u>=7 && u<=10 && (y>2 || y< -3));
        }

        internal static Sprite Terrain(int zone)
        {
            const int w=49*16,h=31*16;
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
            var pixels=new Color32[w*h];
            var rng=new System.Random(216+zone);
            for(int y=0;y<h;y++) for(int x=0;x<w;x++)
            {
                int u=x/16-24,v=y/16-15;
                float n=Mathf.PerlinNoise(x*.052f,y*.08f);
                int color;
                if(!Land(zone,u,v))
                {
                    bool shore=Land(zone,u,v+1)||Land(zone,u,v-1)||Land(zone,u-1,v)||Land(zone,u+1,v);
                    color=shore ? n>.57f?0x90e4d4:0x278ba6 : n>.64f?0x22648c:0x16446d;
                    if(rng.Next(70)==0) color=0x73c9d7;
                }
                else
                {
                    bool trail=Mathf.Abs(u)<2 || Mathf.Abs(v+1)<2 || v>=4 && Mathf.Abs(u)<6;
                    color=zone==0 ? trail?0xe8b882:n>.46f?0x8fbc68:0x72a45a :
                        zone==1 ? trail?0xb57b54:0x895647 : trail?0x73859a:0x486781;
                    if(zone==1 && (y%7==0 || (x+19*(y/7))%44==0)) color=0x533747;
                    if(zone==2 && (y%14==0 || (x+13*(y/14))%26==0)) color=0x374565;
                    if(!Land(zone,u,v-1) && y%16<5) color=0x43344b;
                    else if(!Land(zone,u,v+1) && y%16>12) color=0xfdd397;
                    else if(zone==0 && !trail && rng.Next(62)==0) color=0xf9e183;
                }
                int offset=rng.Next(-5,6)+(int)(n*18)-9;
                pixels[x+y*w]=new Color32((byte)Mathf.Clamp((color>>16)+offset,0,255),
                    (byte)Mathf.Clamp(((color>>8)&255)+offset,0,255),(byte)Mathf.Clamp((color&255)+offset,0,255),255);
            }
            tex.SetPixels32(pixels);tex.Apply();
            return Sprite.Create(tex,new Rect(0,0,w,h),Vector2.one*.5f,16);
        }
#endif
    }
}
