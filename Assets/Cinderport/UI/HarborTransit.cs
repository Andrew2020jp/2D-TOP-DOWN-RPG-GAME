using System;
using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        void WaylightMenu(HarborWorld.Waylight light, int selected=-1)
        {
            if (!game.World || game.World.LightFor(light.action)!=light) { Play(); return; }
            if (light.portal && game.Progress.NeedsChart)
            {
                Begin(Page.Waylight,Play);
                var gate=Frame(root,0,0,588,288);
                Label(gate,"Repair the compass to rest and level up.",0,86,520,48,20,Cream,TextAnchor.MiddleCenter);
                ActionButton(gate,"Travel to "+light.portal.Destination,0,12,476,()=>{
                    if (!game.Cross(light.portal.Destination,light.portal.Entrance,light.portal)) Play();
                },true);
                ActionButton(gate,"Leave",0,-70,224,Play,false,45);
                Select(0);
                return;
            }
            bool restored = HarborGame.RestoreStatus(false);
            Begin(Page.Waylight,Play);
            int action=light.action;
            var build=game.Growth;
            bool capped=game.AtLevelCap, ready=game.LevelReady;
            var frame=Frame(root,0,0,608,548);
            Panel(frame,-209,165,115,115,Hex(0x357970,.35f),BossArt.SoftDisc);
            Panel(frame,-209,166,78,110,Color.white,HarborWorld.Lantern).preserveAspect=true;
            Label(frame,"W A Y L I G H T",46,210,375,28,16,Mint,TextAnchor.MiddleLeft,true);
            Label(frame,light.title,46,164,375,54,32,Gold,TextAnchor.MiddleLeft,true);
            string next=build.Maxed ? "All attributes mastered" :
                capped ? "Chapter "+game.Progress.Chapter+" level cap reached" :
                ready ? "Choose an attribute" :
                (build.Price-build.experience)+" XP to the next level";
            Label(frame,next,46,122,375,32,18,Cream,TextAnchor.MiddleLeft);
            Label(frame,restored ? "HP, MP & Stamina fully restored!" : "HP, MP & Stamina are full.",
                46,92,375,26,15,Mint,TextAnchor.MiddleLeft,true);
            Panel(frame,0,67,482,2,Edge);
            Label(frame,"Lv. "+build.Level,-140,34,202,35,21,Cream,TextAnchor.MiddleLeft,true);
            Label(frame,build.Maxed ? "MAX" : capped ? build.experience+" XP banked" :
                build.experience+" / "+build.Price+" XP",95,34,291,35,19,
                ready?Mint:Cream,TextAnchor.MiddleRight,true);
            Panel(frame,0,5,482,8,Edge);
            float width=482*(capped?1:Mathf.Clamp01((float)build.experience/build.Price));
            Panel(frame,(width-482)*.5f,5,width,8,ready?Gold:Mint);

            bool locked=game.Area==0 && (action==4 || action==5) && !game.Progress.CanEnter(action-4) ||
                game.Area>=3 && action==3 && game.World.RouteMask!=3;
            string destination=light.portal ? "Travel to "+HarborPlaces.Name(light.portal.Destination) :
                action==HarborWorld.Outpost ? "Open supply market" :
                action==HarborWorld.CrossingPortal ? "Travel to Old Crossing   /   Spider Den" :
                action==HarborWorld.Signpost ? "Travel to a district" :
                action==HarborWorld.Ferry ? (game.Area==0 ? "Board the ferry" :
                    game.Progress.NeedsLens && game.SceneName!=HarborPeople.Ruins ? "Sail to Bell Ruins" : "Sail to Cinderport") :
                game.Area>=3 ? action==0 ? "Return to Cinderport" : "Enter "+HarborWorld.Names[game.Area-2] :
                action==4 ? "West gate   /   Ashen Causeway" : "East gate   /   Saltwind Reach";
            if(locked) destination="Gate sealed   /   View objective";

            ActionButton(frame,destination,0,-52,476,()=>{
                if(!game.World || game.World.LightFor(action)!=light) { Play(); return; }
                if(locked){ Play(); Notify("Gate sealed.  "+game.Objective); return; }
                if(action==HarborWorld.Outpost) { OpenShop(HarborMarket.ShopOutfitter,()=>WaylightMenu(light,0)); return; }
                if(action==HarborWorld.CrossingPortal) { game.Sail(HarborPlaces.OldCrossing); return; }
                if(light.portal)
                {
                    if (!game.Cross(light.portal.Destination,light.portal.Entrance,light.portal)) Play();
                    return;
                }
                if(action==HarborWorld.Signpost) { PostsMenu(()=>WaylightMenu(light,0)); return; }
                // The same journey and seal checks apply to every travel path.
                game.Interact(action,light);
            },!ready && !locked);
            ActionButton(frame,capped ? "Attributes" : ready ? "Level up    /    Ready" : "Level up",
                0,-116,476,()=>LevelUp(()=>WaylightMenu(light,1)),ready);
            ActionButton(frame,"Leave",0,-198,224,Play,false,45);
            Select(selected >= 0 ? selected : ready || (locked && !capped) ? 1 : 0);
        }

        internal void Discovered(int district)
        {
            if (page!=Page.Play || !game.World || game.World.Inside || game.Area!=0) return;
            var p=game.Progress;
            Notify(PortPlan.Titles[district]+"   /   "+p.VisitedCount+" of "+HarborProgress.DistrictCount+
                (p.VisitedCount==HarborProgress.DistrictCount ? "   /   Find Doran in Bell Square" : "   /   Waylight unlocked"));
        }

        internal void PostsMenu(Action close)
        {
            if (!game.World || game.Area!=0 || game.World.Inside) { close(); return; }
            Begin(Page.Sailing,close);
            var p=game.Progress;
            int here=PortPlan.DistrictIndex(game.World.TownPosition);
            var frame=Frame(root,0,0,873,608);
            Panel(frame,-352,232,86,81,Color.white,HarborArt.Market(9)).preserveAspect=true;
            Label(frame,"Harbor waylights",-102,245,398,58,32,Gold,TextAnchor.MiddleLeft,true);
            Label(frame,"Walk to a district once to unlock free return trips.",-42,204,516,37,18,Cream,TextAnchor.MiddleLeft);
            Label(frame,p.VisitedCount+" / "+HarborProgress.DistrictCount+" visited",277,241,211,44,21,Mint,TextAnchor.MiddleRight,true);
            Panel(frame,0,167,769,2,Edge);
            for (int i=0;i<PortPlan.Titles.Length;i++)
            {
                int id=i;
                float x=i%2==0 ? -196:196, y=126-56*(i/2);
                string title=PortPlan.Titles[i];
                if (i==here || !p.Visited(i))
                {
                    Panel(frame,x,y,375,45,Blue);
                    Label(frame,title+(i==here ? "     /     Here" : "     /     Unvisited"),x,y,358,42,18,i==here ? Mint:Grey);
                    continue;
                }
                ActionButton(frame,title,x,y,375,()=>{
                    game.World.Ride(id);
                    Play();
                    Notify("Welcome to "+title+"   /   HP, MP & Stamina restored");
                },false,45);
            }
            ActionButton(frame,"View map",196,-154,375,()=>OpenAtlas(()=>PostsMenu(close)),false,45);
            Panel(frame,0,-195,769,2,Edge);
            Label(frame,p.passportReward ? "Doran stamped your completed travel book." :
                "Show Doran all eleven stamps in Bell Square.",-105,-238,551,45,18,Cream,TextAnchor.MiddleLeft);
            ActionButton(frame,"Back",277,-238,210,close,true);
            Select(0);
        }
    }
}
