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

        internal void WatchDive(WayfarerEnemy actor,Action finish)
        {
            Begin(Page.Release,finish,0);
            divingWhale=actor;
            diveTime=0;
            if(sound) sound.PlayOneShot(BossArt.Synth("bell song"),.46f);
        }

        void TickDive(bool skip)
        {
            diveTime+=Time.unscaledDeltaTime;
            if(!skip && divingWhale && diveTime<2.1f)
            {
                divingWhale.SurfaceFree(diveTime);
                return;
            }
            if(divingWhale) Destroy(divingWhale.gameObject);
            divingWhale=null;
            VictoryScene(HarborAftermath.Bellmaw,back);
        }
    }
}
