using System.Collections.Generic;
using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborWorld
    {
        internal const int ArchiveDoor=89, ArchiveRoom=4, Signpost=65, Door=60, StepOutside=64;
        internal bool Inside => area==0 && RoomIndex>=0;
        internal int RoomIndex { get; private set; } = -1;
        internal Vector2 TownPosition => Inside ? DoorPoint(RoomIndex) : player ? (Vector2)player.position : Spawn;
        internal static readonly string[] RoomNames={"The Brass Mug","Chart Library","Star House","Glass Garden","The Lost Archive","Prism Mine","Driftglass Isle","Moonvault","Bronze Works","Glassworks"};
        static readonly int[] houseId = {4,5,6,7};
        internal static readonly Vector2[] Posts={
            new Vector2(-3.86f,1.02f),new Vector2(-24.05f,1.05f),new Vector2(24.05f,1.05f),
            new Vector2(-47.9f,-1.25f),new Vector2(47.9f,-1.25f),
            new Vector2(-4.2f,22.35f),new Vector2(-26.5f,22.42f),new Vector2(32.2f,22.4f),
            new Vector2(3.33f,-24.07f),new Vector2(-31.6f,-23.94f),new Vector2(28,-24.1f)
        };
        internal static Vector2 Doorstep(int id) => PortPlan.Homes[houseId[id]].foot+Vector2.down*1.15f;
        readonly Vector2[] postPoints = new Vector2[Posts.Length];
        readonly Vector2[] doorPoints = new Vector2[4];
        bool hasTownMarkers;
        internal Vector2 PostPoint(int id) => hasTownMarkers && (uint)id < postPoints.Length ? postPoints[id] : Posts[id];
        internal static Vector2 ActivePost(int id) => Current && Current.area == 0 ? Current.PostPoint(id) : Posts[id];
        Vector2 DoorPoint(int id) => id==FerryRoom ? Spots[Ferry]+Vector2.up*2.07f : id==CoastRoom ? EventSites[0] : id==WildRoom ? Spots[Ferry]+Vector2.up*2.07f : id==DepthRoom ? DoorPoint(DepthRooms[Floor/4]) : id>=5 ? Thresholds[id-5]+Vector2.down*.62f : id==ArchiveRoom ? DoorPoint(1) : hasTownMarkers && (uint)id < doorPoints.Length ? doorPoints[id] : Doorstep(id);
        internal static Vector2 RoomCentre(int id) => new Vector2(128+id*54,0);
        readonly List<SpriteRenderer> sails=new List<SpriteRenderer>();
        readonly List<Vector2> moorings=new List<Vector2>();
        readonly List<SpriteRenderer> lamps=new List<SpriteRenderer>();
        readonly List<SpriteRenderer> trees=new List<SpriteRenderer>();
        readonly List<Rect> canopies=new List<Rect>();

        // The player is at order zero. Leave a slot on each side of the
        // trunk for a walker and a carried item. Use feet, never bobbing heads.
        int StreetOrder(Vector2 foot)
        {
            float hero=player.position.y-.38f;
            bool ahead=foot.y<=hero;
            for(int i=0;i<canopies.Count;i++)
            {
                var crown=canopies[i];
                if(foot.x<crown.xMin || foot.x>crown.xMax ||
                   foot.y<crown.yMin-1.55f || foot.y>crown.yMax) continue;
                if(foot.y>crown.yMin && hero<=crown.yMin) return -5;
                if(foot.y<=crown.yMin && hero>crown.yMin) return 5;
            }
            return ahead ? 1 : -2;
        }
        SpriteRenderer lighthouseTower;
        [SerializeField] SpriteRenderer[] roadLamps;
        SpriteRenderer[] roadGlows;
        int shownRoads = -1, shownReplies = -1;
        int lastDistrict=-1;
        float nextLook;
        static readonly string[] LandmarkNames = {
            "Harbor Office","Smithy","Apothecary","Lighthouse","Brass Mug","Chart Library","Star House","Glass Garden"
        };

        void BuildTown()
        {
            PortPlan.BeginTown();
            HasFerry=true;
            Spawn=Mark("Arrival",0,0);
            var ground=SceneArt("Cinderport Ground");
            if (!ground) ground=HarborArt.Place(transform,"Cinderport",HarborPaving.Town(),Vector2.zero,1,-50);
            HarborCurrent.Over(ground,HarborCurrent.Surface.Port);
            BuildShore();
            // Baked dock furniture already has its PNG outline. Use the same
            // footprint for directions as for player movement.
            if (authored.TryGetValue("Local landmarks", out var landmarks))
                foreach (var shape in landmarks.GetComponentsInChildren<PolygonCollider2D>())
                    if (shape.enabled && !shape.isTrigger) SpriteContour.RegisterPath(shape);
            for(int i=0;i<PortPlan.Homes.Length;i++)
            {
                var house=PortPlan.Homes[i];
                string label=i<LandmarkNames.Length ? LandmarkNames[i] : "Residence "+i;
                Vector2 at=Mark(label,house.foot.x,house.foot.y);
                var art=SceneArt(label) ?? HarborArt.Place(transform,label,HarborArt.Building(house.art),at,house.height,-17);
                if(i!=3)
                {
                    var warmth=BossArt.NewSprite(transform,"Lamplight",BossArt.SoftDisc,new Color(1,.58f,.13f,.47f),-16);
                    warmth.transform.position=at+Vector2.up*house.height*.24f;
                    warmth.transform.localScale=new Vector3(1.45f,1.17f,1);
                    warmth.enabled=false;
                    houseLamps.Add(warmth);
                }
                Shadow(at,house.width*1.15f,.66f);
                Solidify(art);
                if(i==0) SetUpPost(at);
                if(i==3) lighthouseTower=art;
                if(i>=4 && i<=7) { doorPoints[i-4]=at+Vector2.down*1.15f; Welcome(at); }
            }

            Spots[0]=Mark("Mara",0,1.39f); Spots[1]=Mark("Bram",-29,1.27f);
            Spots[2]=Mark("Sera",29,1.27f); Spots[3]=Mark("Pip",36,-23);
            Spots[4]=Mark("Kiln Gate",-54,-.33f); Spots[5]=Mark("Shrine Gate",54,-.33f);
            Spots[Ferry]=Mark("Ferry",0,-32);
            boatBase=Mark("Ferry Boat",Spots[Ferry].x,Spots[Ferry].y-4.12f);
            boat=SceneArt("Ferry Boat") ?? Prop(2,boatBase,2.57f,-16);
            var ferrySign=SceneArt("Ferry");
            if (!ferrySign) ferrySign=HarborArt.Place(transform,"Ferry sign",HarborPaving.FerrySign(),Spots[Ferry]-Vector2.up*.62f,1.08f,-9);
            Solidify(ferrySign);
            string[] names={"Mara","Bram","Sera","Pip"};
            for(int i=0;i<4;i++)
            {
                Shadow(Spots[i],i==0 ? 1.05f : .92f,.29f);
                people[i]=SceneArt(names[i]) ?? HarborArt.Place(transform,HarborLore.Name(i),HarborArt.Citizen(i),Spots[i],i==0 ? 1.25f : 1f,-4);
                resting[i]=people[i].sprite;
                HarborGaze.Wear(people[i],HarborGaze.Citizen(i));
                TownBlock(Spots[i].x,Spots[i].y+.26f,i==0 ? .68f : .56f,.49f);
            }
            for(int i=0;i<2;i++)
            {
                gates[i]=SceneArt(i==0 ? "Kiln Gate" : "Shrine Gate");
                if(!gates[i]) gates[i]=Prop(i,Spots[i+4],3.6f,-12);
                lights[i]=Glow(Spots[i+4]+Vector2.up*1.2f,4.3f,i==0?new Color(1,.4f,.08f,.6f):new Color(.05f,.9f,1f,.6f));
                Solidify(gates[i]);
            }
            Vector2 beaconSource=(Vector2)lighthouseTower.transform.position+new Vector2(-.66f,4.61f);
            beacon=Glow(beaconSource,4.55f,new Color(1,.8f,.29f,.9f));
            gameObject.AddComponent<HarborFestival>().Begin(view,beaconSource);
            PlaceStreets();
            for (int i=0;i<Posts.Length;i++)
            {
                Vector2 pt=Mark("Post "+i,Posts[i].x,Posts[i].y);
                postPoints[i]=pt;
                var sign=SceneArt("Post "+i);
                if (!sign) sign=HarborArt.Place(transform,"Sign for "+PortPlan.Titles[i],HarborArt.Market(9),pt,1.61f,-7);
                Solidify(sign);
                Shadow(pt,1.01f,.29f);
            }
            hasTownMarkers=true;
            // The old port retains its four editor previews only.
            foreach(var name in RoomNames)
            {
                var preview=SceneArt(name+" Room");
                if(preview) preview.gameObject.SetActive(false);
            }
        }

        // One collider per contiguous rectangle of water. This also closes the
        // grooves between islands, including at every diagonal corner of a pier.
        void BuildShore()
        {
            const int min=PortPlan.Left-2, max=PortPlan.Right+2;
            var strips=new Dictionary<Vector2Int,int>();
            for(int y=PortPlan.Bottom-2;y<=PortPlan.Top+2;y++)
            {
                var pending=new Dictionary<Vector2Int,int>();
                for(int x=min;x<max;)
                {
                    if(PortPlan.Tile(x,y)!=0) { x++; continue; }
                    int start=x;
                    while(x<max && PortPlan.Tile(x,y)==0) x++;
                    var key=new Vector2Int(start,x);
                    pending[key]=strips.TryGetValue(key,out int prev)?prev:y;
                }
                foreach(var run in strips)
                {
                    if(pending.ContainsKey(run.Key)) continue;
                    TownBlock((run.Key.x+run.Key.y)*.5f,(y+run.Value)*.5f,run.Key.y-run.Key.x,y-run.Value);
                }
                strips=pending;
            }
            Block(0,PortPlan.Top+1,PortPlan.Right*2+5,2);
        }

        void TownBlock(float x,float y,float width,float height)
        {
            Block(x,y,width,height);
            PortPlan.Obstacle(new Rect(x-width*.5f,y-height*.5f,width,height));
        }
        void Welcome(Vector2 p)
        {
            var mat=HarborArt.Place(transform,"Welcome mat",BossArt.Square,p+Vector2.down*.35f,1,-32);
            mat.transform.localScale=new Vector3(1.67f,.89f,1);
            mat.color=new Color(.48f,.19f,.23f);
            for(int s=-1;s<=1;s+=2)
            {
                var trim=HarborArt.Place(transform,"Woven border",BossArt.Square,
                    p+new Vector2(s*.74f,-.36f),1,-31);
                trim.transform.localScale=new Vector3(.08f,.82f,1);
                trim.color=new Color(1,.73f,.4f);
            }
            var token=HarborArt.Place(transform,"Doorknob",BossArt.Square,p+Vector2.up*.63f,.17f,-7);
            token.transform.localRotation=Quaternion.Euler(0,0,45);
            token.color=new Color(1,.93f,.54f);
        }

        void TownTree(float x,float y,float h,bool copper=false)
        {
            var at=new Vector2(x,y);
            Shadow(at,h*.79f,.52f);
            var tree=Prop(copper?4:3,at,h,-19);
            trees.Add(tree);
            var bounds=tree.bounds;
            canopies.Add(Rect.MinMaxRect(bounds.min.x-.34f,y+h*.15f,bounds.max.x+.34f,bounds.max.y));
            // Keep the path under the canopy open. Only the trunk stops movement.
            TownBlock(x,y+h*.15f,h*.36f,h*.29f);
        }
        void Flowers(float x,float y,float h=1f) => Prop(5,new Vector2(x,y),h,-23);
        void Cargo(float x,float y,float h=1.4f) => Solidify(Prop(7,new Vector2(x,y),h,-11));

        // Every land prop uses its sprite outline for movement and directions.
        // Skiffs (11) float on water, which already blocks the hero.
        void Bazaar(int id,float x,float y,float h)
        {
            var pt=new Vector2(x,y);
            if(id!=11) Shadow(pt,h*.82f,.32f);
            var sr=HarborArt.Place(transform,"Quay "+id,HarborArt.Market(id),pt,h,id==11?-22:-12);
            if(id!=11) Solidify(sr);
            if(id==11) { sails.Add(sr); moorings.Add(pt); }
            if(id==10 || id==2)
            {
                var glow=Glow(pt+Vector2.up*h*.66f,h*1.83f,new Color(1,.59f,.22f,.31f));
                lamps.Add(glow);
            }
        }

        void MoorSkiff(float x,float y,float height)
        {
            var at=new Vector2(x,y);
            sails.Add(Prop(2,at,height,-20));
            moorings.Add(at);
        }

        void PlaceStreets()
        {
            // Bell Square and its two reading rooms.
            Shadow(new Vector2(0,-2.75f),2.55f,.72f);
            var fountain=Prop(8,new Vector2(0,-3.07f),2.45f);
            HarborCurrent.Over(fountain,HarborCurrent.Surface.Fountain);
            Solidify(fountain);
            Bazaar(6,-4.9f,-5.34f,1.78f);
            Bazaar(7,5.54f,-5.53f,1.2f);
            Bazaar(10,4.62f,2.04f,2.13f);
            Bazaar(10,-4.72f,2.04f,2.13f);
            for(int s=-1;s<=1;s+=2)
            {
                TownTree(s*12.16f,2.12f,3.83f,s<0);
                TownTree(s*12.21f,-6.65f,3.33f,s>0);
                TownTree(s*7.18f,-5.67f,3.51f,s<0);
                TownTree(s*11.38f,8.09f,3.86f,s>0);
                TownTree(s*7.58f,8.06f,4.39f,s<0);
                TownTree(s*5.28f,-12.71f,3.34f,s<0);
                Flowers(s*10.48f,1.82f); Flowers(s*5.8f,3.78f); Flowers(s*7.4f,-6.24f,1.21f);
                Flowers(s*11.18f,-11.5f); Flowers(s*6.27f,-11.2f); Flowers(s*3.47f,8.46f);
                Lamp(s*2.72f,2.32f); Lamp(s*2.36f,-5.3f); Lamp(s*3.14f,-11.08f);
                Lamp(s*2.45f,10.6f);
                Bazaar(7,s*3.8f,6.26f,1.04f);
                Bazaar(6,s*12.22f,-12.68f,1.46f);
                // Gate forts and breakwaters.
                Lamp(s*52.1f,1.83f); Lamp(s*56.31f,1.84f);
                Cargo(s*56,-7.09f); Cargo(s*57,-6.65f,1);
                Bazaar(10,s*47.39f,2.03f,2.11f);
                Bazaar(4,s*48.41f,-7.53f,3.64f);
                Bazaar(11,s*50.05f,-13.06f,4.13f);
                Bazaar(8,s*57.59f,3.19f,1.51f);
                TownTree(s*47.38f,4.31f,3.38f,s<0);
                TownTree(s*56.12f,5.91f,3.27f,s<0);
                TownTree(s*57.46f,-3.55f,3.15f,s<0);
                Flowers(s*46.47f,-5.51f); Flowers(s*56.35f,4.94f);
                Flowers(s*51.01f,-3.14f,.86f); Flowers(s*51.47f,-3.39f,.61f);
                // Bridges are real routes. Paired lights mark their mouths.
                foreach(int y in new[]{-23,0,23})
                {
                    Lamp(s*13.21f,y+1.91f); Lamp(s*19.86f,y+1.91f);
                    Flowers(s*12.66f,y-2.48f);
                }
                Lamp(s*38.4f,2.12f); Lamp(s*44.67f,2.12f);
                foreach(int row in new[]{-20,-13,11,18})
                {
                    Lamp(s*26.8f,row); Lamp(s*31.19f,row);
                    Lamp(s*2.16f,row);
                }
                // High Lanterns and the riverside promenade.
                TownTree(s*11.65f,25.28f,4.08f,s<0);
                TownTree(s*11.82f,19.03f,3.36f,s>0);
                TownTree(s*5.42f,28.36f,4.04f,s>0);
                TownTree(s*9.08f,30.09f,3.5f,s>0);
                Flowers(s*6.14f,20.25f,1.15f); Flowers(s*12.73f,24.2f);
                Flowers(s*9.61f,24.65f); Flowers(s*2.52f,27.95f);
                Bazaar(7,s*8.63f,19.88f,1.14f);
                Bazaar(10,s*3.54f,25.48f,2.17f);
                Bazaar(8,s*5.86f,17.75f,1.2f);
                Bazaar(8,s*8.1f,17.75f,1.2f);
                // The main boardwalk, stalls and moorings.
                Lamp(s*1.91f,-30.96f);
                Bazaar(10,s*2.91f,-26.53f,2.22f);
                Bazaar(10,s*10.17f,-22.32f,2.06f);
                Bazaar(11,s*8.88f,-32.48f,4.68f);
                Cargo(s*8.05f,-26.54f); Cargo(s*9.11f,-26.39f,1.09f);
                MoorSkiff(s*4.61f,-30.31f,1.96f);
                Cargo(s*23.1f,-13.05f); Cargo(s*24.23f,-12.71f,.96f);
                TownTree(s*22.11f,8.24f,3.85f,s<0);
                TownTree(s*35.26f,8.13f,4.11f,s<0);
                TownTree(s*37.7f,-4.46f,3.46f,s<0);
                Flowers(s*27,2.26f); Flowers(s*31.23f,2.23f);
                Lamp(s*26.07f,2.02f); Lamp(s*32.05f,2.02f);
                Bazaar(10,s*30.93f,-9.48f,2.2f);
                for(int j=0;j<3;j++) Flowers(s*(20.47f+j*.82f),-10.62f-.27f*j,.8f+j*.17f);
                TownTree(s*21.35f,-9.95f,3.99f,s>0);
                Flowers(s*35.62f,-10.25f); Flowers(s*36.52f,-10.12f,.76f);
            }
            Bazaar(0,-9.04f,-21.43f,2.65f); Bazaar(1,-4.78f,-21.38f,2.29f);
            Bazaar(2,6.27f,-21.46f,2.65f); Bazaar(5,11.5f,-21.59f,1.77f);
            Bazaar(5,-6.31f,-26.78f,1.18f); Bazaar(8,5.68f,-27.63f,1.11f);

            // Copper Orchard. The three avenues have an opening down to the southern bridge.
            for(int j=0;j<5;j++)
            {
                TownTree(-39.19f+j*3.04f,29.65f+Mathf.Sin(j)*.56f,3.6f+j%2*.73f,true);
                if(j==3) continue;
                TownTree(-38.42f+j*3.84f,20.05f+Mathf.Sin(j)*.52f,3.34f+j%2*.62f,true);
                Flowers(-38.75f+j*3.8f,19.7f,.95f);
            }
            Bazaar(1,-38.39f,25.44f,2.37f);
            Bazaar(3,-30.65f,25.38f,2.32f);
            Bazaar(6,-21.94f,19.2f,1.84f);
            Cargo(-25.6f,25.3f,1.13f);
            // The mill's garden rows.
            for(int j=0;j<6;j++)
            {
                Bazaar(5,32.24f+j*.78f,25.75f+(j%2)*.36f,1.37f);
                Flowers(21.95f+j*.79f,20.21f+Mathf.Sin(j)*.31f,1.11f);
                Flowers(21.95f+j*.79f,18.94f+Mathf.Sin(j)*.19f,.88f);
            }
            Bazaar(3,23.95f,25.84f,2.72f); Bazaar(7,34.61f,20.27f,1.35f);
            TownTree(39.88f,23.46f,4.17f); TownTree(39.12f,28.98f,3.73f);
            TownTree(21.76f,27.71f,4.27f); TownTree(35.6f,29.31f,3.61f,true);
            // Shipyard, foundry and fruit market.
            Bazaar(4,-40.6f,-27.51f,4.09f); Bazaar(4,-26.2f,-27.91f,3.74f);
            Bazaar(11,-34.41f,-33.47f,5.68f); Bazaar(11,-21.61f,-33.07f,4.74f);
            MoorSkiff(-41,-32.11f,2.27f);
            Cargo(-42.17f,-21.61f,1.69f); Cargo(-35.11f,-27.53f,1.72f); Cargo(-33.37f,-27.08f,1.13f);
            Cargo(-21.61f,-26.73f,1.76f); Bazaar(5,-23f,-27.28f,1.44f);
            Bazaar(4,-35.48f,-3.8f,3.28f); Cargo(-33.8f,-4.28f);
            Bazaar(5,-26.06f,-8.91f,1.55f); Cargo(-25.5f,-9.64f,1.03f);
            Cargo(-21.52f,3.37f); Bazaar(8,-36.04f,-12.81f,1.27f); Bazaar(8,-33.88f,-12.81f,1.27f);
            // Greenhouses, garden booths and lantern lookout.
            Bazaar(3,25.5f,-8.54f,2.2f); Bazaar(6,34.36f,-4.26f,1.85f);
            Bazaar(7,21.53f,-4.38f,1.31f); Bazaar(6,32.12f,5.93f,1.73f);
            for(int j=0;j<4;j++)
            {
                Flowers(22.32f+j*.9f,2.07f,.98f); Flowers(36+j*.55f,2.86f,.73f);
                Flowers(31.94f+j*.92f,-11.48f,1f); Flowers(29.77f+j*.81f,-5.76f,.88f);
            }
            Bazaar(11,35.37f,-33.15f,4.82f); Bazaar(7,35.81f,-26.92f,1.44f);
            Bazaar(2,33.6f,-21.45f,2.35f); Bazaar(10,38.83f,-24.46f,2.46f);
            TownTree(42.54f,-26.89f,3.26f); TownTree(21.68f,-26.93f,3.42f,true);
            Flowers(41.25f,-22.51f,1.1f); Flowers(22.63f,-27.05f,.91f);
            for(int i=0;i<5;i++) Bazaar(8,22.61f+i*1.84f,-28.64f,1.34f);
        }

        void SetUpPost(Vector2 door)
        {
#if CINDERPORT_DESKTOP_PREVIEW
            if (roadLamps==null || roadLamps.Length==0)
            {
                roadLamps = new SpriteRenderer[HarborProgress.InlandBossCount];
                for (int i=0;i<roadLamps.Length;i++)
                    roadLamps[i]=HarborArt.Place(transform,"Route lamp "+i,Lantern,
                        door+new Vector2((i-2)*.78f,1.48f+.05f*Mathf.Abs(i-2)),.51f,-13);
            }
#endif
            if (roadLamps==null) return;
            roadGlows=new SpriteRenderer[roadLamps.Length];
            for(int i=0;i<roadLamps.Length;i++)
                if(roadLamps[i]) roadGlows[i]=Glow(roadLamps[i].transform.position,.96f,Color.clear);
            UpdatePost();
        }

        void UpdatePost()
        {
            if(roadGlows==null) return;
            var p=HarborGame.Instance.Progress;
            int roads = p.stage>=HarborProgress.Inland ? p.inlandBosses : -2;
            if (shownRoads==roads && shownReplies==p.replies) return;
            shownRoads=roads;
            shownReplies=p.replies;
            for (int i=0;i<roadLamps.Length;i++)
            {
                if (!roadLamps[i]) continue;
                bool lit=roads>=0 && p.InlandCleared(i);
                roadLamps[i].enabled=roads>=0;
                roadLamps[i].color=lit ? Color.white : new Color(.36f,.34f,.51f);
                roadGlows[i].enabled=lit;
                roadGlows[i].color=p.Replied(i) ? new Color(.44f,1f,.84f,.79f) : new Color(1f,.77f,.24f,.74f);
            }
        }

        static float LanternStrength(HarborProgress p)
        {
            float hour=p.MinuteOfDay/60f;
            return hour>=17 ? Mathf.Clamp01((hour-17)/2) : Mathf.Clamp01((7-hour)/2);
        }

        void UpdateTown()
        {
            if(Inside) return;
            UpdatePost();
            float t=Time.time;
            for(int i=0;i<sails.Count;i++)
                sails[i].transform.position=moorings[i]+Vector2.up*(Mathf.Sin(t*1.91f+i)*.073f);
            float lamplight=LanternStrength(HarborGame.Instance.Progress);
            for(int i=0;i<lamps.Count;i++)
            {
                var c=lamps[i].color;
                c.a=lamplight*(.63f+.061f*Mathf.Sin(t*3.13f+i*12));
                lamps[i].color=c;
            }
            Vector2 hero=player.position;
            for(int i=0;i<trees.Count;i++)
            {
                var tree=trees[i];
                var crown=canopies[i];
                bool behind=hero.y-.38f>crown.yMin;
                int order=behind ? 3 : -3;
                if(tree.sortingOrder!=order) tree.sortingOrder=order;
                float alpha=behind && crown.Contains(hero) ? .46f : 1f;
                if(tree.color.a!=alpha) tree.color=new Color(1,1,1,alpha);
            }
            if(t<nextLook) return;
            nextLook=t+.12f;
            var game=HarborGame.Instance;
            if(game.Busy || game.InMenu || !PlayerHealth.Instance || PlayerHealth.Instance.isDead) return;
            int district=PortPlan.DistrictIndex(TownPosition);
            if(district==lastDistrict || PortPlan.Deck(TownPosition.x,TownPosition.y) && district!=8) return;
            lastDistrict=district;
            if (game.Progress.Discover(district))
            {
                game.Save();
                if (HarborSettings.ShowHints) game.Interface.Discovered(district);
            }
        }

        static bool CanStroll(int id) =>
            id>=24 && id!=34 && id!=35 && id!=36 && id!=39 && id!=37 && id!=44;

        void FixedUpdate()
        {
            if (area!=0 || !player || Inside || HarborGame.Blocked) return;
            foreach (int id in Locals)
                patrols[id]?.Step(player.position,Time.fixedDeltaTime);
        }

        void CheckTown(ref float best,ref int nearest)
        {
            Vector2 here=player.position;
            if(Inside)
            {
                if(InDepth || InFrontier || AtSea) return;
                if (RoomIndex==1 && Vector2.Distance(here,HiddenShelf)<1.35f)
                {
                    nearest=ArchiveDoor;
                    return;
                }
                if(NearBlade)
                {
                    best=Vector2.Distance(here,lastFerry.Hilt);
                    nearest=TakeBlade;
                    return;
                }
                float d=Vector2.Distance(here,RoomExit);
                if(d<best) { best=d; nearest=StepOutside; }
                return;
            }
            for(int i=0;i<houseId.Length;i++)
            {
                float d=Vector2.Distance(here,DoorPoint(i));
                if(d<best) { best=d; nearest=Door+i; }
            }
            for(int i=0;i<Posts.Length;i++)
            {
                float d=Vector2.Distance(here,PostPoint(i));
                if(d<best && d<1.48f) { best=d; nearest=Signpost; }
            }
        }

        internal void TownAction(int id)
        {
            if(Inside)
            {
                if(id==StepOutside) Outside();
                else if(id==ArchiveDoor && RoomIndex==1 && Nearby==id)
                {
                    EnterRoom(ArchiveRoom);
                }
                return;
            }
            var ui=HarborGame.Instance.Interface;
            if(id==Signpost) ui.PostsMenu(ui.Play);
            else if(id>=Door && id<Door+houseId.Length)
            {
                EnterRoom(id-Door);
            }
        }

        internal void Outside()
        {
            if (!Inside || RoomBoss) return;
            if(AtLastFerry) { HarborGame.Instance.Travel(HarborPlaces.OldCrossing); return; }
            LeaveRoom();
        }

        // Before choosing Fight, a trial can still be declined. Defeat has its own recovery path.
        internal void CancelTrial()
        {
            if (InDepth) LeaveRoom();
        }

        void LeaveRoom()
        {
            var g=HarborGame.Instance;
            if(RoomIndex==ArchiveRoom)
            {
                EnterRoom(1,true);
                return;
            }
            LeaveEncounter();
            g.StepInside(DoorPoint(RoomIndex), Vector2.down);
            Nearby=-1;
            RoomIndex=-1;
            SetCamera(player.position);
            g.SuppressInput();
            g.Save();
        }
        internal void Ride(int district)
        {
            var game=HarborGame.Instance;
            if(Inside || !game.Progress.Visited(district)) return;
            LeaveEncounter();
            RoomIndex=-1;
            game.Position(PostPoint(district)+Vector2.down*1.00f);
            HarborGame.RestoreStatus(false);
            Nearby=-1;
            SetCamera(player.position);
            game.SuppressInput();
            game.Save();
        }
    }
}
