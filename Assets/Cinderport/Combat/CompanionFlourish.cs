using UnityEngine;

namespace Cinderport
{
    // Positions are in world units. Rescue draws the same poses on its unscaled canvas.
    internal sealed class CompanionFlourish : MonoBehaviour
    {
        internal const int Count = 7;
        internal const float Duration = .48f;
        internal static readonly Color Gold = new Color(1,.77f,.19f);
        static readonly Color Ice = new Color(.45f,.94f,1);
        static Sprite star, note, arc;
        readonly SpriteRenderer[] parts = new SpriteRenderer[Count];
        Vector2 path;
        int id, skillKey, rank;
        float age;

        internal static Sprite Glyph(string name, params string[] rows)
        {
            int n=rows.Length;
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,false){filterMode=FilterMode.Point, name=name};
            for(int y=0;y<n;y++)
                for(int x=0;x<n;x++)
                    tex.SetPixel(x,n-y-1,rows[y][x]=='#'?Color.white:Color.clear);
            tex.Apply(false,true);
            return Sprite.Create(tex,new Rect(0,0,n,n),Vector2.one*.5f,n,0,SpriteMeshType.FullRect);
        }

        internal static Sprite Art(int hero,int i)
        {
            if(hero==0)
            {
                if(i>=2) return BossArt.Square;
                if(!arc) arc=Glyph("Shield crest","...##......",".....##....","......##...",".......##..","........##.","........##.","........##.",".......##..","......##...",".....##....","...##......");
                return arc;
            }
            if(hero==1)
            {
                if(i==0) return BossArt.SoftDisc;
                if(!star) star=Glyph("Starlight","....#....","....#....","...###...","..#####..","#########","..#####..","...###...","....#....","....#....");
                return star;
            }
            if(i<2) return BossArt.Ring;
            if(!note) note=Glyph("Chime","....##...","....####.","....#####","....##.##","....##...","....##...",".#####...","######...",".####....");
            return note;
        }

        internal static float Dash(float time) => .34f*Mathf.Clamp01(1-Mathf.Abs(time-.14f)/.14f);

        internal static void Sample(int hero,int i,float t,Vector2 delta,out Vector2 at,out Vector2 size,out float angle,out Color tint)
        {
            Vector2 dir=delta.sqrMagnitude>.001f?delta.normalized:Vector2.right;
            Vector2 side=new Vector2(-dir.y,dir.x);
            float k=Mathf.Clamp01((t-.08f)/.4f);
            angle=0;
            tint=Gold;
            if(hero==0)
            {
                angle=Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg;
                float spread=(i-4)*.17f;
                at=dir*(.3f+k*(i==0?1.25f:.85f));
                size=Vector2.one*(.52f+1.35f*k);
                if(i>=2)
                {
                    at=dir*(k*1.55f-.68f)+side*spread*(1+k);
                    size=new Vector2(.62f*(1-k),.045f);
                    angle+=spread*30;
                }
                if(i%2==1) tint=Color.white;
                tint.a=Mathf.Clamp01(t*14)*(1-k);
            }
            else if(hero==1)
            {
                Vector2 tip=dir*.57f;
                float travel=Mathf.Clamp01((t-.1f-(i<2?0:(i-1)*.026f))/.18f);
                at=Vector2.Lerp(tip,delta,travel);
                float a=i*2.4f+t*9;
                if(i>=2) at+=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(.09f+.48f*Mathf.Clamp01(1-t/.11f));
                size=Vector2.one*(i==0?.9f:i==1?.42f:.24f-.022f*(i-2));
                tint=i==1?Color.white:i%2==0?Ice:new Color(.8f,.55f,1);
                tint.a=(i==0?.65f:1)*(1-Mathf.SmoothStep(0,1,(t-.26f)/.22f));
                angle=t*190;
            }
            else
            {
                float u=Mathf.Clamp01((t-(i==1?.12f:0))/.36f);
                at=dir*.36f;
                size=Vector2.one*(.22f+u*2.5f);
                if(i>=2)
                {
                    float a=(i-4)*.68f;
                    at+=new Vector2(Mathf.Sin(a),Mathf.Cos(a))*(.46f+.79f*u)+Vector2.up*t;
                    size=Vector2.one*(i%2==0?.28f:.21f);
                    angle=16*Mathf.Sin(i+t*11);
                    if(i%2==1) tint=new Color(1,1,.72f);
                }
                tint.a=Mathf.Min(1,u*7)*(1-u*u);
            }
        }

        internal static void Play(Transform parent,int hero,Vector2 origin,Vector2 delta,int slot=-1)
        {
            var fx=new GameObject("Companion flourish").AddComponent<CompanionFlourish>();
            fx.transform.SetParent(parent,false);
            fx.transform.position=origin;
            fx.path=delta;
            fx.id=hero;
            fx.skillKey=hero*3+slot;
            if (slot >= 0) HarborParty.CastStarted(hero);
            fx.rank=slot<0 ? 1 : HarborGame.Instance.Progress.CompanionRank(hero,slot);
            if (hero == HarborCompanions.Luna && slot >= 0)
                CompanionCast.Constellation(parent,origin-Vector2.up*.35f,fx.rank);
            for(int i=0;i<Count;i++)
            {
                Sprite sprite = Art(hero,i);
                if (hero == HarborCompanions.Aria && i < 2 && fx.rank >= 2) sprite = BossArt.FineRing;
                if (slot == 1 && hero == HarborCompanions.Kael) sprite = BossArt.Square;
                if (slot == 1 && hero == HarborCompanions.Luna && i > 0) sprite = CompanionSkillFx.Mark(4);
                fx.parts[i]=BossArt.NewSprite(fx.transform,"Accent",sprite,Color.white,12);
            }
            fx.Draw();
        }

        void Update()
        {
            age+=Time.deltaTime;
            if(age>=Duration) Destroy(gameObject);
            else Draw();
        }

        void Draw()
        {
            for(int i=0;i<Count;i++)
            {
                Sample(id,i,age,path,out var at,out var size,out float angle,out var tint);
                if (skillKey == 1)
                {
                    // Ground Slam drops into the floor, then throws sparks out to both sides.
                    float u = Mathf.Clamp01((age - .12f) / .32f);
                    float x = (i-3) / 3f;
                    at = new Vector2(x * (.22f + u * 1.45f),
                        -.44f + .52f * Mathf.Clamp01(1-age/.12f) + .46f * Mathf.Sin(u*Mathf.PI));
                    size = new Vector2(.067f,.27f * (1-u) + .04f);
                    angle = -x * u * 100;
                }
                else if (skillKey == 4 && i > 0)
                {
                    float a = i * Mathf.PI / 3 + age * 6;
                    at = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (.65f + age * 1.5f);
                    size = Vector2.one * .21f;
                }
                if (rank > 1)
                {
                    float power = rank == 3 ? 1 : .5f;
                    float brightness = HarborSettings.Flashes ? power : power * .35f;
                    Color accent = Color.Lerp(CompanionSkillFx.Tint(skillKey), Color.white, .48f * brightness);
                    float opacity = Mathf.Min(1, tint.a * (1 + brightness * .36f));
                    tint = Color.Lerp(tint, accent, i % 2 == 0 ? .72f : .28f);
                    tint.a = opacity;
                    size *= 1 + power * .2f;
                }
                var sr=parts[i];
                sr.transform.localPosition=at;
                sr.transform.localScale=new Vector3(size.x,size.y,1);
                sr.transform.localRotation=Quaternion.Euler(0,0,angle);
                tint.a *= HarborParty.EffectOpacity;
                sr.color=tint;
            }
        }
    }
}
