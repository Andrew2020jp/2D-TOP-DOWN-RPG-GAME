using System.Collections.Generic;
using Cinemachine;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Cinderport
{
    // Scene markers may be moved in Unity. Coordinates below also serve the desktop preview.
    public sealed partial class HarborWorld : MonoBehaviour
    {
        public int area;
        [SerializeField] Transform residents;
        public const int Ferry = 6;
        public HarborBoss Boss { get; private set; }
        public int Nearby { get; private set; } = -1;
        public Vector2 Spawn { get; private set; }
        internal Vector2 NorthTrail => Mark("North trail", 0, 7.35f);
        internal TheBeginning Yard { get; private set; }
        public static readonly string[] Names = { "Cinderport", "West Kiln", "Tide Shrine", "Ashen Causeway", "Saltwind Reach" };
        public readonly Vector2[] Spots = new Vector2[7];
        readonly SpriteRenderer[] people = new SpriteRenderer[4];
        readonly SpriteRenderer[] gates = new SpriteRenderer[2];
        readonly SpriteRenderer[] lights = new SpriteRenderer[2];
        readonly Dictionary<string, Transform> authored = new Dictionary<string, Transform>();
        readonly Sprite[] resting = new Sprite[4];
        readonly SpriteRenderer[] homeCompanions = new SpriteRenderer[HarborCompanions.Count];
        readonly SpriteRenderer[] homeCompanionShadows = new SpriteRenderer[HarborCompanions.Count];
        readonly GameObject[] homeCompanionBlocks = new GameObject[HarborCompanions.Count];
        readonly Vector2[] homeCompanionPoints = new Vector2[HarborCompanions.Count];
        bool built;
        Transform player;
        Camera view;
        SpriteRenderer boat;
        Vector2 boatBase;
        float shake;
        public static HarborWorld Current { get; private set; }
        public static int Index(string scene) => System.Array.IndexOf(Names, scene);

        public void Build(int zone)
        {
            Current = this;
            area = zone;
            PrepareSceneMarkers();
            built = true;
            player = PlayerController.Instance.transform;
            // The port camera also renders both secret rooms and all additive trials.
            view = area >= 0 && area <= 2 ? ArenaView.Watch(this) : Camera.main;
            if (area < 0)
            {
                Yard = GetComponentInChildren<TheBeginning>();
                if (Yard)
                {
                    Spawn = Yard.arrival.position;
                    return;
                }
                BuildField();
                var quest = HarborGame.Instance.Progress;
                if (field == HarborGame.Home || quest.NeedsChart && field == HarborPeople.Crossing)
                {
                    // Older builds can still include the original patrol in Lantern Wood.
                    // Only Eastwatch resumes encounters after the compass is repaired.
                    foreach (var enemy in FindObjectsOfType<EnemyAI>())
                        if (field == HarborGame.Home || enemy.transform.position.x < -2f ||
                            (enemy.transform.position.x < 3 && enemy.transform.position.y < 0))
                            enemy.gameObject.SetActive(false);
                }
                if (quest.NeedsChart && (field == HarborGame.Home || field == HarborPeople.Crossing))
                {
                    foreach (var light in FindObjectsOfType<Light2D>())
                    {
                        if (light.lightType != Light2D.LightType.Global) continue;
                        light.color = field == HarborGame.Home ? new Color(.79f,.87f,1) : new Color(1,.93f,.79f);
                        light.intensity = .86f;
                    }
                }
                AddLocals();
                BuildCompanions();
                return;
            }
            // The forest camera carries a purple night light. Match the lit player
            // and equipment to the colors of the unlit backgrounds in this scene.
            foreach (var light in view.transform.root.GetComponentsInChildren<Light2D>())
            {
                if (light.lightType != Light2D.LightType.Global) continue;
                light.intensity = 1;
                light.color = (area == 1 || area == 3) ? new Color(1, .87f, .8f) :
                    (area == 2 || area == 4) ? new Color(.84f, .96f, 1) : Color.white;
            }
            // The bounds for each harbor map replace the forest camera confiner.
            foreach (var shape in view.transform.root.GetComponentsInChildren<Collider2D>())
                shape.enabled = false;
            var brain = view.GetComponent<CinemachineBrain>();
            if (brain) brain.enabled = false;
            view.orthographic = true;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(.045f,.046f,.105f);
            view.transform.rotation = Quaternion.identity;
            if (area == 0) BuildTown();
            else if (area >= 3) BuildRoute();
            else BuildArena();
            if (!Boss)
            {
                AddLocals();
                BuildCompanions();
            }
            if (area==0) PortPlan.BakePaths();
            SetCamera(Spawn);
        }

        void PrepareSceneMarkers()
        {
            if (built) return;
            if (residents)
            {
                foreach (var npc in residents.GetComponentsInChildren<HarborResident>())
                    if (npc.Valid && npc.isActiveAndEnabled) folk[npc.Id] = npc.GetComponent<SpriteRenderer>();
            }
            foreach (Transform child in transform)
            {
                if (!child.gameObject.activeSelf) continue;
                // Only combat previews and generated street decorations have a
                // separate play-mode representation. Keep authored objects live.
                if (child.name == "Scene Preview")
                {
                    child.gameObject.SetActive(false);
                    continue;
                }
                if (child.name == "Waylights" || child.name == "Scenery")
                {
                    foreach (Transform item in child)
                        if (item.gameObject.activeSelf) authored[item.name] = item;
                    continue;
                }
                authored[child.name] = child;
            }
        }

        Vector2 Mark(string name, float x, float y) =>
            authored.TryGetValue(name, out var item) ? (Vector2)item.position : new Vector2(x, y);

        SpriteRenderer SceneArt(string name)
        {
            if (authored.TryGetValue(name, out var item) &&
                item.TryGetComponent(out SpriteRenderer renderer) && renderer.sprite) return renderer;
            return null;
        }

        void BuildArena()
        {
            Spawn = Mark("Arrival",-5,-1.2f);
            var ground=SceneArt("Arena Background");
            if (!ground) ground=HarborArt.Place(transform,"Arena",HarborArt.Full(area == 1 ? "Kiln" : "Tide"),Vector2.zero,12,-50);
            HarborCurrent.Over(ground,area==1 ? HarborCurrent.Surface.Kiln : HarborCurrent.Surface.Shrine);
            var floor = area == 1 ? new Rect(-8.78f,-3.94f,17.56f,7.85f) : new Rect(-8.13f,-4.21f,16.26f,8);
            Block(floor.xMin-.5f,0,1,13); Block(floor.xMax+.5f,0,1,13);
            Block(0,floor.yMin-.5f,22,1); Block(0,floor.yMax+.5f,22,1);
            var boss = new GameObject(Names[area] + " guardian");
            boss.transform.SetParent(transform,false);
            boss.transform.position = Mark("Guardian",4.42f,1.07f);
            var portrait=SceneArt("Guardian");
            if (portrait) portrait.enabled=false;
            Boss = boss.AddComponent<HarborBoss>();
            Boss.framesFaceRight = false;
            Boss.Begin(area-1,floor,HarborArt.Frames(area-1),()=>HarborGame.Instance.Victory(area-1));
            gameObject.AddComponent<HarborWeather>().Begin(area,floor);
        }

        void Block(float x,float y,float width,float height)
        {
            var box = gameObject.AddComponent<BoxCollider2D>();
            box.offset = new Vector2(x,y);
            box.size = new Vector2(width,height);
        }
        SpriteRenderer Prop(int id,Vector2 pos,float scale,int order=-10) =>
            HarborArt.Place(transform,"Quay prop "+id,HarborArt.Prop(id),pos,scale,order);
        SpriteRenderer Shadow(Vector2 pos,float w,float h)
        {
            var sr=HarborArt.Place(transform,"Shadow",BossArt.Ellipse,pos,1,-25);
            sr.color=new Color(.074f,.03f,.15f,.49f);
            sr.transform.localScale=new Vector3(w,h,1);
            return sr;
        }
        SpriteRenderer Glow(Vector2 p,float size,Color color)
        {
            var sr=HarborArt.Place(transform,"Light",BossArt.SoftDisc,p,size,-9);
            sr.color=color;
            return sr;
        }
        void Lamp(float x,float y)
        {
            Solidify(Prop(6,new Vector2(x,y),1.56f));
            Glow(new Vector2(x,y+1.14f),2.94f,new Color(1,.74f,.31f,.53f));
        }
        // Physical props block exactly where their picture is opaque. In the
        // port the walking directions learn the same outline.
        internal PolygonCollider2D Solidify(SpriteRenderer art)
        {
            if(!art || !art.sprite) return null;
            var shape=SpriteContour.Solid(art);
            if(built && area==0 && art.transform.position.x<100) SpriteContour.RegisterPath(shape);
            return shape;
        }

        void Update()
        {
            if(!player || Yard || area==1 || area==2 || Time.timeScale==0) return;
            int nearest = -1;
            float best = 1.92f;
            for(int i = area < 0 ? Ferry : 0; i<=(area >= 3 ? 3 : (HasFerry ? Ferry : -1)); i++)
            {
                float d = Vector2.Distance(player.position,Spots[i]);
                if(d < best) { best=d; nearest=i; }
            }
            UpdateLocals(ref best,ref nearest);
            UpdateLights();
            var lamp=NearestLight(true);
            if(lamp!=null && lamp.portal && Vector2.Distance(player.position,lamp.point)<best) nearest=lamp.action;
            Nearby = nearest;
            if(boat) boat.transform.position = boatBase + Vector2.up * (Mathf.Sin(Time.time*2f)*.06f);
            if(area < 0) return;
            if(area==0) UpdateTown();
            if(area >= 3) { UpdateRoute(); return; }
            int stage = HarborGame.Instance.Progress.stage;
            beacon.enabled = !HarborGame.Instance.Progress.sawStorm || stage >= HarborProgress.Complete;
            lighthouseTower.color=beacon.enabled ? Color.white : new Color(.53f,.64f,.77f);
            if (beacon.enabled)
                beacon.transform.localScale = Vector3.one * (4.1f + .5f * Mathf.Sin(Time.time * 1.3f));
            for(int i=0;i<4;i++)
            {
                if(!Inside) people[i].sortingOrder=StreetOrder(Spots[i]);
                bool greeting = i==nearest || Mathf.Repeat(Time.time + i*1.2f,4f) < .7f;
                people[i].sprite=greeting ? HarborArt.Citizen(i,true) : resting[i];
                people[i].flipX = player.position.x < Spots[i].x;
            }
            for(int i=0;i<2;i++)
            {
                bool open=HarborGame.Instance.Progress.CanEnter(i);
                gates[i].color=open ? Color.white : new Color(.42f,.43f,.55f);
                lights[i].enabled=open;
                lights[i].transform.localScale = Vector3.one*(4.3f+.3f*Mathf.Sin(Time.time*3f));
            }
        }

        public void Jolt() { if(area>=0 && HarborSettings.Shake) shake = .16f; }
        void LateUpdate()
        {
            if (soloBody && player) UpdateSolo();
            if(area>=0 && player && view && Time.timeScale>0) SetCamera(player.position);
        }
        internal void RestoreView(Camera camera)
        {
            view = camera;
            var brain = view.GetComponent<CinemachineBrain>();
            if (brain) brain.enabled = false;
            view.orthographic = true;
            view.transform.rotation = Quaternion.identity;
            SetCamera(player.position);
        }

        void SetCamera(Vector2 p)
        {
            float aspect = view.aspect;
            Vector2 centre = Vector2.zero;
            if (area==0)
            {
                view.orthographicSize = Mathf.Max(6.2f,8f/aspect);
                centre = p + Vector2.up*.78f;
                if (Inside)
                {
                    view.orthographicSize=Mathf.Max(5.8f,9.35f/aspect);
                    centre=InDepth && Maze!=null ? p : RoomCentre(RoomIndex);
                    if(AtAtoll && sentinel && sentinel.IsBellmaw)
                    {
                        // Frame the entire quay and the offshore lane between the HUD bars.
                        centre+=interior.walkArea.center;
                        view.orthographicSize=WatchViewSize(centre,interior.terrain.bounds,aspect,sentinel.WatchPullback);
                    }
                    else if(AtSea) centre+=new Vector2(Mathf.Clamp(p.x-centre.x,-12,12),Mathf.Clamp(p.y,-8,8));
                    if(InsideHidden) centre=HiddenCentre;
                    else if(InFrontier)
                    {
                        float dx=Mathf.Max(0,Wild.Width-view.orthographicSize*aspect);
                        float dy=Mathf.Max(0,Wild.Height-view.orthographicSize);
                        centre+=new Vector2(Mathf.Clamp(p.x-centre.x,-dx,dx),Mathf.Clamp(p.y,-dy,dy));
                    }
                }
                else
                {
                    float limit=Mathf.Max(0,75-view.orthographicSize*aspect);
                    centre.x=Mathf.Clamp(p.x,-limit,limit);
                    centre.y=Mathf.Clamp(centre.y,-35,35);
                }
            }
            else if (area >= 3)
            {
                view.orthographicSize = Mathf.Max(6.5f, 8.4f / aspect);
                float limit = Mathf.Max(0, 23.4f - view.orthographicSize * aspect);
                centre = new Vector2(Mathf.Clamp(p.x, -limit, limit), p.y * .76f);
            }
            else view.orthographicSize = Mathf.Max(6,10.67f/aspect);
            shake = Mathf.Max(0,shake-Time.deltaTime);
            if(shake>0 && HarborSettings.Shake) centre += Random.insideUnitCircle*shake*.56f;
            view.transform.position = new Vector3(centre.x,centre.y,-10);
        }
        void BuildCompanions()
        {
            string sceneName = area < 0 ? field : Names[area];
            var heroSprite = player ? player.GetComponent<SpriteRenderer>() : null;
            for (int id = 0; id < HarborCompanions.Count; id++)
            {
                if (!HarborCompanions.HomeInScene(id, sceneName)) continue;
                var profile = HarborCompanions.All[id];
                var sr = SceneArt("Companion " + profile.key);
                if (!sr)
                {
                    var frames = HarborParty.LoadFrames(id);
                    if (frames == null || frames.Length == 0 || !frames[0]) continue;
                    sr = HarborArt.Place(transform, "Companion " + profile.key, frames[0],
                        new Vector2(profile.defaultX, profile.defaultY), 1, profile.order);
                }
                if (heroSprite && heroSprite.sharedMaterial)
                    sr.sharedMaterial = heroSprite.sharedMaterial;
                homeCompanions[id] = sr;
                Vector2 pt = sr.transform.position;
                homeCompanionPoints[id] = pt;
                var shadow = HarborArt.Place(transform, "Companion Shadow " + profile.key, BossArt.Ellipse,
                    pt, 1, area < 0 ? 0 : -25);
                shadow.color = new Color(.07f, .04f, .16f, .5f);
                shadow.transform.localScale = new Vector3(.84f, .24f, 1);
                homeCompanionShadows[id] = shadow;

                // Solid non-trigger foot collider matching HarborResident so home companions are physical bodies.
                var blocker = new GameObject("Companion Block " + profile.key) { layer = gameObject.layer };
                blocker.transform.SetParent(transform, false);
                blocker.transform.position = new Vector3(pt.x, pt.y, 0);
                var box = blocker.AddComponent<BoxCollider2D>();
                box.offset = new Vector2(0, .24f);
                box.size = new Vector2(.52f, .44f);
                var body = blocker.AddComponent<HarborCompanionBody>();
                body.companionId = id;
                body.following = false;
                homeCompanionBlocks[id] = blocker;
                if (area == 0 && pt.x < 100f)
                    PortPlan.Obstacle(new Rect(pt.x - .26f, pt.y + .02f, .52f, .44f));
            }
            RefreshCompanions();
        }

        internal void RefreshCompanions()
        {
            var p = HarborGame.Instance ? HarborGame.Instance.Progress : null;
            for (int id = 0; id < HarborCompanions.Count; id++)
            {
                if (!homeCompanions[id]) continue;
                bool show = p == null || !p.Following(id);
                homeCompanions[id].gameObject.SetActive(show);
                if (homeCompanionShadows[id]) homeCompanionShadows[id].gameObject.SetActive(show);
                if (homeCompanionBlocks[id]) homeCompanionBlocks[id].SetActive(show);
            }
        }

        internal Vector2 CompanionPoint(int id) => homeCompanionPoints[id];
        internal bool HasHomeCompanion(int id) => (uint)id < HarborCompanions.Count && homeCompanions[id];

        int ResidentDrawOrder(Vector2 foot)
        {
            if (area == 0 && !Inside && foot.x < 100) return StreetOrder(foot);
            return player.position.y < foot.y + .38f ? -1 : 2;
        }

        void UpdateCompanions(ref float best, ref int nearest, ref float speakerRange, ref int speaker)
        {
            for (int id = 0; id < HarborCompanions.Count; id++)
            {
                var sr = homeCompanions[id];
                if (!sr || !sr.gameObject.activeSelf) continue;
                var profile = HarborCompanions.All[id];
                if (area == 0)
                {
                    if ((profile.indoorRoom >= 0) != Inside) continue;
                    if (Inside && profile.indoorRoom != RoomIndex) continue;
                }
                Vector2 p = homeCompanionPoints[id];
                float d = Vector2.Distance(player.position, p + Vector2.up * .22f);
                if (d < best) { best = d; nearest = HarborCompanions.ActionBase + id; }
                if (d < speakerRange) { speakerRange = d; speaker = HarborCompanions.ActionBase + id; }
                sr.flipX = player.position.x < p.x;
                sr.sortingOrder=ResidentDrawOrder(p);
            }
        }

        void OnDestroy() { ClearFrontier(); ClearDepth(true); if (Current==this) Current=null; }
    }
}
