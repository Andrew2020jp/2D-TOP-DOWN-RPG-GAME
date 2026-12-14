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
            var frame=Frame(root,0,0,1024,644);
            Label(frame,"Settings",-319,264,292,58,36,Gold,TextAnchor.MiddleLeft,true);
            string[] names={"Sound","Display","Controls"};
            for(int i=0;i<3;i++)
            {
                int index=i;
                float x=37+i*174;
                ActionButton(frame,names[i],x,264,162,()=>Settings(index,index),i==tab,46);
                if(i==tab) Panel(frame,x,224,162,4,Gold);
            }
            Panel(frame,0,221,930,2,Edge);
            Panel(frame,0,-213,930,2,Edge);
            string footer="Changes are saved when you leave.";
            if(tab==0)
            {
                Volume(frame,"Master volume","All game audio",141,false);
                Volume(frame,"Music volume","Relative to master volume",21,true);
                Panel(frame,0,-125,924,110,Blue);
                Panel(frame,-460,-125,4,110,Gold);
                Label(frame,"NOW PLAYING",-258,-105,340,22,15,Gold,TextAnchor.MiddleLeft,true);
                Label(frame,game.Score ? game.Score.Title : "Original soundtrack",-155,-140,546,38,24,Cream,TextAnchor.MiddleLeft,true);
                ActionButton(frame,"Music box",302,-125,250,()=>MusicBox(),false,48);
            }
            if(tab==1)
            {
                var options=HarborSettings.Sizes;
                var size=options[resolution];
                Row(frame,"Resolution","Choose a screen size",160);
                ActionButton(frame,"<",137,160,46,()=>{
                    resolution=(resolution+options.Length-1)%options.Length;
                    Settings(1,3,true);
                },false,40);
                Label(frame,size.x+" x "+size.y,272,160,194,42,22,Mint,TextAnchor.MiddleCenter,true);
                ActionButton(frame,">",405,160,46,()=>{
                    resolution=(resolution+1)%options.Length; Settings(1,4,true);
                },false,40);
                Toggle(frame,"Fullscreen","Use the whole display",80,fullscreen,()=>{fullscreen=!fullscreen; Settings(1,5,true);});
                Toggle(frame,"Camera shake","Movement on heavy impacts",0,HarborSettings.Shake,()=>{HarborSettings.ToggleShake();Settings(1,6,true);});
                Toggle(frame,"Lightning flashes","Bright flashes during combat",-80,HarborSettings.Flashes,()=>{HarborSettings.ToggleFlashes();Settings(1,7,true);});
                Toggle(frame,"Quest hints","Show guidance while exploring",-160,HarborSettings.ShowHints,()=>{HarborSettings.ToggleHints();Settings(1,8,true);});
                ActionButton(frame,"Apply display",340,-262,244,ApplyDisplay,true,48);
                footer="Apply to preview screen changes for 12 seconds.";
            }
            if(tab==2)
            {
                for(int i=0;i<=HarborSettings.Labels.Length;i++)
                {
                    int id=i;
                    float x=(id%2==0?-1:1)*234, y=184-(id/2)*45;
                    Panel(frame,x,y,452,41,Blue);
                    bool mouse=id==HarborSettings.Labels.Length;
                    string caption=mouse?"Attack / Guard":HarborSettings.Labels[id];
                    if(id>=5 && id<=7 && !game.InMenu)
                        caption+="   /   "+HarborSkills.All[game.Progress.Skill(id-5)].name;
                    Label(frame,caption,x-82,y,246,37,17,Cream,TextAnchor.MiddleLeft,true);
                    string key=mouse?(HarborSettings.RightAttack?"RMB / LMB":"LMB / RMB"):HarborSettings.KeyName(id);
                    var keyButton=ActionButton(frame,key,x+137,y,160,()=>{
                        if(mouse) { HarborSettings.ToggleAttack(); Settings(2,16); return; }
                        if(binding>=0)
                            buttons[3+binding].GetComponentInChildren<TMP_Text>().text=HarborSettings.KeyName(binding);
                        binding=id;
                        changedAt=Time.frameCount;
                        instructions.text="Press a new key to bind "+HarborSettings.Labels[id]+".    Esc cancels.";
                        instructions.color=Gold;
                        buttons[3+id].GetComponentInChildren<TMP_Text>().text="Press key...";
                    },false,35);
                    keyButton.GetComponentInChildren<TMP_Text>().color=Mint;
                }
                ActionButton(frame,"Pad guard   "+HarborSettings.PadGuardHint+"    /    Slot 5   "+HarborSettings.FifthHint,
                    -252,-145,408,()=>{HarborSettings.SwapPadGuard();Settings(2,17);},false,42);
                Label(frame,"1 - 5   Equip     /     Scroll   Cycle     /     MMB   Swap",214,-145,496,36,16,Grey);
                instructions=Label(frame,"Select a binding to change it. Keys already in use will swap.",0,-189,896,30,17,Grey);
                ActionButton(frame,"Reset controls",342,-262,240,()=>Confirm("Reset controls?",
                    "Restore the default keyboard, mouse and gamepad bindings.","Reset",()=>{
                        HarborSettings.ResetKeys();Settings(2,18);
                    },()=>Settings(2,18)),false,46);
                footer=HarborSettings.HasSkillKey ? "K   Skill book" : "Open Skills from the pause menu";
            }
            if(tab==0)
                ActionButton(frame,game.AllAccess?"All gear & skills: ON":"Unlock gear & skills",339,-262,252,()=>{
                    game.ToggleAccess();
                    Settings(0,6,true);
                },game.AllAccess,46);
            if(tab==0) footer=game.AllAccess?"Temporary access. Turn off to forge.":"Unlock all weapons and hero skills anytime.";
            ActionButton(frame,"Back",-364,-262,198,CloseSettings,false,46);
            Label(frame,footer,-20,-262,455,46,16,Grey);
            Select(selected);
        }

        void Row(Transform p,string name,string hint,float y)
        {
            Panel(p,0,y,924,72,Blue);
            Label(p,name,-238,y+12,380,30,20,Cream,TextAnchor.MiddleLeft,true);
            Label(p,hint,-238,y-14,380,24,15,Grey,TextAnchor.MiddleLeft);
        }

        void Toggle(Transform p,string name,string hint,float y,bool on,Action change)
        {
            Row(p,name,hint,y);
            var toggle=ActionButton(p,"",342,y,172,change,false,42).transform;
            Panel(toggle,on?42:-42,0,80,34,on?Mint:Edge);
            Label(toggle,"Off",-42,0,77,30,17,on?Grey:Cream,TextAnchor.MiddleCenter,true);
            Label(toggle,"On",42,0,77,30,17,on?Ink:Grey,TextAnchor.MiddleCenter,true);
        }

        void Volume(Transform p,string name,string hint,float y,bool music)
        {
            float current=music?HarborSettings.Music:HarborSettings.Volume;
            Panel(p,0,y,924,104,Blue);
            Panel(p,-460,y,4,104,Mint);
            Label(p,name,-278,y+14,300,36,22,Cream,TextAnchor.MiddleLeft,true);
            Label(p,hint,-278,y-17,300,28,16,Grey,TextAnchor.MiddleLeft);
            var percent=Label(p,"",390,y,80,48,22,Mint,TextAnchor.MiddleRight,true);
            var track=Box(p,"Volume",81,y,370,44);
            Panel(track,0,0,370,44,Color.clear).raycastTarget=true;
            Panel(track,0,0,370,12,Ink);
            var fill=Fill(Box(track,"Progress",0,0,370,10),Mint);
            var thumb=Panel(Box(track,"Thumb bounds",0,0,370,30),0,0,14,0,Gold);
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
            ActionButton(p,"-", -148,y,44,()=>slider.value-=5,false,42);
            ActionButton(p,"+",310,y,44,()=>slider.value+=5,false,42);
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
