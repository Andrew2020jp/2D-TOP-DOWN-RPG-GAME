using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborWorld
    {
        internal const int InspectEcho = 1120;
        SpriteRenderer echo, echoDetail;
        Vector2 echoAnchor;
        float echoTouch;
        static readonly string[] EchoNames = {
            "Ferry duck", "Listen to the hive", "Greet the mice", "Hum the last line",
            "Check the bow", "Look in the pocket", "Listen to the wind",
            "Catch the dawn", "Read Yva's page", "Ring the morning bell"
        };
        static readonly string[] EchoLines = {
            "She has the best seat on the Gull.",
            "Under the hum, a latch clicks. Then a voice. 'Dad!'",
            "Two tiny oars. Three mice. One mushroom left for Morel.",
            "A voice beyond the hedge holds the very last note.",
            "Two loops and a crooked knot. Kit came this way.",
            "Kit stitched a little red heart over the tear.",
            "Two voices cross the bridge, a beat apart.",
            "A whole sunrise fits inside a single drop.",
            "Yva's new entry reads 'One paper boat. All hands home.'",
            "From the yard below, Niko calls, 'Five more minutes!'"
        };
        internal string EchoLabel => EchoNames[wishStart/2];

        // Anchor the keepsake to the original reply marker, even if it was read first.
        void BuildEcho()
        {
            if (echo || wishStart<0 || !HarborGame.Instance.Progress.WishComplete(wishStart/2)) return;
            int pair=wishStart/2;
            var marker=SceneArt("Wish light "+(wishStart+1));
            if (!marker || pair==0 && !boat) return;
            echoAnchor=pair==0 ? boatBase+Vector2.up*.96f : (Vector2)marker.transform.position;
            echo=HarborArt.Place(transform,"Wish echo "+pair,EchoArt.Get(pair),echoAnchor,pair==0?.78f:1,3);
            int accent=pair switch {1=>10,3 or 6=>11,7 or 8 or 9=>12,_=>-1};
            if(accent>=0)
                echoDetail=HarborArt.Place(transform,"Wish accent",EchoArt.Get(accent),echoAnchor,.88f,4);
        }

        void TickEcho(ref float best,ref int nearest)
        {
            if (!echo) return;
            int pair=wishStart/2;
            float t=Time.time, wave=Mathf.Sin(t*2.4f), touch=Mathf.Clamp01(echoTouch-t);
            Vector2 at=echoAnchor;
            float tilt=0;
            switch(pair)
            {
                case 0:
                    at=(Vector2)boat.transform.position+Vector2.up*(.96f+.018f*wave);
                    tilt=4*wave; echo.flipX=player.position.x<at.x; break;
                case 2: at+=new Vector2(.19f*Mathf.Sin(t),.052f*wave); tilt=5*wave; break;
                case 3: case 4: case 5: tilt=wave*4; break;
                case 6: case 9: tilt=wave*4+touch*29*Mathf.Sin(t*17); break;
                case 8: at.y+=.04f*wave; break;
            }
            echo.transform.position=at;
            echo.transform.rotation=Quaternion.Euler(0,0,tilt);
            float d=Vector2.Distance(player.position,echoAnchor);
            echo.sortingOrder=d<.76f ? -1 : 3;
            if(echoDetail)
            {
                float k=Mathf.Repeat(t*.67f,1);
                Vector2 offset=pair==1 ? new Vector2(.55f*Mathf.Cos(t*3),.32f+.19f*Mathf.Sin(t*6)) :
                    pair==3 || pair==6 ? new Vector2(.22f*wave,.4f+.54f*k) : new Vector2(.16f,.13f);
                echoDetail.transform.position=at+offset;
                echoDetail.color=InlandCombat.A(Color.white,pair==1 ? 1 : Mathf.Sin(k*Mathf.PI));
                echoDetail.sortingOrder=echo.sortingOrder+1;
            }
            if(pair>0 && nearest<0 && d<1.25f && d<best && InlandCombat.LineOfSight(player.position,echoAnchor,transform))
            { best=d; nearest=InspectEcho; }
        }

        internal void InspectWish()
        {
            if(!echo || Nearby!=InspectEcho || Time.time<echoTouch) return;
            echoTouch=Time.time+1f;
            var g=HarborGame.Instance;
            int pair=wishStart/2;
            if(pair==3 || pair==6 || pair==9) g.Interface.PlayChime();
            g.Notify(EchoLines[pair]);
        }
    }

    // Small field sprites share the same point-filtered pixel grid as the seasonal props.
    internal static class EchoArt
    {
        static readonly Color32[] Palette = {
            new Color32(52,30,52,255), new Color32(255,249,211,255), new Color32(255,203,86,255),
            new Color32(220,115,36,255), new Color32(138,66,42,255), new Color32(183,172,181,255),
            new Color32(255,113,115,255), new Color32(158,46,79,255), new Color32(119,237,212,255),
            new Color32(55,118,129,255), new Color32(111,78,135,255), new Color32(246,181,233,255)
        };
        static readonly string[][] Rows = {
            new[]{ ".......####....","......#wwww#...",".....#wwwwww#..",".....#wwww#w#..",
                   ".....#wwwrw#oo#","......#www#yo#.","..#..#wwwww##..",".#w##wwwwww#...",
                   ".#wwwwsswww#...",".#wwswwwsww#...","..#wsssswws#...","...#ssssss#....","....######....." },
            new[]{ "......##.....","....##yo#....","...#ywwyo#...","..#oyyyyoo#..",
                   "..#bboooob#..",".#yyywwwyyo#.",".#booyyyooob#",".#yyyo##byyo#",
                   ".#ooyb##byoo#",".#bbo####obb#","..##########." },
            new[]{ "...##...##.....","..#sr#.#rs#....","..#ss###ss#....","...#sssss#..##.",
                   ".#.#s#w#s#.#rs#","##o##www###ss#.","#ywwoyyyowwyo#.",".#bbbbbbbbbb#..",
                   ".#yoyoyoyoyo#..","..#oyoyoyoo#...","...#bbbbbb#....","..t.######.tt.." },
            new[]{ "..p.........p..",".pap...w...pap.","..p...wyw...p..","...g...y...g...",
                   ".tg.g..g..g.gt.","..gt.g.g.g.tg..","....ggggggg....",".....#rrr#.....",".....#drd#.....","......###......" },
            new[]{ ".###......###..","#rrr#....#rrr#.","#rwrr#..#rwrr#.","#rrddryyrddrr#.",
                   ".#dddryyrddd#..","..###rddr###...","....#rr#dr#....","...#rd#.#dr#...","...#d#...#d#...","....#.....#...." },
            new[]{ "....##...##....","...#gt###tg#...","..#gttg#tttg#..",".#gt#ttyt#ttg#.",
                   ".#gt#ttyt#ttg#.",".#gg#ttyt#ggg#.","..###ttyttr##..","...#tttytrrd#..",
                   "...#tttytrrd#..","...#ggg#gggg#..","....###.####..." },
            new[]{ "....##.....##..","....#y#####y#..","....#booyyob#..",".....#y#.#o#...",
                   "..####y#.#o#...","..#ww#y#.#o#...","..#wt#y#.#o#...","..#tt#y#.#o#...",
                   "...###y###o#...","....#oyyyyob#..",".....#######..." },
            new[]{ "s.....s.....s..",".s..sswss..s...","..ss..w..ss....","..s.sw.ww.s....",
                   ".s.s..w..s.s...","wwwwwwtwwwwww..",".s.s.wtw.s.s...","..s.wtttw.s....","..ss.wgw.ss....",".s...sgs...s...","s.....s.....s.." },
            new[]{ ".......#.......","......#w#......",".....#wws#.....","....#wwwss#....",
                   "##..#sssww#..##",".#wwwwwwwwwss#.","..#wwwsswwss#..","...#sssssss#...","....#######....","..ttttgggtttt.." },
            new[]{ "......###......",".....#oyo#.....","....##bbb##....","...#ywwyyyo#...",
                   "...#ywybyyo#...","...#ywybyyo#...","..#ywybyyyoo#..",".#oyyyyyyyobo#.",
                   ".#bbbbbbbbbbb#.","..###########..","......#o#......",".......#......." },
            new[]{ ".ww.ww.","..sws..",".##y##.","#y#y#y#",".#####." },
            new[]{ "..#####","..#ttt#","..#..t#","..#...#","tt#..t#","tt#.tt#",".....t." },
            new[]{ "..w..","..w..","wwwww","..w..","..w.." }
        };
        static readonly Sprite[] Cache=new Sprite[Rows.Length];
        internal static Sprite Get(int id)
        {
            if(!Cache[id]) Cache[id]=SeasonArt.Paint("Echo "+id,Rows[id],"#wyobsrdtgap",Palette,.5f,16);
            return Cache[id];
        }
    }
}
