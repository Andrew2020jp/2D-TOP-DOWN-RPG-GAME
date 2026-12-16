using UnityEngine;

namespace Cinderport
{
    // Rig the existing upright traveler at the neck and far shoulder. All anchors
    // are in the standing sheet's pixels relative to the player pivot.
    internal sealed class TravelerDrink
    {
        const float Ppu=224f;
        static Sprite torso, open, closed, sleeve, hand, red, gold, empty, cross;
        internal static bool IsTorso(Sprite sprite) => torso && sprite==torso;
        readonly Transform rig;
        readonly SpriteRenderer head, arm, fist, flask;
        readonly SpriteRenderer[] parts;
        readonly SpriteRenderer[] recovery=new SpriteRenderer[4];
        float restoredAt=float.NegativeInfinity;
        Color restoreColor;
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
            for(int i=0;i<recovery.Length;i++)
            {
                recovery[i]=BossArt.NewSprite(body.transform,"Potion recovery",cross,Color.white,0);
                recovery[i].enabled=false;
            }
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
            empty=SeasonArt.Paint("Empty flask",new[]{
                "..######..","..#wwbb#..","..##bb##..","...#wb#...","..##wb##..",
                ".#bwcccb#.","#bwwccccb#","#bwcccccb#","#bccccccb#",".#bccwcb#.",
                "..#bbbb#..","...####..."
            },"#wbc",new Color32[]{new(31,17,37,255),new(255,252,220,255),
                new(153,193,218,255),new(192,233,242,80)},.5f,40);
            cross=CompanionFlourish.Glyph("Recover","..##..","..##..","######","######","..##..","..##..");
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

        // Only the inventory commit can start this. Cancellation just hides the rig.
        internal void Restore(int kind)
        {
            bool elixir=kind==HarborMarket.Elixir;
            restoredAt=Time.time;
            restoreColor=elixir ? new Color32(255,215,102,255) : new Color32(103,255,195,255);
            InlandCombat.Play("splash",.13f);
            InlandCombat.Play(elixir ? "moon breath" : "warm heart",.66f);
        }

        // Keep the small rising crosses attached to the hero even if the player
        // rolls out of the last few frames of the empty-flask animation.
        internal void DrawRecovery(SpriteRenderer body,bool alive)
        {
            if(float.IsNegativeInfinity(restoredAt)) return;
            float elapsed=Time.time-restoredAt;
            if(!alive || elapsed>=.58f)
            {
                restoredAt=float.NegativeInfinity;
                foreach(var mark in recovery) mark.enabled=false;
                return;
            }
            for(int i=0;i<recovery.Length;i++)
            {
                var mark=recovery[i];
                float t=Mathf.Clamp01((elapsed-i*.05f)/.43f);
                mark.enabled=t>0 && t<1 && body.enabled && !body.forceRenderingOff;
                if(!mark.enabled) continue;
                float size=Mathf.Sin(Mathf.PI*t);
                float side=(i%2==0?-1:1)*((i<2?.36f:.52f)+.06f*size);
                mark.transform.localPosition=new Vector3(side,-.32f+t*.96f+(i<2?.14f:0),0);
                mark.transform.localScale=Vector3.one*(i<2?.16f:.12f)*Mathf.Min(1,size*2);
                mark.sortingLayerID=body.sortingLayerID;
                mark.sortingOrder=body.sortingOrder+4;
                mark.color=InlandCombat.A(restoreColor,size*(HarborSettings.Flashes?1:.55f));
            }
        }

        internal float ReturnProgress => (Time.time-restoredAt)/.18f;

        internal void Draw(SpriteRenderer body,float t,int kind,bool returning=false)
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
            float lower=returning ? Mathf.SmoothStep(0,1,ReturnProgress) : 0;
            var tilt=Quaternion.Euler(0,0,9*sip+3*gulp-4*Mathf.Sin(lower*Mathf.PI));
            head.sprite=t>.36f && t<.74f ? closed : open;
            head.transform.localPosition=Neck/Ppu;
            head.transform.localRotation=tilt;

            // Locate the rim first, then solve the grip and the sleeve from it.
            var mouth=Neck+(Vector2)(tilt*new Vector3(49,9));
            var turn=Quaternion.Euler(0,0,70*lift+39*sip+6*gulp);
            var present=Mathf.SmoothStep(0,1,(t-.72f)/.28f)*(1-lower);
            var rim=Vector2.Lerp(new Vector2(69+31*present,5+14*present),mouth,lift)+Vector2.right*(35*lift*(1-lift));
            var centre=rim-(Vector2)(turn*Vector3.up)*32;
            var grip=centre+new Vector2(-12,-13);
            flask.sprite=returning ? empty : kind==HarborMarket.Elixir ? gold : red;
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
