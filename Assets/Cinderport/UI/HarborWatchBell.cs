using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        Image echoPulse;
        TMP_Text echoStatus, echoKeys;
        int echoCount;
        float echoTime;
        bool tolling;
        WayfarerEnemy divingWhale;
        float diveTime;

        // A forgiving rehearsal of the boss's two notes. The ring and text
        // transmit the entire pattern even with sound and flashes disabled.
        internal void AnswerEastBell()
        {
            Begin(Page.Tower,Play);
            var panel=Frame(root,0,0,770,446);
            Label(panel,"East tower   /   Answer the bell",0,178,700,46,27,Gold);
            Label(panel,"Press as the shrinking ring turns gold. Answer both calls.",0,126,698,40,20,Cream);
            Panel(panel,0,9,107,107,Mint,BossArt.FineRing);
            Panel(panel,0,9,83,89,Color.white,HarborArt.AtollProp(2)).preserveAspect=true;
            echoPulse=Panel(panel,0,9,194,194,Mint,BossArt.Ring);
            echoStatus=Label(panel,"Listen",0,-110,626,43,21,Mint);
            echoKeys=Label(panel,"",0,-166,698,48,18,Cream);
            echoTime=0;
            tolling=false;
            echoCount=0;
        }

        void TickEastBell(bool escape,Gamepad pad)
        {
            if(escape || pad!=null && pad.buttonEast.wasPressedThisFrame) { Play(); return; }
            const float window=.29f;
            bool shownGold=Mathf.Abs(echoTime-1.36f)<=window;
            echoTime+=Mathf.Min(Time.unscaledDeltaTime,.08f);
            bool onBeat=Mathf.Abs(echoTime-1.36f)<=window;
            if(!tolling && onBeat)
            {
                tolling=true;
                if(sound) sound.PlayOneShot(BossArt.Synth("handbell"),.41f);
            }
            echoPulse.rectTransform.sizeDelta=Vector2.one*Mathf.Lerp(204,87,echoTime/1.65f);
            echoStatus.color=echoPulse.color=onBeat ? Gold : Mint;
            echoKeys.text="[ "+HarborSettings.UseHint+" ]   Answer     /     "+echoCount+" of 2       [ "+
                (HarborSettings.UsingPad ? HarborSettings.CancelPad : "Esc")+" ]   Leave";
            if(echoTime>.48f) echoStatus.text=onBeat ? "Now!" : "Watch the ring";
            bool tap=HarborSettings.Interact || Input.GetKeyDown(KeyCode.Return) ||
                pad!=null && pad.buttonSouth.wasPressedThisFrame;
            if(!tap && echoTime<=1.65f) return;
            if(tap && (onBeat || shownGold))
            {
                if(++echoCount==2)
                {
                    Play();
                    game.World.ReleaseWinch(1);
                    return;
                }
                PlayChime();
                echoStatus.text="One more";
            }
            else echoStatus.text=tap ? "Too soon. Wait for gold." : "Listen again";
            tolling=false;
            echoTime=0;
        }

        WayfarerEnemy risingWhale;
        Sprite watchVictoryArt;

        // Stay on the actual map for the breach. The first toll already has
        // a story illustration, so no portrait covers the moving whale here.
        void OpenWatchCurtain()
        {
            risingWhale=game.World.RoomBoss;
            // Decode the full-size picture with the other encounter art.
            // Loading it on the lethal hit can skip the first turn on a slow disk.
            watchVictoryArt=HarborArt.Full(HarborAftermath.All[HarborAftermath.Bellmaw].art);
            float width=Mathf.Max(1280,root.rect.width), bottom=-Mathf.Max(720,root.rect.height)*.5f;
            var mask=Fill(root,Color.clear).rectTransform;
            stage=mask.gameObject.AddComponent<CanvasGroup>();
            Panel(mask,0,-bottom-30,width,60,Hex(0x07152c,.95f));
            Panel(mask,0,-bottom-60,width,2,Hex(0xc39854));
            Panel(mask,0,bottom+68,width,136,Hex(0x07152c,.95f));
            Panel(mask,0,bottom+136,width,2,Hex(0xc39854));
            Label(mask,HarborWorld.AtollName.ToUpperInvariant(),0,-bottom-30,560,38,20,Mint,
                TextAnchor.MiddleCenter,true).characterSpacing=9;
            var plate=Box(mask,"Voice of the deep",0,bottom+69,772,136);
            lettering=plate.gameObject.AddComponent<CanvasGroup>();
            Label(plate,HarborWorld.WatchBoss,0,20,540,70,49,Cream,TextAnchor.MiddleCenter,true).characterSpacing=4;
            for(int side=-1;side<=1;side+=2)
            {
                Panel(plate,side*248,18,181,2,Gold);
                Panel(plate,side*152,18,10,10,Gold).rectTransform.localRotation=Quaternion.Euler(0,0,45);
                Panel(plate,side*341,18,6,6,Mint).rectTransform.localRotation=Quaternion.Euler(0,0,45);
            }
            Label(plate,Themes[showId].omen,0,-32,760,38,22,Mint);
            skipHint=Label(mask,"",width*.5f-144,bottom+38,216,42,18,Cream,TextAnchor.MiddleRight);
        }

        void ShowWatchCurtain(float t)
        {
            float zoom=Mathf.SmoothStep(0,1,t/.22f)*(1-Mathf.SmoothStep(0,1,(t-.65f)/.35f));
            float beat=Mathf.Clamp01((t-.35f)/.15f);
            game.World.WatchCloseup(zoom,.13f*(1-beat)*Mathf.Sin(beat*18));
            risingWhale.WatchReveal(t);
            stage.alpha=Mathf.SmoothStep(0,1,t/.09f)*(1-Mathf.SmoothStep(0,1,(t-.83f)/.17f));
            lettering.alpha=Mathf.SmoothStep(0,1,(t-.27f)/.12f);
            string key=HarborSettings.UsingPad ? HarborSettings.ConfirmPad : "Enter";
            if(skipKey==key) return;
            skipKey=key;
            skipHint.text="[ "+key+" ]   Skip";
        }

        internal void WatchDive(WayfarerEnemy actor,Action finish)
        {
            game.Score.ReleaseBellmaw();
            Begin(Page.Release,finish,0);
            divingWhale=actor;
            diveTime=0;
            // Use the very same framing as the first illustration. The last
            // spray dissolves into it while the camera returns to the quay.
            stage=Fill(root,Color.clear).gameObject.AddComponent<CanvasGroup>();
            Backdrop(stage.transform,watchVictoryArt);
            stage.alpha=0;
            if(sound) sound.PlayOneShot(BossArt.Synth("bell song"),.46f);
        }

        void TickDive(bool skip)
        {
            if(diveTime==0)
            {
                // The lethal hit can also finish a counter on the calling frame.
                CombatJuice.ClearReadouts();
                if(HeroDefense.Instance) HeroDefense.Instance.ClearFeedback(cutaway:true);
                InlandFade.FinishEffects(InlandCombat.FxRoot);
                if(divingWhale) InlandFade.FinishEffects(divingWhale.transform.parent);
            }
            diveTime+=WatchMotion.CutawayStep;
            if(!skip && divingWhale && diveTime<WatchMotion.FarewellTime)
            {
                float zoom=Mathf.SmoothStep(0,1,diveTime/.51f)*(1-Mathf.SmoothStep(0,1,
                    (diveTime-1.49f)/(WatchMotion.FarewellTime-1.49f)));
                game.World.WatchCloseup(zoom,0,farewell:true);
                divingWhale.SurfaceFree(diveTime);
                stage.alpha=Mathf.SmoothStep(0,1,1-(WatchMotion.FarewellTime-diveTime)/.28f);
                return;
            }
            if(divingWhale)
            {
                game.World.WatchCloseup(0,0);
                Destroy(divingWhale.gameObject);
            }
            divingWhale=null;
            VictoryScene(HarborAftermath.Bellmaw,back);
        }
    }
}
