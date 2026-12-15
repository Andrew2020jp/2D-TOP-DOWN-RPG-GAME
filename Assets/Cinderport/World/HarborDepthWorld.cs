using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborWorld
    {
        const int DepthRoom=12, DepthDoor=800, DepthSite=803;
        internal bool InDepth => Inside && RoomIndex==DepthRoom;
        internal int Floor {get;private set;}
        internal HarborDepths Maze {get;private set;}
        internal static readonly int[] DepthRooms={0,2,3};
        static readonly string[] SiteLabels={"Return to town","Read the inscription","Play the echo","Challenge the sentry","Open the coffer","Take the stairs"};
        static readonly Color[] Lamps={new Color(1,.62f,.24f),new Color(.59f,.56f,1),new Color(.55f,1,.61f)};
        static Vector2 Portal(int id)=>RoomCentre(DepthRooms[id])+new Vector2(-4.6f,-3.35f);
        GameObject depthRoot;
        Sprite depthSurface;
        readonly SpriteRenderer[] markers=new SpriteRenderer[6];
        internal Vector2 DepthPoint(int site)
        {
            if(Maze==null) return RoomCentre(DepthRoom)+(site==0?Vector2.down*4.35f:Vector2.up);
            int index=Maze.sites[site];
            return Cell(index);
        }
        const float Pitch=2.75f;
        Vector2 Cell(int index)=>RoomCentre(DepthRoom)+new Vector2(index%Maze.width-Maze.width/2,index/Maze.width-Maze.height/2)*Pitch;
        internal Vector2 ChartPosition=>((Vector2)player.position-RoomCentre(DepthRoom))/Pitch;

        void BuildDepthDoors()
        {
            for(int i=0;i<3;i++)
            {
                HarborArt.Place(transform,HarborDepths.Names[i],HarborArt.Trail(10),Portal(i),1.35f,-6).color=Lamps[i];
                Glow(Portal(i)+Vector2.up*.5f,2,Lamps[i]*.65f);
            }
        }

        internal void EnterDepth(int floor,bool arena=false)
        {
            var game=HarborGame.Instance;
            var p=game.Progress;
            if(area!=0 || !p.DepthOpen(floor) || (arena && (floor%4!=3 || p.Seals(floor)!=7 || p.WonDepth(floor/4)))) return;
            LeaveEncounter();
            RoomIndex=DepthRoom; Floor=floor;
            depthRoot=new GameObject(HarborDepths.Names[floor/4]);
            depthRoot.transform.SetParent(transform,false);
            var centre=RoomCentre(DepthRoom);
            if(arena)
            {
                var s=floor/4==2 ? HarborArt.Room(3) : HarborArt.Full(SecretArt[floor/4==0?1:2]);
                var room=HarborArt.Place(depthRoot.transform,"Sanctum",s,centre,1,-50);
                room.transform.localScale=new Vector3(20.6f/s.bounds.size.x,11.56f,1);
                Wall(centre+Vector2.left*8.3f,2,12); Wall(centre+Vector2.right*8.3f,2,12);
                Wall(centre+Vector2.up*4.7f,21,2); Wall(centre+Vector2.down*5.55f,21,2);
                HarborArt.Place(depthRoot.transform,"Retreat",HarborPaving.FerrySign(),DepthPoint(0),.85f,-5);
                var enemy=new GameObject(HarborDepths.Bosses[floor/4]);
                enemy.transform.SetParent(depthRoot.transform,false);
                sentinel=enemy.AddComponent<WayfarerEnemy>();
                sentinel.BeginTrial(floor/4,centre,player,TrialWon);
            }
            else
            {
                Maze=new HarborDepths(floor);
                DrawDepth();
                FillPassages();
                for(int i=0;i<6;i++)
                {
                    var art=i==2 && SoloId!=1 ? HarborArt.Citizen(SoloId) : i==0 ? HarborPaving.FerrySign() : i==4 ? HarborArt.Trail(8) :
                        i==1 ? HarborArt.Market(9) : i==2 ? HarborArt.Prop(6) : i==3 ? HarborArt.Trail(1) : HarborArt.Trail(10);
                    markers[i]=HarborArt.Place(depthRoot.transform,SiteLabels[i],art,DepthPoint(i)+Vector2.down*.38f,1.25f,-6);
                    if (i==2 && SoloId!=1)
                    {
                        // Leave the middle of the path open for the rescuer.
                        markers[i].transform.position += Vector3.right*.88f;
                        var feet=markers[i].gameObject.AddComponent<CircleCollider2D>();
                        feet.radius=.23f;
                        feet.offset=Vector2.up*.18f;
                    }
                    var halo=HarborArt.Place(depthRoot.transform,"Lantern",BossArt.SoftDisc,DepthPoint(i),2.3f,-12);
                    halo.color=Lamps[floor/4]*.65f;
                }
            }
            var start=DepthPoint(0);
            if(!arena) start+=Maze.path[Maze.sites[0]+1]?Vector2.right*1.8f:Vector2.up*1.8f;
            game.Position(arena?centre+Vector2.down*2.4f:start);
            BeginSolo();
            Nearby=-1;SetCamera(player.position);game.SuppressInput();game.Save();
            game.Interface.Play();
            if(!arena) game.Interface.Notify(HarborDepths.Floors[floor]+"    /    "+HarborSettings.MapHint+"   Chart");
        }
        void Wall(Vector2 at,float w,float h)
        {
            var b=depthRoot.AddComponent<BoxCollider2D>();b.offset=at;b.size=new Vector2(w,h);
        }
        void ClearDepth()
        {
            EndSolo();
            if(depthRoot){ depthRoot.SetActive(false);Destroy(depthRoot); }
            if(depthSurface){ Destroy(depthSurface.texture);Destroy(depthSurface); }
            Maze=null;
        }
        void FillPassages()
        {
            var rng=new System.Random(4217+Floor);
            int made=0;
            for(int i=0;i<500 && made<4+Floor%4*2;i++)
            {
                int cell=rng.Next(Maze.path.Length);
                if(!Maze.path[cell]) continue;
                Vector2 at=Cell(cell);
                bool near=false;
                foreach(int site in Maze.sites) if(Vector2.Distance(at,Cell(site))<7) near=true;
                foreach(var actor in depthRoot.GetComponentsInChildren<WayfarerEnemy>())
                    if(Vector2.Distance(at,actor.transform.position)<8) near=true;
                if(near) continue;
                var guard=new GameObject("Wandering spirit");
                guard.transform.SetParent(depthRoot.transform,false);
                guard.AddComponent<WayfarerEnemy>().BeginKeeper(Floor,at,player,()=>{},true);
                made++;
            }
        }

        void DrawDepth()
        {
            const int size=40;
            int width=Maze.width*size,height=Maze.height*size;
            var pixels=new Color32[width*height];
            var stone=new[]{new Color(.32f,.25f,.25f),new Color(.22f,.22f,.39f),new Color(.17f,.32f,.28f)}[Floor/4];
            var random=new System.Random(781+Floor);
            for(int y=0;y<Maze.height;y++)
            {
                int run=0;
                for(int x=0;x<Maze.width;x++)
                {
                    int k=y*Maze.width+x;
                    bool open=Maze.path[k];
                    var at=Cell(k);
                    if(!open) run++;
                    if(run>0 && (open || x==Maze.width-1))
                    {
                        Wall(at-Vector2.right*((run-1)*.5f+(open?1:0))*Pitch,run*Pitch,Pitch);
                        run=0;
                    }
                    bool face=!open && y>0 && Maze.path[k-Maze.width];
                    if(face && (random.Next(3)==0 || x==1))
                    {
                        HarborArt.Place(depthRoot.transform,"Sconce",HarborArt.Prop(6),at+Vector2.down,1.35f,-11);
                        HarborArt.Place(depthRoot.transform,"Glow",BossArt.SoftDisc,at,3,-10).color=Lamps[Floor/4]*.65f;
                    }
                    if(!open && !face && (random.Next(3)==0 || (y==0 && x%2==1)))
                    {
                        int variant=random.Next(3);
                        Sprite prop=Floor<4 ? variant==0?HarborArt.Market(5):HarborArt.Prop(variant==1?7:2) :
                            Floor<8 ? variant==0?HarborArt.Trail(7):variant==1?HarborRebirthArt.CrystalVeinFull:HarborArt.Supply(2) :
                            variant==0?HarborArt.Prop(3):variant==1?HarborRebirthArt.BloomBowerFull:HarborArt.Prop(5);
                        HarborArt.Place(depthRoot.transform,"Relic",prop,at+Vector2.down*.88f,1.8f,-15);
                    }
                    if(open && random.Next(7)==0)
                    {
                        var crest=HarborArt.Place(depthRoot.transform,"Inlay",BossArt.Ring,at,1.64f,-46);
                        crest.color=Lamps[Floor/4]*.36f;
                        var mark=HarborArt.Place(depthRoot.transform,"Inlay",BossArt.Square,at,.56f,-45);
                        mark.color=crest.color;
                        mark.transform.localRotation=Quaternion.Euler(0,0,45);
                    }
                    for(int v=0;v<size;v++) for(int u=0;u<size;u++)
                    {
                        int yy=v%10, xx=(u+((v/10)%2)*10)%20;
                        float shade=open ? 1.24f : face && v<22 ? .68f : .43f;
                        bool edge=!open && ((u<2 && x>0 && Maze.path[k-1]) || (u>=38 && x+1<Maze.width && Maze.path[k+1]) ||
                            (v>=38 && y+1<Maze.height && Maze.path[k+Maze.width]) || (face && v>=20 && v<23));
                        if(yy==0 || xx==0) shade*=open?.84f:.6f;
                        if(yy==1 || xx==1) shade+=.10f;
                        var color=stone*(shade+random.Next(-5,6)*.012f);
                        if(open)
                        {
                            int margin=40;
                            if(!Maze.path[k-1]) margin=Mathf.Min(margin,u);
                            if(!Maze.path[k+1]) margin=Mathf.Min(margin,39-u);
                            if(!Maze.path[k-Maze.width]) margin=Mathf.Min(margin,v);
                            if(!Maze.path[k+Maze.width]) margin=Mathf.Min(margin,39-v);
                            if(margin<9) color*=.48f+margin*.055f;
                            if(margin==5 || margin==7) color=Color.Lerp(color,Lamps[Floor/4],.32f);
                            if(Floor<4 && v%5==0) color*=.73f;
                            if(Floor>=4 && Floor<8 && random.Next(160)==0) color=Lamps[1];
                            if(Floor>=8 && margin<random.Next(6)) color=Color.Lerp(color,Lamps[2],.37f);
                        }
                        else if(!face)
                        {
                            if(Floor<4) color=Color.Lerp(color,new Color(.04f,.19f,.27f),.65f);
                            if(Floor>=8) color=Color.Lerp(color,new Color(.12f,.31f,.12f),random.Next(1,6)*.095f);
                            if(random.Next(130)==0) color=Lamps[Floor/4]*.64f;
                        }
                        if(edge) color=Color.Lerp(stone,Lamps[Floor/4],.49f);
                        if(face && v<=2) color*=.45f;
                        color.a=1;
                        pixels[(y*size+v)*width+x*size+u]=color;
                    }
                }
            }
            var tex=new Texture2D(width,height,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
            tex.SetPixels32(pixels);tex.Apply(false,true);
            depthSurface=Sprite.Create(tex,new Rect(0,0,width,height),Vector2.one*.5f,size/Pitch,0,SpriteMeshType.FullRect);
            HarborArt.Place(depthRoot.transform,"Masonry",depthSurface,RoomCentre(DepthRoom),1,-50);
        }
        internal bool DepthChecked(int site)
        {
            var p=HarborGame.Instance.Progress;
            return site==4 ? (p.depthCaches&1<<Floor)!=0 : site>=1 && site<=3 && (p.Seals(Floor)&1<<(site-1))!=0;
        }
        internal string DepthTitle => Rescuing ? (SoloId==0 ? "Protect the crew    /    Wave "+rescueWave+" of 2" :
            "Mending Chime by the patient    /    "+(rescueWave-1)+" of 2") : Maze==null ? HarborDepths.Bosses[Floor/4]+(sentinel ? "    /    Phase "+sentinel.TrialPhase+"    /    "+sentinel.TrialHealth+" HP" : "") :
            HarborDepths.Floors[Floor]+"    /    "+( (DepthChecked(1)?1:0)+(DepthChecked(2)?1:0)+(DepthChecked(3)?1:0))+" of 3 seals    /    "+HarborSettings.MapHint+"  Map";
        void CheckDepth(ref float best,ref int nearest)
        {
            if(!Inside) return;
            if(!InDepth)
            {
                for(int id=0;id<3;id++)
                    if(DepthRooms[id]==RoomIndex && Vector2.Distance(player.position,Portal(id))<best) nearest=DepthDoor+id;
                return;
            }
            nearest=-1;best=1.42f;
            for(int i=0;i<(Maze==null ? 1:6);i++)
            {
                if(Maze!=null) markers[i].color=DepthChecked(i)?Color.gray:Color.white;
                if(DepthChecked(i) || (Rescuing && i!=0) || (FightingGuardian && i!=0)) continue;
                float d=Vector2.Distance(player.position,DepthPoint(i));
                if(d<best){best=d;nearest=DepthSite+i;}
            }
        }
        internal static bool IsDepth(int id)=>id>=DepthDoor && id<DepthSite+6;
        internal string DepthLabel(int id)=>id<DepthSite ? HarborDepths.Names[id-DepthDoor] :
            id==DepthSite+2 ? SoloTask : id==DepthSite+5 && Floor%4==3 ? "Enter the sanctum" : SiteLabels[id-DepthSite];
        internal void DepthAction(int id)
        {
            if(Nearby!=id) return;
            var g=HarborGame.Instance;
            if(id<DepthSite){g.Interface.DepthSelect(id-DepthDoor);return;}
            int site=id-DepthSite;
            if(!InDepth || DepthChecked(site)) return;
            if(site==0){Outside();g.Interface.Play();return;}
            if(FightingGuardian || Rescuing || Maze==null) return;
            if(site==2 && SoloId!=1) AdvanceRescue();
            else if(site==1 || site==2) g.Interface.DepthTest(Floor,site);
            if(site==3)
            {
                var obj=new GameObject("Seal keeper");obj.transform.SetParent(depthRoot.transform,false);
                sentinel=obj.AddComponent<WayfarerEnemy>();
                sentinel.BeginKeeper(Floor,DepthPoint(3),player,()=>DepthSolved(3));
                g.Interface.Notify("Break the seal keeper's guard.");
            }
            if(site==4 && g.Progress.ClaimDepthCache(Floor))
            {
                g.Progress.AddDust(4);g.Bag.AddMaterial(HarborArmory.Shard,2);g.Save();
                g.Interface.Notify("Coffer   /   +4 skill dust   +2 cinder shards");
            }
            if(site==5)
            {
                if(g.Progress.Seals(Floor)!=7){g.Interface.Notify("Find all three seals. Open the chart with "+HarborSettings.MapHint+".");return;}
                if(Floor%4!=3) EnterDepth(Floor+1);
                else if(g.Progress.WonDepth(Floor/4)) { Outside();g.Interface.Play(); }
                else EnterDepth(Floor,true);
            }
        }
        internal void DepthSolved(int site)
        {
            var g=HarborGame.Instance;
            if(!InDepth || !g.Progress.ClaimSeal(Floor,site-1)) return;
            g.Progress.SoloXp(SoloId,20);g.Save();
            g.Interface.Notify(g.Progress.Seals(Floor)==7?"Stairs open!    /    +20 XP":"Seal lit    /    +20 XP");
        }
        void TrialWon(int id)
        {
            var g=HarborGame.Instance;
            if(!g.Progress.FinishDepth(id)) return;
            g.Progress.SoloXp(id,150);g.Progress.AddDust(12);
            g.CollectForgeLoot(HarborArmory.Spark,true);g.Save();
            g.Interface.ShowAftermath(HarborAftermath.TrialOffset+id,()=>{
                Outside();g.Interface.Play();g.Interface.Notify(HarborDepths.Gear[id]+" equipped    /    +20 bond    +12 skill dust");
            });
        }
    }
}
