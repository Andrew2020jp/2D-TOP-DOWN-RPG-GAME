using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        const string RaidTitle="The Bell at Low Tide", SearchTitle="Where the Lantern Fell";
        static readonly string[] RescuePowers={"Shield   /   Ignore spirits for 4 seconds",
            "Moonlight   /   Freeze all spirits for 5 seconds","Chime   /   Restore one heart"};
        Vector2 Refuge, Trailhead;
        Vector2[] Stranded, Clues;
        static readonly Vector2[] DefaultStranded={new Vector2(-430,29),new Vector2(0,-162),new Vector2(430,29)};
        static readonly Vector2[] DefaultClues={new Vector2(-437,-131),new Vector2(-302,103),
            new Vector2(0,130),new Vector2(302,103),new Vector2(437,-131)};
        static readonly string[] Discoveries={"A torn letter. The ink is still wet.",
            "A purple thread caught on a thorn. Someone came this way.",
            "Bootprints stop at the water. Look for a way across.",
            "A half-tied rope. The current took the other end.",
            "Scuff marks on the stones. Someone crawled out here.",
            "A scrap of map says Echo Pines. Follow the light.",
            "Three faint knocks. Wait. Three more.",
            "A cold campfire. The ashes are scattered uphill.",
            "The compass is pointing at a tree. A voice calls from behind it!"};
        const float FordSpan=356;
        // Both banks allow free movement. On the water stay between the rails of one bridge.
        internal static Vector2 FordStep(Vector2 old, Vector2 next)
        {
            const float bank=53, lane=45;
            if(Mathf.Abs(next.y)>=bank) return next;
            float bridge=Mathf.Round((Mathf.Abs(old.y)<bank ? old.x : next.x)/FordSpan)*FordSpan;
            if(Mathf.Abs(old.y)>=bank && Mathf.Abs(next.x-bridge)>lane)
                next.y=Mathf.Sign(old.y)*bank;
            else next.x=Mathf.Clamp(next.x,bridge-lane,bridge+lane);
            return next;
        }

        static readonly string[] Powers={"Shield","Moonlight","Chime"};

        // The event runs on the unscaled UI clock. None of its actors or damage
        // enter the outside scene, including when the player leaves mid-rescue.
        sealed class RescueRun
        {
            public Action close;
            public int leg, lead, count, escort=-1, hearts=3;
            public float clock, patrol, cooldown, effect, immunity, messageUntil;
            public bool Search => lead>=0;
            public bool returning;
            public Vector2 feet, destination;
            public TravelerGait walker;
            public CompanionGait companion;
            public Image actor, pulse, aura, friend, wave;
            public float attackReady, attackStart=-1, stride;
            public bool heavy;
            public bool strikeLeft;
            public int strikeTarget=-1;
            public Vector2 strikePoint;
            public readonly Image[] accents=new Image[CompanionFlourish.Count];
            public RectTransform shadow, target;
            public Image lantern;
            public (int seconds, bool pad, bool ps, int bindings) promptState;
            public (int progress, int hearts) tallyState;
            public TMP_Text text, tally, prompt;
            public readonly int[] order={0,1,2,3,4};
            public readonly Image[] people=new Image[3], spirits=new Image[3], warnings=new Image[3];
            public readonly RectTransform[] lamps=new RectTransform[3];
            public readonly Vector2[] enemy=new Vector2[3];
            public readonly float[] stunned=new float[3], delay=new float[3];
        }
        RescueRun rescue;
        internal int SearchLead => page==Page.Rescue && rescue!=null ? rescue.lead : -1;

        void Rescue(Action close,bool companion)
        {
            Begin(Page.People,close);
            Backdrop(companion?"Woodland":"Harbor");
            var frame=Frame(root,0,0,882,companion?530:380);
            float top=companion?205:128;
            Label(frame,companion?SearchTitle:RaidTitle,0,top,805,54,32,Gold,TextAnchor.MiddleCenter,true);
            Label(frame,companion?
                "A lamp is burning at the edge of the woods. The traveler is gone. Who will go after them?":
                "The tide has drawn back past the pilings. Three people are still out on the quay. Something is moving in the mud.",
                0,top-68,756,67,21,Cream);
            string key="[ "+HarborSettings.UseHint+" ]";
            Label(frame,companion?
                "Track nine lights across three clearings. Use [ "+HarborSettings.AttackHint+" ] to stun spirits and bring the traveler back to camp.":
                "Walk up to a resident, then lead them to the northern shelter. Use "+key+" near a raider to drive it back.",
                0,top-141,756,69,20,Mint);
            if(companion)
            {
                for(int i=0;i<3;i++)
                {
                    int id=i;
                    var profile=HarborCompanions.All[i];
                    float y=0-65*i;
                    var row=Box(frame,profile.name,0,y,768,58);
                    Panel(row,-354,0,55,57,Color.white,HarborArt.CompanionPortrait(i)).preserveAspect=true;
                    if(game.Progress.Recruited(i))
                    {
                        Label(row,((game.Progress.searchWins & (1<<i))!=0 ? "Done    /    " : "")+RescuePowers[i],-73,0,485,53,18,Cream,TextAnchor.MiddleLeft);
                        ActionButton(row,"Play as "+profile.name,263,0,216,()=>StartRescue(close,id));
                    }
                    else Label(row,profile.hint,20,0,674,56,18,Grey,TextAnchor.MiddleLeft);
                }
            }
            else ActionButton(frame,"Defend the quay",-145,-117,260,()=>StartRescue(close,-1),true);
            ActionButton(frame,"Back",companion?0:145,companion?-202:-117,215,close);
            Select(0);
        }

        static Image RescueSprite(Transform parent,Sprite art,Vector2 position,float height,Color tint)
        {
            return Panel(parent,position.x,position.y+height*.5f,height*art.rect.width/art.rect.height,height,tint,art);
        }

        // Dressed paving, a timber lip and dark water along the south edge.
        static Sprite quay;
        static Sprite RescueQuay()
        {
            if(quay) return quay;
            const int w=320,h=180;
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            var rng=new System.Random(75);
            for(int y=0;y<h;y++)
            for(int x=0;x<w;x++)
            {
                int c;
                if(y<22) c=rng.Next(30)==0?0x428197:y<14?0x142d4d:0x1a4761;
                else if(y<32) c=y%4==0?0x4b384b:y%4==3?0xac7452:0x774646;
                else
                {
                    int row=y/6,col=(x+row%2*6)/12;
                    bool path=Mathf.Abs(x-160)<19 || y>=84 && y<=107;
                    int shade=(col*23+row*47)%5*0x030303;
                    c=(x+row%2*6)%12==0 || y%6==0?0x373c54:
                        (path?0x736066:0x4a5063)+shade+(y%6==5?0x0a0a0a:0);
                }
                tex.SetPixel(x,y,Hex(c));
            }
            tex.Apply(false,true);
            quay=Sprite.Create(tex,new Rect(0,0,w,h),Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
            return quay;
        }

#if UNITY_EDITOR
        internal void TestRescueTrail(int id) => StartRescue(Play,0,id-ExplorationStage.TrailStart+1);
#endif
        void StartRescue(Action close,int lead,int leg=0,bool home=false,int hearts=3,float cooldown=0)
        {
            int stage=leg==0?19:ExplorationStage.TrailStart+leg-1;
            if(lead>=0 && (!Activity || Activity.id!=stage))
            {
                game.World.OpenStage(stage,_=>StartRescue(close,lead,leg,home,hearts,cooldown));
                return;
            }
            Begin(Page.Rescue,close);
            var r=rescue=new RescueRun{leg=leg,returning=home,hearts=hearts,cooldown=cooldown,immunity=lead>=0?1.4f:0,lead=lead,close=close,feet=Activity.arrival.localPosition};
            StartApproach(r.Search && !home ? Vector2.up : Vector2.down);
            if(r.Search) { Clues=Activity.Positions(); Trailhead=Activity.exit.localPosition; }
            else { Stranded=Activity.Positions(); Refuge=Activity.exit.localPosition; }
            Fill(root,Ink,true);
            var scene=Box(root,"Rescue",0,0,1280,720);
            scene.gameObject.AddComponent<RectMask2D>();
            if(r.Search)
            {
                Panel(scene,0,0,1280,720,Hex(leg==0?0x7a8ace:leg==1?0x71c8da:0xa381c6),Activity.surface);
                if(leg==1)
                {
                    activityWater=HarborCurrent.For(HarborCurrent.Surface.Ocean);
                    var stream=Panel(scene,0,0,1280,88,Color.white,OceanArt.Water);
                    if(activityWater) Panel(scene,0,0,1280,88,Color.white,stream.sprite).material=activityWater;
                }
            }
            else WaterPanel(scene,Color.white,Activity.surface,HarborCurrent.Surface.Quay);
            var dressing=Instantiate(Activity.scenery,scene,false);
            if(!r.Search) ReadActivityScenery(dressing);
            Vector2 safe=r.Search?Trailhead:Refuge;
            var shelter=RescueSprite(scene,r.Search?(leg==0?CampArt.Tent:HarborArt.Trail(10)):HarborArt.Building(0),safe+Vector2.up*(r.Search?-59:12),leg==0?132:76,Color.white);
            if(!r.Search) AddActivitySolid(shelter);
            Panel(scene,safe.x,safe.y,211,110,Hex(0x77ffdb,.83f),BossArt.SoftDisc);
            Panel(scene,safe.x,safe.y,134,45,Mint,BossArt.Ring);
            var sign=Panel(scene,safe.x,safe.y+(r.Search?-55:62),149,31,Hex(0x10152d,.93f));
            Label(sign.transform,r.Search?(leg==0?"Camp":"South path"):"Shelter",0,0,143,28,18,Mint,TextAnchor.MiddleCenter,true);

            if(r.Search)
            {
                int[][] routes={new[]{0,3,1,4},new[]{4,1,3,0},new[]{1,4,0,2}};
                routes[(lead+leg)%3].CopyTo(r.order,0);
                r.destination=Clues[r.order[0]];
                r.target=Box(scene,"Lantern trail",0,0,1,1);
                r.target.anchoredPosition=r.destination;
                Panel(r.target,0,25,138,138,Hex(0xffb340,.95f),BossArt.SoftDisc);
                r.lantern=RescueSprite(r.target,HarborArt.Prop(6),Vector2.zero,79,Color.white);
                r.friend=RescueSprite(scene,TravelerSkin.CampFrame(false,11),Clues[r.order[3]],57,Color.white);
                r.friend.gameObject.SetActive(home);
                if(home)
                {
                    r.feet=new Vector2(0,141);
                    r.friend.sprite=TravelerSkin.CampFrame(false,0);
                    r.friend.rectTransform.sizeDelta=new Vector2(56,78);
                    r.friend.rectTransform.anchoredPosition=r.feet+new Vector2(64,39);
                    MarkReturnTrail(r);
                }
            }
            for(int i=0;i<3;i++)
            {
                if(!r.Search)
                {
                    r.people[i]=RescueSprite(scene,HarborArt.Resident(24+2*i),Stranded[i],78,Color.white);
                    r.lamps[i]=Panel(scene,Stranded[i].x,Stranded[i].y+97,15,15,Gold).rectTransform;
                    r.lamps[i].localRotation=Quaternion.Euler(0,0,45);
                    r.enemy[i]=Activity.approaches[i].localPosition;
                }
                r.warnings[i]=Panel(scene,0,0,98,57,Hex(0xf65366,.58f),BossArt.Ring);
                r.spirits[i]=RescueSprite(scene,r.Search?SeasonArt.LunarFrames[0]:SeasonArt.StalkerFrames[0],Vector2.zero,73,Color.white);
            }
            r.aura=Panel(scene,0,0,200,200,Hex(0xffcc6c,.44f),BossArt.SoftDisc);
            r.shadow=Panel(scene,0,0,62,16,Hex(0x161428,.53f),BossArt.Ellipse).rectTransform;
            r.actor=RescueSprite(scene,lead<0?TravelerSkin.CampFrame(true,0):HarborParty.LoadFrames(lead)[0],r.feet,81,Color.white);
            r.pulse=Panel(scene,0,0,0,0,Mint,BossArt.Ring);
            if(r.Search)
            {
                r.wave=Panel(scene,0,0,0,0,lead==0?Gold:lead==1?Hex(0xc7acff):Mint,BossArt.Ring);
                r.wave.enabled=false;
                if(lead==2) r.wave.color=CompanionFlourish.Gold;
                for(int i=0;i<r.accents.Length;i++)
                    r.accents[i]=Panel(scene,0,0,0,0,Color.white,CompanionFlourish.Art(lead,i));
            }
            var header=Panel(scene,0,316,1156,58,Hex(0x0c1428,.95f)).transform;
            Label(header,r.Search?(leg==0?SearchTitle:ExplorationStage.Title(stage)):RaidTitle,-302,0,497,49,24,Gold,TextAnchor.MiddleLeft,true);
            r.tally=Label(header,"",227,0,636,46,21,Cream,TextAnchor.MiddleRight,true);
            var footer=Panel(scene,0,-314,1156,82,Hex(0x0c1428,.95f)).transform;
            r.text=Label(footer,"",0,17,1124,39,20,Mint,TextAnchor.MiddleCenter,true);
            r.prompt=Label(footer,"",0,-18,1124,35,17,Cream);
            if(r.Search) RescueThreats(r,0);
            RefreshRescue(r);
        }

        void RefreshRescue(RescueRun r)
        {
            int progress=r.Search ? (r.returning ? 9 : r.leg*3+r.count) : r.count;
            if(r.tallyState!=(progress,r.hearts) || r.tally.text.Length==0)
            {
                r.tallyState=(progress,r.hearts);
                r.tally.text=(r.Search?HarborCompanions.All[r.lead].name+"     /     Clues  ":"Residents safe  ")+
                    progress+(r.Search?" / 9        Hearts  ":" / 3        Shelter  ")+r.hearts+" / 3";
            }
            if(r.messageUntil<=r.clock)
                r.text.text=r.Search ? (r.returning?(r.leg==0?"Bring the traveler to the tent in the south.":"Take the southern path back through the woods."):
                    r.count==3?(r.leg==2?"Reach the fallen traveler.":"Follow the beacon to "+ExplorationStage.Title(28+r.leg)+"."):"Follow the golden lantern. Stay outside the red circles.") :
                    r.escort>=0?"Lead your passenger to the shelter in the north.":"Reach a gold diamond. Drive the raiders back before they reach the residents.";
            int second=Mathf.CeilToInt(r.cooldown);
            bool pad=HarborSettings.UsingPad;
            var state=(second,pad,HarborSettings.PlayStation,HarborSettings.BindingVersion);
            if(r.promptState==state && !string.IsNullOrEmpty(r.prompt.text)) return;
            r.promptState=state;
            string name=r.Search?Powers[r.lead]:"Repel";
            r.prompt.text=HarborSettings.MoveHint+"   Move     "+
                (r.Search?"[ "+HarborSettings.AttackHint+(pad?" / "+HarborSettings.HeavyHint:"")+" ]   "+(r.lead==0?"Shield Bash":r.lead==1?"Star Bolt":"Bell Wave")+"     ":"")+
                "[ "+HarborSettings.UseHint+" ]   "+name+
                (second>0?"  ("+second+"s)":"  ready")+"          [ "+(pad?HarborSettings.CancelPad:"Esc")+" ]   Leave";
        }

        void RescueNotice(RescueRun r,string message)
        {
            r.text.text=message;
            r.messageUntil=r.clock+2.1f;
            if(sound) sound.PlayOneShot(BossArt.Synth("chime"),.32f);
        }

        void MoveRescuer(RescueRun r,float dt)
        {
            var move=ApproachInput();
            var old=r.feet;
            r.feet+=move*(dt*(r.escort>=0||r.returning?236:296));
            r.feet.x=Mathf.Clamp(r.feet.x,Activity.walkArea.xMin,Activity.walkArea.xMax);
            r.feet.y=Mathf.Clamp(r.feet.y,Activity.walkArea.yMin,Activity.walkArea.yMax);
            if(r.leg==1) r.feet=FordStep(old,r.feet);
            if(!r.Search)
            {
                if(ActivityBlocked(new Vector2(r.feet.x,old.y))) r.feet.x=old.x;
                if(ActivityBlocked(r.feet)) r.feet.y=old.y;
            }
            float distance=Vector2.Distance(old,r.feet)/58;
            Sprite art;
            bool flip;
            if(r.Search)
            {
                // This scene moves in canvas coordinates while world time is paused.
                r.stride+=distance;
                if(r.stride>=.92f)
                {
                    r.stride-=.92f;
                    HarborFootfalls.CompanionStep(sound,r.lead);
                }
                r.companion.Advance(move.x,move.y,distance,r.clock);
                var frames=HarborParty.LoadFrames(r.lead);
                art=frames[r.companion.Frame%frames.Length];
                flip=r.companion.FlipX;
            }
            else
            {
                r.walker.Advance(move.x,move.y,distance,r.clock);
                bool vertical=r.walker.Vertical;
                int frame=vertical?(r.walker.Up?4:0)+(r.walker.Walking && r.walker.Step%2==1?1+r.walker.Step/2%2:0):
                    r.walker.Walking?4+r.walker.Step:0;
                art=TravelerSkin.CampFrame(vertical,frame);
                flip=r.walker.Left;
            }
            r.actor.sprite=art;
            r.actor.rectTransform.localScale=new Vector3(flip?-1:1,1,1);
            r.actor.rectTransform.sizeDelta=new Vector2(81*art.rect.width/art.rect.height,81);
            r.actor.rectTransform.anchoredPosition=r.feet+Vector2.up*40;
            r.shadow.anchoredPosition=r.feet;
            r.aura.rectTransform.anchoredPosition=r.feet+Vector2.up*24;
            r.actor.color=r.immunity>0?Mint:Color.white;
            if(r.escort>=0 || r.returning)
            {
                var follower=(r.Search?r.friend:r.people[r.escort]).rectTransform;
                Vector2 centre=r.feet+Vector2.up*39,from=centre-follower.anchoredPosition;
                if(from.magnitude>68)
                {
                    var step=centre-from.normalized*68;
                    var offset=Vector2.up*39;
                    follower.anchoredPosition=r.leg==1 ? FordStep(follower.anchoredPosition-offset,step-offset)+offset : step;
                }
            }
        }

        void RescueAttack(RescueRun r,Gamepad pad)
        {
            var mouse=Mouse.current;
            bool held=pad!=null && pad.rightShoulder.isPressed || mouse!=null &&
                (HarborSettings.RightAttack?mouse.rightButton:mouse.leftButton).isPressed;
            bool heavy=pad!=null && pad.rightTrigger.wasPressedThisFrame;
            if((held || heavy) && r.clock>=r.attackReady)
            {
                r.attackStart=r.clock;
                r.heavy=heavy;
                r.attackReady=r.clock+(r.lead==0?.55f:.78f)*(heavy?1.5f:1);
                r.strikeLeft=r.companion.FlipX;
                r.strikePoint=r.feet+Vector2.right*(r.strikeLeft?-75:75);
                float range=r.lead==0?125:r.lead==1?330:215;
                for(int i=0;i<r.enemy.Length;i++)
                {
                    float d=Vector2.Distance(r.feet,r.enemy[i]);
                    if(d>range || r.stunned[i]>0) continue;
                    range=d;
                    r.strikeTarget=i;
                    r.strikePoint=r.enemy[i];
                    r.strikeLeft=r.strikePoint.x<r.feet.x;
                }
                if(sound) sound.PlayOneShot(BossArt.Synth(r.lead==0?"buckler":r.lead==1?"starlight":"handbell"),.42f);
            }
            float age=r.clock-r.attackStart;
            r.wave.enabled=age<.38f;
            Vector2 path=(r.strikePoint-r.feet)/68;
            for(int i=0;i<r.accents.Length;i++)
            {
                Image part=r.accents[i];
                part.enabled=age<CompanionFlourish.Duration;
                if(!part.enabled) continue;
                CompanionFlourish.Sample(r.lead,i,age,path,out var at,out var size,out float angle,out var tint);
                part.rectTransform.anchoredPosition=r.feet+Vector2.up*37+at*68;
                part.rectTransform.sizeDelta=size*68;
                part.rectTransform.localRotation=Quaternion.Euler(0,0,angle);
                part.color=tint;
            }
            if(!r.wave.enabled) return;
            var frames=HarborParty.LoadAttackFrames(r.lead);
            if(age<.33f && frames.Length>=3)
            {
                var art=HarborParty.AttackPose(frames,age/.33f);
                r.actor.sprite=art;
                // Anchor the sprite at its authored feet even when a staff reaches past the body.
                float scale=68f/art.pixelsPerUnit;
                r.actor.rectTransform.sizeDelta=art.rect.size*scale;
                Vector2 offset=(art.rect.size*.5f-art.pivot)*scale;
                if(r.strikeLeft) offset.x=-offset.x;
                if(r.lead==0) offset+=path.normalized*(68*CompanionFlourish.Dash(age));
                r.actor.rectTransform.anchoredPosition=r.feet+offset;
                r.actor.rectTransform.localScale=new Vector3(r.strikeLeft?-1:1,1,1);
            }
            if(r.strikeTarget>=0)
            {
                r.strikePoint=r.enemy[r.strikeTarget];
                if(age>=.11f)
                {
                    r.stunned[r.strikeTarget]=(r.lead==0?1.8f:1.2f)*(r.heavy?1.8f:1);
                    r.strikeTarget=-1;
                    if(sound) sound.PlayOneShot(BossArt.Synth("chime"),.22f);
                }
            }
            r.wave.rectTransform.anchoredPosition=Vector2.Lerp(r.feet,r.strikePoint,age/.11f)+Vector2.up*37;
            r.wave.rectTransform.sizeDelta=Vector2.one*Mathf.Lerp(18,r.heavy?144:102,age/.38f);
            r.wave.canvasRenderer.SetAlpha(1-Mathf.InverseLerp(.2f,.38f,age));
        }

        void RescuePower(RescueRun r)
        {
            if(r.cooldown>0) return;
            if(!r.Search && !Array.Exists(r.enemy,pos=>Vector2.Distance(r.feet,pos)<=217))
            {
                RescueNotice(r,"Move closer to a raider. Repel is still ready.");
                return;
            }
            if(r.lead==HarborCompanions.Aria && r.hearts==3) { RescueNotice(r,"Your party is already well.");return; }
            r.cooldown=r.Search?9:1.35f;
            r.effect=r.Search ? r.lead==HarborCompanions.Luna?5:4 : .36f;
            if(!r.Search)
            {
                for(int i=0;i<3;i++)
                {
                    if(Vector2.Distance(r.feet,r.enemy[i])>217) continue;
                    r.enemy[i].y=-319;
                    r.stunned[i]=1.3f;
                }
            }
            else if(r.lead==HarborCompanions.Kael) r.immunity=4;
            else if(r.lead==HarborCompanions.Aria) r.hearts++;
            r.pulse.rectTransform.anchoredPosition=r.feet;
            if(sound) sound.PlayOneShot(BossArt.Synth("whoosh"),.48f);
        }

        // Keep the destination visible during the return trip, including after changing clearings.
        void MarkReturnTrail(RescueRun r)
        {
            r.destination=Trailhead;
            r.target.anchoredPosition=Trailhead;
            r.lantern.enabled=false;
        }

        bool SearchTrail(RescueRun r)
        {
            if(Vector2.Distance(r.feet,r.destination)>67) return false;
            if(r.returning)
            {
                if(r.leg==0) return true;
                StartRescue(r.close,r.lead,r.leg-1,true,r.hearts,r.cooldown);
                return false;
            }
            if(r.count<3)
            {
                RescueNotice(r,Discoveries[3*r.leg+r.count]);
                r.destination=Clues[r.order[++r.count]];
                r.target.anchoredPosition=r.destination;
                if(r.count==3 && r.leg==2)
                {
                    r.friend.gameObject.SetActive(true);
                    r.lantern.enabled=false;
                }
            }
            else if(r.leg<2) StartRescue(r.close,r.lead,r.leg+1,false,r.hearts,r.cooldown);
            else
            {
                r.returning=true;
                r.friend.sprite=TravelerSkin.CampFrame(false,0);
                r.friend.rectTransform.sizeDelta=new Vector2(56,78);
                MarkReturnTrail(r);
                RescueNotice(r,r.lead==0?"Kael: Lean on my shield. I have you.":r.lead==1?
                    "Luna: You left nine lights for me. Now follow mine.":
                    "Aria: Squeeze my hand if you can hear the bell. Good. Slowly now.");
            }
            return false;
        }

        bool EscortResident(RescueRun r)
        {
            if(r.escort<0)
            {
                for(int i=0;i<3;i++)
                {
                    if(!r.people[i].gameObject.activeSelf || Vector2.Distance(r.feet,Stranded[i])>74) continue;
                    r.escort=i;
                    r.lamps[i].gameObject.SetActive(false);
                    RescueNotice(r,"Follow me! We're going to the northern shelter.");
                    break;
                }
            }
            else if(Vector2.Distance(Refuge,r.feet)<81)
            {
                r.people[r.escort].gameObject.SetActive(false);
                r.escort=-1;
                r.count++;
                RescueNotice(r,r.count==1?"One safe. Two more to go!":r.count==2?"One more out on the quay!":"Everyone is safe!");
            }
            return r.count==3;
        }

        void RescueThreats(RescueRun r,float dt)
        {
            bool frozen=r.lead==HarborCompanions.Luna && r.effect>0;
            if(!frozen) r.patrol+=dt;
            for(int i=0;i<3;i++)
            {
                if(r.Search)
                {
                    if(!frozen) r.delay[i]+=Mathf.Min(dt,r.stunned[i]);
                    r.stunned[i]=Mathf.Max(0,r.stunned[i]-dt);
                    float phase=i*2.1f, t=r.patrol-r.delay[i];
                    r.enemy[i]=(Vector2)Activity.approaches[i].localPosition+new Vector2(128*Mathf.Sin(t*1.21f+phase),
                        (i==1?118:163)*Mathf.Cos(t*1.45f+phase));
                }
                else
                {
                    bool waiting=r.people[i].gameObject.activeSelf && r.escort!=i;
                    if(waiting) r.lamps[i].anchoredPosition=Stranded[i]+Vector2.up*(97+6*Mathf.Sin(r.clock*5));
                    if(r.stunned[i]>0) r.stunned[i]-=dt;
                    else
                    {
                        // Each raider pursues one resident. Once that lane is
                        // evacuated, it turns toward the shelter instead.
                        Vector2 goal=waiting?Stranded[i]:Refuge;
                        r.enemy[i]=Vector2.MoveTowards(r.enemy[i],goal,dt*(36+r.count*8));
                        if(Vector2.Distance(r.enemy[i],goal)<24)
                        {
                            if(r.immunity<=0) { r.hearts--; r.immunity=1.2f; }
                            r.enemy[i]=Activity.approaches[i].localPosition;
                            RescueNotice(r,"A raider got through! Move close and use Repel.");
                        }
                    }
                }
                var pos=r.enemy[i];
                if(r.Search && r.stunned[i]<=0 && !frozen && r.immunity<=0 && Vector2.Distance(r.feet,pos)<56)
                {
                    r.hearts--;
                    r.immunity=1.9f;
                    RescueNotice(r,"A spirit caught your shadow. Keep moving!");
                }
                r.warnings[i].rectTransform.anchoredPosition=pos;
                r.warnings[i].color=frozen || r.stunned[i]>0?Mint:Hex(0xff746c,.82f);
                r.spirits[i].rectTransform.anchoredPosition=pos+Vector2.up*(42+6*Mathf.Sin(r.patrol*4+i));
                r.spirits[i].sprite=(r.Search?SeasonArt.LunarFrames:SeasonArt.StalkerFrames)[(int)(r.patrol*5+i)%2];
                r.spirits[i].color=frozen || r.stunned[i]>0?Mint:Color.white;
            }
        }

        void TickRescue(bool escape,Gamepad pad)
        {
            var r=rescue;
            if(r==null) return;
            if(escape || pad!=null && pad.buttonEast.wasPressedThisFrame)
            {
                rescue=null;
                r.close();
                return;
            }
            float dt=Mathf.Min(.08f,Time.unscaledDeltaTime);
            r.clock+=dt;
            r.cooldown=Mathf.Max(0,r.cooldown-dt);
            r.effect=Mathf.Max(0,r.effect-dt);
            r.immunity-=dt;
            MoveRescuer(r,dt);
            if(r.Search) RescueAttack(r,pad);
            if(HarborSettings.Interact || Input.GetKeyDown(KeyCode.Return)) RescuePower(r);
            r.pulse.enabled=r.effect>0;
            if(r.effect>0)
            {
                if(r.Search) r.pulse.rectTransform.anchoredPosition=r.feet;
                r.pulse.rectTransform.sizeDelta=Vector2.one*(r.Search?128:434*(1-r.effect/.36f));
            }
            bool won=r.Search?SearchTrail(r):EscortResident(r);
            if(game.World.ChangingStage || page!=Page.Rescue) return;
            if(!won) RescueThreats(r,dt);
            if(won || r.hearts<=0) FinishRescue(r,won);
            else RefreshRescue(r);
        }

        void FinishRescue(RescueRun r,bool won)
        {
            rescue=null;
            int flag=r.Search?2:1;
            string prize="";
            if(won && (r.Search ? (game.Progress.searchWins & (1<<r.lead))==0 : (game.Progress.rescueFlags&flag)==0))
            {
                game.Progress.rescueFlags|=flag;
                game.Progress.AddDust(4);
                prize="+4 skill dust";
                if(r.Search)
                {
                    game.Progress.searchWins|=1<<r.lead;
                    int bond=game.Progress.AddCompanionBond(r.lead,12);
                    if(bond>0) prize+="     /     +"+bond+" bond with "+HarborCompanions.All[r.lead].name;
                }
                game.Save();
            }
            Begin(Page.People,r.close);
            Backdrop(r.Search?"Woodland":"Harbor");
            var frame=Frame(root,0,0,734,347);
            Label(frame,won?(r.Search?"Two shadows by the fire":"Three voices at the bell"):"The fog closes in",0,110,682,53,30,Gold);
            string ending=r.Search?(won?HarborCompanions.All[r.lead].name+" finds an extra mug by the fire. The traveler had been keeping it warm all night.":
                "The spirits have covered the trail. Take a moment at camp and try another path."):
                won?"The bell keeper pulls the rope. Two voices join the note. The tide turns, and the quay is quiet again.":
                "The shelter doors have given way. A lantern pulse can push several raiders back at once.";
            Label(frame,ending,0,36,638,88,20,Cream);
            Label(frame,prize,0,-35,635,39,19,Mint);
            ActionButton(frame,won?"Play again":"Retry",-144,-109,244,()=>Rescue(r.close,r.Search));
            ActionButton(frame,"Back",144,-109,244,r.close,won);
            Select(won?1:0);
        }
    }
}
