using UnityEngine;
using static Cinderport.WatchWater;

namespace Cinderport
{
    // The red/mint warning is still drawn only once per toll. Water can move
    // over the quay, but the footprint stays locked to the stones.
    internal sealed partial class WatchBreakers
    {
        const int Width=(int)(WatchPattern.HalfWidth*2*Scale),
            Height=(int)(WatchPattern.HalfDepth*2*Scale), Margin=40, SeaHeight=104;
        static readonly Color Mint=new Color(.35f,1,.83f);
        readonly WatchWater mark,sea,flood,jets;
        readonly SpriteRenderer floor;
        readonly SpriteRenderer[] rings=new SpriteRenderer[WatchPattern.Spouts];
        readonly Vector2 centre;
        readonly Transform root;
        readonly bool[] hitCells=new bool[Width*Height], wetCells=new bool[Width*Height];
        WatchPattern pattern,spent;
        float charge,impact,contact=-2;
        int frame=-1;
        bool gold;

        public WatchBreakers(Transform owner,Vector2 origin)
        {
            root=owner;
            centre=origin;
            mark=Create(owner,"Tide mark",Width,Height,-25);
            floor=mark.Layer;
            floor.transform.position=centre;
            sea=Create(owner,"Breaker",Width+2*Margin,SeaHeight,-15);
            sea.Layer.transform.position=centre+Vector2.up*(WatchPattern.HalfDepth+SeaHeight*.5f/Scale);
            flood=Create(owner,"White water",Width,Height,-18);
            flood.Layer.transform.position=centre;
            jets=Create(owner,"Blowholes",Width+2*Margin,Height+80,-11);
            jets.Layer.transform.position=centre+Vector2.up*(40f/Scale);
            for(int i=0;i<rings.Length;i++)
                rings[i]=BossArt.NewSprite(root,"Sounding",BossArt.FineRing,Mint,-21);
            Hide();
        }

        public void Hide()
        {
            floor.enabled=false;
            foreach(var ring in rings) ring.enabled=false;
            frame=-1;
        }

        Vector2 Jet(int i)=>centre+new Vector2(pattern.SpoutX(i),i==0 ? pattern.y : 0);

        public void Mark(WatchPattern next)
        {
            splitAt=-2;
            pattern=next;
            charge=0;
            gold=false;
            frame=-1;
            bool sound=next.note==Toll.Sound;
            bool safe=next.note==Toll.Undertow;
            for(int i=0;i<rings.Length;i++)
            {
                rings[i].enabled=sound || i==0 && safe;
                rings[i].transform.position=sound ? Jet(i) : centre+Vector2.right*next.x;
            }
            var cells=mark.Pixels;
            for(int i=0;i<Width;i++)
            {
                float x=(i+.5f)/Scale-WatchPattern.HalfWidth;
                for(int j=0;j<Height;j++)
                {
                    float y=(j+.5f)/Scale-WatchPattern.HalfDepth;
                    bool hit=hitCells[j*Width+i]=next.Hits(x,y);
                    bool rim=hit && (i==0 || i==Width-1 || j==0 || j==Height-1);
                    // A solid border and diagonal hatching distinguish the flooded
                    // stones even when hue alone is hard to read.
                    bool edge=next.note==Toll.Crosswake ?
                        Mathf.Abs(next.WakeDistance(x,y)-next.radius)<.10f :
                        (next.note==Toll.Breach || next.note==Toll.TwinTide) && Mathf.Abs(Mathf.Abs(x-next.x)-next.radius)<.07f;
                    bool hatch=(i+j)%14<2;
                    cells[j*Width+i]=edge ? new Color32(178,255,225,250) :
                        rim ? new Color32(255,181,97,232) :
                        hit ? new Color32(245,60,68,(byte)(hatch ? 165 : 94)) :
                        sound ? default : new Color32(31,232,180,102);
                }
            }
            mark.Show();
        }

        public void Rise(float k,bool gold,Color signal)
        {
            charge=k;
            if(this.gold!=gold) frame=-1;
            this.gold=gold;
            floor.color=InlandCombat.A(Color.white,.72f+.28f*k);
            foreach(var ring in rings)
            {
                if(!ring.enabled) continue;
                bool safe=pattern.note==Toll.Undertow;
                ring.color=safe ? Mint : signal;
                ring.transform.localScale=Vector3.one*pattern.radius*2*(safe ? 1 : 1-k*.88f);
            }
        }

        public void Break(float time)
        {
            // A second note can start in this same update. The falling crest
            // and the new warning must each retain their own mask.
            contact=time;
            frame=-1;
            spent=pattern;
            System.Array.Copy(hitCells,wetCells,hitCells.Length);
            if(pattern.note!=Toll.Sound) return;
            for(int i=0;i<rings.Length;i++)
                InlandFade.Create(root,BossArt.Ring,Jet(i),Vector3.one*.54f,
                    Vector3.one*(pattern.radius*2),Mint,.82f,.32f,-14);
        }

        public void Animate(float time)
        {
            // This runs after the attack tick, so the water follows the first
            // frame of gold, a hit or a cancellation even at high frame rates.
            // Start the water's 30 Hz clock at the strike. Sampling the tick
            // boundary keeps the backwash identical across render rates.
            int tick=Mathf.FloorToInt((time-contact)*30+.001f);
            if(tick!=frame)
            {
                frame=tick;
                impact=tick/30f;
                DrawSea(contact+impact);
                DrawQuay(contact+impact);
            }
        }
    }
}
