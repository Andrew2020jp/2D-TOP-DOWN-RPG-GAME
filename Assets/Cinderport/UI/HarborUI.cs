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
        enum Page { None, Main, Play, Pause, Quests, Equipment, Skills, Settings, Dialog, Journal, Level, Confirm, Victory, Loading, Map, Story, Sailing, People, Pack, Waylight, Shop, Campsite, Ocean, Rescue, Revels, LanternShip, Entrance, Defeat, Farewell, Tower, Release }
        Page page;
        internal bool IsPlaying => page == Page.Play;
        internal bool ShowingFarewell => page == Page.Farewell;
        HarborGame game => HarborGame.Instance;
        int changedAt, talkId, line;
        string[] lines;
        Action back, advance;
        TMP_Text toast, prompt, objective, bossName, hint;
        float toastEnd;
        TMP_Text wishHint;

        internal void Clear()
        {
            if (titleScreen) titleScreen.gameObject.SetActive(false);
            loadingDestination=null;
            if(farewellActor) Destroy(farewellActor.gameObject);
            farewellActor=null;
            farewellVeil=null;
            eventPause=null;
            clueCard=null;
            afterEntrance=null;
            shotFrame=null;
            shotGlow=null;
            sceneCue=null;
            portrait=null;
            stage=lettering=flourish=null;
            halo=wings=null;
            defeatKeys=skipHint=null;
            activityWater=null;
            refreshPauseKeys=null;
            questButton=null;
            fishingNeedle=null;
            drill = 0;
            prompt=objective=bossName=hint=toast=wishHint=null;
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
            if(page==Page.Play && next==Page.Pause) CaptureWalkInput();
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
            if(next!=Page.Farewell)
                Time.timeScale=game.InMenu || next==Page.Play || next==Page.Loading ? 1 : 0;
            game.SuppressInput();
            if(game.InMenu && next!=Page.Story && next!=Page.Loading && (next!=Page.Main || !titleScreen)) Backdrop();
            if(next!=Page.Main && next!=Page.Play && next!=Page.Story && next!=Page.Loading && next!=Page.Farewell)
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

        bool SupplyInput(Gamepad pad)
        {
            if (HarborSettings.CycleShortcut) { game.CycleSupply(potion:false); return true; }
            if (HarborSettings.BuffShortcut) { game.UseQuickBuff(); return true; }
            if (HarborSettings.DrinkShortcut) { game.TryQuickDrink(); return true; }
            if (pad == null) return false;

            // A diagonal or a thumb rolling across two buttons must not spend an item.
            var d = pad.dpad;
            bool left = d.left.wasPressedThisFrame, right = d.right.wasPressedThisFrame;
            bool up = d.up.wasPressedThisFrame, down = d.down.wasPressedThisFrame;
            if (!left && !right && !up && !down) return false;
            int directions = (left || d.left.isPressed ? 1 : 0) + (right || d.right.isPressed ? 1 : 0) +
                (up || d.up.isPressed ? 1 : 0) + (down || d.down.isPressed ? 1 : 0);
            if (directions != 1) return false;
            if (left || right) game.CycleSupply(potion:left);
            else if (up) game.TryQuickDrink();
            else game.UseQuickBuff();
            return true;
        }

        void Update()
        {
            HarborSettings.UpdateDevice();
            if (page==Page.Loading)
            {
                if (ShowingPassage) AnimatePassage();
                return;
            }
            if (game.Busy || (game.World && game.World.ChangingStage) || Time.frameCount<=changedAt || page==Page.None) return;
            var pad=Gamepad.current;
            var keyboard=Keyboard.current;
            bool escape=(keyboard!=null && keyboard.escapeKey.wasPressedThisFrame) || Input.GetKeyDown(KeyCode.Escape) || (pad!=null && pad.startButton.wasPressedThisFrame);
            if(page==Page.Farewell) { TickFarewell(pad,keyboard,escape); return; }
            if(page==Page.Release)
            {
                TickDive(escape || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
                    (keyboard!=null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)) ||
                    (pad!=null && pad.buttonSouth.wasPressedThisFrame));
                return;
            }
            if(page==Page.Tower) { TickEastBell(escape,pad); return; }
            if(page==Page.Entrance) { TickEntrance(pad,keyboard,escape); return; }
            if(page==Page.Defeat) DefeatHints();
            if(page==Page.Skills) RefreshBookHints();
            if(flourish) TickFlourish();
            if((page==Page.Ocean || page==Page.Rescue || page==Page.Revels ||
                page==Page.LanternShip || page==Page.Campsite) && PauseActivity(pad,keyboard,escape)) return;
            if(activityWater)
            {
                activityClock+=Mathf.Min(Time.unscaledDeltaTime,.08f);
                activityWater.SetFloat("_ActivityTime",activityClock);
            }
            if(page==Page.Ocean) { TickOcean(escape,pad); return; }
            if(page==Page.Rescue) { TickRescue(escape,pad); return; }
            if(page==Page.Revels) { TickRevels(escape,pad); return; }
            if(page==Page.LanternShip) { TickShip(escape,pad); return; }
            if(page==Page.Campsite) { WalkCamp(escape,pad);return; }
            bool journal=(keyboard!=null && keyboard.tabKey.wasPressedThisFrame) || Input.GetKeyDown(KeyCode.Tab);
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
                if(game.InBeginning)
                {
                    if (game.World.Yard.CanLeave && HarborSettings.Interact) Show(Morning,game.FinishBeginning);
                    else if (game.Progress.lesson == OpeningLesson.Drink) SupplyInput(pad);
                    return;
                }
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
                if(SupplyInput(pad)) return;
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
            if(page==Page.Pause && HandlePauseShortcuts(journal,level)) return;
            if(page==Page.Settings && Listen(escape || (pad!=null && pad.buttonEast.wasPressedThisFrame))) return;
            if(escape || (journal && (page==Page.Journal || page==Page.Quests)) || (level && page==Page.Level) ||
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
            else if(page==Page.Main)
            {
                var dir=MenuStep(pad,keyboard);
                if(dir!=Vector2.zero) Select(focus+(dir.y<0 || dir.x>0 ? 1 : -1));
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
            if(((page==Page.Waylight || fishingNeedle) && !HarborSettings.UsingPad && HarborSettings.Interact) ||
                (keyboard!=null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)) ||
                Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
                (pad!=null && pad.buttonSouth.wasPressedThisFrame)) buttons[focus].onClick.Invoke();
        }

        readonly Image[] loadingLights = new Image[3];
        string loadingDestination;
        internal bool ShowingPassage => page==Page.Loading && loadingDestination!=null;

        void AnimatePassage()
        {
            // Exploration and trial scenes load with gameplay paused.
            for (int i=0;i<loadingLights.Length;i++)
            {
                float glow=.5f+.5f*Mathf.Cos(Time.unscaledTime*6f-i*1.3f);
                loadingLights[i].color=Color.Lerp(Hex(0x715436),Gold,glow);
                loadingLights[i].rectTransform.localScale=Vector3.one*(.78f+.32f*glow);
            }
        }

        internal void Loading(string name)
        {
            // Walking through a gate starts this screen during the existing fade.
            name=HarborPlaces.Name(name);
            if (ShowingPassage && loadingDestination==name) return;
            Begin(Page.Loading);
            if(HarborPlaces.IsArena(name))
            {
                if(UIFade.Instance) UIFade.Instance.ClearImmediate();
                var banner=Panel(root,0,247,430,62,Hex(0x08112b,.90f)).transform;
                Panel(banner,0,-30,430,2,Gold);
                Label(banner,name,0,1,410,52,28,Cream,TextAnchor.MiddleCenter,true);
                return;
            }
            var art=HarborPlaces.LoadingArt(name);
            Backdrop(HarborArt.Passage(art));
            var motion=Box(root,"Loading motion",0,0,1280,720).gameObject.AddComponent<HarborLoadingMotion>();
            motion.raycastTarget=false;
            motion.illustration=art;
            const int caption=-270, indicator=caption-48;
            Panel(root,0,caption,1080,180,Hex(0x060d24,.65f),BossArt.SoftDisc);
            Label(root,name,0,caption,960,58,36,Cream,TextAnchor.MiddleCenter,true);
            Panel(root,-140,indicator,112,2,Hex(0xab8050));
            Panel(root,140,indicator,112,2,Hex(0xab8050));
            Label(root,"Loading",-24,indicator+1,95,36,19,Gold);
            for (int i=0;i<loadingLights.Length;i++)
            {
                var light=Panel(root,27+i*15,indicator,6,6,Gold);
                light.rectTransform.localRotation=Quaternion.Euler(0,0,45);
                loadingLights[i]=light;
            }
            loadingDestination=name;
            AnimatePassage();
        }

        void Confirm(string title,string message,string yes,Action agree,Action cancel)
        {
            Begin(Page.Confirm,cancel);
            var frame=Frame(root,0,0,560,285);
            Label(frame,title,0,79,490,50,29,Gold,TextAnchor.MiddleCenter,true);
            Label(frame,message,0,8,506,90,message.Split('\n').Length>2 ? 17 : 20,Cream);
            ActionButton(frame,"Cancel",-111,-82,204,cancel);
            ActionButton(frame,yes,111,-82,204,agree,true);
            Select(0);
        }

        internal void Play()
        {
            if(game.World) game.World.EndActivity();
            pauseSelection=0;
            leaveTales=null;
            Begin(Page.Play);
            var world=game.World;
            BuildVitals();
            if (game.InBeginning) { BuildBeginning(); UpdateHud(); return; }
            bool hasBossHud = game.InArena || (game.ActiveInlandBoss != null && !game.ActiveInlandBoss.IsDefeated);
            if(game.Party) game.Party.CancelAid();
            prompt=BottomText(160,448,40,18,Cream);
            prompt.transform.parent.gameObject.SetActive(false);
            if(!hasBossHud)
            {
                objective=HudText(0,315,498,44,17,Cream);
                objective.transform.parent.gameObject.SetActive(false);
            }
            ResetBattleHud();
            // The knight can already be winding up again while a counter is
            // available. Reuse the hidden cue's row instead of covering his arms.
            counterPrompt=HudText(0,world && world.AtLastFerry ? BossCueY : 105,348,38,21,Gold);
            counterTimer=MeterStrip(counterPrompt.transform.parent, -17, 336, 3, Gold);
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
        bool raisedPrompts;

        void UpdateHud()
        {
            UpdateVitals();
            if (game.InBeginning) { UpdateBeginning(); UpdateBattleRewards(); return; }
            if(game.Area<0) UpdateFieldCompass(); else UpdateCompass();
            UpdateJourneyHud();
            ShowLevelReady();
            var world=game.World;
            bool counter=!HarborWorld.Solo && drill==0 && HeroDefense.Instance && HeroDefense.Instance.CounterReady;
            // Both prompts use the same space at the ferry. A new strike
            // takes priority over the unspent counter from the last one.
            if(counter && HarborSettings.ShowHints && world && world.RoomBoss && world.RoomBoss.KnightUrgentCue)
                counter=false;
            if(counter && world && world.RoomBoss && world.RoomBoss.IsBellmaw && !world.RoomBoss.CanAnswerWatch)
                counter=false;
            counterPrompt.transform.parent.gameObject.SetActive(counter);
            if(counter)
            {
                counterPrompt.text="[ "+HarborSettings.AttackHint+" ]    Counter now!";
                counterTimer.sizeDelta=new Vector2(336*HeroDefense.Instance.CounterFraction,3);
            }
            if(toast) toast.transform.parent.gameObject.SetActive(Time.unscaledTime<toastEnd);
            // Leave room around the hero when a field camera is clamped to the south edge.
            if(toast && prompt && (game.Area<0 || (world && world.AtLastFerry)) && PlayerController.Instance && Camera.main)
            {
                float y=Camera.main.WorldToViewportPoint(PlayerController.Instance.transform.position).y;
                if(y<.39f) raisedPrompts=true;
                else if(y>.46f) raisedPrompts=false;
                float bottom=raisedPrompts ? root.rect.height-252 : 160;
                ((RectTransform)prompt.transform.parent).anchoredPosition=new Vector2(0,bottom);
                ((RectTransform)toast.transform.parent).anchoredPosition=new Vector2(0,bottom+48);
            }
            string aid=null;
            if(game.Party)
            {
                if(!HarborWorld.Solo && (!world || world.Nearby<0) && !counter && drill==0 && !PracticingCombat)
                    aid=game.Party.AidPrompt();
                else game.Party.CancelAid();
            }
            if(aid!=null)
            {
                shownNearby=-1;
                prompt.transform.parent.gameObject.SetActive(true);
                prompt.text=aid;
            }
            else if(prompt)
            {
                int near=world ? world.Nearby : -1;
                bool canInteract = near>=0 && drill==0 && !PracticingCombat;
                string road = !canInteract && world && !counter && drill == 0 && HarborSettings.ShowHints &&
                    !arrivalCard && !game.FightingBoss ? world.RoadAhead() : null;
                prompt.transform.parent.gameObject.SetActive(canInteract || road != null);
                if (road != null)
                {
                    shownNearby = -1;
                    prompt.text = road;
                }
                if(canInteract && (near==640 || near!=shownNearby || HarborSettings.UsingPad!=shownPad ||
                    HarborSettings.PlayStation!=shownPS || shownObjective!=game.Objective))
                {
                    shownNearby=near; shownPad=HarborSettings.UsingPad; shownPS=HarborSettings.PlayStation; shownObjective=game.Objective;
                    string action=NearbyAction(near);
                    prompt.text="[ "+HarborSettings.UseHint+" ]    "+action;
                }
            }
            if(objective)
            {
                bool show = HarborSettings.ShowHints && !PracticingCombat && (world || game.Area>=0) && !(world && world.RoomBoss);
                objective.transform.parent.gameObject.SetActive(show && !AtNorthTrail(Screen.width * 9 < Screen.height * 15 ? 3.3f : 1.7f));
                if(show) objective.text=CurrentGoal(world);
            }
            UpdateBossHud(world, counter);
            UpdateBattleRewards();
        }

        internal void PlayChime()
        {
            if (sound) sound.PlayOneShot(BossArt.Synth("chime"), .45f);
        }

        internal void Notify(string message)
        {
            if(!toast || (message==game.Objective && objective && HarborSettings.ShowHints)) return;
            if(wishHint) wishHint.transform.parent.gameObject.SetActive(false);
            toast.text=message;
            toastEnd=Time.unscaledTime+3;
            toast.transform.parent.gameObject.SetActive(true);
        }

        internal void ShowWish(string message, string hint, bool paired)
        {
            if (paired && fieldPinKey==WishPin) fieldPinKey=fieldPinLabel=null;
            if (!toast) return;
            Notify(message);
            if (!wishHint)
            {
                var strip=Panel(toast.transform.parent,0,35,620,30,Hex(0x0c122a,.91f));
                wishHint=Label(strip.transform,"",0,0,600,28,16,Gold,TextAnchor.MiddleCenter,true);
            }
            wishHint.text=hint+(paired ? "     /     Journal   >   Errands" :
                "     /     [ "+HarborSettings.MapHint+" ]  Pin on map");
            wishHint.transform.parent.gameObject.SetActive(true);
            toastEnd=Time.unscaledTime+5;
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
            if (!companion) HarborGaze.Portrait(image,extra ? person : HarborGaze.Citizen(talkId),lines[line]);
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
                text=companion ? CandidateAction(compId) :
                    guest ? "Goodbye" : extra ? LocalAction(person) :
                    talkId==3 && p.NeedsPip?"Watch the bay":
                    talkId==0 && p.stage==0 && !p.NeedsPip?"Accept charter":
                    talkId==0 && p.stage==3?"Light the beacon":
                    talkId==0 && p.stage==4?(p.journey?"Take the mail":"Take inland charter"):
                    talkId==0 && p.WatchOffer?"Take the watch":
                    talkId==0 && p.OnWatch?"Understood":
                    talkId==0 && p.stage==5 && p.AllInlandCleared?(p.journey?"Join Pip":"Claim champion crest"):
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

        internal void Won(int index,int gold,int xp,string gear,(int parts,int cores,int shards,int dust) loot)
        {
            Action go=()=>game.Travel(HarborWorld.Names[0]);
            Begin(Page.Victory,go);
            var card=Frame(root,0,0,738,416);
            Label(card,index==0?"Kiln Warden defeated":"Tide Oracle defeated",0,141,630,60,35,Gold,TextAnchor.MiddleCenter,true);
            string reward = gold == 0 ? "Rematch" : "+" + gold + " gold";
            if (xp > 0) reward += "    /    +" + xp + " XP";
            Label(card,reward+"    /    Game saved",0,94,640,34,21,Mint);
            string part=HarborArmory.Materials[index==0 ? HarborArmory.Spark : HarborArmory.Spirit];
            string Amount(int added) => added>0 ? " +"+added : " (full)";
            Label(card,part+Amount(loot.parts)+"     Boss core"+Amount(loot.cores)+"     Cinder shard"+Amount(loot.shards)+
                "     Skill dust"+Amount(loot.dust),0,56,650,30,17,Cream);
            if (gear!=null) Label(card,"Unlocked   /   "+gear,0,23,640,29,19,Gold,TextAnchor.MiddleCenter,true);
            Panel(card,0,-3,646,2,Edge);
            bool lens=game.Progress.NeedsLens;
            string next=lens ? "Pip cups the flame in his glove. The beacon lens is cracked.\nSail to Bell Ruins and take the west arch to Fen's workshop." :
                index==1 && gold>0 && game.Progress.journey ? "The last of the salt slips off the glass.\nBring the clear lens to Captain Mara in Bell Square." :
                HarborPlaces.Goal(HarborWorld.Names[0],0,game.Progress,game.Bag);
            Label(card,next,0,-57,660,86,20,Cream);
            bool sail=lens && HarborPlaces.CanLoad(HarborPlaces.BellRuins);
            ActionButton(card,"Return to Cinderport",sail ? -166 : 0,-141,314,go,!sail);
            if (sail)
                ActionButton(card,"Sail to Bell Ruins",166,-141,314,()=>game.Sail(HarborPlaces.BellRuins),true);
            Select(sail ? 1 : 0);
        }
    }
}
