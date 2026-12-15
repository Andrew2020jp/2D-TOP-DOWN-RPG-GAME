using UnityEngine;
using Ground=Cinderport.Frontier.Ground;

namespace Cinderport
{
    internal static class FrontierArt
    {
        // Pixel clusters, bank shadows and plank joints are baked once when crossing a threshold.
        internal static Sprite Surface(Frontier map)
        {
            const int size=24;
            int w=map.Width*size,h=map.Height*size;
            var pixels=new Color32[w*h];
            byte Channel(int value)=> (byte)Mathf.Clamp(value,0,255);
            var lawn=new[]{0x599361,0x9d8451,0x739854,0x465379,0x6b4849};
            var lane=new[]{0xd2ac74,0xdeb16d,0xe1bc80,0x74789c,0xb57454};
            var random=new System.Random(17+map.zone);
            for(int y=0;y<map.Height;y++)
            for(int x=0;x<map.Width;x++)
            {
                var tile=map.terrain[x,y];
                bool water=tile==Ground.Water, rock=tile==Ground.Rock, bridge=tile==Ground.Bridge;
                bool path=tile==Ground.Road;
                bool diff(int dx,int dy)=>x+dx>=0 && x+dx<map.Width && y+dy>=0 && y+dy<map.Height &&
                    map.terrain[x+dx,y+dy]!=tile;
                bool l=diff(-1,0),r=diff(1,0),t=diff(0,1),b=diff(0,-1);
                int rgb=water?map.zone==3?0x284263:0x27748b:rock?map.zone==4?0x392d40:0x57505b:
                    bridge?0xab6741:path?lane[map.zone]:lawn[map.zone];
                int shade=random.Next(-5,6);
                for(int v=0;v<size;v++)
                for(int u=0;u<size;u++)
                {
                    int edge=Mathf.Min(l?u:size,r?size-1-u:size);
                    edge=Mathf.Min(edge,Mathf.Min(b?v:size,t?size-1-v:size));
                    int noise=((u/3*17+v/2*37+x*13+y*71)^v/2*19)%23;
                    int k=shade+noise/2-5;
                    int color=rgb;
                    if(water)
                    {
                        if(edge==0) color=0xc9edcc;
                        else if(edge<3) color=0x4da7ac;
                        else if(v%6==1 && (u+v*3+x*11+y)%19<5) k+=35;
                        else if(edge<6) k+=13;
                    }
                    else if(bridge)
                    {
                        k+=u%5==0?-48:u%5==1?31:0;
                        if(v==0 || v==size-1 || u%5==3 && (v==2 || v==21)) k=-55;
                    }
                    else if(rock)
                    {
                        if(b && v<6) k-=37;
                        else if(edge==0 || v==6 && b) k+=37;
                        else if(v%9==0 || (u+v/9*6)%12==0) k-=14;
                    }
                    else if(path)
                    {
                        if(edge<2+noise%2) k-=25;
                        else if(noise==3) k+=13;
                    }
                    else if(map.zone>=3)
                    {
                        if(v%8==0 || (u+v/8*6)%12==0) k-=17;
                        else if(v%8==1) k+=7;
                    }
                    else
                    {
                        if(noise==9 || noise==18) k+=u%3==1?20:-12;
                        if(tile==Ground.Tree || tile==Ground.House) k-=27;
                    }
                    pixels[(y*size+v)*w+x*size+u]=new Color32(Channel((color>>16)+k),
                        Channel(((color>>8)&255)+k),Channel((color&255)+k),255);
                }
            }
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            return Sprite.Create(texture,new Rect(0,0,w,h),Vector2.one*.5f,size*.5f,0,SpriteMeshType.FullRect);
        }
    }
}
