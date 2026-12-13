using Cinemachine;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Cinderport
{
    // Scene markers may be moved in Unity. Coordinates below also serve the desktop preview.
    public sealed class HarborWorld : MonoBehaviour
    {
        public int area;
        public const int Ferry = 6;
        public HarborBoss Boss { get; private set; }
        public int Nearby { get; private set; } = -1;
        public Vector2 Spawn { get; private set; }
        public static readonly string[] Names = { "Cinderport", "West Kiln", "Tide Shrine" };
        public readonly Vector2[] Spots = new Vector2[7];
        readonly SpriteRenderer[] people = new SpriteRenderer[4];
        readonly SpriteRenderer[] gates = new SpriteRenderer[2];
        readonly SpriteRenderer[] lights = new SpriteRenderer[2];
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
            player = PlayerController.Instance.transform;
            view = Camera.main;
            if (area < 0)
            {
                // The ferry is beside the original starting path and never blocks it.
                Spots[Ferry] = new Vector2(-2.15f, -2.26f);
                HarborArt.Place(transform,"Ferry sign",HarborPaving.FerrySign(),Spots[Ferry]-Vector2.up*.43f,1,-1);
                boatBase = new Vector2(-9.36f,-.83f);
                boat = Prop(2,boatBase,1.54f,2);
                return;
            }
            // The forest camera carries a purple night light. Match the lit player
            // and equipment to the colors of the unlit backgrounds in this scene.
            foreach (var light in view.transform.root.GetComponentsInChildren<Light2D>())
            {
                if (light.lightType != Light2D.LightType.Global) continue;
                light.intensity = 1;
                light.color = area == 1 ? new Color(1, .87f, .8f) :
                    area == 2 ? new Color(.84f, .96f, 1) : Color.white;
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
            else BuildArena();
            SetCamera(Spawn);
        }

        Vector2 Mark(string name, float x, float y)
        {
            var marker = transform.Find(name);
            return marker ? (Vector2)marker.position : new Vector2(x,y);
        }

        void BuildTown()
        {
            Spawn = Mark("Arrival",0,0);
            HarborArt.Place(transform, "Quayside", HarborPaving.Town(), Vector2.zero, 1, -50);
            // Access to the water is restricted to the pier.
            Block(0, 6.2f, 30, 3);
            Block(-14.2f,0,2,20); Block(14.2f,0,2,20);
            Block(-7.9f,-6.68f,13.1f,4.2f); Block(7.9f,-6.68f,13.1f,4.2f);
            Block(0,-9.32f,30,2);
            var buildings = new [] {
                Mark("Harbor Office",0,3.1f), Mark("Smithy",-7.35f,3f),
                Mark("Apothecary",7.35f,3f), Mark("Lighthouse",10.15f,-3.95f)
            };
            float[] heights = { 4.85f, 4.15f, 4.05f, 3.45f };
            for (int i=0; i<4; i++)
            {
                Vector2 p = buildings[i];
                float h = heights[i];
                float w = h * HarborArt.House(i).bounds.size.x;
                Shadow(p, w*.97f, .68f);
                HarborArt.Place(transform, "House " + i, HarborArt.House(i), p, h, -17);
                Block(p.x, p.y + 1f, w*.86f, 1.92f);
            }
            for(int i=-6; i<=6; i++)
            {
                float x = i*2.25f;
                Prop(i%3==0?4:3,new Vector2(x,5.1f+(i%2)*.4f),3.4f+.34f*(i%3),-24);
                Prop(5,new Vector2(x+.3f,4.42f),1.15f,-21);
            }
            for(int s=-1;s<=1;s+=2)
            {
                for (int i=0;i<3;i++)
                {
                    var basePos = new Vector2(s*(10.1f+i*1.4f),2.5f+.5f*(i%2));
                    Prop(i==1?4:3,basePos,3.15f+i*.18f,-18);
                    Block(basePos.x,basePos.y+.5f,1.35f,1.3f);
                }
                Prop(5,new Vector2(s*4.05f,2f),1.06f);
                Prop(5,new Vector2(s*5.07f,2.42f),.76f);
                Prop(5,new Vector2(s*3.38f,-3.61f),.96f);
                Prop(5,new Vector2(s*4.35f,-3.7f),.72f);
                Lamp(s*2.7f,2.16f); Lamp(s*1.75f,-4.59f);
                Lamp(s*10.22f,1.22f);
                Prop(7, new Vector2(s*3f,-4.9f),.85f);
                Prop(2,new Vector2(s*6.45f,-8.3f),2.15f,-20);
            }
            Prop(4,new Vector2(-9.38f,-4.2f),2.9f);
            Prop(3,new Vector2(-11.6f,-4.5f),2.85f);
            Prop(7,new Vector2(-7.32f,-4.3f),1.29f);
            Block(-9.6f,-3.62f,5.65f,1.5f);
            Shadow(new Vector2(0,-2.78f),2.55f,.72f);
            Prop(8,new Vector2(0,-3.06f),2.38f);
            Block(0,-2.42f,2.18f,1.06f);
            Spots[0]=Mark("Mara",0,1.39f); Spots[1]=Mark("Bram",-7.35f,1.27f);
            Spots[2]=Mark("Sera",7.35f,1.27f); Spots[3]=Mark("Pip",6.68f,-3f);
            Spots[4]=Mark("Kiln Gate",-12,-.33f); Spots[5]=Mark("Shrine Gate",12,-.33f);
            Spots[Ferry]=Mark("Ferry",0,-7.28f);
            boatBase=Spots[Ferry]+new Vector2(0,-2.75f);
            boat=Prop(2,boatBase,2.36f,-16);
            for(int i=0;i<4;i++)
            {
                Shadow(Spots[i],.92f,.29f);
                people[i]=HarborArt.Place(transform,HarborLore.Name(i),HarborArt.Citizen(i),Spots[i],1,-4);
                Block(Spots[i].x,Spots[i].y+.26f,.56f,.49f);
            }
            for(int i=0;i<2;i++)
            {
                gates[i]=Prop(i,Spots[i+4],2.8f,-12);
                lights[i]=Glow(Spots[i+4]+Vector2.up*1.2f,4.3f,i==0?new Color(1,.4f,.08f,.6f):new Color(.05f,.9f,1f,.6f));
                Block(Spots[i+4].x,Spots[i+4].y+1.03f,2.17f,1.46f);
            }
            gameObject.AddComponent<HarborWeather>().Begin(0, new Rect(-16,-10,32,20));
        }

        void BuildArena()
        {
            Spawn = Mark("Arrival",-5,-1.2f);
            var bg = HarborArt.Place(transform,"Arena",HarborArt.Full(area == 1 ? "Kiln" : "Tide"),Vector2.zero,12,-50);
            bg.transform.localScale = new Vector3(12,12,1);
            var floor = area == 1 ? new Rect(-8.78f,-3.94f,17.56f,7.85f) : new Rect(-8.13f,-4.21f,16.26f,8);
            Block(floor.xMin-.5f,0,1,13); Block(floor.xMax+.5f,0,1,13);
            Block(0,floor.yMin-.5f,22,1); Block(0,floor.yMax+.5f,22,1);
            var boss = new GameObject(Names[area] + " guardian");
            boss.transform.SetParent(transform,false);
            boss.transform.position = Mark("Guardian",4.42f,1.07f);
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
        void Shadow(Vector2 pos,float w,float h)
        {
            var sr=HarborArt.Place(transform,"Shadow",BossArt.Ellipse,pos,1,-25);
            sr.color=new Color(.074f,.03f,.15f,.49f);
            sr.transform.localScale=new Vector3(w,h,1);
        }
        SpriteRenderer Glow(Vector2 p,float size,Color color)
        {
            var sr=HarborArt.Place(transform,"Light",BossArt.SoftDisc,p,size,-9);
            sr.color=color;
            return sr;
        }
        void Lamp(float x,float y)
        {
            Prop(6,new Vector2(x,y),1.56f);
            Glow(new Vector2(x,y+1.14f),2.94f,new Color(1,.74f,.31f,.53f));
        }

        void Update()
        {
            if(!player || area>0 || Time.timeScale==0) return;
            int nearest = -1;
            float best = 1.92f;
            for(int i = area < 0 ? Ferry : 0; i<=Ferry; i++)
            {
                float d = Vector2.Distance(player.position,Spots[i]);
                if(d < best) { best=d; nearest=i; }
            }
            Nearby = nearest;
            if(boat) boat.transform.localPosition = boatBase + Vector2.up * (Mathf.Sin(Time.time*2f)*.06f);
            if(area < 0) return;
            for(int i=0;i<4;i++)
            {
                bool greeting = i==nearest || Mathf.Repeat(Time.time + i*1.2f,4f) < .7f;
                people[i].sprite=HarborArt.Citizen(i,greeting);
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
            if(area>=0 && player && view && Time.timeScale>0) SetCamera(player.position);
        }
        void SetCamera(Vector2 p)
        {
            float aspect = view.aspect;
            Vector2 centre = Vector2.zero;
            if (area==0)
            {
                view.orthographicSize = Mathf.Max(6.2f,8f/aspect);
                centre = new Vector2(Mathf.Clamp(p.x,-6.3f,6.3f),Mathf.Clamp(p.y+1,-4.45f,2.9f));
                if(aspect > 2.25f) centre.x = 0;
            }
            else view.orthographicSize = Mathf.Max(6,10.67f/aspect);
            shake = Mathf.Max(0,shake-Time.deltaTime);
            if(shake>0 && HarborSettings.Shake) centre += Random.insideUnitCircle*shake*.56f;
            view.transform.position = new Vector3(centre.x,centre.y,-10);
        }
        void OnDestroy() { if (Current==this) Current=null; }
    }
}
