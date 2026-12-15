using UnityEngine;

namespace Cinderport
{
    // Rig the existing upright traveler at the neck and far shoulder. All anchors
    // are in the standing sheet's pixels relative to the player pivot.
    internal sealed class TravelerDrink
    {
        const float Ppu=224f;
        static Sprite torso, open, closed, sleeve, hand, red, gold;
        readonly Transform rig;
        readonly SpriteRenderer head, arm, fist, flask;
        readonly SpriteRenderer[] parts;
        static readonly Vector2 Neck=new Vector2(0,23.44f);
        static readonly Vector2 Shoulder=new Vector2(45,-12);

        internal TravelerDrink(SpriteRenderer body)
        {
            if(!torso) Build();
            rig=new GameObject("Drink pose").transform;
            rig.SetParent(body.transform,false);
            SpriteRenderer Part(string name,Sprite sprite,int order)
            {
                var part=BossArt.NewSprite(rig,name,sprite,Color.white,order);
                part.sharedMaterial=body.sharedMaterial;
                return part;
            }
            head=Part("Sip",open,1);
            arm=Part("Sleeve",sleeve,-1);
            flask=Part("Drink",red,2);
            fist=Part("Grip",hand,3);
            parts=new[]{head,arm,flask,fist};
        }

        static void Build()
        {
            // The originals remain untouched. Trim just the lowered far arm from
            // the torso mesh so there is only one visible hand on that side.
            var sheet=TravelerSkin.CampFrame(false,0).texture;
            Sprite Cut(string name,int x,int top,int w,int h,Vector2 pivot)
            {
                var s=Sprite.Create(sheet,new Rect(x,sheet.height-top-h,w,h),pivot,Ppu,0,SpriteMeshType.FullRect);
                s.name=name;
                return s;
            }
            torso=Cut("Traveler sipping",79,215,202,128,new Vector2(111f/202,104.56f/128));
            torso.OverrideGeometry(new Vector2[] {
                new(0,0),new(162,0),new(162,97),new(202,97),new(202,128),new(0,128)
            },new ushort[]{0,5,2,0,2,1,2,5,4,2,4,3});
            var neck=new Vector2(111f/202,15f/169);
            open=Cut("Look up",79,61,202,169,neck);
            closed=Cut("Swallow",803,61,202,169,neck);
            var skin=new Color32[]{new(26,15,28,255),new(251,230,205,255),new(205,168,145,255),
                new(255,203,165,255),new(220,148,113,255)};
            sleeve=SeasonArt.Paint("Sleeve",new[]{"..####..",".######.","##bbbb##","#bwwwwb#",
                "#bwwwwb#","#bwwwwb#","#bbwwwb#","##bbbb##",".######.","..####.."},"#wbps",skin,.5f,33);
            hand=SeasonArt.Paint("Grip",new[]{"..####..",".#pppp#.","#pppppp#","#pppppp#","#sppppp#",".#sppp#.","..####.."},"#wbps",skin,.5f,43);
            red=Potion(false);
            gold=Potion(true);
        }

        // Uncorked glass with a dark outline that stays visible on bright ground.
        static Sprite Potion(bool elixir) => SeasonArt.Paint(elixir?"Elixir":"Tonic",new[]{
            "..######..","..#wwbb#..","..##bb##..","...#wb#...","..##wb##..",
            ".#bwrrrb#.","#bwwrrrdb#","#bwrrrrdb#","#brrrdddb#",".#bddddb#.",
            "..#bbbb#..","...####..."
        },"#wbrd",new Color32[]{new(31,17,37,255),new(255,252,220,255),new(153,193,218,255),
            elixir?new(255,196,52,255):new(250,48,76,255),
            elixir?new(207,88,21,255):new(153,19,57,255)},.5f,40);

        internal void Hide()
        {
            if(rig.gameObject.activeSelf) rig.gameObject.SetActive(false);
        }

        internal void Draw(SpriteRenderer body,float t,int kind)
        {
            if(!rig.gameObject.activeSelf) rig.gameObject.SetActive(true);
            body.sprite=torso;
            rig.localScale=new Vector3(body.flipX?-1:1,1,1);
            foreach(var part in parts)
            {
                part.sortingLayerID=body.sortingLayerID;
                part.color=body.color;
                part.enabled=body.enabled && !body.forceRenderingOff;
            }
            arm.sortingOrder=body.sortingOrder-1;
            head.sortingOrder=body.sortingOrder+1;
            flask.sortingOrder=body.sortingOrder+2;
            fist.sortingOrder=body.sortingOrder+3;

            float lift=Mathf.SmoothStep(0,1,Mathf.Min(t/.38f,(1-t)/.28f));
            float sip=Mathf.SmoothStep(0,1,Mathf.Min((t-.27f)/.18f,(.8f-t)/.16f));
            float gulp=Mathf.Sin(Mathf.Clamp01((t-.45f)/.19f)*Mathf.PI);
            var tilt=Quaternion.Euler(0,0,9*sip+3*gulp);
            head.sprite=t>.36f && t<.74f ? closed : open;
            head.transform.localPosition=Neck/Ppu;
            head.transform.localRotation=tilt;

            // Locate the rim first, then solve the grip and the sleeve from it.
            var mouth=Neck+(Vector2)(tilt*new Vector3(49,9));
            var turn=Quaternion.Euler(0,0,70*lift+39*sip+6*gulp);
            var rim=Vector2.Lerp(new Vector2(69,5),mouth,lift)+Vector2.right*(35*lift*(1-lift));
            var centre=rim-(Vector2)(turn*Vector3.up)*32;
            var grip=centre+new Vector2(-12,-13);
            flask.sprite=kind==HarborMarket.Elixir ? gold : red;
            flask.transform.localRotation=turn;
            flask.transform.localPosition=centre/Ppu;
            fist.transform.localPosition=grip/Ppu;
            var reach=grip-Shoulder;
            arm.transform.localPosition=(Shoulder+grip)*(.5f/Ppu);
            arm.transform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(reach.y,reach.x)*Mathf.Rad2Deg-90);
            arm.transform.localScale=new Vector3(1,(reach.magnitude+22)/(Ppu*sleeve.bounds.size.y),1);
        }
    }
}
