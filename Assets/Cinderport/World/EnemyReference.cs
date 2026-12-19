#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Cinderport
{
    // This stays in the runtime assembly (editor only) to use the exact gameplay slices,
    // including generated night and trial sprites. No source import settings are changed.
    public static class EnemyReference
    {
        const int Width=2580, Margin=48, RowHeight=378;
        static readonly Color32 Paper=Ink(0xfff0cb), Gold=Ink(0xffca73), Mint=Ink(0x70e0c9);
        static Color32 Ink(int rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        static Sprite Prefab(string name) =>
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/"+name+".prefab").GetComponent<SpriteRenderer>().sprite;
        static Sprite Frame(string name, string pose=null) => AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/"+name+".png")
            .OfType<Sprite>().OrderBy(s=>s.name,StringComparer.Ordinal).First(s=>pose==null || s.name==pose);

        public static Sprite[] CheckFieldMoves(int family) => HarborArt.FieldMoves(family);

        public static void CheckWatchMoves()
        {
            var poses=(WatchMotion.Pose[])Enum.GetValues(typeof(WatchMotion.Pose));
            var clips=WatchMotion.Keys;
            var sprites=poses.Select(p=>WatchMotion.Get(p).sprite).Append(WatchMotion.Bell).ToArray();
            if(clips.Length!=Enum.GetValues(typeof(WatchMotion.Clip)).Length ||
                clips.SelectMany(track=>track).Select(key=>key.pose).Distinct().Count()!=poses.Length ||
                sprites.Distinct().Count()!=poses.Length+1 ||
                sprites.Skip(3).Any(s=>!s || s.texture.width!=1536 || s.texture.height!=1024))
                throw new InvalidDataException("Missing B17 motion art or unused pose");
            foreach(var track in clips)
            {
                if(track.Length<2 || track[0].at!=0 || track[track.Length-1].at>100)
                    throw new InvalidDataException("Incomplete B17 animation");
                for(int i=1;i<track.Length;i++)
                    if(track[i].at<=track[i-1].at)
                        throw new InvalidDataException("Unordered B17 key poses");
            }
            foreach(var pose in poses.Where(p=>p<WatchMotion.Pose.Free))
            {
                var frame=WatchMotion.Get(pose);
                var bounds=frame.sprite.bounds;
                if(!bounds.Contains(frame.link/WatchMotion.Scale) || !bounds.Contains(frame.bell/WatchMotion.Scale))
                    throw new InvalidDataException("B17 bell or chain outside the sprite at "+pose);
            }
            static Vector3 Tail(float age)
            {
                float x=0,y=0,pitch=0;
                WatchMotion.TailRecoil(age,ref y,ref pitch,ref x);
                return new Vector3(x,y,pitch);
            }
            var plunge=Tail(.19f);
            var lift=Tail(.44f);
            if(WatchMotion.Sample(WatchMotion.Clip.Sweep,1).sprite!=WatchMotion.Sample(WatchMotion.Clip.FollowThrough,0).sprite ||
                plunge.y>=Tail(0).y || plunge.x>=0 || plunge.z<=0 || lift.y<=0 || lift.z>=0 ||
                Tail(WatchMotion.TailSettle-.001f).sqrMagnitude>.0001f || Tail(WatchMotion.TailSettle)!=Vector3.zero)
                throw new InvalidDataException("B17 tail sweep must dip, rebound and settle after contact");

            static bool Shows(float seconds,WatchMotion.Pose pose) =>
                WatchMotion.Sample(WatchMotion.Clip.Farewell,seconds/WatchMotion.FarewellTime).sprite==
                    WatchMotion.Get(pose).sprite;
            if(!Shows(.3f,WatchMotion.Pose.Front) || !Shows(WatchMotion.Unhook-.01f,WatchMotion.Pose.Lift) ||
                !Shows(WatchMotion.Unhook+.01f,WatchMotion.Pose.Free) || !Shows(.94f,WatchMotion.Pose.Look) ||
                !Shows(1.28f,WatchMotion.Pose.Bow) || !Shows(1.54f,WatchMotion.Pose.Bow) ||
                !Shows(1.86f,WatchMotion.Pose.Descend))
                throw new InvalidDataException("B17 must turn, shed the bell, look back, close her eye and dive");
            foreach(int side in new[]{-1,1})
            {
                float previousTime=0,previousDistance=float.MaxValue;
                for(int j=0;j<4;j++)
                {
                    var link=new WayfarerEnemy.FallingLink(Vector2.up,side,9-j,j);
                    var start=link.Position(link.delay);
                    var end=link.Position(link.Landing);
                    if(start!=link.from || end!=link.to || !Mathf.Approximately(end.y,-1) || end.x*side<=start.x*side ||
                        end.x*side>=previousDistance || link.Landing<=previousTime ||
                        link.Position(link.delay+link.flight*.2f).y<=start.y)
                        throw new InvalidDataException("B17 chain links must fly out and land separately");
                    previousTime=link.Landing;
                    previousDistance=end.x*side;
                }
            }
        }

        [MenuItem("Cinderport/Export Enemy Reference")]
        public static void Export()
        {
            const int columns=4;
            int rows=4+(HarborAftermath.Count+columns-1)/columns;
            var page=new Sheet(176+rows*RowHeight+76);
            page.Text("CINDERPORT",Margin,44,9,Gold);
            page.Text("ENEMY FIELD GUIDE",Margin+609,65,6,Paper);
            page.Text("CHAPTER 01  /  SPRITE REFERENCE",Width-Margin-31*24,76,4,Mint);
            page.Box(Margin,139,Width-2*Margin,3,Ink(0x876949));
            page.Row(0,5,Ink(0x9fc6fc));
            page.Card("L01  LEGACY","Blue Slime","The Beginning",Prefab("Enemies/Blue Slime"));
            page.Card("L02  LEGACY","Ghost","Eastwatch",Prefab("Enemies/Ghost"));
            var grape=Prefab("Enemies/Enemie1");
            page.Card("L03  LEGACY","Grape","Briar Hollow",grape);
            page.Card("L04  LEGACY","Red Demon","Prefab only",Prefab("demon_idle_1"));
            page.Card("L05  LEGACY","Hooded Knight","Old Crossing / B16",Frame("HoodedKnight/hooded knight idle"));

            page.Row(1,5,Mint);
            page.Card("F01  FIELD","Mote / Spore","Reedwater Coast",HarborArt.Trail(0));
            page.Card("F02  FIELD","Shore Turtle","Reedwater Coast",HarborArt.Trail(1));
            page.Card("F03  FIELD","Jelly","Reedwater Coast",HarborArt.Trail(2));
            page.Card("F04  FIELD","Sand Crab","Reedwater Coast",HarborArt.Trail(3));
            page.Card("F05  RARE","Gilt Crab","Chapel Yard / F04",HarborArt.Trail(3),WayfarerEnemy.Gilt);
            page.Row(2,5,Mint);
            page.Card("S01  COAST","Shell Runner",HarborWorld.CoastNames[0],HarborArt.SeaActor(0,false));
            page.Card("S02  COAST","Mist Gull",HarborWorld.CoastNames[1],HarborArt.SeaActor(1,false));
            page.Card("S03  COAST","Reef Wisp",HarborWorld.CoastNames[2],HarborArt.SeaActor(2,false));
            page.Card("N01  NIGHT","Nightshade Stalker","Wilderness / Night",SeasonArt.StalkerFrames[0]);
            page.Card("N02  NIGHT","Moonlit Phantom","Wilderness / Full moon",SeasonArt.LunarFrames[0]);

            page.Row(3,6,Ink(0xcaadff));
            page.Card("E01  ELITE","Crown Jelly","Reedwater / F03",HarborArt.Trail(2));
            page.Card("E02  ELITE","Basalt Claw","Copperpine / F04",HarborArt.Trail(3));
            page.Card("E03  ELITE","Pearl Wisp","Drowned Choir / F01",HarborArt.Trail(0));
            page.Card("E04  ELITE","Kilnback","Cinder Aqueduct / F02",HarborArt.Trail(1));
            page.Card("G01  TALE",HarborWorld.Guardians[2],"Prism Mine / F03",HarborArt.Trail(2));
            page.Card("G02  TALE",HarborWorld.Guardians[3],"Driftglass Isle / F04",HarborArt.Trail(3));

            Sprite[] bosses={
                HarborArt.Frames(0)[0],HarborArt.Frames(1)[0],Prefab("Slime King"),Prefab("Boss/Big Ghost "),
                Prefab("Boss/Crystal Knight"),grape,Frame("spider boss/Spider Actions/idle/actions0081"),
                HarborArt.Full("CopperHeart"),HarborArt.Full("MoonEater"),
                WayfarerEnemy.TrialArt(0),WayfarerEnemy.TrialArt(1),WayfarerEnemy.TrialArt(2),
                HarborArt.SeaActor(0,true),HarborArt.SeaActor(1,true),HarborArt.SeaActor(2,true),
                Frame("HoodedKnight/hooded knight attack","hooded knight attack_6"),HarborArt.Full("Bellmaw")
            };
            if(bosses.Length!=HarborAftermath.Count) throw new InvalidDataException("Add the missing boss sprites to EnemyReference.");
            for(int i=0;i<bosses.Length;i++)
            {
                if(i%columns==0) page.Row(4+i/columns,columns,Gold);
                page.Card("B"+(i+1).ToString("00")+"  BOSS",HarborUI.BossTitle(i),
                    HarborAftermath.All[i].place+(i==2?" / L01":i==3?" / L02":i==5?" / L03":i==HarborAftermath.Knight?" / L05":""),bosses[i]);
            }
            // Use the spare slots on the B17 row without assigning new boss IDs.
            if(bosses.Length%columns==1)
            {
                page.Card("B17  MOTION","Bell Peal",HarborWorld.AtollName,WatchMotion.Get(WatchMotion.Pose.Sing).sprite);
                page.Card("B17  MOTION","Tail Sweep",HarborWorld.AtollName,WatchMotion.Get(WatchMotion.Pose.Flukes).sprite);
                page.Card("B17  MOTION","Farewell",HarborWorld.AtollName,WatchMotion.Get(WatchMotion.Pose.Look).sprite,
                    follow:WatchMotion.Get(WatchMotion.Pose.Bow).sprite);
            }
            page.Text("BASE SPRITES   /   SHARED ART IS MARKED BY ID   /   DISPLAY SIZES NORMALIZED",Margin,page.Height-52,3,Gold);
            page.Save(Path.Combine(Application.dataPath,"../Documentation/Art/Enemy-Reference.png"));
        }

        sealed class Sheet
        {
            public readonly int Height;
            readonly Color32[] pixels;
            int x,y,step;
            Color32 accent;
            public Sheet(int height)
            {
                Height=height;
                pixels=new Color32[Width*height];
                Box(0,0,Width,height,Ink(0x0a1121));
            }

            public void Row(int row,int count,Color32 color)
            {
                x=Margin;
                y=176+row*RowHeight;
                step=(Width-2*Margin+16)/count;
                accent=color;
            }

            public void Card(string code,string name,string place,Sprite sprite,Color? tint=null,Sprite follow=null)
            {
                if(!sprite) throw new InvalidDataException("Missing enemy sprite: "+name);
                int w=step-16, mid=x+w/2;
                Box(x,y,w,RowHeight-18,Ink(0x31425b));
                Box(x+2,y+2,w-4,RowHeight-22,Ink(0x152037));
                Box(x,y,56,4,accent);
                Box(x+2,y+266,w-4,92,Ink(0x10192b));
                Text(code,x+19,y+18,3,accent);
                if(follow)
                {
                    Draw(sprite,mid-w/4+10,y+151,w/2-36,208,tint??Color.white);
                    Draw(follow,mid+w/4-10,y+151,w/2-36,208,tint??Color.white);
                }
                else Draw(sprite,mid,y+151,w-48,208,tint??Color.white);
                int size=Math.Min(4,(w-20)/(name.Length*6));
                Text(name,mid-(name.Length*6-1)*size/2,y+282,size,Paper);
                Text(place,mid-(place.Length*6-1)*3/2,y+324,3,accent);
                x+=step;
            }

            // Read through a temporary target so sprite atlases may remain non-readable.
            void Draw(Sprite sprite,int mid,int cy,int width,int height,Color tint)
            {
                Rect r=sprite.rect;
                int w=(int)r.width,h=(int)r.height;
                var source=sprite.texture;
                var prior=RenderTexture.active;
                var rt=RenderTexture.GetTemporary(source.width,source.height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
                var crop=new Texture2D(w,h,TextureFormat.RGBA32,false);
                Color32[] data;
                try
                {
                    Graphics.Blit(source,rt);
                    RenderTexture.active=rt;
                    crop.ReadPixels(r,0,0,false);
                    data=crop.GetPixels32();
                }
                finally
                {
                    RenderTexture.active=prior;
                    RenderTexture.ReleaseTemporary(rt);
                    UnityEngine.Object.DestroyImmediate(crop);
                }
                int left=w,right=-1,bot=h,top=-1;
                for(int j=0;j<h;j++) for(int i=0;i<w;i++)
                {
                    if(data[j*w+i].a<12) continue;
                    left=Math.Min(left,i); right=Math.Max(right,i);
                    bot=Math.Min(bot,j); top=Math.Max(top,j);
                }
                if(right<0) throw new InvalidDataException("Empty sprite: "+sprite.name);
                int sw=right-left+1,sh=top-bot+1;
                float scale=Math.Min((float)width/sw,(float)height/sh);
                if(scale>2) scale=Mathf.Floor(scale);
                int dw=Mathf.RoundToInt(sw*scale),dh=Mathf.RoundToInt(sh*scale);
                for(int j=0;j<dh;j++) for(int i=0;i<dw;i++)
                {
                    Color c=(Color)data[(bot+j*sh/dh)*w+left+i*sw/dw]*tint;
                    int index=(Height-cy-dh/2+j)*Width+mid-dw/2+i;
                    c=Color.Lerp(pixels[index],c,c.a);
                    c.a=1;
                    pixels[index]=c;
                }
            }

            public void Box(int left,int top,int width,int height,Color32 ink)
            {
                for(int j=0;j<height;j++) Array.Fill(pixels,ink,(Height-1-top-j)*Width+left,width);
            }

            // 5x7 pixel type keeps the reference independent of installed system fonts.
            const string Letters="ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-/' .";
            static readonly string[] Glyphs={
                "7e1111117e","7f49494936","3e41414122","7f4141221c","7f49494941","7f09090901","3e41495132",
                "7f0808087f","00417f4100","2040413f01","7f08142241","7f40404040","7f020c027f","7f0408107f",
                "3e4141413e","7f09090906","3e4151215e","7f09192946","2649494932","01017f0101","3f4040403f",
                "1f2040201f","7f2018207f","6314081463","0304780403","6151494543",
                "3e5149453e","00427f4000","4261514946","2141454b31","1814127f10","2745454539","3c4a494930",
                "0171090503","3649494936","064949291e","0808080808","2010080402","0000030000","0000000000","0000606000"
            };
            public void Text(string text,int left,int top,int size,Color32 ink)
            {
                foreach(char c in text.ToUpperInvariant())
                {
                    int id=Letters.IndexOf(c);
                    if(id<0) throw new InvalidDataException("Add reference glyph: "+c);
                    for(int i=0;i<5;i++)
                    {
                        int bits=Convert.ToInt32(Glyphs[id].Substring(i*2,2),16);
                        for(int j=0;j<7;j++) if((bits&(1<<j))!=0) Box(left+i*size,top+j*size,size,size,ink);
                    }
                    left+=size*6;
                }
            }

            public void Save(string path)
            {
                var texture=new Texture2D(Width,Height,TextureFormat.RGB24,false);
                try
                {
                    texture.SetPixels32(pixels);
                    texture.Apply();
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    File.WriteAllBytes(path,texture.EncodeToPNG());
                    Debug.Log("Enemy reference exported to "+path);
                }
                finally { UnityEngine.Object.DestroyImmediate(texture); }
            }
        }
    }
}
#endif
