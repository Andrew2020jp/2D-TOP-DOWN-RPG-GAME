using UnityEngine;

namespace Cinderport
{
    // Pixel map at the player's native 16 pixels per unit. Physical edges follow the
    // quay and the centre pier. All ornamental variation uses a local, stable seed.
    internal static class HarborPaving
    {
        const int Scale = 16, Width = 48 * Scale, Height = 32 * Scale;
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
            // Night blue water with curling bands of reflected lantern light.
            int[] sea = { 0x17325a, 0x193c67, 0x1c4974, 0x215d7e, 0x256c88, 0x267e94 };
            for (int y = -Height/2; y < Height/2; y += 2)
            for (int x = -Width/2; x < Width/2; x += 4)
            {
                float d = Mathf.Max(Mathf.Abs(x)-216, Mathf.Max(-90-y, y-124));
                float n = Mathf.PerlinNoise((x+420)*.018f, (y+265)*.063f);
                int value = Mathf.Clamp((int)(n*4f+2.4f-d*.038f), 0, sea.Length-1);
                Rect(x,y,4,2,sea[value]);
            }
            for (int i = 0; i < 4600; i++)
            {
                int x = rng.Next(-378,379), y = rng.Next(-250,250);
                Rect(x,y,rng.Next(2,12),1,i%8==0 ? 0x65bcc3 : i%3==0 ? 0x246587 : 0x1a4267);
            }
            // Seawall, coping stones, and bright foam where the waves meet the dock.
            Rect(-220,-95,440,221,0x162c47);
            for (int j=0;j<3;j++)
            for (int x=-218+j%2*5; x<218; x+=11)
            {
                Rect(x,-94+j*5,10,4,j==0?0x38405c:0x5a5064);
                Rect(x,-91+j*5,9,1,j==0?0x455977:0x87707a);
                if (j==0) Rect(x+rng.Next(4),-96-rng.Next(3),rng.Next(5,14),1,0x70d6ce);
            }
            Rect(-218,-80,436,202,0x434359);
            for (int x=-217;x<217;x+=12)
            {
                Rect(x,-80,11,6,0x907f80);
                Rect(x,-75,11,2,0xd9b48b);
                Rect(x,-80,11,1,0x66546a);
            }
            // A grass apron around individual paved streets and the circular fountain plaza.
            int[] grass = {0x35665c,0x39755c,0x40805c,0x529158};
            int[] flags = {0x958073,0xa58a76,0xa78e7e,0xb39980,0xaf9072,0xb79880};
            for (int y=-74; y<=121; y++)
            for (int x=-215; x<=215; x++)
            {
                int a = Mathf.Abs(x), b = Mathf.Abs(y);
                int g = Mathf.Clamp((int)(Mathf.PerlinNoise((x+301)*.042f,(y+137)*.042f)*4.5f),0,3);
                if(rng.Next(15)==0) g = Mathf.Min(3,g+1);
                int c = grass[g];
                int road = Mathf.Min(b-20, a-21, Mathf.Max(Mathf.Abs(a-117)-18,-y-53));
                int radius = Mathf.RoundToInt(Mathf.Sqrt(x*x+(y+22)*(y+22)));
                road = Mathf.Min(road,radius-54);
                if(y>70) road=16;
                if(road<4)
                {
                    int v = (y+168)%8, row = (y+168)/8;
                    int u = (x+600+row%2*7)%14;
                    int id = (x+600+row%2*7)/14;
                    c = flags[(int)((uint)(id*9127 ^ row*223 ^ id*row*31)%flags.Length)];
                    if(v==0 || u==0 || (v==1 && u==1)) c=0x8e756b;
                    else if(v==7) c=0xc0a185;
                    if (road>=0) c = road==3 || road==0 ? 0x665967 : 0xcba77e;
                    if (radius==52 || radius==48) c=0xe2b77a;
                    if (radius<48 && radius>43) c=0x70606c;
                    if (radius<43 && radius>40) c=0xd3a779;
                }
                else if (road<6) c=0x385e50;
                Dot(x,y,c);
            }
            for (int i=0;i<600;i++)
            {
                int x=rng.Next(-211,210), y=rng.Next(-69,107);
                if (pixels[(y+Height/2)*Width+x+Width/2].r>90) continue;
                int c=i%5==0?0xe5b96c:i%4==0?0xf7dd9c:0x7bae58;
                Rect(x,y,3,1,0x295945);
                Dot(x-1,y+2,c);Dot(x+1,y+1,c);Dot(x+2,y+2,c);
            }
            // South pier with pegged timber planks, posts and yellow rope bindings.
            Rect(-25,-143,50,75,0x272841);
            for (int y=-139;y<=-69;y+=6)
            {
                Rect(-23,y,46,5,0x9a5d4c);
                Rect(-23,y+4,46,1,0xd79260);
                Rect(-21+rng.Next(20),y+2,12,1,0xb67550);
                Dot(-19,y+2,0x4c3c49); Dot(19,y+2,0x4c3c49);
            }
            for(int s=-1;s<=1;s+=2)
            for(int y=-139;y<=-67;y+=24)
            {
                Rect(s*23-3,y,7,12,0x422c3d);
                Rect(s*23-2,y+2,5,9,0x874438);
                Rect(s*23-3,y+5,7,2,0xe7ac6e);
                Rect(s*23-2,y+10,5,2,0xffce82);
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
