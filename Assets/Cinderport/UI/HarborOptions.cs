using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        int binding=-1, resolution;
        bool fullscreen;
        float revertAt;
        TMP_Text instructions, count;
        int previousSize;
        bool previousFull;

        void CloseSettings()
        {
            binding=-1;
            revertAt=0;
            HarborSettings.Save();
            if(game.InMenu) Main(); else Pause();
        }

        void Settings(int tab, int selected=0, bool refresh=false)
        {
            Begin(Page.Settings,CloseSettings);
            binding=-1;
            revertAt=0;
            if(!refresh)
            {
                resolution=HarborSettings.Resolution;
                fullscreen=HarborSettings.Fullscreen;
            }
            var frame=Frame(root,0,0,810,622);
            Label(frame,"Settings",0,251,660,65,35,Gold,TextAnchor.MiddleCenter,true);
            string[] names={"Sound","Display","Controls"};
            for(int i=0;i<3;i++)
            {
                int index=i;
                ActionButton(frame,names[i],(i-1)*226,180,210,()=>Settings(index,index),i==tab,44);
            }
            Panel(frame,0,136,661,2,Edge);
            if(tab==0)
            {
                Volume(frame,"Master volume",70,false);
                Volume(frame,"Music volume",-22,true);
                Label(frame,"Music is mixed underneath the master volume.",0,-100,650,42,18,Grey);
                ActionButton(frame,"Music box",0,-164,310,()=>MusicBox(),false,45);
            }
            if(tab==1)
            {
                var options=HarborSettings.Sizes;
                var size=options[resolution];
                Label(frame,"Resolution",-195,86,273,40,19,Cream,TextAnchor.MiddleLeft,true);
                ActionButton(frame,"<",36,86,48,()=>{
                    resolution=(resolution+options.Length-1)%options.Length;
                    Settings(1,3,true);
                },false,40);
                Label(frame,size.x+" x "+size.y,168,86,204,40,20,Cream);
                ActionButton(frame,">",304,86,48,()=>{
                    resolution=(resolution+1)%options.Length; Settings(1,4,true);
                },false,40);
                Toggle(frame,"Fullscreen",34,fullscreen,()=>{fullscreen=!fullscreen; Settings(1,5,true);});
                Toggle(frame,"Camera shake",-18,HarborSettings.Shake,()=>{HarborSettings.ToggleShake();Settings(1,6,true);});
                Toggle(frame,"Lightning flash",-70,HarborSettings.Flashes,()=>{HarborSettings.ToggleFlashes();Settings(1,7,true);});
                Toggle(frame,"Quest hints",-122,HarborSettings.ShowHints,()=>{HarborSettings.ToggleHints();Settings(1,8,true);});
                ActionButton(frame,"Apply display",187,-186,285,ApplyDisplay,true,44);
            }
            if(tab==2)
            {
                for(int i=0;i<HarborSettings.Labels.Length;i++)
                {
                    int id=i;
                    float x=(id%2)*350-332, y=105-(id/2)*39;
                    string caption=HarborSettings.Labels[id];
                    if(id==4 || id==5) caption+="  (24 STA)";
                    if(id==6) caption+="  ("+HeroGrowth.LightningCost+" MP)";
                    if(id==7) caption+="  ("+HeroGrowth.ShieldCost+" MP)";
                    Label(frame,caption,x+67,y,134,40,17,Cream,TextAnchor.MiddleLeft).enableWordWrapping=false;
                    ActionButton(frame,HarborSettings.KeyName(id),x+227,y,163,()=>{
                        binding=id;
                        changedAt=Time.frameCount;
                        instructions.text="Press a letter, arrow, Space, Shift or Ctrl.  Esc cancels.";
                        instructions.color=Gold;
                    },false,35);
                }
                Label(frame,"Attack / Guard",93,-129,150,40,17,Cream,TextAnchor.MiddleLeft);
                ActionButton(frame,HarborSettings.RightAttack?"RMB / LMB":"LMB / RMB",245,-129,163,
                    ()=>{HarborSettings.ToggleAttack();Settings(2,16);},false,35);
                instructions=Label(frame,"Select a key to change it. Used keys swap.    Tab  Journal   /   Esc  Pause",0,-171,713,30,17,Grey);
                ActionButton(frame,"Pad guard   "+HarborSettings.PadGuardHint+"    /    Slot 5   "+HarborSettings.FifthHint,
                    -174,-205,318,()=>{HarborSettings.SwapPadGuard();Settings(2,17);},false,32);
                Label(frame,"1 - 5  Equip    /    Scroll  Cycle    /    MMB  Swap",175,-205,340,30,16,Mint);
                ActionButton(frame,"Reset controls",188,-249,274,()=>{HarborSettings.ResetKeys();Settings(2,18);},false,43);
            }
            ActionButton(frame,"Back",-213,-249,238,CloseSettings,false,43);
            Select(selected);
        }

        void Toggle(Transform p,string name,float y,bool on,Action change)
        {
            Label(p,name,-195,y,273,40,19,Cream,TextAnchor.MiddleLeft,true);
            ActionButton(p,on?"On":"Off",238,y,181,change,on,39);
        }

        void Volume(Transform p,string name,float y,bool music)
        {
            float current=music?HarborSettings.Music:HarborSettings.Volume;
            Label(p,name,-226,y,214,50,20,Cream,TextAnchor.MiddleLeft,true);
            var percent=Label(p,"",308,y,72,48,21,Mint,TextAnchor.MiddleRight,true);
            var track=Box(p,"Volume",63,y,312,36);
            var bg=Panel(track,0,0,312,15,Edge);
            bg.raycastTarget=true;
            var fill=Fill(Box(track,"Progress",0,0,312,11),Mint);
            var thumb=Panel(Box(track,"Thumb bounds",0,0,312,34),0,0,16,0,Gold);
            thumb.raycastTarget=true;
            var slider=track.gameObject.AddComponent<Slider>();
            slider.fillRect=fill.rectTransform;
            slider.handleRect=thumb.rectTransform;
            slider.targetGraphic=thumb;
            slider.navigation=new Navigation{mode=Navigation.Mode.None};
            slider.minValue=0;
            slider.maxValue=100;
            slider.wholeNumbers=true;
            slider.value=Mathf.Round(current*100);
            percent.text=slider.value+"%";
            slider.onValueChanged.AddListener(v=>{
                HarborSettings.SetVolume(v/100f,music);
                percent.text=v+"%";
            });
            ActionButton(p,"-", -126,y,40,()=>slider.value-=5,false,40);
            ActionButton(p,"+",248,y,40,()=>slider.value+=5,false,40);
        }

        void ApplyDisplay()
        {
            previousSize=HarborSettings.Resolution;
            previousFull=HarborSettings.Fullscreen;
            HarborSettings.Display(resolution,fullscreen);
            Begin(Page.Settings,Revert);
            var frame=Frame(root,0,0,524,276);
            Label(frame,"Keep this display?",0,75,432,48,27,Gold,TextAnchor.MiddleCenter,true);
            count=Label(frame,"",0,9,442,50,20,Cream);
            revertAt=Time.unscaledTime+12;
            ActionButton(frame,"Revert",-108,-72,196,Revert);
            ActionButton(frame,"Keep",108,-72,196,()=>{HarborSettings.Save(true);Settings(1,1);},true);
            Select(1);
        }

        void Revert()
        {
            HarborSettings.Display(previousSize,previousFull);
            Settings(1,1);
        }

        bool Listen(bool cancel)
        {
            if(revertAt>0)
            {
                float left=revertAt-Time.unscaledTime;
                count.text="Reverting in "+Mathf.CeilToInt(left)+" seconds";
                if(left<=0) { Revert(); return true; }
            }
            if(binding<0) return false;
            if(cancel) { Settings(2,3+binding); return true; }
            var keyboard=Keyboard.current;
            if(keyboard==null) return true;
            foreach(var key in keyboard.allKeys)
            {
                if(!key.wasPressedThisFrame || !HarborSettings.Allowed(key.keyCode)) continue;
                HarborSettings.Assign(binding,key.keyCode);
                Settings(2,3+binding);
                break;
            }
            return true;
        }
    }
}
