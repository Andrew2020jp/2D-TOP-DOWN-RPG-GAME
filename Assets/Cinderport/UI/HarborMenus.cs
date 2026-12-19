using System;
using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        TMPro.TMP_Text defeatKeys;

        void DefeatHints()
        {
            defeatKeys.text=HarborSettings.UsingPad ? (HarborSettings.PlayStation ?
                "D-pad   Choose       ×   Confirm" : "D-pad   Choose       A   Confirm") :
                "Arrow keys   Choose       Enter   Confirm";
        }

        internal void TrialFall(HarborWorld world)
        {
            Begin(Page.None, null, .12f);
            StartCoroutine(FinishFall(world, changedAt));
        }

        System.Collections.IEnumerator FinishFall(HarborWorld world, int frame)
        {
            yield return new WaitForSecondsRealtime(.55f);
            if (world && world == HarborWorld.Solo && world.SoloLife == 0 && page == Page.None && changedAt == frame)
                Defeat();
        }

        internal void Defeat()
        {
            CaptureWalkInput();
            Begin(Page.Defeat,null,.78f);
            var solo=HarborWorld.Solo;
            var save=game.LastSave;
            var opponent=game.World ? game.World.RoomBoss : null;
            bool duel=opponent && opponent.CounterOnly;
            var crimson=Hex(0xff7867);
            var panel=Box(root,"Defeat",0,0,760,604);
            Panel(panel,0,148,790,425,Hex(0x9c1b32,.44f),BossArt.SoftDisc);
            Label(panel,CurrentPlace().ToUpperInvariant(),0,244,670,40,19,Gold).characterSpacing=8;
            Label(panel,solo ? "TRIAL FAILED" : "YOU DIED",0,duel ? 180 : 157,850,100,duel ? 56 : 68,crimson,
                TextAnchor.MiddleCenter,true).characterSpacing=7;
            float divider=duel ? 133 : 89;
            for(int side=-1;side<=1;side+=2)
            {
                Panel(panel,side*171,divider,294,2,Hex(0xbe8062));
                Panel(panel,side*12,divider,7,7,Gold).rectTransform.localRotation=Quaternion.Euler(0,0,45);
            }
            Panel(panel,0,divider,11,11,crimson).rectTransform.localRotation=Quaternion.Euler(0,0,45);
            if(duel)
            {
                void Stat(float x,string caption,string value,Color tint)
                {
                    Label(panel,caption,x,107,218,28,16,Grey,TextAnchor.MiddleCenter,true);
                    Label(panel,value,x,76,218,38,27,tint,TextAnchor.MiddleCenter,true);
                }
                Stat(-214,"PERFECT GUARDS",opponent.DuelGuards.ToString(),Gold);
                Stat(0,"COUNTERS",opponent.DuelCounters.ToString(),Cream);
                Stat(214,"KNIGHT HP",opponent.TrialHealth+" / "+opponent.MaxHealth,crimson);
            }
            int encounter=game.ActiveEncounter;
            bool retry=(uint)encounter<HarborAftermath.Count;
            string detail=retry ? (solo ? "Restart the duel at full health. Your seals are safe." :
                "Restart the fight at full health. Used items stay spent.") :
                solo ? "Return to the harbor with your seals." :
                "Recover at "+game.RespawnScene+" with full health and your current progress.";
            Label(panel,detail,0,duel ? 31 : 48,795,duel ? 35 : 47,20,Cream);

            float y=duel ? -22 : -14, gap=retry ? 63 : 70;
            if(retry)
            {
                ActionButton(panel,"Retry    /    "+BossTitle(encounter),0,y,447,
                    ()=>game.Recover(HarborGame.Recovery.Retry),true,54);
                y-=gap;
            }
            ActionButton(panel,"Return to checkpoint",0,y,447,
                ()=>game.Recover(HarborGame.Recovery.Checkpoint),!retry,54);
            y-=gap;
            if(save!=null)
                ActionButton(panel,"Load save    /    "+save.scene,0,y,447,
                    ()=>Confirm("Load save?",save.scene+"    /    Lv. "+save.growth.Level+"    /    "+save.life+" HP\nUnsaved progress will be lost.",
                        "Load save",()=>game.Recover(HarborGame.Recovery.LoadSave),Defeat),false,54);
            else Label(panel,"No save available",0,y,447,54,20,Grey);
            y-=gap;
            ActionButton(panel,"Leave to main menu",0,y,447,
                ()=>Confirm("Leave to main menu?","Unsaved progress will be lost. Your last save will stay intact.",
                    "Leave",()=>game.Recover(HarborGame.Recovery.Leave),Defeat),false,54);
            defeatKeys=Label(panel,"",0,retry ? -269 : -239,700,39,18,Grey);
            DefeatHints();
            Select(0);
        }

        void OpenAtlas(Action close)
        {
            if(HarborWorld.Solo && game.World.Maze==null) { Notify("Sanctum   /   Defeat the guardian."); return; }
            if(game.World && game.World.AtLastFerry) { Notify(CurrentGoal(game.World)); return; }
            if(game.World && game.World.AtSea) CoastChart(close);
            else if(game.World && game.World.InFrontier) FrontierChart(close);
            else if(game.World && game.World.InDepth && game.World.Maze!=null) DepthChart(close);
            else if (game.Area < 0) FieldMap(close);
            else Map(close);
        }

        string CurrentGoal(HarborWorld world)
        {
            if(world && world.RoomBoss) return world.RoomBoss.EncounterName+"    /    Exit sealed until victory";
            if(game.FightingBoss) return "Defeat the boss to open the exit.";
            if(!world) return game.Objective;
            if(world.AtLastFerry) return game.OathbladeWaiting ? "Take the knight's sword from the water." : "South pier    /    Return to Old Crossing";
            if(world.AtSea) return world.CoastGoal;
            if(world.InFrontier) return world.WildTitle;
            if(world.InDepth) return world.DepthTitle;
            if(game.Area==0 && !world.Inside && PinnedTownPoint(world,out _,out string pin)) return "Pin   /   "+pin;
            if(world.FriendTarget(out _,out string friend)) return "Companion   /   "+friend;
            if(world.ChronicleTarget(out _,out string chapter)) return chapter;
            var lead=game.Area==0 ? HarborTales.Current(game.Progress) : null;
            if(lead!=null && !world.FightingGuardian) return BeatHint(lead,world.RoomIndex);
            return world.Inside ? HarborWorld.RoomNames[world.RoomIndex]+"     /     Exit south" : game.Objective;
        }

        string CurrentPlace()
        {
            var world=game.World;
            if(!world || !world.Inside) return HarborPlaces.Name(game.SceneName);
            if(world.AtLastFerry) return ExplorationStage.Title(ExplorationStage.Knight);
            if(world.AtSea) return world.CoastName;
            if(world.InFrontier) return Frontier.Names[world.Wild.zone];
            if(world.InDepth) return HarborDepths.Names[world.SoloId];
            return HarborWorld.RoomNames[world.RoomIndex];
        }

        int pauseSelection, journalSelection;
        Action refreshPauseKeys;
        bool pausePad, pausePS;
        bool HandlePauseShortcuts(bool journal,bool level)
        {
            if (game.InBeginning) return false;
            if(refreshPauseKeys!=null && (pausePad!=HarborSettings.UsingPad || pausePS!=HarborSettings.PlayStation))
                refreshPauseKeys();
            if(HarborWorld.Solo) return false;
            int target=HarborSettings.Atlas ? 1 : level ? 2 : journal ? 3 : HarborSettings.BagShortcut ? 4 :
                HarborSettings.Equipment ? 6 : HarborSettings.SkillShortcut ? 7 : -1;
            if(target<0) return false;
            buttons[target].onClick.Invoke();
            return true;
        }

        internal void Pause()
        {
            Begin(Page.Pause,Play);
            if (game.InBeginning) { PauseBeginning(); return; }
            if (HarborWorld.Solo)
            {
                var trialWorld=game.World;
                var panel=Frame(root,0,0,760,496);
                Label(panel,HarborCompanions.All[trialWorld.SoloId].name+"    /    "+HarborDepths.Names[trialWorld.SoloId],0,180,680,48,28,Gold);
                Label(panel,trialWorld.DepthTitle,0,122,670,44,19,Cream);
                Label(panel,trialWorld.RoomBoss ? "Defeat the guardian to open the gate." : "Seals are saved. Leaving returns you to the harbor.",0,64,680,40,17,Mint);
                ActionButton(panel,"Resume",-154,-6,286,Play,true);
                if(trialWorld.Maze!=null) ActionButton(panel,"Map",154,-6,286,()=>DepthChart(Pause));
                ActionButton(panel,"Settings",-154,-74,286,()=>Settings(0));
                if (!trialWorld.RoomBoss) ActionButton(panel,"Return to harbor",154,-74,286,()=>{ trialWorld.Outside(); Play(); });
                ActionButton(panel,"Save and leave",0,-155,290,game.QuitToMenu);
                Select(Mathf.Min(pauseSelection,buttons.Count-1));
                return;
            }
            var p=game.Progress;
            var frame=Frame(root,0,0,944,552);
            var view=Box(frame,"Journey", -279,0,360,524);
            view.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            string art=game.Area<0?"Woodland":p.IsNight?"Harbor":"Daybreak";
            Panel(view,art=="Woodland"?-111:-188,73,693,390,Color.white,HarborArt.Full(art));
            Panel(view,0,-159,360,208,Hex(0x0a1326));
            for(int i=0;i<34;i++)
                Panel(view,0,-56+i*4,360,4,Hex(0x0a1326,Mathf.Pow(1-i/34f,1.6f)));
            Label(view,CurrentPlace(),0,-24,316,45,29,Cream,TextAnchor.MiddleLeft,true);
            Label(view,"Lv. "+game.Growth.Level+"     /     "+p.playedSeconds/3600+"h "+(p.playedSeconds/60%60)+"m",0,-61,316,28,17,Gold,TextAnchor.MiddleLeft);
            Panel(view,0,-88,316,1,Edge);
            Label(view,"CURRENT OBJECTIVE",0,-112,316,24,14,Mint,TextAnchor.MiddleLeft,true);
            Label(view,CurrentGoal(game.World),0,-156,316,62,18,Cream,TextAnchor.MiddleLeft);

            Label(frame,"Paused",180,222,504,46,30,Gold,TextAnchor.MiddleLeft,true);
            var guide=Label(frame,"",275,221,314,36,16,Cream,TextAnchor.MiddleRight);
            var footer=Label(frame,"",180,-235,504,30,15,Hex(0xb6c9df));
            refreshPauseKeys=()=>{
                pausePad=HarborSettings.UsingPad;
                pausePS=HarborSettings.PlayStation;
                guide.text=pausePad ? HarborSettings.ConfirmPad+"  Select      "+HarborSettings.CancelPad+"  Back" :
                    "Enter  Select      Esc  Back";
                footer.text=HarborSettings.RollHint+"  Roll      "+HarborSettings.GuardHint+"  Guard      "+
                    HarborSettings.AttackHint+(pausePad ? "  Light / counter     "+HarborSettings.HeavyHint+"  Heavy     " : "  Attack / counter      ")+
                    HarborSettings.UseHint+"  Interact";
            };
            Panel(frame,180,191,504,1,Edge);
            void Item(int index,string title,Action action,string hint="")
            {
                float x=index%2==0?50:310;
                float y=154-index/2*54-(index>=10?14:0);
                var tile=Panel(frame,x,y,244,46,Hex(0x203453));
                tile.raycastTarget=true;
                var button=tile.gameObject.AddComponent<UnityEngine.UI.Button>();
                button.targetGraphic=tile;
                Register(button,action,false);
                tile.color=Color.white;
                var colors=button.colors;
                colors.normalColor=Hex(index>=10?0x1a2943:0x213554);
                colors.highlightedColor=colors.selectedColor=Hex(0x345878);
                button.colors=colors;
                Panel(tile.transform,-99,0,22,22,index>=10?Hex(0xbbc9dc):Gold,PauseIcon(index));
                bool key=hint.Length>0;
                Label(tile.transform,title,key?-9:15,0,key?138:186,38,18,Cream,TextAnchor.MiddleLeft,true);
                if(key)
                {
                    var badge=Panel(tile.transform,91,0,44,25,Hex(0x101c31));
                    var keyText=Label(badge.transform,hint,0,0,40,24,14,Mint);
                    refreshPauseKeys+=()=>{
                        badge.gameObject.SetActive(!pausePad || index==0 || index==1);
                        keyText.text=index==1 ? HarborSettings.MapHint :
                            index==0 && pausePad ? HarborSettings.CancelPad : hint;
                    };
                }
            }
            Item(0,"Resume",Play,"Esc");
            Item(1,"Map",()=>OpenAtlas(Pause),HarborSettings.MapHint);
            Item(2,game.CanLevelHere && !game.AtLevelCap?"Level up":"Character",()=>LevelUp(Pause),HarborSettings.CanShortcut && !(game.CanLevelHere && game.LevelReady && !game.AtLevelCap) ? "C" : "");
            if(game.CanLevelHere && game.LevelReady && !game.AtLevelCap)
                Label(buttons[2].transform,"Ready",81,0,66,32,14,Mint);
            Item(3,"Journal",Journal,"Tab");
            Item(4,"Backpack",()=>Pack(Pause),!HarborSettings.HasBagKey?"":"B");
            Item(5,"Stories",()=>OpenTales(Math.Max(0,p.trackedTale-1)/3,Pause));
            Item(6,"Armory",()=>Equipment(Pause),HarborSettings.KeyName(10));
            Item(7,"Skills",()=>SkillBook(Pause),!HarborSettings.HasSkillKey?"":"K");
            Item(8,"Companions",()=>CompanionsPage(Pause));
            if(p.unreadLetters!=0) LetterBadge(buttons[8].transform,93);
            Item(9,"Settings",()=>Settings(0));
            Panel(frame,180,-96,504,1,Edge);
            Item(10,"Save game",()=>{
                game.Save(); Play();
                Notify(game.InArena ? "Saved. Continue from Cinderport." :
                    game.World && game.World.AtLastFerry ? "Saved. Continue at Old Crossing." :
                    game.World && game.World.AtSea ? "Saved. Continue at the shipyard." :
                    game.World && game.World.Inside ? "Saved at the front door." :
                    game.LastSave!=null && game.LastSave.useSpawn ? "Saved at your last checkpoint." : "Game saved.");
            });
            bool canReturn=game.Area>0 || game.Area<0 && p.journey && !p.NeedsChart && game.World;
            if(game.FightingBoss)
            {
                Item(11,"Exit sealed",()=>{});
                buttons[11].interactable=false;
            }
            else if(HarborPlaces.IsBoss(game.SceneName))
                Item(11,game.SceneName==HarborPlaces.CrystalKeep?"Retreat to bridge":"Retreat from fight",game.LeaveInlandArena);
            else if(canReturn) Item(11,game.Area>0?"Retreat to Cinderport":"Return to Cinderport",()=>game.Sail(HarborWorld.Names[0]));
            else if(game.World && game.World.AtLastFerry) Item(11,"Return to Old Crossing",game.World.Outside);
            else if(game.World && game.World.AtSea) Item(11,"Board boat",game.World.BoardAgain);
            else if(game.Area==0 && game.World.Inside) Item(11,game.World.InFrontier?"Return to port":"Step outside",()=>{
                game.World.Outside();
                if(!game.World.ChangingStage) Play();
            });
            else if(game.Area==0) Item(11,"Board ferry",()=>Sailing(Pause));
            else Item(11,"Guest book",()=>Guests(Pause,0));
            if(game.World && !game.InArena)
            {
                bool active=p.basicsStep!=0;
                Item(12,active?"Hide basics":"Review basics",()=>{
                    p.basicsStep=active?0:1;
                    game.Save();
                    Play();
                });
            }
            Item(13,"Save and leave",game.QuitToMenu);
            questButton=ActionButton(view,"Quests",0,-222,316,()=>QuestList(0),false,46);
            refreshPauseKeys();
            Select(Mathf.Min(pauseSelection,buttons.Count-1));
        }

        static readonly Sprite[] pauseIcons=new Sprite[14];
        static Sprite PauseIcon(int index)
        {
            if(pauseIcons[index]) return pauseIcons[index];
            // Eleven-pixel silhouettes, one row per hexadecimal mask.
            int[] rows=index switch
            {
                0=>new[]{0,0x100,0x180,0x1e0,0x1f8,0x1fc,0x1f8,0x1e0,0x180,0x100,0},
                1=>new[]{0,0x184,0x2cc,0x2b2,0x292,0x292,0x292,0x29a,0x352,0x10c,0},
                2=>new[]{0,0x70,0xf8,0xf8,0x70,0,0x1fc,0x3fe,0x3fe,0x3fe,0},
                3=>new[]{0,0x1fe,0x302,0x37a,0x302,0x372,0x302,0x3fe,0x200,0x3fe,0},
                4=>new[]{0x70,0x88,0x1fc,0x3fe,0x3fe,0x202,0x2fa,0x28a,0x2fa,0x1fc,0},
                5=>new[]{0,0,0x3fe,0x302,0x28a,0x252,0x222,0x202,0x3fe,0,0},
                6=>new[]{0x006,0x00e,0x01c,0x038,0x070,0x2e0,0x1c0,0xe0,0x170,0x200,0},
                7=>new[]{0x20,0x20,0x70,0x70,0x1fc,0x7df,0x1fc,0x70,0x70,0x20,0x20},
                8=>new[]{0,0x70,0x70,0x673,0x603,0xf8,0x1fc,0x5fd,0x5fd,0,0},
                9=>new[]{0x70,0x272,0x3fe,0x1dc,0x78f,0x707,0x78f,0x1dc,0x3fe,0x272,0x70},
                10=>new[]{0,0x3fc,0x28a,0x28a,0x2fa,0x202,0x2fa,0x2fa,0x2fa,0x3fe,0},
                11=>new[]{0,0x20,0x60,0xe0,0x1fc,0x3fe,0x1e6,0xe6,0x66,0x20,0},
                12=>new[]{0,0xf8,0x18c,0x18c,0x18,0x30,0x20,0,0x20,0x20,0},
                _=>new[]{0,0x3e0,0x220,0x208,0x204,0x27e,0x204,0x208,0x220,0x3e0,0}
            };
            var tex=new Texture2D(11,11,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
            for(int y=0;y<11;y++) for(int x=0;x<11;x++)
                tex.SetPixel(x,10-y,(rows[y]&(1<<(10-x)))!=0?Color.white:Color.clear);
            tex.Apply(false,true);
            return pauseIcons[index]=Sprite.Create(tex,new Rect(0,0,11,11),Vector2.one*.5f,11,0,SpriteMeshType.FullRect);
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
            Label(frame,"Roads open    "+p.InlandCount+" / "+HarborProgress.InlandBossCount,0,139,752,48,30,Gold);
            Label(frame,reward,0,86,752,56,20,Cream);
            Label(frame,p.OnWatch?p.WatchGoal:p.AllInlandCleared?"Report to Captain Mara in Bell Square.":route,0,18,752,52,22,Mint);
            int id=HarborMarket.InlandIdForScene(game.SceneName);
            string note=p.journey && id>=0 && p.InlandCleared(id) && !p.Replied(id) ?
                "Optional mail   /   "+HarborPeople.Name(HarborMail.Routes[id].recipient)+" in "+
                HarborPeople.Location(HarborMail.Routes[id].recipient)+"   /   Journal to read" :
                p.OnWatch?"Cinderport → Shipyard":p.AllInlandCleared?"Cinderport → Bell Square":"Travel takes you to the first stop on this route.";
            Label(frame,note,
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
            var frame=Frame(root,0,0,620,584);
            Label(frame,"South pier",0,242,526,58,34,Gold,TextAnchor.MiddleCenter,true);
            Label(frame,"Which shore shall we row to?",0,193,520,38,20,Cream);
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
                ActionButton(frame,label,0,134-i*58,420,()=>game.Sail(scene),i==target);
            }
            ActionButton(frame,Frontier.Names[0],0,-98,420,()=>game.World.EnterFrontier(0));
            ActionButton(frame,"Harbor events",-127,-194,239,()=>EventLog(()=>Sailing(close)));
            ActionButton(frame,"Stay in port",127,-194,239,close);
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
                Panel(frame,x,196,50,50,have>0?Color.white:Hex(0x6884a6,.5f),HarborArt.ItemIcon(info.kind)).preserveAspect=true;
                Label(frame,info.name,x,158,170,26,17,Gold,TextAnchor.MiddleCenter,true);
                Label(frame,info.effect,x,124,166,40,14,Cream);
                Label(frame,"x "+have+BuffLeft(kind),x,84,170,26,17,have>0?Mint:Grey,TextAnchor.MiddleCenter,true);
                ActionButton(frame,"Use",x,28,170,()=>
                {
                    bool sipping = HeroDefense.Instance && HeroDefense.Instance.Drinking;
                    string result = game.UseConsumable(kind,animate:true);
                    if (!sipping && HeroDefense.Instance && HeroDefense.Instance.Drinking) Play();
                    else Pack(close,Array.IndexOf(Consumables,kind),result);
                },
                    false,42);
            }

            string note=game.FightingBoss ? "Drinking resumes battle. Allow 0.8s without a hit, roll or guard." :
                p.NeedsSupplies ? "Set aside for Orin     /     2 wood and 1 herb" :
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
            Label(frame,HarborSettings.UsingPad ? "Up   Drink     /     Left   Next potion\nDown   Use buff     /     Right   Next buff" : !HarborSettings.HasBuffKey || !HarborSettings.HasCycleKey ?
                "Use any supply from this page." : HarborSettings.DrinkHint+"   Drink     /     G   Use buff\nT   Cycle buffs",110,-228,300,50,16,Grey);
            ActionButton(frame,"Back",385,-228,210,close,true,48);
            Select(selected);
        }
    }
}
