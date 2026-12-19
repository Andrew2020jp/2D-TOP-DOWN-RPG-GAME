using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        enum Signal { None, Chime, Goodnight, Distress, Home, Bell, Answer, Farewell, OneBeat }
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
            new Shot("StoryTrail","CHAPTER 1.1   /   LANTERN WOOD",
                "Two bells follow me into the woods. On Lantern Night, every boat carries a wish. Orin's ferry needs two planks and a sprig of mint first.")
        };
        static readonly Shot[] FerryPatch = {
            new Shot("StoryRepair","CHAPTER 1.1   /   THE FIRST PASSENGER",
                "Orin taps in the last nail. The duck tries the new floor with one foot. Then, very carefully, the other.")
        };
        static readonly Shot[] Dispatch = {
            new Shot("Dispatch","CHAPTER 1.1   /   PIP'S LETTER",
                "\"Come to the quay for Lantern Night. When Mum's ship flashes twice, we'll ring this bell together. Love, Pip.\"",Signal.Chime)
        };
        static readonly Shot[] FixedCompass = {
            new Shot("StoryCompass","CHAPTER 1.1   /   A NEEDLE FOR NESSA",
                "The needle trembles, then holds. Right where Nessa points, a little square of gold appears in the fog.",Signal.Chime)
        };
        static readonly Shot[] Opening = {
            new Shot("StoryGoodnight","CHAPTER 1.2   /   THE LAST CROSSING",
                "Two flashes from the lighthouse. Two from the Gull. Every evening, Pip and Mum say goodnight across the bay.",Signal.Goodnight),
            new Shot("StoryStorm","CHAPTER 1.2   /   THE NIGHT OF THE STORM",
                "A gale tears through the lanterns. The tower goes dark. Out beyond the reef, the ship calls once. Pip waits for a second flash.",Signal.Distress)
        };
        static readonly Shot[] KilnOrders = {
            new Shot("StoryOrders","CHAPTER 1.2   /   WEST KILN",
                "Mara pins the chart to the table. 'The Warden keeps a coal that burns in the rain.' I fasten my cuff. 'I'll go.'")
        };
        static readonly Shot[] SavedCoal = {
            new Shot("StoryCoal","CHAPTER 1.3   /   A BORROWED GLOVE",
                "The glass has split clean across. Pip cups the coal in a borrowed glove. 'Go find Fen. I'll keep it lit.'")
        };
        static readonly Shot[] SpareGlass = {
            new Shot("StoryLens","CHAPTER 1.3   /   THE CLOCKMAKER'S GLASS",
                "Fen lifts the cloth. He's kept this lens since the night Pip was born. Salt has clouded it all the way through.")
        };
        static readonly Shot[] ClearGlass = {
            new Shot("StoryRinse","CHAPTER 1.3   /   THROUGH SALT WATER",
                "I dip the glass in the shrine pool. When I lift it out, I can see every mark on the moon.",Signal.Chime)
        };
        static readonly Shot[] BeaconRelit = {
            new Shot("StoryFocus","CHAPTER 1.4   /   THE LAST TURN",
                "Pip steadies the glass. One last turn of the wrench. A thread of gold slips between his fingers."),
            new Shot("StoryWatch","CHAPTER 1.4   /   LIGHTHOUSE WATCH",
                "The new lens turns. Pip leans out so far I catch his coat. Out beyond the reef, the Gull answers us. Twice.",Signal.Home),
            new Shot("StoryHome","CHAPTER 1.4   /   THE GULL",
                "Pip is in Mum's arms before the ropes are tied. Neither of them lets go. Her postbag drips onto the boards beside them.",Signal.Chime),
            new Shot("StoryPostbag","CHAPTER 1.4   /   THE LONG WAY HOME",
                "Five letters. A red line through a cart. 'The roads were closed, so we risked the reef,' Mum says. 'Next time it could be someone else's boat.'",Signal.Chime)
        };

        // Free roam never sends the player after Fen's spare lens.
        static readonly Shot[] FreeRoamHome = BeaconRelit.Skip(1).ToArray();

        static Shot[] ReplyPicture(int route)
        {
            var letter=HarborMail.Routes[route];
            return new[] { new Shot(letter.art,"INLAND MAIL   /   "+letter.title.ToUpperInvariant(),letter.memory,
                letter.recipient==HarborProgress.Niko ? Signal.OneBeat : Signal.None) };
        }

        // Chapter 1.5: Captain Mara's inland charter.
        static readonly Shot[] InlandCharter = {
            new Shot("StoryDuck","CHAPTER 1.5   /   THE RETURN ADDRESS",
                "Bea drew a duck on Orin's envelope. I know that duck. I patched the hole its foot made in his ferry."),
            new Shot("StoryLamps","CHAPTER 1.5   /   FIVE DARK LAMPS",
                "Mara hangs five lamps above her door. 'Each keeper holds a road relic. Bring one out and its lamp will guide the carts. Any road first.'"),
            new Shot("StorySixth","CHAPTER 1.5   /   A SIXTH ENVELOPE",
                "Something sticks to the bottom of the bag. A sixth envelope. A few grains of snow fall from the fold. The postmark is tomorrow.",Signal.Chime)
        };

        // Gallery and live finale both use the same shots. Only the live
        // conversation grants the crest or opens the next part of the story.
        static readonly string[] WishArt = { "StoryFerry", "StoryCrew", "StoryChart", "StorySeat" };
        Shot[] LanternNight() => Finale(game.Progress.ReplyCount==HarborProgress.InlandBossCount,game.Progress.wish);

        static Shot[] Finale(bool allReplies,int wish)
        {
            string post=allReplies ?
                "Five replies in my pocket. At the post window, a man is trying to fit a pair of boots into an envelope." :
                "The first cart brings flour, boots and a sack of pears. There's a queue at the post window again.";
            return new[] {
                new Shot(allReplies?"StoryBoots":"StoryCart","CHAPTER 1.9   /   THE MORNING POST",post),
                new Shot("StoryPromise","CHAPTER 1.9   /   A PROMISE",
                    "I remember the bell on the letter Linn gave me. Now Pip puts his hand over mine. 'Twice, together. Ready?'",Signal.Bell),
                new Shot("StoryFestival","CHAPTER 1.9   /   LANTERN NIGHT",
                    "We ring twice. The Gull answers. So does a bell on the road to the woods. Seven shadows stretch across the quay. An eighth points north.",Signal.Answer),
                new Shot(WishArt[wish],wish>0 ? "A PAPER BOAT   /   "+HarborPeople.Wishes[wish].ToUpperInvariant() :
                    "CHAPTER 1.9   /   THE MORNING FERRY",wish>0 ? HarborPeople.WishAnswer(wish) :
                    "Pip saved me a seat. Under it is a paper boat with a tiny red heart on the sail. I know what it means. Come back.",Signal.Farewell)
            };
        }

#if UNITY_EDITOR
        // Resolve the same shot lists used by the galleries. Include the alternatives
        // that a single save cannot hold together, including all four paper boats.
        public static System.Collections.Generic.IEnumerable<string> ChapterIllustrations()
        {
            foreach(var sequence in new[]{Morning,FerryPatch,Dispatch,FixedCompass,Opening,KilnOrders,
                SavedCoal,SpareGlass,ClearGlass,BeaconRelit,InlandCharter,Finale(false,0)})
                foreach(var shot in sequence) yield return shot.art;
            for(int i=0;i<HarborMail.Routes.Length;i++) yield return ReplyPicture(i)[0].art;
            yield return Finale(true,0)[0].art;
            for(int i=1;i<HarborPeople.Wishes.Length;i++) yield return Finale(false,i)[3].art;
            var p=new HarborProgress();
            foreach(var memory in VoyagePages(p)) yield return memory.shot.art;
            for(int i=0;i<HarborProgress.TaleCount;i++) yield return TalePicture(i,p)[0].art;
            foreach(var job in Favors()) yield return ErrandPicture(job)[0].art;
            foreach(var entry in HarborAftermath.All) yield return entry.art;
            yield return "AwakenCopper";
            yield return "AwakenMoon";
            yield return HarborPlaces.LoadingArt(HarborWorld.AtollName);
        }
#endif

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

        void StartStory()
        {
#if CINDERPORT_DESKTOP_PREVIEW
            Fresh(()=>Show(Morning,()=>game.StartNew(false,true)));
#else
            Fresh(()=>game.StartNew(false,true));
#endif
        }

        internal void Main()
        {
            lastVictory = -1;
            if (!titleScreen) titleScreen=FindObjectOfType<HarborTitle>();
            Begin(Page.Main);
            Fireflies(false);
            var save=game.LastSave;
            string info=save==null ? "The Beginning   /   Follow Linn" :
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
                titleScreen.quit.gameObject.SetActive(Application.platform!=RuntimePlatform.WebGLPlayer);
                if(titleScreen.quit.gameObject.activeSelf) TitleButton(titleScreen.quit,Application.Quit);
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
            if(Application.platform!=RuntimePlatform.WebGLPlayer) ActionButton(column,"Quit",0,y-192,324,Application.Quit,false,54);
            Label(column,info,0,y-252,449,49,16,Cream,TextAnchor.MiddleCenter,true);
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

        // Signal coordinates are measured from the top left of the source art.
        // The same rhythm can be heard in the dark, then played at Old Crossing.
        Signal signal;
        Image beaconBloom, shipBloom, shipLamp, reflection;
        int sounded;
        bool secondBell;

        void BeginSignal(Signal mode)
        {
            signal=mode;
            sounded=0;
            secondBell=false;
            float X(float px) => 1280*px/1672-640;
            float Y(float py) => 360-720*py/941;
            void Beacon(float x,float y,float diameter) =>
                beaconBloom=Panel(root,X(x),Y(y),diameter,diameter,Color.clear,BossArt.SoftDisc);
            void Gull(float x,float y,float water)
            {
                shipBloom=Panel(root,X(x),Y(y),84,84,Color.clear,BossArt.SoftDisc);
                shipLamp=Panel(root,X(x),Y(y),7,6,Color.clear);
                reflection=Panel(root,X(x),Y(water),13,42,Color.clear,BossArt.SoftDisc);
            }
            shipLamp=null;
            switch(mode)
            {
                case Signal.Goodnight: Beacon(1469,85,126); Gull(391,474,555); break;
                case Signal.Distress: Gull(404,502,572); break;
                case Signal.Home: Beacon(1631,202,282); Gull(267,391,454); break;
                case Signal.Answer: Beacon(1516,68,112); Gull(409,282,364); break;
                default: return;
            }
            shipLamp.name="Gull signal";
        }

        void SignalAt(float elapsed)
        {
            // Mo's small bell, then Niko's answer one beat later. Leaving the page cancels the answer.
            if (signal==Signal.OneBeat)
            {
                if (sounded<2 && elapsed>=.52f+sounded*.58f)
                {
                    sound.PlayOneShot(BossArt.Synth(sounded==0 ? "chime" : "bell song"),sounded==0 ? .25f : .4f);
                    sounded++;
                }
                return;
            }
            if (!shipLamp) return;
            // One call in the storm. On clear nights the shore and ship
            // exchange two notes. No delayed coroutines survive a page turn.
            bool distress=signal==Signal.Distress;
            if (signal==Signal.Answer && !secondBell && elapsed>=.58f)
            {
                sound.PlayOneShot(BossArt.Synth("bell peal"),.55f);
                secondBell=true;
            }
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

        RectTransform shotFrame;
        Image shotGlow;
        readonly Image[] storyRipples=new Image[7];
        bool riverLight;
        Vector2 shotFocus;
        float shotPush;
        int fadeInk;
        string sceneCue;

        void FrameShot(Sprite art,string key)
        {
            Fill(root,Hex(0x080e1f),true);
            var gate=Panel(root,0,0,1280,720,Color.clear);
            gate.gameObject.AddComponent<RectMask2D>();
            var picture=Panel(gate.transform,0,0,1280,720,Color.white,art);
            picture.preserveAspect=true;
            shotFrame=picture.rectTransform;
            shotFocus=Vector2.zero;
            shotPush=.036f;
            fadeInk=0x081328;
            sceneCue=null;
            riverLight=key=="Dispatch" || key=="StoryReplyLinn";
            if(riverLight)
            {
                float x=key=="Dispatch" ? -420 : 184;
                for(int i=0;i<storyRipples.Length;i++)
                    storyRipples[i]=Panel(shotFrame,x+Mathf.Sin(i*21)*63,-14-i*9,30,3,Color.clear,BossArt.SoftDisc);
            }
            // Anchors are measured in the 1280 x 720 story canvas, relative to centre.
            void Light(float x,float y,string cue,int tint=0xffbc50)
            {
                shotFocus=new Vector2(x,y);
                shotPush=.085f;
                sceneCue=cue;
                fadeInk=0x331b21;
                shotGlow=Panel(shotFrame,x,y,106,106,Hex(tint,0),BossArt.SoftDisc);
            }
            switch(key)
            {
                case "Dispatch": Light(61,-117,"handbell"); break;
                case "StoryLens": Light(-54,-54,"chime",0xa3ffff); break;
                case "StoryOrders": Light(28,-122,"paper fold"); break;
                case "StoryPilot": Light(-31,-150,"pulse"); break;
                case "StoryWatchCall": Light(101,106,null); break;
                case "StoryLamps": shotFocus=new Vector2(-130,107); fadeInk=0x472332; break;
                case "StoryPostbag": case "StorySixth": sceneCue="paper fold"; break;
                case "StoryReplyLinn": sceneCue="trail wind"; fadeInk=0x363255; break;
                case "StoryTrail": case "StoryCastOff": case "StoryReturn":
                    sceneCue="splash"; break;
                case "StoryReef": case "StoryRinse": fadeInk=0x124456; break;
            }
        }

        void MoveShot(float seconds)
        {
            if(!shotFrame || shipLamp) return;
            float zoom=shotPush*Mathf.SmoothStep(0,1,seconds/5f);
            shotFrame.localScale=Vector3.one*(1+zoom);
            shotFrame.anchoredPosition=-shotFocus*zoom;
            if(riverLight)
                for(int i=0;i<storyRipples.Length;i++)
                {
                    float wave=Mathf.Sin(seconds*2.8f+i*13.3f);
                    var ripple=storyRipples[i];
                    ripple.rectTransform.localScale=new Vector3(1+.58f*wave,1,1);
                    ripple.color=Hex(0xffedb0,.22f+.2f*wave);
                }
            if(shotGlow)
            {
                Color c=shotGlow.color;
                c.a=.16f+.09f*Mathf.Cos((seconds-.83f)*3.4f);
                shotGlow.color=c;
                shotGlow.rectTransform.localScale=Vector3.one*(.9f+.16f*Mathf.Sin(seconds*3));
            }
            if(sceneCue!=null && seconds>=.82f)
            {
                if(sound && seconds<1.3f) sound.PlayOneShot(BossArt.Synth(sceneCue),.14f);
                sceneCue=null;
            }
        }

        void AnimateTitle() => Drift();
        void AnimateStory()
        {
            Drift();
            float elapsed=Time.unscaledTime-shotBegan;
            SignalAt(elapsed);
            MoveShot(elapsed);
            if(curtain && curtain.enabled)
            {
                curtain.color=Hex(shotFrame ? fadeInk : 0x081328,1-Mathf.SmoothStep(0,1,elapsed/.37f));
                if(elapsed>.4f) curtain.enabled=false;
            }
        }

        void Show(Shot[] shots,Action finish,string returnLabel=null,int index=0)
        {
            Begin(Page.Story,finish);
            var shot=shots[index];
            // A long gallery replay shares the two-frame loading cache.
            FrameShot(HarborArt.Passage(shot.art),shot.art);
            BeginSignal(shot.signal);
            Fireflies(shot.signal==Signal.Distress);
            if (shot.signal==Signal.Distress) sound.PlayOneShot(BossArt.Synth("boom"),.57f);
            if (shot.signal==Signal.Chime || shot.signal==Signal.Farewell)
                sound.PlayOneShot(BossArt.Synth("chime"),.42f);
            bool last=index+1==shots.Length;
            advance = last ? finish : () => {
                if (shot.signal==Signal.Bell) sound.PlayOneShot(BossArt.Synth("bell peal"),.55f);
                Show(shots,finish,returnLabel,index+1);
            };
            // Keep the ferry floor and Orin's five pebbles above the single-shot caption.
            bool single=shots.Length==1;
            float height=single ? 98 : 134;
            var card=Panel(root,-226,single ? -292 : -252,730,height,Hex(0x08112b,.91f)).rectTransform;
            Panel(card,-364,0,3,height,Gold);
            Label(card,shot.title,-6,single ? 28 : 35,664,32,16,Gold,TextAnchor.MiddleLeft,true);
            Label(card,shot.copy,-6,-14,664,single ? 57 : 63,21,Cream,TextAnchor.MiddleLeft);
            if(!single)
                for(int i=0;i<shots.Length;i++)
                    Panel(card,-325+i*33,-54,25,3,i<=index?Gold:Edge);
            string action=shot.signal==Signal.Bell ? "Ring with Pip" :
                !last ? "Next   /   "+(index+1)+" of "+shots.Length :
                returnLabel ?? (shots==Morning ? "Enter the woods" : shot.signal==Signal.Farewell ? "Return to town" : "Continue");
            ActionButton(root,action,459,-295,260,advance,true,52);
            if(!last) StorySkipButton(finish);
            Select(0);
            shotBegan=Time.unscaledTime;
            curtain=Fill(root,Hex(fadeInk));
        }

        void StorySkipButton(Action finish)
        {
            string key=HarborSettings.UsingPad ? HarborSettings.CancelPad : "Esc";
            ActionButton(root,"Skip   [ "+key+" ]",-503,292,172,finish,false,39);
        }

        // Boss aftermath CGs use a low bottom subtitle bar so neither
        // left-framed nor right-framed travelers and relics are covered.
        void ShowAftermath(int id, Action finish, Shot[] followUp=null)
        {
            if ((uint)id >= HarborAftermath.Count) { finish?.Invoke(); return; }
            var entry = HarborAftermath.All[id];
            bool fromSea=page==Page.Release && id==HarborAftermath.Bellmaw;
            Begin(Page.Story, finish);
            FrameShot(HarborArt.Full(entry.art),entry.art);
            BeginSignal(Signal.None);
            sparkCount = 0;
            if (sound) sound.PlayOneShot(BossArt.Synth("chime"), .34f);
            advance = followUp==null ? finish : () => Show(followUp,finish);
            var bar = Panel(root, -48, -310, 760, 78, Hex(0x08112b, .84f)).rectTransform;
            Panel(bar, 0, 38, 760, 2, Gold);
            Label(bar, (entry.place + "   /   " + entry.title).ToUpperInvariant(), 0, 16, 712, 24, 14, Gold, TextAnchor.MiddleCenter, true);
            int companion=id-HarborAftermath.TrialOffset;
            int promise=(uint)companion<3 ? game.Progress.Promise(companion) : 0;
            string caption=promise==0 ? entry.caption : HarborDepths.Homecoming[companion,promise-1];
            Label(bar, caption, 0, -14, 712, 34, 21, Cream, TextAnchor.MiddleCenter);
            string action=followUp!=null ? "Next   /   1 of 2" :
                HarborSettings.UsingPad ? "Continue   ["+HarborSettings.ConfirmPad+"]" : "Continue   [Enter]";
            ActionButton(root,action,463,-310,250,advance,true,48);
            if(followUp!=null) StorySkipButton(finish);
            Select(0);
            shotBegan = Time.unscaledTime;
            // Bellmaw's release already revealed this picture over the water.
            // Opening it from Memories still uses the regular fade.
            curtain = fromSea ? null : Fill(root, Hex(0x081328));
        }

        internal void ShowCompanionCG(int id, Action finish)
        {
            if ((uint)id >= HarborCompanions.Count) { finish?.Invoke(); return; }
            var profile = HarborCompanions.All[id];
            Begin(Page.Story, finish);
            FrameShot(HarborArt.Full(profile.cgArt),profile.cgArt);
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
                    "One flash means distress. Pip's mum has half our fishing crew aboard the Gull. We need that beacon lit.",
                    "The Kiln Warden kept a flame alive for forty nights. Head west, light both seals and bring me that flame." };
                if(p.NeedsLens) return new[] { "We have the flame! But the lens has cracked. I can see the split from here.",
                    "Sail to Bell Ruins at the south pier. Take the west arch to Chapel Yard and find Fen in the house." };
                if(p.stage==2) return new[] { "The Oracle once bent the tide to shelter the Gull. Only her water can polish Fen's lens.",
                    "Take the east gate through Saltwind Reach to the Tide Shrine. Keep an eye out for the Gull." };
                if(p.stage==3) return new[] { "Hold the lens steady, Pip. A little higher. There. Traveler, have you still got that bell?" };
                if(p.stage==HarborProgress.Complete) return new[] {
                    "Five letters still drying on my desk. Orin's, Niko's, Iona's, Morel's and Linn's.",
                    "If we open those roads, no crew will have to run the reef with the post again. Take the bag?" };
                if(p.stage==HarborProgress.Inland && !p.AllInlandCleared) return new[] {
                    "That's "+p.InlandCount+" of 5 roads lit. Your journal shows who is waiting for the mail.",
                    "Rest with Sera and arm up at Bram's forge. The ferry now sails straight to Old Crossing." };
                if(p.WatchOffer) return new[] {
                    "When our light went out, a pilot in a red skiff led the Gull through the reef. Her name's Nia.",
                    "The watch buoy rang once. Nia's still out there. Will you take my boat from the Shipyard?",
                    "Check Saltglass Cay, the wreck of the Riven Gull and Beacon Reef. They'll give you a bearing." };
                if(p.OnWatch) return new[] {
                    p.WatchClues<3 ? "Bring the compass, the log and the reef lights together. Your journal keeps track." :
                        "The watch buoys mark a way through. Steer through the gold rings, then land to the north.",
                    "My boat's at the Shipyard in the southwest. Look for Nia's red sail." };
                if(p.stage==HarborProgress.Inland) return new[] {
                    "Nia's tied up at the next berth. She says a very large friend saw her through the reef.",
                    "The first cart rolled in while you were away. Boots, flour, a crate of pears. I'd missed that noise.",
                    "Here's your crest. Now, someone by the water insists you owe him two rings of a very small bell." };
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
                    "You heard my bell! See that sail in the last bit of pink? That's Mum on the Gull. Watch this." };
                if(p.stage==0) return new[] { "She always flashes twice. Please, go find Captain Mara in Bell Square." };
                if(p.NeedsLens) return new[] { "A crack right down the middle. I'll keep the flame safe. Please bring the spare from Fen." };
                if(p.stage==3) return new[] { "Mara has the lens. I'm going up to the lantern room. Wait where you can see the water!" };
                if(p.stage==HarborProgress.Complete) return new[] {
                    "Can I tell you a secret? Mum saw the light before she heard me. She rang her bell anyway.",
                    "I saved the paper boats. Can we wait until the people on the other roads can come too?" };
                if(p.stage==HarborProgress.Inland && !p.AllInlandCleared) return new[] {
                    "I used to think a letter was done when you sent it. Now I know why Mum waits on the quay.",
                    "The ferry on the South Pier goes straight to Old Crossing now. The Spider Den is just past it." };
                if(p.OnWatch) return new[] {
                    "Nia stayed out in the storm to show Mum the way. Who's going to show her?",
                    "I'll keep the lighthouse on. You take my bell." };
                if(p.bellmawFreed && p.stage==HarborProgress.Inland) return new[] {
                    "I saw a red sail! Hurry, Mara's waiting for you in Bell Square!" };
                if(p.stage==HarborProgress.Inland) return new[] {
                    "All five lamps! Tell Mara in Bell Square. I'll bring the boats!" };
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

        void OfferPost(string beaconReward,Action later)
        {
            Begin(Page.Confirm,later);
            var frame=Frame(root,0,0,696,370);
            Label(frame,"Five letters on the quay",0,132,624,48,30,Gold,TextAnchor.MiddleCenter,true);
            Label(frame,beaconReward,0,89,628,30,17,Mint);
            Label(frame,"Pip has kept the paper boats dry. He wants to wait for the families on the inland roads before we light them.",
                0,38,588,78,20,Cream);
            Label(frame,"Open five roads in any order. You can deliver the mail along the way.",0,-37,600,46,17,Mint);
            ActionButton(frame,"Take the mail",-143,-112,260,()=>{
                if (game.Progress.stage!=HarborProgress.Complete) return;
                string reward=game.Service(0);
                Show(InlandCharter,()=>{ Play(); Notify(reward); });
            },true);
            ActionButton(frame,"Later",143,-112,260,later);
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
            bool patch=p.NeedsSupplies, letter=p.NeedsLetter, compass=p.NeedsChart, storm=p.NeedsPip;
            bool orders=p.journey && p.stage==HarborProgress.Commission;
            bool lens=p.NeedsLens, beacon=p.stage==HarborProgress.Collect;
            bool charter=talkId==0 && p.stage==HarborProgress.Complete;
            bool watch=talkId==0 && p.WatchOffer;
            bool closing=talkId==0 && p.journey && p.stage==HarborProgress.Inland && p.AllInlandCleared;
            // Bram's tempers and charms are chosen inside his shop instead of on close.
            if (talkId==1) { OpenShop(HarborMarket.ShopSmithy,Play); return; }
            int visitor=talkId-HarborPeople.First;
            int mail=HarborMail.Pending(p,visitor);
            string message=game.Service(talkId);
            if (talkId==2)
            {
                OpenShop(HarborMarket.ShopApothecary,Play,0,"HP, MP & Stamina restored. Browse the apothecary.");
                return;
            }
            void Resume() { Play(); Notify(message); }
            if(mail>=0)
            {
                if(p.Replied(mail)) Show(ReplyPicture(mail),Resume);
                else Resume();
                return;
            }
            var job=HarborErrand.For(visitor);
            if (visitor==HarborProgress.Finch && p.wish==0) { ChooseWish(Resume); return; }
            if (job!=null && !job.Done(p))
            {
                if (!job.Ready(p,game.Bag)) { Play(); Notify(job.title+"   /   Bring "+job.cost+" to "+HarborPeople.Name(visitor)); return; }
                Confirm(job.title,"Give "+job.cost+" to "+HarborPeople.Name(visitor)+" for 5 gold"+
                    (game.Growth.Maxed ? "" : " and 15 XP")+"?","Give supplies",()=>{
                    bool learning=job.citizen==4 && !p.KnowsSkill(0);
                    message=game.Deliver(job);
                    void AfterErrand()
                    {
                        if(learning && p.KnowsSkill(0)) LearnedSkill(0);
                        else Resume();
                    }
                    if(job.Done(p)) Show(ErrandPicture(job),AfterErrand);
                    else Resume();
                },Resume);
                return;
            }
            if(visitor==34) { message=game.Service(2); Resume(); return; }
            if(visitor==35) { OpenAtlas(Play); return; }
            if(visitor==39) { Pack(Play,PackBrew); return; }
            if (patch && p.mended) Show(FerryPatch,Resume);
            else if (letter && p.letter) Show(Dispatch,Resume);
            else if (compass && p.chart) Show(FixedCompass,Resume);
            else if (storm && p.sawStorm) Show(Opening,Resume);
            else if (orders && p.stage==HarborProgress.Kiln) Show(KilnOrders,Resume);
            else if (lens && p.lens) Show(SpareGlass,Resume);
            else if (beacon && p.stage==HarborProgress.Complete)
                Show(p.journey ? BeaconRelit : FreeRoamHome,()=>{ if (p.journey) OfferPost(message,Resume); else Resume(); });
            else if (charter && p.stage==HarborProgress.Inland) Show(InlandCharter,Resume);
            else if (watch && p.watchCalled) Show(WatchCall,Resume);
            else if (closing && p.stage==HarborProgress.Legend) Show(LanternNight(),Resume);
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
