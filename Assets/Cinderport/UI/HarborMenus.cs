using System;
using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        void OpenAtlas(Action close)
        {
            if(HarborWorld.Solo && game.World.Maze==null) { Notify("Sanctum   /   Retreat at the south gate."); return; }
            if(game.World && game.World.InFrontier) FrontierChart(close);
            else if(game.World && game.World.InDepth && game.World.Maze!=null) DepthChart(close);
            else if (game.Area < 0) FieldMap(close);
            else Map(close);
        }

        int pauseSelection, journalSelection;
        void Pause()
        {
            Begin(Page.Pause,Play);
            if (HarborWorld.Solo)
            {
                var trialWorld=game.World;
                var panel=Frame(root,0,0,760,496);
                Label(panel,HarborCompanions.All[trialWorld.SoloId].name+"    /    "+HarborDepths.Names[trialWorld.SoloId],0,180,680,48,28,Gold);
                Label(panel,trialWorld.DepthTitle,0,122,670,44,19,Cream);
                Label(panel,"Seals are saved. Leaving returns you to the harbor.",0,64,680,40,17,Mint);
                ActionButton(panel,"Resume",-154,-6,286,Play,true);
                if(trialWorld.Maze!=null) ActionButton(panel,"Map",154,-6,286,()=>DepthChart(Pause));
                ActionButton(panel,"Settings",-154,-74,286,()=>Settings(0));
                ActionButton(panel,"Return to harbor",154,-74,286,()=>{ trialWorld.Outside(); Play(); });
                ActionButton(panel,"Save and leave",0,-155,290,game.QuitToMenu);
                Select(0);
                return;
            }
            var frame=Frame(root,0,0,837,608);
            var p=game.Progress;
            var growth=game.Growth;
            bool pad=HarborSettings.UsingPad;
            Label(frame,"Paused    "+(p.playedSeconds/3600)+"h "+(p.playedSeconds/60%60)+"m",-249,237,264,63,26,Gold,TextAnchor.MiddleLeft,true);
            Label(frame,HarborPlaces.Name(game.SceneName),244,237,265,56,24,Cream,TextAnchor.MiddleRight,true);
            Panel(frame,0,192,749,2,Edge);
            float x=-193,y=145;
            const int w=350, h=50;
            ActionButton(frame,"Resume",x,y,w,Play,true,h);
            ActionButton(frame,"Map     /     "+HarborSettings.MapHint,-x,y,w,()=>OpenAtlas(Pause),false,h);
            y-=61;
            ActionButton(frame,game.CanLevelHere && !game.AtLevelCap ? "Level up   /   Lv. "+growth.Level : "Character   /   Lv. "+growth.Level,
                x,y,w,()=>LevelUp(Pause),game.LevelReady && game.CanLevelHere,h);
            ActionButton(frame,pad?"Journal":"Journal   Tab",-x-90,y,170,Journal,false,h);
            ActionButton(frame,"Stories",-x+90,y,170,()=>OpenTales(Math.Max(0,p.trackedTale-1)/3,Pause),false,h);
            y-=61;
            ActionButton(frame,pad || !HarborSettings.HasBagKey ? "Backpack" : "Backpack     /     B",x,y,w,()=>Pack(Pause),false,h);
            ActionButton(frame,pad?"Armory":"Armory     /     "+HarborSettings.KeyName(10),-x,y,w,()=>Equipment(Pause),false,h);
            y-=61;
            ActionButton(frame,pad || !HarborSettings.HasSkillKey ? "Skills" : "Skills   /   K",x-90,y,170,()=>SkillBook(Pause),false,h);
            ActionButton(frame,"Settings",x+90,y,170,()=>Settings(0),false,h);
            ActionButton(frame,"Camp",-x-90,y,170,()=>Camp(Pause),false,h);
            ActionButton(frame,"Save game",-x+90,y,170,()=>{
                game.Save(); Play();
                Notify(game.InArena ? "Saved. Continue from Cinderport." :
                    game.World && game.World.Inside ? "Saved at the front door." :
                    game.LastSave!=null && game.LastSave.useSpawn ? "Saved at your last checkpoint." : "Game saved.");
            },false,h);
            y-=61;
            bool canReturn = game.Area>0 || game.Area<0 && p.journey && !p.NeedsChart && game.World;
            if(canReturn) ActionButton(frame,game.Area>0 ? "Retreat to Cinderport" : "Return to Cinderport",x,y,w,
                ()=>game.Sail(HarborWorld.Names[0]),false,h);
            else if(game.Area==0 && game.World.Inside) ActionButton(frame,game.World.InFrontier?"Return to port":"Step outside",x,y,w,
                ()=>{ game.World.Outside(); Play(); },false,h);
            else if(game.Area==0) ActionButton(frame,"Board ferry",x,y,w,
                ()=>Sailing(Pause),false,h);
            else ActionButton(frame,"Guest book",x,y,w,()=>Guests(Pause,0),false,h);
            ActionButton(frame,"Save and leave",-x,y,w,game.QuitToMenu,false,h);
            Panel(frame,0,-145,749,2,Edge);
            Label(frame,game.Objective,0,-187,722,46,22,Cream,TextAnchor.MiddleCenter,true);
            Label(frame,HarborSettings.RollHint+"   Roll        "+HarborSettings.GuardHint+"   Guard        "+
                HarborSettings.AttackHint+"   Attack / counter        "+HarborSettings.UseHint+"   Interact",
                0,-241,720,40,17,Mint);
            if(game.World && !game.InArena)
            {
                bool active=p.basicsStep!=0;
                ActionButton(frame,active?"Skip tutorial":"Replay tutorial",0,237,192,()=>{
                    p.basicsStep=active ? 0 : 1;
                    game.Save();
                    Play();
                },false,42);
            }
            Select(Mathf.Min(pauseSelection,buttons.Count-1));
        }

        internal void RelicTravel(string reward)
        {
            var p=game.Progress;
            string landing=HarborPlaces.NextLanding(p);
            string keep=HarborPlaces.NextKeep(p);
            string route=keep switch
            {
                HarborPlaces.SlimeKingsHall => "Bell Ruins → Slime King's Hall",
                HarborPlaces.GhostCourt => "Bell Ruins → Chapel Yard → Ghost Court",
                HarborPlaces.CrystalKeep => "Eastwatch → Ivy or Thorn Maze → Lantern Bridge → Crystal Keep",
                HarborPlaces.BriarKeep => "Eastwatch → Sunken Grove → Briar Hollow → Briar Keep",
                _ => "Old Crossing → Spider Den"
            };
            void Stay() { Play(); Notify(reward); }
            Begin(Page.Sailing,Stay);
            var frame=Frame(root,0,0,838,392);
            Label(frame,"Relics    "+p.InlandCount+" / "+HarborProgress.InlandBossCount,0,139,752,48,30,Gold);
            Label(frame,reward,0,86,752,56,20,Cream);
            Label(frame,p.AllInlandCleared?"Report to Captain Mara in Bell Square.":route,0,18,752,52,22,Mint);
            Label(frame,p.AllInlandCleared?"Cinderport → Bell Square":"Travel takes you to the first stop on this route.",
                0,-37,752,35,17,Grey);
            ActionButton(frame,"Stay here",-217,-122,270,Stay);
            ActionButton(frame,"Travel to "+landing,139,-122,422,()=>game.Sail(landing),true);
            Select(1);
        }

        internal void BriarShelterMenu(bool opened,Action enterTunnel)
        {
            Begin(Page.People,Play);
            var frame=Frame(root,0,0,600,318);
            Label(frame,"Briar Shelter",0,99,524,54,33,Gold);
            Label(frame,"HP, MP and stamina restored.",0,48,524,34,21,Cream);
            Label(frame,opened ? "The root tunnel is now open in both directions." :
                "The root tunnel leads back to the maze entrance.",0,4,524,44,18,Mint);
            ActionButton(frame,"Continue",-142,-92,206,Play,true);
            ActionButton(frame,"Take root tunnel",115,-92,267,()=>{ Play(); enterTunnel(); });
            Select(0);
        }

        internal void Sailing() => Sailing(Play);
        void Sailing(Action close)
        {
            Begin(Page.Sailing,close);
            var p=game.Progress;
            var frame=Frame(root,0,0,620,520);
            Label(frame,"South pier",0,200,526,58,34,Gold,TextAnchor.MiddleCenter,true);
            Label(frame,"Which shore shall we row to?",0,150,520,38,20,Cream);
            string[] destinations={HarborGame.Home,HarborPeople.Crossing,HarborPeople.Ruins,HarborPlaces.OldCrossing};
            bool inland=p.stage>=HarborProgress.Complete;
            bool hunting=p.stage==HarborProgress.Inland && !p.AllInlandCleared;
            int target=p.NeedsLens?2:hunting?Array.IndexOf(destinations,HarborPlaces.NextLanding(p)):0;
            for(int i=0;i<destinations.Length;i++)
            {
                string scene=destinations[i];
                string label=HarborPlaces.Name(scene);
                if(i==2 && p.NeedsLens) label+="    /    Fen's lens";
                if(hunting && i==target) label+="    /    "+HarborPlaces.NextKeep(p);
                else if(i==3 && inland) label+="    /    Spider Den";
                ActionButton(frame,label,0,92-i*58,420,()=>game.Sail(scene),i==target);
            }
            ActionButton(frame,"Harbor events",-127,-168,239,()=>EventLog(()=>Sailing(close)));
            ActionButton(frame,"Stay in port",127,-168,239,close);
            Select(target);
        }

        internal void Passage(int shore)
        {
            Begin(Page.Sailing,Play);
            var frame=Frame(root,0,0,614,435);
            Label(frame,HarborWorld.Names[shore+1],0,150,485,52,33,Gold,TextAnchor.MiddleCenter,true);
            Label(frame,"Both seals are lit. Take the short path to the guardian or explore the road again.",
                0,78,510,73,20,Cream);
            ActionButton(frame,"Enter "+HarborWorld.Names[shore+1],0,1,408,()=>game.Travel(HarborWorld.Names[shore+1]),true);
            ActionButton(frame,"Visit "+HarborWorld.Names[shore+3],0,-61,408,()=>game.Travel(HarborWorld.Names[shore+3]));
            ActionButton(frame,"Stay in port",0,-136,260,Play);
            Select(0);
        }

        // Button order inside the backpack: five "Use" buttons, then the recipes, then Back.
        const int PackBrew=5;
        static readonly int[] Consumables={HarborMarket.Tonic,HarborMarket.Elixir,HarborMarket.Whetstone,
            HarborMarket.Ward,HarborMarket.Draught};

        string BuffLeft(int kind)
        {
            float left=kind==HarborMarket.Whetstone ? game.AttackBuffLeft :
                kind==HarborMarket.Ward ? game.GuardBuffLeft :
                kind==HarborMarket.Draught ? game.SpeedBuffLeft : 0;
            return left>0 ? "   /   "+Mathf.CeilToInt(left)+"s" : "";
        }

        void Pack(Action close,int selected=0,string message=null)
        {
            Begin(Page.Pack,close);
            var frame=Frame(root,0,0,1040,630);
            var p=game.Progress;
            var bag=game.Bag;
            Label(frame,"Backpack",-340,268,300,54,35,Gold,TextAnchor.MiddleLeft,true);
            Label(frame,VitalsLine()+"      "+GoldNow+" G",170,268,640,40,18,Cream,TextAnchor.MiddleRight,true);
            Panel(frame,0,232,960,2,Edge);

            // Consumables: icon, name, effect, count and a Use button each.
            for(int i=0;i<Consumables.Length;i++)
            {
                var info=HarborMarket.Items[Consumables[i]];
                int kind=info.kind;
                float x=(i-2)*192;
                int have=bag.Count(kind);
                Panel(frame,x,140,180,168,Blue);
                Panel(frame,x,196,50,50,have>0?Color.white:Hex(0x6884a6,.5f),HarborArt.Supply(info.icon)).preserveAspect=true;
                Label(frame,info.name,x,158,170,26,17,Gold,TextAnchor.MiddleCenter,true);
                Label(frame,info.effect,x,124,166,40,14,Cream);
                Label(frame,"x "+have+BuffLeft(kind),x,84,170,26,17,have>0?Mint:Grey,TextAnchor.MiddleCenter,true);
                ActionButton(frame,"Use",x,28,170,()=>Pack(close,Array.IndexOf(Consumables,kind),game.UseConsumable(kind)),
                    false,42);
            }

            string note=p.NeedsSupplies ? "Set aside for Orin     /     2 wood and 1 herb" :
                p.NeedsChart ? "Set aside for Nessa     /     2 ore" :
                "Shops in Cinderport sell tonics, elixirs and battle supplies.";
            Label(frame,message??note,0,-16,940,32,19,message==null?Gold:Mint,TextAnchor.MiddleCenter,true);
            Panel(frame,0,-40,960,2,Edge);

            // Raw materials and the two field recipes.
            Label(frame,"Raw materials",-410,-62,160,26,16,Grey,TextAnchor.MiddleLeft,true);
            for(int i=0;i<3;i++)
            {
                float x=-408+i*158;
                Panel(frame,x,-108,150,60,Blue);
                Panel(frame,x-45,-108,46,46,Color.white,HarborArt.Supply(i)).preserveAspect=true;
                Label(frame,HarborWorld.SupplyNames[i]+"  x "+bag.Count(i),x+26,-108,92,40,18,Cream,TextAnchor.MiddleLeft,true);
            }
            ActionButton(frame,"Brew tonic   /   2 herbs",250,-72,440,()=>Pack(close,PackBrew,game.UseSupplies(1)),
                game.Spare(1)>=2,42);
            ActionButton(frame,"Boatyard trade   /   1 wood + 1 ore = +5 G",250,-122,440,
                ()=>Pack(close,PackBrew+1,game.UseSupplies(2)),false,42);
            Panel(frame,0,-155,960,2,Edge);
            for(int i=0;i<HarborArmory.Materials.Length;i++)
                Label(frame,HarborArmory.Materials[i]+"  x"+bag.forgeStock[i],(i-2.5f)*158,-178,155,26,16,Mint,TextAnchor.MiddleCenter,true);

            Label(frame,"Keepsakes",-430,-228,130,50,20,Gold,TextAnchor.MiddleLeft,true);
            for(int i=0;i<4;i++)
            {
                int kind=i==0?5:i==1?4:5+i;
                bool have=i==0?p.letter:i==1?p.chart:i==2?p.stage>=2:p.lens;
                var img=Panel(frame,-310+i*76,-228,62,62,have?Color.white:Hex(0x6884a6,.36f),HarborArt.Supply(kind));
                img.preserveAspect=true;
            }
            Label(frame,HarborSettings.UsingPad ? "D-pad Up   Drink\nD-pad Down   Use buff" : !HarborSettings.HasDrinkKey || !HarborSettings.HasBuffKey || !HarborSettings.HasCycleKey ?
                "Use any supply from this page." : "H   Drink     /     G   Use buff\nT   Cycle buffs",110,-228,300,50,16,Grey);
            ActionButton(frame,"Back",385,-228,210,close,true,48);
            Select(selected);
        }
    }
}
