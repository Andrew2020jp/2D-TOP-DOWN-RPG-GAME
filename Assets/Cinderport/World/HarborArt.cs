using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Cinderport
{
    // The desktop game reads the same sprite sheets in the Editor and the standalone player.
    // Cell coordinates are measured from the top left.
    internal static partial class HarborArt
    {
        static readonly Dictionary<string, Texture2D> Sheets = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        static readonly RectInt[] Citizens = {
            new RectInt(183,129,321,418), new RectInt(760,224,321,328),
            new RectInt(198,754,299,379), new RectInt(749,750,296,378)
        };
        static readonly RectInt[] Guardians = {
            new RectInt(48,0,543,578), new RectInt(637,0,562,578),
            new RectInt(107,638,411,582), new RectInt(637,638,583,582)
        };
        static readonly RectInt[] Houses = {
            new RectInt(35,3,608,614), new RectInt(650,20,578,597),
            new RectInt(20,688,630,537), new RectInt(666,621,545,617)
        };
        static readonly RectInt[] Props = {
            new RectInt(45,16,352,382), new RectInt(462,20,350,380), new RectInt(876,19,333,404),
            new RectInt(23,404,391,386), new RectInt(441,409,390,383), new RectInt(849,447,406,334),
            new RectInt(134,793,174,428), new RectInt(422,832,393,373), new RectInt(835,809,416,410)
        };

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern int CinderportReadSheet(string name, [System.Runtime.InteropServices.Out] byte[] destination);
#endif

        static byte[] ReadSheet(string name)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            int size = CinderportReadSheet(name, null);
            if (size <= 0) throw new FileNotFoundException(name + ".png");
            var bytes = new byte[size];
            CinderportReadSheet(name, bytes);
            return bytes;
#else
            return File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath, "Cinderport", name + ".png"));
#endif
        }

        static Texture2D Sheet(string name)
        {
            if (Sheets.TryGetValue(name, out var cached) && cached) return cached;
            return Sheets[name] = LoadTexture(name);
        }

        static Texture2D LoadTexture(string name)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            // Read collision masks before discarding CPU pixels. Avoid a synchronous
            // GPU readback when the town or a new stage is first opened.
            bool solid = name == "Districts" || name == "Houses" || name == "Wharf" ||
                         name == "Market" || name == "Waystones" || name == "Supplies";
            if (!tex.LoadImage(ReadSheet(name), !solid)) throw new InvalidDataException(name + ".png");
            if (solid)
            {
                SpriteContour.Remember(tex, tex.GetPixels32());
                tex.Apply(false, true);
            }
            tex.name = name;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Point;
            return tex;
        }

        // Keep a round trip warm without pinning every full-screen loading texture.
        static Sprite passage, previousPassage;
        internal static Sprite Passage(string name)
        {
            if (passage && passage.texture.name == name) return passage;
            if (previousPassage && previousPassage.texture.name == name)
            {
                (passage, previousPassage) = (previousPassage, passage);
                return passage;
            }
            var texture = LoadTexture(name);
            if (previousPassage)
            {
                UnityEngine.Object.Destroy(previousPassage.texture);
                UnityEngine.Object.Destroy(previousPassage);
            }
            previousPassage = passage;
            var rect = new Rect(0, 0, texture.width, texture.height);
            passage = Sprite.Create(texture, rect, new Vector2(.5f, .5f), texture.height, 0, SpriteMeshType.FullRect);
            passage.name = name;
            return passage;
        }

        static Sprite Slice(string name, int id, RectInt rect, float height, float pivot = 0, float pivotX = .5f)
        {
            string key = name + id;
            if (Sprites.TryGetValue(key, out var cached) && cached) return cached;
            var tex = Sheet(name);
            var uv = new Rect(rect.x, tex.height - rect.yMax, rect.width, rect.height);
            var sprite = Sprite.Create(tex, uv, new Vector2(pivotX, pivot), rect.height / height, 0, SpriteMeshType.FullRect);
            sprite.name = key;
            return Sprites[key] = sprite;
        }

        internal static Sprite TravelerFrame(int id, RectInt rect, int centre, int sole) =>
            TravelerSheetFrame("Traveler", id, rect, centre, sole);

        internal static Sprite TravelerVerticalFrame(int id, RectInt rect, int centre, int sole) =>
            TravelerSheetFrame("TravelerVertical", id, rect, centre, sole);

        internal static Sprite TravelerBreakFrame(int id, RectInt rect, int centre, int sole) =>
            TravelerSheetFrame("TravelerBreak", id, rect, centre, sole);

        internal static Sprite TravelerCounterFrame(int id, RectInt rect, int centre, int sole) =>
            TravelerSheetFrame("TravelerCounter", id, rect, centre, sole);

        internal static Sprite TravelerSheetFrame(string sheet, int id, RectInt rect, int centre, int sole)
        {
            // A single pixel density across all poses keeps the head size steady.
            const float pixelsPerUnit = 224f;
            return Slice(sheet, id, rect, rect.height / pixelsPerUnit,
                (rect.yMax - sole + .44f * pixelsPerUnit) / rect.height,
                (centre - rect.x) / (float)rect.width);
        }

        // The two distinct pupils and the narrow bridge between them on Rusk's face.
        internal static Sprite OpenEyes => Slice("Hillfolk",12,new RectInt(894,512,42,9),1,.5f);

        public static Sprite CompanionSkillIcon(int id) =>
            Slice("CompanionSkills", id, new RectInt(id % 3 * 418, id / 3 * 418, 418, 418), 1, .5f);

        public static Sprite SkillIcon(int id) =>
            Slice("SkillAtlas", id, new RectInt(id % 3 * 418, id / 3 * 418, 418, 418), 1, .5f);

        static readonly RectInt[] SeaActors = {
            new RectInt(58,54,362,398), new RectInt(552,76,420,318), new RectInt(1060,54,410,398),
            new RectInt(1,516,492,460), new RectInt(496,491,514,470), new RectInt(1011,508,525,448)
        };
        internal static Sprite SeaActor(int zone,bool boss)
        {
            int id=zone+(boss?3:0);
            return Slice("SeaGuardians",id,SeaActors[id],1,.5f);
        }

        static readonly RectInt[] WatchProps={
            new RectInt(54,37,510,559),new RectInt(671,34,535,585),
            new RectInt(54,639,528,600),new RectInt(648,682,582,542)
        };
        internal static Sprite AtollProp(int id) => Slice("AtollLandmarks",id,WatchProps[id],1);
        internal static Sprite Pilot => Slice("NiaPilot",0,new RectInt(221,119,751,1062),1.38f);

        public static Sprite Full(string name)
        {
            var tex = Sheet(name);
            return Slice(name, 0, new RectInt(0, 0, tex.width, tex.height), 1, .5f);
        }
        public static Sprite Citizen(int id, bool greet = false) =>
            Slice(greet ? "Greetings" : "Citizens", id, Citizens[id], id == 1 ? 1.02f : id == 0 ? 1.28f : 1.16f);

        static readonly RectInt[] CompanionArt = {
            new RectInt(115, 19, 534, 719),
            new RectInt(704, 42, 618, 696),
            new RectInt(1372, 109, 512, 629)
        };
        public static Sprite CompanionPortrait(int id) =>
            Slice("Companions", id, CompanionArt[id], 1, .5f);
        // The sheets have square cells. Some rows sit a little lower in their
        // cell, so align boots to an individual baseline before drawing a portrait.
        public static Sprite Resident(int id)
        {
            int cell = id % 12, row = cell / 4;
            if(id>=24)
            {
                int y=id<36 ? row==0?359:row==1?717:1065 : row==0?355:row==1?700:1058;
                int h=id<36 ? 329 : 323;
                return Slice(id<36?"Dockfolk":"Hillfolk",cell,new RectInt(cell%4*362+8,y-h,346,h),
                    id==33 || id==45 ? 1.12f : 1.37f);
            }
            int bottom = id < 12 ? (row == 0 ? 330 : row == 1 ? 689 : 1052) :
                (row == 0 ? 361 : row == 1 ? 701 : 1055);
            int height = id < 12 ? 301 : 322;
            return Slice(id < 12 ? "Woodfolk" : "Seafolk", cell,
                new RectInt((cell % 4) * 362 + 12, bottom - height, 338, height),
                id == 7 || id == 17 ? 1.08f : 1.29f);
        }

        static readonly RectInt[] TrailArt = {
            new RectInt(44,0,287,344), new RectInt(374,8,328,334),
            new RectInt(735,1,338,351), new RectInt(1091,51,312,296),
            new RectInt(55,375,275,325), new RectInt(403,376,280,326),
            new RectInt(747,363,295,334), new RectInt(1113,372,283,325),
            new RectInt(58,808,273,246), new RectInt(412,758,275,295),
            new RectInt(740,753,287,300), new RectInt(1103,722,293,331)
        };
        public static Sprite Trail(int id) => Slice("Waystones",id,TrailArt[id],1,id < 4 ? .5f : 0);

        static readonly RectInt[] Supplies = {
            new RectInt(55,55,325,321), new RectInt(450,39,337,339), new RectInt(862,45,339,332),
            new RectInt(72,419,293,380), new RectInt(455,418,330,379), new RectInt(855,473,355,294),
            new RectInt(32,839,370,375), new RectInt(450,820,335,392), new RectInt(850,830,360,385)
        };
        static Sprite elixir;
        internal static Sprite ItemIcon(int kind)
        {
            if (kind!=HarborMarket.Elixir) return Supply(HarborMarket.Items[kind].icon);
            if (elixir) return elixir;
            return elixir=SeasonArt.Paint("Sunburst Elixir",new[]{
                "......####......",".....#gwwg#.....",".....#abba#.....","....#ggwwgg#....",
                "....#aaaaaa#....",".....#wppb#.....","....#wwpppb#....","...#wwpppppb#...",
                "..#wwggggggab#..",".#wwgggwgggaab#.",".#wgggwwwggaab#.",".#gggwwwwwggab#.",
                ".#agggwwwggaab#.",".#aggggwgggaab#.",".#baagggggaabb#.","..#baaaaaaabb#..",
                "...#pbbbbbbp#...","....#ggwwgg#....",".....######....."
            },"#gbwap",new Color32[]{new(39,19,45,255),new(255,192,37,255),new(132,52,57,255),
                new(255,252,194,255),new(235,102,26,255),new(175,216,255,255)},.5f,19);
        }

        public static Sprite Supply(int kind) => Slice("Supplies",kind,Supplies[kind],1);

        static readonly RectInt[] DistrictArt = {
            new RectInt(24,15,382,394), new RectInt(432,15,390,394), new RectInt(848,16,383,393),
            new RectInt(23,419,383,384), new RectInt(436,418,377,385), new RectInt(836,428,405,375),
            new RectInt(12,836,394,383), new RectInt(430,807,389,416), new RectInt(837,833,407,391)
        };
        static readonly RectInt[] MarketArt = {
            new RectInt(22,31,326,314), new RectInt(381,22,326,323), new RectInt(745,21,325,324),new RectInt(1114,15,316,336),
            new RectInt(25,372,325,320), new RectInt(373,397,335,293),new RectInt(730,390,343,309),new RectInt(1097,422,337,263),
            new RectInt(25,795,312,245),new RectInt(413,719,260,348),new RectInt(736,721,342,344),new RectInt(1095,735,343,326)
        };
        public static Sprite Room(int id)
        {
            var sheet=Sheet("Rooms");
            int w=sheet.width/2,h=sheet.height/2;
            return Slice("Rooms",id,new RectInt(id%2*w+2,id/2*h+2,w-4,h-4),1,.5f);
        }
        public static Sprite Building(int id) => id<0 ? House(-1-id) : Slice("Districts",id,DistrictArt[id],1);
        public static Sprite Market(int id) => Slice("Market",id,MarketArt[id],1);

        public static Sprite House(int id) => Slice("Houses", id, Houses[id], 1);
        public static Sprite Prop(int id) => Slice("Wharf", id, Props[id], 1);
        public static Sprite[] Frames(int boss)
        {
            int i = boss * 2;
            return new[] { Slice("Guardians", i, Guardians[i], 2.3f, .5f),
                           Slice("Guardians", i + 1, Guardians[i + 1], 2.3f, .5f) };
        }

        public static SpriteRenderer Place(Transform parent, string label, Sprite sprite, Vector2 p, float scale, int order)
        {
            var sr = BossArt.NewSprite(parent, label, sprite, Color.white, order);
            sr.transform.localPosition = p;
            sr.transform.localScale = new Vector3(scale, scale, 1);
            return sr;
        }
    }
}
