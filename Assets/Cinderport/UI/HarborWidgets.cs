using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        static Color Hex(int c, float a=1) => new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,(byte)Mathf.RoundToInt(255*a));
        static readonly Color Ink=Hex(0x10152d), Blue=Hex(0x1c2948), Edge=Hex(0x475878),
            Gold=Hex(0xffce72), Cream=Hex(0xffefd0), Mint=Hex(0x79e5cf), Grey=Hex(0xb3c2da);
        readonly List<Button> buttons = new List<Button>();
        RectTransform root;
        TMP_FontAsset font;
        AudioSource sound;
        AudioClip tap;
        int focus;
        static Sprite logo;
        const int Layer=5;

        void Awake()
        {
            var obj = new GameObject("Harbor UI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            obj.transform.SetParent(transform,false);
            obj.layer = Layer;
            var canvas = obj.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=820;
            var scaler=obj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1280,720);
            scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            root=(RectTransform)obj.transform;
            // TextMeshPro default font (LiberationSans SDF); legacy uGUI Text is avoided so labels render everywhere.
            font=TMP_Settings.defaultFontAsset;
            sound=gameObject.AddComponent<AudioSource>();
            sound.playOnAwake=false;
            tap=BossArt.Synth("blip");
        }

        static RectTransform Box(Transform parent,string name,float x,float y,float width,float height)
        {
            var go=new GameObject(name,typeof(RectTransform));
            go.layer=Layer;
            RectTransform r=(RectTransform)go.transform;
            r.SetParent(parent,false);
            r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);
            r.sizeDelta=new Vector2(width,height);
            r.anchoredPosition=new Vector2(x,y);
            return r;
        }

        static Image Panel(Transform parent,float x,float y,float width,float height,Color color,Sprite sprite=null)
        {
            var img=Box(parent,sprite ? sprite.name : "Panel",x,y,width,height).gameObject.AddComponent<Image>();
            img.color=color;
            if(sprite) img.sprite=sprite;
            img.raycastTarget=false;
            return img;
        }

        static Image Fill(Transform parent, Color color, bool intercept = false)
        {
            var img=Panel(parent,0,0,1,1,color);
            var r=img.rectTransform;
            r.anchorMin=Vector2.zero;
            r.anchorMax=Vector2.one;
            r.offsetMin=r.offsetMax=Vector2.zero;
            img.raycastTarget=intercept;
            return img;
        }

        TextMeshProUGUI Label(Transform parent,string s,float x,float y,float w,float h,int size,Color color,
            TextAnchor align=TextAnchor.MiddleCenter,bool bold=false)
        {
            var t=Box(parent,"Label",x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
            if(font) t.font=font;
            t.text=s;
            t.alignment=align==TextAnchor.MiddleLeft?TextAlignmentOptions.Left:
                align==TextAnchor.MiddleRight?TextAlignmentOptions.Right:TextAlignmentOptions.Center;
            t.fontSize=size;
            t.fontStyle=bold?FontStyles.Bold:FontStyles.Normal;
            t.color=color;
            t.raycastTarget=false;
            t.richText=false;
            t.enableWordWrapping=true;
            t.overflowMode=TextOverflowModes.Overflow;
            t.enableAutoSizing=true;
            t.fontSizeMin=Mathf.Min(size,12);
            t.fontSizeMax=size;
            return t;
        }

        RectTransform Frame(Transform parent,float x,float y,float w,float h)
        {
            var border=Panel(parent,x,y-5,w+6,h+8,Hex(0x090e20,.85f)).rectTransform;
            Panel(border,0,5,w,h,Hex(0x977654));
            Panel(border,0,5,w-4,h-4,Ink);
            Panel(border,0,5,w-14,h-14,Blue);
            var inside=Panel(border,0,5,w-18,h-18,Hex(0x141d36)).rectTransform;
            foreach(int i in new[]{-1,1}) foreach(int j in new[]{-1,1})
            {
                var diamond=Panel(inside,i*(w*.5f-6),j*(h*.5f-6),9,9,Gold);
                diamond.transform.localRotation=Quaternion.Euler(0,0,45);
            }
            return inside;
        }

        Button ActionButton(Transform parent,string title,float x,float y,float width,Action action,
            bool primary=false, float height=49)
        {
            var frame=Panel(parent,x,y,width,height,primary?Hex(0xf6bd64):Hex(0x546b8b));
            var fill=Panel(frame.transform,0,0,width-4,height-4,Color.white);
            fill.raycastTarget=true;
            var b=frame.gameObject.AddComponent<Button>();
            b.targetGraphic=fill;
            Label(frame.transform,title,0,1,width-20,height-5,20,primary?Ink:Cream,TextAnchor.MiddleCenter,true);
            Register(b,action,primary);
            return b;
        }

        void Register(Button b,Action action,bool primary)
        {
            var colors=b.colors;
            colors.normalColor=primary?Hex(0xe9a554):Hex(0x24385b);
            colors.highlightedColor=primary?Hex(0xffd786):Hex(0x336587);
            colors.selectedColor=colors.highlightedColor;
            colors.pressedColor=primary?Hex(0xc78844):Hex(0x182947);
            colors.fadeDuration=.06f;
            b.colors=colors;
            b.navigation=new Navigation{mode=Navigation.Mode.None};
            buttons.Add(b);
            b.onClick.AddListener(()=>{
                if(!b.isActiveAndEnabled || !b.IsInteractable() || game.Busy) return;
                if(tap) sound.PlayOneShot(tap,.22f);
                if(page==Page.Pause || page==Page.Journal)
                    Select(buttons.IndexOf(b));
                action();
            });
        }

        bool GridMenu => page==Page.Defeat || page==Page.Pause || page==Page.Quests || page==Page.Settings ||
            page==Page.Pack || page==Page.Journal || page==Page.Skills || page==Page.People ||
            page==Page.Sailing || page==Page.Level || page==Page.Shop || page==Page.Waylight || page==Page.Confirm;

        Vector2 heldMenuDirection, walkInput;
        float nextMenuStep;
        RectTransform focusFrame;

        // Use unscaled time because the pause menu stops the game clock.
        static Vector2 NavigationInput(Gamepad pad, Keyboard keys)
        {
            Vector2 input=Vector2.zero;
            if(keys!=null)
            {
                if(keys.upArrowKey.isPressed || keys.wKey.isPressed) input.y++;
                if(keys.downArrowKey.isPressed || keys.sKey.isPressed) input.y--;
                if(keys.leftArrowKey.isPressed || keys.aKey.isPressed) input.x--;
                if(keys.rightArrowKey.isPressed || keys.dKey.isPressed) input.x++;
            }
            if(input==Vector2.zero && pad!=null)
            {
                input=pad.dpad.ReadValue();
                if(input==Vector2.zero) input=pad.leftStick.ReadValue();
            }
            return input;
        }

        // Holding a walking direction as Pause opens must not move focus off Resume.
        void CaptureWalkInput()
        {
            var input=NavigationInput(Gamepad.current,Keyboard.current);
            walkInput=input.sqrMagnitude>=.25f ? input.normalized : Vector2.zero;
            heldMenuDirection=Vector2.zero;
        }

        Vector2 MenuStep(Gamepad pad, Keyboard keys)
        {
            var input=NavigationInput(pad,keys);
            if(page==Page.Pause && Vector2.Dot(walkInput,input)>.3f) return Vector2.zero;
            walkInput=Vector2.zero;
            if(input.sqrMagnitude < (heldMenuDirection==Vector2.zero ? .25f : .09f))
            {
                heldMenuDirection=Vector2.zero;
                return Vector2.zero;
            }

            // Keep one axis through a diagonal until the other clearly wins.
            Vector2 dir=Mathf.Abs(input.x)>Mathf.Abs(input.y)
                ? Vector2.right*Mathf.Sign(input.x) : Vector2.up*Mathf.Sign(input.y);
            if(Vector2.Dot(input,heldMenuDirection)>.6f*input.magnitude) dir=heldMenuDirection;
            bool repeat=dir==heldMenuDirection;
            if(repeat && Time.unscaledTime<nextMenuStep) return Vector2.zero;
            nextMenuStep=Time.unscaledTime+(repeat ? .12f : .38f);
            heldMenuDirection=dir;
            return dir;
        }

        // Horizontal moves stay on the current row. Vertical moves choose the
        // nearest row first, then the closest column on that row.
        int AdjacentButton(Vector2 dir,int first,int end)
        {
            int next=focus;
            float closest=float.PositiveInfinity, offset=float.PositiveInfinity;
            Vector2 origin=root.InverseTransformPoint(buttons[focus].transform.position);
            for(int i=first;i<end;i++)
            {
                if(!buttons[i].isActiveAndEnabled || !buttons[i].IsInteractable()) continue;
                Vector2 delta=(Vector2)root.InverseTransformPoint(buttons[i].transform.position)-origin;
                float along=Vector2.Dot(delta,dir);
                float across=Mathf.Abs(Vector2.Dot(delta,Vector2.Perpendicular(dir)));
                // The skill slots sit just above the bottom row of skill icons.
                if(along<1 || (dir.x!=0 && across>16) || (dir.y!=0 && along<=16)) continue;
                if(along<closest-16 || (Mathf.Abs(along-closest)<=16 && across<offset))
                {
                    closest=along;
                    offset=across;
                    next=i;
                }
            }
            // Quests sits below the objective in the left-hand panel.
            // The regular grid only matches controls on the same row.
            if(page==Page.Pause && questButton && dir.x!=0)
            {
                if(dir.x<0 && next==focus) return buttons.IndexOf(questButton);
                if(dir.x>0 && buttons[focus]==questButton) return 0;
            }
            return next;
        }

        void Select(int index)
        {
            if(buttons.Count==0) return;
            focus=(index+buttons.Count)%buttons.Count;
            if(GridMenu || page==Page.Equipment)
            {
                // The gold category is the open tab. A separate ring marks
                // the button that will actually respond to Confirm.
                if(!focusFrame)
                {
                    focusFrame=Box(root,"Selection",0,0,0,0);
                    for(int i=0;i<4;i++)
                    {
                        var side=Panel(focusFrame,0,0,0,0,page==Page.Pause?Gold:Mint).rectTransform;
                        side.anchorMin=new Vector2(i==1?1:0,i==3?1:0);
                        side.anchorMax=new Vector2(i==0?0:1,i==2?0:1);
                        side.sizeDelta=Vector2.one*3;
                    }
                }
                focusFrame.SetParent(buttons[focus].transform,false);
                focusFrame.anchorMin=Vector2.zero;
                focusFrame.anchorMax=Vector2.one;
                focusFrame.sizeDelta=Vector2.one*4;
            }
            if(page==Page.Pause) pauseSelection=focus;
            if(page==Page.Journal) journalSelection=focus;
            var system=EventSystem.current;
            if(system) system.SetSelectedGameObject(buttons[focus].gameObject);
        }

        void Backdrop(string art="Harbor") => Backdrop(HarborArt.Full(art));

        void Backdrop(Sprite art) => Backdrop(root,art);

        static void Backdrop(Transform parent,Sprite art)
        {
            // Expand scales the canvas to the smaller screen axis. Keep the complete shot.
            Fill(parent,Hex(0x080e1f),true);
            Panel(parent,0,0,1280,720,Color.white,art).preserveAspect=true;
        }

        // Bitmap lettering keeps the title legible without relying on an installed font.
        static Sprite Wordmark()
        {
            if(logo) return logo;
            string[] letters={
                "0E.11.10.10.10.11.0E","1F.04.04.04.04.04.1F","11.19.19.15.13.13.11",
                "1E.11.11.11.11.11.1E","1F.10.10.1E.10.10.1F","1E.11.11.1E.14.12.11",
                "1E.11.11.1E.10.10.10","0E.11.11.11.11.11.0E","1E.11.11.1E.14.12.11","1F.04.04.04.04.04.04"
            };
            const int w=125,h=20;
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false) {filterMode=FilterMode.Point};
            var p=new Color32[w*h];
            for(int pass=0;pass<3;pass++)
            for(int i=0;i<letters.Length;i++)
            {
                var rows=letters[i].Split('.');
                for(int y=0;y<7;y++)
                for(int x=0;x<5;x++)
                {
                    if((Convert.ToInt32(rows[y],16) & (16 >> x))==0) continue;
                    int pad=pass==0?1:0;
                    for(int a=-pad;a<2+pad;a++)
                    for(int b=-pad;b<2+pad;b++)
                    {
                        int px=3+12*i+x*2+a, py=16-y*2+b-(pass==2?0:2);
                        p[py*w+px]=pass==0?Ink:pass==1?Hex(0x84422e):
                            Color.Lerp(Hex(0xffeab4),Hex(0xf5a949),(y*2+1-b)/13f);
                    }
                }
            }
            tex.SetPixels32(p);tex.Apply(false,true);
            return logo=Sprite.Create(tex,new Rect(0,0,w,h),Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
        }
    }
}
