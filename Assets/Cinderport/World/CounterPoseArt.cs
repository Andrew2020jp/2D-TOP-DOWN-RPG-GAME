using UnityEngine;
using W = Cinderport.HarborArmory;

namespace Cinderport
{
    // Weapon-free layers of the traveler's counter poses. Each grip is measured
    // in sheet pixels, independent of camera zoom and the player's physics body.
    internal sealed class CounterPoseArt
    {
        readonly struct Pose
        {
            public readonly int centre, sole;
            public readonly Vector2 hand, offhand;
            public Pose(int x, int y, int hx, int hy, int ox, int oy)
            {
                centre = x; sole = y;
                hand = new Vector2(hx-x, y-hy)/224f - Vector2.up*.44f;
                offhand = new Vector2(ox-x, y-oy)/224f - Vector2.up*.44f;
            }
        }

        static readonly Pose[] poses = {
            new Pose(183,337,140,267,250,238), new Pose(522,337,653,226,556,238),
            new Pose(893,337,884,287,965,270), new Pose(1265,337,1269,256,1328,244),
            new Pose(183,692,120,615,249,578), new Pose(560,681,540,578,608,612),
            new Pose(910,688,877,631,959,614), new Pose(1270,692,1240,594,1319,584),
            new Pose(182,1055,247,943,105,965), new Pose(533,1063,657,908,477,972),
            new Pose(906,1057,997,965,842,990), new Pose(1270,1055,1334,949,1189,965)
        };

        static readonly Sprite[] frames = new Sprite[24];
        static readonly Sprite[] weapons = new Sprite[W.WeaponCount];
        static Sprite arrow;
        internal static Sprite Arrow => arrow ? arrow : (arrow = ArmoryArt.DrawGrid("Counter arrow", new[] {
            "...................k....",
            "kck...............ksk...",
            ".kck.............ksssk..",
            "..kwwwwwwwwwwwwwggssssk.",
            ".kck.............kmmmk..",
            "kck...............kmk...",
            "...................k...."
        }, 19));

        // The bow's backstep only changes the pose, never the collision position.
        static Vector2 Recoil(int frame) => frame == 1 ? new Vector2(-.17f,.055f) :
            frame == 5 ? Vector2.up * .17f : frame == 9 ? Vector2.down * .17f : Vector2.zero;

        internal static Sprite Frame(int id, int weapon)
        {
            var offset = weapon == W.Bow ? Recoil(id) : Vector2.zero;
            int index = offset == Vector2.zero ? id : id + 12;
            if (frames[index]) return frames[index];
            var p = poses[id];
            return frames[index] = HarborArt.TravelerSheetFrame("TravelerCounterGrip", index,
                new RectInt(id%4*362,id/4*362,362,362),
                p.centre - Mathf.RoundToInt(offset.x*224),p.sole + Mathf.RoundToInt(offset.y*224));
        }

        // The classic inventory icons face different directions and have no
        // common pivot. Use the armory palette and a grip pivot for these views.
        static Sprite Art(int id)
        {
            if (weapons[id]) return weapons[id];
            return weapons[id] = id switch {
                W.BroadSword => ArmoryArt.DrawGrid("Counter greatsword", new[] {
                    "......kk.......................",
                    "......kgk.kkkkkkkkkkkkkkkk.....",
                    "......kykksssssssssssssssskk...",
                    "......kgkpppppppppppppppssssk..",
                    "kk....kgkssssssssssssssssssssk.",
                    "kgk...kckmmibbbbbbbbbbbbbmmsssk",
                    "kk....kgkmmmmmmmmmmmmmmmmmmmkk.",
                    "......kgkddddddddddddddddddk...",
                    "......kykkkkkkkkkkkkkkkkkkk....",
                    "......kgk......................",
                    "......kk......................."
                }, 22,.145f),
                W.TwinDaggers => ArmoryArt.DrawGrid("Counter knife", new[] {
                    "....k.......kkkk",
                    "....kgkkkkkkskk.",
                    "....kgpppppssk..",
                    "kr..kymmmmmmk...",
                    "....kgkkkkkk....",
                    "....k..........."
                }, 22,.125f),
                W.Staff => ArmoryArt.DrawGrid("Counter staff", new[] {
                    "...................kkkk...",
                    "..................kgiygk..",
                    ".................kgipickk.",
                    "kkkkkkk.....kkkkkgipppcigk",
                    "kyuwwww.....wwwgygbcccbbgk",
                    "kkkkkkk.....kkkkkgibbbigk.",
                    ".................kgygggk..",
                    "..................kkkkk..."
                }, 18,.36f),
                W.GoldGun => ArmoryArt.DrawGrid("Counter gold", new[] {
                    ".....kk......kkk.",
                    "..kkkygkkkkkkygk.",
                    ".kyyyyyyyyyyyygk.",
                    ".kgggggogggggggk.",
                    "..kudddddddddddk.",
                    ".....kgk.kkkkkk..",
                    ".....kk..........",
                    ".kuuk............",
                    "kggk.............",
                    "kkk.............."
                }, 19,.19f,.36f),
                W.Bow => ArmoryArt.DrawGrid("Counter bow", new[] {
                    "k..........",
                    "kggk.......",
                    ".pkwkk.....",
                    "..pkuwk....",
                    "...pkuwk...",
                    "....pkwk...",
                    ".....pkgk..",
                    "......kggk.",
                    ".......kgk.",
                    "........kk.",
                    ".......kgk.",
                    "......kggk.",
                    ".....pkgk..",
                    "....pkwk...",
                    "...pkuwk...",
                    "..pkuwk....",
                    ".pkwkk.....",
                    "kggk.......",
                    "k.........."
                }, 16,.50f),
                _ => ArmoryArt.Icon(id)
            };
        }

        readonly SpriteRenderer main, second;
        internal CounterPoseArt(Transform root)
        {
            main = BossArt.NewSprite(root,"Counter weapon",null,Color.white,1);
            second = BossArt.NewSprite(root,"Counter offhand",null,Color.white,2);
        }

        internal void Hide() { main.enabled = second.enabled = false; }

        static void Place(SpriteRenderer item, SpriteRenderer body, Sprite art, Vector2 point,
            float angle, float scale, int layer)
        {
            bool left = body.flipX;
            item.enabled = body.enabled;
            item.sprite = art;
            item.sortingLayerID = body.sortingLayerID;
            item.sortingOrder = body.sortingOrder + layer;
            var tr = item.transform;
            tr.localPosition = new Vector3(left ? -point.x : point.x, point.y,0);
            tr.localRotation = Quaternion.Euler(0,0,left ? -angle : angle);
            tr.localScale = new Vector3(left ? -scale : scale,scale,1);
        }

        internal void Draw(SpriteRenderer body, int id, int frame, float t, Vector2 direction)
        {
            var p = poses[frame];
            int step = frame % 4;
            bool ready = step == 0, back = frame >= 8, side = frame < 4;
            var hand = p.hand;
            float aim = Mathf.Atan2(direction.y, body.flipX ? -direction.x : direction.x) * Mathf.Rad2Deg;
            // Turn vertical weapons slightly outwards to keep the face unobstructed.
            if (back) aim = Mathf.Clamp(aim,42,85);
            if (frame >= 4 && !back) aim = Mathf.Clamp(aim,-105,-55);
            float tilt = aim;
            float swing = Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.68f));
            float scale = 1;
            second.enabled = false;
            switch (id)
            {
                case W.Oathblade:
                    tilt = aim + Mathf.Lerp(-60,56,swing) - 45;
                    scale = .72f;
                    break;
                case W.BroadSword:
                    tilt = ready ? (back ? 60 : 112) : step == 3 ? (back ? 63 : 12) :
                        aim + Mathf.Lerp(40,-55,swing);
                    break;
                case W.TwinDaggers:
                    float cross = ready ? 95 : step == 3 ? -22 : Mathf.Lerp(65,-43,swing);
                    Place(second,body,Art(id),p.offhand,aim-cross,.9f,2);
                    scale = .9f;
                    tilt = aim + cross;
                    break;
                case W.Staff:
                    tilt = ready ? (back ? 74 : 105) : Mathf.Lerp(aim,side ? 14 : 78,Mathf.SmoothStep(0,1,t));
                    if (!side && !back) tilt = ready ? 117 : aim;
                    if (side && step >= 2) hand = p.offhand;
                    scale = .86f;
                    break;
                case W.Bow:
                    if (side && step != 1) hand = p.offhand + Vector2.right*.095f;
                    hand += Recoil(frame);
                    scale = .85f;
                    if (ready) Place(second,body,Arrow,hand + (Vector2)(Quaternion.Euler(0,0,aim)*Vector2.right)*.08f,aim,.8f,2);
                    break;
                case W.GoldGun:
                    tilt = ready || step == 3 ? (back ? 65 : -14) : aim + (step == 1 ? 13 : 2) * Mathf.Sin(t*Mathf.PI);
                    scale = .85f;
                    break;
                case W.Scattergun:
                    tilt = (ready || step == 3 ? (back ? 62 : -8) : aim + (step == 1 ? 32 : 7) * Mathf.Sin(t*Mathf.PI)) - 45;
                    scale = .77f;
                    break;
                case W.Spear:
                    tilt = (ready ? (back ? 63 : 102) : step == 3 && side ? 8 : aim) - 45;
                    scale = .94f;
                    break;
                case W.KilnHammer:
                    tilt = (ready ? (back ? 60 : 115) : step == 3 ? (back ? 55 : 6) :
                        Mathf.Lerp(aim+22, back ? 32 : -40,swing)) - 45;
                    scale = .93f;
                    break;
                case W.FrostGrimoire:
                    tilt = ready ? -10 : 12 * Mathf.Sin(t*2*Mathf.PI);
                    if (side && step >= 2) hand = p.offhand;
                    hand.x += side && !ready ? .17f : back ? .11f : -.12f;
                    hand.y += ready ? -.04f : .06f*Mathf.Sin(t*Mathf.PI);
                    scale = .53f;
                    break;
                case W.TideBoomerang:
                    float flight = Mathf.Clamp01(t/.88f);
                    tilt = ready ? 35 : -720*flight;
                    scale = .58f;
                    if (!ready)
                    {
                        var axis = new Vector2(body.flipX ? -direction.x : direction.x,direction.y);
                        float travel = Mathf.Sin(flight*Mathf.PI);
                        hand = Vector2.Lerp(hand,axis * W.Riposte(id).reach,travel)
                             + Vector2.Perpendicular(axis)*(.62f*Mathf.Sin(flight*2*Mathf.PI));
                    }
                    break;
            }
            if (id == W.Oathblade || id == W.Spear || id == W.Scattergun || id == W.KilnHammer)
            {
                float offset = id == W.Spear ? .22f : id == W.Scattergun ? .26f : .39f;
                hand += (Vector2)(Quaternion.Euler(0,0,tilt+45) * Vector2.right) * offset;
            }
            Place(main,body,Art(id),hand,tilt,scale,1);
        }
    }
}
