using UnityEngine;

namespace Cinderport
{
    // A small, reusable set of marks belonging to the caster. The original warning
    // renderers and damage dispatch never move with the animated body.
    internal sealed class BossCast
    {
        internal enum Motif { Furnace, Quake, Fissures, Bubbles, Wave, Riptide, Mist, Wisps,
            Copper, Eclipse, Captain, Star, Thorn, Amber, Letter, Ray }

        const int Count=12;
        readonly SpriteRenderer[] marks=new SpriteRenderer[Count];
        readonly SpriteRenderer source;
        readonly Transform root;
        readonly SpriteRenderer glow;
        static Sprite ember, drop, gear, crescent, anchor, leaf, envelope, crystal;
        Motif motif;
        Color color;
        float time, duration;
        bool active;
        Vector2 at, direction;
        float span;

        public BossCast(Transform parent,SpriteRenderer source)
        {
            this.source=source;
            root=new GameObject("Cast accents").transform;
            root.SetParent(parent,false);
            glow=BossArt.NewSprite(root,"Backlight",BossArt.SoftDisc,Color.clear,source.sortingOrder-2);
            for(int i=0;i<Count;i++)
                marks[i]=BossArt.NewSprite(root,"Cast mark",BossArt.Square,Color.clear,source.sortingOrder-1);
            root.gameObject.SetActive(false);
        }

        static Sprite Shape(Motif style)
        {
            switch(style)
            {
                case Motif.Furnace: case Motif.Quake: case Motif.Fissures:
                    return ember ? ember : ember=CompanionFlourish.Glyph("Coal","....#....","...##....","...###...","..####.#.",".#######.",".###.###.",".##..###.","..#..##..","...###...");
                case Motif.Copper:
                    return gear ? gear : gear=CompanionFlourish.Glyph("Gear","...###...",".#######.",".##...##.","##.....##","##..#..##","##.....##",".##...##.",".#######.","...###...");
                case Motif.Eclipse:
                    return crescent ? crescent : crescent=CompanionFlourish.Glyph("Moon","...####..","..###....",".###.....","###......","###......","###.....#",".###...#.","..#####..","...###...");
                case Motif.Captain:
                    return anchor ? anchor : anchor=CompanionFlourish.Glyph("Anchor","...###...","...#.#...","...###...",".#######.","....#....","#...#...#","##..#..##",".#######.","...###...");
                case Motif.Thorn:
                    return leaf ? leaf : leaf=CompanionFlourish.Glyph("Briar",".......##","....#####","...####.#","..####.##",".####.##.",".###.###.",".##.###..","..###....",".#.......");
                case Motif.Amber:
                    return crystal ? crystal : crystal=CompanionFlourish.Glyph("Amber","....#....","...###...","..#####..",".####.##.",".###.###.",".##.####.","..#####..","...###...","....#....");
                case Motif.Letter:
                    return envelope ? envelope : envelope=CompanionFlourish.Glyph("Letter",".........",".........","#########","#.#####.#","##.###.##","###...###","#########",".........",".........");
                case Motif.Star: case Motif.Ray: case Motif.Wisps: return CompanionFlourish.Art(1,1);
                case Motif.Bubbles: return BossArt.FineRing;
                default:
                    return drop ? drop : drop=CompanionFlourish.Glyph("Sea spray","....#....","....#....","...###...","..#####..","..#.###..",".##.####.",".#######.","..#####..","...###...");
            }
        }

        public void Begin(Motif style,float seconds,Color tint,Vector2 aim)
        {
            motif=style;
            time=0;
            duration=seconds;
            color=tint;
            direction=aim.sqrMagnitude>.001f?aim.normalized:Vector2.right;
            span=Mathf.Clamp(source.bounds.size.y*.55f,1.08f,2);
            active=true;
            var shape=Shape(style);
            for(int i=0;i<Count;i++)
                marks[i].sprite=i%3==2?CompanionFlourish.Art(1,1):shape;
            root.gameObject.SetActive(true);
        }

        public void Cancel()
        {
            active=false;
            root.gameObject.SetActive(false);
        }

        // The port bosses run timed coroutines. The other bosses supply their exact
        // remaining windup so interrupts, stun and slow motion cannot desync a cue.
        public void Tick(float dt,float? remaining=null)
        {
            if(!active || dt<=0) return;
            time=remaining.HasValue ? duration-remaining.Value : time+dt;
            float tail=Mathf.Clamp01((time-duration)/.38f);
            if(tail>=1) { Cancel(); return; }
            float k=Mathf.Clamp01(time/duration), gather=k*k;
            float fade=Mathf.Min(k*5,1)*(1-tail);
            bool reduced=!HarborSettings.Flashes;
            if(time<=duration || remaining.HasValue) at=source.bounds.center;
            glow.transform.position=at;
            glow.transform.localScale=Vector3.one*span*(2.6f+.7f*gather+tail);
            glow.color=InlandCombat.A(color,fade*(reduced?.2f:.44f));
            for(int i=0;i<Count;i++)
            {
                var sr=marks[i];
                bool spark=i%3==2;
                sr.enabled=!reduced || !spark;
                if(!sr.enabled) continue;
                float fraction=i/(float)Count;
                float side=i%2==0?-1:1;
                float a=fraction*Mathf.PI*2;
                float arc=0, turn=0;
                float size=spark?.21f:.34f;
                Vector2 offset;
                switch(motif)
                {
                    case Motif.Furnace: // Twin furnace vents converge on the fists.
                        arc=Mathf.Repeat(fraction*2+k,1);
                        offset=new Vector2(side*(1.05f+.23f*Mathf.Sin(arc*6)),arc*1.55f-.8f);
                        turn=-side*18;
                        break;
                    case Motif.Quake:
                        offset=new Vector2(side*(.73f+fraction*.8f),.9f-1.95f*k+fraction*.65f);
                        turn=side*30;
                        break;
                    case Motif.Fissures:
                        offset=Radial(a)*(1.85f-.82f*gather);
                        turn=a*Mathf.Rad2Deg-90;
                        break;
                    case Motif.Wave: case Motif.Ray:
                        arc=(fraction-.46f)*3.8f;
                        offset=new Vector2(arc,1.18f+.37f*Mathf.Sin(arc*3+k*7));
                        if(motif==Motif.Ray) offset.y*=side;
                        else if(Mathf.Abs(direction.y)>.5f) offset=new Vector2(offset.y,offset.x);
                        break;
                    case Motif.Thorn: case Motif.Amber:
                        arc=(fraction-.46f)*2.75f;
                        offset=Radial(arc+Mathf.PI*.5f)*(1.05f+gather*.43f);
                        offset.y-=.9f*(1-k);
                        turn=arc*Mathf.Rad2Deg;
                        break;
                    case Motif.Captain:
                        offset=new Vector2(side*(.94f+.23f*Mathf.Sin(k*5+fraction)),fraction*2.45f-.65f+k*.45f);
                        turn=side*(32-40*k);
                        break;
                    case Motif.Letter:
                        offset=-direction*(.55f+1.35f*fraction)+new Vector2(-direction.y,direction.x)*side*(.87f+.36f*Mathf.Sin(k*6+a));
                        turn=side*24*Mathf.Sin(k*5+a);
                        break;
                    case Motif.Copper: case Motif.Eclipse:
                        offset=Radial(a+gather*(motif==Motif.Copper?1.8f:-1.5f))*1.12f;
                        turn=(a+gather*3)*Mathf.Rad2Deg;
                        size*=spark?1:1.26f;
                        break;
                    default:
                        float angle=a+(motif==Motif.Riptide?-1:1)*(k+gather)*2;
                        offset=Radial(angle)*(motif==Motif.Star?2.55f-1.57f*k:1.67f-.64f*gather);
                        if(motif==Motif.Mist) offset.y=2.3f*fraction-1.55f+1.3f*k;
                        if(motif==Motif.Bubbles) size*=1.3f;
                        turn=angle*Mathf.Rad2Deg+90;
                        break;
                }
                offset*=span;
                offset+=offset.normalized*(tail*(2-tail)*1.48f);
                offset.y-=tail*tail*.72f;
                sr.transform.position=at+offset;
                sr.transform.localScale=Vector3.one*(size*(.7f+.48f*k)*(1-tail*.65f));
                sr.transform.localRotation=Quaternion.Euler(0,0,turn+side*tail*54);
                sr.color=InlandCombat.A(Color.Lerp(color,Color.white,spark?.8f:i%2==0?.35f:.05f),fade*(reduced?.54f:.92f));
            }
        }

        static Vector2 Radial(float angle)=>new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
    }
}
