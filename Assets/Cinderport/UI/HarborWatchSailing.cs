using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        // These marks belong only to a live crossing. Neither the event log nor
        // the world map can open the atoll directly.
        static readonly Vector2[] WatchMarks = { new Vector2(-162,-75),new Vector2(144,31) };
        static readonly Vector2 WatchIsland = new Vector2(0,183);
        const int WatchDock=3;
        int watchLights;
        readonly Image[] watchRings=new Image[2];
        RectTransform watchIslandArt, clueCard;
        TMP_Text watchTag;

        void DrawPassage()
        {
            var p=game.Progress;
            if(!p.WatchRoute) return;
            if(!watchIslandArt)
            {
                // Discoveries made while ashore must go on the *chart*, behind the boat.
                var parent=seaChart && seaLanding>=0 ? seaChart : seaBoard;
                var layer=Box(parent,"Northern passage",0,0,1280,720);
                layer.SetSiblingIndex(seaDanger.GetSiblingIndex());
                for(int i=0;i<2;i++)
                {
                    Vector2 m=WatchMarks[i];
                    watchRings[i]=Panel(layer,m.x,m.y,96,96,Gold,BossArt.Ring);
                    Panel(layer,m.x,m.y+10,29,48,Color.white,HarborArt.Prop(6)).preserveAspect=true;
                    var tab=Panel(layer,m.x,m.y-23,30,25,Ink);
                    Label(tab.transform,i==0 ? "I" : "II",0,0,30,25,16,Gold);
                }
                watchIslandArt=Box(layer,"Last Watch",WatchIsland.x,WatchIsland.y,180,116);
                Panel(watchIslandArt,0,0,168,105,Hex(0x9dbace),OceanArt.Isle);
                for(int s=-1;s<=1;s+=2)
                    Panel(watchIslandArt,s*31,21,54,58,Color.white,HarborArt.AtollProp(s<0 ? 1 : 2)).preserveAspect=true;
                Panel(watchIslandArt,0,-17,39,33,Color.white,HarborArt.AtollProp(0)).preserveAspect=true;
                var label=Panel(layer,WatchIsland.x,WatchIsland.y+77,238,30,Ink);
                watchTag=Label(label.transform,"",0,0,234,30,17,Gold,TextAnchor.MiddleCenter,true);
            }
            for(int i=0;i<2;i++)
                watchRings[i].color=i<watchLights ? Mint : i==watchLights ?
                    Color.Lerp(Gold,Color.white,.5f+.45f*Mathf.Sin(4*seaClock)) : Grey;
            watchIslandArt.gameObject.SetActive(watchLights==2);
            watchTag.text=watchLights==2 ? HarborWorld.AtollName : "Fog bank";
        }

        bool AtWatchDock => game.Progress.WatchRoute && watchLights==2 &&
            SeaDistance(seaBoat,WatchIsland)<139 && seaCharge<=0;

        void LightPassage()
        {
            if(!game.Progress.WatchRoute || watchLights>=2 ||
                Vector2.Distance(seaBoat,WatchMarks[watchLights])>49) return;
            watchLights++;
            PlayChime();
            SeaNotice(watchLights==1 ? "One light! Steer northeast through ring II." :
                "Two lights. A red sail! Head to Last Watch Atoll in the north.",3);
        }

        string SailGoal()
        {
            var p=game.Progress;
            if(!p.WatchRoute)
                return !SeaMark(0) ? "Northwest    /    Find the pilot's compass on Saltglass Cay." :
                    !SeaMark(1) ? "Southeast    /    Recover the log from the Riven Gull." :
                    "Northeast    /    Light the three lamps on Beacon Reef.";
            return watchLights<2 ? "Pass through the gold ring   "+(watchLights==0 ? "I" : "II")+"    /    Watch the red wake." :
                "Steer north to the jetty at Last Watch Atoll.";
        }

        // Keep the entire shore activity in place behind a single-shot card.
        // The return key never doubles as a landing or a boost on this frame.
        void ReadBearing(int i)
        {
            var shot=WatchClueShots[i];
            clueCard=Box(root,"Pilot's chart",0,0,1280,720);
            Panel(clueCard,0,0,4096,2160,Ink);
            Panel(clueCard,0,0,1280,720,Color.white,HarborArt.Passage(shot.art)).preserveAspect=true;
            var card=Panel(clueCard,0,-280,1184,112,Hex(0x08112b,.94f)).transform;
            Panel(card,-590,0,4,112,Gold);
            Label(card,shot.title,-166,30,768,32,17,Gold,TextAnchor.MiddleLeft,true);
            Label(card,shot.copy,-166,-14,768,64,21,Cream,TextAnchor.MiddleLeft);
            Label(card,game.Progress.WatchClues+" / 3     Pilot's chart",396,21,360,40,19,Mint);
            Label(card,"[ "+HarborSettings.UseHint+" ]    Continue",396,-20,360,39,20,Gold);
        }
    }
}
