using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Cinderport
{
    public sealed partial class HarborUI : MonoBehaviour
    {
        enum Page { None, Main, Play, Pause, Equipment, Skills, Settings, Dialog, Journal, Level, Confirm, Victory, Loading, Map, Story, Sailing, People, Pack, Waylight, Shop, Campsite, Ocean, Rescue, Revels, LanternShip }
        Page page;
        internal bool IsPlaying => page == Page.Play;
        HarborGame game => HarborGame.Instance;
        int changedAt, talkId, line;
        string[] lines;
        Action back, advance;
        TMP_Text toast, prompt, objective, bossName, hint;
        RectTransform bossMeter;
        float toastEnd;

        internal void Clear()
        {
            if (titleScreen) titleScreen.gameObject.SetActive(false);
            eventPause=null;
            fishingNeedle=null;
            drill = 0;
            prompt=objective=bossName=hint=toast=null;
            page=Page.None;
            buttons.Clear();
            focus=0;
            focusFrame=null;
            back=advance=null;
            changedAt=Time.frameCount;
            foreach(Transform t in root) { t.gameObject.SetActive(false); Destroy(t.gameObject); }
        }

        void Begin(Page next, Action goBack=null, float dim=.69f)
        {
            Clear();
            page=next;
            back=goBack;
            if(!EventSystem.current)
                new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
            if(EventSystem.current)
            {
                EventSystem.current.sendNavigationEvents=next==Page.Play;
                EventSystem.current.SetSelectedGameObject(null);
            }
            Time.timeScale=game.InMenu || next==Page.Play || next==Page.Loading ? 1 : 0;
            game.SuppressInput();
            if(game.InMenu && next!=Page.Story && (next!=Page.Main || !titleScreen)) Backdrop();
            if(next!=Page.Main && next!=Page.Play && next!=Page.Story && next!=Page.Loading)
                Fill(root,Hex(0x060c20,dim),true);
        }

        Image eventPause;

        // These activities use unscaled time. Keep their actors and timers intact.
        bool PauseActivity(Gamepad pad, Keyboard keys, bool escape)
        {
            bool toggle=(pad!=null && pad.startButton.wasPressedThisFrame) ||
                (keys!=null && keys.pauseKey.wasPressedThisFrame);
            if(eventPause)
            {
                if(toggle || escape || HarborSettings.Interact || Input.GetKeyDown(KeyCode.Return) ||
                    (pad!=null && pad.buttonEast.wasPressedThisFrame))
                {
                    Destroy(eventPause.gameObject);
                    eventPause=null;
                }
                return true;
            }
            if(!toggle) return false;
            eventPause=Fill(root,Hex(0x060c20,.75f),true);
            var card=Frame(eventPause.transform,0,0,520,182);
            Label(card,"Paused",0,35,465,54,31,Gold);
            Label(card,"[ "+HarborSettings.UseHint+" ]   Resume",0,-34,465,48,22,Cream);
            return true;
        }

        void OnDisable() => Cursor.visible=true;

        void Update()
        {
            HarborSettings.UpdateDevice();
            if (game.Busy || Time.frameCount<=changedAt || page==Page.None || page==Page.Loading) return;
            var pad=Gamepad.current;
            var keyboard=Keyboard.current;
            bool escape=(keyboard!=null && keyboard.escapeKey.wasPressedThisFrame) || Input.GetKeyDown(KeyCode.Escape) || (pad!=null && pad.startButton.wasPressedThisFrame);
            if((page==Page.Ocean || page==Page.Rescue || page==Page.Revels ||
                page==Page.LanternShip || page==Page.Campsite) && PauseActivity(pad,keyboard,escape)) return;
            if(page==Page.Ocean) { TickOcean(escape,pad); return; }
            if(page==Page.Rescue) { TickRescue(escape,pad); return; }
            if(page==Page.Revels) { TickRevels(escape,pad); return; }
            if(page==Page.LanternShip) { TickShip(escape,pad); return; }
            if(page==Page.Campsite) { WalkCamp(escape,pad);return; }
            bool journal=Input.GetKeyDown(KeyCode.Tab);
            if(fishingNeedle) UpdateFishing();
            if(page==Page.Story) AnimateStory();
            if(page==Page.Main) AnimateTitle();
            bool level=HarborSettings.LevelShortcut;
            if(page==Page.Play)
            {
                if(!PlayerHealth.Instance || Time.timeScale==0) return;
                if(PlayerHealth.Instance.isDead) { UpdateVitals(); return; }
                UpdateHud();
                if(game.World && game.World.Boss && game.World.Boss.IsDefeated) return;
                if(escape) { Pause(); return; }
                if(HarborSettings.Atlas) { OpenAtlas(Play); return; }
                if(HarborWorld.Solo)
                {
                    if(HarborSettings.Interact) game.Interact(game.World.Nearby);
                    return;
                }
                if(journal) { Journal(); return; }
                if(level) { LevelUp(Play); return; }
                if(HarborSettings.SkillShortcut) { SkillBook(Play); return; }
                if(HarborSettings.Equipment) { Equipment(Play); return; }
                if(HarborSettings.BagShortcut) { Pack(Play); return; }
                if(HarborSettings.CycleShortcut) { game.CycleBuff(); return; }
                if(HarborSettings.BuffShortcut || (pad!=null && pad.dpad.down.wasPressedThisFrame)) { game.UseQuickBuff(); return; }
                if(HarborSettings.DrinkShortcut || (pad!=null && pad.dpad.up.wasPressedThisFrame)) { game.TryQuickDrink(); return; }
                if(game.World && HarborSettings.Interact)
                {
                    int action=game.World.Nearby;
                    var light=game.World.LightFor(action);
                    if(drill>0) StopDrill();
                    else if(light!=null) WaylightMenu(light);
                    else game.Interact(action);
                }
                return;
            }
            if(page==Page.Settings && Listen(escape || (pad!=null && pad.buttonEast.wasPressedThisFrame))) return;
            if(escape || (journal && page==Page.Journal) || (level && page==Page.Level) ||
               (page==Page.Equipment && HarborSettings.Equipment) ||
               (page==Page.Skills && HarborSettings.SkillShortcut) ||
               (page==Page.Map && HarborSettings.Atlas) ||
               (page==Page.Pack && HarborSettings.BagShortcut) ||
               (pad!=null && pad.buttonEast.wasPressedThisFrame))
            {
                back?.Invoke();
                return;
            }
            if((page==Page.Story && !HarborSettings.UsingPad && HarborSettings.Interact) ||
                (page==Page.Dialog && !HarborSettings.UsingPad && HarborSettings.Interact)) { advance?.Invoke(); return; }
            if(buttons.Count==0) return;
            var evt=EventSystem.current;
            if(evt && evt.currentSelectedGameObject)
            {
                int selected=buttons.FindIndex(b=>b && b.gameObject==evt.currentSelectedGameObject);
                if(selected>=0 && selected!=focus) Select(selected);
            }
            if(page==Page.Equipment && ArmoryNavigation(pad)) return;
            if(GridMenu)
            {
                Vector2 dir=MenuStep(pad,keyboard);
                if(page==Page.Settings && SettingsNavigation(pad,dir)) return;
                if(dir!=Vector2.zero)
                {
                    Select(AdjacentButton(dir,0,buttons.Count));
                    return;
                }
            }
            else if(page!=Page.Equipment)
            {
                bool previous = Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.LeftArrow);
                bool next = Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.RightArrow);
                if(pad!=null)
                {
                    previous |= pad.dpad.up.wasPressedThisFrame || pad.dpad.left.wasPressedThisFrame ||
                        pad.leftStick.up.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame;
                    next |= pad.dpad.down.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame ||
                        pad.leftStick.down.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame;
                }
                if(previous != next) Select(focus+(next ? 1 : -1));
            }
            if((page==Page.Waylight && !HarborSettings.UsingPad && HarborSettings.Interact) ||
                (keyboard!=null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)) ||
                Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
                (pad!=null && pad.buttonSouth.wasPressedThisFrame)) buttons[focus].onClick.Invoke();
        }

        internal void Loading(string name)
        {
            Begin(Page.Loading);
            if(HarborPlaces.IsArena(HarborPlaces.Name(name)))
            {
                if(UIFade.Instance) UIFade.Instance.ClearImmediate();
                var banner=Panel(root,0,247,430,62,Hex(0x08112b,.90f)).transform;
                Panel(banner,0,-30,430,2,Gold);
                Label(banner,HarborPlaces.Name(name),0,1,410,52,28,Cream,TextAnchor.MiddleCenter,true);
                return;
            }
            Fill(root,Hex(0x060c20),true);
            Label(root,HarborPlaces.Name(name),0,8,900,70,35,Cream,TextAnchor.MiddleCenter,true);
            Panel(root,0,-39,118,3,Gold);
        }

        void Confirm(string title,string message,string yes,Action agree,Action cancel)
        {
            Begin(Page.Confirm,cancel);
            var frame=Frame(root,0,0,560,285);
            Label(frame,title,0,79,490,50,29,Gold,TextAnchor.MiddleCenter,true);
            Label(frame,message,0,8,450,80,20,Cream);
            ActionButton(frame,"Cancel",-111,-82,204,cancel);
            ActionButton(frame,yes,111,-82,204,agree,true);
            Select(0);
        }

        internal void Play()
        {
            pauseSelection=0;
            leaveTales=null;
            Begin(Page.Play);
            var world=game.World;
            BuildVitals();
            bool hasBossHud = game.InArena || (game.ActiveInlandBoss != null && !game.ActiveInlandBoss.IsDefeated);
            if(!hasBossHud)
            {
                if(world)
                {
                    prompt=BottomText(160,448,40,18,Cream);
                    prompt.transform.parent.gameObject.SetActive(false);
                }
                objective=HudText(0,315,498,44,17,Cream);
                objective.transform.parent.gameObject.SetActive(false);
            }
            else
            {
                var plate=Panel(root,0,306,510,78,Hex(0x0c0f24,.91f)).rectTransform;
                bossName=Label(plate,"",0,15,480,36,22,Cream,TextAnchor.MiddleCenter,true);
                Panel(plate,0,-15,466,16,Hex(0x5b505f));
                Panel(plate,0,-15,462,12,Ink);
                bossMeter=Panel(plate,0,-15,460,10,game.Area==1?Hex(0xfd854a):game.Area==2?Mint:Gold).rectTransform;
                bossMeter.pivot=new Vector2(0,.5f);
                bossMeter.anchoredPosition=new Vector2(-230,-15);
                hint=HudText(0,242,505,36,17,Cream);
            }
            counterPrompt=HudText(0,105,348,38,21,Gold);
            counterPrompt.transform.parent.gameObject.SetActive(false);
            toast=BottomText(208,620,40,19,Mint);
            toast.transform.parent.gameObject.SetActive(false);
            toastEnd=0;
            if(game.Area<0) BuildFieldCompass(); else BuildCompass();
            BuildJourneyHud();
            UpdateHud();
        }

        TMP_Text BottomText(float y,float w,float h,int size,Color c)
        {
            var text=HudText(0,y,w,h,size,c);
            var plate=(RectTransform)text.transform.parent;
            plate.anchorMin=plate.anchorMax=new Vector2(.5f,0);
            return text;
        }

        TMP_Text HudText(float x,float y,float w,float h,int size,Color c)
        {
            var plate=Panel(root,x,y,w,h,Hex(0x0c122a,.91f));
            Panel(plate.transform,-w/2+2,0,4,h,Gold);
            return Label(plate.transform,"",0,0,w-20,h-4,size,c,TextAnchor.MiddleCenter,true);
        }

        TMP_Text counterPrompt;

        void UpdateHud()
        {
            UpdateVitals();
            if(game.Area<0) UpdateFieldCompass(); else UpdateCompass();
            UpdateJourneyHud();
            ShowLevelReady();
            bool counter=!HarborWorld.Solo && drill==0 && HeroDefense.Instance && HeroDefense.Instance.CounterReady;
            counterPrompt.transform.parent.gameObject.SetActive(counter);
            if(counter) counterPrompt.text="[ "+HarborSettings.AttackHint+" ]    Counter now!";
            var world=game.World;
            if(toast) toast.transform.parent.gameObject.SetActive(Time.unscaledTime<toastEnd);
            if(prompt && world)
            {
                int near=world.Nearby;
                bool canInteract = near>=0 && drill==0 && !PracticingCombat;
                prompt.transform.parent.gameObject.SetActive(canInteract);
                if(canInteract && (near==640 || near!=shownNearby || HarborSettings.UsingPad!=shownPad || shownObjective!=game.Objective))
                {
                    shownNearby=near; shownPad=HarborSettings.UsingPad; shownObjective=game.Objective;
                    string action=NearbyAction(near);
                    prompt.text="[ "+HarborSettings.UseHint+" ]    "+action;
                }
            }
            if(objective)
            {
                bool show = HarborSettings.ShowHints && !PracticingCombat && (world || game.Area>=0);
                objective.transform.parent.gameObject.SetActive(show);
                var p=game.Progress;
                var lead=game.Area==0 ? HarborTales.Current(p) : null;
                if(show) objective.text=world && world.InFrontier ? world.WildTitle :
                    world && world.InDepth ? world.DepthTitle :
                    game.Area==0 && world && !world.Inside && PinnedTownPoint(world,out _,out string pin) ? "Pin   /   "+pin :
                    world && world.ChronicleTarget(out _,out string chapter) ? chapter :
                    lead!=null && world && !world.FightingGuardian ? BeatHint(lead,world.RoomIndex) :
                    world && world.Inside ? HarborWorld.RoomNames[world.RoomIndex]+"     /     Exit south" : game.Objective;
            }
            if(bossName && world && world.Boss)
            {
                var boss=world.Boss;
                bossName.text=boss.Title+"     /     Phase "+boss.Phase+"     /     "+boss.Health+" HP";
                bossMeter.sizeDelta=new Vector2(460f*boss.Health/Mathf.Max(1,boss.MaxHealth),10f);
                hint.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(boss.Hint));
                hint.text=boss.Hint;
            }
            else if(bossName && game.ActiveInlandBoss != null)
            {
                var ib = game.ActiveInlandBoss;
                bool alive = !ib.IsDefeated;
                bossName.transform.parent.gameObject.SetActive(alive);
                if (alive)
                {
                    bossName.text = ib.Title + "     /     " + ib.Status;
                    bossMeter.sizeDelta = new Vector2(460f * ib.Health / Mathf.Max(1, ib.MaxHealth), 10f);
                    hint.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(ib.Hint));
                    hint.text = ib.Hint;
                }
                else
                {
                    hint.transform.parent.gameObject.SetActive(false);
                }
            }
            else if(bossName)
            {
                bossName.transform.parent.gameObject.SetActive(false);
                if (hint) hint.transform.parent.gameObject.SetActive(false);
            }
        }

        internal void PlayChime()
        {
            if (sound) sound.PlayOneShot(BossArt.Synth("chime"), .45f);
        }

        internal void Notify(string message)
        {
            if(!toast || (message==game.Objective && objective && HarborSettings.ShowHints)) return;
            toast.text=message;
            toastEnd=Time.unscaledTime+3;
            toast.transform.parent.gameObject.SetActive(true);
        }

        internal void Talk(int npc)
        {
            talkId=npc;
            lines=HarborWorld.WorkshopGuest(npc) ? new[]{HarborWorld.WorkshopGuests[npc-HarborWorld.WorkshopBase].line} : StoryLines(npc);
            line=0;
            Dialogue();
        }

        void Dialogue()
        {
            Begin(Page.Dialog,Play);
            var frame=Frame(root,0,-151,840,304);
            bool companion = HarborCompanions.IsAction(talkId);
            bool guest = HarborWorld.WorkshopGuest(talkId);
            bool extra = guest || HarborPeople.Local(talkId);
            int compId = HarborCompanions.FromAction(talkId);
            int person = guest ? HarborWorld.GuestArt(talkId-HarborWorld.WorkshopBase) : talkId-HarborPeople.First;
            var portraitSprite = companion ? HarborArt.CompanionPortrait(compId) :
                extra ? HarborArt.Resident(person) : HarborArt.Citizen(talkId,true);
            var image=Panel(frame,-309,12,128,160,Color.white,portraitSprite);
            image.preserveAspect=true;
            if (!companion) HarborGaze.Portrait(image,extra ? person : HarborGaze.Citizen(talkId));
            string speakerName = companion ? HarborCompanions.All[compId].name :
                extra ? HarborPeople.Name(person) : HarborLore.Name(talkId);
            string speakerRole = companion ? HarborCompanions.All[compId].role :
                extra ? HarborPeople.Role(person) : HarborLore.Role(talkId);
            Label(frame,speakerName,-60,93,290,43,27,Gold,TextAnchor.MiddleLeft,true);
            Label(frame,speakerRole,222,93,270,35,17,Mint,TextAnchor.MiddleRight);
            Label(frame,lines[line],76,21,562,87,21,Cream,TextAnchor.MiddleLeft);
            bool end=line+1==lines.Length;
            string text="Next";
            if(end)
            {
                var p=game.Progress;
                text=companion ? (p.Recruited(compId) ? "Bring along" : "Invite to party") :
                    guest ? "Goodbye" : extra ? LocalAction(person) :
                    talkId==3 && p.NeedsPip?"Watch the bay":
                    talkId==0 && p.stage==0 && !p.NeedsPip?"Accept charter":
                    talkId==0 && p.stage==3?"Collect bounty":
                    talkId==0 && p.stage==4?"Take inland charter":
                    talkId==0 && p.stage==5 && p.AllInlandCleared?"Claim champion crest":
                    talkId==1?"Forge & shop":
                    talkId==2?"Apothecary & rest":"Goodbye";
            }
            advance=()=>{
                if(!end) { line++; Dialogue(); return; }
                if(guest) Play(); else FinishConversation();
            };
            bool market=end && extra && person==4 && !HarborErrand.Field[0].Done(game.Progress);
            ActionButton(frame,"Leave",market?-175:-117,-85,market?120:172,Play);
            if (market) ActionButton(frame,"Market",-24,-85,160,()=>OpenShop(HarborMarket.ShopOutfitter,Play));

            string confirmKey = HarborSettings.UseHint;
            ActionButton(frame,text+"    ["+confirmKey+"]",market?221:189,-85,market?307:325,advance,true);
            Label(frame,(line+1)+"  /  "+lines.Length,-308,-102,150,28,16,Grey);
            Select(market?2:1);
        }

        internal void Won(int index,int gold,int xp,string gear = null)
        {
            Action go=()=>game.Travel(HarborWorld.Names[0]);
            Begin(Page.Victory,go);
            var card=Frame(root,0,0,640,376);
            Label(card,index==0?"Kiln Warden defeated":"Tide Oracle defeated",0,106,550,70,35,Gold,TextAnchor.MiddleCenter,true);
            string reward = gold == 0 ? "Rematch" : "+" + gold + " gold";
            if (xp > 0) reward += "    /    +" + xp + " XP";
            Label(card,reward+"    /    Game saved",0,59,554,34,22,Mint);
            Label(card,"Forge drops    /    Boss core + Cinder shards",0,27,554,26,17,Gold);
            Label(card,game.Progress.NeedsLens ? "The lens is cracked. Take the ferry to Bell Ruins." : HarborLore.Objective(game.Progress.stage),0,-14,565,58,20,Cream);
            if (gear != null) Label(card,"Unlocked   /   "+gear,0,-62,560,29,19,Gold,TextAnchor.MiddleCenter,true);
            ActionButton(card,"Return to Cinderport",0,-115,330,go,true);
            Select(0);
        }
    }
}
