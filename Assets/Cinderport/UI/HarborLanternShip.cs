using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        internal bool OnGhostShip=>page==Page.LanternShip;
        void EventLog(Action close,int selected=0)
        {
            Begin(Page.People,close);
            var p=game.Progress;
            var f=Frame(root,0,0,970,634);
            Label(f,"Harbor events",0,261,810,54,34,Gold);
            string[] notes={"Shipyard   /   Sail beyond the buoys. Watch the deep.",
                p.SupperDue?"South Pier   /   A warm meal aboard an empty ship.":"South Pier   /   Sailors whisper of three inland relics.",
                "Tidewatch   /   Get the townsfolk to shelter.",
                "High Lanterns   /   A companion must take the lead.",
                p.FoundLowglass?"Copper Orchard   /   Return beneath the roots.":"Copper Orchard   /   Look for blue crystal west of the mine.",
                "Bell Square   /   Catch sparks and send a wish to sea."};
            if(p.CoastalSecrets>0) notes[0]="Shipyard   /   Coastal secrets found   "+p.CoastalSecrets+" / 4     Bosses   "+p.SeaVictories+" / 3";
            if(p.OnWatch) notes[0]=p.WatchClues<3 ? "Rescue the pilot   /   "+p.WatchClues+" of 3 clues" : "Rescue the pilot   /   Sail north to Last Watch Atoll";
            if(p.ShipClues>0) notes[1]=p.SupperSolved?"South Pier   /   The crew is home.":"South Pier   /   Clues found   "+p.ShipClues+" / 3";
            if(p.journey && p.stage<HarborProgress.Shrine) notes[2]="Tidewatch   /   The watch awaits news from West Kiln.";
            if((p.rescueFlags&1)!=0) notes[2]="Tidewatch   /   All three residents are safe.";
            if((p.rescueFlags&2)!=0) notes[3]="High Lanterns   /   "+(p.SearchVictories==0?"The traveler is safe.":"Rescues   "+p.SearchVictories+" / 3");
            if(RevelHas(GlassDawn)) notes[4]="Lowglass   /   All five lights shine again.";
            if(RevelHas(SparkWon)) notes[5]=RevelHas(RevelSeen)?"Bell Square   /   Lanterns afloat. Tokens   "+p.revelTokens:"Bell Square   /   Release your lantern at the center.";
            bool[] done={p.CoastalSecrets==4 && p.SeaVictories==3,p.SupperSolved,(p.rescueFlags&1)!=0,
                (p.rescueFlags&2)!=0,RevelHas(GlassDawn),RevelHas(RevelSeen)};
            for(int i=0;i<6;i++)
            {
                int id=i;
                bool ready=game.Area==0 && game.World && !game.World.Inside &&
                    (i!=1 || p.SupperDue) && (i!=2 || !p.journey || p.stage>=HarborProgress.Shrine) &&
                    (i!=4 || p.FoundLowglass);
                var row=ActionButton(f,"",0,188-i*69,880,()=>{
                    if(ready) EnterHarborEvent(id,()=>EventLog(close,id));
                    else { Begin(Page.People,()=>EventLog(close,id));var card=Frame(root,0,0,740,284);
                        Label(card,notes[id],0,54,660,86,22,Cream);
                        ActionButton(card,"Back",0,-70,210,()=>EventLog(close,id));Select(0); }
                },false,60).transform;
                Label(row,id==4 && !p.FoundLowglass?"The hollow stone":HarborWorld.EventNames[id],-276,0,296,44,20,Gold,TextAnchor.MiddleLeft,true);
                Label(row,notes[id],105,0,448,50,17,Cream,TextAnchor.MiddleLeft);
                Label(row,ready?(done[id]?"Revisit":"Visit"):"Clue",371,0,90,40,17,Mint);
            }
            Label(f,"Visit events outdoors in Cinderport. Explore the orchard on foot.",-96,-249,680,44,17,Grey);
            ActionButton(f,"Back",337,-249,202,close);
            Select(selected);
        }

        internal void EnterHarborEvent(int id,Action close)
        {
            game.World.OpenStage(ExplorationStage.EventStart+id,map=>{
                void Leave() { game.World.EndActivity(); close(); }
                if(id==0 && game.Progress.CastOff())
                {
                    game.Save();
                    Show(FirstSailing(game.Progress),()=>Ocean(Leave));
                }
                else StartEvent(id,Leave);
            });
        }
        void StartEvent(int id,Action close)
        {
            switch(id)
            {
                case 0: Ocean(close);break;
                case 1: BoardShip(close);break;
                case 2: case 3: Rescue(close,id==3);break;
                case 4: case 5: Revels(close,id==4);break;
            }
        }

        readonly TMP_Text[] shipTags=new TMP_Text[4];
        void MarkShipSite(int i)
        {
            shipTags[i].color=Mint;
            shipTags[i].text=deckLabels[i]+(i==3?"  /  Home":"  /  Read");
        }
        Vector2 shipFeet;
        Image shipHero;
        TMP_Text shipTip,shipNote;
        int shipTune;
        bool bellHeld;
        TravelerGait shipGait;
        Vector2[] deckSites;
        static readonly Vector2[] DefaultDeck={new Vector2(0,60),new Vector2(-370,96),new Vector2(370,96),new Vector2(0,-174)};
        static readonly string[] deckLabels={"Supper","Logbook","Lookout","Ship bell"};
        static readonly string[] evidence={
            "Four hot bowls. One has your name on it. As you lift the paper boat, the pier slips away.",
            "The log ends yesterday, in your handwriting. 'To call the lost crew home, begin at the lantern.'",
            "The lighthouse flashes once. A wave breaks twice. In the glass you see a single light again."};
        void BoardShip(Action close,bool resume=false)
        {
            Begin(Page.LanternShip,close);
            deckSites=Activity.Positions();
            if(!resume) shipFeet=Activity.arrival.localPosition;
            StartApproach(resume ? Vector2.zero : Vector2.up);
            shipTune=-1;shipGait=default;
            Fill(root,Hex(0x071931),true);
            var scene=Box(root,"The empty packet boat",0,0,1280,720);
            WaterPanel(scene,Hex(0x476c91),Activity.surface);
            ReadActivityScenery(Instantiate(Activity.scenery,scene,false));
            Sprite[] art={CampArt.Pot,HarborArt.Prop(7),HarborArt.Prop(6),HarborRebirthArt.SeaBuoy};
            for(int i=0;i<4;i++)
            {
                var v=deckSites[i];
                Panel(scene,v.x,v.y,134,134,Hex(0xffbb65,.45f),BossArt.SoftDisc);
                if(i==0) AddActivitySolid(Panel(scene,v.x,v.y,90,68,Hex(0x462638),BossArt.Square));
                var prop=Panel(scene,v.x,v.y+16,68,68,Color.white,art[i]);
                prop.preserveAspect=true;
                AddActivitySolid(prop);
                var tag=Panel(scene,v.x,v.y+78,150,33,Ink);
                shipTags[i]=Label(tag.transform,deckLabels[i],0,0,144,31,17,Gold);
                if((game.Progress.supperFlags&(1<<i))!=0) MarkShipSite(i);
            }
            shipHero=Panel(scene,shipFeet.x,shipFeet.y,78,78,Color.white,TravelerSkin.CampFrame(true,0));
            shipHero.preserveAspect=true;
            shipNote=Label(Panel(scene,0,291,1050,91,Ink).transform,"The Fourth Place    /    No footsteps. No crew. Something is boiling.",0,0,994,83,22,Cream);
            if(resume) shipNote.text=evidence[0];
            shipTip=Label(Panel(scene,0,-299,1032,69,Ink).transform,"",0,0,1004,64,18,Mint);
            PlayChime();
        }

        void TickShip(bool escape,Gamepad pad)
        {
            var p=game.Progress;
            string exit=HarborSettings.UsingPad?HarborSettings.CancelPad:"Esc";
            if(escape || pad!=null && pad.buttonEast.wasPressedThisFrame)
            {
                if(shipTune>=0){shipTune=-1;shipNote.text="The bell falls silent.";return;}
                back();return;
            }
            bool use=HarborSettings.Interact || Input.GetKeyDown(KeyCode.Return);
            if(shipTune>=0)
            {
                shipTip.text="Left   Lantern      /      Right   Wave       •       "+shipTune+" / 3       •       "+exit+"   Step away";
                // A held direction is one strike, even when menu repeat kicks in.
                float axis=HarborSettings.CampMove().x;
                var keys=Keyboard.current;
                if(keys!=null && keys.leftArrowKey.isPressed) axis=-1;
                if(keys!=null && keys.rightArrowKey.isPressed) axis=1;
                if(Mathf.Abs(axis)<.25f) bellHeld=false;
                if(bellHeld || Mathf.Abs(axis)<.5f)return;
                bellHeld=true;
                if((axis>0)!=(shipTune==1))
                {
                    shipTune=0;shipNote.text="No answer. The lookout saw one light, two waves, one light.";return;
                }
                PlayChime();
                if(++shipTune==3)
                {
                    bool first=!p.SupperSolved;
                    if(first){p.supperFlags=15;p.AddDust(4);game.Save();}
                    var leave=back;
                    Begin(Page.Dialog,leave);
                    Backdrop("SupperShip");
                    var bar=Panel(root,0,-274,1140,126,Ink);
                    Label(bar.transform,"Four wet coats hang by the door. The bowls are empty. In your pocket, a note reads: 'Thank you for keeping supper warm.'", -119,0,828,103,21,Cream);
                    advance=leave;
                    ActionButton(bar.transform,first?"Skill dust +4":"Return",426,0,213,leave,true);
                    Select(0);
                }
                return;
            }
            Vector2 move=ApproachInput();
            Vector2 next=shipFeet+move*(Mathf.Min(.06f,Time.unscaledDeltaTime)*273);
            var bounds=Activity.walkArea;
            next.y=Mathf.Clamp(next.y,bounds.yMin,bounds.yMax);
            next.x=Mathf.Clamp(next.x,bounds.xMin+Mathf.Max(0,Mathf.Abs(next.y)-105),bounds.xMax-Mathf.Max(0,Mathf.Abs(next.y)-105));
            next=WalkPastScenery(shipFeet,next);
            shipGait.Advance(move.x,move.y,Vector2.Distance(shipFeet,next)/54,Time.unscaledTime);
            shipFeet=next;shipHero.rectTransform.anchoredPosition=next;
            int step=shipGait.Walking?shipGait.Step:0;
            shipHero.sprite=TravelerSkin.CampFrame(shipGait.Vertical,shipGait.Vertical?(shipGait.Up?4:0)+(step%2==1?1+step/2:0):shipGait.Walking?4+step:0);
            shipHero.rectTransform.localScale=new Vector3(shipGait.Left?-1:1,1,1);
            int near=-1;
            for(int i=0;i<4;i++) if(Vector2.Distance(next,deckSites[i])<(i==0?143:106)) near=i;
            string action=near<0?(p.ShipClues==3?"Ring the bell":"Clues   "+p.ShipClues+" / 3"):
                "[ "+HarborSettings.UseHint+" ]   "+deckLabels[near];
            shipTip.text=HarborSettings.MoveHint+"   Move       "+action+"       "+exit+"   Leave";
            if(!use || near<0)return;
            if(near==3)
            {
                if((p.supperFlags&7)!=7){shipNote.text="Still to inspect   /   "+string.Join("   /   ",System.Array.FindAll(
                    new[]{0,1,2},i=>(p.supperFlags&(1<<i))==0).Select(i=>deckLabels[i]));return;}
                bellHeld=Mathf.Abs(move.x)>.25f;
                shipTune=0;shipNote.text="Signal home. Follow the lookout's pattern. One light, two waves, one light.";return;
            }
            if((p.supperFlags&(1<<near))==0){p.supperFlags|=1<<near;MarkShipSite(near);PlayChime();game.Save();}
            shipNote.text=evidence[near];
            if(near==0)
            {
                var leave=back;
                Begin(Page.Dialog,()=>BoardShip(leave,true));
                Backdrop("SupperShip");
                advance=()=>BoardShip(leave,true);
                Label(Panel(root,-120,-285,817,90,Ink).transform,evidence[0],0,0,780,80,21,Cream);
                ActionButton(root,"Return to deck",435,-285,239,advance,true);
                Select(0);
            }
        }
    }
}
