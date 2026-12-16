using UnityEngine;

namespace Cinderport
{
    // Ground warnings are behind the actors. Only the eye trail and the
    // glancing sparks move with combatants. No extra colliders or hit events.
    internal sealed class KnightDuelArt
    {
        static readonly Color Ice=new Color(.54f,.87f,1), Rim=new Color(.55f,.65f,1);
        static Sprite iceCracks, brokenMask;
        readonly Transform owner;
        readonly SpriteRenderer pool, border, veins, contraction;
        readonly SpriteRenderer[] streak=new SpriteRenderer[4];
        readonly Vector2[] history=new Vector2[4];
        bool tracking;
        float afterStep;

        internal KnightDuelArt(Transform root)
        {
            owner=root;
            SpriteRenderer Add(string id,Sprite image,int order)
            {
                var sr=BossArt.NewSprite(root,id,image,Color.white,order);
                sr.enabled=false;
                return sr;
            }
            if(!iceCracks) iceCracks=CompanionFlourish.Glyph("Cracked shallows",
                ".........#...........", ".........#...........", "........#......#.....",
                ".....#..#.....#......", "......##.#...#.......", "........##...#...#...",
                "..##.....#..#...#....", "....##...#..####.....", ".....####.##....##...",
                ".....#...##..........", "....#.....####.......", ".......###...##......",
                "...####..#.....###...", "..#.....#.#.....#.#..", "........#..#....#....",
                ".......#....#....#...", "....###.....###......", ".......#....#..#.....",
                ".......#.....#.......", "......#......#.......", "..............#......");
            pool=Add("Moonlit shallows",BossArt.Disc,-34);
            border=Add("Rift boundary",BossArt.FineRing,-30);
            veins=Add("Breaking water",iceCracks,-31);
            contraction=Add("Rift countdown",BossArt.FineRing,-32);
            for(int i=0;i<streak.Length;i++) streak[i]=Add("Visor ember",BossArt.Square,-6);
        }

        internal void Rift(Vector2 point,float radius,float progress)
        {
            void Mark(SpriteRenderer s,float r,Color color,float alpha)
            {
                s.transform.position=point;
                s.transform.localScale=Vector3.one*(2*r);
                s.color=InlandCombat.A(color,alpha);
                s.enabled=true;
            }
            Mark(pool,radius,Rim,.11f+.18f*progress);
            Mark(border,radius,Ice,.84f);
            Mark(veins,radius*Mathf.Lerp(.25f,.90f,Mathf.Sqrt(progress)),Ice,.63f+.36f*progress);
            Mark(contraction,radius*(1-progress),Color.white,HarborSettings.Flashes?.74f:.42f);
        }

        void ClearRift() => pool.enabled=border.enabled=veins.enabled=contraction.enabled=false;

        internal void Break(Vector2 point,float radius)
        {
            ClearRift();
            var full=Vector3.one*radius*2;
            bool bright=HarborSettings.Flashes;
            InlandFade.Create(owner.parent,iceCracks,point,full*.9f,full,Ice,bright?.86f:.5f,.22f,-16);
            InlandFade.Create(owner.parent,BossArt.Ring,point,full*.2f,full,Ice,bright?.68f:.38f,.26f,-14);
            BossArt.Burst(owner.parent,point,Ice,Rim,bright?20:9,1.5f,5,.06f,.13f,.34f,0,.65f,false,-7);
        }

        internal void Fracture(SpriteRenderer mask,Vector2 point)
        {
            if(!brokenMask) brokenMask=CompanionFlourish.Glyph("Split crown",
                "...#...#...", "...#..#....", ".#..##.....", "..###...#..",
                "....##.#...", ".....##....", "...##.###..", "..#..#...#.",
                "....#.#....", "....#..#...", "...#....#..");
            mask.sprite=brokenMask;
            mask.transform.localScale=Vector3.one*.46f;
            BossArt.Burst(owner.parent,point,MoonlightArt.Ember,new Color(.8f,.83f,.92f),
                HarborSettings.Flashes?14:6,.9f,3.4f,.04f,.09f,.38f,0,.76f,false,-2);
        }

        internal void Tick(float dt,SpriteRenderer eye,bool final,bool flanking,SpriteRenderer body)
        {
            afterStep-=dt;
            if(flanking && afterStep<=0)
            {
                afterStep=.085f;
                InlandFade.Create(owner.parent,body.sprite,body.transform.position,body.transform.localScale,
                    body.transform.localScale,Ice,HarborSettings.Flashes?.36f:.16f,.14f,-11,body.flipX);
            }
            if(!final) return;
            // Follow the visor in world space, including turns and vaults.
            // A turn that hides the eyes also breaks the trail.
            Vector2 head=eye.transform.position;
            float blend=1-Mathf.Exp(-dt*24);
            for(int i=0;i<streak.Length;i++)
            {
                var tail=tracking ? Vector2.Lerp(history[i],head,blend) : head;
                var line=head-tail;
                var s=streak[i];
                s.enabled=eye.enabled && line.sqrMagnitude>.001f;
                if(s.enabled)
                {
                    s.transform.SetPositionAndRotation((tail+head)*.5f,
                        Quaternion.Euler(0,0,Mathf.Atan2(line.y,line.x)*Mathf.Rad2Deg));
                    s.transform.localScale=new Vector3(line.magnitude+.02f,.068f-.011f*i,1);
                    s.color=InlandCombat.A(MoonlightArt.Ember,(.88f-.19f*i)*(HarborSettings.Flashes?1:.5f));
                }
                history[i]=head=tail;
            }
            tracking=eye.enabled;
        }

        internal void Hide()
        {
            ClearRift();
            tracking=false;
            foreach(var s in streak) if(s) s.enabled=false;
        }
    }
}
