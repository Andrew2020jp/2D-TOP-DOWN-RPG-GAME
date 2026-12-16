using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborWorld
    {
        internal const int RoadAction=1121;
        int roadEvent=-1, attackers;
        bool roadStarted;
        Vector2 roadPoint;
        SpriteRenderer stranded, signal;

        static Sprite helpMark;
        static Sprite HelpMark => helpMark ? helpMark : helpMark=SeasonArt.Paint("Rescue",
            new[]{"..###..",".#www#.",".#wyy#.",".#wyy#.",".#yyy#.","..#y#..","..###..",".......","..###..","..#y#..","..###.."},
            "#wy",new[]{new Color32(52,30,52,255),new Color32(255,250,214,255),new Color32(255,199,75,255)},.5f,11);

        void BuildRoadEvent()
        {
            if(area>=0) return;
            int id=field==HarborPeople.Crossing?0:field==HarborPeople.Ruins?1:field==HarborPeople.Yard?2:-1;
            if(id<0 || HarborGame.Instance.Progress.Discovered(id)) return;
            roadEvent=id;
            roadPoint=id==0 ? new Vector2(-9.1f,4.05f) : id==1 ? new Vector2(.55f,5.3f) : new Vector2(-3,4.95f);
            if(id==2) return;
            int who=id==0?38:29;
            stranded=HarborArt.Place(transform,HarborPeople.All[who].name,HarborArt.Resident(who),roadPoint,1,2);
            ResidentFeet(stranded);
            stranded.transform.localRotation=Quaternion.Euler(0,0,id==0?12:-7);
            var shadow=HarborArt.Place(transform,"Shadow",BossArt.Ellipse,roadPoint,1,-2);
            shadow.transform.localScale=new Vector3(.86f,.21f,1);
            shadow.color=new Color(.1f,.02f,.15f,.45f);
            signal=HarborArt.Place(transform,"Call for help",id==0?HarborArt.ItemIcon(1):HelpMark,roadPoint,id==0?.41f:.58f,5);
        }

        WayfarerEnemy RoadFoe(string label)
        {
            var obj=new GameObject(label);
            obj.transform.SetParent(transform,false);
            return obj.AddComponent<WayfarerEnemy>();
        }

        void TickRoadEvent(ref float best,ref int nearest)
        {
            if(HarborGame.Blocked || !PlayerHealth.Instance || PlayerHealth.Instance.isDead) return;
            float d=Vector2.Distance(player.position,roadPoint);
            if(stranded)
            {
                stranded.sortingOrder=player.position.y>roadPoint.y+.2f?4:0;
                signal.transform.localPosition=roadPoint+Vector2.up*(1.47f+.08f*Mathf.Sin(Time.time*4));
            }
            if(d>5.3f || !InlandCombat.LineOfSight(player.position,roadPoint,stranded?stranded.transform:transform)) return;
            if(!roadStarted)
            {
                roadStarted=true;
                var g=HarborGame.Instance;
                if(roadEvent==1)
                {
                    attackers=2;
                    for(int i=0;i<2;i++)
                    {
                        var at=roadPoint+new Vector2(-.92f,i==0?1.5f:-1.5f);
                        RoadFoe("Bell raider").BeginKeeper(i,at,player,()=>{
                            if(--attackers==0) FinishRoadEvent();
                        },true);
                    }
                    g.Notify("Tarn is cornered!    /    Clear the two raiders");
                }
                else if(roadEvent==2)
                {
                    RoadFoe("Gilt crab").BeginFlight(roadPoint,player,FinishRoadEvent);
                    g.Notify("A gilt crab!    /    Catch it before it gets away");
                }
            }
            if(roadEvent==0 && d<best && d<1.6f) { best=d; nearest=RoadAction; }
        }

        internal string RoadLabel => "Bind Fern's ankle    /    1 herb";

        internal void VisitRoadEvent()
        {
            if(Nearby!=RoadAction || roadEvent!=0) return;
            var g=HarborGame.Instance;
            if(g.Progress.NeedsSupplies && g.Bag.herbs==1)
            {
                g.Notify("Keep one herb for the crossing. Fern can wait.");
                return;
            }
            if(!g.Bag.Take(1)) { g.Notify("Find a healing herb for Fern."); return; }
            FinishRoadEvent();
        }

        void FinishRoadEvent()
        {
            var g=HarborGame.Instance;
            if(!g.Progress.ClaimDiscovery(roadEvent)) return;
            if(stranded)
            {
                stranded.transform.localRotation=Quaternion.identity;
                signal.enabled=false;
            }
            string clue=roadEvent==0 ? "Fern: Look east of the beached skiff." :
                roadEvent==1 ? "Tarn: Try the western cliffs of Copperpine." : "A map scrap shows a crack west of Hushwick.";
            roadEvent=-1;
            if(Nearby==RoadAction) Nearby=-1;
            g.Progress.AddDust(2);
            g.Save();
            g.Interface.PlayChime();
            g.Notify(clue+"    /    +2 Skill Dust");
        }
    }

    public sealed partial class WayfarerEnemy
    {
        bool fleeing;
        float flightTime;
        internal static readonly Color Gilt=new Color(1,.78f,.22f);
        internal void BeginFlight(Vector2 at,Transform target,System.Action caught)
        {
            BeginKeeper(3,at,target,caught,true);
            fleeing=true;
            maximum=health=7;
            body.color=fill.color=hue=Gilt;
            SetLife();
        }
        void Flee(float dt)
        {
            flightTime+=dt;
            body.color=blink>0 && HarborSettings.Flashes ? Color.white : Gilt;
            body.transform.localPosition=Vector3.up*(.09f*Mathf.Abs(Mathf.Sin(17*Time.time)));
            if(flightTime<.85f) return;
            Vector2 at=transform.position;
            transform.position=InlandCombat.Sweep(at,at+Vector2.right*(2.75f*dt),.4f,transform);
            if(transform.position.x<home.x+11 && flightTime<5.5f) return;
            // Escaping is not a kill. Leaving the map gives the player another try.
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
