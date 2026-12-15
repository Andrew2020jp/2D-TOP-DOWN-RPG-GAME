using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborWorld
    {
        internal const int CampfireId=940;
        internal Vector2? CampfirePoint {get;private set;}
        SpriteRenderer fieldEmbers;

        void BuildCampfire()
        {
            if(field==HarborGame.Home) CampfirePoint=new Vector2(-1.1f,2.36f);
            else if(field==HarborPeople.Crossing) CampfirePoint=new Vector2(-9.75f,1.1f);
            if(!CampfirePoint.HasValue) return;
            var at=CampfirePoint.Value;
            var obj=HarborArt.Place(transform,"Trail camp",CampArt.Fire,at+Vector2.down*.28f,1.38f,2);
            var box=obj.gameObject.AddComponent<BoxCollider2D>();
            box.offset=new Vector2(0,.19f);
            box.size=new Vector2(.66f,.42f);
            fieldEmbers=Glow(at+Vector2.up*.38f,2.9f,Color.clear);
            fieldEmbers.sortingOrder=3;
        }

        void CheckCampfire(ref float best,ref int nearest)
        {
            if(!CampfirePoint.HasValue) return;
            fieldEmbers.color=new Color(1,.57f,.15f,.28f+.074f*Mathf.Sin(Time.time*8));
            float d=Vector2.Distance(player.position,CampfirePoint.Value);
            if(d<best && d<1.7f){nearest=CampfireId;best=d;}
        }
    }

    internal static class CampArt
    {
        static Sprite fire,tent,stew,ground;
        static readonly Color32[] Palette={
            new Color32(29,23,41,255), new Color32(94,52,49,255), new Color32(165,76,44,255),
            new Color32(233,135,55,255), new Color32(255,198,83,255), new Color32(255,239,159,255),
            new Color32(76,68,87,255), new Color32(140,131,136,255), new Color32(213,194,164,255),
            new Color32(35,95,100,255), new Color32(72,157,139,255),new Color32(144,207,160,255)
        };
        static Sprite Paint(string name,params string[] rows)=>SeasonArt.Paint(name,rows,"0123456789ab",Palette,0,rows.Length);
        internal static Sprite Fire=>fire?fire:fire=Paint("Embers",
            ".........3........",
            "....4....43.......",
            "........344...4...",
            "......3.3443......",
            ".....34434543.....",
            "....344445543.3...",
            "....34545554443...",
            "..00344555554300..",
            ".0870344555430870.",
            ".0611023344301600.",
            "001222113322211000",
            "087011222211110870",
            "067700111100077760",
            ".0000870078700000.",
            "....066006660.....",
            ".....00..000......");
        internal static Sprite Pot=>stew?stew:stew=Paint("Kettle",
            ".......00.......",
            "......0880......",
            ".....08..80.....",
            "....08....80....",
            "...08......80...",
            "..000000000000..",
            ".07888888888770.",
            "0062223443222600",
            "0600000000000060",
            ".06776666666660.",
            ".06776666666110.",
            ".06766666661110.",
            "..066666661110..",
            "...0000000000...",
            "..012100001210..",
            "..0000....0000..");
        internal static Sprite Tent=>tent?tent:tent=Paint("Canvas",
            "..........00....................",
            ".........04400000000000.........",
            "........04bbaaaaaaaaaaa0........",
            "........0ba9abbbbbbbbbbb0.......",
            ".......0ba00aabbbbbbbbbba0......",
            "......0ba0110aaabbbbbbbbaa0.....",
            "......0ba01310aabbbbbbbbaa0.....",
            ".....0ba011310aaabbbbbbbbaa0....",
            "....0ba01133110aaaabbbbbbaaa0...",
            "....0ba01043310aaaaabbbbbaaa0...",
            "...0ba0104433310aaaaabbbbaaaa0..",
            "...0aa0105533310aaaaaaaaaaaaa0..",
            "..04440105543310444444444444440.",
            "..03330105543310333333333333330.",
            "..0a901011311110aa9aaaaaaaa9aa0.",
            ".0ba901000000010aaa999999999990.",
            ".0a9900888888809999999999999990.",
            "00000000000000000000000000000000",
            "01...0........0..............010",
            "00............................00");

        internal static Sprite Clearing()
        {
            if(ground) return ground;
            const int w=320,h=180;
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            var px=new Color32[w*h];
            var rng=new System.Random(176);
            for(int y=0;y<h;y+=2)
            for(int x=0;x<w;x+=2)
            {
                int dx=x-160,dy=y-88;
                float r=Mathf.Sqrt(dx*dx+dy*dy*1.65f)+rng.Next(-5,6)+Mathf.Sin(x*.18f)*3;
                bool trail=r<46 || Mathf.Abs(dx)<16 && dy<0 || Mathf.Abs(dy-dx*.44f)<11 && dx>0 && dx<94 ||
                    Mathf.Abs(dy+dx*.43f)<12 && dx<0 && dx>-94;
                bool grass=r>101;
                Color32 c=trail?new Color32(181,128,78,255):grass?new Color32(43,89,72,255):new Color32(93,134,74,255);
                int k=rng.Next(-9,9);
                for(int i=0;i<4;i++)
                {
                    int n=k+(i==2 && rng.Next(13)==0?22:0);
                    px[(y+i/2)*w+x+i%2]=new Color32((byte)(c.r+n),(byte)(c.g+n),(byte)(c.b+n),255);
                }
            }
            tex.SetPixels32(px);tex.Apply(false,true);
            return ground=Sprite.Create(tex,new Rect(0,0,w,h),Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
        }
    }
}
