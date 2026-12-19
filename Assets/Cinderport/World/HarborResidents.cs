using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Cinderport
{
    public sealed partial class HarborWorld
    {
        readonly Transform[] feet = new Transform[HarborProgress.FolkCount];
        readonly SpriteRenderer[] folk = new SpriteRenderer[HarborProgress.FolkCount];
        readonly HarborPatrol[] patrols = new HarborPatrol[HarborProgress.FolkCount];
        readonly HarborNpcAnimator[] poses = new HarborNpcAnimator[HarborProgress.FolkCount];
        // Temporary residents own their feet so closing a stall or leaving a room
        // disables the collider together with the actor. Offsets scale with the sprite.
        static BoxCollider2D ResidentFeet(SpriteRenderer actor, bool moving=false)
        {
            var box=actor.gameObject.AddComponent<BoxCollider2D>();
            box.offset=FolkBlockOffset;
            box.size=FolkBlockSize;
            if(moving)
            {
                var body=actor.gameObject.AddComponent<Rigidbody2D>();
                body.bodyType=RigidbodyType2D.Kinematic;
                body.freezeRotation=true;
            }
            return box;
        }

        static readonly Vector2 FolkBlockOffset = new Vector2(0, .26f);
        static readonly Vector2 FolkBlockSize = new Vector2(.56f, .49f);
        readonly Dictionary<string,Vector2> exits = new Dictionary<string,Vector2>();
        public readonly List<int> Locals = new List<int>();
        public bool HasFerry { get; private set; }
        internal Vector2 FerryArrival => Mark("Ferry Arrival", Spots[Ferry].x + 1.18f, Spots[Ferry].y);
        public Vector2 LocalPoint(int id) => feet[id] ? feet[id].position : folk[id].transform.position;
        SpriteRenderer beacon, guide, sigil;
        string field;
        Vector2 randomExit;
        bool hasRandom;

        // Read the same exit locations used by navigation. Never displace an interaction prompt.
        internal string RoadAhead()
        {
            if (area >= 0 || Yard || !player) return null;
            Vector2 here = player.position;
            float nearest = 3.25f;
            string road = null;
            foreach (var gate in exits)
            {
                float distance = Vector2.Distance(here,gate.Value);
                if (distance >= nearest) continue;
                nearest = distance;
                road = gate.Key;
            }
            if (hasRandom && Vector2.Distance(here,randomExit) < nearest) return "Hedge maze   /   Path to Lantern Bridge";
            if (road == null) return null;
            if (HarborPlaces.IsWaylightRoute(field,road)) return "Waylight   /   " + road;
            if (field == HarborPlaces.LanternBridge && road == HarborPlaces.Eastwatch ||
                field == HarborPlaces.SlimeKingsHall && road == HarborGame.Home)
                return "Shortcut   /   " + road;
            return "Path to " + road;
        }

        void BuildField()
        {
            field = HarborPlaces.Name(SceneManager.GetActiveScene().name);
            foreach (var trigger in FindObjectsOfType<AreaExit>())
            {
                var box = trigger.GetComponent<Collider2D>();
                if (box && !string.IsNullOrEmpty(trigger.Destination) &&
                    HarborPlaces.CanLoad(trigger.Destination))
                    exits[trigger.Destination] = Approach(field,trigger.Destination,box.bounds.center);
            }
            var maze = FindObjectOfType<ToRandomScene>();
            if (maze && maze.TryGetComponent(out Collider2D c))
            {
                randomExit = c.bounds.center;
                hasRandom = true;
            }
            switch (field)
            {
                case HarborGame.Home:
                    Spots[Ferry] = Mark("Ferry", -2.15f, -2.26f);
                    boatBase = Mark("Ferry Boat", -9.36f, -.83f);
                    boat = SceneArt("Ferry Boat") ?? Prop(2,boatBase,1.54f,2);
                    break;
                case HarborPeople.Crossing: Spots[Ferry] = Mark("Ferry", 8.55f, 5.14f); break;
                case HarborPeople.Ruins: Spots[Ferry] = Mark("Ferry", 6.03f, -.85f); break;
                case HarborPeople.House: Spots[Ferry] = Mark("Ferry", 7.6f, -5.26f); break;
                case HarborPlaces.OldCrossing: Spots[Ferry] = Mark("Ferry", -9.33f, -5.34f); break;
                default: return;
            }
            HasFerry = true;
            var sign=SceneArt("Ferry");
            if (!sign) sign=HarborArt.Place(transform,"Ferry sign",HarborPaving.FerrySign(),Spots[Ferry]-Vector2.up*.43f,1,0);
            // Draw above the original road tiles but behind the hero.
            sign.transform.localPosition+=Vector3.forward*.58f;
            Solidify(sign);
            Glow(Spots[Ferry],2.15f,new Color(.25f,.9f,.97f,.47f)).sortingOrder = -1;
        }

        // The house trigger sits inside the facade, behind solid side walls.
        // Both maps guide to the open doorstep on the south side.
        internal static Vector2 Approach(string from, string to, Vector2 trigger)
        {
            if (from == HarborPeople.Yard && to == HarborPeople.House)
                return new Vector2(trigger.x,1.53f);
            return trigger;
        }

        void AddRoadScouts()
        {
            // One of two patrols per visit. Leave the main road and arrivals clear.
            bool alternate=Random.value<.5f;
            void Scout(int type,float x,float y)
            {
                Vector2 at=new Vector2(x,y);
                foreach(var hit in Physics2D.OverlapCircleAll(at,.55f))
                    if(hit.gameObject.layer!=3 && !hit.isTrigger) return;
                var obj=new GameObject("Wandering spirit");
                obj.transform.SetParent(transform,false);
                obj.AddComponent<WayfarerEnemy>().Begin(type,at,player,true);
            }
            if(field==HarborPeople.Ruins)
            {
                Scout(2,alternate?-7:-5,1);
                Scout(3,alternate?5:8,1);
            }
            else if(field==HarborPeople.Yard)
            {
                Scout(2,alternate?-6:-4,-2);
                Scout(3,alternate?7:9,3);
                Scout(2,alternate?1:3,-4);
            }
            else if(field==HarborPlaces.LanternBridge) Scout(2,.5f,alternate?1:-1);
        }

        void AddLocals()
        {
#if CINDERPORT_DESKTOP_PREVIEW
            string scene = area < 0 ? field : Names[area];
#endif
            for (int i=0;i<HarborPeople.All.Length;i++)
            {
#if CINDERPORT_DESKTOP_PREVIEW
                // The archived player predates the authored NPCs hierarchy.
                var resident = HarborPeople.All[i];
                if (!residents && (resident.scene == scene || (i == 7 && scene == HarborPlaces.ThornMaze)))
                    folk[i] = HarborArt.Place(transform,resident.name,HarborArt.Resident(i),resident.point,1,area < 0 ? 2 : -5);
#endif
                if (!folk[i]) continue;
                Vector2 p = PrepareResidentSpace(i, LocalPoint(i));
                Locals.Add(i);
                var marker=folk[i].GetComponent<HarborResident>();
                var shadow = HarborArt.Place(transform,"Footprint",BossArt.Ellipse,p,1,area < 0 ? -2 : -25);
                feet[i] = shadow.transform;
                shadow.color = new Color(.07f,.04f,.16f,.52f);
                shadow.transform.localScale = new Vector3(.88f,.25f,1);
                // Keep physics on a separate body. Poses only affect the art.
                var blocker = new GameObject("Resident block " + i) { layer = gameObject.layer };
                blocker.transform.SetParent(transform, false);
                blocker.transform.position = new Vector3(p.x, p.y, 0);
                var box = blocker.AddComponent<BoxCollider2D>();
                box.offset = FolkBlockOffset;
                box.size = FolkBlockSize;
                if (area == 0 && p.x < 100 && (CanStroll(i) || marker && marker.Patrol?.Length > 0))
                {
                    var mover = blocker.AddComponent<Rigidbody2D>();
                    mover.bodyType = RigidbodyType2D.Kinematic;
                    mover.gravityScale = 0;
                    mover.freezeRotation = true;
                    patrols[i] = new HarborPatrol(i,box,marker ? marker.Patrol : null,canopies);
                }
                else if (area == 0 && p.x < 100f)
                {
                    PortPlan.Obstacle(new Rect(
                        p.x - FolkBlockSize.x * .5f,
                        p.y + FolkBlockOffset.y - FolkBlockSize.y * .5f,
                        FolkBlockSize.x, FolkBlockSize.y));
                }
                HarborGaze.Wear(folk[i],i);
                poses[i]=folk[i].gameObject.AddComponent<HarborNpcAnimator>();
                poses[i].Bind(i,folk[i],feet[i],marker ? marker.WalkFrames : null);
            }
            BuildLights();
            BuildInland();
            AddDiscoveries();
            if(field==HarborPeople.House) BuildWorkshop();
            BuildForage();
            BuildCampfire();
            BuildRebirth();
            BuildBriarTrail();
            BuildWishLights();
            BuildRoadEvent();
            BuildSeasons();
            BuildCrossings();
            if(area==0) { BuildExpeditions(); BuildHarborEvents(); BuildTownLife(); }
            if (area<0) AddRoadScouts();
            guide = HarborArt.Place(transform,"Destination",BossArt.Square,Vector2.zero,.17f,15);
            guide.color = new Color(1,.82f,.35f);
            guide.transform.localRotation = Quaternion.Euler(0,0,45);
            sigil = HarborArt.Place(transform,"Destination border",BossArt.Square,Vector2.zero,.27f,14);
            sigil.color = new Color(.15f,.09f,.19f);
            sigil.transform.localRotation = guide.transform.localRotation;
        }

        // Briar Hollow's entrance is a one-tile corridor; carve a single hedge tile
        // above Coral's spot so her solid body never seals off the tunnel.
        Vector2 PrepareResidentSpace(int id, Vector2 p)
        {
            if (area >= 0 || field != HarborPlaces.BriarHollow || id != 18) return p;
            if ((p - new Vector2(-15.5f, -5.5f)).sqrMagnitude > .36f &&
                (p - new Vector2(-15.5f, -4.85f)).sqrMagnitude > .36f) return p;
            var cell = new Vector3Int(-16, -5, 0);
            foreach (var map in FindObjectsOfType<Tilemap>())
            {
                if (!map.TryGetComponent(out TilemapCollider2D col) || col.isTrigger || !col.enabled) continue;
                if (!map.HasTile(cell)) continue;
                map.SetTile(cell, null);
                col.ProcessTilemapChanges();
            }
            var alcove = new Vector2(-15.5f, -4.85f);
            var t = folk[id].transform;
            t.position = new Vector3(alcove.x, alcove.y, t.position.z);
            return alcove;
        }

        void UpdateLocals(ref float best, ref int nearest)
        {
            float range = 3.25f;
            int speaker = -1;
            if (area==0 && !Inside)
                for (int i=0;i<4;i++)
                {
                    float d=Vector2.Distance(player.position,Spots[i]);
                    if (d<range) { range=d; speaker=i; }
                }
            foreach (int id in Locals)
            {
                var route=patrols[id];
                Vector2 p=route!=null ? route.Foot : LocalPoint(id);
                float d=Vector2.Distance(player.position,p+Vector2.up*.22f);
                if (d < best) { best = d; nearest = HarborPeople.First+id; }
                if (d < range) { range=d; speaker=HarborPeople.First+id; }
                bool close=d<=1.92f;
                bool left=route==null || close ? player.position.x<p.x : route.LooksLeft;
                if (area < 0) folk[id].sortingOrder = player.position.y < p.y + .38f ? -1 : 2;
                else if (area==0 && !Inside && p.x<100) folk[id].sortingOrder=StreetOrder(p);
                poses[id].Pose(p,left,close);
                if (folk[id].TryGetComponent(out UnityEngine.Rendering.SortingGroup group))
                    group.sortingOrder=folk[id].sortingOrder;
            }
            if(visitors!=null) WorkshopTick(ref best,ref nearest);
            UpdateCompanions(ref best, ref nearest, ref range, ref speaker);
            if (treasure)
            {
                treasure.Sort(player.position.y);
                float d = Vector2.Distance(player.position, treasure.Centre);
                if (d < best && !treasure.Opened) { best = d; nearest = Treasure; }
            }
            if (dummy)
            {
                float d = Vector2.Distance(player.position,dummy.transform.position);
                if (d < best) { best = d; nearest = Practice; }
            }
            if (area==0) CheckTown(ref best,ref nearest);
            UpdateInland(ref best,ref nearest);
            UpdateForage(ref best,ref nearest);
            CheckCampfire(ref best,ref nearest);
            CheckBriarTrail(ref best,ref nearest);
            CheckWishLights(ref best,ref nearest);
            UpdateRebirth(ref best,ref nearest);
            UpdateSeasons(ref best,ref nearest);
            UpdateCrossings(ref best,ref nearest);
            HarborCampWorld.CheckSite(player.position,ref best,ref nearest);
            if(echo) TickEcho(ref best,ref nearest);
            if(roadEvent>=0) TickRoadEvent(ref best,ref nearest);
            if(area==0) { UpdateExpeditions(ref best,ref nearest); CheckDepth(ref best,ref nearest); UpdateFrontier(ref best,ref nearest); CheckHarborEvents(ref best,ref nearest); }
            if(AtSea) CheckCoast(ref best,ref nearest);
            if(area==0) TickTownLife();
            if(RoomBoss) nearest=-1;
            bool show = GuideTarget(out Vector2 goal,out _) && HarborSettings.ShowHints;
            if (ShowSpeaker(speaker,show,goal)) show=false;
            guide.enabled = sigil.enabled = show;
            if (show)
            {
                float lift = area < 0 && exits.ContainsValue(goal) ? .55f : area >= 3 ? 1.92f : 1.6f;
                if (area==0 && goal==Spots[0]) lift=1.85f;
                guide.transform.position = sigil.transform.position = goal + Vector2.up*(lift + .1f*Mathf.Sin(Time.time*3.4f));
            }
        }

        bool Sign(out Vector2 pos, out string name)
        {
            pos=Spots[Ferry]; name="Ferry";
            return HasFerry;
        }
        bool GuideExit(string destination, out Vector2 pos, out string name)
        {
            name=HarborPlaces.Name(destination);
            if (exits.TryGetValue(destination,out pos)) return true;
            if (hasRandom && destination == HarborPlaces.IvyMaze) { pos=randomExit; return true; }
            return false;
        }

        // Outside, route to the building. Once inside, use the actual authored stone.
        internal bool FriendTarget(out Vector2 point,out string label)
        {
            point=default; label=null;
            var p=HarborGame.Instance.Progress;
            int id=p.trackedFriend-1;
            if(!p.Introduced(id) || p.Recruited(id) || InDepth || AtSea || InFrontier) return false;
            var who=HarborCompanions.All[id];
            bool trial=p.InvitedToTrial(id) && !p.WonDepth(id);
            bool across=!trial && id==HarborCompanions.Kael;
            label=trial ? HarborDepths.Names[id] : who.name;
            if(area<0)
            {
                if(field!=HarborPeople.Crossing) return false;
                point=across ? CompanionPoint(id) : Spots[Ferry];
                if(!across) label="Ferry to Cinderport";
                return true;
            }
            if(area!=0) return false;
            int room=trial ? DepthRooms[id] : who.indoorRoom;
            if(Inside && RoomIndex!=room) { point=RoomExit; label="Exit south"; }
            else if(across) { point=Spots[Ferry]; label="Ferry to Eastwatch"; }
            else if(room>=0 && !Inside) { point=DoorPoint(room); label=RoomNames[room]; }
            else if(trial && interior) point=interior.sites[0].position;
            else point=CompanionPoint(id);
            return true;
        }

        public bool GuideTarget(out Vector2 position, out string label)
        {
            var p = HarborGame.Instance.Progress;
            if (area == 0)
            {
                if(AtAtoll && !RoomBoss)
                {
                    int site=p.bellmawFreed ? Boarding : !p.pilotMet ? PilotSite :
                        p.PoolOpen ? North : p.WinchFree(West) ? East : p.WinchFree(East) ? West :
                        player.position.x<RoomCentre(RoomIndex).x ? West : East;
                    position=CoastTarget(site); label=AtollLabel(site); return true;
                }
                if(RoomBoss || AtSea || InDepth || InFrontier || (AtLastFerry && HarborGame.Instance.Interface.ShowingFarewell)) { position=default;label=null;return false; }
                if(AtLastFerry && lastFerry && lastFerry.HasBlade)
                {
                    position=lastFerry.Hilt; label="Oathblade"; return true;
                }
                if(Inside && FriendTarget(out position,out label)) return true;
                if(Inside && ChronicleTarget(out position,out label)) return true;
                var beat=HarborTales.Current(p);
                if(Inside && beat!=null && !FightingGuardian) return TaleTarget(beat,out position,out label);
                if (Inside) { position=RoomExit; label="Door"; return true; }
                if(HarborGame.Instance.Interface.PinnedTownPoint(this,out Vector2 pin,out label))
                {
                    position=PortPlan.Waypoint(TownPosition,pin);
                    return true;
                }
                if(FriendTarget(out position,out label)) { position=PortPlan.Waypoint(TownPosition,position);return true; }
                if(beat!=null && !FightingGuardian) return TaleTarget(beat,out position,out label);
                if(ChronicleTarget(out position,out label)) {position=PortPlan.Waypoint(TownPosition,position);return true;}
                if(p.OnWatch)
                {
                    position=PortPlan.Waypoint(TownPosition,EventSites[0]);
                    label="Shipyard";
                    return true;
                }
                int goal = p.NeedsPip ? 3 : p.NeedsLens ? Ferry : p.stage==1 ? 4 : p.stage==2 ? 5 :
                    p.stage==HarborProgress.Inland && !p.AllInlandCleared ? Ferry : 0;
                position=PortPlan.Waypoint(TownPosition,Spots[goal]); label=goal==0 ? "Mara" : goal==3 ? "Pip" : goal==Ferry ? "Ferry" : goal==4 ? "West gate" : "East gate";
                return p.stage!=HarborProgress.Legend || p.WatchOffer;
            }
            if (area >= 3)
            {
                int goal=RouteMask==0 ? 1 : RouteMask==1 ? 2 : 3;
                position=Spots[goal]; label=goal==1?"Seal I":goal==2?"Seal II":"Boss Gate";
                return true;
            }
            var bag = HarborGame.Instance.Bag;
            int kind = p.NeedsSupplies && field == HarborGame.Home ? (bag.wood < 2 ? 0 : bag.herbs < 1 ? 1 : -1) :
                p.NeedsChart && p.letter && field == HarborPeople.Crossing && bag.ore < 2 ? 2 : -1;
            if (kind >= 0 && ResourcePoint(kind,out position))
            {
                label = SupplyNames[kind];
                return true;
            }
            int who = p.NeedsSupplies ? HarborProgress.Orin : p.NeedsLetter ? HarborProgress.Linn : p.NeedsChart ? HarborProgress.Nessa :
                p.NeedsLens ? HarborProgress.Fen : -1;
            if (who >= 0 && folk[who])
            {
                position=LocalPoint(who); label=HarborPeople.Name(who); return true;
            }
            if (p.NeedsLetter && field == HarborPeople.Crossing)
                return GuideExit(HarborGame.Home,out position,out label);
            if (p.NeedsChart && field == HarborGame.Home)
                return GuideExit(HarborPeople.Crossing,out position,out label);
            if (p.NeedsLens && field == HarborPeople.Ruins)
                return GuideExit(HarborPeople.Yard,out position,out label);
            if(FriendTarget(out position,out label)) return true;
            if(p.stage==HarborProgress.Inland)
            {
                string next=HarborPlaces.RelicExit(field,p);
                if(next==HarborPlaces.OldCrossing && hasCrossingPortal)
                { position=crossingPortalPoint; label=next; return true; }
                if(next==null) return Sign(out position,out label);
                if(next==HarborPlaces.BriarKeep && GuideBriarTrail(out position,out label)) return true;
                bool found=GuideExit(next,out position,out label);
                if(next==HarborPlaces.IvyMaze) label="Hedge maze";
                return found;
            }
            if (p.stage>=HarborProgress.Legend)
            {
                int recipient=HarborPeople.MailHere(field,p);
                if (recipient<0 || !folk[recipient]) { position=default; label=""; return false; }
                position=LocalPoint(recipient);
                label=HarborPeople.Name(recipient);
                return true;
            }
            if (HasFerry && !p.NeedsChart) return Sign(out position,out label);
            switch (field)
            {
                case HarborPlaces.WaystoneHall: return GuideExit(p.NeedsLens ? HarborPeople.Ruins : HarborGame.Home,out position,out label);
                case HarborPeople.Yard: return GuideExit(p.NeedsChart?HarborPeople.Ruins:HarborPeople.House,out position,out label);
                case HarborPeople.House: return GuideExit(HarborPeople.Yard,out position,out label);
                case HarborPeople.Ruins: return GuideExit(HarborGame.Home,out position,out label);
                default: return GuideExit(HarborPeople.Crossing,out position,out label);
            }
        }
    }
}
