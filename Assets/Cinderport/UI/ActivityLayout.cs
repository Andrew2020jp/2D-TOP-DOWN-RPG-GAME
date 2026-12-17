using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        ExplorationStage Activity => game.World.Activity;
        Vector2 activityEntry;
        float activityUntil;

        // These stages use canvas coordinates while the world clock is paused.
        // Follow the approach briefly through each map's own collision checks.
        void StartApproach(Vector2 direction)
        {
            activityEntry = direction.normalized;
            activityUntil = Time.unscaledTime + .17f;
        }

        Vector2 ApproachInput()
        {
            Vector2 input = HarborSettings.CampMove();
            if (input != Vector2.zero || HarborSettings.Interact) activityUntil = 0;
            return Time.unscaledTime < activityUntil ? activityEntry : input;
        }
        internal void OpenClearing() => game.World.OpenStage(ExplorationStage.Camp,_=>EnterCampMap());

        // These activities move the hero in canvas units while Physics2D is paused.
        // Store the same outlines as the world props, in the walking plane of the UI.
        readonly List<(Rect bounds, Vector2[] path)> activitySolids = new List<(Rect, Vector2[])>();

        void ReadActivityScenery(Transform dressing)
        {
            activitySolids.Clear();
            foreach(var image in dressing.GetComponentsInChildren<Image>())
            {
                if (SolidActivityProp(image.name)) AddActivitySolid(image);
            }
        }

        // The original panels use atlas cell names. The later landmark layer
        // names the same props by role. Hanging lamps and ground art stay clear.
        static bool SolidActivityProp(string key) => key.StartsWith("Houses", System.StringComparison.Ordinal) ||
            key is "Season_NightAwning" or "Market5" or "Market7" or "Wharf2" or "Wharf3" or "Wharf4" or
                "Wharf6" or "Wharf7" or "Supplies2" or "FlowerCart" or "Lamp" or "Freight" or "Dory" or
                "Sailboat" or "Winch" or "Pillar" or "Crystal" or "Tent" or "Timber" or "Basket" or
                "Provisions" or "Festival";

        void AddActivitySolid(Image image)
        {
            if(!image.sprite) return;
            var tr=image.rectTransform;
            var rect=tr.rect;
            if (image.preserveAspect)
            {
                var pixels = image.sprite.rect.size;
                var size = pixels * Mathf.Min(rect.width / pixels.x, rect.height / pixels.y);
                rect.position += Vector2.Scale(rect.size - size, tr.pivot);
                rect.size = size;
            }
            // All panels are direct children of the scene or its centred scenery layer.
            var matrix=Matrix4x4.TRS(tr.localPosition,tr.localRotation,tr.localScale);
            foreach(var loop in SpriteContour.Shape(image.sprite))
            {
                var path=new Vector2[loop.Length];
                var min=Vector2.positiveInfinity;
                var max=Vector2.negativeInfinity;
                for(int i=0;i<loop.Length;i++)
                {
                    path[i]=matrix.MultiplyPoint3x4(Rect.NormalizedToPoint(rect,loop[i]));
                    min=Vector2.Min(min,path[i]);
                    max=Vector2.Max(max,path[i]);
                }
                activitySolids.Add((Rect.MinMaxRect(min.x,min.y,max.x,max.y),path));
            }
        }

        bool ActivityBlocked(Vector2 feet)
        {
            foreach(var item in activitySolids)
            {
                if(!item.bounds.Contains(feet)) continue;
                var path=item.path;
                bool inside=false;
                for(int j=0,k=path.Length-1;j<path.Length;k=j++)
                {
                    Vector2 a=path[j], b=path[k];
                    if((a.y>feet.y)!=(b.y>feet.y) && feet.x<a.x+(b.x-a.x)*(feet.y-a.y)/(b.y-a.y))
                        inside=!inside;
                }
                if(inside) return true;
            }
            return false;
        }

        // A slow frame moves the traveler up to 25 canvas units, enough to
        // skip a lamp post entirely. Stop at its edge and slide on the other axis.
        Vector2 WalkAxis(Vector2 from, Vector2 to)
        {
            int steps = Mathf.CeilToInt(Vector2.Distance(from, to) / 2f);
            Vector2 last = from;
            for (int i = 1; i <= steps; i++)
            {
                var point = Vector2.Lerp(from, to, (float)i / steps);
                if (ActivityBlocked(point)) break;
                last = point;
            }
            return last;
        }

        Vector2 WalkPastScenery(Vector2 from, Vector2 to)
        {
            var across = WalkAxis(from, new Vector2(to.x, from.y));
            return WalkAxis(across, new Vector2(across.x, to.y));
        }

#if UNITY_EDITOR
        public void CheckActivityScenery(ExplorationStage stage, System.Action<bool, string> require)
        {
            ReadActivityScenery(stage.scenery);
            require(!ActivityBlocked(stage.arrival.localPosition), "scenery blocks the arrival");
            foreach (var image in stage.scenery.GetComponentsInChildren<Image>())
            {
                if (image.name is not ("Market7" or "Market5" or "Wharf6" or "Lamp")) continue;
                Vector2 at = image.rectTransform.localPosition;
                require(ActivityBlocked(at), "walk-through " + image.name + " at " + at);
                if (image.name is "Wharf6" or "Lamp")
                {
                    Vector2 step = Vector2.right * 12f;
                    require(WalkAxis(at - step, at + step).x < at.x && WalkAxis(at + step, at - step).x > at.x,
                        "single frame can skip a lamp post at " + at);
                }
            }
        }

        internal void TestShore(int id)
        {
            game.World.OpenStage(ExplorationStage.EventStart,_=>{
                Ocean(Play);
                EnterShore(id);
            });
        }

        // Keep the same 1280x720 coordinate space in Scene View and in the shared HUD.
        // Scenery is cloned below the animated actors. Sites are their authoring handles.
        public static ExplorationStage AuthorActivity(int id)
        {
            var root=Box(null,ExplorationStage.Title(id),0,0,1280,720);
            root.gameObject.AddComponent<Canvas>().renderMode=RenderMode.WorldSpace;
            var map=root.gameObject.AddComponent<ExplorationStage>();
            map.id=id;
            map.surface=id==15 || id==19 || id>=28 ? CampArt.Clearing() : id==18 ? RescueQuay() :
                id==20 || id==21 ? RevelGround(id==20) : OceanArt.Water;
            Panel(root,0,0,1280,720,Color.white,map.surface).name="Surface";
            var scene=map.scenery=Box(root,"Scenery",0,0,1280,720);
            Image Picture(Sprite sprite,Vector2 p,float height) =>
                Panel(scene,p.x,p.y,height*sprite.rect.width/sprite.rect.height,height,Color.white,sprite);
            Transform Pin(string label,Vector2 at,Sprite icon,float size=65)
            {
                var pin=Panel(root,at.x,at.y,size,size,Color.white,icon);
                pin.preserveAspect=true;
                pin.name=label;
                return pin.transform;
            }
            void Points(Vector2[] points,string[] labels,System.Func<int,Sprite> art)
            {
                map.sites=new Transform[points.Length];
                for(int i=0;i<points.Length;i++)
                    map.sites[i]=Pin(labels==null ? "Site "+(i+1) : labels[i],points[i],art(i),id==16?141:71);
            }
            var spawn=Vector2.zero;
            switch(id)
            {
                case 15:
                    map.walkArea=Rect.MinMaxRect(-411,-254,411,195);
                    spawn=new Vector2(0,-146);
                    AuthorCamp(scene);
                    Points(DefaultCamp,CampLabels,i=>i==0?CampArt.Tent:i==1?CampArt.Pot:i==2?CampArt.Fire:
                        i<6?HarborArt.CompanionPortrait(i-3):HarborArt.Trail(10));
                    map.exit=map.sites[6];
                    break;
                case 16:
                    map.walkArea=Rect.MinMaxRect(-582,-223,582,246);
                    spawn=new Vector2(-475,-186);
                    Picture(HarborArt.Market(9),new Vector2(-566,-163),90);
                    Points(DefaultStops,SeaNames,i=>i==1?HarborArt.Market(11):OceanArt.Isle);
                    break;
                case 17:
                    map.walkArea=Rect.MinMaxRect(-441,-194,441,183);
                    spawn=new Vector2(-128,-151);
                    AuthorDeck(scene);
                    Sprite[] deck={CampArt.Pot,HarborArt.Prop(7),HarborArt.Prop(6),HarborRebirthArt.SeaBuoy};
                    Points(DefaultDeck,deckLabels,i=>deck[i]);
                    break;
                case 18: case 19: case 28: case 29:
                    bool search=id!=18;
                    map.walkArea=Rect.MinMaxRect(-513,-217,513,165);
                    spawn=new Vector2(0,search?-192:80);
                    AuthorRescue(scene,search);
                    map.exit=Pin(search?"Trailhead":"Shelter",new Vector2(0,search?-192:143),search?CampArt.Tent:HarborArt.Building(0),102);
                    if(id==28)
                    {
                        foreach(int side in new[]{-1,1})
                        {
                            for(int j=-10;j<=10;j++)
                            {
                                float y=side*(48+5*Mathf.Cos(j*2));
                                Panel(scene,j*62,y,66,11,Hex(0x254445));
                                Panel(scene,j*62,y-side*6,66,3,Hex(0x81dfed));
                                if(j%3==1 || j%3==-2) Picture(HarborArt.Prop(5),new Vector2(j*62,y+17),44);
                            }
                        }
                        for(int bridge=-1;bridge<=1;bridge++)
                        {
                            float x=bridge*FordSpan;
                            Panel(scene,x,0,120,126,Hex(0x37263c));
                            for(int k=-4;k<=4;k++)
                                Panel(scene,x,k*14,124,12,k%2==0?Hex(0xb27c57):Hex(0x92614e));
                            foreach(int side in new[]{-1,1})
                            {
                                Panel(scene,x+side*55,0,7,134,Hex(0x502f3b));
                                Picture(HarborArt.Prop(6),new Vector2(x+side*64,62),67);
                            }
                        }
                    }
                    if(id==29)
                        for(int side=-1;side<=1;side+=2)
                            for(int j=0;j<7;j++)
                                Picture(j%3==0?HarborArt.Supply(2):HarborArt.Prop(5),new Vector2(side*(150+62*j),j%2==0?212:-236),j%3==0?94:51);
                    Points(id==28?new[]{new Vector2(-346,-99),new Vector2(-441,131),new Vector2(-120,74),new Vector2(414,80),new Vector2(220,-139)}:
                        id==29?new[]{new Vector2(-426,9),new Vector2(-178,-132),new Vector2(70,161),new Vector2(375,-131),new Vector2(402,112)}:
                        search?DefaultClues:DefaultStranded,null,i=>search?HarborArt.Prop(6):HarborArt.Resident(24+2*i));
                    map.approaches=new Transform[3];
                    for(int i=0;i<3;i++)
                        map.approaches[i]=Pin("Spirit "+i,new Vector2((i-1)*(search?274:468),search?(i==1?8:-32):(i==1?-404:-325)),HarborArt.Trail(1));
                    break;
                case 20: case 21:
                    bool cave=id==20;
                    map.walkArea=Rect.MinMaxRect(-415,-248,415,173);
                    spawn=new Vector2(-111,-180);
                    AuthorSquare(scene,cave);
                    Points(cave?DefaultGlass:DefaultRevel,cave?GlassNames:RevelNames,
                        i=>i==(cave?8:6)?HarborArt.Trail(10):cave&&i>=3?HarborRebirthArt.CrystalVeinFull:
                        !cave&&i>=3?HarborArt.CompanionPortrait(i-3):HarborArt.Resident(37+i));
                    map.exit=map.sites[map.sites.Length-1];
                    break;
                case 22: case 24:
                    map.walkArea=Rect.MinMaxRect(-335,-165,335,165);
                    spawn=new Vector2(0,-139);
                    Picture(OceanArt.Isle,Vector2.zero,521);
                    Picture(HarborArt.Prop(2),new Vector2(0,-219),79);
                    for(int side=-1;side<=1;side+=2)
                    {
                        Picture(HarborArt.Prop(3),new Vector2(302*side,166),162);
                        Picture(HarborArt.Prop(5),new Vector2(303*side,-111),72);
                    }
                    Points(id==22?SeaCaches:DefaultLamps,id==22?null:LampNames,i=>id==22?HarborArt.Trail(8):HarborArt.Prop(6));
                    break;
                case 23:
                    spawn=new Vector2(0,-161);
                    var wreck=Picture(HarborArt.Market(11),new Vector2(0,93),312);
                    wreck.color=Hex(0xacb1b9);
                    wreck.rectTransform.localRotation=Quaternion.Euler(0,0,-28);
                    Panel(scene,0,2,386,46,Hex(0x9cebe8,.38f),BossArt.Ellipse);
                    Picture(HarborArt.Trail(8),new Vector2(0,-60),64);
                    map.sites=new[]{wreck.transform};
                    break;
            }
            map.arrival=Pin(id==23?"Winch":"Arrival",spawn,id==16?HarborArt.Prop(2):HarborArt.Trail(10),48);
            return map;
        }

        static void AuthorCamp(RectTransform scene)
        {
            bool night=false;
            Color shade=Color.white;
            void Place(Sprite sprite,float x,float y,float h,Color tint) =>
                Panel(scene,x,y+h*.5f,h*sprite.rect.width/sprite.rect.height,h,tint,sprite);
            var rng=new System.Random(703);
            for(int i=-5;i<=5;i++)
            {
                Place(HarborArt.Prop(i%3==1?4:3),i*126,199+rng.Next(59),213,shade);
                if(Mathf.Abs(i)>1) Place(HarborArt.Prop(3),i*124,-439+rng.Next(27),191,shade);
            }
            for(int side=-1;side<=1;side+=2)
            {
                for(int j=2;j>=-3;j--)
                {
                    Place(HarborArt.Prop(j==0?4:3),side*rng.Next(537,621),j*99,193,shade);
                    Place(HarborArt.Prop(5),side*rng.Next(441,500),j*83,62,shade);
                }
                for(int j=0;j<11;j++)
                    Place(HarborArt.Prop(5),side*rng.Next(149,435),rng.Next(-285,-217),rng.Next(30,58),shade);
                Place(HarborArt.Prop(6),side*112,-243,92,shade);
                Panel(scene,side*112,-173,154,154,Hex(0xffad46,night?.66f:.2f),BossArt.SoftDisc);
                Place(HarborArt.Market(7),side*201,-133,62,shade);
            }
            Place(HarborArt.Prop(7),406,110,82,shade);
            Place(HarborArt.Prop(7),-423,108,74,shade);
        }
        static void AuthorDeck(RectTransform scene)
        {
            for(int i=0;i<23;i++)
            {
                float w=950-Mathf.Pow(Mathf.Abs(i-11)/11f,3)*328;
                Panel(scene,0,220-i*20,w+18,21,Hex(0x31233b));
                Panel(scene,0,220-i*20,w,18,i%3==0?Hex(0x865447):Hex(0x73463f));
                Panel(scene,(i%4-2)*104,220-i*20,3,18,Hex(0x432944));
            }
            for(int side=-1;side<=1;side+=2)
            {
                for(int x=-3;x<=3;x++)
                {
                    float px=x*98,py=side*207;
                    Panel(scene,px,py,98,7,Hex(0x341c30));
                    Panel(scene,px,py+5,98,3,Hex(0xdd9b60));
                    Panel(scene,px,py,15,24,Hex(0x3a2030));
                    Panel(scene,px,py+6,11,8,Hex(0xd68e57));
                }
                Panel(scene,side*365,-119,94,89,Hex(0xb29186),HarborArt.Market(5)).preserveAspect=true;
                Panel(scene,side*360,-105,232,210,Hex(0x6ed8da,.38f),BossArt.SoftDisc);
                Panel(scene,side*90,58,21,89,Hex(0xc3854f));
                Panel(scene,side*59,60,34,76,Hex(0x96383d));
                Panel(scene,side*59,60,29,21,Hex(0xffdcaa),BossArt.Ellipse);
            }
        }
        static void AuthorRescue(RectTransform scene,bool search)
        {
            var shade=search?Hex(0x717fb5):Hex(0xafadd7);
            for(int i=-4;i<=4;i++)
                RescueSprite(scene,search?HarborArt.Prop(3):HarborArt.House((i+4)%4),
                    new Vector2(i*148,191+10*(i%2)),search?196:172,shade);
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=-2;i<=1;i++)
                    RescueSprite(scene,search?HarborArt.Prop(3):HarborArt.Prop(7),
                        new Vector2(side*590,i*118-12),search?168:116,shade);
                if(search)
                {
                    for(int i=0;i<6;i++)
                        RescueSprite(scene,HarborArt.Prop(5),new Vector2(side*(120+i*86),-322+i%2*25),75,shade);
                }
                else
                {
                    RescueSprite(scene,SeasonArt.NightAwning,new Vector2(side*349,175),102,Color.white);
                    RescueSprite(scene,HarborArt.Prop(6),new Vector2(side*150,162),109,Color.white);
                    Panel(scene,side*150,242,198,198,Hex(0xffbf63,.7f),BossArt.SoftDisc);
                    RescueSprite(scene,HarborArt.Prop(2),new Vector2(side*318,-363),120,shade);
                }
            }
        }
        static void AuthorSquare(RectTransform scene,bool inLowglass)
        {
            bool dawn=false;
            Color light=inLowglass?Hex(0x8ab7ff):Gold;
            void Place(Sprite icon,float x,float y,float h,Color tint)=>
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
                        Place(HarborArt.Resident(14+i+(side>0?12:0)),side*458,y,78,Color.white);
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
        }
#endif
    }
}
