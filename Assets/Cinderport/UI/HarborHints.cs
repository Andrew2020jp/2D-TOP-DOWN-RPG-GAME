using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        int shownNearby;
        string shownObjective;
        bool shownPad;
        TMP_Text introTip;
        bool showIntro;
        CanvasGroup arrivalCard;
        float arrivedAt;
        int drill, startRolls, startCounters;
        float held, impactAt;
        TMP_Text exercise;
        RectTransform training;
        Image beat;

        internal void Arrived()
        {
            if(page!=Page.Play || game.InArena || !game.World || !HarborSettings.ShowHints) return;
            var p=game.Progress;
            string tip;
            if (arrivalCard) Destroy(arrivalCard.gameObject);
            bool indoors=game.World.Inside;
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
            else if (game.Area>=3) tip=HarborSettings.GuardHint+"   Guard     /     "+HarborSettings.AttackHint+"   Attack";
            else if (p.NeedsLens && game.SceneName==HarborPeople.Ruins) tip="Through the west arch to Chapel Yard";
            else if (game.SceneName==HarborPlaces.OldCrossing)
                tip=p.Replied(4) ? "Linn's thread hangs just north of the ferry." :
                    "Head east to Spider Den, or rest at the ferry waylight.";
            else if (p.stage==HarborProgress.Inland) tip="Inland relics " + p.InlandCount + " / 5   /   Rest & shop at watch outposts";
            else tip=HarborSettings.MapHint+"   Map     /     "+(HarborSettings.UsingPad?"Start   Menu":"Tab   Journal");
            var box=Panel(root,0,205,466,90,Hex(0x0b142b,.87f)).rectTransform;
            arrivalCard=box.gameObject.AddComponent<CanvasGroup>();
            Label(box,HarborPlaces.Name(game.SceneName),0,16,435,44,25,Gold,TextAnchor.MiddleCenter,true);
            Label(box,tip,0,-20,441,31,17,Cream);
            arrivedAt=Time.time;
        }

        void BuildJourneyHud()
        {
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
                bool learn=game.LevelReady && p.NeedsPip && game.SceneName==HarborPeople.Crossing;
                showIntro=drill==0 && (letter || road || lesson || learn);
                if(showIntro)
                {
                    string bag=HarborSettings.UsingPad || !HarborSettings.HasBagKey ? "Menu" : "B";
                    introTip.text=letter ? bag+"    Backpack     /     Drink or brew a tonic" :
                        road ? "Walk around the hedge.   "+HarborSettings.MapHint+"   Map" :
                        lesson ? "Optional    /    Try the practice post east of Nessa" : "Level up at the waylight by the northeast ferry";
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
            if(id==HarborWorld.ThreadBell) return p.Replied(4) ? "Ring Linn's bell" : "Tug the silk";
            if(id==HarborWorld.Outpost) return game.AtLevelCap ? "Watch Outpost    /    Rest & shop" : "Watch Outpost    /    Rest, shop & level up";
            if(id==HarborWorld.CrossingPortal) return "Old Crossing Gate    /    Travel to Old Crossing";
            if(game.World.LightFor(id)!=null) return game.AtLevelCap ? "Waylight    /    Rest & travel" : "Waylight    /    Rest, travel or level up";
            if(HarborWorld.IsGather(id)) return game.World.GatherLabel(id);
            if(HarborCompanions.IsAction(id))
            {
                int comp = HarborCompanions.FromAction(id);
                var profile = HarborCompanions.All[comp];
                return p.Recruited(comp) ? "Talk to " + profile.name + "   /   Bring along" :
                    "Talk to " + profile.name + "   /   Invite companion";
            }
            if(HarborPeople.Local(id))
            {
                int resident=id-HarborPeople.First;
                return (HarborMail.Pending(p,resident)>=0?"Deliver letter to ":"Talk to ")+HarborPeople.Name(resident);
            }
            if(id==HarborWorld.Signpost) return "Travel to a known district";
            if(id==HarborWorld.StepOutside) return "Step outside";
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
                beat.color=left<=.2f ? Gold : Mint;
                exercise.text=hero.CounterReady ? "3 / 3     Perfect! Press "+HarborSettings.AttackHint+" now to counter." :
                    "3 / 3     Release, then tap "+HarborSettings.GuardHint+" when the bar turns gold.";
                if (hero.CounterReady) { fill=1; beat.color=Gold; }
            }
            beat.rectTransform.sizeDelta=new Vector2(490*Mathf.Clamp01(fill),9);
        }
    }
}
