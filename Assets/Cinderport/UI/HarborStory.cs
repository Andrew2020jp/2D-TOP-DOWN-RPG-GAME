using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        enum Signal { None, Goodnight, Distress, Home }
        readonly struct Shot
        {
            internal readonly string art, title, copy;
            internal readonly Signal signal;
            internal Shot(string image,string chapter,string text,Signal signal=Signal.None)
            {
                art=image; title=chapter; copy=text; this.signal=signal;
            }
        }

        static readonly Shot[] Morning = {
            new Shot("Woodland","CHAPTER 1.1   /   LANTERN WOOD",
                "On Lantern Night, every boat carries a wish to the sea. Orin's old ferry needs two planks before it can carry yours.")
        };
        static readonly Shot[] Opening = {
            new Shot("Harbor","CHAPTER 1.2   /   THE LAST CROSSING",
                "Two flashes from the lighthouse. Two from the Gull. Every evening, Pip and Mum say goodnight across the bay.",Signal.Goodnight),
            new Shot("Sundown","CHAPTER 1.2   /   THE NIGHT OF THE STORM",
                "A gale tears through the lanterns. The tower goes dark. Out beyond the reef, the ship calls once. Pip waits for a second flash.",Signal.Distress)
        };
        static readonly Shot[] Dispatch = {
            new Shot("Dispatch","CHAPTER 1.1   /   PIP'S LETTER",
                "\"Come to the quay for Lantern Night. When Mum's ship flashes twice, we'll ring this bell together. Love, Pip.\"")
        };
        static readonly Shot[] BeaconRelit = {
            new Shot("Harbor","CHAPTER 1.4   /   LIGHTHOUSE WATCH",
                "The new lens turns. Pip rings the little bell twice. Far out on the black water, a light blinks back.",Signal.Home),
            new Shot("Daybreak","CHAPTER 1.4   /   THE GULL",
                "Two flashes. Then two more, just for luck. By the time the ropes are tied, Pip is already in Mum's arms.")
        };
        // Chapter 1.5: Captain Mara's inland charter.
        static readonly Shot[] InlandCharter = {
            new Shot("Harbor","CHAPTER 1.5   /   THE INLAND CHARTER",
                "Pip and Mum spread the Gull's mail out on the quay to dry. Five envelopes lie apart. Every one is stamped ROAD CLOSED."),
            new Shot("Woodland","CHAPTER 1.5   /   THE RETURN ADDRESS",
                "On the first, in Bea's round hand, is a drawing of a duck. I know that duck. I patched the hole its foot made in Orin's ferry."),
            new Shot("Dispatch","CHAPTER 1.5   /   A SIXTH ENVELOPE",
                "A sixth envelope sticks to the table. Snow slips out. Pip holds it up. 'Is this your writing?' The date is tomorrow."),
            new Shot("Sundown","CHAPTER 1.5   /   THE INLAND ROADS",
                "Mara points to the five lamps above her door. 'One for each road. Each relic you bring back lights one. Take the mail if you're going that way.'")
        };
        // Optional journal memory after returning the five relics.
        static readonly Shot[] OldRoadsRestored = {
            new Shot("Harbor","CHAPTER 1.6   /   THE OLD ROADS RESTORED",
                "Mara uses the crown to hold a stack of ferry tickets down. The glass heart catches the sun. A red spot runs across the desk."),
            new Shot("Woodland","CHAPTER 1.6   /   THE INLAND ROADS",
                "There's a queue at the post window again. A man with ink on his cuffs is trying to fit a pair of boots into an envelope."),
            new Shot("Sundown","CHAPTER 1.6   /   SEVEN LIGHTS",
                "The five lamps and the two beacons cast seven long shadows. Pip counts them twice. An eighth shadow points north."),
            new Shot("Daybreak","CHAPTER 1.6   /   THE MORNING FERRY",
                "The first ferry is already full. Pip waves from the quay. He wants to know which road we should take next.")
        };
        Shot[] Homecoming()
        {
            int wish=game.Progress.wish;
            if (wish==0) return BeaconRelit;
            return new[]{BeaconRelit[0],BeaconRelit[1],new Shot("Daybreak","A PAPER BOAT   /   "+HarborPeople.Wishes[wish].ToUpperInvariant(),HarborPeople.WishAnswer(wish))};
        }

        Image curtain;
        float shotBegan;
        readonly RectTransform[] sparks = new RectTransform[28];
        int sparkCount;
        bool raining;
        HarborTitle titleScreen;

        void TitleButton(Button button,Action action,bool primary=false)
        {
            // The same scene button is reused when returning from settings.
            button.onClick.RemoveAllListeners();
            button.image.color=Color.white;
            button.GetComponent<Image>().color=primary?Hex(0xf6bd64):Hex(0x546b8b);
            button.GetComponentInChildren<TMP_Text>().color=primary?Ink:Cream;
            Register(button,action,primary);
        }

        void StartStory() => Fresh(()=>Show(Morning,()=>game.StartNew(false,true)));

        internal void Main()
        {
            lastVictory = -1;
            if (!titleScreen) titleScreen=FindObjectOfType<HarborTitle>();
            Begin(Page.Main);
            Fireflies(false);
            var save=game.LastSave;
            string info=save==null ? "A morning in Lantern Wood" :
                HarborPlaces.Name(save.scene)+"   /   Lv. "+save.growth.Level+
                "\n"+save.quest.playedSeconds/3600+"h "+save.quest.playedSeconds/60%60+"m   /   Party "+save.quest.PartySize;
            if (titleScreen)
            {
                titleScreen.gameObject.SetActive(true);
                titleScreen.Refresh(save!=null,info);
                if (save!=null) TitleButton(titleScreen.resume,()=>game.Continue(),true);
                TitleButton(titleScreen.story,StartStory,save==null);
                TitleButton(titleScreen.roam,FreeRoam);
                TitleButton(titleScreen.settings,()=>Settings(0));
                titleScreen.quit.gameObject.SetActive(false);
                TitleActions(root,-326,save==null ? -152 : -184);
                Select(0);
                return;
            }
            // Compatibility for previously built menu scenes.
            var column=Box(root,"Title",-326,0,520,640);
            Panel(column,-192,256,85,2,Gold);
            Panel(column,192,256,85,2,Gold);
            Label(column,"T H E   L A S T   C R O S S I N G",0,256,288,32,15,Cream,TextAnchor.MiddleCenter,true).enableWordWrapping=false;
            Panel(column,0,181,500,80,Color.white,Wordmark());
            float y=save==null ? 40 : 72;
            if(save!=null)
            {
                ActionButton(column,"Continue",0,y,324,()=>game.Continue(),true,54);
                y-=64;
            }
            ActionButton(column,"New story",0,y,324,StartStory,save==null,54);
            ActionButton(column,"Free roam",0,y-64,324,FreeRoam,false,54);
            ActionButton(column,"Settings",0,y-128,324,()=>Settings(0),false,54);
            TitleActions(column,0,y-192);
            Label(column,info,0,y-252,449,49,16,Cream,TextAnchor.MiddleCenter,true);
            Select(0);
        }

        void TitleActions(Transform parent,float x,float y)
        {
            bool web=Application.platform==RuntimePlatform.WebGLPlayer;
            ActionButton(parent,"Quests",web?x:x-84,y,web?324:156,()=>QuestList(0),false,54);
            if(!web) ActionButton(parent,"Quit",x+84,y,156,Application.Quit,false,54);
        }

        void QuestList(int offset)
        {
            Begin(Page.Journal,Main);
            var save=game.LastSave;
            var p=save?.quest ?? new HarborProgress { journey=true, apprentice=true, basicsStep=1 };
            var scene=save?.scene ?? HarborGame.Home;
            var goal=p.stage>=HarborProgress.Legend ? "Main story complete" :
                HarborPlaces.Goal(scene,Array.IndexOf(HarborWorld.Names,scene),p,save?.bag ?? new SupplyPack());
            var available=new System.Collections.Generic.List<int>();
            for(int i=0;i<HarborProgress.TaleCount;i++) if(p.CanTrack(i)) available.Add(i);
            var frame=Frame(root,0,0,960,614);
            var blue=Hex(0x77caff);
            Label(frame,"Quests",0,264,870,46,32,Cream,TextAnchor.MiddleLeft,true);
            Label(frame,save==null?"New story":scene,0,264,870,40,18,Cream,TextAnchor.MiddleRight);
            Label(frame,"MAIN QUEST",0,207,870,30,17,Gold,TextAnchor.MiddleLeft,true);
            Label(frame,goal,0,168,870,54,22,Gold,TextAnchor.MiddleLeft);
            Panel(frame,0,126,870,1,Edge);
            Label(frame,"SIDE QUESTS    /    CINDERPORT",0,95,870,30,17,blue,TextAnchor.MiddleLeft,true);
            const int count=5;
            for(int row=0;row<count && offset+row<available.Count;row++)
            {
                int id=available[offset+row];
                var tale=HarborTales.All[id];
                float y=46-row*54;
                Label(frame,tale.title,-256,y,358,50,19,blue,TextAnchor.MiddleLeft,true);
                Label(frame,BeatHint(tale.beats[p.TaleStep(id)]),184,y,502,50,17,blue,TextAnchor.MiddleLeft);
            }
            if(available.Count==0) Label(frame,"All harbor stories complete.",0,23,870,44,21,blue);
            ActionButton(frame,"Back",-344,-250,180,Main,true);
            if(offset>0) ActionButton(frame,"Previous",42,-250,164,()=>QuestList(offset-count));
            Label(frame,(offset/count+1)+" / "+Math.Max(1,(available.Count+count-1)/count),188,-250,108,40,18,Cream);
            if(offset+count<available.Count) ActionButton(frame,"Next",344,-250,180,()=>QuestList(offset+count));
            Select(0);
        }

        void Fresh(Action start)
        {
            if (game.LastSave==null) { start(); return; }
            Confirm("Begin again?", "This replaces your current save, including all character and story progress.",
                "Start over", start, Main);
        }

        void FreeRoam()
        {
            Begin(Page.Confirm,Main);
            var frame=Frame(root,0,0,612,418);
            Label(frame,"Free roam",0,143,518,52,34,Gold,TextAnchor.MiddleCenter,true);
            Label(frame,"Start a new hero without the prologue. Explore the original woods or land in town.",
                0,71,485,70,20,Cream);
            ActionButton(frame,"Visit Cinderport",0,-2,329,()=>Fresh(()=>game.StartNew(true)),true);
            ActionButton(frame,"Start in the forest",0,-64,329,()=>Fresh(()=>game.StartNew(false)));
            ActionButton(frame,"Back",0,-126,329,Main);
            Select(0);
        }

        void Fireflies(bool storm)
        {
            raining=storm;
            sparkCount=storm?sparks.Length:14;
            for(int i=0;i<sparkCount;i++)
            {
                var s=Panel(root,0,0,storm?1:3,storm?18+i%4*3:3,storm?Hex(0x9bd1ec,.32f):Hex(0xffe999,.79f));
                if(storm) s.transform.localRotation=Quaternion.Euler(0,0,-24);
                sparks[i]=s.rectTransform;
            }
            Drift();
        }
        void Drift()
        {
            float t=Time.unscaledTime;
            for(int i=0;i<sparkCount;i++)
            {
                float u=i*63.83f;
                float a=122*i;
                var rect=sparks[i];
                if (raining)
                {
                    float y=Mathf.Repeat(u-t*(487+21*(i%7)),778);
                    rect.anchoredPosition=new Vector2(Mathf.Repeat(a+y*.445f,1340)-670,y-389);
                }
                else
                {
                    float z=.63f+.5f*Mathf.Cos(i*11+t*1.6f);
                    rect.localScale=Vector3.one*z;
                    rect.anchoredPosition=new Vector2(Mathf.Repeat(a+t*8,1310)-655,Mathf.Repeat(u+t*7,254)-172+8*Mathf.Sin(t+i));
                }
            }
        }

        // Coordinates are relative to the fixed 1280x720 story illustration.
        // The same rhythm can be heard in the dark, then played at Old Crossing.
        Signal signal;
        Image beaconBloom, shipBloom, shipLamp, reflection;
        int sounded;

        void BeginSignal(Signal mode)
        {
            signal=mode;
            sounded=0;
            if (mode==Signal.None) return;
            bool distress=mode==Signal.Distress;
            if (!distress)
                beaconBloom=Panel(root,446,285,137,137,Color.clear,BossArt.SoftDisc);
            float x=distress ? -387 : -382;
            shipBloom=Panel(root,x,-52,84,84,Color.clear,BossArt.SoftDisc);
            shipLamp=Panel(root,x,-52,7,6,Color.clear);
            shipLamp.name="Gull signal";
            reflection=Panel(root,x,-83,13,42,Color.clear,BossArt.SoftDisc);
        }

        void SignalAt(float elapsed)
        {
            if (signal==Signal.None) return;
            // One call in the storm. On clear nights the shore and ship
            // exchange two notes. No delayed coroutines survive a page turn.
            bool distress=signal==Signal.Distress;
            float t=elapsed-.52f;
            float reply=distress ? t : t-1.66f;
            float chime=signal==Signal.Home ? t : reply;
            if (sounded<(distress ? 1 : 2) && chime>=sounded*.58f)
            {
                sound.PlayOneShot(BossArt.Synth("chime"),distress ? .45f : .29f);
                sounded++;
            }
            float Glow(float u)
            {
                if (u<0 || u>.52f) return 0;
                float arc=Mathf.Sin(u*Mathf.PI/.52f);
                return arc*arc;
            }
            float sea=Glow(reply)+(distress ? 0 : Glow(reply-.58f));
            float land=Glow(t)+Glow(t-.58f);
            if (!HarborSettings.Flashes) { sea=.4f; land=.3f; }
            if (!distress) beaconBloom.color=Hex(0xffb642,land*.91f);
            shipBloom.color=Hex(0xffb03e,sea);
            shipLamp.color=Hex(0xfffcdc,sea);
            reflection.color=Hex(0xffcf63,sea*.76f);
        }

        void AnimateTitle() => Drift();
        void AnimateStory()
        {
            Drift();
            float elapsed=Time.unscaledTime-shotBegan;
            SignalAt(elapsed);
            if(curtain && curtain.enabled)
            {
                curtain.color=Hex(0x081328,Mathf.Clamp01(1-elapsed*2.7f));
                if(elapsed>.4f) curtain.enabled=false;
            }
        }

        void Show(Shot[] shots,Action finish,int index=0)
        {
            Begin(Page.Story,finish);
            var shot=shots[index];
            Backdrop(shot.art);
            BeginSignal(shot.signal);
            Fireflies(shot.art=="Sundown");
            if (shot.art=="Sundown") sound.PlayOneShot(BossArt.Synth("boom"),.57f);
            if (shot.art=="Dispatch" || shot.art=="Daybreak") sound.PlayOneShot(BossArt.Synth("chime"),.42f);
            bool last=index+1==shots.Length;
            advance = last ? finish : () => Show(shots,finish,index+1);
            var card=Panel(root,-226,-252,730,134,Hex(0x08112b,.91f)).rectTransform;
            Panel(card,-364,0,3,134,Gold);
            Label(card,shot.title,-6,35,664,32,16,Gold,TextAnchor.MiddleLeft,true);
            Label(card,shot.copy,-6,-14,664,63,21,Cream,TextAnchor.MiddleLeft);
            for(int i=0;i<shots.Length;i++)
                Panel(card,-325+i*33,-54,25,3,i<=index?Gold:Edge);
            ActionButton(root,last ? (shots==Morning ? "Enter the woods" : shot.art=="Daybreak" ? "Return to town" : "Continue") :
                "Next   /   "+(index+1)+" of "+shots.Length,459,-295,260,advance,true,52);
            if(!last) ActionButton(root,HarborSettings.UsingPad?"Skip   [ "+HarborSettings.CancelPad+" ]":"Skip   [ Esc ]",-503,292,172,finish,false,39);
            Select(0);
            shotBegan=Time.unscaledTime;
            curtain=Fill(root,Hex(0x081328));
        }

        // Boss aftermath CGs use a low bottom subtitle bar so neither
        // left-framed nor right-framed travelers and relics are covered.
        internal void ShowAftermath(int id, Action finish)
        {
            if ((uint)id >= HarborAftermath.Count) { finish?.Invoke(); return; }
            var entry = HarborAftermath.All[id];
            Begin(Page.Story, finish);
            Backdrop(entry.art);
            BeginSignal(Signal.None);
            sparkCount = 0;
            if (sound) sound.PlayOneShot(BossArt.Synth("chime"), .34f);
            advance = finish;
            var bar = Panel(root, -48, -310, 760, 78, Hex(0x08112b, .84f)).rectTransform;
            Panel(bar, 0, 38, 760, 2, Gold);
            Label(bar, (entry.place + "   /   " + entry.title).ToUpperInvariant(), 0, 16, 712, 24, 14, Gold, TextAnchor.MiddleCenter, true);
            int companion=id-HarborAftermath.TrialOffset;
            int promise=(uint)companion<3 ? game.Progress.Promise(companion) : 0;
            string caption=promise==0 ? entry.caption : HarborDepths.Homecoming[companion,promise-1];
            Label(bar, caption, 0, -14, 712, 34, 21, Cream, TextAnchor.MiddleCenter);
            ActionButton(root, HarborSettings.UsingPad ? "Continue   ["+HarborSettings.ConfirmPad+"]" : "Continue   [Enter]", 463, -310, 250, finish, true, 48);
            Select(0);
            shotBegan = Time.unscaledTime;
            curtain = Fill(root, Hex(0x081328));
        }

        internal void ShowCompanionCG(int id, Action finish)
        {
            if ((uint)id >= HarborCompanions.Count) { finish?.Invoke(); return; }
            var profile = HarborCompanions.All[id];
            Begin(Page.Story, finish);
            Backdrop(profile.cgArt);
            BeginSignal(Signal.None);
            sparkCount = 0;
            if (sound) sound.PlayOneShot(BossArt.Synth("chime"), .36f);
            advance = finish;
            var bar = Panel(root, -48, -310, 760, 78, Hex(0x08112b, .84f)).rectTransform;
            Panel(bar, 0, 38, 760, 2, Gold);
            Label(bar, profile.cgTitle.ToUpperInvariant(), 0, 16, 712, 24, 14, Gold, TextAnchor.MiddleCenter, true);
            Label(bar, profile.cgCaption, 0, -14, 712, 34, 21, Cream, TextAnchor.MiddleCenter);
            ActionButton(root, HarborSettings.UsingPad ? "Continue   ["+HarborSettings.ConfirmPad+"]" : "Continue   [Enter]", 463, -310, 250, finish, true, 48);
            Select(0);
            shotBegan = Time.unscaledTime;
            curtain = Fill(root, Hex(0x081328));
        }

        string[] StoryLines(int npc)
        {
            var p=game.Progress;
            if(HarborCompanions.IsAction(npc))
            {
                int comp = HarborCompanions.FromAction(npc);
                return CandidateLines(comp);
            }
            if(HarborPeople.Local(npc)) return HarborPeople.Lines(npc-HarborPeople.First,p,game.Bag);
            if(npc==0 && p.journey)
            {
                if(p.NeedsPip) return new[] { "You're Pip's guest! He's been saving you a spot beside the lighthouse, on Beacon Isle." };
                if(p.stage==0) return new[] {
                    "One flash is a call for help. Pip's mother is out there aboard the Gull with half the town's fishing crew.",
                    "The last time a storm came this fast, the reef froze. The Warden kept a fire alive beneath the town for forty nights.",
                    "The west road leads to the Kiln Warden. Free the flame in its chest. The two seals will let you in.",
                    "Take 10 gold and 40 XP. Visit Bram or try the practice post outside his smithy before you leave." };
                if(p.NeedsLens) return new[] { "We have the flame! But the lens has cracked. I can see the split from here.",
                    "Sail to Bell Ruins at the south pier. Take the west arch to Chapel Yard and find Fen in the house." };
                if(p.stage==2) return new[] { "Old Fen kept the spare after all. Now we need the Oracle's clear water to polish it.",
                    "The Oracle once bent the tide to hide the Gull from the ice. Bring the lens close enough for her to recognise it.",
                    "Take the east gate through Saltwind Reach. You can still see the Gull from there." };
                if(p.stage==3) return new[] { "Hold the lens steady, Pip. The flame goes here. Now, traveler, have you still got that bell?",
                    "The light's turning! Your bounty is 30 gold, 40 XP and one point of lasting damage. Listen..." };
                if(p.stage==HarborProgress.Complete) return new[] {
                    "Pip's mum brought the mail back. There's one for Orin, right by the pond where you started.",
                    "Five keepers hold the relics that light our roads. The post can't get through in the dark.",
                    "Nila keeps a place set for a missing miner at the Brass Mug. Look under Stories in the pause menu if you can help.",
                    "Pick any road in your journal. I'll pay for each relic. Carry the letters if you'd like." };
                if(p.stage==HarborProgress.Inland && !p.AllInlandCleared) return new[] {
                    "That's "+p.InlandCount+" of 5 roads lit. Your journal shows who is waiting for the mail.",
                    "Rest with Sera and arm up at Bram's forge. The ferry now sails straight to Old Crossing." };
                if(p.stage==HarborProgress.Inland) return new[] {
                    "The first cart rolled in while you were away. Boots, flour, a crate of pears. I'd missed that noise.",
                    "Here's your crest. I saved you a seat on the morning ferry. Take it whenever you're ready." };
                if(p.stage==HarborProgress.Legend) return new[] {
                    p.northernLetter ? "Keep that second page safe. The Gull sails north at first thaw. I'll save you a berth." :
                        "A bell rope, a mail boat, silver foxes, a missing minute. Four stories and the same ink on every page.",
                    "I should have ordered a bigger post box. Somebody's trying to mail a pair of boots.",
                    p.CanReadNorth && !p.northernLetter ? "Something moved beneath the dial in Moonvault. I think the letter has a second page." :
                        "You can still bring back replies. Or take the ferry just for the view. That's what I'd do." };
            }
            if(npc==3 && p.journey)
            {
                if(p.NeedsPip) return new[] {
                    "You came! I knew you'd hear the bell. I saved you the best spot. You can see the whole bay from here.",
                    "Mum steers the Gull. That's her sail, just there, by the last bit of pink. Watch what happens at dusk." };
                if(p.stage==0) return new[] { "She always flashes twice. Please, go find Captain Mara in Bell Square." };
                if(p.NeedsLens) return new[] { "A crack right down the middle. I'll keep the flame safe. Please bring the spare from Fen." };
                if(p.stage==3) return new[] { "Mara has the lens. I'm going up to the lantern room. Wait where you can see the water!" };
                if(p.stage==HarborProgress.Complete) return new[] {
                    "Can I tell you a secret? Mum saw the light before she heard me. She rang her bell anyway.",
                    "Captain Mara keeps staring at an old inland map. I think she has another job for you!" };
                if(p.stage==HarborProgress.Inland && !p.AllInlandCleared) return new[] {
                    "I used to think a letter was done when you sent it. Now I know why Mum waits on the quay.",
                    "The ferry on the South Pier goes straight to Old Crossing now. The Spider Den is just past it." };
                if(p.stage==HarborProgress.Inland) return new[] {
                    "All five relics? Run, run! Captain Mara is waiting for you up at the Harbor Office!" };
                if(p.stage==HarborProgress.Legend) return new[] {
                    p.Replied(4) ? "Linn felt two tugs on the thread? That's our signal. But Mum was out at sea that night." :
                    "Mum let me ring the big bell for the old roads. Twice, then twice more, just for luck!" };
            }
            return HarborLore.Talk(npc,p.stage);
        }

        string LocalAction(int id)
        {
            var p=game.Progress;
            if(HarborMail.Pending(p,id)>=0) return "Take reply";
            if(id==HarborProgress.Finch && p.wish==0) return "Fold a wish";
            if(id==HarborProgress.Doran && p.CanStamp) return "Stamp book";
            var job=HarborErrand.For(id);
            if (job!=null && !job.Done(p)) return job.Ready(p,game.Bag) ? "Lend a hand" : "Note request";
            if(id==34) return "Warm up";
            if(id==35) return "See chart";
            if(id==39) return "Brew tonics";
            if(id==HarborProgress.Orin && p.NeedsSupplies && game.Bag.wood>=2 && game.Bag.herbs>=1) return "Patch the boat";
            if(id==HarborProgress.Linn && p.NeedsLetter && p.mended) return "Take letter";
            if(id==HarborProgress.Nessa && p.NeedsChart && p.letter && game.Bag.ore>=2) return "Fix compass";
            if(id==HarborProgress.Fen && p.NeedsLens) return "Take lens";
            if(id==HarborProgress.Grete && (p.CanReturnSong || p.songReturned)) return "Play the song";
            if(HarborProgress.CarriesVerse(id) && !p.Met(id)) return "Learn verse";
            if(HarborPeople.MarketFolk(id)) return "Open market";
            return "Goodbye";
        }

        void ChooseWish(Action leave)
        {
            Begin(Page.Confirm,leave);
            var frame=Frame(root,0,0,674,478);
            Label(frame,"A paper boat",0,180,544,58,34,Gold,TextAnchor.MiddleCenter,true);
            Label(frame,"Choose one wish to send out with the tide.",0,125,544,44,20,Cream);
            for (int i=1;i<=3;i++)
            {
                int choice=i;
                ActionButton(frame,HarborPeople.Wishes[i],0,61-(i-1)*62,472,()=>{
                    if(game.Progress.FoldWish(choice)) game.Save();
                    Play();
                    Notify("Your wish sails from South Pier.");
                });
            }
            ActionButton(frame,"Another time",0,-161,276,leave);
            Select(0);
        }

        void FinishConversation()
        {
            var p=game.Progress;
            if (HarborCompanions.IsAction(talkId))
            {
                int comp = HarborCompanions.FromAction(talkId);
                var profile = HarborCompanions.All[comp];
                if (p.Recruit(comp))
                {
                    game.Save();
                    game.RefreshCompanions(comp);
                    ShowCompanionCG(comp, () => { Play(); Notify(profile.name + " joined your party!"); });
                    return;
                }
                if (!p.Recruited(comp)) { CandidateVisit(comp); return; }
                p.SetFollowing(comp, true);
                game.Save();
                game.RefreshCompanions(comp);
                Play();
                Notify(profile.name + " is following you again.");
                return;
            }
            bool letter=p.NeedsLetter, storm=p.NeedsPip, beacon=p.stage==HarborProgress.Collect;
            bool charter=talkId==0 && p.stage==HarborProgress.Complete;
            // Bram's tempers and charms are chosen inside his shop instead of on close.
            if (talkId==1) { OpenShop(HarborMarket.ShopSmithy,Play); return; }
            int visitor=talkId-HarborPeople.First;
            bool carryingMail=HarborMail.Pending(p,visitor)>=0;
            string message=game.Service(talkId);
            if (talkId==2)
            {
                OpenShop(HarborMarket.ShopApothecary,Play,0,"HP, MP & Stamina restored. Browse the apothecary.");
                return;
            }
            void Resume() { Play(); Notify(message); }
            if(carryingMail) { Resume(); return; }
            var job=HarborErrand.For(visitor);
            if (visitor==HarborProgress.Finch && p.wish==0) { ChooseWish(Resume); return; }
            if (job!=null && !job.Done(p))
            {
                if (!job.Ready(p,game.Bag)) { Play(); Notify(job.title+"   /   Bring "+job.cost+" to "+HarborPeople.Name(visitor)); return; }
                Confirm(job.title,"Give "+job.cost+" to "+HarborPeople.Name(visitor)+" for 5 gold"+
                    (game.Growth.Maxed ? "" : " and 15 XP")+"?","Give supplies",()=>{
                    bool learning=job.citizen==4 && !p.KnowsSkill(0);
                    message=game.Deliver(job);
                    if(learning && p.KnowsSkill(0)) { LearnedSkill(0); return; }
                    Resume();
                },Resume);
                return;
            }
            if(visitor==34) { message=game.Service(2); Resume(); return; }
            if(visitor==35) { OpenAtlas(Play); return; }
            if(visitor==39) { Pack(Play,PackBrew); return; }
            if (letter && p.letter) Show(Dispatch,Resume);
            else if (storm && p.sawStorm) Show(Opening,Resume);
            else if (beacon && p.stage==HarborProgress.Complete) Show(Homecoming(),Resume);
            else if (charter && p.stage==HarborProgress.Inland) Show(InlandCharter,Resume);
            else if (HarborPeople.MarketFolk(visitor))
                OpenShop(HarborMarket.ShopOutfitter,Play,0,message==game.Objective ? null : message);
            else
            {
                if (talkId==HarborPeople.First+HarborProgress.Grete && p.songReturned)
                    game.Score.PlayShanty();
                Resume();
            }
        }
    }
}
