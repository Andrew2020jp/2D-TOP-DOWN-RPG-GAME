using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using System.Linq;
#endif

namespace Cinderport
{
    // The old knight atlas lives outside Resources. Keep the exact imported sprite
    // slices on the arena so the player loads them only during this encounter.
    public sealed class FerryStage : MonoBehaviour
    {
        public Sprite[] idle, attack;
        public bool Valid => idle!=null && idle.Length==8 && System.Array.TrueForAll(idle,s=>s) &&
            attack!=null && attack.Length==17 && System.Array.TrueForAll(attack,s=>s);
        // Native density is shared by the idle strip, attack strip and motion atlas.
        public const int PixelsPerUnit=16;
        public const float Scale=.54f;
        internal const float PixelSize=Scale/PixelsPerUnit;
        ExplorationStage stage;
        readonly SpriteRenderer[] posts=new SpriteRenderer[4];
        float darkness;
        internal float Eclipse { get; set; }
        bool night;

        internal void Dim(bool dark) => night=dark;

        Transform blade;
        SpriteRenderer glimmer;
        internal Vector2 Hilt => blade.position;
        internal bool HasBlade => blade && blade.gameObject.activeSelf;

        // Match the knight's final pose in world space. This layer belongs to
        // the landing so the sword outlives the rig and the victory screen.
        internal void Plant(Vector2 origin,bool left)
        {
            KnightMotion.Prepare(this);
            var offset=KnightMotion.Hilt(left);
            blade=new GameObject("Oathblade").transform;
            blade.SetParent(transform,false);
            blade.position=origin+offset;
            blade.gameObject.SetActive(false);
            var steel=HarborArt.Place(blade,"Steel",KnightMotion.PlantedBlade,-offset,Scale,-4);
            steel.flipX=left;
            var water=HarborArt.Place(blade,"Reflection",steel.sprite,-offset+Vector2.down*1.93f,Scale,-35);
            water.transform.localScale=new Vector3(Scale,Scale*.56f,1);
            water.flipY=true;
            water.flipX=left;
            water.color=new Color(.48f,.82f,1,.42f);
            glimmer=HarborArt.Place(blade,"Hilt light",BossArt.SoftDisc,Vector2.zero,1.12f,-6);
        }

        internal void RevealBlade() => blade.gameObject.SetActive(true);

        internal void LiftBlade()
        {
            BossArt.Burst(transform,Hilt,new Color(.48f,.86f,1),Color.white,
                HarborSettings.Flashes?12:5,.6f,2,.04f,.09f,.4f);
            Destroy(blade.gameObject);
            blade=null;
        }

        void Update()
        {
            if(HasBlade) glimmer.color=new Color(.45f,.81f,1,.38f+.1f*Mathf.Sin(Time.time*3));
            // The last light cue runs while the victory sequence blocks controls.
            if(HarborGame.Blocked && (night || darkness<=0)) return;
            if(!stage)
            {
                stage=GetComponent<ExplorationStage>();
                for(int i=0;i<posts.Length;i++) posts[i]=stage.lamps[i].transform.parent.GetComponent<SpriteRenderer>();
            }
            darkness=Mathf.MoveTowards(darkness,night?1:0,Time.deltaTime*1.45f);
            stage.terrain.color=Color.Lerp(Color.white,new Color(.48f,.6f,.84f),darkness) *
                Color.Lerp(Color.white,new Color(.40f,.44f,.68f),Eclipse);
            for(int i=0;i<stage.lamps.Length;i++)
            {
                float light=1-Mathf.Clamp01(darkness*2.5f-.5f*i);
                var lamp=stage.lamps[i];
                lamp.color=new Color(1,.66f,.23f,light*(.69f+.055f*Mathf.Sin(i+Time.time*5)));
                if(posts[i]) posts[i].color=Color.Lerp(new Color(.2f,.3f,.51f),Color.white,light);
            }
        }
    }

    public sealed partial class HarborWorld
    {
        const int FerryRoom=18;
        internal const int CandleBoat=1127, TakeBlade=1128;
        FerryStage lastFerry;
        internal bool NearBlade => AtLastFerry && lastFerry && lastFerry.HasBlade &&
            Vector2.Distance(player.position,lastFerry.Hilt)<1.48f;
        internal void LiftBlade()
        {
            lastFerry.LiftBlade();
            Nearby=-1;
        }
        internal const string KnightTitle="Oathbound Knight";
        internal bool AtLastFerry => Inside && RoomIndex==FerryRoom;
        static Sprite paperArt;
        SpriteRenderer paperBoat;

        void PlacePaperBoat()
        {
            if(!paperArt) paperArt=SeasonArt.Paint("Paper boat",new[]{
                "........a........",".......aba.......","........b........",".......ccc.......",
                "...c...cdc...c...",".ccc...cdc...ccc.","..ccceaacaacdcc..","...cccdddddddc...",
                "....ccecccddc....",".....ccccccc.....","...ee.......ee...","......eeeee......"
            },"abcde",new Color32[]{
                new Color32(255,139,51,255),new Color32(255,244,148,255),new Color32(255,233,184,255),
                new Color32(214,148,87,255),new Color32(122,218,243,255)},.5f);
            bool home=HarborGame.Instance.Progress.knightFreed;
            paperBoat=HarborArt.Place(transform,"Candle boat",paperArt,Spots[Ferry]+new Vector2(-.85f,-1.19f),1.12f,3);
            var glow=Glow(paperBoat.transform.localPosition,2.1f,home ? new Color(.42f,.8f,1,.32f) : new Color(1,.68f,.2f,.64f));
            glow.sortingOrder=2;
            var rim=HarborArt.Place(transform,"Candle pool",BossArt.FineRing,paperBoat.transform.localPosition+Vector3.down*.28f,1,1);
            rim.transform.localScale=new Vector3(1.43f,.41f,1);
            rim.color=new Color(.54f,.91f,1,.59f);
            if(home) paperBoat.color=new Color(.59f,.78f,1);
        }

        internal void EnterLastFerry()
        {
            OpenStage(ExplorationStage.Knight,map=>{
                var game=HarborGame.Instance;
                RoomIndex=FerryRoom;
                map.transform.position=RoomCentre(FerryRoom);
                map.arrival.gameObject.SetActive(false);
                map.sites[0].gameObject.SetActive(false);
                map.gameObject.SetActive(true);
                if (game.Progress.knightFreed) game.StepInside(map.arrival.position,Vector2.up);
                else game.Position(map.arrival.position);
                SetCamera(player.position);
                Nearby=-1;
                lastFerry=map.GetComponent<FerryStage>();
                if(game.Progress.knightFreed)
                {
                    if(game.OathbladeWaiting)
                    {
                        lastFerry.Plant(map.sites[0].position,true);
                        lastFerry.RevealBlade();
                    }
                    game.Interface.Play();
                    return;
                }
                map.exit.gameObject.SetActive(false);
                sentinel=new GameObject(KnightTitle).AddComponent<WayfarerEnemy>();
                sentinel.transform.SetParent(map.transform,false);
                sentinel.BeginKnight(map,lastFerry,player,KnightVictory);
                game.Interface.ShowEntrance(HarborAftermath.Knight,lastFerry.idle[0],game.Interface.Play);
            });
        }

        void KnightVictory(int _)
        {
            var g=HarborGame.Instance;
            if(!AtLastFerry || !g.Progress.FreeKnight())
            {
                Destroy(sentinel.gameObject);
                return;
            }
            g.Interface.RememberVictory(HarborAftermath.Knight);
            HarborGame.AwardExperience(140);
            g.Save();
            g.Interface.KnightFarewell(sentinel,()=>{
                interior.exit.gameObject.SetActive(true);
                g.Interface.Play();
                g.Notify("+140 XP   /   +5 Skill Dust     Take the sword from the water.");
            });
        }

#if UNITY_EDITOR
        public ExplorationStage AuthorLastFerry()
        {
            Sprite[] Frames(string name) => AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/HoodedKnight/hooded knight "+name+".png")
                .OfType<Sprite>().OrderBy(s=>s.rect.x).ToArray();
            var art=gameObject.AddComponent<FerryStage>();
            art.idle=Frames("idle");
            art.attack=Frames("attack");
            var map=gameObject.AddComponent<ExplorationStage>();
            map.id=ExplorationStage.Knight;
            name=ExplorationStage.Title(map.id);
            var floor=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Cinderport/Art/Exploration/LastFerry.png");
            map.terrain=HarborArt.Place(transform,"Flooded landing",floor,Vector2.zero,11.6f/floor.bounds.size.y,-50);
            // Inner edges of the brass walkway, at x=10.9% and y=17.6%.
            map.walkArea=Rect.MinMaxRect(-8.03f,-4.01f,8.03f,3.74f);
            Block(-9.53f,0,3,12); Block(9.53f,0,3,12);
            Block(0,5.24f,22,3); Block(0,-5.51f,22,3);
            map.exit=HarborArt.Place(transform,"South pier",HarborArt.Trail(10),new Vector2(0,-3.8f),1.1f,-9).transform;
            map.arrival=HarborArt.Place(transform,"Arrival",HarborArt.Trail(10),new Vector2(0,-1.8f),.55f,0).transform;
            var knight=HarborArt.Place(transform,KnightTitle,art.idle[0],new Vector2(0,1.83f),FerryStage.Scale,-5);
            map.sites=new[]{knight.transform};
            map.lamps=new SpriteRenderer[4];
            for(int i=0;i<4;i++)
            {
                var at=new Vector2(i%2==0?-8.48f:8.48f,i<2?2.93f:-4.35f);
                var post=Prop(6,at,1.35f);
                var light=map.lamps[i]=Glow(at+Vector2.up,3.15f,new Color(1,.66f,.23f,.7f));
                light.transform.SetParent(post.transform,true);
            }
            return map;
        }
#endif
    }
}
