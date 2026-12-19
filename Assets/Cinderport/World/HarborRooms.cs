using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborWorld
    {
        Vector2 HiddenShelf => RoomIndex==1 && interior ? (Vector2)interior.sites[1].position : RoomCentre(1)+new Vector2(5.5f,1.7f);
        Vector2 RoomExit => interior && interior.exit ? (Vector2)interior.exit.position : RoomCentre(RoomIndex)+Vector2.down*4.35f;

        // Rebuild the original, already unlocked arena through its normal loader.
        // Use the same spawn and victory callbacks as the first challenge.
        internal void RetryRoomBoss(int encounter)
        {
            var game=HarborGame.Instance;
            if(encounter==HarborAftermath.Knight)
            {
                if(!game.Progress.knightFreed || game.OathbladeWaiting) EnterLastFerry();
                return;
            }
            if(HarborAftermath.Unlocked(game.Progress,encounter)) return;
            if(encounter==HarborAftermath.Bellmaw)
            {
                if(game.Progress.CanFaceWatch) EnterAtoll(retry:true);
                return;
            }
            if(encounter>=HarborAftermath.CoastOffset)
                EnterCoast(encounter-HarborAftermath.CoastOffset,retry:true);
            else if(encounter>=HarborAftermath.TrialOffset)
                EnterDepth((encounter-HarborAftermath.TrialOffset)*4+3,arena:true,retry:true);
            else
                EnterRoom(encounter==HarborAftermath.SecretOffset ? 5 : 7,retry:true);
        }

        void EnterRoom(int id,bool fromArchive=false,bool retry=false)
        {
            OpenStage(id,map=>{
                var game=HarborGame.Instance;
                RoomIndex=id;
                map.transform.position=RoomCentre(id);
                map.arrival.gameObject.SetActive(false);
                map.gameObject.SetActive(true);
                if(id==6 || id==7) HarborCurrent.IslandRoom(map.terrain,id==7);
                for(int i=0;i<caches.Length;i++)
                {
                    caches[i]=map.markers[i];
                    if(caches[i]) SetCache(i);
                }
                if(id==5 || id==7)
                {
                    int foe=id==5?0:1;
                    sleepingGuardian=map.sites[0].GetComponentInChildren<PolygonCollider2D>(true);
                    // Switch the shell and its PNG collider together, including on a revisit.
                    map.sites[0].gameObject.SetActive(!game.Progress.Fallen(foe));
                }
                if (retry) game.Position(map.arrival.position);
                else if (fromArchive) game.StepInside(HiddenShelf+Vector2.down*1.7f,Vector2.down);
                else game.StepInside(map.arrival.position,Vector2.up);
                Nearby=-1;
                SetCamera(player.position);
                game.Interface.Play();
                if(retry)
                {
                    Challenge(id==5 ? 0 : 1);
                    return;
                }
                game.Save();
                game.Interface.Arrived();
            });
        }

#if UNITY_EDITOR
        public static Vector2 RoomArrival(int id) => new Vector2(id==5 ? -2.78f : id==7 ? 1.9f : 0,
            id==5 || id==7 ? -3.33f : id==ArchiveRoom ? -2.35f : -2.04f);

        public ExplorationStage AuthorRoom(int id)
        {
            var map=gameObject.AddComponent<ExplorationStage>();
            map.id=id;
            gameObject.name=RoomNames[id];
            var spr=id>=5 ? HarborArt.Full(SecretArt[id-5]) : HarborArt.Room(id==ArchiveRoom?1:id);
            SpriteRenderer Place(string label,Sprite art,Vector2 at,float size,int order=-6) =>
                HarborArt.Place(transform,label,art,at,size,order);
            var room=map.terrain=Place("Interior",spr,Vector2.zero,1,-50);
            room.transform.localScale=new Vector3(20.6f/spr.bounds.size.x,11.56f/spr.bounds.size.y,1);
            Block(-8.48f,0,2.5f,12); Block(8.48f,0,2.5f,12);
            Block(0,4.2f,21,3.36f); Block(0,-5.2f,21,1.35f);
            map.exit=Glow(Vector2.down*4.35f,1.75f,new Color(1,.81f,.32f,.48f)).transform;
            map.exit.name="Exit";
            map.exit.GetComponent<SpriteRenderer>().sortingOrder=-14;
            var sign=Place("Exit sign",HarborPaving.FerrySign(),new Vector2(1.05f,-4.87f),.72f,-7);
            sign.color=new Color(1,.87f,.62f);
            sign.transform.SetParent(map.exit,true);
            Solidify(sign);
            map.arrival=Place("Arrival",HarborArt.Trail(10),RoomArrival(id),.62f,0).transform;
            map.markers=new SpriteRenderer[Vaults.Length];
            for(int i=0;i<Vaults.Length;i++)
            {
                var at=Vaults[i]-RoomCentre(id);
                if(Mathf.Abs(at.x)>8) continue;
                var cache=map.markers[i]=Place("Smuggler cache "+i,HarborArt.Trail(8),at,.94f,-5);
                Solidify(cache);
            }
            if(id<4)
            {
                int trial=System.Array.IndexOf(DepthRooms,id);
                Vector2 at=new Vector2(-4.6f,-3.35f);
                var portal=Place(id==1?"Reedwater chart":HarborDepths.Names[trial],id==1?HarborArt.Market(9):HarborArt.Trail(10),at,id==1?1.44f:1.35f);
                if(id!=1) portal.color=Lamps[trial];
                Solidify(portal);
                Glow(at+Vector2.up*.5f,2,id==1?new Color(.2f,.86f,.77f,.5f):Lamps[trial]*.65f).transform.SetParent(portal.transform,true);
                map.sites=new[]{portal.transform};
                if(id==1)
                {
                    var page=Place("Loose page",HarborArt.Trail(10),new Vector2(5.5f,1.7f),.65f,2);
                    Solidify(page);
                    Glow(page.transform.position,.85f,new Color(1,.83f,.32f,.7f)).transform.SetParent(page.transform,true);
                    map.sites=new[]{portal.transform,page.transform};
                }
            }
            if(id==ArchiveRoom)
            {
                room.color=new Color(.52f,.65f,.92f);
                room.flipX=true;
                Glow(Vector2.up,4,new Color(.4f,.85f,1,.46f));
            }
            if(id==5 || id==7)
            {
                // Keep the rear walk clear between the crown and the north wall.
                var centre=Vector2.down*.36f;
                var seal=id==5 ? Place(Guardians[0],HarborArt.Full("CopperHeart"),centre,WayfarerEnemy.CopperSize)
                               : Place(Guardians[1],HarborArt.Full("MoonEater"),centre,WayfarerEnemy.MoonSize);
                Solidify(seal);
                map.sites=new[]{seal.transform};
            }
            if(id==6)
            {
                void CargoAt(string label,Sprite sprite,float x,float y,float height)
                {
                    Solidify(Place(label,sprite,new Vector2(x,y),height,-7));
                }
                CargoAt("Beached skiff",HarborArt.Prop(2),-1.7f,1.35f,2.1f);
                CargoAt("Mail sacks",HarborArt.Market(5),.1f,1.17f,1.27f);
                CargoAt("Salvage",HarborArt.Prop(7),5.9f,.8f,1.6f);
                CargoAt("Signal lamp",HarborArt.Prop(6),-5.5f,-2.75f,1.85f);
                Glow(new Vector2(-5.5f,-1.34f),2.1f,new Color(1,.65f,.3f,.5f));
            }
            if(id>=8)
            {
                var dealer=Place(id==8?"Bronzesmith":"Glassmaker",HarborArt.Resident(id+2),Vector2.up,1);
                map.sites=new[]{dealer.transform};
                var counter=Place("Display counter",HarborArt.Market(5),Vector2.up*.18f,1.14f,-4);
                counter.transform.SetParent(dealer.transform,true);
                Solidify(counter);
                // The dealer stands behind the counter on solid feet like every resident.
                var box=dealer.gameObject.AddComponent<BoxCollider2D>();
                box.offset=FolkBlockOffset;box.size=FolkBlockSize;
            }
            return map;
        }
#endif
    }
}
