using UnityEngine;
using Ground=Cinderport.Frontier.Ground;

namespace Cinderport
{
    internal static class FrontierArt
    {
        // Editor bake only. Round the waterline within the collision cell and
        // fan the sand out into a beach at the river mouth. All sampling is in
        // world pixels, so adjacent tiles share the same grain and contours.
        static int Shore(Frontier map,int x,int y,int u,int v,out int shade)
        {
            int px=x*24+u, py=y*24+v;
            int hash=((px*7919+py*104729) ^ (px*py*13)) & 255;
            float patches=Mathf.PerlinNoise(px*.023f,py*.023f);
            float grain=Mathf.PerlinNoise(px*.16f,py*.16f);
            float rough=(grain-.5f)*.22f+(patches-.5f)*.34f;
            shade=(int)(patches*6)*4-10+hash%5;
            Ground tile=map.terrain[x,y];
            if(tile==Ground.Bridge)
            {
                bool pier=x==map.halfX;
                int along=pier?py:px, across=pier?u:v;
                int seam=along%6;
                if(across==0 || across==23) return 0x402e38;
                if(across==1 || across==22) return 0x794332;
                if(across==2 || across==21) return 0xf0b263;
                if(seam==0 || seam==3 && (across==4 || across==19)) return 0x673a32;
                if(seam==1) return 0xe4a05d;
                shade+=(along/6*7)%17-(hash%9);
                return 0xb87444;
            }

            float water=4,road=4,land=4,trees=4;
            float fx=(u-11.5f)/24,fy=(v-11.5f)/24;
            for(int j=-1;j<=1;j++)
            for(int i=-1;i<=1;i++)
            {
                if((uint)(x+i)>=map.Width || (uint)(y+j)>=map.Height) continue;
                Ground near=map.terrain[x+i,y+j];
                float dx=Mathf.Abs(fx-i),dy=Mathf.Abs(fy-j);
                float d=Mathf.Sqrt(dx*dx+dy*dy);
                if(near==Ground.Water || near==Ground.Bridge) water=Mathf.Min(water,d);
                else land=Mathf.Min(land,d);
                if(near==Ground.Road || near==Ground.Bridge) road=Mathf.Min(road,d);
                if(near==Ground.Tree || near==Ground.Rock) trees=Mathf.Min(trees,d);
            }
            // The eastern causeway continues beyond the interaction sign to the edge of the chart.
            if(x==map.Width-1 && y==map.halfY)
            {
                if(v<2 || v>21) return 0x573b39;
                return px%6==0 ? 0x714335 : px%6==1 ? 0xe4a05d : 0xb87444;
            }
            float bank=(water-land)*.5f+rough*.33f;
            if(bank<0)
            {
                shade=(int)(Mathf.PerlinNoise(px*.025f,py*.13f)*6)*3-9;
                if(bank>-.058f) return 0xc3f3dc;
                if(bank>-.16f) return 0x69cbbd;
                if(bank>-.33f) return 0x37acb4;
                if(py%5==0 && Mathf.PerlinNoise(px*.08f,py*.79f)>.68f) return 0x54b6bc;
                return patches>.51f?0x247f99:0x226e91;
            }
            if(bank<.055f) return 0xa77550;
            bool south=y<=map.halfY-10;
            float edge=Mathf.Min(road-.72f,bank-(south?.54f:.17f))+rough;
            if (road<.74f) edge=Mathf.Min(edge,-.03f);
            if(edge<0)
            {
                if(hash<3) shade-=20;
                if(edge>-.08f) return 0xc39259;
                return patches>.48f?0xe9c481:0xdeb579;
            }
            if(edge<.065f) return 0x839b50;
            if(trees<.64f+rough) return 0x417959;
            if(hash<4 && grain>.57f) return 0xc5d070;
            if(grain>.68f) shade+=12;
            return patches>.61f ? 0x82af59 : patches<.41f ? 0x579459 : 0x69a35c;
        }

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
                    if(map.zone==0) color=Shore(map,x,y,u,v,out k);
                    else if(water)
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
