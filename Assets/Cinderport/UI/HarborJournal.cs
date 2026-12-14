using System;
using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        static string Chapter(HarborProgress p)
        {
            if (p.NeedsSupplies) return "1.1   The old ferry";
            if (p.NeedsLetter) return "1.1   A letter that rings";
            if (p.NeedsChart) return "1.1   A needle for Nessa";
            if (p.NeedsPip) return "1.2   Lantern Night";
            if (p.stage==0) return "1.2   One flash offshore";
            if (p.stage==1) return "1.2   A living coal";
            if (p.NeedsLens) return "1.3   The clockmaker's glass";
            if (p.stage==2) return "1.3   Through salt water";
            if (p.stage==3) return "1.4   A light for the Gull";
            if (p.stage==HarborProgress.Inland) return p.AllInlandCleared ? "1.5   Five relics, one desk" : "1.5   The five inland relics";
            if (p.stage>=HarborProgress.Legend) return "1.6   The old roads restored";
            return p.journey ? "1.4   All home" : "1.4   The beacon relit";
        }

        static string Diary(HarborProgress p)
        {
            if (p.NeedsSupplies) return "Orin asked me for two lengths of fallen wood to patch his ferry. The white flowers by the path are river mint. He says a single sprig makes the cold mornings easier.";
            if (p.NeedsLetter) return "The duck watched us the whole time. On the far side of the pond I heard a bell. Orin laughed and said the mail must be here.";
            if (p.NeedsChart) return "Pip sent me a bell and a place at his table for Lantern Night. Nessa needs two pieces of ore to fix the ferry compass. The east road curves around the hedges.";
            if (p.NeedsPip) return "We found our way through the fog. There's warm bread at the market and a whole fleet of paper boats. I promised Pip I'd meet him by the lighthouse at dusk.";
            if (p.stage==0) return p.journey ?
                "Once means help. Twice means home. We waited in the rain and counted, but the second flash never came. Captain Mara is organizing a rescue up on the square." :
                "The lamps on the quay are lit, but there's no beam from the tower. Captain Mara has a job for anyone willing to make the crossing.";
            if (p.stage==1) return "There's a coal in the Warden's chest that burns even in the rain. Beyond the west gate, the spirits guard two seals. Light the north one first, then the south.";
            if (p.NeedsLens) return "Pip kept the coal alive in the palm of a borrowed glove. Our lens cracked in the storm. Take the ferry to Bell Ruins, through the west arch, then up to Fen's house.";
            if (p.stage==2) return p.journey ?
                "Fen wrapped the glass in an old tide table. Only the Oracle's water can wash away the salt inside it. The east gate leads to the seals of Saltwind Reach." :
                "The western smoke is lifting. The Tide Oracle still drives waves against the pier. Take the east gate and follow the seals across Saltwind Reach.";
            if (p.stage==3) return "The water in the glass is perfectly still. Captain Mara is waiting at the harbor office. I can hear a little bell in my pocket.";
            if (p.stage==HarborProgress.Inland)
            {
                string found = "So far I have recovered "+p.InlandCount+" of 5.";
                if (p.AllInlandCleared) return "The crown, the seal, the prism heart, the chalice and the astrolabe are all in my pack. Captain Mara is waiting at the harbor office to see them.";
                return "Mara's charter names five keeps along the old inland roads. Each keeper hoards a relic that once kept the roads safe. "+found;
            }
            if (p.stage>=HarborProgress.Legend) return "Five relics rest in the harbor office. The waystones glow, carts roll inland, and Pip rings the bell twice for every traveler who comes home.";
            if (!p.journey) return "The beacon burns again and both shores are calm. Captain Mara has been studying an old inland map, and she has asked for me by name.";
            if (p.wish>0) return "I wrote, '"+HarborPeople.Wishes[p.wish]+"' "+HarborPeople.WishAnswer(p.wish);
            return "Two lights on the water, two on the tower. This morning the Gull is tied up at the quay. Captain Mara says she has one more charter for me.";
        }

        void Journal() => Book(page==Page.Pause?(Action)Pause:Play);
        void Book(Action close)
        {
            Begin(Page.Journal,close);
            var p=game.Progress;
            var frame=Frame(root,0,0,1030,600);
            Label(frame,"Travel journal   /   Chapter 1",-216,238,484,60,33,Gold,TextAnchor.MiddleLeft,true);
            Label(frame,HarborPlaces.Name(game.SceneName),238,238,433,53,21,Cream,TextAnchor.MiddleRight,true);
            Panel(frame,0,194,924,2,Edge);
            Panel(frame,54,15,2,320,Edge);
            Label(frame,Chapter(p),-211,146,488,54,28,Mint,TextAnchor.MiddleLeft,true);
            Label(frame,Diary(p),-211,33,488,151,21,Cream,TextAnchor.MiddleLeft);
            var goal=Panel(frame,-210,-100,488,68,Blue);
            Panel(goal.transform,-242,0,4,68,Gold);
            Label(goal.transform,game.Objective,4,0,451,62,19,Gold,TextAnchor.MiddleLeft,true);
            Label(frame,"The sailing song",282,146,369,50,25,Mint,TextAnchor.MiddleLeft,true);
            int[] singers={7,8,10,18};
            for(int i=0;i<singers.Length;i++)
            {
                int id=singers[i];
                bool met=p.Met(id);
                float y=91-i*46;
                Panel(frame,104,y,11,11,met?Gold:Edge).transform.localRotation=Quaternion.Euler(0,0,45);
                Label(frame,HarborPeople.Name(id),180,y,109,36,19,met?Gold:Cream,TextAnchor.MiddleLeft,true);
                Label(frame,HarborPeople.Location(id),349,y,211,37,17,met?Mint:Grey,TextAnchor.MiddleRight);
            }
            Label(frame,p.songReturned?"Grete knows all four verses.":p.CanReturnSong?"Find Grete in Cinderport.":
                p.Verses+" / 4 verses for Grete in Cinderport",280,-108,367,42,17,p.CanReturnSong?Gold:Grey,TextAnchor.MiddleLeft,true);
            Panel(frame,0,-165,924,2,Edge);
            Action resume=()=>Book(close);
            ActionButton(frame,"Back",-440,-226,110,close,true);
            ActionButton(frame,"Guest book   "+p.People+" / "+HarborProgress.FolkCount,-272,-226,206,()=>Guests(resume,0));
            ActionButton(frame,"Map",-111,-226,96,()=>OpenAtlas(resume));
            ActionButton(frame,"Errands",9,-226,124,()=>Errands(resume));
            ActionButton(frame,"Inland relics  "+p.InlandCount+" / "+HarborProgress.InlandBossCount,181,-226,200,
                ()=>InlandRelics(resume),p.stage==HarborProgress.Inland && p.AllInlandCleared);
            if(p.journey)
                ActionButton(frame,"Replay memories",386,-226,190,()=>Memories(resume));
            else ActionButton(frame,"Backpack",386,-226,190,()=>Pack(resume));
            Select(0);
        }

        void Errands(Action close)
        {
            Begin(Page.People,close);
            var p=game.Progress;
            var frame=Frame(root,0,0,948,600);
            Label(frame,"Around the harbor",-177,238,481,56,32,Gold,TextAnchor.MiddleLeft,true);
            Label(frame,"Districts   "+p.VisitedCount+" / "+HarborProgress.DistrictCount,274,237,285,44,20,Mint,TextAnchor.MiddleRight,true);
            Panel(frame,0,196,840,2,Edge);
            for (int i=0;i<HarborErrand.All.Length;i++)
            {
                var job=HarborErrand.All[i];
                int id=job.citizen;
                bool done=job.Done(p), ready=job.Ready(p,game.Bag);
                var row=Panel(frame,0,143-i*85,842,77,Blue).transform;
                var portrait=Panel(row,-374,0,68,69,Color.white,HarborArt.Resident(id));
                portrait.preserveAspect=true;
                HarborGaze.Portrait(portrait,id);
                Label(row,job.title,-185,15,283,39,20,Gold,TextAnchor.MiddleLeft,true);
                Label(row,HarborPeople.Name(id)+"   /   "+HarborPeople.Location(id),-165,-16,323,33,18,Cream,TextAnchor.MiddleLeft);
                Label(row,done ? "Delivered" : job.cost,65,0,177,50,18,done ? Mint:Cream);
                Label(row,done?"Complete":ready?"Ready to deliver":"Gather supplies",278,0,232,45,19,done || ready ? Mint:Grey,TextAnchor.MiddleRight,true);
            }
            Label(frame,p.passportReward ? "Doran signed your travel book in Bell Square." :
                "Visit every district, then meet Doran in Bell Square.",-124,-200,598,38,18,Mint,TextAnchor.MiddleLeft);
            Label(frame,p.wish!=0 ? "On my paper boat    /    "+HarborPeople.Wishes[p.wish] :
                "Finch folds paper boats at South Pier.",-124,-239,598,38,18,Cream,TextAnchor.MiddleLeft);
            ActionButton(frame,"Back",322,-219,196,close,true);
            Select(0);
        }

        // The five keeps of Chapter 1.5: keeper, relic, road and status.
        void InlandRelics(Action close)
        {
            Begin(Page.People,close);
            var p=game.Progress;
            var frame=Frame(root,0,0,948,600);
            Label(frame,"Chapter 1.5   /   Inland relics",-177,238,481,56,30,Gold,TextAnchor.MiddleLeft,true);
            Label(frame,"Recovered   "+p.InlandCount+" / "+HarborProgress.InlandBossCount,274,237,285,44,20,Mint,TextAnchor.MiddleRight,true);
            Panel(frame,0,200,840,2,Edge);
            bool chartered=p.stage>=HarborProgress.Inland;
            for (int i=0;i<HarborMarket.InlandBosses.Length;i++)
            {
                var boss=HarborMarket.InlandBosses[i];
                bool done=p.InlandCleared(boss.id);
                var row=Panel(frame,0,150-i*80,842,72,Blue).transform;
                Panel(row,-395,0,15,15,done?Gold:Edge).transform.localRotation=Quaternion.Euler(0,0,45);
                Label(row,boss.title,-215,14,300,32,20,done?Gold:Cream,TextAnchor.MiddleLeft,true);
                Label(row,"Relic   /   "+boss.relic,-215,-15,300,28,17,done?Mint:Grey,TextAnchor.MiddleLeft);
                Label(row,boss.route.Replace(" -> ","  >  "),130,0,340,60,16,Cream,TextAnchor.MiddleLeft);
                Label(row,done?"Recovered":chartered?"Active":"Sealed",362,0,110,40,19,
                    done?Mint:chartered?Gold:Grey,TextAnchor.MiddleRight,true);
            }
            string note=!chartered ? "Light the beacon, then take Captain Mara's inland charter." :
                p.stage>=HarborProgress.Legend ? "Every relic is home. The old roads are restored." :
                p.AllInlandCleared ? "All five relics found! Return to Captain Mara." :
                "Recover each relic, then return to Captain Mara.";
            Label(frame,note,-124,-246,598,40,18,p.AllInlandCleared?Gold:Mint,TextAnchor.MiddleLeft,true);
            ActionButton(frame,"Back",322,-246,196,close,true);
            Select(0);
        }

        void Memories(Action close)
        {
            Begin(Page.People,close);
            var p=game.Progress;
            var frame=Frame(root,0,0,656,560);
            Label(frame,"Chapter 1   /   Memories",0,222,522,66,32,Gold,TextAnchor.MiddleCenter,true);
            Action again=()=>Memories(close);
            void SceneButton(string label,int i,bool known,Shot[] sequence)
            {
                if (known) ActionButton(frame,label,0,150-i*56,412,()=>Show(sequence,again));
                else Label(frame,"Undiscovered",0,150-i*56,386,45,18,Grey);
            }
            SceneButton("1.1   A forest morning",0,true,Morning);
            SceneButton("1.1   Pip's letter",1,p.letter,Dispatch);
            SceneButton("1.2   Lantern Night",2,p.sawStorm,Opening);
            SceneButton("1.4   Homecoming",3,p.stage>=HarborProgress.Complete,Homecoming());
            SceneButton("1.5   The inland charter",4,p.stage>=HarborProgress.Inland,InlandCharter);
            SceneButton("1.6   The old roads",5,p.stage>=HarborProgress.Legend,OldRoadsRestored);
            ActionButton(frame,"Back",0,-206,222,close,true);
            Select(0);
        }

        void Guests(Action close,int spread)
        {
            Begin(Page.People,close);
            var frame=Frame(root,0,0,1084,630);
            var p=game.Progress;
            Label(frame,"Guest book",-260,254,440,59,34,Gold,TextAnchor.MiddleLeft,true);
            Label(frame,p.People+" of "+HarborProgress.FolkCount+" travelers met",252,252,456,48,21,Cream,TextAnchor.MiddleRight,true);
            for(int i=0;i<6;i++)
            {
                int id=spread*6+i;
                bool known=p.Met(id);
                var person=HarborPeople.All[id];
                var card=Panel(frame,i%2==0?-248:248,140-i/2*135,478,124,Blue);
                var portrait=Panel(card.transform,-183,0,94,105,known?Color.white:Hex(0x090e24),HarborArt.Resident(id));
                portrait.preserveAspect=true;
                if(known) HarborGaze.Portrait(portrait,id);
                Label(card.transform,known?person.name:"?",-53,38,148,32,21,known?Gold:Grey,TextAnchor.MiddleLeft,true);
                Label(card.transform,HarborPeople.Location(id),117,38,201,34,16,Mint,TextAnchor.MiddleRight);
                string quote=known ? (p.stage>=HarborProgress.Complete ? person.after:person.before) : "Look for the "+person.role.ToLowerInvariant()+".";
                Label(card.transform,quote,44,-15,345,66,16,known?Cream:Grey,TextAnchor.MiddleLeft);
            }
            const int spreads=HarborProgress.FolkCount/6;
            ActionButton(frame,"<   Previous",-384,-237,208,()=>Guests(close,(spread+spreads-1)%spreads));
            Label(frame,(spread+1)+"   /   "+spreads,-149,-237,167,52,21,Cream);
            ActionButton(frame,"Next   >",79,-237,208,()=>Guests(close,(spread+1)%spreads));
            ActionButton(frame,"Back",370,-237,223,close,true);
            Select(1);
        }
    }
}
