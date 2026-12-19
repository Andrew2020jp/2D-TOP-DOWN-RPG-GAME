using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborWorld
    {
        internal static readonly string[] CoastNames={"Amber Shoals","The Sunken Hold","Starlit Breakwater"};
        internal static readonly string[] CoastBosses={"Saltback","The Letter Gull","Astral Ray"};
        static readonly string[] CoastFoes={"Shell runner","Mist gull","Reef wisp"};
        static readonly string[] CoastTasks={"Recover the compass needles","Free the mail sacks","Relight the watch fires"};
        const int CoastRoom=17, CoastAction=1040;
        internal bool AtSea => RoomIndex==CoastRoom && Inside;
        internal Sprite CoastMap => interior.terrain.sprite;
        internal bool AtAtoll => AtSea && interior && interior.id==ExplorationStage.Atoll;
        internal int Coast => AtAtoll ? 3 : interior.id-ExplorationStage.CoastStart;
        internal string CoastName => AtAtoll ? AtollName : CoastNames[Coast];
        internal string CoastGoal => AtAtoll ? (RoomBoss ? WatchBoss : HarborGame.Instance.Progress.AtollGoal) : RoomBoss ? CoastBosses[Coast] :
            HarborGame.Instance.Progress.CoastWon(Coast) ? "South jetty    /    Board your boat" :
            Cleared==3 ? "North    /    Call "+CoastBosses[Coast] : CoastTasks[Coast]+"    "+Cleared+" / 3";
        int Cleared => HarborGame.Instance.Progress.CoastCount(Coast);
        readonly WayfarerEnemy[] shoreWatch=new WayfarerEnemy[6];
        internal static bool IsCoastAction(int id) => (uint)(id-CoastAction)<9;
        internal void EnterCoast(int zone,bool retry=false)
        {
            OpenStage(ExplorationStage.CoastStart+zone,map=>{
                var game=HarborGame.Instance;
                RoomIndex=CoastRoom;
                map.transform.position=RoomCentre(CoastRoom);
                map.gameObject.SetActive(true);
                map.arrival.gameObject.SetActive(false);
                HarborCurrent.Over(map.terrain,HarborCurrent.Surface.River);
                for(int i=0;i<6;i++)
                {
                    var post=map.approaches[i];
                    post.gameObject.SetActive(false);
                    shoreWatch[i]=null;
                    if(game.Progress.CoastSite(zone,i/2)) continue;
                    var foe=new GameObject(CoastFoes[zone]).AddComponent<WayfarerEnemy>();
                    foe.transform.SetParent(map.transform,false);
                    shoreWatch[i]=foe;
                    foe.BeginShorePatrol(zone,post.position,player);
                }
                RefreshCoast();
                // Retry south of the signal so the player gets room to react.
                bool challenge=retry && Cleared==3 && !game.Progress.CoastWon(zone);
                if (challenge) game.Position(CoastTarget(3)+Vector2.down*2);
                else game.StepInside(map.arrival.position,Vector2.up);
                SetCamera(player.position);
                Nearby=-1;
                if(challenge)
                {
                    CallCoastBoss(zone);
                    return;
                }
                game.Save();
                game.Interface.Play();
                game.Notify(CoastNames[zone]+"    /    "+HarborSettings.MapHint+"   Chart");
            });
        }

        void RefreshCoast()
        {
            var p=HarborGame.Instance.Progress;
            for(int i=0;i<4;i++)
            {
                bool done=i==3?p.CoastWon(Coast):p.CoastSite(Coast,i);
                interior.markers[i].color=done?new Color(.62f,.82f,.85f):Color.white;
                interior.halos[i].enabled=!done && (i<3 || Cleared==3);
            }
        }

        internal Vector2 CoastTarget(int point) => point==4 ? interior.exit.position : interior.sites[point].position;
        void CheckCoast(ref float best,ref int nearest)
        {
            best=1.8f;
            nearest=-1;
            if(AtAtoll) { CheckAtoll(ref best, ref nearest); return; }
            for(int i=0;i<=4;i++)
            {
                if(i!=4 && (RoomBoss || (i==3?HarborGame.Instance.Progress.CoastWon(Coast):
                    HarborGame.Instance.Progress.CoastSite(Coast,i)))) continue;
                float d=Vector2.Distance(player.position,CoastTarget(i));
                if(d<best){best=d;nearest=CoastAction+i;}
            }
        }
        internal string CoastLabel(int id)
        {
            int i=id-CoastAction;
            if(AtAtoll) return AtollLabel(i);
            return i==4?"Return to the boat":i==3?"Call "+CoastBosses[Coast]:CoastTasks[Coast];
        }
        internal void CoastInteract(int id)
        {
            if(!AtSea || Nearby!=id) return;
            var g=HarborGame.Instance;
            int i=id-CoastAction, zone=Coast;
            var p=g.Progress;
            if(i==4){BoardAgain();return;}
            if(RoomBoss) return;
            if(AtAtoll) { UseAtoll(i); return; }
            if(i<3)
            {
                if(shoreWatch[2*i] || shoreWatch[2*i+1])
                { g.Notify("Defeat the guards at this spot first."); return; }
                if(!p.ClaimCoast(zone,i)) return;
                g.Bag.AddMaterial(zone==0?HarborArmory.Chitin:zone==1?HarborArmory.Spirit:HarborArmory.Spark,2);
                RefreshCoast();
                g.Save();
                g.Interface.PlayChime();
                g.Notify(CoastGoal);
                return;
            }
            if(Cleared<3) {g.Notify(CoastGoal);return;}
            if(p.CoastWon(zone)) return;
            CallCoastBoss(zone);
        }

        void CallCoastBoss(int zone)
        {
            var g=HarborGame.Instance;
            sentinel=new GameObject(CoastBosses[zone]).AddComponent<WayfarerEnemy>();
            sentinel.transform.SetParent(interior.transform,false);
            sentinel.BeginCoastBoss(zone,CoastTarget(3)+Vector2.up*1.8f,player,CoastVictory);
            g.Interface.ShowEntrance(HarborAftermath.CoastOffset+zone,HarborArt.SeaActor(zone,true),g.Interface.Play);
        }

        void CoastVictory(int zone)
        {
            var g=HarborGame.Instance;
            if(!AtSea || !g.Progress.WinCoast(zone)) return;
            int id=HarborAftermath.CoastOffset+zone;
            g.Interface.RememberVictory(id);
            HarborGame.AwardExperience(110+zone*20);
            g.Progress.AddDust(5);
            g.Bag.AddMaterial(HarborArmory.Shard,2);
            RefreshCoast();
            g.Save();
            g.Interface.VictoryScene(id,()=>{
                g.Interface.Play();
                g.Notify("South jetty    /    Board your boat");
            });
        }

        internal void BoardAgain()
        {
            if (!AtSea || RoomBoss) return;
            int zone=Coast;
            Outside();
            HarborGame.Instance.Interface.ReturnToSea(zone);
        }

#if UNITY_EDITOR
        public ExplorationStage AuthorCoast(int zone)
        {
            name=CoastNames[zone];
            var map=gameObject.AddComponent<ExplorationStage>();
            map.id=ExplorationStage.CoastStart+zone;
            SpriteRenderer Put(string label,Sprite sprite,float x,float y,float scale,int layer=-12) =>
                HarborArt.Place(transform,label,sprite,new Vector2(x,y),scale,layer);
            map.terrain=Put("Coastline",VoyageArt.Terrain(zone),0,0,1,-50);
            for(int y=-13;y<=13;y++)
            {
                int x=-20;
                while(x<=20)
                {
                    if(VoyageArt.Land(zone,x,y)){x++;continue;}
                    int start=x;
                    while(x<=20 && !VoyageArt.Land(zone,x,y)) x++;
                    Block((start+x-1)*.5f,y,x-start,1);
                }
            }
            map.arrival=Put("Arrival",HarborArt.Trail(10),0,-8.6f,1).transform;
            map.exit=Put("Return boat",HarborArt.Prop(2),0,-11,1.75f).transform;
            var points=new[]{new Vector2(-14,zone==1?2:-1),new Vector2(0,-4),new Vector2(14,zone==0?2:-1),new Vector2(0,6)};
            map.sites=new Transform[4];
            map.markers=new SpriteRenderer[4];
            map.halos=new SpriteRenderer[4];
            map.approaches=new Transform[6];
            for(int i=0;i<4;i++)
            {
                var p=points[i];
                var prop=i==3?HarborRebirthArt.DawnPedestal:zone==0?HarborArt.Trail(8):zone==1?HarborArt.Prop(7):HarborArt.Prop(6);
                map.markers[i]=Put(i==3?CoastBosses[zone]:CoastTasks[zone],prop,p.x,p.y,1.15f);
                map.sites[i]=map.markers[i].transform;
                Solidify(map.markers[i]);
                map.halos[i]=Put("Signal",BossArt.SoftDisc,p.x,p.y+.5f,3,-16);
                map.halos[i].color=new Color(1,.77f,.31f,.66f);
                if(i==3) break;
                for(int j=0;j<2;j++)
                {
                    var at=p+new Vector2(j==0?-1.65f:1.65f,j==0?1:-1);
                    map.approaches[2*i+j]=Put(CoastFoes[zone],HarborArt.SeaActor(zone,false),at.x,at.y,1.2f).transform;
                }
            }
            foreach(int side in new[]{-1,1})
            {
                for(int j=0;j<4;j++)
                {
                    float x=side*(4+j*3),y=-9+j%2;
                    Sprite prop=zone==0?HarborArt.Prop(3):zone==1?HarborArt.Prop(7):HarborArt.Supply(2);
                    Solidify(Put("Jetty",prop,x,y,zone==0?2.5f:1.45f));
                    float lampX=side*(2+j*1.45f);
                    var lamp=Put("Signal lamp",HarborArt.Prop(6),lampX,10,1.55f);
                    if(VoyageArt.Land(zone,Mathf.RoundToInt(lampX),10)) Solidify(lamp);
                }
                for(int j=0;j<14;j++)
                {
                    float x=side*(8+j%6*1.55f),y=(j<7?5:-6)+j%3*.54f;
                    if(!VoyageArt.Land(zone,Mathf.RoundToInt(x),Mathf.RoundToInt(y))) continue;
                    var prop=zone==0?HarborRebirthArt.BloomBowerFull:zone==1?HarborArt.Prop(5):HarborArt.Supply(2);
                    Put("Fringe",prop,x,y,.62f+j%3*.14f);
                }
                Solidify(Put("Gatepost",zone==1?HarborRebirthArt.SilkBanner:zone==0?HarborArt.Prop(4):HarborArt.Supply(2),side*6,3,2.1f));
            }
            return map;
        }
#endif
    }
}
