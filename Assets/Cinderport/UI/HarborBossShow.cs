using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        readonly struct EntranceTheme
        {
            internal readonly Color tint;
            internal readonly string omen, cue;
            internal EntranceTheme(int rgb,string omen,string cue)
            {
                tint=Hex(rgb);
                this.omen=omen;
                this.cue=cue;
            }
        }

        // Keep the order of the victory gallery, including hidden encounters and trials.
        static readonly EntranceTheme[] Themes = {
            new EntranceTheme(0xff9251,"The last coal draws a breath.","sizzle"),
            new EntranceTheme(0x60e7f7,"The tide climbs to meet the moon.","splash"),
            new EntranceTheme(0x66f4ce,"A hundred little voices hail their king.","blip"),
            new EntranceTheme(0xc5a0ff,"The court calls the living to account.","handbell"),
            new EntranceTheme(0x85d4ff,"A single footstep splits the light.","starlight"),
            new EntranceTheme(0xf9a1dc,"Thorns bow to the keeper of the cup.","whoosh"),
            new EntranceTheme(0xc1f58a,"One loose thread. A thousand eyes.","sizzle"),
            new EntranceTheme(0xffb06e,"Something answers from below the mine.","buckler"),
            new EntranceTheme(0xebbcff,"A shadow takes its first bite of the moon.","starlight"),
            new EntranceTheme(0x70d9ee,"The lost ferry sounds its bell.","handbell"),
            new EntranceTheme(0xb8acff,"One by one, the stars go out.","starlight"),
            new EntranceTheme(0x9df4ae,"Under the roots, a wild heart stirs.","chime"),
            new EntranceTheme(0xffbf63,"The sandbank lifts its head.","thud"),
            new EntranceTheme(0x90ecff,"A cry splits the mist.","whoosh"),
            new EntranceTheme(0xa8aaff,"The stars beneath the pier take wing.","starlight"),
            new EntranceTheme(0x7de5ff,"I promised I'd wait for her.\nOnly a perfect guard and counter can wound me.","handbell"),
            new EntranceTheme(0x77f0e0,"Shoot from the quay. Guard on gold, then fire back.","bell peal")
        };

        internal static string BossTitle(int id) => id==HarborAftermath.Bellmaw ? HarborWorld.WatchBoss :
            id==HarborAftermath.Knight ? HarborWorld.KnightTitle : id>=HarborAftermath.CoastOffset ? HarborWorld.CoastBosses[id-HarborAftermath.CoastOffset] :
            id>=HarborAftermath.TrialOffset ? HarborDepths.Bosses[id-HarborAftermath.TrialOffset] :
            id>=HarborAftermath.SecretOffset ? HarborWorld.Guardians[id-HarborAftermath.SecretOffset] :
            id==0 ? "Kiln Warden" : id==1 ? "Tide Oracle" : HarborMarket.InlandBosses[id-HarborAftermath.InlandOffset].title;

        int showId=-1, lastPhase, seenEntrances;
        bool WakingGuardian => showId==HarborAftermath.SecretOffset || showId==HarborAftermath.SecretOffset+1;
        HarborProgress showOwner;
        float openedAt, duration;
        bool struck;
        CanvasGroup stage, lettering, flourish;
        HarborBossCrest halo, wings;
        Image portrait, challenger;
        TMP_Text skipHint;
        string skipKey;
        Action afterEntrance;

        internal void ArenaEntrance()
        {
            if(!IsPlaying || !game.FightingBoss) return;
            if(game.InArena)
            {
                int index=game.Area-1;
                ShowEntrance(HarborAftermath.ForHarborBoss(index),HarborArt.Frames(index)[0],Play);
            }
            else if(game.ActiveInlandBoss is InlandBoss boss && boss)
            {
                int id=HarborAftermath.ForInlandBoss(HarborMarket.InlandIdForScene(game.SceneName));
                var renderer=boss.GetComponentInChildren<SpriteRenderer>();
                ShowEntrance(id,renderer ? renderer.sprite : null,Play);
            }
        }

        static HarborBossCrest Crest(Transform parent,int id,float x,float y,float gap=0)
        {
            var graphic=Box(parent,"Guardian crest",x,y,800,590).gameObject.AddComponent<HarborBossCrest>();
            graphic.raycastTarget=false;
            graphic.boss=id;
            graphic.color=Themes[id].tint;
            graphic.gap=gap;
            return graphic;
        }

        internal void ShowEntrance(int id,Sprite art,Action finish)
        {
            if((uint)id>=Themes.Length) { finish(); return; }
            if(showOwner!=game.Progress)
            {
                showOwner=game.Progress;
                seenEntrances=0;
            }
            bool retry=((seenEntrances | game.Progress.seenBossShows) & (1<<id))!=0 || HarborAftermath.Unlocked(showOwner,id);
            seenEntrances|=1<<id;
            game.Progress.seenBossShows |= 1<<id;
            showId=id;
            lastPhase=1;
            Begin(Page.Entrance,null,0);
            portrait=challenger=null;
            afterEntrance=finish;
            duration=retry ? 1.45f : 2.85f;
            openedAt=Time.unscaledTime;
            struck=false;
            skipKey=null;
            try
            {
                var theme=Themes[id];
                if(id==HarborAftermath.Bellmaw && game.World && game.World.RoomBoss)
                {
                    duration=retry ? 1.35f : 3.38f;
                    OpenWatchCurtain();
                    AnimateEntrance(0);
                    return;
                }
                var canvas=Fill(root,Hex(0x070c22,.75f)).rectTransform;
                stage=canvas.gameObject.AddComponent<CanvasGroup>();
                Panel(canvas,0,0,Mathf.Max(1280,root.rect.width),498,Hex(0x090e26,.81f));
                foreach(int side in new[]{-1,1})
                {
                    Panel(canvas,0,side*250,Mathf.Max(1280,root.rect.width),2,Hex(0xd8b16d,.65f));
                    Panel(canvas,-316,side*243,534,1,Hex(0xe9c888,.45f));
                    Panel(canvas,-586,side*250,11,11,Gold).rectTransform.localRotation=Quaternion.Euler(0,0,45);
                }
                var glow=theme.tint;
                glow.a=.47f;
                Panel(canvas,294,0,775,775,glow,BossArt.SoftDisc);
                halo=Crest(canvas,id,294,0);
                Panel(canvas,294,0,338,338,Hex(0x0a0f27,.54f),BossArt.Disc);
                if(WakingGuardian)
                {
                    // One illustrated reveal, with a separate mesh for sparks or the lunar occultation.
                    bool copper=id==HarborAftermath.SecretOffset;
                    Panel(canvas,0,0,1280,720,Color.white,
                        HarborArt.Passage(copper?"AwakenCopper":"AwakenMoon")).preserveAspect=true;
                    halo.transform.SetAsLastSibling();
                    halo.awakening=true;
                    ((RectTransform)halo.transform).anchoredPosition=copper ? new Vector2(264,88) : new Vector2(289,220);
                }
                else if(art)
                {
                    portrait=Panel(canvas,294,0,334,310,Color.white,art);
                    portrait.preserveAspect=true;
                    // The original animation cells include considerable transparent padding.
                    float zoom=id==2 ? 3.2f : id==5 ? 2.75f : id==6 ? 1.56f : id==3 ? 1.32f : 1;
                    portrait.rectTransform.sizeDelta*=zoom;
                }
                if(id==HarborAftermath.Knight)
                {
                    // Match the two standing silhouettes in the gallery with the original sprite frames.
                    portrait.rectTransform.sizeDelta=Vector2.one*274;
                    challenger=Panel(canvas,400,-32,158,190,Color.white,TravelerSkin.ChallengePose(false));
                    challenger.preserveAspect=true;
                    challenger.rectTransform.localScale=new Vector3(-1,1,1);
                }
                var title=Box(canvas,"Guardian name",-296,0,590,260);
                lettering=title.gameObject.AddComponent<CanvasGroup>();
                Label(title,HarborAftermath.All[id].place.ToUpperInvariant(),0,85,570,40,20,theme.tint,TextAnchor.MiddleCenter,true).characterSpacing=8;
                int titleSize=WakingGuardian ? (id==HarborAftermath.SecretOffset ? 45 : 49) : 56;
                var name=Label(title,BossTitle(id),0,18,608,92,titleSize,Cream,TextAnchor.MiddleCenter,true);
                name.enableWordWrapping=false;
                if(WakingGuardian)
                {
                    name.characterSpacing=1.2f;
                    Label(title,"H I D D E N    G U A R D I A N",0,137,490,38,14,Gold,TextAnchor.MiddleCenter,true);
                }
                for(int side=-1;side<=1;side+=2)
                {
                    Panel(title,side*124,-47,211,2,Hex(0xffce72,.7f));
                    Panel(title,side*240,-47,6,6,Gold).rectTransform.localRotation=Quaternion.Euler(0,0,45);
                }
                Panel(title,0,-47,13,13,Gold).rectTransform.localRotation=Quaternion.Euler(0,0,45);
                string omen=theme.omen;
                if(WakingGuardian && HarborSettings.ShowHints)
                    omen+=id==HarborAftermath.SecretOffset
                        ? "\nDodge sideways when the claws draw back."
                        : "\nDodge the blast. Shelter in the green ring.";
                Label(title,omen,0,-99,586,55,23,Cream);
                skipHint=Label(canvas,"",470,-308,226,42,18,Cream,TextAnchor.MiddleRight);
                if(sound) sound.PlayOneShot(BossArt.Synth("whoosh"),.23f);
                AnimateEntrance(0);
            }
            catch(Exception e)
            {
                Debug.LogException(e);
                FinishEntrance();
            }
        }

        void FinishEntrance()
        {
            if(risingWhale)
            {
                risingWhale.WatchReveal(1);
                if(game.World) game.World.WatchCloseup(0,0);
                risingWhale=null;
            }
            var finish=afterEntrance;
            afterEntrance=null;
            finish?.Invoke();
        }

        void TickEntrance(Gamepad pad,Keyboard keys,bool escape)
        {
            float age=Time.unscaledTime-openedAt;
            if(age>=duration || escape || (pad!=null && pad.buttonSouth.wasPressedThisFrame) ||
                (keys!=null && (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame)) ||
                (Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame))
            {
                FinishEntrance();
                return;
            }
            AnimateEntrance(age);
        }

        void AnimateEntrance(float age)
        {
            if(risingWhale)
            {
                ShowWatchCurtain(age/duration);
                return;
            }
            float t=age*2.85f/duration;
            float open=Mathf.SmoothStep(0,1,t/.65f);
            float release=Mathf.SmoothStep(0,1,(t-2.44f)/.41f);
            stage.alpha=Mathf.SmoothStep(0,1,t/.24f)*(1-release);
            lettering.alpha=Mathf.SmoothStep(0,1,(t-.25f)/.43f);
            lettering.transform.localPosition=new Vector3((WakingGuardian ? -335 : -296)-(WakingGuardian ? 22 : 54)*(1-open)-(WakingGuardian ? 24 : 64)*release,0);
            halo.Draw(t,open);
            if(!WakingGuardian) halo.transform.localScale=Vector3.one*(.76f+.24f*open+.12f*release);
            if(portrait)
            {
                float land=Mathf.SmoothStep(0,1,(t-.13f)/.48f);
                float baseline=showId==5 ? -115 : showId==2 ? 19 : 0;
                float lift=(showId==6 ? 156 : -84)*(1-land)+5*Mathf.Sin(t*3);
                if(showId==HarborAftermath.Knight)
                {
                    float step=Mathf.SmoothStep(0,1,(t-.29f)/.34f);
                    portrait.rectTransform.anchoredPosition=new Vector2(212-58*(1-land),0);
                    challenger.rectTransform.anchoredPosition=new Vector2(382+76*(1-step),-31);
                    challenger.sprite=TravelerSkin.ChallengePose(step>.67f);
                    challenger.color=Color.Lerp(Hex(0x101029),Color.white,step);
                }
                else portrait.rectTransform.anchoredPosition=new Vector2(294,baseline+lift);
                portrait.color=Color.Lerp(Hex(0x101029),Color.white,land);
                if(HarborSettings.Flashes && t>.61f && t<.94f)
                    portrait.color=Color.Lerp(Color.white,Themes[showId].tint,.34f*Mathf.Sin((t-.61f)*9.52f));
            }
            string key=HarborSettings.UsingPad ? HarborSettings.ConfirmPad : "Enter";
            if(skipKey!=key)
            {
                skipHint.text="[ "+key+" ]   Skip";
                skipKey=key;
            }
            if(t<.57f || struck) return;
            struck=true;
            if(sound)
            {
                sound.PlayOneShot(BossArt.Synth("thud"),.32f);
                sound.PlayOneShot(BossArt.Synth(Themes[showId].cue),.42f);
            }
        }

        void PhaseChange(int phase,int hp)
        {
            if(showId<0 || phase<=lastPhase || hp<=0) return;
            lastPhase=phase;
            var world=game.World;
            Component owner=world && world.Boss ? (Component)world.Boss :
                world && world.RoomBoss ? world.RoomBoss : game.ActiveInlandBoss as Component;
            if (owner) BossAccent.Phase(owner.transform.position,Themes[showId].tint);
            Flourish(showId,false);
            if(sound) sound.PlayOneShot(BossArt.Synth(Themes[showId].cue),.24f);
        }

        WayfarerEnemy farewellActor;
        Image farewellVeil;
        float farewellTime;

        internal void KnightFarewell(WayfarerEnemy actor,Action finish)
        {
            Begin(Page.Farewell,finish);
            farewellActor=actor;
            farewellTime=0;
            farewellVeil=Fill(root,Color.clear,true);
        }

        void TickFarewell(Gamepad pad,Keyboard keys,bool escape)
        {
            // Keep the final counter and its particles running, but ignore new input.
            game.SuppressInput();
            if(PauseActivity(pad,keys,escape))
            {
                Time.timeScale=eventPause?0:1;
                return;
            }
            float before=farewellTime;
            farewellTime+=Time.deltaTime;
            if(farewellActor)
            {
                farewellActor.FarewellPose(before,farewellTime);
                farewellVeil.color=Hex(0x071222,Mathf.SmoothStep(0,1,
                    Mathf.InverseLerp(2.67f,WayfarerEnemy.FarewellDuration,farewellTime)));
                if(farewellTime<WayfarerEnemy.FarewellDuration) return;
            }
            VictoryScene(HarborAftermath.Knight,back);
        }

        internal void VictoryScene(int id,Action finish)
        {
            if(id!=HarborAftermath.Bellmaw) game.Score.Celebrate();
            // Only the first story win reaches this path. Replays open ShowAftermath directly.
            var p=game.Progress;
            Shot[] followUp=!p.journey ? null :
                id==HarborAftermath.Bellmaw ? HomeTide :
                id==HarborAftermath.Kiln && p.NeedsLens ? SavedCoal :
                id==HarborAftermath.Tide && p.stage==HarborProgress.Collect ? ClearGlass : null;
            ShowAftermath(id,finish,followUp);
            if((uint)id<Themes.Length) Flourish(id,true);
        }

        void Flourish(int id,bool victory)
        {
            if(flourish) Destroy(flourish.gameObject);
            var banner=Box(root,victory ? "Victory" : "Phase shift",0, victory ? 292 : 306,800,102);
            flourish=banner.gameObject.AddComponent<CanvasGroup>();
            flourish.blocksRaycasts=false;
            if(victory)
            {
                Panel(banner,0,0,264,54,Hex(0x090f25,.88f));
                for(int side=-1;side<=1;side+=2) Panel(banner,0,side*26,264,2,Gold);
                Label(banner,"VICTORY",0,0,246,48,26,Gold,TextAnchor.MiddleCenter,true).characterSpacing=9;
            }
            wings=Crest(banner,id,0,0,victory ? 136 : 260);
            openedAt=Time.unscaledTime;
            duration=victory ? 2.3f : 1.1f;
            flourish.alpha=0;
        }

        void TickFlourish()
        {
            float t=(Time.unscaledTime-openedAt)/duration;
            if(t>=1) { Destroy(flourish.gameObject); flourish=null; return; }
            float open=Mathf.SmoothStep(0,1,t*4);
            wings.Draw(t,open);
            flourish.alpha=open*(1-Mathf.SmoothStep(0,1,(t-.66f)*3));
        }
    }
}
