using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        int shownNearby;
        internal void RefreshNearby() => shownNearby=-1;
        string shownObjective;
        bool shownPad, shownPS;
        TMP_Text introTip;
        bool showIntro;
        CanvasGroup arrivalCard;
        float arrivedAt;
        int drill, startRolls, startCounters;
        float held, impactAt;
        TMP_Text exercise;
        RectTransform training;
        Image beat;

        RectTransform basics;
        TMP_Text basicsTitle, basicsAction, basicsDetail;
        Image basicsMeter;
        int initialAttacks, initialRolls;
        float practiced;
        internal bool BasicsActive => basics && game.Progress.basicsStep!=0 && drill==0;
        internal bool PracticingCombat => BasicsActive && game.Progress.basicsStep>=2;

        void BuildBasics()
        {
            basics=null;
            if(game.Progress.basicsStep==0 || !game.World || game.InArena || game.World.InDepth) return;
            basics=Panel(root,0,207,510,118,Hex(0x0b142b,.95f)).rectTransform;
            basicsTitle=Label(basics,"",0,36,480,26,16,Gold,TextAnchor.MiddleCenter,true);
            basicsAction=Label(basics,"",0,5,482,34,23,Cream,TextAnchor.MiddleCenter,true);
            basicsDetail=Label(basics,"",0,-28,488,28,16,Mint);
            Panel(basics,0,-53,492,5,Edge);
            basicsMeter=Panel(basics,0,-53,492,5,Mint);
            basicsMeter.rectTransform.pivot=new Vector2(0,.5f);
            basicsMeter.rectTransform.anchoredPosition=new Vector2(-246,-53);
            ResetBasicsInput();
        }

        void ResetBasicsInput()
        {
            practiced=0;
            initialAttacks=ActiveWeapon.Instance ? ActiveWeapon.Instance.AttacksStarted : 0;
            initialRolls=HeroDefense.Instance ? HeroDefense.Instance.Rolls : 0;
        }

        void UpdateBasics()
        {
            if(!basics) return;
            var p=game.Progress;
            bool visible=p.basicsStep!=0 && drill==0;
            basics.gameObject.SetActive(visible);
            if(!visible) return;
            var hero=PlayerController.Instance;
            var defense=HeroDefense.Instance;
            var weapon=ActiveWeapon.Instance;
            bool ready=hero && defense && weapon && !HarborGame.Blocked;
            bool pad=HarborSettings.UsingPad;
            bool complete=false;
            float progress=0;
            basicsTitle.text="BASICS     "+p.basicsStep+" / 4";
            switch(p.basicsStep)
            {
                case 1:
                    basicsAction.text="[ "+HarborSettings.MoveHint+" ]    Move around";
                    string pauseKey=pad ? (HarborSettings.PlayStation ? "Options" : "Menu") : "Esc";
                    basicsDetail.text="[ "+HarborSettings.UseHint+" ] Gather / talk     [ "+pauseKey+" ] Pause / skip";
                    if(ready && hero.MoveIntent.sqrMagnitude>.01f) practiced+=Time.deltaTime;
                    progress=practiced/.35f;
                    complete=progress>=1;
                    break;
                case 2:
                    basicsAction.text=pad ? "[ "+HarborSettings.AttackHint+" ]  Light     [ "+HarborSettings.HeavyHint+" ]  Heavy" :
                        "[ "+HarborSettings.AttackHint+" ]    Attack";
                    basicsDetail.text="[ "+HarborSettings.LockHint+" ] Lock target   /   "+
                        (pad ? "Flick right stick to switch." : "Aim freely with the mouse.");
                    complete=ready && weapon.AttacksStarted!=initialAttacks;
                    break;
                case 3:
                    basicsAction.text="Hold [ "+HarborSettings.GuardButtons+" ]    Guard";
                    basicsDetail.text="Hits drain stamina. At zero you stagger. Release to recover.";
                    practiced=ready && defense.Guarding ? practiced+Time.deltaTime : 0;
                    progress=practiced/.55f;
                    complete=progress>=1;
                    break;
                case 4:
                    basicsAction.text="[ "+HarborSettings.RollHint+" ]    Roll    /    "+Stamina.RollCost+" stamina";
                    basicsDetail.text="Roll just before impact to recover stamina and gain Fury.";
                    complete=ready && defense.Rolls!=initialRolls;
                    break;
            }
            basicsMeter.rectTransform.sizeDelta=new Vector2(123*(p.basicsStep-1+Mathf.Clamp01(progress)),5);
            if(!complete) return;
            p.basicsStep=(p.basicsStep+1)%5;
            ResetBasicsInput();
            PlayChime();
            if(p.basicsStep==0)
            {
                basics.gameObject.SetActive(false);
                Notify("Perfect guard? Press [ "+HarborSettings.AttackHint+" ] to counter. Try a practice post.");
                game.Save();
            }
        }

        // The camera stops at the tree line. Keep both panels clear of the
        // traveler while walking out from under the canopy or resuming there.
        bool AtNorthTrail(float depth)
        {
            if (game.SceneName != HarborGame.Home || !game.World || !PlayerController.Instance) return false;
            Vector2 delta = (Vector2)PlayerController.Instance.transform.position - game.World.NorthTrail;
            return Mathf.Abs(delta.x) < 5f && delta.y > -depth;
        }

        internal void Arrived()
        {
            if(page!=Page.Play || game.InArena || game.InBeginning || !game.World || !HarborSettings.ShowHints) return;
            nextChat=Mathf.Max(nextChat,Time.time+8);
            var p=game.Progress;
            if (basics && p.basicsStep!=0) return;
            string tip;
            if (arrivalCard) Destroy(arrivalCard.gameObject);
            bool indoors=game.World.Inside;
            int recipient=HarborPeople.MailHere(game.SceneName,p);
            if (indoors) { toastEnd=0; return; }
            else if (p.NeedsSupplies && game.SceneName==HarborGame.Home)
            {
                string move=HarborSettings.UsingPad?"Left stick":
                    HarborSettings.KeyName(0)+HarborSettings.KeyName(2)+HarborSettings.KeyName(1)+HarborSettings.KeyName(3);
                tip=move+"   Move     /     "+HarborSettings.UseHint+"   Gather and talk";
            }
            else if (p.NeedsChart && game.SceneName==HarborPeople.Crossing)
                tip=HarborSettings.RollHint+"   Roll     /     Follow the gold diamond";
            else if (p.NeedsPip && game.Area==0)
                tip="East to Pip. Stop at a signpost for return trips.";
            else if (recipient>=0)
                tip="Optional mail   /   Take a letter to "+HarborPeople.Name(recipient)+".";
            else if (game.Area==0 && p.SupperDue && !p.SupperSolved) tip="A ship with no crew is moored at South Pier.";
            else if (game.Area==0 && p.stage>=HarborProgress.Shrine && (p.rescueFlags&1)==0) tip="An alarm is ringing at Tidewatch.";
            else if (game.Area==0 && (p.revelFlags&2)==0) tip="Lanterns are gathering in Bell Square.";
            else if (game.Area>=3) tip=HarborSettings.GuardHint+"   Guard     /     "+HarborSettings.AttackHint+"   Attack";
            else if (p.NeedsLens && game.SceneName==HarborPeople.Ruins) tip="Through the west arch to Chapel Yard";
            else if (game.SceneName==HarborPlaces.OldCrossing)
                tip=game.OathbladeWaiting ? "The candle boat leads back to the knight's sword." : p.Replied(4) ? "Linn's thread hangs just north of the ferry." :
                    p.knightFreed ? "Head east to Spider Den, or rest at the ferry waylight." :
                    "Spider Den lies east. A candle floats west of the ferry.";
            else if (p.stage==HarborProgress.Inland) tip="Roads open " + p.InlandCount + " / 5   /   Rest & shop at watch outposts";
            else tip=HarborSettings.MapHint+"   Map     /     "+(HarborSettings.UsingPad?"Start   Menu":"Tab   Journal");
            bool north = AtNorthTrail(3.7f);
            if (north && p.NeedsSupplies) tip="Gather wood for Orin by the pond.";
            var camera = Camera.main;
            bool high = camera && PlayerController.Instance &&
                camera.WorldToViewportPoint(PlayerController.Instance.transform.position).y > .66f;
            var box=Panel(root,0,north || high ? -103 : 205,466,90,Hex(0x0b142b,.87f)).rectTransform;
            arrivalCard=box.gameObject.AddComponent<CanvasGroup>();
            string title = HarborPlaces.Name(game.SceneName);
            bool crossing = !string.IsNullOrEmpty(game.ArrivedFrom) && game.ArrivedFrom != title;
            if (crossing) title = game.ArrivedFrom + "  >  " + title;
            Label(box,title,0,16,435,44,crossing ? 19 : 25,Gold,TextAnchor.MiddleCenter,true);
            Label(box,tip,0,-20,441,31,17,Cream);
            arrivedAt=Time.time;
        }

        void BuildJourneyHud()
        {
            BuildBasics();
            shownNearby=-1;
            shownObjective=null;
            arrivalCard=null;
            introTip=exercise=null;
            if (!game.World || game.InArena) return;
            if (HarborSettings.ShowHints && (game.Progress.NeedsChart || game.Progress.NeedsPip))
            {
                introTip=BottomText(118,495,28,16,Grey);
                introTip.transform.parent.gameObject.SetActive(false);
            }
            if(!game.World.PracticePost) return;
            training=Panel(root,0,169,558,80,Hex(0x0b142b,.94f)).rectTransform;
            exercise=Label(training,"",0,11,516,41,19,Cream,TextAnchor.MiddleCenter,true);
            Panel(training,0,-20,490,9,Edge);
            beat=Panel(training,0,-20,490,9,Mint);
            beat.rectTransform.pivot=new Vector2(0,.5f);
            beat.rectTransform.anchoredPosition=new Vector2(-245,-20);
            training.gameObject.SetActive(false);
        }

        void UpdateJourneyHud()
        {
            UpdateBasics();
            RoadConversation();
            if (arrivalCard)
            {
                float t=Time.time-arrivedAt;
                arrivalCard.alpha=Mathf.Clamp01((4.8f-t)*1.6f);
                if(t>=4.8f) { Destroy(arrivalCard.gameObject); arrivalCard=null; }
            }
            if (introTip)
            {
                var p=game.Progress;
                bool letter=p.mended && p.NeedsLetter;
                bool road=p.letter && p.NeedsChart && game.SceneName==HarborGame.Home;
                bool lesson=p.NeedsChart && game.SceneName==HarborPeople.Crossing && game.Bag.ore>=2;
                showIntro=drill==0 && !BasicsActive && (letter || road || lesson);
                if(showIntro)
                {
                    string bag=HarborSettings.UsingPad || !HarborSettings.HasBagKey ? "Menu" : "B";
                    introTip.text=letter ? bag+"    Backpack     /     Drink or brew a tonic" :
                        road ? "Walk around the hedge.   "+HarborSettings.MapHint+"   Map" :
                        "Optional    /    Try the practice post east of Nessa";
                }
            }
            if (drill!=0) DrillStep();
        }

        // Equipment selection finishes in Update after the journey HUD.
        void LateUpdate()
        {
            if (page==Page.Play && introTip)
                introTip.transform.parent.gameObject.SetActive(showIntro && !SkillCooldownUI.TipShown);
        }

        string NearbyAction(int id)
        {
            var p=game.Progress;
            if(HarborWorld.IsHarborEvent(id)) return HarborWorld.EventNames[id-HarborWorld.EventBase];
            if(HarborCampWorld.IsSite(id)) return HarborCampWorld.SiteLabel(id);
            if(game.World.IsRebirth(id)) return game.World.RebirthLabel(id);
            if(game.World.IsCrossingAction(id)) return game.World.CrossingLabel(id);
            if(HarborWorld.IsBriarStop(id)) return HarborWorld.BriarStopLabel(id);
            if(HarborWorld.IsWishLight(id)) return HarborWorld.WishLightLabel(id);
            if(id==HarborWorld.InspectEcho) return game.World.EchoLabel;
            if(id==HarborWorld.RoadAction) return game.World.RoadLabel;
            if(id==HarborWorld.TakeBlade) return "Take the Oathblade";
            if(id==HarborWorld.CandleBoat) return game.OathbladeWaiting ? "Return for the Oathblade" : p.knightFreed ? "Read the note" : "Challenge the knight    /    Counters only";
            if(HarborWorld.HiddenAction(id)) return game.World.HiddenLabel(id);
            if(id==HarborWorld.CampfireId) return "Enter camp";
            if(HarborWorld.IsCoastAction(id)) return game.World.CoastLabel(id);
            if(HarborWorld.IsFrontier(id)) return game.World.FrontierLabel(id);
            if(HarborWorld.IsDepth(id)) return game.World.DepthLabel(id);
            if(game.World.IsSeasonAction(id)) return game.World.SeasonLabel(id);
            if(HarborWorld.IsExpedition(id)) return game.World.ExpeditionLabel(id);
            if(HarborWorld.WorkshopGuest(id)) return "Talk to "+HarborWorld.WorkshopGuests[id-HarborWorld.WorkshopBase].name;
            if(id==HarborWorld.ArchiveDoor) return "Inspect the loose page";
            if(id==HarborWorld.ThreadBell) return p.Replied(4) ? "Ring Linn's bell" : "Tug the silk";
            if(id==HarborWorld.Outpost) return game.AtLevelCap ? "Watch Outpost    /    Rest & shop" : "Watch Outpost    /    Rest, shop & level up";
            if(id==HarborWorld.CrossingPortal) return "Old Crossing Gate    /    Travel to Old Crossing";
            var light=game.World.LightFor(id);
            if(light!=null && light.portal) return "Waylight    /    "+light.portal.Destination;
            if(light!=null)
                return game.LevelReady ? "Waylight    /    Level up ready" : "Waylight    /    Rest & travel";
            if(HarborWorld.IsGather(id)) return game.World.GatherLabel(id);
            if(HarborCompanions.IsAction(id))
            {
                int comp = HarborCompanions.FromAction(id);
                var profile = HarborCompanions.All[comp];
                return p.Recruited(comp) ? "Talk to " + profile.name + "   /   Bring along" :
                    p.ReadyToJoin(comp) ? "Invite "+profile.name+" to the party" : "Talk to "+profile.name;
            }
            if(HarborPeople.Local(id))
            {
                int resident=id-HarborPeople.First;
                return (HarborMail.Pending(p,resident)>=0?"Deliver letter to ":"Talk to ")+HarborPeople.Name(resident);
            }
            if(id==HarborWorld.Signpost) return "Travel to a known district";
            if(id==HarborWorld.StepOutside) return game.World.AtLastFerry ? "Return to Old Crossing" : game.World.RoomIndex==HarborWorld.ArchiveRoom ? "Return to the library" : "Step outside";
            if(id>=HarborWorld.Door && id<HarborWorld.StepOutside) return "Enter "+HarborWorld.RoomNames[id-HarborWorld.Door];
            if(id==HarborWorld.Practice) return p.trained?"Practice again":"Practice roll, guard and counter";
            if(id==HarborWorld.Treasure) return "Open chest   /   Attack to break";
            if(id==HarborWorld.Ferry && p.NeedsChart) return "Check the ferry sign";
            if(id==HarborWorld.Ferry) return game.Area==0 ? "Board the ferry" :
                p.NeedsLens && game.SceneName!=HarborPeople.Ruins ? "Sail to Bell Ruins" : "Sail to Cinderport";
            if(game.Area>=3)
            {
                if(id==0) return "Return to Cinderport";
                if(id==3) return game.World.RouteMask==3 ? "Enter "+HarborWorld.Names[game.Area-2] : "Gate sealed";
                if((game.World.RouteMask & (1<<(id-1)))!=0) return "Seal already lit";
                if(id==2 && game.World.RouteMask==0) return "Light Seal I first";
                return p.HeraldCleared((game.Area-3)*2+id-1) ? (id==1?"Light Seal I":"Light Seal II") : "Defeat the spirit first";
            }
            if(id<4) return "Talk to "+HarborLore.Name(id);
            return p.CanEnter(id-4) ? "Enter "+HarborWorld.Names[id-1] : "Gate sealed";
        }

        internal void StartDrill()
        {
            var hero=HeroDefense.Instance;
            if(!hero || !game.World || !game.World.PracticePost || !training || HarborGame.Blocked) return;
            startRolls=hero.Rolls;
            startCounters=hero.Counters;
            held=0;
            drill=1;
            training.gameObject.SetActive(true);
            Notify("Practice is harmless. Walk away or interact again to stop.");
        }

        void StopDrill()
        {
            drill=0;
            if(training) training.gameObject.SetActive(false);
        }

        void DrillStep()
        {
            var hero=HeroDefense.Instance;
            Transform post=game.World ? game.World.PracticePost : null;
            if(!hero || !post || Vector2.Distance(hero.transform.position,post.position)>5.4f)
            { StopDrill(); return; }
            if(HarborGame.Blocked) return;
            float fill=0;
            beat.color=Mint;
            if(drill==1)
            {
                exercise.text="1 / 3     Press "+HarborSettings.RollHint+" to roll away from the post.";
                if(hero.Rolls>startRolls) { drill=2; sound.PlayOneShot(tap,.37f); }
            }
            else if(drill==2)
            {
                exercise.text="2 / 3     Hold "+HarborSettings.GuardHint+" to guard.";
                held=hero.Guarding ? held+Time.deltaTime : 0;
                fill=held/.48f;
                if(fill>=1) { drill=3; impactAt=Time.time+2.3f; sound.PlayOneShot(tap,.37f); }
            }
            else
            {
                if(hero.Counters>startCounters)
                {
                    bool first=!game.Progress.trained;
                    game.Progress.trained=true;
                    int xp=first ? game.Growth.Earn(20) : 0;
                    StopDrill();
                    sound.PlayOneShot(BossArt.Synth("chime"),.52f);
                    game.Save();
                    Notify(xp>0 ? "Training complete!   +20 XP" : "Training complete!");
                    return;
                }
                // The wooden post offers a timed guard without calling TakeDamage.
                // Only a press in the real perfect-guard window opens a counter.
                float left=impactAt-Time.time;
                if (left<=0)
                {
                    if (!hero.Rolling && !hero.Countering && !hero.CounterReady)
                        hero.Absorb(1,post,out _);
                    if (!hero.CounterReady) sound.PlayOneShot(BossArt.Synth("thud"),.3f);
                    impactAt=Time.time+2.3f;
                    left=2.3f;
                }
                fill=1-left/2.3f;
                beat.color=left<=HeroDefense.PerfectWindow ? Gold : Mint;
                exercise.text=hero.CounterReady ? "3 / 3     Perfect! Press "+HarborSettings.AttackHint+" now to counter." :
                    "3 / 3     Release, then tap "+HarborSettings.GuardHint+" when the bar turns gold.";
                if (hero.CounterReady) { fill=1; beat.color=Gold; }
            }
            beat.rectTransform.sizeDelta=new Vector2(490*Mathf.Clamp01(fill),9);
        }
    }
}
