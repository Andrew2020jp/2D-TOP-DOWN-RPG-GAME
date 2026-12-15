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

        const int CategoryCount=4;
        static readonly string[] Categories={"Sound","Display","Controls","Gameplay"};
        static readonly string[] Descriptions={
            "Balance the music and sounds of the harbor.",
            "Preview changes for 12 seconds before keeping them.",
            "Select a key to rebind it. Matching keys swap places.",
            "Adjust feedback, exploration hints and equipment access."
        };
        int optionsTab;
        TMP_Text optionKeys;
        readonly TMP_Text[] keyLabels=new TMP_Text[HarborSettings.Labels.Length];

        // Pixel silhouettes drawn in the same palette as the menu trim.
        static readonly string[][] Symbols={
            new[]{"000010010","000110001","001110101","111110101","111110101","111110101","001110101","000110001","000010010"},
            new[]{"111111111","100000001","100000001","100000001","100000001","111111111","000010000","001111100","000000000"},
            new[]{"000000000","011111110","110000011","101000101","111101011","101000001","110111011","110000011","000000000"},
            new[]{"000010000","000111000","001011100","010011010","110010011","010110010","001110100","000111000","000010000"}
        };
        void CategoryIcon(Transform parent,int index,Color tint)
        {
            int y=16;
            foreach(string row in Symbols[index])
            {
                for(int col=0;col<row.Length;)
                {
                    if(row[col++]=='0') continue;
                    int start=col-1;
                    while(col<row.Length && row[col]=='1') col++;
                    Panel(parent,-87+2*(start+col-9),y,4*(col-start),4,tint);
                }
                y-=4;
            }
        }

        void OptionsKeys()
        {
            if(!optionKeys) return;
            if(optionsTab==2 && instructions) instructions.text=HarborSettings.UsingPad ?
                "D-pad     Up   Drink     /     Down   Buff     /     Left & Right   Weapons      •      R3   Swap" :
                "1 - 5   Equip      /      Scroll   Cycle      /      Middle click   Swap      /      "+
                (HarborSettings.HasSkillKey?"K   Skills":"Pause   Skills");
            optionKeys.text=HarborSettings.UsingPad ?
                HarborSettings.PadTabs+"   Tabs       D-pad   Navigate       "+HarborSettings.ConfirmPad+"   Select       "+HarborSettings.CancelPad+"   Back" :
                "Tab   Next tab       Arrows   Navigate       Enter   Select       Esc   Back";
        }

        void Settings(int tab, int selected=0, bool refresh=false)
        {
            Begin(Page.Settings,CloseSettings);
            optionsTab=tab;
            binding=-1;
            revertAt=0;
            if(!refresh)
            {
                resolution=HarborSettings.Resolution;
                fullscreen=HarborSettings.Fullscreen;
            }
            var frame=Frame(root,0,0,1184,654);
            var rail=Panel(frame,-440,39,262,532,Ink).transform;
            Panel(frame,-294,39,2,532,Edge);
            Label(rail,"Settings",0,211,222,57,37,Gold,TextAnchor.MiddleLeft,true);
            Panel(rail,0,169,218,2,Edge);
            for(int i=0;i<CategoryCount;i++)
            {
                int id=i;
                bool active=i==tab;
                var b=ActionButton(rail,"",0,112-i*76,236,()=>Settings(id,CategoryCount),active,63);
                b.name="Category "+Categories[i];
                CategoryIcon(b.transform,i,active?Ink:Mint);
                Label(b.transform,Categories[i],25,0,165,44,22,active?Ink:Cream,TextAnchor.MiddleLeft,true);
                if(active) Panel(b.transform,-115,0,6,61,Cream);
            }
            var art=Box(rail,"Harbor panorama",0,-205,234,99);
            art.gameObject.AddComponent<RectMask2D>();
            Panel(art,0,6,234,132,Color.white,HarborArt.Full("Harbor"));
            Panel(rail,0,-155,234,2,Gold);
            var body=Box(frame,"Options",143,0,830,600);
            Label(body,Categories[tab],-120,264,580,54,32,Cream,TextAnchor.MiddleLeft,true);
            Label(body,Descriptions[tab],-10,222,800,32,18,Grey,TextAnchor.MiddleLeft);
            Label(body,"0"+(tab+1)+"   /   04",327,262,162,40,19,Mint,TextAnchor.MiddleRight,true);
            Panel(body,0,192,820,2,Edge);
            if(tab==0)
            {
                Volume(body,"Master volume","All game audio",119,false);
                Volume(body,"Music volume","Background music",-4,true);
                var song=Panel(body,0,-155,820,123,Hex(0x203557)).transform;
                Panel(song,-408,0,4,123,Gold);
                Panel(song,-348,0,78,80,Color.white,HarborArt.Trail(10)).preserveAspect=true;
                Label(song,"NOW PLAYING",-106,23,380,26,15,Gold,TextAnchor.MiddleLeft,true);
                Label(song,game.Score ? game.Score.Title : "Original soundtrack",-73,-15,446,42,24,Cream,TextAnchor.MiddleLeft,true);
                ActionButton(song,"Music box",276,0,206,()=>MusicBox(),false,50);
            }
            if(tab==1)
            {
                var options=HarborSettings.Sizes;
                var size=options[resolution];
                Row(body,"Resolution","Screen width and height",128);
                ActionButton(body,"<",113,128,46,()=>{
                    resolution=(resolution+options.Length-1)%options.Length;
                    Settings(1,CategoryCount,true);
                },false,44);
                Label(body,size.x+" x "+size.y,235,128,184,46,22,Mint,TextAnchor.MiddleCenter,true);
                ActionButton(body,">",358,128,46,()=>{
                    resolution=(resolution+1)%options.Length;
                    Settings(1,CategoryCount+1,true);
                },false,44);
                Toggle(body,"Fullscreen","Use the whole display",23,fullscreen,()=>{fullscreen=!fullscreen; Settings(1,CategoryCount+2,true);});
                bool pending=fullscreen!=HarborSettings.Fullscreen || resolution!=HarborSettings.Resolution;
                var monitor=Panel(body,-293,-123,195,110,Edge).transform;
                Panel(monitor,0,0,185,100,Color.white,HarborArt.Full("Harbor"));
                Panel(monitor,0,-61,18,14,Edge);
                Panel(monitor,0,-69,80,5,Edge);
                Label(body,pending?"Pending changes":"Current display",12,-103,320,39,20,pending?Gold:Mint,TextAnchor.MiddleLeft,true);
                Label(body,fullscreen?"Fullscreen":"Windowed",12,-140,320,34,17,Grey,TextAnchor.MiddleLeft);
                ActionButton(body,"Apply display",267,-126,234,ApplyDisplay,pending,52);
            }
            if(tab==2) Bindings(body);
            if(tab==3)
            {
                Toggle(body,"Camera shake","Camera movement on heavy impacts",132,HarborSettings.Shake,()=>{HarborSettings.ToggleShake();Settings(3,CategoryCount,true);});
                Toggle(body,"Lightning flashes","Bright flashes during combat",31,HarborSettings.Flashes,()=>{HarborSettings.ToggleFlashes();Settings(3,CategoryCount+1,true);});
                Toggle(body,"Quest hints","Show objectives and guidance while exploring",-70,HarborSettings.ShowHints,()=>{HarborSettings.ToggleHints();Settings(3,CategoryCount+2,true);});
                Toggle(body,"Try all gear & skills","Temporary access to all gear and skills. Turn off to forge.",-171,game.AllAccess,()=>{game.ToggleAccess();Settings(3,CategoryCount+3,true);});
            }
            Panel(frame,0,-243,1130,2,Edge);
            ActionButton(frame,"Back",-440,-280,236,CloseSettings,false,44);
            optionKeys=Label(frame,"",143,-280,832,40,17,Grey,TextAnchor.MiddleCenter,true);
            OptionsKeys();
            Select(selected);
        }

        void Bindings(Transform body)
        {
            for(int i=0;i<=HarborSettings.Labels.Length;i++)
            {
                int id=i;
                float x=(id%2==0?-1:1)*208, y=161-(id/2)*43;
                Panel(body,x,y,405,39,Blue);
                bool mouse=id==HarborSettings.Labels.Length;
                string caption=mouse?"Attack / Guard":HarborSettings.Labels[id];
                if(id>=5 && id<=7 && !game.InMenu)
                    caption+="   /   "+(game.Progress.Skill(id-5)==HarborProgress.EmptySkill ? "Empty" : HarborSkills.All[game.Progress.Skill(id-5)].name);
                Label(body,caption,x-67,y,235,35,17,Cream,TextAnchor.MiddleLeft,true);
                string key=mouse?(HarborSettings.RightAttack?"RMB / LMB":"LMB / RMB"):HarborSettings.KeyName(id);
                var b=ActionButton(body,key,x+122,y,148,()=>{
                    if(mouse) { HarborSettings.ToggleAttack(); Settings(2,CategoryCount+id); return; }
                    if(binding>=0) keyLabels[binding].text=HarborSettings.KeyName(binding);
                    binding=id;
                    changedAt=Time.frameCount;
                    instructions.text="Press a key for "+HarborSettings.Labels[id]+". Esc cancels.";
                    instructions.color=Gold;
                    keyLabels[id].text="Press key...";
                },false,34);
                var text=b.GetComponentInChildren<TMP_Text>();
                text.color=Mint;
                if(!mouse) keyLabels[id]=text;
            }
            int swap=buttons.Count;
            ActionButton(body,"Pad guard   "+HarborSettings.PadGuardHint+"    /    Slot 5   "+HarborSettings.FifthHint,
                -211,-148,398,()=>{HarborSettings.SwapPadGuard();Settings(2,swap);},false,42);
            int reset=buttons.Count;
            ActionButton(body,"Reset controls",210,-148,398,()=>Confirm("Reset controls?",
                "Restore the default keyboard, mouse and gamepad bindings.","Reset",()=>{
                    HarborSettings.ResetKeys();Settings(2,reset);
                },()=>Settings(2,reset)),false,42);
            instructions=Label(body,"",0,-205,816,34,17,Grey);
        }

        void Row(Transform p,string name,string hint,float y)
        {
            Panel(p,0,y,820,88,Blue);
            Panel(p,-408,y,4,88,Mint);
            Label(p,name,-110,y+14,536,30,21,Cream,TextAnchor.MiddleLeft,true);
            Label(p,hint,-110,y-15,536,24,16,Grey,TextAnchor.MiddleLeft);
        }

        void Toggle(Transform p,string name,string hint,float y,bool on,Action change)
        {
            Row(p,name,hint,y);
            var toggle=ActionButton(p,"",292,y,172,change,false,42).transform;
            Panel(toggle,on?42:-42,0,80,34,on?Mint:Edge);
            Label(toggle,"Off",-42,0,77,30,17,on?Grey:Cream,TextAnchor.MiddleCenter,true);
            Label(toggle,"On",42,0,77,30,17,on?Ink:Grey,TextAnchor.MiddleCenter,true);
        }

        void Volume(Transform p,string name,string hint,float y,bool music)
        {
            float current=music?HarborSettings.Music:HarborSettings.Volume;
            Panel(p,0,y,820,104,Blue);
            Panel(p,-408,y,4,104,Mint);
            Label(p,name,-266,y+14,230,36,22,Cream,TextAnchor.MiddleLeft,true);
            Label(p,hint,-266,y-17,230,28,16,Grey,TextAnchor.MiddleLeft);
            var percent=Label(p,"",349,y,80,48,22,Mint,TextAnchor.MiddleRight,true);
            var track=Box(p,"Volume",75,y,310,44);
            Panel(track,0,0,310,44,Color.clear).raycastTarget=true;
            Panel(track,0,0,310,12,Ink);
            var fill=Fill(Box(track,"Progress",0,0,310,10),Mint);
            for(int i=1;i<20;i++) Panel(track,-155+i*15.5f,0,2,12,Blue);
            var thumb=Panel(Box(track,"Thumb bounds",0,0,310,30),0,0,14,0,Gold);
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
            ActionButton(p,"-", -120,y,44,()=>slider.value-=5,false,42);
            ActionButton(p,"+",270,y,44,()=>slider.value+=5,false,42);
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

        bool SettingsNavigation(Gamepad pad)
        {
            if(binding>=0 || revertAt>0) return false;
            int step=0;
            if(Input.GetKeyDown(KeyCode.Tab))
                step=Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)?-1:1;
            if(pad!=null && pad.leftShoulder.wasPressedThisFrame) step=-1;
            if(pad!=null && pad.rightShoulder.wasPressedThisFrame) step=1;
            if(step!=0)
            {
                int tab=(optionsTab+step+CategoryCount)%CategoryCount;
                Settings(tab,tab);
                return true;
            }
            Vector2 dir;
            if(Input.GetKeyDown(KeyCode.UpArrow) || (pad!=null && (pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame))) dir=Vector2.up;
            else if(Input.GetKeyDown(KeyCode.DownArrow) || (pad!=null && (pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame))) dir=Vector2.down;
            else if(Input.GetKeyDown(KeyCode.LeftArrow) || (pad!=null && (pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame))) dir=Vector2.left;
            else if(Input.GetKeyDown(KeyCode.RightArrow) || (pad!=null && (pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame))) dir=Vector2.right;
            else return false;

            int last=buttons.Count-1;
            if(focus<CategoryCount || focus==last)
            {
                if(dir==Vector2.right) Select(CategoryCount);
                if(dir==Vector2.up) Select(focus==last?CategoryCount-1:Mathf.Max(0,focus-1));
                if(dir==Vector2.down && focus!=last) Select(focus==CategoryCount-1?last:focus+1);
                return true;
            }
            int target=dir==Vector2.left?optionsTab:dir==Vector2.down?last:focus;
            float best=float.PositiveInfinity;
            for(int i=CategoryCount;i<last;i++)
            {
                Vector2 delta=buttons[i].transform.position-buttons[focus].transform.position;
                float along=Vector2.Dot(delta,dir);
                if(along<1 || (dir.x!=0 && Mathf.Abs(delta.y)>1)) continue;
                float score=along+Mathf.Abs(Vector2.Dot(delta,Vector2.Perpendicular(dir)))*2;
                if(score<best) { best=score; target=i; }
            }
            Select(target);
            return true;
        }

        bool Listen(bool cancel)
        {
            if(revertAt>0)
            {
                float left=revertAt-Time.unscaledTime;
                count.text="Reverting in "+Mathf.CeilToInt(left)+" seconds";
                if(left<=0) { Revert(); return true; }
            }
            if(binding<0) { OptionsKeys(); return false; }
            if(cancel) { Settings(2,CategoryCount+binding); return true; }
            var keyboard=Keyboard.current;
            if(keyboard==null) return true;
            foreach(var key in keyboard.allKeys)
            {
                if(!key.wasPressedThisFrame || !HarborSettings.Allowed(key.keyCode)) continue;
                HarborSettings.Assign(binding,key.keyCode);
                Settings(2,CategoryCount+binding);
                break;
            }
            return true;
        }
    }
}
