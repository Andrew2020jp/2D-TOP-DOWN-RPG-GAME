using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        // The saved five-bit pattern is the difference from the first night.
        const int GlassDawn=1, RevelSeen=2, GlassMask=31<<2, SparkWon=1<<7,
            LotusLamp=1<<8, DustParcel=1<<9, WishKael=1<<10;
        static readonly Vector2[] GlassSpots={
            new Vector2(-325,142),new Vector2(0,142),new Vector2(325,142),
            new Vector2(-370,-69),new Vector2(-185,-100),new Vector2(0,-118),
            new Vector2(185,-100),new Vector2(370,-69),new Vector2(0,-244)
        };
        static readonly Vector2[] RevelSpots={
            new Vector2(-323,92),new Vector2(0,117),new Vector2(323,92),
            new Vector2(-260,-112),new Vector2(0,-112),new Vector2(260,-112),new Vector2(0,-244)
        };
        static readonly string[] GlassNames={"Iria","Odo","Wick","I","II","III","IV","V","Surface"};
        static readonly string[] RevelNames={"Catch sparks","Release lights","Nuri's stall","Kael","Luna","Aria","Leave"};
        static readonly Sprite[] plazas=new Sprite[2];
        bool inLowglass, catchingSparks;
        Action leaveRevel;
        Vector2 revelFeet;
        TravelerGait revelWalk;
        Image revelHero;
        RectTransform revelShade, revelCursor;
        TMP_Text revelPrompt;
        readonly RectTransform[] revelMotes=new RectTransform[24];
        int revelNear;
        bool revelUsingPad, revelPS;
        Vector2[] RevelPlaces=>inLowglass?GlassSpots:RevelSpots;
        bool RevelHas(int bit)=>(game.Progress.revelFlags&bit)!=0;
        int GlassLights=>4^((game.Progress.revelFlags&GlassMask)>>2);
        bool RevelPresent(int i)=>inLowglass || i<3 || i==6 || game.Progress.Recruited(i-3);

        void Revels(Action close,bool village)
        {
            if(village && (game.Progress.revelFlags & HarborProgress.LowglassVisit)==0)
            {
                game.Progress.revelFlags |= HarborProgress.LowglassVisit;
                game.Save();
            }
            leaveRevel=close;
            inLowglass=village;
            revelFeet=new Vector2(-111,-180);
            revelWalk=default;
            RevelSquare();
        }

        // Two 4-pixel grids. Lowglass is a shelf above an underground lake.
        // Warm boardwalk planks, rope lights and reflected gold mark the pier.
        static Sprite RevelGround(bool cave)
        {
            int id=cave?1:0;
            if(plazas[id]) return plazas[id];
            const int w=320,h=180;
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false)
                {filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
            var colors=new Color32[w*h];
            var rng=new System.Random(cave?192:311);
            int[] tiles=cave?new[]{0x36446c,0x334064,0x2b3d60,0x3f4e70}:new[]{0x674357,0x774855,0x583954,0x764953};
            for(int y=0;y<h;y++)
            for(int x=0;x<w;x++)
            {
                int u=x-160,v=y-90;
                int border=cave?126+Mathf.RoundToInt(3*Mathf.Sin(v*.13f)+3*Mathf.Cos(v*.33f)):128;
                bool floor=Math.Abs(u)<border && v>=-70 && v<57;
                int ink;
                if(floor)
                {
                    int yy=y/(cave?7:5),xx=x+(yy%2)*(cave?7:15);
                    int k=xx/(cave?14:30);
                    ink=tiles[(k*37+yy*23+k*yy*3)&3];
                    if(y%(cave?7:5)==0 || xx%(cave?14:30)==0) ink=cave?0x232d52:0x462c44;
                    else if(y%(cave?7:5)==1 && rng.Next(4)!=0) ink=cave?0x4a597b:0x91575a;
                    if(cave && (Math.Abs(u)==114 || v== -64)) ink=0x53759c;
                    if(!cave && Math.Abs(u)%58==0 && Math.Abs(u)>10) ink=0x422541;
                    if(!cave && Math.Abs(u)%58==1 && Math.Abs(u)>10) ink=0xaa6a55;
                }
                else
                {
                    ink=y>144?(cave?0x0f1937:0x221c46):(((x/6+y*7)&7)==0?0x21517a:0x17325b);
                    if(y>144 && rng.Next(88)==0) ink=cave?0x44bcce:0xf7c16f;
                    if(cave && y>165+Math.Abs(x%22-11)+rng.Next(4)) ink=0x0a1027;
                    if(v<57 && Math.Abs(u)<border && v>=-75) ink=0x241a37;
                }
                Color32 c=Hex(ink);
                int n=rng.Next(-4,5);
                colors[y*w+x]=new Color32((byte)(c.r+n),(byte)(c.g+n),(byte)(c.b+n),255);
            }
            tex.SetPixels32(colors);
            tex.Apply(false,true);
            return plazas[id]=Sprite.Create(tex,new Rect(0,0,w,h),Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
        }

        void RevelSquare()
        {
            Begin(Page.Revels,leaveRevel);
            catchingSparks=false;
            Fill(root,Ink,true);
            var scene=Box(root,inLowglass?"Lowglass":"Lantern Revel",0,0,1280,720);
            scene.gameObject.AddComponent<RectMask2D>();
            WaterPanel(scene,Color.white,RevelGround(inLowglass),HarborCurrent.Surface.Pier);
            var p=game.Progress;
            bool dawn=RevelHas(GlassDawn);
            Color light=inLowglass?Hex(dawn?0x81fff2:0x8ab7ff):Gold;
            Image Place(Sprite icon,float x,float y,float h,Color tint)=>
                Panel(scene,x,y+h/2,h*icon.rect.width/icon.rect.height,h,tint,icon);
            void Glow(float x,float y,float size,Color tint,float alpha)
            {
                tint.a=alpha;
                Panel(scene,x,y,size,size,tint,BossArt.SoftDisc);
            }
            var rng=new System.Random(85);
            for(int i=-4;i<=4;i++)
            {
                float x=i*150;
                Place(HarborArt.House((i+4)%4),x,182+rng.Next(25),rng.Next(149,188),
                    inLowglass?Hex(dawn?0x9bdcee:0x576ea6):Hex(0xc1bbe5));
                Glow(x,235,173,light,inLowglass && !dawn?.17f:.38f);
            }
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=0;i<6;i++)
                {
                    int y=140-i*78;
                    float x=side*rng.Next(503,541);
                    if(inLowglass)
                    {
                        Place(HarborRebirthArt.CrystalVeinFull,x,y,rng.Next(66,106),light);
                        Glow(x,y+25,142,light,.35f);
                    }
                    else
                    {
                        Place(i%2==0?HarborArt.Market(7):HarborArt.Prop(7),x,y,69,Hex(0xbbaeec));
                        Place(HarborArt.Resident(14+i+(side>0?12:0)),side*458,y,61,Color.white);
                    }
                }
                Place(HarborArt.Prop(6),side*106,-271,96,Color.white);
                Glow(side*106,-198,156,light,.52f);
            }
            if(!inLowglass)
            {
                for(int i=0;i<22;i++)
                {
                    float x=-588+i*56, y=232+22*Mathf.Cos(i*.6f);
                    Panel(scene,x,y+47,2,76,Hex(0x32152c));
                    Place(HarborWorld.Lantern,x,y,40,i%2==0?Gold:Cream);
                    Glow(x,y+18,88,Gold,.6f);
                }
                Place(SeasonArt.NightAwning,323,91,138,Color.white);
                Place(HarborRebirthArt.SilkBanner,-381,90,105,Color.white);
                Place(HarborRebirthArt.SilkBanner,-265,90,105,Color.white);
            }
            else
            {
                // The stone conduit connects the five lamps on the lower terrace.
                for(int i=3;i<7;i++)
                {
                    var pipe=Panel(scene,0,0,1,6,Hex(0x182447)).rectTransform;
                    PlaceSegment(pipe,GlassSpots[i],GlassSpots[i+1]);
                }
            }
            var places=RevelPlaces;
            var names=inLowglass?GlassNames:RevelNames;
            for(int i=0;i<places.Length;i++)
            {
                if(!RevelPresent(i)) continue;
                var at=places[i];
                bool exit=i==places.Length-1;
                bool lamp=inLowglass && i>=3 && !exit;
                bool lit=lamp && (GlassLights&(1<<(i-3)))!=0;
                float h=exit?46:lamp?63:78;
                Sprite icon;
                if(exit) icon=HarborArt.Trail(10);
                else if(lamp) icon=lit?HarborRebirthArt.CrystalVeinFull:HarborRebirthArt.CrystalVeinSpent;
                else if(inLowglass) icon=HarborArt.Resident(37+i);
                else if(i>=3) icon=HarborParty.LoadFrames(i-3)[0];
                else icon=i==1?HarborWorld.Lantern:HarborArt.Resident(i==0?21:35);
                Panel(scene,at.x,at.y,78,17,Hex(0x0a1027,.58f),BossArt.Ellipse);
                if(lit || !inLowglass && i==1) Glow(at.x,at.y+28,221,light,.83f);
                var sprite=Place(icon,at.x,at.y,h,lamp && !lit?Hex(0x82889d):Color.white);
                if(i==2 || !inLowglass && i==5) sprite.rectTransform.localScale=new Vector3(-1,1,1);
                string title=lamp?names[i]+(lit?"   Lit":"   Dark"):names[i];
                var plate=Panel(scene,at.x,at.y+h+17,lamp?106:158,29,Hex(0x10152d,.95f));
                Label(plate.transform,title,0,0,lamp?100:150,28,16,lamp && lit?Mint:Gold,TextAnchor.MiddleCenter,true);
                var hit=Panel(scene,at.x,at.y+h*.5f+14,lamp?98:152,h+35,Color.clear);
                hit.raycastTarget=true;
                int spot=i;
                var button=hit.gameObject.AddComponent<Button>();
                button.navigation=new Navigation{mode=Navigation.Mode.None};
                button.onClick.AddListener(()=>VisitRevel(spot));
            }
            for(int i=0;i<revelMotes.Length;i++)
            {
                bool lotus=RevelHas(LotusLamp) && !inLowglass && i%3==1;
                float size=lotus?25:i%4==0?8:4;
                revelMotes[i]=Panel(scene,0,0,size,size,lotus?Color.white:light,
                    lotus?SeasonArt.Rainbloom:null).rectTransform;
            }
            revelCursor=Panel(scene,0,0,87,19,light,BossArt.Ellipse).rectTransform;
            revelShade=Panel(scene,0,0,60,14,Hex(0x131628,.53f),BossArt.Ellipse).rectTransform;
            revelHero=Place(TravelerSkin.CampFrame(false,0),0,0,77,Color.white);
            var bar=Panel(scene,0,315,945,64,Hex(0x111b33,.95f));
            Label(bar.transform,inLowglass?"Lowglass":"Lantern Revel",-300,0,300,44,27,Gold,TextAnchor.MiddleLeft,true);
            string note=inLowglass?(dawn?"The lake is full of stars again.":"Light all five crystals. Each touch flips its neighbors too."):
                (RevelHas(SparkWon)?"Visit the release stand.":"Catch three sparks, then release a lantern.")+"      Tokens   "+p.revelTokens;
            Label(bar.transform,note,124,0,642,53,18,Cream,TextAnchor.MiddleRight,true);
            var help=Panel(scene,0,-317,1000,50,Hex(0x10152d,.96f));
            revelPrompt=Label(help.transform,"",0,0,980,45,19,Cream);
            MoveRevelHero(Vector2.zero,0);
        }

        void TickRevels(bool escape,Gamepad pad)
        {
            if(escape || pad!=null && pad.buttonEast.wasPressedThisFrame)
            {
                if(catchingSparks) RevelSquare();
                else leaveRevel();
                return;
            }
            var move=HarborSettings.CampMove();
            float dt=Mathf.Min(Time.unscaledDeltaTime,.08f);
            if(catchingSparks) { CatchGlow(move.x,dt); return; }
            MoveRevelHero(move,dt);
            if(revelNear>=0 && (HarborSettings.Interact || Input.GetKeyDown(KeyCode.Return))) VisitRevel(revelNear);
        }

        void MoveRevelHero(Vector2 move,float dt)
        {
            var places=RevelPlaces;
            bool Open(Vector2 at)
            {
                if(Mathf.Abs(at.x)>415 || at.y< -248 || at.y>173) return false;
                for(int i=0;i<places.Length;i++)
                {
                    if(!RevelPresent(i)) continue;
                    var d=at-places[i];
                    if(Mathf.Abs(d.x)<43 && d.y> -18 && d.y<48) return false;
                }
                return true;
            }
            Vector2 was=revelFeet;
            var dx=was+Vector2.right*(move.x*dt*310);
            if(Open(dx)) revelFeet=dx;
            var dy=revelFeet+Vector2.up*(move.y*dt*310);
            if(Open(dy)) revelFeet=dy;
            float t=Time.unscaledTime;
            revelWalk.Advance(move.x,move.y,Vector2.Distance(was,revelFeet)/56,t);
            bool vertical=revelWalk.Vertical;
            int frame=vertical?(revelWalk.Up?4:0)+(revelWalk.Walking && revelWalk.Step%2==1?1+revelWalk.Step/2%2:0)
                :revelWalk.Walking?4+revelWalk.Step:0;
            var sprite=TravelerSkin.CampFrame(vertical,frame);
            revelHero.sprite=sprite;
            revelHero.rectTransform.sizeDelta=new Vector2(77*sprite.rect.width/sprite.rect.height,77);
            revelHero.rectTransform.localScale=new Vector3(!vertical && revelWalk.Left?-1:1,1,1);
            revelShade.anchoredPosition=revelFeet;
            revelHero.rectTransform.anchoredPosition=revelFeet+Vector2.up*38;
            for(int i=0;i<revelMotes.Length;i++)
            {
                float y=Mathf.Repeat(t*(10+i%7)+193*i,550)-270;
                float x=(i*113%938)-463+14*Mathf.Sin(i+t);
                revelMotes[i].anchoredPosition=new Vector2(x,y);
            }
            int nearest=-1;
            float best=101;
            for(int i=0;i<places.Length;i++)
            {
                if(!RevelPresent(i)) continue;
                float d=Vector2.Distance(revelFeet,places[i]);
                if(d<best){best=d;nearest=i;}
            }
            if(nearest>=0) revelCursor.anchoredPosition=places[nearest];
            revelCursor.gameObject.SetActive(nearest>=0);
            if(nearest==revelNear && revelPrompt.text.Length>0 && revelUsingPad==HarborSettings.UsingPad && revelPS==HarborSettings.PlayStation) return;
            revelUsingPad=HarborSettings.UsingPad;
            revelPS=HarborSettings.PlayStation;
            revelNear=nearest;
            string action=nearest<0?"Interact":(inLowglass?GlassNames:RevelNames)[nearest];
            revelPrompt.text=HarborSettings.MoveHint+"   Move        [ "+HarborSettings.UseHint+" ]   "+action+
                "        [ "+(revelUsingPad?HarborSettings.CancelPad:"Esc")+" ]   Leave";
        }

        void RevelMessage(string name,string story,string choice=null,Action accept=null)
        {
            Begin(Page.People,RevelSquare);
            Panel(root,0,0,1280,720,Hex(0x66677e),RevelGround(inLowglass));
            var box=Frame(root,0,0,832,350);
            Label(box,name,0,116,750,50,29,Gold,TextAnchor.MiddleCenter,true);
            Label(box,story,0,17,722,124,22,Cream);
            ActionButton(box,"Back",accept==null?0:-185,-112,242,RevelSquare);
            if(accept!=null) ActionButton(box,choice,145,-112,340,accept,true);
            Select(accept==null?0:1);
        }

        void VisitRevel(int i)
        {
            if(page!=Page.Revels || catchingSparks || !RevelPresent(i)) return;
            var p=game.Progress;
            if(i==RevelPlaces.Length-1){leaveRevel();return;}
            if(inLowglass)
            {
                if(RevelHas(GlassDawn))
                {
                    RevelMessage(i<3?GlassNames[i]:"A borrowed star",i==0?
                        "I used to put a cup of water beside my son's bed so he could watch the sky. Tonight he has a whole lake.":
                        i==1?"Five stars in the lake. Up on the pier they call them lanterns. Down here we call them family.":
                        "A paper lantern floats up against the current. A child's handwriting on its rim reads, 'We saw you too.'");
                }
                else if(i==0) RevelMessage("Iria   /   Glass cutter",
                    "We live under the harbor. To give our children a sky, we catch the light of the festival in five crystals. The last flood turned them out.");
                else if(i==1) RevelMessage("Odo   /   Night keeper",
                    "Touch a crystal to flip it from dark to lit or back again. Its nearest neighbors change too. A crystal at the end has only one neighbor.");
                else if(i==2) RevelMessage("Wick   /   Apprentice",
                    "I remember the pattern! With only the middle one lit, tap the second crystal from each end. Want me to set it up?",
                    "Reset to one light",()=>{
                        p.revelFlags&=~GlassMask;
                        game.Save();
                        RevelSquare();
                    });
                else
                {
                    int lamp=i-3;
                    int bit=1<<lamp;
                    p.revelFlags^=((bit | bit<<1 | bit>>1)<<2)&GlassMask;
                    bool dawn=GlassLights==31;
                    int bonus=Math.Min(5,9999-p.revelTokens);
                    if(dawn)
                    {
                        p.revelFlags|=GlassDawn;
                        p.AddDust(5);
                        p.revelTokens+=bonus;
                    }
                    game.Save();
                    PlayChime();
                    if(dawn) RevelMessage("Lowglass   /   The first sky",
                        "A hundred little faces lean over the lake. Far overhead, five bright pools appear between the boards of the pier.   +5 skill dust   /   +"+bonus+" festival tokens");
                    else RevelSquare();
                }
                return;
            }
            if(i==0)
            {
                RevelMessage("Catch sparks","Steer the basket left and right under the falling sparks. Each catch earns a token. Catch three in a round to light the lantern at the pier.",
                    "Play",StartGlow);
            }
            else if(i==1)
            {
                if(!RevelHas(SparkWon)) RevelMessage("The release stand","The keeper hands you a paper lantern. Bring back three sparks in one round from the game on the left.");
                else
                {
                    if(!RevelHas(RevelSeen))
                    {
                        p.revelFlags|=RevelSeen;
                        game.Save();
                    }
                    Begin(Page.Story,RevelSquare);
                    Backdrop("LanternRevel");
                    BeginSignal(Signal.None);
                    sparkCount=0;
                    shotBegan=Time.unscaledTime;
                    curtain=Fill(root,Hex(0x081328));
                    PlayChime();
                    advance=RevelSquare;
                    var bar=Panel(root,-124,-305,740,59,Hex(0x10152d,.9f));
                    Label(bar.transform,RevelHas(GlassDawn)?"Five stars answer from the water below the pier.":"For a moment, the stars drift with the tide.",0,0,714,50,21,Cream);
                    ActionButton(root,"Return   [ "+HarborSettings.UseHint+" ]",390,-305,237,RevelSquare,true);
                    Select(0);
                }
            }
            else if(i==2) RevelShop();
            else
            {
                int id=i-3, flag=WishKael<<id;
                int gain=0;
                if(!RevelHas(flag))
                {
                    p.revelFlags|=flag;
                    gain=p.AddCompanionBond(id,6);
                    game.Save();
                    PlayChime();
                }
                string line=id==0?"Kael folds a lantern into a tiny ferry. 'I put a bench on each side. Father always said a boat should leave room for a stranger.'":
                    id==1?"Luna connects the lanterns with a fingertip. 'See the crooked constellation? That's us. I hope we never stand in a straight line.'":
                    "Aria ties a bell to the cord. 'The ward windows face away from the sea. Now the children can hear us go by.'";
                RevelMessage(HarborCompanions.All[id].name+"   /   A small wish",line+(gain>0?"   +"+gain+" bond":""));
            }
        }

        void RevelShop(int selected=0,string note=null)
        {
            Begin(Page.Shop,RevelSquare);
            var p=game.Progress;
            var frame=Frame(root,0,0,848,456);
            Label(frame,"Nuri's stall    /    "+p.revelTokens+" tokens",0,163,748,54,30,Gold);
            Label(frame,note??"One of each per traveler. Catch sparks to earn tokens.",0,110,738,47,19,Cream);
            void Offer(int row,int flag,string item,int cost)
            {
                bool sold=RevelHas(flag);
                float y=39-86*row;
                Panel(frame,-326,y,63,63,Color.white,row==0?SeasonArt.Rainbloom:HarborArt.Supply(2)).preserveAspect=true;
                Label(frame,item,-57,y,433,60,19,Cream,TextAnchor.MiddleLeft,true);
                ActionButton(frame,sold?"Sold":cost+" tokens",252,y,196,()=>{
                    if(sold || RevelHas(flag)) return;
                    if(p.revelTokens<cost){RevelShop(row,"Not enough tokens. Play Catch sparks on the west pier.");return;}
                    p.revelTokens-=cost;
                    p.revelFlags|=flag;
                    if(row==1) p.AddDust(4);
                    game.Save();
                    PlayChime();
                    RevelShop(row,row==0?"Lotus lanterns now drift over the pier.":"Received four skill dust.");
                },!sold && p.revelTokens>=cost);
            }
            Offer(0,LotusLamp,"Lotus lanterns for the festival",5);
            Offer(1,DustParcel,"Skill dust parcel   x4",8);
            ActionButton(frame,"Back",0,-152,220,RevelSquare);
            Select(selected);
        }

        RectTransform glowBasket,glowSpark;
        TMP_Text glowScore;
        int sparksCaught,sparksDropped;
        float glowX,glowY,glowTime;
        const int SparkCount=9;

        void StartGlow()
        {
            Begin(Page.Revels,RevelSquare);
            catchingSparks=true;
            sparksCaught=sparksDropped=0;
            glowY=220;
            glowX=glowTime=0;
            Fill(root,Ink,true);
            Panel(root,0,0,1280,720,Hex(0x7777bb),HarborArt.Full("Harbor"));
            var board=Panel(root,0,0,882,532,Hex(0x0a1128,.77f)).transform;
            Panel(board,0,-189,872,2,Hex(0xdc9952));
            glowBasket=Panel(board,0,-213,164,28,Gold).rectTransform;
            Panel(glowBasket,0,0,157,20,Hex(0x873f38));
            for(int side=-1;side<=1;side+=2)
                Panel(glowBasket,side*77,16,10,35,Gold);
            glowSpark=Panel(board,0,220,120,120,Gold,BossArt.SoftDisc).rectTransform;
            Panel(glowSpark,0,0,29,29,Cream).transform.localRotation=Quaternion.Euler(0,0,45);
            glowScore=Label(root,"",0,307,904,52,27,Gold,TextAnchor.MiddleCenter,true);
            string exit=HarborSettings.UsingPad?HarborSettings.CancelPad:"Esc";
            Label(root,HarborSettings.MoveHint+"    Move basket        Catch 3 to light the lantern         [ "+exit+" ]   Quit round",0,-310,1114,46,21,Cream);
            UpdateGlowScore();
        }

        void UpdateGlowScore()=>glowScore.text="Catch sparks     /     "+sparksCaught+" caught     /     "+(SparkCount-sparksDropped)+" left";

        void CatchGlow(float move,float dt)
        {
            float x=glowBasket.anchoredPosition.x+move*685*dt;
            if(Mouse.current!=null && Mouse.current.leftButton.isPressed &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root,Mouse.current.position.ReadValue(),null,out var cursor))
                x=Mathf.MoveTowards(x,cursor.x,685*dt);
            x=Mathf.Clamp(x,-349,349);
            glowBasket.anchoredPosition=new Vector2(x,-213);
            glowTime+=dt;
            glowY-=dt*(240+sparksDropped*24);
            float at=glowX+Mathf.Sin(glowTime*3)*sparksDropped*5;
            glowSpark.anchoredPosition=new Vector2(at,glowY);
            if(glowY> -182) return;
            if(Mathf.Abs(at-x)<=86){sparksCaught++;PlayChime();}
            if(++sparksDropped<SparkCount)
            {
                glowY=220;
                glowX=UnityEngine.Random.Range(-310f,310f);
                UpdateGlowScore();
                return;
            }
            var p=game.Progress;
            int earned=Math.Min(9999-p.revelTokens,sparksCaught);
            p.revelTokens+=earned;
            if(sparksCaught>=3) p.revelFlags|=SparkWon;
            game.Save();
            catchingSparks=false;
            RevelMessage("Caught   "+sparksCaught+" / "+SparkCount,earned+" tokens earned. "+
                (RevelHas(SparkWon)?"Your lantern is ready at the central stand.":"Catch three in a single round to release a lantern."),"Play again",StartGlow);
            Select(0);
        }
    }
}
