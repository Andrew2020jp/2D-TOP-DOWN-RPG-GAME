using UnityEngine;

namespace Cinderport
{
    // Additional key poses of L05. Keep the original crown, mask, cloak, armour
    // and blade on their 16 PPU grid. The front and extended-arm cuts come from
    // the two sides of the turn in the legacy attack strip (B16 and frame 8).
    internal static class KnightMotion
    {
        internal enum Clip { Step, Retreat, Coil, Drive, Sweep, Vault, Rebound, Turn, RisingCut, DriveHigh, DriveLow,
            Vow, ReturnCut, Moonfall, MoonDescent, Farewell }

        internal readonly struct Frame
        {
            internal readonly Sprite sprite;
            internal readonly Vector2 eye, guard, tip, hand;
            public Frame(Sprite sprite,Vector2 eye,Vector2 guard,Vector2 tip,Vector2 hand)
            {
                this.sprite=sprite; this.eye=eye; this.guard=guard; this.tip=tip; this.hand=hand;
            }
        }

        // Screen pixels from the belt. The back and front ankles are pinned
        // separately so a passing boot can clear the floor without sliding both.
        readonly struct Pose
        {
            public readonly int lean, drop, blade, cape;
            public readonly Vector2 grip, back, front;
            public Pose(int lean,int drop,int x,int y,int blade,int bx,int by,int fx,int fy,int cape)
            {
                this.lean=lean; this.drop=drop; grip=new Vector2(x,y); this.blade=blade;
                back=new Vector2(bx,by); front=new Vector2(fx,fy); this.cape=cape;
            }
        }

        static readonly Pose[][] poses={
            new [] { // Advance. Contacts and passing poses alternate every three frames.
                new Pose( 13, 2,  9, -3,-31, -18,32, 15,32,23),
                new Pose( 17, 4, 10, -1,-26, -19,27,  9,32,35),
                new Pose( 15, 1,  9, -3,-29,  -8,23,  1,32,42),
                new Pose( 12,-1,  7, -5,-36,   9,29,-10,32,33),
                new Pose( 14, 3,  7, -1,-32,  12,32,-18,28,24),
                new Pose( 16, 1,  9, -2,-27,   2,32, -6,22,37),
                new Pose( 14, 0, 10, -3,-30,  -8,32,  9,25,40)
            },
            new [] { // Push off, tuck the leading foot, brace on the rear heel.
                new Pose(  5, 6, 10,  1,-36, -16,32, 14,32, 6),
                new Pose( -9,-1,  7, -8,-49, -21,27, 12,25,-7),
                new Pose( -7, 0,  8, -7,-48, -22,32, 10,28,-5),
                new Pose(  3, 5,  5,  0,-36, -21,32, 12,32, 5)
            },
            new [] { // Point drops to the hip, then the back leg loads.
                new Pose(  5, 1,   6, -2,-19, -17,32, 14,32, 4),
                new Pose(  8, 3,   0,  0, -9, -18,32, 15,32, 6),
                new Pose( 14, 6,  -5,  2, -4, -21,32, 16,32,12),
                new Pose( 21, 9,  -8,  2,  0, -23,32, 17,32,16)
            },
            new [] {
                new Pose( 31, 9,  11,  0, -4, -25,32, 18,30,43),
                new Pose( 38, 7,  23, -4, -2, -29,26, 17,32,63),
                new Pose( 34, 8,  24, -4,  0, -30,27, 19,32,58),
                new Pose( 27, 8,  20, -2,  3, -25,32, 20,32,38)
            },
            new [] { // Draw across the far shoulder, swing through, finish low.
                new Pose( -3, 1,   8, -7, -52, -15,32, 14,32, 5),
                new Pose( -9, 3,   7,-12, -72, -17,32, 13,32, 1),
                new Pose(-14, 4,  -3,-18,-117, -18,32, 13,32, 6),
                new Pose(-11, 5, -13,-18,-154, -19,32, 15,32,12),
                new Pose( -6, 6, -17,-15,-171, -20,32, 16,32,17),
                new Pose(  2, 4, -13,-24,-133, -21,32, 17,32,26),
                new Pose(  9, 3,  10,-22, -67, -23,32, 17,32,39),
                new Pose( 15, 4,  17,-10, -24, -23,32, 17,32,44),
                new Pose( 22, 7,  17,  0,   9, -23,31, 18,32,46),
                new Pose( 23, 8,  12,  5,  21, -21,32, 18,32,32)
            },
            new [] { // Vault. Both legs fold before the sword comes down.
                new Pose( 14, 6,  10,  2, -28, -18,32, 14,32,10),
                new Pose( 24,12,  10,  6, -13, -19,32, 16,32,20),
                new Pose(  4, 1,  12,-17, -56, -15,32, 13,22,23),
                new Pose( -7,-2,   6,-29, -89, -19,28, 13,14,29),
                new Pose(-10, 0, -11,-34,-120, -22,19, 14,14,37),
                new Pose( -3, 1, -14,-35,-131, -23,16, 16,17,44),
                new Pose(  8, 2,   9,-32, -87, -21,23, 17,21,52),
                new Pose( 20, 5,  20,-15, -33, -22,29, 18,27,55),
                new Pose( 32,10,  19,  2,  13, -23,32, 19,32,53),
                new Pose( 34,14,  13,  8,  20, -22,32, 19,32,37)
            },
            new [] {
                new Pose( -7, 5,   9, -1,-31, -18,32, 15,32,10),
                new Pose(-16, 2,   4,-12,-66, -20,32, 14,29, 4),
                new Pose( -6, 2,   7, -7,-52, -18,32, 14,32, 3)
            },
            new [] { // Pivot through the original back view, point trailing.
                new Pose( 16, 6,  21, -5, 16, -20,30, 14,32,36),
                new Pose(  4, 3,  16, -7, 26, -11,27, 10,32,17)
            },
            new [] { // The moonlit return cut starts at the waterline.
                new Pose(  5, 1,   9, -2,-17, -18,32, 15,32, 4),
                new Pose( 11, 4,   7,  2,  3, -18,32, 16,32, 6),
                new Pose( 19, 8,   3,  6, 15, -19,32, 16,32,10),
                new Pose( 23,10,  -2,  9, 19, -21,32, 17,32,14),
                new Pose( 27,11,  -6, 11, 20, -22,32, 17,32,22),
                new Pose( 25, 9,  11,  8, 18, -23,32, 17,32,33),
                new Pose( 19, 6,  13,  2,  0, -23,30, 16,32,38),
                new Pose(  9, 2,  15,-16,-41, -20,29, 16,32,42),
                new Pose( -1, 0,   7,-24,-72, -15,29, 14,32,40),
                new Pose( -6,-1,   2,-25,-99, -15,31, 12,32,31)
            },
            new [] {
                new Pose(21,8, 10, -3,-15, -25,32, 18,30,43),
                new Pose(24,4, 18,-13,-27, -29,26, 17,32,63),
                new Pose(22,3, 19,-14,-31, -30,27, 19,32,58),
                new Pose(15,5, 18,-12,-25, -25,32, 20,32,38)
            },
            new [] {
                new Pose(31, 9, 11,  2,13, -25,32, 18,30,43),
                new Pose(38, 9, 22,  4,20, -29,26, 17,32,63),
                new Pose(36,10, 22,  5,23, -30,27, 19,32,58),
                new Pose(31,10, 20,  6,22, -25,32, 20,32,38)
            },
            new [] { // The back knee touches the stone. The near hand closes over the locket.
                new Pose(  8, 2,  12, -2,-16, -18,32, 14,32,13),
                new Pose( 14, 7,  16,  3, -3, -20,32, 15,32,16),
                new Pose( 18,11,  17,  6,  9, -21,32, 16,32,16),
                new Pose( 23,14,  18,  9, 15, -22,32, 16,32,10),
                new Pose( 30,16,  20, 12, 16, -22,32, 16,32, 8),
                new Pose( 36,16,  20, 12, 16, -22,32, 16,32, 5),
                new Pose( 29,16,  20, 12, 16, -22,32, 16,32, 7),
                new Pose( 15,15,  19,  9, 13, -22,32, 16,32,12),
                new Pose(  7,10,  18,  5,  4, -21,32, 16,32,20),
                new Pose( -3, 4,  13,  0,-15, -19,32, 14,32,27)
            },
            new [] { // Cut across the body on the return pass.
                new Pose( 11, 7,  -4,-17,-145, -22,32, 16,32,24),
                new Pose( 22, 7,   2,-23,-113, -25,30, 17,32,39),
                new Pose( 30, 8,  17,-19, -66, -28,24, 19,32,59),
                new Pose( 35, 9,  24, -8, -21, -30,23, 20,32,66),
                new Pose( 33,11,  24,  3,   9, -28,26, 22,32,54),
                new Pose( 24,10,  16,  8,  17, -25,31, 21,32,38)
            },
            new [] { // Lift, hold at the apex, then drive down in a few frames.
                new Pose(  8, 5,  12,  1, -28, -17,32, 16,32,18),
                new Pose(  2, 3,  13,-10, -53, -16,32, 16,32,10),
                new Pose( -4, 1,  10,-18, -72, -16,32, 15,32, 6),
                new Pose( -9, 0,   5,-26, -91, -15,32, 15,32, 3),
                new Pose(-14, 0,  -2,-29,-115, -15,32, 15,32, 5),
                new Pose(-16, 1,  -5,-30,-123, -16,32, 15,32, 9),
                new Pose( -5, 0,   7,-28, -99, -18,32, 18,32,18),
                new Pose( 12, 3,  19,-19, -62, -20,32, 19,32,30),
                new Pose( 22, 7,  23, -7, -23, -22,32, 21,32,42),
                new Pose( 34,12,  23,  7,  19, -22,32, 21,32,48),
                new Pose( 37,14,  20, 12,  18, -22,32, 21,32,35)
            },
            new [] { // Continue RisingCut without resetting the grip. Cast on the way back down.
                new Pose( -6,-1,   2,-25, -99, -15,31, 12,32,31),
                new Pose( -9,-1,   0,-26,-107, -15,32, 12,32,24),
                new Pose(-12,-2,  -2,-28,-115, -16,32, 12,32,17),
                new Pose(-14,-2,  -4,-29,-121, -17,32, 13,32,12),
                new Pose(-13,-1,  -5,-30,-125, -17,32, 13,32, 9),
                new Pose( -3, 0,   8,-25, -85, -17,32, 15,32,17),
                new Pose( 13, 3,  16,-12, -42, -19,32, 18,32,34),
                new Pose( 26, 7,  13,  2,   0, -21,32, 21,32,52),
                new Pose( 35,11,  16,  6,  15, -23,32, 23,32,60),
                new Pose( 40,15,  14,  8,  24, -24,32, 23,32,54),
                new Pose( 34,13,  12,  7,  21, -23,32, 22,32,40)
            },
            new [] { // Stumble back, plant the sword, fold one knee, let go.
                new Pose( -5, 1,  10, -8,-51, -13,31, 16,32, 8),
                new Pose(-17, 0,   6,-13,-65, -16,27, 18,32,-7),
                new Pose(-23,-1,   4,-16,-52, -20,28, 20,32,-9),
                new Pose(-16, 2,  11,-12,-26, -22,32, 19,30,-6),
                new Pose( -6, 5,  16, -9,  0, -21,32, 14,28, 1),
                new Pose(  3, 6,  19,-11, 18, -18,32, 13,32, 8),
                new Pose(  7, 4,  21,-16, 38, -18,32, 14,32,12),
                new Pose( 10, 5,  22,-14, 58, -18,32, 14,32,14),
                new Pose( 14, 8,  22, -9, 70, -19,32, 14,32,17),
                new Pose( 16,11,  22, -9, 70, -20,32, 15,32,17),
                new Pose( 17,15,  22, -9, 70, -22,32, 16,32,13),
                new Pose( 22,17,  22, -9, 70, -22,32, 16,32, 9),
                new Pose( 18,16,  22, -9, 70, -22,32, 16,32, 5),
                new Pose( 16,15,  22, -9, 70, -22,32, 16,32, 3),
                new Pose( 22,16,  22, -9, 70, -22,32, 16,32, 2),
                new Pose( 30,17,  22, -9, 70, -22,32, 16,32, 1),
                new Pose( 36,18,  22, -9, 70, -22,32, 16,32, 0),
                new Pose( 39,18,  22, -9, 70, -22,32, 16,32, 0)
            }
        };

        const int AshFrames=14;
        static Frame[][] clips;
        internal static Sprite PlantedBlade { get; private set; }
        internal static Vector2 Hilt(bool left)
        {
            var grip=poses[(int)Clip.Farewell][^1].grip;
            return new Vector2(left?-grip.x:grip.x,-grip.y-5)*FerryStage.PixelSize;
        }
        internal static Frame At(Clip clip,float progress)
        {
            var frames=clips[(int)clip];
            int count=poses[(int)clip].Length;
            return frames[Mathf.Clamp((int)(progress*count),0,count-1)];
        }

        internal static Frame Dissolve(float t) =>
            clips[(int)Clip.Farewell][poses[(int)Clip.Farewell].Length-1+Mathf.RoundToInt(Mathf.Clamp01(t)*AshFrames)];

        // Build once, not on the combat tick. The same frame supplies the actor
        // and the water shader, including the arms and feet in the prediction.
        internal static void Prepare(FerryStage stage)
        {
            if(clips!=null && clips[0][0].sprite && PlantedBlade) return;
            var rig=new Rig(stage.attack[6],stage.attack[8]);
            clips=new Frame[poses.Length][];
            for(int i=0;i<poses.Length;i++)
            {
                clips[i]=new Frame[poses[i].Length+((Clip)i==Clip.Farewell?AshFrames:0)];
                for(int j=0;j<clips[i].Length;j++)
                    clips[i][j]=rig.Bake(poses[i][Mathf.Min(j,poses[i].Length-1)],(Clip)i,j);
            }
            PlantedBlade=rig.Bake(poses[(int)Clip.Farewell][^1],Clip.Farewell,0,bladeOnly:true).sprite;
            PlantedBlade.name="Oathblade in the shallows";
            rig.Finish();
        }

        sealed class Rig
        {
            const int W=208,H=152,X=W/2,Y=106,Columns=8;
            readonly Color32[] front, arm;
            readonly Color32[] canvas=new Color32[W*H];
            readonly Texture2D atlas;
            int tile;
            // Source coordinates are measured from the top left of an attack cell.
            static Color32[] Cut(Sprite s)
            {
                var r=s.rect;
                var rgba=s.texture.GetPixels((int)r.x,(int)r.y,180,100);
                var cut=new Color32[rgba.Length];
                for(int y=0;y<100;y++) for(int x=0;x<180;x++)
                    cut[y*180+x]=rgba[(99-y)*180+x];
                return cut;
            }

            public Rig(Sprite face,Sprite reach)
            {
                int count=AshFrames+1;
                foreach(var clip in poses) count+=clip.Length;
                atlas=new Texture2D(Columns*W,((count+Columns-1)/Columns)*H,TextureFormat.RGBA32,false) {
                    name="B16 movement",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
                };
                front=Cut(face); arm=Cut(reach);
                // Clear the old hand and blade behind the moving arms. Keep the
                // hood opening, three toggles, shoulder plate and sash intact.
                Color32 cloth=front[37*180+32], seam=front[39*180+42];
                for(int y=41;y<=59;y++) for(int x=18;x<46;x++)
                {
                    if(y<=54 && (x<30 || y>=50))
                        front[y*180+x]=x<21 || x>44 ? default : x<24 || x>=42 ? seam : cloth;
                    if(y>54 && x is 28 or 29) front[y*180+x]=front[y*180+31];
                }
                // Free the torn cape from the back boot in the turning frame.
                for(int y=66;y<=79;y++) for(int x=39;x<=72;x++)
                    if(arm[y*180+x].r<=arm[y*180+x].g) arm[y*180+x]=default;
            }

            internal void Finish() => atlas.Apply(false,true);

            static Vector2 Turn(Vector2 p,float deg)
            {
                float angle=deg*Mathf.Deg2Rad, c=Mathf.Cos(angle),s=Mathf.Sin(angle);
                return new Vector2(p.x*c-p.y*s,p.x*s+p.y*c);
            }

            // Inverse sampling keeps the pixel grid solid around a rotated joint.
            void Piece(Color32[] src,int left,int top,int w,int h,int px,int py,Vector2 joint,float angle)
            {
                Vector2 i=Turn(Vector2.right,angle),j=new Vector2(-i.y,i.x);
                Vector2 centre=joint+i*(left+w*.5f-px)+j*(top+h*.5f-py);
                float dx=(Mathf.Abs(i.x)*w+Mathf.Abs(j.x)*h)*.5f+1;
                float dy=(Mathf.Abs(i.y)*w+Mathf.Abs(j.y)*h)*.5f+1;
                for(int y=Mathf.Max(-Y,(int)(centre.y-dy));y<=centre.y+dy && y<H-Y;y++)
                    for(int x=Mathf.Max(-X,(int)(centre.x-dx));x<=centre.x+dx && x<W-X;x++)
                    {
                        var delta=new Vector2(x,y)-joint;
                        int u=px+Mathf.RoundToInt(Vector2.Dot(delta,i)),v=py+Mathf.RoundToInt(Vector2.Dot(delta,j));
                        if(u<left || u>=left+w || v<top || v>=top+h) continue;
                        var pixel=src[v*180+u];
                        if(pixel.a!=0) canvas[(H-1-Y-y)*W+X+x]=pixel;
                    }
            }

            // Two linked segments with a fixed bend direction for knees and elbows.
            static Vector2 Joint(Vector2 a,Vector2 b,float length,int bend)
            {
                Vector2 span=b-a;
                float height=Mathf.Sqrt(Mathf.Max(0,length*length-span.sqrMagnitude*.25f));
                return (a+b)*.5f+Vector2.Perpendicular(span.normalized)*(height*bend);
            }

            void Link(Vector2 a,Vector2 b,float radius,Color32 shade,Color32 light)
            {
                Vector2 d=b-a;
                float inv=1/Mathf.Max(d.sqrMagnitude,.01f);
                for(int y=(int)(Mathf.Min(a.y,b.y)-radius);y<=Mathf.Max(a.y,b.y)+radius;y++)
                    for(int x=(int)(Mathf.Min(a.x,b.x)-radius);x<=Mathf.Max(a.x,b.x)+radius;x++)
                    {
                        var v=new Vector2(x,y)-a;
                        var edge=v-d*Mathf.Clamp01(Vector2.Dot(v,d)*inv);
                        if(edge.sqrMagnitude<=radius*radius)
                            canvas[(H-1-Y-y)*W+X+x]=edge.x-edge.y>radius*.31f?light:shade;
                    }
            }

            void Leg(Vector2 hip,Vector2 ankle,bool near,bool kneeling)
            {
                var knee=Joint(hip,ankle,17,-1);
                if(kneeling && !near) knee=Vector2.Lerp(knee,new Vector2(-5,31),Mathf.InverseLerp(5,15,hip.y));
                var dark=front[65*180+25];
                Link(hip,knee,4.6f,dark,front[66*180+30]);
                Link(knee,ankle,3.7f,front[83*180+44],front[83*180+(near?48:46)]);
                Piece(front,near?42:12,86,11,5,near?46:16,87,ankle,0);
            }

            internal Frame Bake(Pose p,Clip clip,int index,bool bladeOnly=false)
            {
                System.Array.Clear(canvas,0,canvas.Length);
                Vector2 hip=new Vector2(0,p.drop), shoulder=hip+Turn(new Vector2(-8,-19),p.lean);
                bool farewell=clip==Clip.Farewell;
                Vector2 hand=p.grip;
                if(bladeOnly) Blade(p);
                else hand=Body(p,clip,index,hip,shoulder);
                if(farewell)
                {
                    // Submerge the tip at the waterline. Bake the last pose away
                    // from the boots up, on the same grid as the source pixels.
                    System.Array.Clear(canvas,0,(H-Y-36)*W);
                    int ash=index-poses[(int)clip].Length+1;
                    if(ash>0) Scatter(ash);
                }
                return Pack(p,clip,index,hip,hand);
            }

            Vector2 Body(Pose p,Clip clip,int index,Vector2 hip,Vector2 shoulder)
            {
                Vector2 hand=p.grip;
                bool farewell=clip==Clip.Farewell;
                Leg(hip+Vector2.left*5,p.back,false,clip==Clip.Vow || farewell);
                Leg(hip+Vector2.right*5,p.front,true,false);
                var collar=hip+Turn(new Vector2(-7,-14),p.lean);
                Piece(arm,39,43,34,37,61,43,collar,p.cape);
                if(clip==Clip.Vow)
                    hand=Vector2.Lerp(p.grip,hip+Turn(new Vector2(5,-14),p.lean),
                        Mathf.Clamp01(Mathf.Min(index,9-index)/3f));
                if(farewell)
                    hand=Vector2.Lerp(p.grip,hip+Turn(new Vector2(7,-13),p.lean),Mathf.InverseLerp(11,14,index));
                if(clip==Clip.Turn)
                {
                    var grip=p.grip;
                    Link(hip+new Vector2(6,-15),grip,3.6f,arm[43*180+81],arm[39*180+81]);
                    Piece(arm,47,16,26,44,60,55,hip,p.lean);
                    Piece(arm,91,34,8,16,94,41,grip,p.blade);
                    int shorten=index==0?22:48;
                    Piece(arm,99+shorten,39,66-shorten,5,94+shorten,41,grip,p.blade);
                }
                else
                {
                    Arms(p,hip,shoulder,hand,farewell?Mathf.InverseLerp(14,17,index):0);
                    if(!farewell || index<poses[(int)clip].Length) Blade(p);
                }
                return hand;
            }

            Frame Pack(Pose p,Clip clip,int index,Vector2 hip,Vector2 hand)
            {
                int x=tile%Columns*W,y=tile/Columns*H;
                tile++;
                atlas.SetPixels32(x,y,W,H,canvas);
                var sprite=Sprite.Create(atlas,new Rect(x,y,W,H),new Vector2(.5f,(H-Y+5f)/H),
                    FerryStage.PixelsPerUnit,0,SpriteMeshType.FullRect);
                sprite.name="B16 "+clip+" "+index;
                var eye=hip+Turn(new Vector2(2,-28),p.lean);
                Vector2 Local(Vector2 point) => new Vector2(point.x,-point.y-5)*FerryStage.PixelSize;
                var axis=Turn(Vector2.right,p.blade);
                return new Frame(sprite,Local(eye),Local(p.grip+axis*5),Local(p.grip+axis*70),Local(hand));
            }

            void Scatter(int frame)
            {
                for(int i=0;i<canvas.Length;i++)
                {
                    if(canvas[i].a==0) continue;
                    int noise=((i*73)^(i/W*3571)^(i*i>>4))&15;
                    int edge=i/W-(H-Y-36)+noise-frame*6;
                    if(edge<0) canvas[i]=default;
                    else if(edge<4) canvas[i]=new Color32(159,229,255,255);
                    else if(edge<10) canvas[i]=new Color32(62,155,213,245);
                }
            }

            void Arms(Pose p,Vector2 hip,Vector2 shoulder,Vector2 hand,float release)
            {
                var farShoulder=hip+Turn(new Vector2(6,-17),p.lean);
                var other=p.grip-Turn(Vector2.right*5,p.blade);
                other=Vector2.Lerp(other,hip+new Vector2(14,8),release);
                var farElbow=Joint(farShoulder,other,11,1);
                Link(farShoulder,farElbow,3.2f,arm[43*180+81],arm[41*180+84]);
                Link(farElbow,other,3,arm[43*180+81],arm[41*180+84]);
                Piece(front,18,16,28,44,34,55,hip,p.lean);
                var elbow=Joint(shoulder,hand,12,1);
                Link(shoulder,elbow,3.7f,arm[43*180+81],arm[39*180+81]);
                Link(elbow,hand,3.2f,arm[43*180+83],arm[41*180+84]);
                Piece(front,20,32,12,10,26,37,shoulder,p.lean);
            }

            void Blade(Pose p) => Piece(arm,91,34,74,16,94,41,p.grip,p.blade);
        }
    }
}
