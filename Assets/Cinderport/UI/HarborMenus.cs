using System;
using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        void OpenAtlas(Action close)
        {
            if (game.Area < 0) FieldMap(close);
            else Map(close);
        }

        void Pause()
        {
            Begin(Page.Pause,Play);
            var frame=Frame(root,0,0,837,608);
            var p=game.Progress;
            var growth=game.Growth;
            bool pad=HarborSettings.UsingPad;
            Label(frame,"Paused",-203,237,340,63,36,Gold,TextAnchor.MiddleLeft,true);
            Label(frame,HarborPlaces.Name(game.SceneName),159,233,417,56,25,Cream,TextAnchor.MiddleRight,true);
            Panel(frame,0,192,749,2,Edge);
            float x=-193,y=145;
            const int w=350, h=50;
            ActionButton(frame,"Resume",x,y,w,Play,true,h);
            ActionButton(frame,"Map     /     "+HarborSettings.MapHint,-x,y,w,()=>OpenAtlas(Pause),false,h);
            y-=61;
            ActionButton(frame,game.CanLevelHere ? "Level up   /   Lv. "+growth.Level : "Character   /   Lv. "+growth.Level,
                x,y,w,()=>LevelUp(Pause),growth.Ready && game.CanLevelHere,h);
            ActionButton(frame,pad?"Journal":"Journal     /     Tab",-x,y,w,Journal,false,h);
            y-=61;
            ActionButton(frame,pad || !HarborSettings.HasBagKey ? "Backpack" : "Backpack     /     B",x,y,w,()=>Pack(Pause),false,h);
            ActionButton(frame,pad?"Equipment":"Equipment     /     "+HarborSettings.KeyName(10),-x,y,w,()=>Equipment(Pause),false,h);
            y-=61;
            ActionButton(frame,"Settings",x,y,w,()=>Settings(0),false,h);
            ActionButton(frame,"Save game",-x,y,w,()=>{
                game.Save(); Play();
                Notify(game.InArena ? "Saved. Continue from Cinderport." :
                    game.World && game.World.Inside ? "Saved at the front door." :
                    game.LastSave!=null && game.LastSave.useSpawn ? "Saved at your last checkpoint." : "Game saved.");
            },false,h);
            y-=61;
            bool canReturn = game.Area>0 || game.Area<0 && p.journey && !p.NeedsChart && game.World;
            if(canReturn) ActionButton(frame,game.Area>0 ? "Retreat to Cinderport" : "Return to Cinderport",x,y,w,
                ()=>game.Sail(HarborWorld.Names[0]),false,h);
            else if(game.Area==0 && game.World.Inside) ActionButton(frame,"Step outside",x,y,w,
                ()=>{ game.World.Outside(); Play(); },false,h);
            else if(game.Area==0) ActionButton(frame,p.journey?"Board ferry":"Return to forest",x,y,w,
                ()=>{ if(p.journey) Sailing(Pause); else game.Sail(HarborGame.Home); },false,h);
            else ActionButton(frame,"Guest book",x,y,w,()=>Guests(Pause,0),false,h);
            ActionButton(frame,"Save and leave",-x,y,w,game.QuitToMenu,false,h);
            Panel(frame,0,-145,749,2,Edge);
            Label(frame,game.Objective,0,-187,722,46,22,Cream,TextAnchor.MiddleCenter,true);
            Label(frame,HarborSettings.RollHint+"   Roll        "+HarborSettings.GuardHint+"   Guard        "+
                HarborSettings.AttackHint+"   Attack / counter        "+HarborSettings.UseHint+"   Interact",
                0,-241,720,40,17,Mint);
            Select(0);
        }

        internal void Sailing() => Sailing(Play);
        void Sailing(Action close)
        {
            Begin(Page.Sailing,close);
            var frame=Frame(root,0,0,620,488);
            Label(frame,"South pier",0,177,526,58,34,Gold,TextAnchor.MiddleCenter,true);
            Label(frame,"Which shore shall we row to?",0,126,520,38,20,Cream);
            string[] destinations={HarborGame.Home,HarborPeople.Crossing,HarborPeople.Ruins};
            int target=game.Progress.NeedsLens?2:0;
            for(int i=0;i<destinations.Length;i++)
            {
                string scene=destinations[i];
                ActionButton(frame,HarborPlaces.Name(scene)+(i==2 && target==2?"    /    Fen's lens":""),
                    0,58-i*63,390,()=>game.Sail(scene),i==target);
            }
            ActionButton(frame,"Stay in port",0,-158,280,close);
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

        void Pack(Action close,int selected=0,string message=null)
        {
            Begin(Page.Pack,close);
            var frame=Frame(root,0,0,944,602);
            var p=game.Progress;
            var life=PlayerHealth.Instance;
            Label(frame,"Backpack",-218,239,388,55,35,Gold,TextAnchor.MiddleLeft,true);
            Label(frame,"HP  "+life.Life+" / "+life.MaxLife+"        MP  "+Mathf.FloorToInt(game.Mana)+" / "+game.Growth.MaxMana+
                "        "+EconomyManager.Instance.CurrentGold+" G",156,237,515,44,19,Cream,TextAnchor.MiddleRight,true);
            Panel(frame,0,198,838,2,Edge);
            for(int i=0;i<4;i++)
            {
                float x=(i-1.5f)*211;
                Panel(frame,x,105,194,146,Blue);
                Panel(frame,x,126,85,82,Color.white,HarborArt.Supply(i)).preserveAspect=true;
                Label(frame,(i==3?"Tonics":HarborWorld.SupplyNames[i])+"   x "+game.Bag.Count(i),x,62,177,39,21,Cream,TextAnchor.MiddleCenter,true);
            }
            string note=p.NeedsSupplies ? "Set aside for Orin     /     2 wood and 1 herb" :
                p.NeedsChart ? "Set aside for Nessa     /     2 ore" :
                "The boatyard in Cinderport buys your spare wood and ore.";
            Label(frame,message??note,0,-5,821,46,19,message==null?Gold:Mint);
            string[] recipes={"Drink tonic","Brew tonic","Boatyard trade"};
            string[] costs={"+4 HP   /   +12 MP","2 herbs","1 wood + 1 ore   /   +5 G"};
            for(int i=0;i<recipes.Length;i++)
            {
                float x=278*(i-1);
                int id=i;
                ActionButton(frame,recipes[i],x,-67,261,()=>Pack(close,id,game.UseSupplies(id)),i==0 && game.Bag.tonics>0);
                Label(frame,costs[i],x,-120,268,37,17,Grey);
            }
            Panel(frame,0,-162,838,2,Edge);
            Label(frame,"Keepsakes",-351,-223,138,50,21,Gold,TextAnchor.MiddleLeft,true);
            for(int i=0;i<4;i++)
            {
                int kind=i==0?5:i==1?4:5+i;
                bool have=i==0?p.letter:i==1?p.chart:i==2?p.stage>=2:p.lens;
                var img=Panel(frame,-225+i*91,-222,69,70,have?Color.white:Hex(0x6884a6,.36f),HarborArt.Supply(kind));
                img.preserveAspect=true;
            }
            ActionButton(frame,"Back",290,-222,238,close);
            Select(selected);
        }

        void MusicBox(int chosen=-1)
        {
            void Leave() { game.Score.FollowScene(); Settings(0,7); }
            Begin(Page.Music,Leave);
            var frame=Frame(root,0,0,790,598);
            Label(frame,"Music box",0,211,600,57,35,Gold,TextAnchor.MiddleCenter,true);
            Label(frame,"THE LAST CROSSING    /    ORIGINAL SOUNDTRACK",0,160,664,37,16,Grey,TextAnchor.MiddleCenter,true);
            Panel(frame,0,128,671,2,Edge);
            for(int i=0;i<HarborScore.Tracks.Length;i++)
            {
                int id=i;
                string title=(id+1).ToString("D2")+"     "+HarborScore.Titles[i];
                ActionButton(frame,title,(i%2==0?-1:1)*172,85-(i/2)*56,328,()=>{
                    game.Score.Preview(id); MusicBox(id);
                },i==chosen,49);
            }
            Label(frame,chosen<0 ? "Choose a track to listen." : "Playing    /    "+HarborScore.Titles[chosen],
                -89,-219,458,45,18,Mint,TextAnchor.MiddleLeft,true);
            ActionButton(frame,"Back",232,-219,195,Leave);
            Select(Math.Max(0,chosen));
        }
    }
}
