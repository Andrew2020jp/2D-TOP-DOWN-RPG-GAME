using System;
using UnityEngine;
using Kind=Cinderport.Frontier.Kind;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        RectTransform fishingNeedle;
        float castTime, castTarget, castMissUntil;
        TMPro.TMP_Text castHint, castButton, castKeys;
        UnityEngine.UI.Image castBand;

        static string ArchHint(HarborProgress p)=>p.chartPieces switch {
            0=>"Fish a pool and mine a seam to recover two scraps of a chart.",
            1=>"The wet scrap shows a pick. Mine any seam for its other half.",
            2=>"The stone scrap shows a hook. Try fishing in a pool.",
            _=>"The chart points to the moss arch in the northwest of Reedwater Coast."
        };
        internal static string WildHint(HarborProgress p,int quest)
        {
            bool coast=quest==0;
            int step=p.WildStep(quest);
            string owner=coast?"Nell":"Orrin";
            if(step==0) return "Speak to "+owner+" in Hushwick.";
            if(step==6) return coast?"Braided line earned. Catch an extra fish.":"Tempered pick earned. Mine a Cinder Shard with every seam.";
            if(step==5) return "Bring the "+(coast?"songbook":"brass gauge")+" to "+owner+" in Hushwick.";
            if(step==4) return p.WildDefeated(quest+2)? "Open the chest at the north end." :
                "Defeat "+Frontier.Sites[quest+3][5].name+" near the north chest.";
            var station=Frontier.Sites[quest+3][Frontier.Order[quest][step-1]];
            return (coast?"Ring the ":"Turn the ")+station.name+"   /   "+(step-1)+" of 3";
        }
        internal void FrontierLog(Action close)
        {
            Begin(Page.People,close);
            var p=game.Progress;
            var f=Frame(root,0,0,944,590);
            Label(f,"Reedwater trails",0,230,820,48,32,Gold);
            Label(f,"Board the ferry at South Pier and choose Reedwater Coast.",0,173,852,41,21,Cream);
            Label(f,ArchHint(p),0,118,845,64,20,Mint);
            for(int q=0;q<2;q++)
            {
                var row=Panel(f,0,26-104*q,836,94,Ink).transform;
                Label(row,Frontier.Names[q+3]+"    /    "+Frontier.Names[q],0,20,778,40,22,Gold,TextAnchor.MiddleLeft,true);
                Label(row,WildHint(p,q),0,-20,778,36,19,Cream,TextAnchor.MiddleLeft);
            }
            Label(f,"Silverfin in creel    "+p.silverFish+" / 99     ·     Trade with Finch in Hushwick",0,-166,834,40,19,Mint);
            ActionButton(f,"Back",0,-232,220,close);
            Select(0);
        }

        static string TrailHint(HarborProgress p,int zone)
        {
            if(zone>=3) return p.WildStep(zone-3)==5 ? "Take the south exit. "+WildHint(p,zone-3) : WildHint(p,zone-3);
            if(zone==2)
            {
                for(int q=0;q<2;q++) if(p.WildStep(q)==5) return WildHint(p,q);
                if(p.shoalQuest==0 || p.ridgeQuest==0) return "Meet the villagers by their cottages. Finch trades for Silverfin.";
                return "The south path leads back to Reedwater Coast.";
            }
            if(p.chartPieces!=3) return ArchHint(p);
            int step=p.WildStep(zone);
            if(step>=1 && step<=4) return "Enter "+Frontier.Names[zone+3]+". "+WildHint(p,zone);
            if(step==6 && p.WildStep(1-zone)==6) return "Both trails complete. Trade your Silverfin with Finch in Hushwick.";
            if(zone==1) return "Take the west path to Reedwater Coast.";
            if(step==6 && p.ridgeQuest>=1 && p.ridgeQuest<=4) return "Take the east path to Copperpine Ridge.";
            return "Follow the northwest moss arch to Hushwick.";
        }

        void FrontierChart(Action close)
        {
            Begin(Page.Map,close);
            var w=game.World;
            var map=w.Wild;
            int zone=map.zone;
            var p=game.Progress;
            var f=Frame(root,0,0,1090,640);
            Label(f,Frontier.Names[zone],-194,258,620,54,31,Gold);
            Label(f,"Silverfin    "+p.silverFish+" / 99",321,258,339,48,21,Mint);
            float unit=Mathf.Min(620f/map.Width,421f/map.Height);
            var chart=Panel(f,-188,14,map.Width*unit,map.Height*unit,Color.white,w.WildMap).transform;
            var sites=Frontier.Sites[zone];
            var you=unit*w.WildOffset;
            bool nearSite=false;
            for(int i=0;i<sites.Length;i++)
            {
                var s=sites[i];
                if(s.kind==Kind.Patrol) continue;
                bool spent=s.kind==Kind.Salvage && p.FoundBell(s.id) ||
                    s.kind==Kind.Elite && p.WildDefeated(s.id) ||
                    (s.kind==Kind.Fish || s.kind==Kind.Ore) && !p.CanHarvestWild(s.id) ||
                    s.kind==Kind.Cache && p.WildStep(zone-3)>=5;
                bool target=Frontier.IsObjective(p,zone,s);
                var tint=spent?Grey:s.kind==Kind.Elite?Hex(0xff9470):s.kind==Kind.Fish?Mint:Gold;
                string n=(i+1).ToString();
                var point=(w.WildPoint(i)-HarborWorld.RoomCentre(w.RoomIndex))*.5f;
                var pos=point*unit;
                nearSite|=Vector2.Distance(pos,you)<18;
                var mark=Panel(chart,pos.x,pos.y,24,24,Ink).transform;
                if(target) Panel(mark,0,0,20,20,Gold);
                Label(mark,n,0,0,24,24,16,target?Ink:tint,TextAnchor.MiddleCenter,true);
                float y=188-i*(zone==0?25:38);
                if(target) Panel(f,320,y,334,zone==0?24:34,Gold);
                Label(f,n+"    "+s.name,330,y,320,zone==0?24:36,zone==0?18:20,target?Ink:tint,TextAnchor.MiddleLeft,true);
            }
            bool passage=w.HiddenPin(out Vector2 crack);
            if(passage)
            {
                Vector2 pos=crack*unit;
                nearSite|=Vector2.Distance(pos,you)<18;
                var pin=Panel(chart,pos.x,pos.y,15,15,Ink).transform;
                pin.localRotation=Quaternion.Euler(0,0,45);
                Panel(pin,0,0,11,11,p.Discovered(zone+3)?Grey:Mint);
            }
            float diameter=nearSite?38:18;
            Panel(chart,you.x,you.y,diameter,diameter,Color.white,BossArt.Ring);
            Label(f,passage?"Ring: you    Gold: goal    Diamond: passage":"White ring   /   You       Gold   /   Goal",316,-192,355,35,16,Cream);
            Label(f,TrailHint(p,zone),-132,-253,739,65,19,Cream,TextAnchor.MiddleLeft);
            ActionButton(f,"Back",365,-251,245,close);
            Select(0);
        }

        internal void WildTalk(Frontier.Site s)
        {
            var p=game.Progress;
            void Finish(string text){game.Save();Play();Notify(text);}
            if(s.kind==Kind.Trader)
            {
                StoryBox("Finch    /    Fishmonger","The boats can't get upriver. I'll smoke your Silverfin for the families here. You've got "+p.silverFish+" in the creel.",
                    "Sell one for 12 G","Trade two for 1 Skill Dust",trade=>{
                        int cost=trade?2:1;
                        if(p.silverFish<cost){Play();Notify("Bring more Silverfin.");return;}
                        p.silverFish-=cost;
                        if(trade) p.AddDust(1); else EconomyManager.Instance.AddGold(12);
                        Finish(trade?"+1 Skill Dust":"+12 G");
                    },Play);
                return;
            }
            if(s.kind==Kind.Rest)
            {
                StoryBox("June    /    The Bent Reed","Leave your muddy boots by the stove. I've kept a bowl of soup warm for you.",
                    "Rest here","Keep walking",leave=>{
                        if(leave){Play();return;}
                        HarborGame.RestoreStatus(false);
                        Finish("Health, mana and stamina restored.");
                    },Play);
                return;
            }
            int q=s.id,step=p.WildStep(q);
            if(step!=0 && step!=5)
            {
                StoryBox(s.name+"    /    "+Frontier.Names[q+3],WildHint(p,q),null,null,_=>Play(),Play);
                return;
            }
            string line=step==0 ? q==0 ?
                "We lost our ferry choir in the flood. Their songbook is still in the loft on the northeast coast. Play the old call to open it. Wave, gull, moon." :
                "Our well runs red. I need the gauge from the aqueduct in the northeast of Copperpine Ridge. Open the wheels from spring to mill to forge."
                : q==0 ? "My mother wrote smaller notes between the verses. They were teaching the children to sing! Take her braided line. I'll teach them the rest." :
                "See the red line? The forge has been drawing from the well. I'll close that pipe. Here, a tempered pick to split the glass inside the ore.";
            StoryBox(s.name+"    /    "+Frontier.Names[q+3],line,step==0?"I'll help":"Hand it over","Later",later=>{
                if(later || !p.AdvanceWild(q,step)){Play();return;}
                if(step==5){HarborGame.AwardExperience(95);p.AddDust(4);}
                Finish(step==0 ? Frontier.Names[q+3]+"    /    "+Frontier.Names[q] : WildHint(p,q));
            },Play);
        }

        void UpdateFishing()
        {
            float x=Mathf.PingPong((Time.unscaledTime-castTime)*.77f,1f);
            fishingNeedle.anchoredPosition=new Vector2((x-.5f)*540,0);
            bool bite=Mathf.Abs(fishingNeedle.anchoredPosition.x-castTarget)<=62;
            bool pad=HarborSettings.UsingPad;
            castBand.color=bite ? Mint : Hex(0x397564);
            castHint.color=bite ? Gold : Cream;
            castHint.text=bite ? "Reel in now!" : Time.unscaledTime<castMissUntil ?
                "It slipped! Wait for the next pass." : "Reel in when the white line crosses the green band.";
            castButton.text="Reel in   /   "+HarborSettings.UseHint;
            castKeys.text=pad ? HarborSettings.CancelPad+"   Leave" : "Enter   Reel in      Esc   Leave";
        }
        internal void WildGather(Frontier.Site spot,int strike=0)
        {
            Begin(Page.People,Play);
            bool fish=spot.kind==Kind.Fish;
            var f=Frame(root,0,0,808,408);
            Label(f,spot.name+"    /    "+(fish?"Silverfin":"Iron ore"),0,141,708,52,29,Gold);
            if(fish)
            {
                castHint=Label(f,"",0,81,715,52,21,Cream);
                var bar=Panel(f,0,9,540,38,Ink).transform;
                castTarget=spot.id%2==0?92:-94;
                castBand=Panel(bar,castTarget,0,124,34,Mint);
                for(int k=-4;k<=4;k++) Panel(bar,54*k,-13,2,8,Hex(0xe1fffa,.62f));
                fishingNeedle=Panel(bar,-270,0,7,54,Color.white).rectTransform;
                Panel(fishingNeedle,0,37,25,35,Color.white,WharfDetails.Bobber);
                castTime=Time.unscaledTime;
                castMissUntil=0;
                var reel=ActionButton(f,"",0,-91,311,()=>{
                    if(!fishingNeedle) return;
                    if(Mathf.Abs(fishingNeedle.anchoredPosition.x-castTarget)<=62)
                    {
                        PlayChime();
                        CollectWild(spot);
                    }
                    else castMissUntil=Time.unscaledTime+1.15f;
                },true);
                castButton=reel.GetComponentInChildren<TMPro.TMP_Text>();
                castKeys=Label(f,"",0,-150,732,40,17,Mint);
                UpdateFishing();
            }
            else
            {
                Label(f,"Strike the glowing fracture twice.    "+strike+" / 2",0,78,695,49,21,Cream);
                int seam=(spot.id+strike+game.Progress.Day)%3;
                for(int k=0;k<3;k++)
                {
                    int index=k;
                    float x=(k-1)*209;
                    Panel(f,x,0,116,83,k==seam?Gold:Grey,HarborRebirthArt.CrystalVeinFull).preserveAspect=true;
                    ActionButton(f,new[]{"Left","Center","Right"}[k],x,-83,188,()=>{
                        if(index!=seam){Play();Notify("The vein shifted. Try again.");return;}
                        if(strike==0) WildGather(spot,1); else CollectWild(spot);
                    });
                }
            }
            if(!fish) Label(f,HarborSettings.UsingPad?"D-pad   Select      "+HarborSettings.ConfirmPad+"   Confirm      "+HarborSettings.CancelPad+"   Leave":"Arrows   Select      Enter   Confirm      Esc   Leave",0,-150,732,40,17,Mint);
            Select(0);
        }
        void CollectWild(Frontier.Site spot)
        {
            var p=game.Progress;
            int old=p.chartPieces,have=p.silverFish;
            int amount=p.HarvestWild(spot.id);
            Play();
            if(amount==0) return;
            string msg;
            if(spot.kind==Kind.Fish) msg="+"+(p.silverFish-have)+" Silverfin";
            else
            {
                int ore=game.Bag.Add(2,amount);
                msg=ore>0?"+"+ore+" Iron Ore":"Ore pouch full";
                if(p.ridgeQuest==6 && game.Bag.AddMaterial(HarborArmory.Shard,1)>0) msg+="    +1 Cinder Shard";
            }
            game.Save();
            if(p.chartPieces!=old) StoryBox(msg+"    /    Chart scrap",ArchHint(p),null,null,_=>Play(),Play);
            else Notify(msg);
        }
    }
}
