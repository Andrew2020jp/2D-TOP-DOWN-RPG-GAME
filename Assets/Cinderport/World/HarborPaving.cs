using UnityEngine;

namespace Cinderport
{
    // A native 16-pixel grid. The same shoreline mask drives the sea colliders.
    // Bake once; no tile or material instances while the camera travels.
    internal static class HarborPaving
    {
        const int Scale = 16, Width = 152 * Scale, Height = 94 * Scale;
        static Sprite town, sign;
        static Color32 Rgb(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);

        public static Sprite FerrySign()
        {
            if (sign) return sign;
            string[] rows = {
                ".......xxxx.......",
                ".......xggx.......",
                "..xxxxxxxxxxxxxx..",
                ".xggggggggggggggx.",
                ".xgtttttwttttttbx.",
                ".xgttttwwtwttttbx.",
                ".xgtttwwwtwwtttbx.",
                ".xgttwwwwtwwwttbx.",
                ".xgttttttttttttbx.",
                ".xgtwwwwwwwwwwtbx.",
                ".xgttwwwwwwwwttbx.",
                ".xgttttttttttttbx.",
                ".xbbbbbbbbbbbbbbx.",
                "..xxxxxxxxxxxxxx..",
                ".......xbbx.......",
                ".......xgbx.......",
                ".......xgbx.......",
                ".......xgbx.......",
                "......xxxxxx......"
            };
            var colors = new[] { Rgb(0x281c36),Rgb(0xffcd61),Rgb(0x78413d),Rgb(0x165578),Rgb(0xfff9d4) };
            var tex=new Texture2D(rows[0].Length,rows.Length,TextureFormat.RGBA32,false)
                {filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,name="Ferry sign"};
            for(int y=0; y<rows.Length; y++)
            for(int x=0; x<rows[y].Length; x++)
            {
                int color = "xgbtw".IndexOf(rows[y][x]);
                tex.SetPixel(x,rows.Length-y-1,color<0 ? Color.clear : (Color)colors[color]);
            }
            tex.Apply(false,true);
            sign=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,0),Scale,0,SpriteMeshType.FullRect);
            return sign;
        }

        public static Sprite Town()
        {
            if (town != null) return town;
            var rng = new System.Random(420);
            var pixels = new Color32[Width * Height];
            void Dot(int x, int y, int c)
            {
                int col = x + Width / 2, row = y + Height / 2;
                if ((uint)col < Width && (uint)row < Height) pixels[row * Width + col] = Rgb(c);
            }
            void Rect(int x, int y, int w, int h, int c)
            {
                for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) Dot(x+i, y+j, c);
            }
            // Cache the coast profile per tile. Dark offshore water gives way to
            // shallow jade at wharves and the inside of narrow canals.
            const int halfW=Width/2, halfH=Height/2;
            int[] sea={0x102748,0x14345c,0x174568,0x205574,0x236888,0x27869a,0x31939c,0x49b0a9};
            var distance=new int[Width/Scale,Height/Scale];
            for(int x=0;x<distance.GetLength(0);x++)
            for(int y=0;y<distance.GetLength(1);y++)
            {
                int closest=9;
                for(int i=-8;i<=8;i++)
                for(int j=-8;j<=8;j++)
                {
                    int d=Mathf.Max(Mathf.Abs(i),Mathf.Abs(j));
                    if(d<closest && PortPlan.Tile(x-Width/Scale/2+i,y-Height/Scale/2+j)!=0) closest=d;
                }
                distance[x,y]=closest;
            }
            for(int y=-halfH;y<halfH;y+=2)
            for(int x=-halfW;x<halfW;x+=4)
            {
                int d=distance[(x+halfW)/Scale,(y+halfH)/Scale];
                float n=Mathf.PerlinNoise((x+1677)*.014f,(y+862)*.052f);
                int value=Mathf.Clamp(Mathf.FloorToInt(n*4.8f+3.5f-d*.48f),0,sea.Length-1);
                Rect(x,y,4,2,sea[value]);
            }
            for(int i=0;i<32400;i++)
            {
                int x=rng.Next(-halfW,halfW),y=rng.Next(-halfH,halfH);
                int d=distance[(x+halfW)/Scale,(y+halfH)/Scale];
                if(d==0) continue;
                Rect(x,y,rng.Next(2,13),1,i%9==0 && d<7?0x70ced0:i%3==0?0x246587:0x1a4267);
            }

            // Vertical seawalls, warm coping stones and little turquoise streaks of foam.
            void Wall(int x,int y,bool rock)
            {
                int h=rock?23:14;
                Rect(x,y-h-2,16,h+4,0x172c48);
                for(int j=0;j<h-1;j+=5)
                {
                    int s=(j/5%2)*5;
                    for(int px=-s;px<16;px+=10)
                    {
                        int l=Mathf.Max(0,px),w=Mathf.Min(px+9,16)-l;
                        Rect(x+l,y-h+j,w,4,j<5?0x354262:rock?0x735058:0x635469);
                        Rect(x+l,y-h+j+3,w,1,rock?0x995f50:0x907883);
                    }
                }
                Rect(x+rng.Next(4),y-h-3-rng.Next(2),rng.Next(6,14),1,0x8ce1d3);
            }

            int[] grass={0x38645b,0x39755c,0x448358,0x55935c,0x5d9952};
            int[] orchard={0x697643,0x7a813e,0x8d9244,0x9d9a49,0xaeaa57};
            int[] meadow={0x387260,0x40886b,0x499661,0x57a264,0x67a758};
            int[] ash={0x614355,0x765358,0x7e5758,0x926454,0x936053};
            int[] flags={0x958073,0xa58a76,0xa78e7e,0xb39980,0xaf9072,0xb79880};
            int[] grey={0x52647a,0x667384,0x686c82,0x717c91,0x6f7d8e,0x7d8197};
            int[] kiln={0x925e4e,0x96604f,0x9d6456,0xa77055,0xb6795a,0xb3725d};
            int[] pearl={0x70919c,0x7e99a0,0x89a8aa,0x89a9b2,0x93a7ac,0x8da7ad};
            int[] timber={0x965842,0x905344,0x804841,0xa36447,0xa96345,0xa86550};

            for(int ty=PortPlan.Bottom;ty<PortPlan.Top;ty++)
            for(int tx=PortPlan.Left;tx<PortPlan.Right;tx++)
            {
                if (PortPlan.Tile(tx,ty)!=1) continue;
                int district=PortPlan.DistrictIndex(new Vector2(tx+.5f,ty+.5f));
                int x0=tx*Scale, y0=ty*Scale;
                bool south=PortPlan.Tile(tx,ty-1)==0, north=PortPlan.Tile(tx,ty+1)==0;
                bool west=PortPlan.Tile(tx-1,ty)==0, east=PortPlan.Tile(tx+1,ty)==0;
                bool rock=district==3 || district==6 || district==7 || district==5;
                if(south) Wall(x0,y0,rock);
                bool wooden=district==9 || district==8;
                bool hot=district==1 || district==3;
                int[] verge=district==6?orchard:district==2||district==7?meadow:district==3?ash:grass;
                int[] paving=hot?kiln:district==4||district==2||district==10?pearl:district==5?grey:flags;
                for(int y=y0;y<y0+16;y++)
                for(int x=x0;x<x0+16;x++)
                {
                    float wx=(x+.5f)/Scale, wy=(y+.5f)/Scale;
                    float edge=PortPlan.Street(wx,wy)*Scale;
                    int c;
                    if(wooden && edge>2)
                    {
                        int v=(y+1024)%8, u=(x+1280+((y+1024)/8%3)*11)%32;
                        c=timber[((y+1024)/8+(x+1280)/64)%6];
                        if(u==0||v==0) c=0x623e44;
                        else if(v==7) c=0xd08d58;
                        else if(v==3 && u==4) c=0x4c3442;
                        else if(v==2 && u>17 && u<25 || v==5 && u>5 && u<16) c=0x9c6046;
                        else if(v==6 && u>21 && u<29) c=0xb2744b;
                    }
                    else if(edge<3)
                    {
                        int v=(y+1024)%8,row=(y+1024)/8;
                        int u=(x+1680+row%2*7)%14;
                        int id=(x+1680+row%2*7)/14;
                        // Vary wear per flagstone, including at tile seams. All
                        // colors leave ample contrast for people and pickups.
                        int seed=id*9127 ^ row*223 ^ id*row*31;
                        c=paving[seed%paving.Length];
                        int nick=(seed>>4)%9+2;
                        if(v==0 || u==0 || (v==1 && u==1) ||
                            (v==7 && u==13 && (seed&4)!=0)) c=hot?0x674755:0x635864;
                        else if(v==7) c=hot?0xcd8760:district==5?0x9397b2:paving==pearl?0xb8c6bd:0xcbb39b;
                        else if(v==1 || u==13 || (v==2 && (seed&32)!=0 && u==nick)) c-=0x131015;
                        else if(u==1 || (v==6 && u>=nick && u<=nick+2)) c+=0x100e0b;
                        else if(v==3+(seed%3) && (u==nick || (u==nick-1 && (seed&2)!=0)))
                            c+=(seed&128)==0 ? -0x0e0c0e : 0x110e0c;
                        if(edge>=-1) c=edge<0||edge>1?0x615667:0xd1ad79;
                        if(district==0)
                        {
                            float r=Mathf.Sqrt(x*x+(y+36)*(y+36));
                            if(Mathf.Abs(r-65)<1 || Mathf.Abs(r-49)<1) c=0xf1be71;
                            if(r<63 && r>58) c=0x725d6b;
                            if(r<58 && r>56) c=0xcf9c64;
                        }
                        if(district==5 && Mathf.Abs(x)<92 && y>301 && y<433)
                        {
                            int a=Mathf.Abs(x),b=Mathf.Abs(y-368);
                            float r=Mathf.Sqrt(a*a+b*b);
                            // A brass wind rose echoes the astrolabe in the room above.
                            if(r<43)
                            {
                                int dy=y-368;
                                bool sunward=(x>=0)==(dy>=0);
                                c=r>=42 ? 0x433757 : r>=40 ? 0xf6c674 : r>=38 ? 0x97624e :
                                    r>=36 ? 0x353653 : r>=35 ? 0xe7a960 : 0x46547a;
                                if(r<35 && (x%7==0 || dy%7==0)) c=0x414d70;
                                if(Mathf.Abs(r-25)<.6f || Mathf.Abs(r-17)<.6f) c=0x998578;
                                if(r<34 && r>28 && (a<2 || b<2 || Mathf.Abs(a-b)<2)) c=0xffd680;
                                int diagonal=a+b+Mathf.Abs(a-b)*4;
                                int cardinal=Mathf.Max(a,b)+Mathf.Min(a,b)*4;
                                if(diagonal<=42) c=diagonal>37?0x433757:(a>b)==sunward?0xe5ad59:0x9c5745;
                                if(cardinal<=36) c=cardinal>31?0x493652:(a>b)==sunward?0xf0a044:0xffe99b;
                                if(r<6) c=r>5?0x493652:r>=3.5f?0xffcd66:r>2?0x338297:0x90e8cf;
                            }
                        }
                    }
                    else
                    {
                        float n=Mathf.PerlinNoise((x+1401)*.042f,(y+1137)*.042f);
                        int g=Mathf.Clamp((int)(n*4.84f),0,4);
                        if(rng.Next(16)==0) g=Mathf.Min(4,g+1);
                        c=edge<5?0x375851:verge[g];
                    }
                    Dot(x,y,c);
                }
                // Directional trim is omitted where the pier meets the stone.
                for(int k=0;k<16;k+=8)
                {
                    int trim=wooden?0xca824b:0xd7b287;
                    if(south || north)
                    {
                        int baseY=south?y0:y0+11;
                        Rect(x0+k,baseY,8,5,0x48405a);
                        Rect(x0+k,baseY+1,7,3,0x967c76);
                        Rect(x0+k,baseY+3,7,2,trim);
                    }
                    if(west || east)
                    {
                        int baseX=west?x0:x0+12;
                        Rect(baseX,y0+k,4,8,0x48405a);
                        Rect(baseX+1,y0+k,3,7,0x907779);
                        Rect(baseX+1,y0+k+6,3,1,trim);
                    }
                }
                if (wooden || south || west || east || north) continue;
                int px=x0+rng.Next(2,14),py=y0+rng.Next(2,13);
                if(PortPlan.Street(px/16f,py/16f)<.5f || rng.Next(6)==1) continue;
                int flower=rng.Next(9);
                int color=flower==0?0xffdb77:flower==1?0xfbeccd:flower==2?0xff9488:district==6?0xcdaf59:0x80b450;
                Rect(px-2,py,4,1,0x295945);
                Dot(px-2,py+2,color); Dot(px+1,py+1,color); Dot(px+2,py+2,color);
            }

            // A bridge has no side rail at its ends. The four-unit wide main decks
            // run continuously onto land, including at the two ends of the canal.
            foreach (var r in PortPlan.Bridges)
            {
                bool vertical=r.height>r.width;
                int across=(vertical?r.width:r.height)*Scale;
                int length=(vertical?r.height:r.width)*Scale;
                void Plank(int u,int v,int w,int h,int c)
                {
                    if(vertical) Rect(r.xMin*Scale+u,r.yMin*Scale+v,w,h,c);
                    else Rect(r.xMin*Scale+v,r.yMin*Scale+u,h,w,c);
                }
                Plank(0,0,across,length,0x362840);
                for(int v=0;v<length;v+=8)
                {
                    Plank(1,v+1,across-2,7,timber[rng.Next(6)]);
                    Plank(2,v+7,across-4,1,0xdd965b);
                    Plank(6+rng.Next(across-26),v+3,12,1,0xb57554);
                    Plank(7,v+4,2,1,0x4c3340); Plank(across-9,v+4,2,1,0x4c3340);
                }
                for(int s=0;s<2;s++)
                {
                    int ex=s*(across-4);
                    Plank(ex,0,4,length,0x543746);
                    Plank(ex+1,0,2,length,0xe3a463);
                    for(int v=7;v<length-4;v+=23)
                    {
                        Plank(ex-2,v-4,8,10,0x39283d); Plank(ex-1,v-3,6,8,0x88443a);
                        Plank(ex-1,v-1,6,2,0xe6a24f); Plank(ex-1,v+3,6,2,0xf2c78b);
                    }
                }
            }
            var tex = new Texture2D(Width,Height,TextureFormat.RGBA32,false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Port streets" };
            tex.SetPixels32(pixels);
            tex.Apply(false,true);
            town = Sprite.Create(tex,new Rect(0,0,Width,Height),new Vector2(.5f,.5f),Scale,0,SpriteMeshType.FullRect);
            return town;
        }
    }
}
