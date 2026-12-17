using UnityEngine;
using Kind=Cinderport.Frontier.Kind;
using Ground=Cinderport.Frontier.Ground;

namespace Cinderport
{
    public sealed partial class HarborWorld
    {
        const int WildRoom=16, WildDoor=900;
        internal Frontier Wild {get;private set;}
        internal Sprite WildMap {get;private set;}
        internal bool InFrontier=>Inside && RoomIndex==WildRoom && Wild!=null;
        internal Vector2 WildOffset=>((InsideHidden?lastFooting:(Vector2)player.position)-RoomCentre(WildRoom))*.5f;
        internal string WildTitle=>(InsideHidden?HiddenNames[Wild.zone]:Frontier.Names[Wild.zone])+"    /    "+HarborSettings.MapHint+"   Trail map";
        GameObject wildRoot;
        SpriteRenderer[] wildMarkers;
        SpriteRenderer wildGround;
        HarborNpcAnimator[] shoreFolk;
        readonly System.Collections.Generic.List<SpriteRenderer> wildLights=new System.Collections.Generic.List<SpriteRenderer>();

        void ClearFrontier()
        {
            ClearHiddenRoom();
            wildRoot=null;
            WildMap=null;
            wildLights.Clear();
            fishingPools.Clear();
            wildGround=null;
            Wild=null; wildMarkers=null; shoreFolk=null;
        }

        internal Vector2 WildPoint(int index) => interior.sites[index].position;

        internal void EnterFrontier(int zone)
        {
            int previous=InFrontier?Wild.zone:-1;
            OpenStage(ExplorationStage.FrontierStart+zone,map=>ActivateFrontier(zone,previous,map));
        }

        void ActivateFrontier(int zone,int previous,ExplorationStage map)
        {
            RoomIndex=WildRoom;
            Wild=new Frontier(zone);
            wildRoot=map.gameObject;
            map.transform.position=RoomCentre(WildRoom);
            wildGround=map.terrain;
            WildMap=wildGround.sprite;
            wildLights.AddRange(map.lamps);
            foreach(var lamp in wildLights) lamp.color=Color.clear;
            if(zone==0 || zone==1 || zone==3)
                HarborCurrent.Over(wildGround,zone==3 ? HarborCurrent.Surface.Canal : HarborCurrent.Surface.River);
            if(zone==2) HarborCurrent.Over(map.transform.Find("Well").GetComponent<SpriteRenderer>(),HarborCurrent.Surface.Fountain);
            wildRoot.SetActive(true);
            var g=HarborGame.Instance;
            var sites=Frontier.Sites[zone];
            wildMarkers=map.markers;
            shoreFolk=new HarborNpcAnimator[sites.Length];
            int entry=0;
            for(int i=0;i<sites.Length;i++)
            {
                var s=sites[i];
                if(map.approaches[i]) map.approaches[i].gameObject.SetActive(false);
                if((s.kind==Kind.Route || s.kind==Kind.Secret || s.kind==Kind.Gate) && s.id==previous) entry=i;
                var at=WildPoint(i);
                if(s.kind==Kind.Elite || s.kind==Kind.Patrol)
                {
                    map.sites[i].gameObject.SetActive(false);
                    bool elite=s.kind==Kind.Elite;
                    if(elite && g.Progress.WildDefeated(s.id)) continue;
                    var actor=new GameObject(s.name);
                    actor.transform.SetParent(wildRoot.transform,false);
                    var foe=actor.AddComponent<WayfarerEnemy>();
                    if(elite) foe.BeginElite(s.id,at,player,()=>{
                        if(!g.Progress.WinWild(s.id)) return;
                        HarborGame.AwardExperience(65);
                        g.Progress.AddDust(3);
                        g.Bag.AddMaterial(HarborArmory.Shard,1);
                        g.Save();
                        g.Notify(s.name+" defeated    /    +3 Skill Dust");
                    });
                    else if(s.id>=Frontier.SeaPatrolStart) foe.BeginShorePatrol(s.id-Frontier.SeaPatrolStart,at,player);
                    else foe.BeginKeeper(s.id,at,player,()=>HarborGame.AwardExperience(5),true);
                    continue;
                }
                if(s.kind==Kind.NetKeeper || s.kind==Kind.Cook)
                {
                    var person=wildMarkers[i];
                    HarborGaze.Wear(person,s.id);
                    var foot=BossArt.NewSprite(map.sites[i],"Shadow",BossArt.Ellipse,new Color(0,0,.1f,.34f),-12);
                    foot.transform.localScale=new Vector3(.85f,.23f,1);
                    foot.transform.position=person.transform.position;
                    shoreFolk[i]=person.gameObject.AddComponent<HarborNpcAnimator>();
                    shoreFolk[i].Bind(s.id,person,foot.transform,null);
                }
                if(s.kind==Kind.Salvage && g.Progress.FoundBell(s.id)) OpenSalvage(i);
                if(s.kind==Kind.Fish) MarkPool(s,wildMarkers[i],map.halos[i]);
            }
            MarkHiddenRoom();
            UpdatePools(g.Progress);
            var landing = map.approaches[entry].position;
            g.StepInside(landing, landing - map.sites[entry].position);
            Nearby=-1;
            SetCamera(player.position);
            g.Save();
            g.Interface.Play();
        }

        internal void OpenSalvage(int index)
        {
            wildMarkers[index].sprite=HarborArt.Trail(9);
            // The raised lid blocks where it is drawn.
            SpriteContour.Solid(wildMarkers[index]);
            interior.halos[index].enabled=false;
        }

        internal static bool IsFrontier(int id)=>id>=WildDoor && id<WildDoor+40;
        void UpdateFrontier(ref float best,ref int nearest)
        {
            if(!InFrontier)
            {
                if(RoomIndex==1 && Vector2.Distance(player.position,interior.sites[0].position)<best) nearest=WildDoor;
                return;
            }
            var p=HarborGame.Instance.Progress;
            float strength=Wild.zone>=3?1:LanternStrength(p);
            if(Wild.zone<3) wildGround.color=Color.Lerp(Color.white,new Color(.55f,.69f,.99f),strength);
            foreach(var light in wildLights)
                light.color=new Color(1,.68f,.26f,strength*(.55f+.055f*Mathf.Sin(Time.time*3+light.transform.position.x)));
            UpdatePools(p);
            nearest=-1; best=1.95f;
            CheckHiddenRoom(ref best,ref nearest);
            if(InsideHidden) return;
            for(int i=0;i<wildMarkers.Length;i++)
            {
                if(!wildMarkers[i]) continue;
                var s=Frontier.Sites[Wild.zone][i];
                bool spent=(s.kind==Kind.Fish || s.kind==Kind.Ore) && !p.CanHarvestWild(s.id);
                if(s.kind==Kind.Cache && p.WildStep(Wild.zone-3)>=5 && wildMarkers[i].sprite!=HarborArt.Trail(9))
                {
                    wildMarkers[i].sprite=HarborArt.Trail(9);
                    SpriteContour.Solid(wildMarkers[i]);
                }
                wildMarkers[i].color=spent?Color.gray:Color.white;
                float d=Vector2.Distance(player.position,WildPoint(i));
                if(shoreFolk[i])
                {
                    Vector2 foot=WildPoint(i)+Vector2.down*.32f;
                    shoreFolk[i].Pose(foot,player.position.x<foot.x,d<1.95f);
                }
                if(d<best){best=d;nearest=WildDoor+1+i;}
            }
        }
        internal string FrontierLabel(int id)
        {
            if(id==WildDoor) return "Read the Reedwater chart";
            var site=Frontier.Sites[Wild.zone][id-WildDoor-1];
            var p=HarborGame.Instance.Progress;
            if((site.kind==Kind.Fish || site.kind==Kind.Ore) && !p.CanHarvestWild(site.id))
                return site.name+"   /   Recovering";
            if(site.kind==Kind.Cache && p.WildStep(Wild.zone-3)>=5) return site.name+"   /   Opened";
            if(site.kind==Kind.Salvage && p.FoundBell(site.id)) return site.name+"   /   Opened";
            return site.name;
        }
        internal void FrontierAction(int id)
        {
            if(Nearby!=id) return;
            var g=HarborGame.Instance;
            var p=g.Progress;
            if(id==WildDoor){g.Interface.FrontierLog(g.Interface.Play);return;}
            if(!InFrontier) return;
            var s=Frontier.Sites[Wild.zone][id-WildDoor-1];
            switch(s.kind)
            {
                case Kind.NetKeeper: case Kind.Cook: case Kind.Salvage:
                    g.Interface.ReedwaterVisit(s,id-WildDoor-1);return;
                case Kind.Camp: g.Interface.Camp(g.Interface.Play);return;
                case Kind.Port: Outside();return;
                case Kind.Secret:
                    if(p.chartPieces!=3){g.Notify("A fish and a pick are carved into the arch. Check the trail map.");return;}
                    goto case Kind.Route;
                case Kind.Gate:
                    if(p.WildStep(s.id-3)==0){g.Notify("Sealed. Ask "+(s.id==3?"Nell":"Orrin")+" in Hushwick.");return;}
                    goto case Kind.Route;
                case Kind.Route: EnterFrontier(s.id);return;
                case Kind.Fish: case Kind.Ore:
                    if(!p.CanHarvestWild(s.id)){g.Notify("Give this spot a little time to recover.");return;}
                    if(s.kind==Kind.Fish && p.silverFish==99){g.Notify("Creel full. Visit Finch in Hushwick.");return;}
                    g.Interface.WildGather(s);return;
                case Kind.Elder: case Kind.Trader: case Kind.Rest: g.Interface.WildTalk(s);return;
                case Kind.Switch: case Kind.Cache:
                    int q=Wild.zone-3;
                    if(p.AdvanceWild(q,s.kind==Kind.Cache?4:s.id)) g.Save();
                    g.Notify(HarborUI.WildHint(p,q));return;
            }
        }

        SpriteRenderer WildPlace(string title,Sprite sprite,Vector2 at,float scale,int order=-16)=>
            HarborArt.Place(wildRoot.transform,title,sprite,at,scale,order);
#if UNITY_EDITOR
        public ExplorationStage AuthorFrontier(int zone)
        {
            Wild=new Frontier(zone);
            wildRoot=gameObject;
            gameObject.name=Frontier.Names[zone];
            var map=gameObject.AddComponent<ExplorationStage>();
            map.id=ExplorationStage.FrontierStart+zone;
            DrawFrontier();
            map.terrain=wildGround;
            map.lamps=wildLights.ToArray();
            foreach(var lamp in map.lamps) lamp.color=new Color(1,.72f,.38f,.35f);
            var sites=Frontier.Sites[zone];
            map.sites=new Transform[sites.Length];
            map.approaches=new Transform[sites.Length];
            map.markers=new SpriteRenderer[sites.Length];
            map.halos=new SpriteRenderer[sites.Length];
            for(int i=0;i<sites.Length;i++)
            {
                var s=sites[i];
                var at=WildAt(s.x,s.y);
                if(s.kind==Kind.Elite || s.kind==Kind.Patrol)
                {
                    int artId=s.kind==Kind.Elite ? new[]{2,3,0,1}[s.id] : s.id;
                    var look=artId>=Frontier.SeaPatrolStart ? HarborArt.SeaActor(artId-Frontier.SeaPatrolStart,false) : HarborArt.Trail(artId);
                    map.sites[i]=WildPlace(s.name,look,at,s.kind==Kind.Elite?2:1.16f,-5).transform;
                    continue;
                }
                var site=new GameObject(s.name).transform;
                site.SetParent(transform,false);
                site.localPosition=at;
                map.sites[i]=site;
                Sprite art=s.kind switch {
                    Kind.NetKeeper=>HarborArt.Resident(s.id), Kind.Cook=>HarborArt.Resident(s.id),
                    Kind.Salvage=>HarborArt.Trail(8),
                    Kind.Camp=>CampArt.Fire, Kind.Secret=>HarborArt.Prop(0), Kind.Gate=>HarborArt.Prop(1),
                    Kind.Fish=>WharfDetails.Creel, Kind.Ore=>HarborRebirthArt.CrystalVeinFull,
                    Kind.Elder=>HarborArt.Resident(s.id==0?15:27), Kind.Trader=>HarborArt.Resident(42),
                    Kind.Rest=>HarborArt.Resident(31), Kind.Cache=>HarborArt.Trail(8),
                    Kind.Switch=>HarborArt.Trail(zone==3?4:5), _=>HarborArt.Trail(10)
                };
                float size=s.kind==Kind.Gate || s.kind==Kind.Secret ? 3.25f :
                    s.kind==Kind.Elder || s.kind==Kind.Rest || s.kind==Kind.Trader ? 1 : 1.55f;
                if(s.kind==Kind.NetKeeper || s.kind==Kind.Cook || s.kind==Kind.Salvage) size=1;
                var icon=map.markers[i]=WildPlace("Art",art,at+Vector2.down*.32f,size,-6);
                icon.transform.SetParent(site,true);
                if(Wild.FishingBank(s,out int side)) icon.flipX=side<0;
                if(zone==0 && s.kind==Kind.Route) icon.flipX=true;
                if(zone==0 && s.kind==Kind.Port)
                {
                    icon.sprite=HarborPaving.FerrySign();
                    icon.transform.localScale=Vector3.one*1.02f;
                }
                if(zone==0 && s.kind==Kind.Secret)
                {
                    icon.sprite=HarborArt.Trail(7);
                    var keystone=WildPlace("Ivy keystone",HarborArt.Trail(7),at+new Vector2(-1.22f,-.32f),2.32f,-7);
                    keystone.flipX=true;
                    Solidify(keystone);
                    WildPlace("Moss",HarborArt.Prop(5),at+new Vector2(-.94f,-.4f),.8f,-5);
                }
                var halo=map.halos[i]=WildPlace("Beacon",BossArt.SoftDisc,at,2.7f,-13);
                halo.color=new Color(.96f,.8f,.36f,.39f);
                halo.transform.SetParent(site,true);
                if(s.kind==Kind.NetKeeper || s.kind==Kind.Cook || s.kind==Kind.Elder ||
                   s.kind==Kind.Trader || s.kind==Kind.Rest)
                {
                    // People stand on solid feet like every resident in the port.
                    var box=site.gameObject.AddComponent<BoxCollider2D>();
                    box.offset=Vector2.up*.18f;
                    box.size=new Vector2(Mathf.Min(size,1.8f),.68f);
                }
                else Solidify(icon);
                if(i==0 || s.kind==Kind.Route || s.kind==Kind.Secret || s.kind==Kind.Gate || s.kind==Kind.Port)
                {
                    var step=s.y>0?Vector2.down:Vector2.up;
                    if(!Frontier.Open(Wild.terrain[s.x+Wild.halfX,s.y+Wild.halfY+(int)step.y])) step=-step;
                    if(zone==0 && s.kind==Kind.Route) step=Vector2.left;
                    var arrival=WildPlace("Arrival",HarborArt.Trail(10),at+step*2,.75f,0).transform;
                    arrival.SetParent(site,true);
                    map.approaches[i]=arrival;
                }
            }
            map.arrival=map.approaches[0];
            map.exit=map.sites[0];
            return map;
        }

        static Vector2 WildAt(int x,int y)=>new Vector2(x,y)*2;
        void WildBuilding(string label,int id,Vector2 at,float scale)
        {
            Solidify(WildPlace(label,HarborArt.Building(id),at,scale,-17));
        }
        void WildBlock(Vector2 at,float width,float height)
        {
            var wall=wildRoot.AddComponent<BoxCollider2D>();
            wall.offset=at;
            wall.size=new Vector2(width,height);
        }
        void WildLamp(Vector2 at)
        {
            Solidify(WildPlace("Lantern",HarborArt.Prop(6),at,1.84f,-10));
            wildLights.Add(WildPlace("Lantern glow",BossArt.SoftDisc,at+Vector2.up*1.34f,4.7f,37));
        }
        bool WildWater(Vector2 at)=>
            Wild.terrain[Mathf.Clamp(Mathf.RoundToInt(at.x*.5f)+Wild.halfX,0,Wild.Width-1),
                Mathf.Clamp(Mathf.RoundToInt(at.y*.5f)+Wild.halfY,0,Wild.Height-1)]==Ground.Water;
        void DrawFrontier()
        {
            WildMap=FrontierArt.Surface(Wild);
            wildGround=WildPlace("Trail",WildMap,Vector2.zero,1,-50);
            var rng=new System.Random(578+Wild.zone);
            for(int y=0;y<Wild.Height;y++)
            {
                int run=0;
                for(int x=0;x<=Wild.Width;x++)
                {
                    var cell=x==Wild.Width?Ground.Grass:Wild.terrain[x,y];
                    var at=WildAt(x-Wild.halfX,y-Wild.halfY);
                    if(!Frontier.Open(cell) && !(Wild.zone==2 && cell==Ground.House)) run++;
                    else if(run>0)
                    {
                        WildBlock(at-Vector2.right*(run+1),run*2,2);
                        run=0;
                    }
                    if(x==Wild.Width) continue;
                    if(cell==Ground.Tree)
                        WildPlace("Canopy",HarborArt.Prop(Wild.zone==1?4:3),at+Vector2.down*.9f,2.65f+rng.Next(8)*.14f,-16-(y%12));
                    if(cell==Ground.Rock && (Wild.zone==0 || rng.Next(3)==0))
                        WildPlace("Crag",Wild.zone==4 || Wild.zone==0 ? HarborArt.Trail(7):HarborArt.Supply(2),at+Vector2.down*.75f,1.66f);
                    if(cell==Ground.Grass && Wild.zone<3 && rng.Next(10)==0)
                        WildPlace("Wildflowers",rng.Next(2)==0?HarborArt.Market(6):HarborArt.Prop(5),at,.65f,-26);
                    if(cell==Ground.Bridge && x-Wild.halfX==(Wild.zone==1?6:-6))
                        WildLamp(at+Vector2.up*.82f);
                }
            }
            if(Wild.zone>=3)
            {
                foreach(int side in new[]{-1,1})
                {
                    WildLamp(WildAt(side*2,6));
                    WildLamp(WildAt(side*2,-6));
                    for(int n=-1;n<=1;n++)
                    {
                        var at=WildAt(side*3,n*4);
                        Solidify(WildPlace("Ruins",HarborArt.Trail(Wild.zone==3?6:7),at,2.35f));
                    }
                }
            }
            if(Wild.zone==1)
            {
                // Dress the crossroads while keeping both axes of each trail open.
                for(int x=-18;x<=18;x+=18)
                for(int y=-12;y<=12;y+=12)
                {
                    int side=x>0?-1:1;
                    var verge=WildAt(x+side,y+1);
                    Solidify(WildPlace("Trail sign",HarborArt.Market(9),verge,1.62f));
                    WildPlace("Verge",HarborArt.Prop(5),verge+Vector2.right*.85f,.89f);
                    WildPlace("Verge",HarborArt.Prop(5),verge+Vector2.left*.86f,.64f);
                }
            }
            if(Wild.zone==0)
            {
                DressReedwater();
                WildLamp(new Vector2(47.4f,.85f));
                WildLamp(new Vector2(47.4f,-.85f));
                Solidify(WildPlace("Ridge pine",HarborArt.Prop(4),new Vector2(43.8f,2.68f),3.65f));
                WildPlace("Reedwater ferry",HarborArt.Market(11),new Vector2(3.24f,-31.7f),3.9f,-19);
                WildPlace("Skiff",HarborArt.Prop(2),new Vector2(-2.44f,-30.8f),2.66f,-20);
                for(int y=-31;y<=-23;y+=4)
                {
                    WildLamp(new Vector2(-.91f,y));
                    WildLamp(new Vector2(.91f,y));
                }
                Solidify(WildPlace("Catch",HarborArt.Market(5),new Vector2(-1.95f,-21.3f),1.3f));
                Solidify(WildPlace("Logs",HarborArt.Supply(0),new Vector2(9.84f,-21.92f),1.03f));
                Solidify(WildPlace("Camp seat",HarborArt.Market(7),new Vector2(8,-20.2f),1.13f));
                foreach(var pt in new[]{new Vector2(1.75f,1.68f),new Vector2(2.15f,-21.72f),
                    new Vector2(-29,20.8f),new Vector2(30.5f,-1.65f)})
                {
                    Solidify(WildPlace("Shore guide",HarborArt.Market(9),pt,1.72f));
                    WildPlace("Verge",HarborArt.Supply(1),pt+Vector2.right*.6f,.61f,-15);
                }
                // These clumps sit on the water side of the bank and never block a cast.
                for(int y=2;y<Wild.Height-2;y++)
                for(int x=2;x<Wild.Width-2;x++)
                {
                    if(Wild.terrain[x,y]!=Ground.Water || rng.Next(3)!=0) continue;
                    int side=Wild.terrain[x+1,y]==Ground.Grass?1:Wild.terrain[x-1,y]==Ground.Grass?-1:0;
                    if(side==0) continue;
                    var edge=WildAt(x-Wild.halfX,y-Wild.halfY)+new Vector2(.88f*side,-.35f);
                    WildPlace("Bank flowers",HarborArt.Supply(1),edge,.65f+rng.Next(5)*.073f,-24);
                }
            }
            if(Wild.zone==2)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    WildBuilding("Cottage",side<0?-2:-3,WildAt(side*6,5)+Vector2.down,5.6f);
                    Solidify(WildPlace("Stall",HarborArt.Market(side<0?0:1),WildAt(side*5,-1),2.75f));
                    WildLamp(WildAt(side*5,4));
                    WildLamp(WildAt(side*4,-1));
                    for(int n=-2;n<=2;n++)
                        WildPlace("Garden",HarborArt.Prop(5),WildAt(side*8,n),1.24f);
                    for(int n=0;n<3;n++)
                    {
                        var fence=WildAt(side*(3+n),3);
                        Solidify(WildPlace("Hedge",HarborArt.Market(8),fence,1.04f));
                    }
                    Solidify(WildPlace("Flower cart",HarborArt.Market(6),WildAt(side*7,3),1.5f));
                    for(int n=-1;n<=1;n++)
                    {
                        var lamp=WildAt(side*2,n*4);
                        Solidify(WildPlace("Lamplight",HarborArt.Market(10),lamp,2.24f));
                        wildLights.Add(WildPlace("Silk glow",BossArt.SoftDisc,lamp+Vector2.up*1.6f,4,37));
                    }
                }
                Solidify(WildPlace("Well",HarborArt.Prop(8),WildAt(0,1),3));
            }
        }
#endif
    }
}
