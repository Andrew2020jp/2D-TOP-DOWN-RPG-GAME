using UnityEngine;
using W = Cinderport.HarborArmory;

namespace Cinderport
{
    // The parry owns the hit. These short-lived images never spawn an attack
    // prefab, charge ammunition, start a cooldown or deal a second hit.
    public sealed partial class HeroDefense
    {
        static Color CounterTint(int id) => id switch {
            W.Staff => new Color(.84f,.59f,1),
            W.Bow => new Color(.62f,1,.67f),
            W.BroadSword => new Color(.78f,.9f,1),
            W.GoldGun => PerfectColor,
            W.Spear => new Color(1,.47f,.42f),
            W.Scattergun => new Color(1,.7f,.36f),
            W.TwinDaggers => new Color(1,.51f,.75f),
            W.KilnHammer => new Color(1,.44f,.18f),
            W.TideBoomerang => new Color(.28f,1,.83f),
            W.Oathblade => new Color(.48f,.82f,1f),
            W.FrostGrimoire => new Color(.53f,.87f,1),
            _ => CounterColor
        };

        void CounterLane(Vector2 origin, Vector2 axis, Quaternion rotation, float reach, Color tint)
        {
            Sprite sprite;
            float length, width;
            switch (committedWeapon)
            {
                case W.Bow: sprite = CounterPoseArt.Arrow; length = 1.25f; width = .8f; break;
                case W.GoldGun: sprite = ArmoryArt.Pellet; length = 1.6f; width = 1.25f; break;
                case W.Spear: sprite = BossArt.CounterWave; length = .36f; width = .65f; break;
                case W.Scattergun: sprite = ArmoryArt.Pellet; length = width = .92f; break;
                case W.FrostGrimoire: sprite = ArmoryArt.FrostShard; length = 1.5f; width = 1.1f; break;
                default: return;
            }
            float distance = InlandCombat.WallDistance(origin, axis, reach, transform, airborne:W.RangedWeapon(committedWeapon));
            if (distance < .65f) return;
            var start = origin + axis * Mathf.Min(.84f, distance);
            var end = origin + axis * distance;
            var scale = new Vector3(length, width, 1);
            Spawn(sprite, start, end, scale, scale, rotation, Color.white, Bright ? 1f : .8f, .22f, 5).fadeSlow = true;
            float thickness = committedWeapon == W.Spear ? .11f : .055f;
            Spawn(BossArt.Square, start, (start + end) * .5f, new Vector3(.18f, thickness, 1),
                new Vector3((end-start).magnitude, thickness * .45f, 1), rotation, tint,
                Bright ? .95f : .6f, .23f, 4).fadeSlow = true;
        }

        void CounterEffects(W.Counter move, Vector2 origin, Vector2 dir, float angle, Color tint)
        {
            Spawn(BossArt.Ring, origin, .5f, move.radius * 2, tint, Bright ? .95f : .5f, .32f, -1);
            if (Bright) Spawn(BossArt.SoftDisc, origin, .6f, 2.8f, Color.Lerp(tint, Color.white, .62f), .55f, .2f, -1);
            Vector2 cut = (Vector2)transform.position + dir * .8f;
            var rotation = Quaternion.Euler(0, 0, angle);
            switch (committedWeapon)
            {
                case W.Sword:
                case W.BroadSword:
                    bool heavy = committedWeapon == W.BroadSword;
                    Spawn(BossArt.CounterWave, cut, origin + dir * (move.reach - .62f),
                        new Vector3(.65f, 1.2f, 1), new Vector3(heavy ? 2.5f : 1.24f, heavy ? 5.1f : move.width * 1.15f, 1),
                        rotation, heavy ? tint : PerfectColor, Bright ? 1f : .64f, heavy ? .3f : .23f, 5).fadeSlow = true;
                    if (Bright)
                        Spawn(BossArt.CounterWave, cut - dir * .1f, cut + dir * .24f,
                            new Vector3(.65f, 1f, 1), new Vector3(.86f, 1.8f, 1), rotation, Color.white, .9f, .14f, -1);
                    Play("whoosh", .65f, heavy ? .81f : 1.65f);
                    Play("buckler", .3f, heavy ? .84f : 1.65f);
                    break;
                case W.TwinDaggers:
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        var slash = Quaternion.Euler(0, 0, angle + sign * 44);
                        Spawn(BossArt.Square, cut, origin + dir * 1.45f, new Vector3(.25f,.16f,1),
                            new Vector3(2.8f,.045f,1), slash, sign == 1 ? tint : Color.white,
                            Bright ? 1f : .6f, .2f, 5).fadeSlow = true;
                        Spawn(ArmoryArt.Cut, origin, cut, Vector3.one, Vector3.one * 2.4f,
                            slash, tint, .85f, .24f, 5);
                    }
                    Play("whoosh", .6f, 2); Play("chime", .34f, 1.8f);
                    break;
                case W.Staff:
                case W.KilnHammer:
                    bool magic = committedWeapon == W.Staff;
                    for (int i = 0; i < 8; i++)
                    {
                        var spin = Quaternion.Euler(0,0,angle + 45*i);
                        Vector2 outward = spin * Vector2.right;
                        Spawn(magic ? BossArt.CounterWave : BossArt.Square,
                            origin + outward * .55f, origin + outward * (move.radius - .35f),
                            new Vector3(.25f,.3f,1), new Vector3(.7f,magic ? 1.4f : .13f,1),
                            spin, tint, Bright ? .9f : .55f, .3f, 3).fadeSlow = true;
                    }
                    Spawn(BossArt.Ring, origin, .25f, move.radius * 1.45f, magic ? Color.white : PerfectColor, .6f, .25f, -1);
                    Play(magic ? "starlight" : "boom", .58f, magic ? 1.1f : .8f);
                    break;
                case W.TideBoomerang:
                    Spawn(BossArt.Ring, origin + dir * (move.reach * .6f), .35f, move.width, tint, .7f, .26f, -1);
                    Play("splash", .55f, 1.45f); Play("whoosh", .42f, 1.35f);
                    break;
                case W.Oathblade:
                    Spawn(ArmoryArt.Cut, cut, cut+dir*.36f, Vector3.one*1.2f, Vector3.one*2.8f,
                        rotation, Color.white, Bright ? .94f : .62f, .16f, 5);
                    Play("moon breath", .44f, 1.24f); Play("whoosh", .46f, 1.12f);
                    break;
                case W.Spear: Play("whoosh", .55f, 1.28f); Play("buckler", .35f, 1.2f); break;
                case W.Bow: Play("blip", .34f, 1.6f); Play("whoosh", .42f, 1.9f); break;
                case W.FrostGrimoire: Play("chime", .55f, 1.38f); Play("sizzle", .28f, 1.2f); break;
                case W.GoldGun:
                case W.Scattergun:
                    Spawn(BossArt.Ring, cut, .2f, 1.05f, tint, Bright ? .95f : .54f, .16f, 5);
                    Play("thud", .6f, committedWeapon == W.GoldGun ? 1.5f : .85f);
                    Play(committedWeapon == W.GoldGun ? "chime" : "sizzle", .42f, 1.65f);
                    break;
            }
        }
    }
}
