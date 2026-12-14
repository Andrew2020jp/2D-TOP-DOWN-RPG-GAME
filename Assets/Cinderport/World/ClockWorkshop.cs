using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborWorld
    {
        // Guest conversations stay separate from home visits, errands and mail.
        internal const int WorkshopBase=400;
        internal static readonly (string name,Vector2 foot,string line)[] WorkshopGuests={
            ("Niko",new Vector2(-6.4f,-.35f),"Hear the long pause before the hour? That's my cue to pull the chapel bell rope."),
            ("Vela",new Vector2(5.3f,1.1f),"I hold each lens up to the clock face. If I see two minute hands, it's back to the polishing wheel."),
            ("Bea",new Vector2(1.35f,-3.55f),"I brought Fen a warm bun. Last time he put it down beside the springs and forgot it till supper.")
        };
        internal static bool WorkshopGuest(int id) => id>=WorkshopBase && id<WorkshopBase+WorkshopGuests.Length;
        internal static int GuestArt(int index) =>
            System.Array.FindIndex(HarborPeople.All, r=>r.name==WorkshopGuests[index].name);
        HarborNpcAnimator[] visitors;
        Transform[] pendulums,gears;

        void BuildWorkshop()
        {
            visitors=new HarborNpcAnimator[WorkshopGuests.Length];
            for(int i=0;i<visitors.Length;i++)
            {
                var guest=WorkshopGuests[i];
                int id=GuestArt(i);
                var p=guest.foot;
                var sr=HarborArt.Place(transform,guest.name,HarborArt.Resident(id),p,1,2);
                var shadow=Shadow(p,.88f,.25f);
                shadow.sortingOrder=0;
                Block(p.x,p.y+.22f,.56f,.46f);
                HarborGaze.Wear(sr,id);
                visitors[i]=sr.gameObject.AddComponent<HarborNpcAnimator>();
                visitors[i].Bind(id,sr,shadow.transform,null);
            }

            void Furnish(string label,Sprite sprite,float x,float y,float scale=1)
            {
                var at=new Vector2(x,y);
                float w=sprite.bounds.size.x*scale,h=sprite.bounds.size.y*scale;
                Shadow(at,w,.38f).sortingOrder=0;
                HarborArt.Place(transform,label,sprite,at,scale,1);
                Block(x,y+h*.46f,w*.92f,h*.92f);
            }
            pendulums=new Transform[3];
            void Clock(int i,float x,float y,float scale)
            {
                Furnish("Longcase clock",WorkshopArt.Clock,x,y,scale);
                pendulums[i]=HarborArt.Place(transform,"Brass pendulum",WorkshopArt.Bob,
                    new Vector2(x,y+scale*1.95f),scale,2).transform;
            }
            Clock(0,-7.9f,1.03f,1);
            Clock(1,.7f,1.33f,.88f);
            Clock(2,10.5f,1.1f,.97f);
            Furnish("Fen's repair bench",WorkshopArt.Bench,-3.3f,2.47f);
            Furnish("Lens bench",WorkshopArt.Bench,5.65f,2.48f);
            Furnish("Parts drawers",WorkshopArt.Shelf,-10.75f,1.85f);
            Furnish("Spare movements",WorkshopArt.Shelf,14,1.8f);
            Furnish("Clockwork samples",WorkshopArt.Shelf,-4.9f,-5.9f,.84f);
            Furnish("Spring winding table",WorkshopArt.Bench,11.7f,-4.55f,.87f);
            HarborArt.Place(transform,"Woven runner",WorkshopArt.Rug,new Vector2(-2,-2.93f),1,-1);
            // The central aisle leads straight from the chapel door to Vela.
            // Leave the west chest and ferry sign accessible from both sides.
            Furnish("Regulator cabinet",WorkshopArt.Regulator,17.9f,.74f);
            gears=new Transform[3];
            for(int i=0;i<gears.Length;i++)
            {
                var axle=new Vector2(17.9f+(i-1)*1.25f,2.35f+(i==1?.75f:0));
                gears[i]=HarborArt.Place(transform,"Brass wheel",WorkshopArt.Gear,axle,1,2).transform;
            }
            Glow(new Vector2(17.9f,2.8f),4,new Color(1,.54f,.24f,.54f));
            Furnish("Clockmaker's library",WorkshopArt.Books,18.55f,-6.55f);
            Furnish("Reading chair",WorkshopArt.Chair,15.15f,-3.45f);
            Furnish("Reading chair",WorkshopArt.Chair,18.35f,-3.45f);
            Furnish("Tea and letters",WorkshopArt.Tea,16.75f,-4.55f);
            HarborArt.Place(transform,"Reading rug",WorkshopArt.Rug,new Vector2(16.75f,-5.24f),.72f,-1);
            Furnish("Window fern",WorkshopArt.Fern,20,-2.4f);
            Furnish("Ledger shelf",WorkshopArt.Books,-.85f,-6.68f,.86f);
            Furnish("Tea tray",WorkshopArt.Tea,1.3f,-5.65f,.87f);
            Furnish("Potted fern",WorkshopArt.Fern,-11,-1.3f);
            Furnish("Potted fern",WorkshopArt.Fern,-7.1f,-6.45f,.86f);
            Furnish("Potted fern",WorkshopArt.Fern,8.18f,2.28f,.85f);
            Furnish("Upholstered seat",WorkshopArt.Chair,-10.8f,-5.96f);
            Furnish("Watchmaker's manuals",WorkshopArt.Books,10.96f,-7.05f,.72f);
            Furnish("Trailing fern",WorkshopArt.Fern,13.33f,-6.97f,.8f);
            HarborArt.Place(transform,"Polishing mat",WorkshopArt.Mat,new Vector2(5.45f,-1.22f),1,-1);
            Glow(new Vector2(-3.9f,3.7f),3.5f,new Color(1,.62f,.28f,.58f));
            Glow(new Vector2(5,3.7f),3.5f,new Color(1,.62f,.28f,.58f));
        }

        void WorkshopTick(ref float best,ref int nearest)
        {
            for(int i=0;i<gears.Length;i++)
                gears[i].localRotation=Quaternion.Euler(0,0,i==1?15-Time.time*12:Time.time*12);
            for(int i=0;i<pendulums.Length;i++)
                pendulums[i].localRotation=Quaternion.Euler(0,0,12*Mathf.Sin(Time.time*(3.1f+i*.25f)+i));
            for(int i=0;i<visitors.Length;i++)
            {
                var p=WorkshopGuests[i].foot;
                float d=Vector2.Distance(player.position,p+Vector2.up*.22f);
                visitors[i].Pose(p,player.position.x<p.x,d<1.92f);
                if(d<best) { best=d; nearest=WorkshopBase+i; }
            }
        }
    }

    // Draw the workshop once at sixteen pixels per world unit.
    static class WorkshopArt
    {
        static readonly Color32[] Palette=System.Array.ConvertAll(new[]{
            0x24172d,0x49263c,0x804135,0xb76236,0xe79646,0xffd47a,0xfff0ba,
            0x194358,0x32828b,0x9be6ca,0x852953,0xb74754,0x54334d
        },n=>new Color32((byte)(n>>16),(byte)(n>>8),(byte)n,255));
        static Sprite Draw(int w,int h,System.Action<Canvas> paint,float pivot=0)
        {
            var c=new Canvas(w,h);
            paint(c);
            var t=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            t.SetPixels32(c.pixels);
            t.Apply(false,true);
            return Sprite.Create(t,new Rect(0,0,w,h),new Vector2(.5f,pivot),16,0,SpriteMeshType.FullRect);
        }
        sealed class Canvas
        {
            internal readonly Color32[] pixels;
            readonly int width;
            internal Canvas(int w,int h){width=w; pixels=new Color32[w*h];}
            internal void Box(int x,int y,int w,int h,int ink)
            {
                for(int j=y;j<y+h;j++)
                    for(int i=x;i<x+w;i++) pixels[j*width+i]=Palette[ink];
            }
            internal void Disc(int x,int y,int r,int ink)
            {
                for(int j=-r;j<=r;j++)
                    for(int i=-r;i<=r;i++) if(i*i+j*j<=r*r) Box(x+i,y+j,1,1,ink);
            }
            internal void Clockface(int x,int y,int r)
            {
                Disc(x,y,r,0);Disc(x,y,r-1,4);Disc(x,y,r-2,6);
                for(int i=0;i<12;i++)
                {
                    float a=i*Mathf.PI/6;
                    Box(x+Mathf.RoundToInt((r-3)*Mathf.Cos(a)),y+Mathf.RoundToInt((r-3)*Mathf.Sin(a)),1,1,1);
                }
                for(int i=0;i<=r/2;i++) Box(x+i,y+i,1,1,0);
                for(int i=0;i<=r/3;i++) Box(x-i,y+i,1,1,0);
                Box(x,y,1,1,3);
            }
            internal void Trim(int x,int y,int w)
            {
                Box(x,y,w,4,0);Box(x+1,y+1,w-2,2,3);Box(x+2,y+2,w-5,1,5);
            }
        }
        internal static readonly Sprite Clock=Draw(33,59,c=>{
            c.Box(5,1,23,43,0);c.Box(6,2,21,38,2);c.Box(9,6,15,27,1);c.Box(10,7,13,25,7);
            c.Box(7,6,1,24,4);c.Box(25,6,1,24,3);
            c.Trim(2,1,29);c.Trim(4,5,25);c.Trim(3,30,27);
            c.Disc(16,43,15,0);c.Disc(16,43,14,2);c.Disc(16,43,13,3);
            c.Clockface(16,43,12);c.Disc(16,56,2,5);
        });
        internal static readonly Sprite Bob=Draw(11,21,c=>{
            c.Box(4,5,3,16,2);c.Box(5,5,1,16,5);c.Disc(5,5,5,0);c.Disc(5,5,4,4);
            c.Disc(5,6,3,5);c.Box(3,7,3,1,6);
        },1);
        internal static readonly Sprite Bench=Draw(65,32,c=>{
            c.Box(3,0,59,20,0);c.Box(5,2,55,16,2);c.Box(22,0,20,11,1);
            for(int x=6;x<56;x+=39)
                for(int y=2;y<=7;y+=5){c.Box(x,y,14,5,1);c.Box(x+1,y+1,12,3,3);c.Box(x+6,y+2,3,1,5);}
            c.Trim(0,11,65);c.Box(2,15,61,5,3);c.Box(3,19,59,1,4);
            c.Box(20,15,23,5,8);c.Box(23,16,11,4,6);c.Box(24,17,7,1,3);
            c.Clockface(51,22,8);
            c.Box(9,17,3,10,0);c.Box(6,16,9,2,4);c.Disc(10,25,5,4);c.Disc(10,25,4,5);c.Disc(10,25,2,6);
            c.Box(36,16,6,5,7);c.Disc(39,20,3,8);c.Disc(38,21,1,9);
        });
        internal static readonly Sprite Shelf=Draw(43,42,c=>{
            c.Box(2,0,39,40,0);c.Box(4,2,35,36,1);
            for(int i=0;i<3;i++){
                int x=5+11*i;
                for(int y=3;y<18;y+=7){c.Box(x,y,10,6,2);c.Box(x,y+5,10,1,3);c.Box(x+4,y+2,3,2,5);}
                c.Box(x,22,5,10+i,7+i);c.Box(x,29,5,1,5);c.Box(x+6,22,4,8+i,3);
            }
            c.Trim(1,18,41);c.Trim(0,35,43);c.Clockface(21,29,7);
        });
        internal static readonly Sprite Gear=Draw(27,27,c=>{
            c.Disc(13,13,11,0); c.Disc(13,13,10,4); c.Disc(13,13,8,2);
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6;
                for(int r=i%2==0?1:10;r<=12;r++){
                    int x=13+Mathf.RoundToInt(r*Mathf.Cos(a)),y=13+Mathf.RoundToInt(r*Mathf.Sin(a));
                    c.Box(x-1,y-1,3,3,4); c.Box(x,y,1,1,5);
                }
            }
            c.Disc(13,13,4,1);c.Disc(13,13,3,5);c.Disc(13,13,1,2);
        },.5f);
        internal static readonly Sprite Regulator=Draw(75,59,c=>{
            c.Box(2,0,71,56,0);c.Box(4,2,67,52,2);c.Box(7,9,61,43,1);c.Box(9,11,57,39,7);
            for(int i=0;i<6;i++){
                int x=12+i*10;
                c.Box(x,12,2,38,8);c.Box(x,13,2,6+i%3*3,4);c.Box(x,13,1,5+i%3*3,5);
            }
            c.Trim(0,1,75);c.Trim(2,6,71);c.Trim(0,52,75);c.Trim(10,55,55);
            for(int i=0;i<3;i++) c.Clockface(17+20*i,44,5);
        });
        internal static readonly Sprite Books=Draw(53,39,c=>{
            c.Box(1,0,51,37,0);c.Box(3,1,47,35,2);c.Box(5,4,43,30,1);
            for(int j=0;j<2;j++){
                c.Trim(1,1+j*16,51);
                for(int i=0;i<8;i++){
                    int x=7+5*i,y=5+16*j,h=8+(i*3+j)%5;
                    c.Box(x,y,4,h,new[]{8,10,3,7,11}[(i+2*j)%5]);
                    c.Box(x,y+h-3,4,1,5);c.Box(x,y+1,4,1,4);
                }
            }
            c.Trim(0,34,53);
        });
        internal static readonly Sprite Chair=Draw(23,30,c=>{
            c.Box(2,0,4,10,1);c.Box(17,0,4,10,1);c.Box(2,7,19,19,0);
            c.Disc(11,20,9,0);c.Disc(11,20,8,3);c.Disc(11,20,7,10);
            c.Box(4,9,15,12,10);c.Box(4,10,15,4,11);c.Box(5,13,13,1,4);
            c.Box(11,20,1,2,5);c.Trim(0,12,5);c.Trim(18,12,5);c.Trim(2,5,19);
        });
        internal static readonly Sprite Tea=Draw(29,22,c=>{
            c.Box(4,0,3,10,1);c.Box(22,0,3,10,1);c.Box(1,5,27,12,0);
            c.Box(2,8,25,8,3);c.Trim(0,4,29);c.Box(4,10,10,5,6);c.Box(5,12,7,1,3);
            c.Disc(20,15,5,7);c.Disc(20,16,4,8);c.Box(18,19,5,2,5);
            c.Box(13,17,4,2,9);c.Box(20,13,2,2,9);c.Box(12,9,4,3,6);
        });
        internal static readonly Sprite Fern=Draw(23,27,c=>{
            c.Box(5,1,13,12,0);c.Box(6,2,11,9,2);c.Box(7,3,3,7,3);c.Trim(3,10,17);
            for(int i=-2;i<=2;i++)
                for(int j=0;j<=8;j++){
                    int x=11+i*j/2,y=13+j-Mathf.Abs(i)*j*j/15;
                    c.Disc(x,y,2,7);c.Disc(x,y+1,1,8);c.Box(x,y+1,1,1,9);
                }
        });
        internal static readonly Sprite Mat=Draw(76,32,c=>{
            c.Box(0,0,76,32,1);c.Box(1,1,74,30,4);c.Box(2,2,72,28,7);c.Box(4,4,68,24,8);
            c.Box(5,5,66,22,7);
            for(int i=0;i<3;i++){
                c.Disc(17+i*21,16,8,8);c.Disc(17+i*21,16,6,7);c.Disc(17+i*21,16,2,5);
            }
        });
        internal static readonly Sprite Rug=Draw(122,52,c=>{
            c.Box(2,0,118,52,1);c.Box(3,1,116,50,4);c.Box(4,2,114,48,10);c.Box(7,5,108,42,11);
            c.Box(8,6,106,40,10);
            for(int y=2;y<51;y+=3){c.Box(0,y,3,1,4);c.Box(119,y,3,1,4);}
            for(int x=19;x<115;x+=21)
                for(int i=-8;i<=8;i++){
                    int d=8-Mathf.Abs(i);
                    c.Box(x+i,26+d,1,1,4);c.Box(x+i,26-d,1,1,4);
                    if(d>4)c.Box(x+i,26,1,1,5);
                }
        });
    }
}
