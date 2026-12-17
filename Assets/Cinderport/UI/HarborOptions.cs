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
            "Use left and right to adjust volume. Select to mute.",
            "Preview changes for 12 seconds before keeping them.",
            "Choose a key to rebind. Matching keys swap places.",
            "Adjust feedback, exploration hints and equipment access."
        };
        int optionsTab;
        bool padLayout;
        readonly Slider[] volumes=new Slider[2];
        readonly float[] audible={80,70};
        static Sprite headerFade;

        static Sprite HeaderFade()
        {
            if(headerFade) return headerFade;
            var texture=new Texture2D(128,1,TextureFormat.RGBA32,false) { wrapMode=TextureWrapMode.Clamp };
            for(int x=0;x<texture.width;x++)
                texture.SetPixel(x,0,new Color(1,1,1,1-Mathf.SmoothStep(0,1,x/127f)));
            texture.Apply(false,true);
            headerFade=Sprite.Create(texture,new Rect(0,0,128,1),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            return headerFade;
        }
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
            bool pad=HarborSettings.UsingPad;
            string move=pad?"D-pad / Stick":"WASD / Arrows";
            string tabs=pad?HarborSettings.PadTabs:"Tab";
            string ok=pad?HarborSettings.ConfirmPad:"Enter";
            string exit=pad?HarborSettings.CancelPad:"Esc";
            string action=optionsTab==0 && (focus==CategoryCount || focus==CategoryCount+1)
                ? (volumes[focus-CategoryCount].value>0?"Mute":"Unmute") : "Select";
            optionKeys.text=tabs+"   Tabs        "+move+"   Move / adjust        "+ok+"   "+action+"        "+exit+"   Back";
        }

        void Settings(int tab,int selected=0,bool refresh=false)
        {
            Begin(Page.Settings,CloseSettings);
            binding=-1;
            revertAt=0;
            if(!refresh)
            {
                resolution=HarborSettings.Resolution;
                fullscreen=HarborSettings.Fullscreen;
            }
            if(tab==2 && !refresh) padLayout=HarborSettings.UsingPad;
            optionsTab=tab;
            var frame=Frame(root,0,0,1116,660);
            var header=Panel(frame,0,259,1080,106,Ink).rectTransform;
            header.gameObject.AddComponent<RectMask2D>();
            Panel(header,230,4,620,349,Color.white,HarborArt.Full("Harbor"));
            Panel(header,80,0,322,106,Ink,HeaderFade());
            Label(header,"Settings",-262,14,486,56,39,Gold,TextAnchor.MiddleLeft,true);
            instructions=Label(header,tab==2 && padLayout?"Controller layout and shortcuts":Descriptions[tab],
                -184,-24,640,35,18,Cream,TextAnchor.MiddleLeft);
            Panel(frame,0,205,1080,2,Gold);
            for(int i=0;i<CategoryCount;i++)
            {
                int id=i;
                bool active=i==tab;
                var b=ActionButton(frame,"",(i-1.5f)*270,162,258,()=>OpenCategory(id,true),active,56);
                b.name="Category "+Categories[i];
                CategoryIcon(b.transform,i,active?Ink:Mint);
                Label(b.transform,Categories[i],28,0,156,44,22,active?Ink:Cream,TextAnchor.MiddleLeft,true);
            }

            if(tab==0)
            {
                Volume(frame,"Master volume","All game audio",29,false);
                Volume(frame,"Music volume","Background music",-134,true);
            }
            if(tab==1) DisplayRows(frame);
            if(tab==2) Bindings(frame);
            if(tab==3)
            {
                Toggle(frame,"Camera shake","Camera movement on heavy impacts",90,HarborSettings.Shake,HarborSettings.ToggleShake);
                Toggle(frame,"Lightning flashes","Bright flashes during combat",18,HarborSettings.Flashes,HarborSettings.ToggleFlashes);
                Toggle(frame,"Quest hints","Show objectives and guidance while exploring",-54,HarborSettings.ShowHints,HarborSettings.ToggleHints);
                if(game.PreviewLocked)
                {
                    var row=OptionRow(frame,"Try all gear & skills","Repair the compass with Nessa to enable previews.",-126,()=>{},66);
                    row.GetComponent<Button>().interactable=false;
                    Label(row,"Locked",379,0,202,46,19,Grey,TextAnchor.MiddleCenter,true);
                }
                else Toggle(frame,"Try all gear & skills",game.InMenu ? "Free roam preference. New stories start with Ember." :
                    "Temporary access only. Turn off to forge equipment.",-126,game.AllAccess,game.ToggleAccess);
                Toggle(frame,"Auto lock after a kill","When a locked foe falls, target the nearest visible enemy.",-198,HarborSettings.AutoLock,HarborSettings.ToggleAutoLock);
            }
            Panel(frame,0,-245,1068,2,Edge);
            ActionButton(frame,"Back",-443,-281,182,CloseSettings,false,46);
            optionKeys=Label(frame,"",97,-281,864,44,18,Cream,TextAnchor.MiddleCenter,true);
            OptionsKeys();
            Select(selected);
        }

        void OpenCategory(int tab,bool enter)
        {
            if(tab==2 && optionsTab!=2) padLayout=HarborSettings.UsingPad;
            int target=enter?CategoryCount:tab;
            if(optionsTab==tab) Select(target);
            else Settings(tab,target,true);
        }

        Transform OptionRow(Transform parent,string name,string hint,float y,Action choose,float height=78)
        {
            var row=ActionButton(parent,"",0,y,1068,choose,false,height);
            row.name=name;
            Label(row.transform,name,-185,14,614,32,22,Cream,TextAnchor.MiddleLeft,true);
            Label(row.transform,hint,-185,-15,614,26,17,Grey,TextAnchor.MiddleLeft);
            return row.transform;
        }

        // Pointer shortcuts belong to a single focusable row.
        void Arrow(Transform parent,string text,float x,Action click)
        {
            var image=Panel(parent,x,0,50,48,Ink);
            image.raycastTarget=true;
            var b=image.gameObject.AddComponent<Button>();
            b.targetGraphic=image;
            b.navigation=new Navigation{mode=Navigation.Mode.None};
            b.onClick.AddListener(()=>click());
            Label(image.transform,text,0,1,44,40,24,Mint,TextAnchor.MiddleCenter,true);
        }

        void Toggle(Transform parent,string name,string hint,float y,bool on,Action change)
        {
            int tab=optionsTab,index=buttons.Count;
            var row=OptionRow(parent,name,hint,y,()=>{
                change();
                Settings(tab,index,true);
            },tab==3 ? 66 : 78);
            Panel(row,379,0,202,46,Ink);
            Panel(row,on?429:329,0,96,40,on?Mint:Grey);
            Label(row,"Off",329,0,88,34,19,on?Grey:Ink,TextAnchor.MiddleCenter,true);
            Label(row,"On",429,0,88,34,19,on?Ink:Grey,TextAnchor.MiddleCenter,true);
        }

        void DisplayRows(Transform frame)
        {
            var size=HarborSettings.Sizes[resolution];
            var row=OptionRow(frame,"Resolution","Screen width and height",65,()=>ResizeStep(1),96);
            Arrow(row,"<",169,()=>ResizeStep(-1));
            Label(row,size.x+" x "+size.y,314,0,214,46,24,Mint,TextAnchor.MiddleCenter,true);
            Arrow(row,">",459,()=>ResizeStep(1));
            Toggle(frame,"Fullscreen","Use the whole display",-48,fullscreen,()=>fullscreen=!fullscreen);
            bool pending=fullscreen!=HarborSettings.Fullscreen || resolution!=HarborSettings.Resolution;
            var apply=ActionButton(frame,"",0,-170,1068,ApplyDisplay,false,104).transform;
            Label(apply,pending?"Pending changes":"Current display",-182,15,620,34,22,pending?Gold:Cream,TextAnchor.MiddleLeft,true);
            Label(apply,size.x+" x "+size.y+(fullscreen?"    /    Fullscreen":"    /    Windowed"),-182,-16,620,34,18,Grey,TextAnchor.MiddleLeft);
            Label(apply,"Apply display    >",333,0,300,44,22,pending?Gold:Mint,TextAnchor.MiddleRight,true);
        }

        void ResizeStep(int step)
        {
            int n=HarborSettings.Sizes.Length;
            resolution=(resolution+step+n)%n;
            Settings(1,CategoryCount,true);
        }

        void Volume(Transform p,string name,string hint,float y,bool music)
        {
            int index=buttons.Count;
            int channel=music?1:0;
            var row=OptionRow(p,name,hint,y,()=>{
                var control=volumes[channel];
                if(control.value>0)
                {
                    audible[channel]=control.value;
                    control.value=0;
                }
                else control.value=audible[channel];
            },130);
            var percent=Label(row,"",460,0,90,48,22,Mint,TextAnchor.MiddleRight,true);
            var track=Box(row,"Volume",125,0,406,54);
            Panel(track,0,0,406,54,Color.clear).raycastTarget=true;
            Panel(track,0,0,406,16,Ink);
            var fill=Fill(Box(track,"Progress",0,0,406,14),Mint);
            for(int i=1;i<20;i++) Panel(track,-203+i*20.3f,0,2,16,Blue);
            var thumb=Panel(Box(track,"Thumb bounds",0,0,406,34),0,0,14,0,Gold);
            thumb.raycastTarget=true;
            var slider=track.gameObject.AddComponent<Slider>();
            volumes[channel]=slider;
            slider.fillRect=fill.rectTransform;
            slider.handleRect=thumb.rectTransform;
            slider.targetGraphic=thumb;
            slider.navigation=new Navigation{mode=Navigation.Mode.None};
            slider.maxValue=100;
            slider.wholeNumbers=true;
            slider.value=Mathf.Round((music?HarborSettings.Music:HarborSettings.Volume)*100);
            percent.text=slider.value+"%";
            slider.onValueChanged.AddListener(v=>{
                Select(index);
                HarborSettings.SetVolume(v/100f,music);
                percent.text=v+"%";
            });
            Arrow(row,"-",-135,()=>slider.value-=5);
            Arrow(row,"+",385,()=>slider.value+=5);
        }

        string SpellBinding(int slot)
        {
            var solo=HarborWorld.Solo;
            if(solo) return HarborCompanions.SkillNames[solo.SoloId*3+slot];
            string title="Spell "+(slot+1);
            if(game.InMenu) return title;
            int id=game.Progress.Skill(slot);
            return title+"   /   "+(id==HarborProgress.EmptySkill?"Empty":HarborSkills.Get(id).name);
        }

        void ControllerBindings(Transform body)
        {
            bool ps=HarborSettings.PlayStation, direct=HarborSettings.DirectSpells;
            var solo=HarborWorld.Solo;
            if(solo)
                Label(body,HarborCompanions.All[solo.SoloId].name+"    /    Two active skills and one passive",0,59,1066,34,18,Gold);
            else
            {
                int index=buttons.Count;
                var layout=ActionButton(body,"",0,59,1066,()=>{
                    HarborSettings.ToggleDirectSpells();
                    Settings(2,index,true);
                },false,35).transform;
                layout.name="Spell controls";
                Label(layout,"Spell controls",-370,0,280,29,18,Cream,TextAnchor.MiddleLeft,true);
                Label(layout,direct?"One button per spell":"Select a spell, then cast it",-24,0,395,29,17,Grey);
                Label(layout,direct?"<    Direct cast    >":"<    Cycle and cast    >",345,0,326,29,18,Mint,TextAnchor.MiddleRight,true);
            }

            int i=0;
            void Entry(string action,string key)
            {
                var row=Panel(body,i%2==0?-270:270,20-i/2*29,526,26,Blue).transform;
                Label(row,action,-110,0,268,24,17,Cream,TextAnchor.MiddleLeft,true);
                Label(row,key,140,0,208,24,17,Mint,TextAnchor.MiddleRight,true);
                i++;
            }
            Entry("Move","Left stick");
            Entry("Aim / Change target","Right stick");
            Entry("Light / Heavy",ps?"R1 / R2":"RB / RT");
            Entry("Guard",HarborSettings.PadGuardHint);
            Entry("Interact / Confirm",HarborSettings.ConfirmPad);
            Entry("Roll / Back",HarborSettings.CancelPad);
            if(solo || direct)
            {
                Entry(SpellBinding(0),HarborSettings.PadSkill(0));
                Entry(SpellBinding(1),HarborSettings.PadSkill(1));
                Entry(SpellBinding(2),solo?"Passive":HarborSettings.PadSkill(2));
            }
            else
            {
                Entry("Switch weapon",HarborSettings.PadSkill(0));
                Entry("Next equipped spell",HarborSettings.PadSkill(1));
                Entry("Cast selected spell",HarborSettings.PadSkill(2));
            }
            Entry("Lock / Release target",HarborSettings.PadLockHint);
            if(!solo)
            {
                if(direct) Entry("Switch weapon",HarborSettings.PadSwapHint);
                Entry("Drink potion","D-pad Up");
                Entry("Use buff","D-pad Down");
                Entry("Next potion","D-pad Left");
                Entry("Next buff","D-pad Right");
            }
            if(direct && !solo) Entry("Map / Pause",ps?"Share / Options":"View / Menu");
            else
            {
                Entry("Map",ps?"Share":"View");
                Entry("Pause",ps?"Options":"Menu");
            }
        }

        void Bindings(Transform body)
        {
            bool ps=HarborSettings.PlayStation;
            string scheme=padLayout?(ps?"PlayStation":"Xbox"):"Keyboard & mouse";
            ActionButton(body,"<    "+scheme+"    >",-360,100,346,()=>{
                padLayout=!padLayout;
                Settings(2,CategoryCount,true);
            },false,40);
            Label(body,padLayout?"Select to view keyboard bindings":"Select to view controller buttons",
                170,100,650,38,18,Mint,TextAnchor.MiddleLeft,true);
            if(padLayout) ControllerBindings(body);
            else for(int i=0;i<=HarborSettings.Labels.Length;i++)
            {
                int id=i,index=buttons.Count;
                bool mouse=id==HarborSettings.Labels.Length;
                string caption=mouse?"Attack / Guard":id==9?"Switch weapon   /   1, 2 or wheel":id>=5 && id<=7?SpellBinding(id-5):HarborSettings.Labels[id];
                bool unavailable=HarborWorld.Solo && (id==7 || id==9 || id==10 || id==13);
                var row=ActionButton(body,"",i%2==0?-270:270,60-i/2*35,526,()=>{
                    if(mouse) { HarborSettings.ToggleAttack(); Settings(2,index,true); return; }
                    if(binding>=0) keyLabels[binding].text=HarborSettings.KeyName(binding);
                    Select(index);
                    binding=id;
                    changedAt=Time.frameCount;
                    instructions.text="Press a key for "+caption+". Esc cancels.";
                    instructions.color=Gold;
                    keyLabels[id].text="Press key...";
                },false,32);
                row.name=caption;
                row.interactable=!unavailable;
                Label(row.transform,caption,-70,0,346,30,17,unavailable?Grey:Cream,TextAnchor.MiddleLeft,true);
                string key=unavailable?(id==7?"Passive":"Hero only"):
                    mouse?(HarborSettings.RightAttack?"RMB / LMB":"LMB / RMB"):HarborSettings.KeyName(id);
                var text=Label(row.transform,key,174,0,136,30,17,unavailable?Grey:Mint,TextAnchor.MiddleRight,true);
                if(!mouse) keyLabels[id]=text;
            }
            int swap=buttons.Count;
            ActionButton(body,"Guard   "+HarborSettings.PadGuardHint+"    /    Switch to "+HarborSettings.AlternateGuardHint,
                -270,-219,526,()=>{HarborSettings.SwapPadGuard();Settings(2,swap,true);},false,35);
            int reset=buttons.Count;
            ActionButton(body,"Reset controls",270,-219,526,()=>Confirm("Reset controls?",
                "Restore the default keyboard, mouse and gamepad bindings.","Reset",()=>{
                    HarborSettings.ResetKeys();Settings(2,reset,true);
                },()=>Settings(2,reset,true)),false,35);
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

        bool SettingsNavigation(Gamepad pad,Vector2 dir)
        {
            if(revertAt>0) return false;
            int step=0;
            var keys=Keyboard.current;
            if(keys!=null && keys.tabKey.wasPressedThisFrame) step=keys.shiftKey.isPressed?-1:1;
            if(pad!=null && pad.leftShoulder.wasPressedThisFrame) step=-1;
            if(pad!=null && pad.rightShoulder.wasPressedThisFrame) step=1;
            if(step!=0)
            {
                OpenCategory((optionsTab+step+CategoryCount)%CategoryCount,focus>=CategoryCount);
                return true;
            }
            if(dir==Vector2.zero) return false;
            if(focus<CategoryCount)
            {
                if(dir.x!=0) OpenCategory((focus+(int)dir.x+CategoryCount)%CategoryCount,false);
                if(dir.y<0) Select(CategoryCount);
                return true;
            }
            if(dir.y!=0)
            {
                int next=AdjacentButton(dir,CategoryCount,buttons.Count);
                Select(dir.y>0 && next==focus?optionsTab:next);
                return true;
            }
            int row=focus-CategoryCount;
            if(focus==buttons.Count-1) return true;
            if(optionsTab==0 && row<2) volumes[row].value+=dir.x*5;
            else if(optionsTab==1 && row==0) ResizeStep((int)dir.x);
            else if((optionsTab==1 && row==1) || optionsTab==3)
            {
                bool on=optionsTab==1 ? fullscreen : row==0 ? HarborSettings.Shake :
                    row==1 ? HarborSettings.Flashes : row==2 ? HarborSettings.ShowHints : row==3 ? game.AllAccess : HarborSettings.AutoLock;
                if(on!=(dir.x>0)) buttons[focus].onClick.Invoke();
            }
            else if(optionsTab==2 && row==0)
            {
                if(padLayout!=(dir.x>0)) buttons[focus].onClick.Invoke();
            }
            else if(optionsTab==2 && padLayout && row==1 && !HarborWorld.Solo)
            {
                if(HarborSettings.DirectSpells!=(dir.x>0)) buttons[focus].onClick.Invoke();
            }
            else Select(AdjacentButton(dir,CategoryCount,buttons.Count));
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
            if(binding<0) { if(revertAt<=0) OptionsKeys(); return false; }
            if(cancel) { Settings(2,CategoryCount+1+binding,true); return true; }
            var keyboard=Keyboard.current;
            if(keyboard==null) return true;
            foreach(var key in keyboard.allKeys)
            {
                if(!key.wasPressedThisFrame || !HarborSettings.Allowed(key.keyCode)) continue;
                HarborSettings.Assign(binding,key.keyCode);
                Settings(2,CategoryCount+1+binding,true);
                break;
            }
            return true;
        }
    }
}
