using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        readonly struct Shot
        {
            internal readonly string art, title, copy;
            internal Shot(string image,string chapter,string text) { art=image; title=chapter; copy=text; }
        }

        static readonly Shot[] Morning = {
            new Shot("Woodland","CHAPTER 1.1   /   LANTERN WOOD",
                "On Lantern Night, every boat carries a wish to the sea. Orin's old ferry needs two planks before it can carry yours.")
        };
        static readonly Shot[] Opening = {
            new Shot("Harbor","CHAPTER 1.2   /   THE LAST CROSSING",
                "Two flashes from the lighthouse. Two from the Gull. Every evening, Pip and Mum say goodnight across the bay."),
            new Shot("Sundown","CHAPTER 1.2   /   THE NIGHT OF THE STORM",
                "A gale tears through the lanterns. The tower goes dark. Out beyond the reef, the ship calls once. Pip waits for a second flash.")
        };
        static readonly Shot[] Dispatch = {
            new Shot("Dispatch","CHAPTER 1.1   /   PIP'S LETTER",
                "\"Come to the quay for Lantern Night. When Mum's ship flashes twice, we'll ring this bell together. Love, Pip.\"")
        };
        static readonly Shot[] Ending = {
            new Shot("Harbor","CHAPTER 1.4   /   LIGHTHOUSE WATCH",
                "The new lens turns. Pip rings the little bell twice. Far out on the black water, a light blinks back."),
            new Shot("Daybreak","CHAPTER 1.4   /   THE GULL",
                "Two flashes. Then two more, just for luck. By the time the ropes are tied, Pip is already in Mum's arms.")
        };
        // Chapter 1.5: Captain Mara's inland charter.
        static readonly Shot[] InlandCharter = {
            new Shot("Harbor","CHAPTER 1.5   /   THE INLAND CHARTER",
                "Captain Mara unrolls a map older than the lighthouse. Five keeps ring the inland roads, and every one is dark."),
            new Shot("Woodland","CHAPTER 1.5   /   THE FIVE KEEPS",
                "Past Bell Ruins wait the Slime King's Hall and the Ghost Court. Beyond Eastwatch rise the Crystal and Briar Keeps."),
            new Shot("Sundown","CHAPTER 1.5   /   PAST OLD CROSSING",
                "And past Old Crossing, the Spider Den. Each keeper hoards a relic. Bring all five home, and the old roads wake.")
        };
        // Chapter 1.6: all five relics returned (Chapter 1 finale).
        static readonly Shot[] OldRoadsRestored = {
            new Shot("Harbor","CHAPTER 1.6   /   THE OLD ROADS RESTORED",
                "Five relics on the harbor office desk: a crown, a seal, a prism heart, a thorn chalice and a silk astrolabe."),
            new Shot("Woodland","CHAPTER 1.6   /   THE INLAND ROADS",
                "One by one the waystones glow. Carts roll from Eastwatch to Bell Ruins without a single spirit in sight."),
            new Shot("Daybreak","CHAPTER 1.6   /   CHAPTER 1 COMPLETE",
                "Captain Mara pins the champion crest to your coat. Pip rings the bell twice, then twice more. Every road leads home.")
        };
        Shot[] Homecoming()
        {
            int wish=game.Progress.wish;
            if (wish==0) return Ending;
            return new[]{Ending[0],Ending[1],new Shot("Daybreak","A PAPER BOAT   /   "+HarborPeople.Wishes[wish].ToUpperInvariant(),HarborPeople.WishAnswer(wish))};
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
            if (!titleScreen) titleScreen=FindObjectOfType<HarborTitle>();
            Begin(Page.Main);
            Fireflies(false);
            var save=game.LastSave;
            string info=save==null ? "A morning in Lantern Wood" :
                "Lv. "+save.growth.Level+"     /     "+HarborPlaces.Name(save.scene);
            if (titleScreen)
            {
                titleScreen.gameObject.SetActive(true);
                titleScreen.Refresh(save!=null,info);
                if (save!=null) TitleButton(titleScreen.resume,()=>game.Continue(),true);
                TitleButton(titleScreen.story,StartStory,save==null);
                TitleButton(titleScreen.roam,FreeRoam);
                TitleButton(titleScreen.settings,()=>Settings(0));
                TitleButton(titleScreen.quit,Application.Quit);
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
            ActionButton(column,"Quit",0,y-192,324,Application.Quit,false,54);
            Label(column,info,0,y-252,449,35,18,Cream,TextAnchor.MiddleCenter,true);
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

        void AnimateTitle() => Drift();
        void AnimateStory()
        {
            Drift();
            float elapsed=Time.unscaledTime-shotBegan;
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
            if(!last) ActionButton(root,HarborSettings.UsingPad?"Skip   [ B ]":"Skip   [ Esc ]",-503,292,172,finish,false,39);
            Select(0);
            shotBegan=Time.unscaledTime;
            curtain=Fill(root,Hex(0x081328));
        }

        string[] StoryLines(int npc)
        {
            var p=game.Progress;
            if(HarborPeople.Local(npc)) return HarborPeople.Lines(npc-HarborPeople.First,p,game.Bag);
            if(npc==0 && p.journey)
            {
                if(p.NeedsPip) return new[] { "You're Pip's guest! He's been saving you a spot beside the lighthouse, on Beacon Isle." };
                if(p.stage==0) return new[] {
                    "One flash is a call for help. Pip's mother is out there aboard the Gull with half the town's fishing crew.",
                    "The west road leads to the Kiln Warden. Free the flame in its chest. The two seals will let you in.",
                    "Take 10 gold and 40 XP. Visit Bram or try the practice post outside his smithy before you leave." };
                if(p.NeedsLens) return new[] { "We have the flame! But the lens has cracked. I can see the split from here.",
                    "Sail to Bell Ruins at the south pier. Take the west arch to Chapel Yard and find Fen in the house." };
                if(p.stage==2) return new[] { "Old Fen kept the spare after all. Now we need the Oracle's clear water to polish it.",
                    "Take the east gate through Saltwind Reach. You can still see the Gull from there." };
                if(p.stage==3) return new[] { "Hold the lens steady, Pip. The flame goes here. Now, traveler, have you still got that bell?",
                    "The light's turning! Your bounty is 30 gold, 40 XP and one point of lasting damage. Listen..." };
                if(p.stage==HarborProgress.Complete) return new[] {
                    "The Gull is home, and Pip hasn't stopped ringing that bell. But my scouts bring darker news.",
                    "Five old keeps beyond the woods hold relics that once kept our roads safe. Their keepers have woken.",
                    "Take my inland charter. Cinderport will pay for every relic you bring back to this office." };
                if(p.stage==HarborProgress.Inland && !p.AllInlandCleared) return new[] {
                    "You've returned "+p.InlandCount+" of 5 relics. Your journal lists each keep and the road to it.",
                    "Rest with Sera and arm up at Bram's forge. The ferry now sails straight to Old Crossing." };
                if(p.stage==HarborProgress.Inland) return new[] {
                    "All five relics! The Tidegel Crown, the Warden's Seal, the Prism Heart, the Chalice, the Astrolabe.",
                    "Take this champion crest. Cinderport and every old road beyond it owe you their light." };
                if(p.stage==HarborProgress.Legend) return new[] {
                    "The Gull sails the inland canals now. Pip insists on riding up front to wave at every keep.",
                    "The keepers still stir sometimes. Visit them whenever you like, champion." };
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
                    "You've found "+p.InlandCount+" of 5 relics! Mum says the keepers are older than the lighthouse.",
                    "The ferry on the South Pier goes straight to Old Crossing now. The Spider Den is just past it." };
                if(p.stage==HarborProgress.Inland) return new[] {
                    "All five relics? Run, run! Captain Mara is waiting for you up at the Harbor Office!" };
                if(p.stage==HarborProgress.Legend) return new[] {
                    "Mum let me ring the big bell for the old roads. Twice, then twice more, just for luck!" };
            }
            return HarborLore.Talk(npc,p.stage);
        }

        string LocalAction(int id)
        {
            var p=game.Progress;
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
            if(MarketFolk(id)) return "Open market";
            return "Goodbye";
        }

        // Traders who open the Traveler's Supply Market once any story beat is done:
        // Bea, Anya, Moss, Ada, Yva and Niko.
        static bool MarketFolk(int id) => id==14 || id==47 || id==3 || id==4 || id==6 || id==9;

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
            bool letter=p.NeedsLetter, storm=p.NeedsPip, ending=p.stage==HarborProgress.Collect;
            bool charter=talkId==0 && p.stage==HarborProgress.Complete;
            bool legend=talkId==0 && p.stage==HarborProgress.Inland && p.AllInlandCleared;
            // Bram's tempers and charms are chosen inside his shop instead of on close.
            if (talkId==1) { OpenShop(HarborMarket.ShopSmithy,Play); return; }
            string message=game.Service(talkId);
            if (talkId==2)
            {
                OpenShop(HarborMarket.ShopApothecary,Play,0,"HP, MP & Stamina restored. Browse the apothecary.");
                return;
            }
            void Resume() { Play(); Notify(message); }
            int visitor=talkId-HarborPeople.First;
            var job=HarborErrand.For(visitor);
            if (visitor==HarborProgress.Finch && p.wish==0) { ChooseWish(Resume); return; }
            if (job!=null && !job.Done(p))
            {
                if (!job.Ready(p,game.Bag)) { Play(); Notify(job.title+"   /   Bring "+job.cost+" to "+HarborPeople.Name(visitor)); return; }
                Confirm(job.title,"Give "+job.cost+" to "+HarborPeople.Name(visitor)+" for 5 gold"+
                    (game.Growth.Maxed ? "" : " and 15 XP")+"?","Give supplies",()=>{
                    message=game.Deliver(job);
                    Resume();
                },Resume);
                return;
            }
            if(visitor==34) { message=game.Service(2); Resume(); return; }
            if(visitor==35) { OpenAtlas(Play); return; }
            if(visitor==39) { Pack(Play,PackBrew); return; }
            if (letter && p.letter) Show(Dispatch,Resume);
            else if (storm && p.sawStorm) Show(Opening,Resume);
            else if (ending && p.stage==HarborProgress.Complete) Show(Homecoming(),Resume);
            else if (charter && p.stage==HarborProgress.Inland) Show(InlandCharter,Resume);
            else if (legend && p.stage==HarborProgress.Legend) Show(OldRoadsRestored,Resume);
            else if (MarketFolk(visitor))
                OpenShop(HarborMarket.ShopOutfitter,Play,0,message==game.Objective ? null : message);
            else
            {
                if (talkId==HarborPeople.First+HarborProgress.Grete && p.songReturned)
                    game.Score.Preview(7,26f);
                Resume();
            }
        }
    }
}
