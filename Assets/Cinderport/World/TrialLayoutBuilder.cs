#if UNITY_EDITOR
using UnityEngine;
namespace Cinderport
{
    public sealed partial class HarborWorld
    {
        Transform Anchor(string label,Vector2 at)
        {
            var node=new GameObject(label).transform;
            node.SetParent(depthRoot.transform,false);
            node.position=at;
            return node;
        }

        public TrialStage CreateTrialLayout(int floor,bool arena)
        {
            Floor=floor;
            Maze=null;
            depthRoot=new GameObject((arena ? HarborDepths.Bosses[SoloId] : (floor%4+1)+" - "+HarborDepths.Floors[floor]));
            var layout=depthRoot.AddComponent<TrialStage>();
            layout.floor=floor;
            layout.arena=arena;
            var centre=RoomCentre(DepthRoom);
            depthRoot.transform.position=centre;
            if(arena)
            {
                var s=floor/4==2 ? HarborArt.Room(3) : HarborArt.Full(SecretArt[floor/4==0?1:2]);
                var room=HarborArt.Place(depthRoot.transform,"Sanctum",s,Vector2.zero,1,-50);
                room.transform.localScale=new Vector3(20.6f/s.bounds.size.x,11.56f,1);
                Wall(centre+Vector2.left*8.3f,2,12); Wall(centre+Vector2.right*8.3f,2,12);
                Wall(centre+Vector2.up*4.7f,21,2); Wall(centre+Vector2.down*5.55f,21,2);
                layout.sites=new[]{Anchor("South exit",DepthPoint(0))};
                Solidify(HarborArt.Place(layout.sites[0],"Retreat",HarborPaving.FerrySign(),Vector2.zero,.85f,-5));
                layout.guardian=HarborArt.Place(depthRoot.transform,"Guardian",WayfarerEnemy.TrialArt(SoloId),Vector2.up,2.9f,-5);
            }
            else
            {
                Maze=new HarborDepths(floor);
                DrawDepth();
                layout.sites=new Transform[6];
                layout.patrols=Anchor("Patrols",centre);
                FillPassages(layout);
                for(int i=0;i<6;i++)
                {
                    var art=i==2 && SoloId!=1 ? HarborArt.Citizen(SoloId) : i==0 ? HarborPaving.FerrySign() : i==4 ? HarborArt.Trail(8) :
                        i==1 ? HarborArt.Market(9) : i==2 ? HarborArt.Prop(6) : i==3 ? HarborArt.Trail(1) : TrialStage.StairArt(SoloId,0);
                    layout.sites[i]=Anchor(SiteLabels[i],DepthPoint(i));
                    markers[i]=HarborArt.Place(depthRoot.transform,SiteLabels[i],art,DepthPoint(i)-centre+Vector2.down*.38f,1.25f,-6);
                    if (i==2 && SoloId!=1)
                    {
                        // Leave the middle of the path open for the rescuer.
                        markers[i].transform.position += Vector3.right*.88f;
                        var feet=markers[i].gameObject.AddComponent<CircleCollider2D>();
                        feet.radius=.23f;
                        feet.offset=Vector2.up*.18f;
                    }
                    // Signs, lanterns and the coffer block where they are drawn. The
                    // stairs stay walkable and the sentry spirit wakes up on this spot.
                    else if(i!=3 && i!=5) Solidify(markers[i]);
                    var halo=HarborArt.Place(depthRoot.transform,"Lantern",BossArt.SoftDisc,DepthPoint(i)-centre,2.3f,-12);
                    markers[i].transform.SetParent(layout.sites[i],true);
                    halo.transform.SetParent(layout.sites[i],true);
                    halo.color=Lamps[floor/4]*.65f;
                }
            }
            var start=DepthPoint(0);
            if(!arena) start+=Maze.path[Maze.sites[0]+1]?Vector2.right*1.8f:Vector2.up*1.8f;
            layout.arrival=Anchor("Arrival",arena?centre+Vector2.down*2.4f:start);
            HarborArt.Place(layout.arrival,"Editor spawn",HarborParty.LoadFrames(SoloId)[0],Vector2.down*.44f,1,1);
            return layout;
        }

        void Wall(Vector2 at,float w,float h)
        {
            var b=depthRoot.AddComponent<BoxCollider2D>();b.offset=at-RoomCentre(DepthRoom);b.size=new Vector2(w,h);
        }
        void FillPassages(TrialStage layout)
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
                foreach(Transform actor in layout.patrols)
                    if(Vector2.Distance(at,actor.transform.position)<8) near=true;
                if(near) continue;
                HarborArt.Place(layout.patrols,"Spirit "+(made+1),HarborArt.Trail(Floor%4),at-(Vector2)layout.patrols.position,1.16f,-5);
                made++;
            }
        }

        // Decorations stay inside the baked floor texture. Only nearby motes animate.
        static Color TrialTile(int id,int x,int y,int u,int v,int margin,Color color)
        {
            int a=x*40+u,b=y*40+v;
            int seed=(a*127+b*337+(a^b)*37)&255;
            if(id==0)
            {
                if(margin<4)
                {
                    bool ripple=((a/4+b*7)%13)<2;
                    return ripple ? new Color(.20f,.51f,.57f) : new Color(.05f,.22f,.31f);
                }
                int plank=(a+(b/8%2)*13)%40;
                int grain=(a/5+b*11)%17;
                if(v%8==0 || plank==0) return new Color(.18f,.11f,.14f);
                if((plank==2 || plank==38) && v%8==4) return new Color(.91f,.69f,.36f);
                color=Color.Lerp(color,new Color(.64f,.37f,.20f),.35f);
                return color*(v%8==1?1.2f:grain<3?.84f:1);
            }
            if(id==1)
            {
                int dx=u-20,dy=v-20,r=dx*dx+dy*dy;
                bool orbit=(x+y)%3==0 && (Mathf.Abs(r-196)<13 || Mathf.Abs(r-100)<9);
                bool mark=(x+y)%3==0 && (dx==0 || dy==0) && r<260 && r>145;
                if(mark || margin==4) return new Color(.83f,.62f,.31f);
                if(orbit) return new Color(.46f,.50f,.79f);
                if((a+b)%20==0 || (a-b)%20==0) color*=.77f;
                return color;
            }
            int wave=(a/3+b/5)%7;
            if(margin<2+wave/2) return seed<36 ? new Color(.54f,.76f,.29f) : new Color(.13f,.36f,.16f);
            if(margin<7 && seed<12) return new Color(.97f,.66f,.65f);
            if(margin==7+wave/3 && seed<194) return new Color(.34f,.23f,.17f);
            return Color.Lerp(color,new Color(.62f,.51f,.30f),.30f+wave*.018f);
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
                        HarborArt.Place(depthRoot.transform,"Sconce",HarborArt.Prop(6),at-RoomCentre(DepthRoom)+Vector2.down,1.35f,-11);
                        HarborArt.Place(depthRoot.transform,"Glow",BossArt.SoftDisc,at-RoomCentre(DepthRoom),3,-10).color=Lamps[Floor/4]*.65f;
                    }
                    if(!open && !face && (random.Next(3)==0 || (y==0 && x%2==1)))
                    {
                        int variant=random.Next(3);
                        Sprite prop=Floor<4 ? variant==0?HarborArt.Market(5):HarborArt.Prop(variant==1?7:2) :
                            Floor<8 ? variant==0?HarborArt.Trail(7):variant==1?HarborRebirthArt.CrystalVeinFull:HarborArt.Supply(2) :
                            variant==0?HarborArt.Prop(3):variant==1?HarborRebirthArt.BloomBowerFull:HarborArt.Prop(5);
                        HarborArt.Place(depthRoot.transform,"Relic",prop,at-RoomCentre(DepthRoom)+Vector2.down*.88f,1.8f,-15);
                    }
                    if(open && random.Next(7)==0)
                    {
                        var crest=HarborArt.Place(depthRoot.transform,"Inlay",BossArt.Ring,at-RoomCentre(DepthRoom),1.64f,-46);
                        crest.color=Lamps[Floor/4]*.36f;
                        var mark=HarborArt.Place(depthRoot.transform,"Inlay",BossArt.Square,at-RoomCentre(DepthRoom),.56f,-45);
                        mark.color=crest.color;
                        mark.transform.localRotation=Quaternion.Euler(0,0,45);
                    }
                    for(int v=0;v<size;v++) for(int u=0;u<size;u++)
                    {
                        int yy=v%10, xx=(u+((v/10)%2)*10)%20;
                        float shade=open ? 1.24f : face && v<22 ? .68f : .43f;
                        bool edge=!open && ((u<2 && x>0 && Maze.path[k-1]) || (u>=38 && x+1<Maze.width && Maze.path[k+1]) ||
                            (v>=38 && y+1<Maze.height && Maze.path[k+Maze.width]) || (face && v>=20 && v<23));
                        if(!open)
                        {
                            if(yy==0 || xx==0) shade*=.6f;
                            if(yy==1 || xx==1) shade+=.10f;
                        }
                        var color=stone*(shade+random.Next(-5,6)*.012f);
                        if(open)
                        {
                            int margin=40;
                            if(!Maze.path[k-1]) margin=Mathf.Min(margin,u);
                            if(!Maze.path[k+1]) margin=Mathf.Min(margin,39-u);
                            if(!Maze.path[k-Maze.width]) margin=Mathf.Min(margin,v);
                            if(!Maze.path[k+Maze.width]) margin=Mathf.Min(margin,39-v);
                            if(margin<9) color*=.48f+margin*.055f;
                            color=TrialTile(SoloId,x,y,u,v,margin,color);
                            if(Floor>=4 && Floor<8 && random.Next(160)==0) color=Lamps[1];
                            if(Floor>=8 && margin<random.Next(6)) color=Color.Lerp(color,Lamps[2],.37f);
                        }
                        else if(!face)
                        {
                            if(Floor<4)
                            {
                                color=Color.Lerp(color,new Color(.04f,.23f,.33f),.78f);
                                if((v+u/7+y)%11==0 && (u+v)%18<9) color*=1.44f;
                            }
                            if(Floor>=4 && Floor<8 && (u*31+v*53+x*y)%193==0) color=new Color(.68f,.75f,1);
                            if(Floor>=8)
                            {
                                int bx=(40*x+u)/4,by=(40*y+v)/3;
                                int leaf=((bx*37+by*131)^(bx*by*17))%9;
                                color=Color.Lerp(color,new Color(.13f,.38f,.15f),leaf*.086f);
                                if(leaf==8 && bx%3==0 && Mathf.Abs(u%4-1)+Mathf.Abs(v%3-1)<=1)
                                    color=u%4==1 && v%3==1 ? new Color(1,.86f,.38f) : new Color(.88f,.43f,.59f);
                            }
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
            HarborArt.Place(depthRoot.transform,"Masonry",depthSurface,Vector2.zero,1,-50);
        }
    }
}
#endif
