using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborWorld
    {
        const int HiddenEntry=1122, HiddenExit=1123, HiddenChest=1124, HiddenSeal=1125;
        static readonly Vector2[] HiddenSites={new Vector2(-15,-10),new Vector2(-16,11),new Vector2(-9,4)};
        internal static readonly string[] HiddenNames={"The Keel Archive","The Star Forge","The Seed Vault"};
        static readonly string[] HiddenClues={
            "First the sun sets. Then the tide rises.",
            "Blue tide, burning sun, blue tide again.",
            "Sun on the seed. Tide at its roots. Sun on the leaves."
        };
        // 0 is the amber sun, 1 the blue tide. The room resets on leaving the region.
        static readonly string[] SealOrder={"01","101","010"};
        static readonly Vector2 HiddenOffset=Vector2.up*80;
        static Vector2 HiddenCentre=>RoomCentre(WildRoom)+HiddenOffset;
        ExplorationStage hiddenStage;
        internal bool InsideHidden=>hiddenStage;
        Vector2 lastFooting;
        SpriteRenderer hiddenDoor, doorLight, hiddenCache, hiddenExit;
        readonly SpriteRenderer[] hiddenSeals=new SpriteRenderer[2];
        int sequence;
        bool Unsealed=>sequence==SealOrder[Wild.zone].Length;
        internal static bool HiddenAction(int id)=>(uint)(id-HiddenEntry)<=HiddenSeal+1-HiddenEntry;

        internal bool HiddenPin(out Vector2 point)
        {
            point=Vector2.zero;
            if(!InFrontier || !hiddenDoor) return false;
            var p=HarborGame.Instance.Progress;
            if(!InsideHidden && !p.Discovered(Wild.zone) && !p.Discovered(3+Wild.zone)) return false;
            point=HiddenSites[Wild.zone];
            return true;
        }

        void ClearHiddenRoom()
        {
            hiddenStage=null;
            hiddenDoor=doorLight=hiddenCache=hiddenExit=hiddenSeals[0]=hiddenSeals[1]=null;
            sequence=0;
        }

        void MarkHiddenRoom()
        {
            if(Wild.zone>=HiddenSites.Length) return;
            // The outdoor marker leaves with the region. The interior owns its own scene.
            Vector2 at=HiddenSites[Wild.zone]*2;
            hiddenDoor=HarborArt.Place(wildRoot.transform,"Hidden passage",HarborArt.Trail(Wild.zone==1?6:7),at,1.65f,-6);
            SpriteContour.Solid(hiddenDoor);
            doorLight=HarborArt.Place(wildRoot.transform,"Light through the crack",BossArt.SoftDisc,at+Vector2.up*.75f,1.55f,-5);
        }

#if UNITY_EDITOR
        public ExplorationStage AuthorHiddenRoom(int zone)
        {
            var room=transform;
            room.name=HiddenNames[zone];
            var map=gameObject.AddComponent<ExplorationStage>();
            map.id=ExplorationStage.HiddenStart+zone;
            var art=HarborArt.Room(zone+1);
            map.terrain=HarborArt.Place(room,"Interior",art,Vector2.zero,1,-50);
            map.terrain.transform.localScale=new Vector3(20.6f/art.bounds.size.x,11.56f/art.bounds.size.y,1);
            Block(-8.48f,0,2.5f,12); Block(8.48f,0,2.5f,12);
            Block(0,4.2f,21,3.36f); Block(0,-5.2f,21,1.35f);
            map.exit=HarborArt.Place(room,"Exit",HarborArt.Trail(10),new Vector2(0,-4.3f),1,-6).transform;
            map.arrival=HarborArt.Place(room,"Arrival",HarborArt.Trail(10),Vector2.down*2.25f,.62f,0).transform;
            map.markers=new[]{
                HarborArt.Place(room,"Hidden cache",HarborArt.Trail(8),new Vector2(0,.95f),1.24f,-6),
                HarborArt.Place(room,"Sun seal",HarborArt.Trail(4),new Vector2(-4.4f,-.65f),1.65f,-6),
                HarborArt.Place(room,"Tide seal",HarborArt.Trail(5),new Vector2(4.4f,-.65f),1.65f,-6)
            };
            foreach(var sr in map.markers) SpriteContour.Solid(sr);
            map.sites=System.Array.ConvertAll(map.markers,sr=>sr.transform);
            return map;
        }

        void TestHiddenRoom(int zone)
        {
            OpenStage(ExplorationStage.FrontierStart+zone,map=>{
                ActivateFrontier(zone,-1,map);
                EnterHiddenRoom((Vector2)hiddenDoor.transform.position+Vector2.down*1.03f);
            });
        }
#endif

        void EnterHiddenRoom(Vector2 outside)
        {
            int zone=Wild.zone;
            OpenStage(ExplorationStage.HiddenStart+zone,map=>{
                var g=HarborGame.Instance;
                lastFooting=outside;
                map.transform.position=HiddenCentre;
                map.arrival.gameObject.SetActive(false);
                map.gameObject.SetActive(true);
                hiddenExit=map.exit.GetComponent<SpriteRenderer>();
                hiddenCache=map.markers[0];
                hiddenSeals[0]=map.markers[1];
                hiddenSeals[1]=map.markers[2];
                if(g.Progress.Discovered(3+zone))
                {
                    sequence=SealOrder[zone].Length;
                    hiddenCache.sprite=HarborArt.Trail(9);
                    SpriteContour.Solid(hiddenCache);
                }
                ShowSeals();
                Nearby=-1;
                g.StepInside(map.arrival.position, Vector2.up);
                SetCamera(player.position);
                g.Interface.Play();
                g.Interface.PlayChime();
                g.Notify(HiddenNames[zone]+(Unsealed?"":"    /    Read the sealed chest"));
            });
        }

        void ShowSeals()
        {
            string order=SealOrder[Wild.zone];
            for(int i=0;i<2;i++)
                hiddenSeals[i].color=Unsealed || sequence>0 && order[sequence-1]-'0'==i ? Color.white : new Color(.57f,.56f,.68f);
            hiddenCache.color=Unsealed?Color.white:Color.gray;
            HarborGame.Instance.Interface.RefreshNearby();
        }

        void CheckHiddenRoom(ref float best,ref int nearest)
        {
            if(!hiddenDoor) return;
            if(!InsideHidden)
            {
                doorLight.color=new Color(1,.77f,.32f,.52f+.26f*Mathf.Sin(Time.time*3));
                CheckHiddenPoint(hiddenDoor,HiddenEntry,ref best,ref nearest);
                return;
            }
            CheckHiddenPoint(hiddenExit,HiddenExit,ref best,ref nearest);
            bool claimed=HarborGame.Instance.Progress.Discovered(3+Wild.zone);
            if(!claimed) CheckHiddenPoint(hiddenCache,HiddenChest,ref best,ref nearest);
            if(!Unsealed)
                for(int i=0;i<2;i++) CheckHiddenPoint(hiddenSeals[i],HiddenSeal+i,ref best,ref nearest);
        }

        void CheckHiddenPoint(SpriteRenderer item,int action,ref float best,ref int nearest)
        {
            Vector2 at=item.transform.position;
            float d=Vector2.Distance(player.position,at);
            if(d>=best || d>1.7f || !InlandCombat.LineOfSight(player.position,at,item.transform)) return;
            nearest=action;
            best=d;
        }

        internal string HiddenLabel(int id)
        {
            if(id==HiddenEntry) return "Slip through the crack";
            if(id==HiddenExit) return "Return to "+Frontier.Names[Wild.zone];
            if(id==HiddenChest) return Unsealed ? "Open the cache" : "Read the inscription";
            return (id==HiddenSeal ? "Sun" : "Tide")+" seal    /    "+sequence+" of "+SealOrder[Wild.zone].Length;
        }

        internal void VisitHiddenRoom(int id)
        {
            if(Nearby!=id || !InFrontier || !hiddenDoor || ChangingStage) return;
            int zone=Wild.zone;
            var g=HarborGame.Instance;
            if(id==HiddenEntry)
            {
                EnterHiddenRoom(player.position);
                return;
            }
            if(id==HiddenExit)
            {
                ReleaseStage(ref hiddenStage);
                g.Position(lastFooting);
                Nearby=-1;
                SetCamera(player.position);
                g.Interface.PlayChime();
                return;
            }
            if(!InsideHidden) return;
            if(id==HiddenChest)
            {
                if(!Unsealed) { g.Notify(HiddenClues[zone]); return; }
                if(!g.Progress.ClaimDiscovery(3+zone)) return;
                hiddenCache.sprite=HarborArt.Trail(9);
                SpriteContour.Solid(hiddenCache);
                g.Progress.AddDust(4);
                Nearby=-1;
                g.Save();
                g.Interface.PlayChime();
                g.Notify(HiddenNames[zone]+"    /    +4 Skill Dust");
                return;
            }
            if(Unsealed) return;
            bool matched=SealOrder[zone][sequence]-'0'==id-HiddenSeal;
            sequence=matched?sequence+1:0;
            ShowSeals();
            if(matched) g.Interface.PlayChime();
            g.Notify(Unsealed?"The lock clicks open.":matched?"A note rings out.":HiddenClues[zone]);
        }
    }
}
