using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Cinderport
{
    public sealed partial class HarborUI : MonoBehaviour
    {
        enum Page { None, Main, Play, Pause, Equipment, Settings, Dialog, Journal, Level, Confirm, Victory, Loading }
        Page page;
        HarborGame game => HarborGame.Instance;
        int changedAt, talkId, line;
        string[] lines;
        Action back, advance;
        TMP_Text toast, prompt, objective, bossName, hint;
        RectTransform bossMeter;
        float toastEnd;

        internal void Clear()
        {
            page=Page.None;
            buttons.Clear();
            focus=0;
            back=advance=null;
            changedAt=Time.frameCount;
            foreach(Transform t in root) { t.gameObject.SetActive(false); Destroy(t.gameObject); }
        }

        void Begin(Page next, Action goBack=null)
        {
            Clear();
            page=next;
            back=goBack;
            if(!EventSystem.current)
                new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
            if(EventSystem.current)
            {
                EventSystem.current.sendNavigationEvents=next==Page.Play;
                EventSystem.current.SetSelectedGameObject(null);
            }
            Time.timeScale=game.InMenu || next==Page.Play || next==Page.Loading ? 1 : 0;
            game.SuppressInput();
            if(game.InMenu) Backdrop();
            if(next!=Page.Main && next!=Page.Play)
                Fill(root,Hex(0x060c20,next==Page.Loading?1:.69f),true);
        }

        void Update()
        {
            HarborSettings.UpdateDevice();
            if (game.Busy || Time.frameCount<=changedAt || page==Page.None || page==Page.Loading) return;
            var pad=Gamepad.current;
            bool escape=Input.GetKeyDown(KeyCode.Escape) || (pad!=null && pad.startButton.wasPressedThisFrame);
            bool journal=Input.GetKeyDown(KeyCode.Tab) || (pad!=null && pad.selectButton.wasPressedThisFrame);
            bool level=HarborSettings.LevelShortcut;
            if(page==Page.Play)
            {
                if(!PlayerHealth.Instance || Time.timeScale==0) return;
                if(PlayerHealth.Instance.isDead) { UpdateVitals(); return; }
                UpdateHud();
                if(game.World && game.World.Boss && game.World.Boss.IsDefeated) return;
                if(escape) { Pause(); return; }
                if(journal) { Journal(); return; }
                if(level) { LevelUp(Play); return; }
                if(HarborSettings.Equipment) { Equipment(Play); return; }
                if(game.World && HarborSettings.Interact) game.Interact(game.World.Nearby);
                return;
            }
            if(page==Page.Settings && Listen(escape || (pad!=null && pad.buttonEast.wasPressedThisFrame))) return;
            if(escape || (journal && page==Page.Journal) || (level && page==Page.Level) ||
               (page==Page.Equipment && HarborSettings.Equipment) ||
               (page!=Page.Dialog && pad!=null && pad.buttonEast.wasPressedThisFrame))
            {
                back?.Invoke();
                return;
            }
            if(page==Page.Dialog && HarborSettings.Interact) { advance?.Invoke(); return; }
            if(buttons.Count==0) return;
            var evt=EventSystem.current;
            if(evt && evt.currentSelectedGameObject)
            {
                int selected=buttons.FindIndex(b=>b && b.gameObject==evt.currentSelectedGameObject);
                if(selected>=0) focus=selected;
            }
            bool previous = Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.LeftArrow);
            bool next = Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.RightArrow);
            if(pad!=null)
            {
                previous |= pad.dpad.up.wasPressedThisFrame || pad.dpad.left.wasPressedThisFrame ||
                    pad.leftStick.up.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame;
                next |= pad.dpad.down.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame ||
                    pad.leftStick.down.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame;
            }
            if(previous != next) Select(focus+(next ? 1 : -1));
            if(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
                (pad!=null && pad.buttonSouth.wasPressedThisFrame)) buttons[focus].onClick.Invoke();
        }

        internal void Main()
        {
            Begin(Page.Main);
            var column=Box(root,"Title",-327,0,510,640);
            Panel(column,-165,219,87,2,Gold);Panel(column,165,219,87,2,Gold);
            Label(column,"2D   TOP   DOWN   RPG",0,219,235,32,18,Cream,TextAnchor.MiddleCenter,true);
            Panel(column,0,149,500,80,Color.white,Wordmark());
            bool saved=game.LastSave!=null;
            float y=saved?53:25;
            if(saved)
            {
                ActionButton(column,"Continue",0,y,312,()=>game.Continue(),true,54);
                y-=65;
            }
            ActionButton(column,"Visit Cinderport",0,y,312,()=>{
                if(game.LastSave==null) game.StartNew(true);
                else if(game.LastSave.scene==HarborWorld.Names[0]) game.Continue(true);
                else Confirm("Sail to Cinderport?", "Keep your equipment and gold. Your checkpoint will move to the port.",
                    "Sail",()=>game.Continue(true),Main);
            },!saved,54);
            ActionButton(column,"New Game",0,y-65,312,()=>{
                if(game.LastSave==null) game.StartNew(false);
                else Confirm("Start a new game?", "This replaces your current save, including Cinderport progress.",
                    "Start over",()=>game.StartNew(false),Main);
            },false,54);
            ActionButton(column,"Settings",0,y-130,312,()=>Settings(0),false,54);
            ActionButton(column,"Quit",0,y-195,312,()=>Application.Quit(),false,54);
            if(saved) Label(column,"Last save   /   "+game.LastSave.scene,0,-269,470,34,17,Grey);
            Select(0);
        }

        internal void Loading(string name)
        {
            Begin(Page.Loading);
            Label(root,name,0,8,900,70,35,Cream,TextAnchor.MiddleCenter,true);
            Panel(root,0,-39,118,3,Gold);
        }

        void Confirm(string title,string message,string yes,Action agree,Action cancel)
        {
            Begin(Page.Confirm,cancel);
            var frame=Frame(root,0,0,560,285);
            Label(frame,title,0,79,490,50,29,Gold,TextAnchor.MiddleCenter,true);
            Label(frame,message,0,8,450,80,20,Cream);
            ActionButton(frame,"Cancel",-111,-82,204,cancel);
            ActionButton(frame,yes,111,-82,204,agree,true);
            Select(0);
        }

        internal void Play()
        {
            Begin(Page.Play);
            var world=game.World;
            BuildVitals();
            if(game.Area<=0)
            {
                if(world)
                {
                    prompt=HudText(0,-207,380,40,18,Cream);
                    prompt.transform.parent.gameObject.SetActive(false);
                }
                objective=HudText(0,315,498,44,17,Cream);
                objective.transform.parent.gameObject.SetActive(false);
            }
            else
            {
                var plate=Panel(root,0,306,510,78,Hex(0x0c0f24,.91f)).rectTransform;
                bossName=Label(plate,"",0,15,480,36,22,Cream,TextAnchor.MiddleCenter,true);
                Panel(plate,0,-15,466,16,Hex(0x5b505f));
                Panel(plate,0,-15,462,12,Ink);
                bossMeter=Panel(plate,0,-15,460,10,game.Area==1?Hex(0xfd854a):Mint).rectTransform;
                bossMeter.pivot=new Vector2(0,.5f);
                bossMeter.anchoredPosition=new Vector2(-230,-15);
                hint=HudText(0,242,505,36,17,Cream);
            }
            toast=HudText(0,-149,620,40,19,Mint);
            toast.transform.parent.gameObject.SetActive(false);
            toastEnd=0;
            UpdateHud();
        }

        TMP_Text HudText(float x,float y,float w,float h,int size,Color c)
        {
            var plate=Panel(root,x,y,w,h,Hex(0x0c122a,.91f));
            Panel(plate.transform,-w/2+2,0,4,h,Gold);
            return Label(plate.transform,"",0,0,w-20,h-4,size,c,TextAnchor.MiddleCenter,true);
        }

        void UpdateHud()
        {
            UpdateVitals();
            var world=game.World;
            if(toast) toast.transform.parent.gameObject.SetActive(Time.unscaledTime<toastEnd);
            if(prompt && world)
            {
                int near=world.Nearby;
                prompt.transform.parent.gameObject.SetActive(near>=0);
                if(near>=0)
                {
                    string action=near==6 ? (game.Area==0?"Sail to the forest":"Sail to Cinderport") :
                        near<4 ? "Talk to "+HarborLore.Name(near) :
                        (game.Progress.CanEnter(near-4)?"Enter ":"Sealed  /  ")+HarborWorld.Names[near-3];
                    prompt.text="[ "+(HarborSettings.UsingPad ? "B" : HarborSettings.KeyName(8))+" ]    "+action;
                }
            }
            if(objective)
            {
                objective.transform.parent.gameObject.SetActive(HarborSettings.ShowHints && (game.Area==0 || game.SceneName==HarborGame.Home));
                objective.text=game.Area==0 ? HarborLore.Objective(game.Progress.stage)
                    : HarborSettings.UsingPad ? "Ferry near spawn    /    View  Journal    /    Start  Pause" :
                    "Ferry near spawn    /    Tab  Journal    /    Esc  Pause";
            }
            if(bossName && world && world.Boss)
            {
                var boss=world.Boss;
                bossName.text=boss.Title+"     /     Phase "+boss.Phase+"     /     "+boss.Health+" HP";
                bossMeter.sizeDelta=new Vector2(460f*boss.Health/boss.MaxHealth,10f);
                hint.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(boss.Hint));
                hint.text=boss.Hint;
            }
        }

        internal void Notify(string message)
        {
            if(!toast) return;
            toast.text=message;
            toastEnd=Time.unscaledTime+3;
            toast.transform.parent.gameObject.SetActive(true);
        }

        void Pause()
        {
            Begin(Page.Pause,Play);
            bool travel=game.Area>=0;
            var panel=Frame(root,0,0,440,travel?648:592);
            Label(panel,"Paused",0,travel?260:232,375,64,36,Gold,TextAnchor.MiddleCenter,true);
            float y=travel?192:164;
            ActionButton(panel,"Resume",0,y,330,Play,true);
            y-=59;
            ActionButton(panel,game.Growth.Ready ? "Level up    /    Ready" : "Level up    /    Lv. "+game.Growth.Level,
                0,y,330,()=>LevelUp(Pause),game.Growth.Ready);
            string equipment = HarborSettings.UsingPad ? "Equipment" : "Equipment    /    " + HarborSettings.KeyName(10);
            ActionButton(panel,equipment,0,y-59,330,()=>Equipment(Pause));
            y-=59;
            ActionButton(panel,"Quest journal",0,y-59,330,Journal);
            ActionButton(panel,"Settings",0,y-118,330,()=>Settings(0));
            ActionButton(panel,"Save game",0,y-177,330,()=>{
                game.Save(); Play(); Notify(game.Area>0?"Saved. Continue from Cinderport.":"Game saved.");
            });
            if(travel)
            {
                bool inFight=game.Area>0;
                ActionButton(panel,inFight?"Retreat to Cinderport":"Return to forest",0,y-236,330,
                    ()=>game.Travel(inFight?HarborWorld.Names[0]:HarborGame.Home));
                y-=59;
            }
            ActionButton(panel,"Save and leave",0,y-236,330,game.QuitToMenu);
            Select(0);
        }

        void Journal()
        {
            Action close=page==Page.Pause?(Action)Pause:Play;
            Begin(Page.Journal,close);
            var card=Frame(root,0,0,685,510);
            Label(card,"The harbor beacon",0,187,600,58,34,Gold,TextAnchor.MiddleCenter,true);
            int current=game.Progress.stage;
            for(int i=0;i<4;i++)
            {
                float y=111-i*49;
                Label(card,i<current?"Done":i==current?"Next":"--",-232,y,83,32,17,i<=current?Mint:Grey,TextAnchor.MiddleLeft,true);
                Label(card,HarborLore.Objective(i),38,y,466,40,18,i==current?Cream:Grey,TextAnchor.MiddleLeft);
            }
            Label(card,"Forge   "+game.Progress.forgeRank+" / "+HarborProgress.MaxRank+
                "       |       Harbor damage bonus   +"+game.Progress.AttackBonus,0,-102,580,38,18,Mint);
            ActionButton(card,"Back",0,-177,212,close,true);
            Select(0);
        }

        internal void Talk(int npc)
        {
            talkId=npc;
            lines=HarborLore.Talk(npc,game.Progress.stage);
            line=0;
            Dialogue();
        }

        void Dialogue()
        {
            Begin(Page.Dialog,Play);
            var frame=Frame(root,0,-151,840,304);
            var image=Panel(frame,-309,12,128,160,Color.white,HarborArt.Citizen(talkId,true));
            image.preserveAspect=true;
            Label(frame,HarborLore.Name(talkId),76,93,562,43,27,Gold,TextAnchor.MiddleLeft,true);
            Label(frame,HarborLore.Role(talkId),171,93,372,35,17,Mint,TextAnchor.MiddleRight);
            Label(frame,lines[line],76,21,562,87,21,Cream,TextAnchor.MiddleLeft);
            bool end=line+1==lines.Length;
            string text="Next";
            if(end)
            {
                var p=game.Progress;
                text=talkId==0 && p.stage==0?"Accept charter":
                    talkId==0 && p.stage==3?"Collect bounty":
                    talkId==1 && p.forgeRank<HarborProgress.MaxRank?"Temper  /  "+p.Price+" gold":
                    talkId==2?"Rest for free":"Goodbye";
            }
            advance=()=>{
                if(!end) { line++; Dialogue(); return; }
                string message=game.Service(talkId);
                Play(); Notify(message);
            };
            ActionButton(frame,"Leave",-117,-85,172,Play);
            string confirmKey = HarborSettings.UsingPad ? "B" : HarborSettings.KeyName(8);
            ActionButton(frame,text+"    ["+confirmKey+"]",189,-85,325,advance,true);
            Label(frame,(line+1)+"  /  "+lines.Length,-308,-102,150,28,16,Grey);
            Select(1);
        }

        internal void Won(int index,int gold,int xp)
        {
            Action go=()=>game.Travel(HarborWorld.Names[0]);
            Begin(Page.Victory,go);
            var card=Frame(root,0,0,640,376);
            Label(card,index==0?"Kiln Warden defeated":"Tide Oracle defeated",0,106,550,70,35,Gold,TextAnchor.MiddleCenter,true);
            string reward = gold == 0 ? "Rematch" : "+" + gold + " gold";
            if (xp > 0) reward += "    /    +" + xp + " XP";
            Label(card,reward+"    /    Game saved",0,42,554,44,23,Mint);
            Label(card,HarborLore.Objective(game.Progress.stage),0,-14,565,58,20,Cream);
            ActionButton(card,"Return to Cinderport",0,-105,330,go,true);
            Select(0);
        }
    }
}
