using UnityEngine;

namespace Cinderport
{
    // Procedural pixel-art props and creatures for post-boss world rebirths.
    // Built once at 16 PPU to match WorkshopArt and HarborFestival without new image assets.
    internal static class HarborRebirthArt
    {
        static readonly Color32[] Palette = System.Array.ConvertAll(new[] {
            0x000000, // 0 transparent (unused)
            0x23172d, // 1 ink outline
            0x26756f, // 2 slime deep teal
            0x48c2a8, // 3 slime mint mid
            0x9bf5df, // 4 slime mint light
            0xffffff, // 5 specular white
            0xd98f32, // 6 gold mid
            0xffe37e, // 7 gold bright
            0x4f2b35, // 8 dark wood / iron
            0x874e38, // 9 warm wood
            0xc77b47, // 10 light wood / copper
            0x284e82, // 11 crystal deep blue
            0x4da0eb, // 12 crystal mid sky
            0xa7ecff, // 13 crystal highlight
            0x6a4f8a, // 14 crystal violet facet
            0x366642, // 15 leaf deep
            0x64a852, // 16 leaf bright
            0xc73c68, // 17 rose deep
            0xf77ea3, // 18 rose petal
            0xffd0df, // 19 rose pale
            0xd94226, // 20 ember red
            0xff8e36, // 21 ember orange
            0xfff0a8, // 22 furnace core
            0x5c6070, // 23 steel / stone mid
            0x9299ad, // 24 steel light
            0x393c4a, // 25 iron dark
            0xb83848, // 26 silk crimson
            0xf2d7a7, // 27 canvas cream
            0x3d88a8  // 28 water teal
        }, n => new Color32((byte)(n >> 16), (byte)(n >> 8), (byte)n, 255));

        static Sprite Draw(int w, int h, System.Action<Canvas> paint, float pivotY = 0f, float ppu = 16f)
        {
            var c = new Canvas(w, h);
            paint(c);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            tex.SetPixels32(c.pixels);
            tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, pivotY), ppu, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        sealed class Canvas
        {
            internal readonly Color32[] pixels;
            readonly int w, h;

            internal Canvas(int width, int height)
            {
                w = width;
                h = height;
                pixels = new Color32[w * h];
            }

            internal void Px(int x, int y, int ink, byte alpha = 255)
            {
                if ((uint)x >= (uint)w || (uint)y >= (uint)h) return;
                var c = Palette[ink];
                c.a = alpha;
                pixels[y * w + x] = c;
            }

            internal void Box(int x, int y, int bw, int bh, int ink, byte alpha = 255)
            {
                for (int j = y; j < y + bh; j++)
                    for (int i = x; i < x + bw; i++)
                        Px(i, j, ink, alpha);
            }

            internal void Disc(int cx, int cy, int r, int ink, byte alpha = 255)
            {
                for (int j = -r; j <= r; j++)
                    for (int i = -r; i <= r; i++)
                        if (i * i + j * j <= r * r) Px(cx + i, cy + j, ink, alpha);
            }

            internal void Oval(int cx, int cy, int rx, int ry, int ink, byte alpha = 255)
            {
                if (rx <= 0 || ry <= 0) return;
                for (int j = -ry; j <= ry; j++)
                    for (int i = -rx; i <= rx; i++)
                    {
                        float nx = i / (float)rx, ny = j / (float)ry;
                        if (nx * nx + ny * ny <= 1f) Px(cx + i, cy + j, ink, alpha);
                    }
            }
        }

        // ---------- 1. Friendly Little Slimes ----------

        static Sprite MakeSlime(bool crowned, bool hopping)
        {
            int w = 18, h = crowned ? 20 : 16;
            return Draw(w, h, c =>
            {
                int cy = hopping ? 7 : 6;
                int rx = hopping ? 6 : 7;
                int ry = hopping ? 6 : 5;
                c.Oval(9, cy, rx + 1, ry + 1, 1);
                c.Oval(9, cy, rx, ry, 2);
                c.Oval(9, cy + 1, rx - 1, ry - 1, 3);
                c.Oval(8, cy + 2, rx - 3, ry - 2, 4);
                // Flatten base slightly when seated
                if (!hopping) c.Box(3, 1, 12, 2, 2);
                c.Box(4, 0, 10, 1, 1);
                // Gloss & cheerful eyes
                c.Box(6, cy + 3, 2, 1, 5);
                c.Box(6, cy, 1, 2, 1);
                c.Box(11, cy, 1, 2, 1);
                c.Px(6, cy + 1, 5);
                c.Px(11, cy + 1, 5);
                // Little blush dots
                c.Px(5, cy - 1, 18);
                c.Px(12, cy - 1, 18);
                if (crowned)
                {
                    int top = cy + ry + 1;
                    c.Box(5, top, 8, 3, 1);
                    c.Box(6, top, 6, 2, 6);
                    c.Px(6, top + 2, 7);
                    c.Px(9, top + 3, 7);
                    c.Px(11, top + 2, 7);
                    c.Box(7, top + 1, 4, 1, 7);
                }
            }, 0f, 18f);
        }

        internal static readonly Sprite SlimeIdle = MakeSlime(false, false);
        internal static readonly Sprite SlimeHop = MakeSlime(false, true);
        internal static readonly Sprite CrownSlimeIdle = MakeSlime(true, false);
        internal static readonly Sprite CrownSlimeHop = MakeSlime(true, true);

        // ---------- 2. Caravan Wagon Wheel & Silk Banner ----------

        internal static readonly Sprite CaravanCart = Draw(44, 30, c =>
        {
            // Canvas awning arch
            c.Box(4, 12, 36, 15, 1);
            c.Box(5, 13, 34, 13, 27);
            for (int x = 6; x < 38; x += 6) c.Box(x, 13, 3, 13, 26);
            c.Box(3, 11, 38, 3, 1);
            c.Box(4, 12, 36, 1, 7);
            // Wooden wagon bed
            c.Box(4, 5, 36, 7, 1);
            c.Box(5, 6, 34, 5, 9);
            c.Box(6, 9, 32, 1, 10);
            // Twin spoked wheels
            for (int wx = 11; wx <= 33; wx += 22)
            {
                c.Disc(wx, 5, 5, 1);
                c.Disc(wx, 5, 4, 8);
                c.Disc(wx, 5, 2, 10);
                c.Px(wx, 5, 7);
            }
        });

        internal static readonly Sprite SilkBanner = Draw(14, 28, c =>
        {
            c.Box(6, 0, 2, 27, 1);
            c.Box(6, 1, 1, 25, 9);
            c.Box(2, 23, 10, 3, 1);
            c.Box(3, 24, 8, 1, 7);
            c.Box(3, 11, 8, 12, 1);
            c.Box(4, 12, 6, 10, 26);
            c.Box(5, 14, 4, 6, 6);
            c.Box(6, 15, 2, 4, 7);
            c.Box(4, 10, 2, 2, 26);
            c.Box(8, 10, 2, 2, 26);
        });

        // ---------- 3. Morning Light Sunbeam & Dawn Pedestal ----------

        internal static readonly Sprite Sunbeam = Draw(28, 48, c =>
        {
            for (int y = 0; y < 48; y++)
            {
                float fy = y / 47f;
                int shift = Mathf.RoundToInt(fy * 10f);
                int half = 6 + Mathf.RoundToInt((1f - fy) * 3f);
                int cx = 9 + shift;
                for (int x = cx - half; x <= cx + half; x++)
                {
                    float edge = 1f - Mathf.Abs(x - cx) / (float)(half + 1);
                    float fade = Mathf.Sin(fy * Mathf.PI) * edge;
                    byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(fade * 95f), 0, 255);
                    if (a > 2) c.Px(x, y, 22, a);
                }
            }
        }, 0f, 12f);

        internal static readonly Sprite DawnPedestal = Draw(18, 28, c =>
        {
            c.Box(3, 0, 12, 4, 1);
            c.Box(4, 1, 10, 2, 23);
            c.Box(6, 4, 6, 12, 1);
            c.Box(7, 4, 4, 11, 24);
            c.Box(4, 15, 10, 9, 1);
            c.Box(5, 16, 8, 7, 6);
            c.Box(6, 17, 6, 5, 22);
            c.Box(7, 18, 4, 3, 5);
            c.Box(5, 24, 8, 3, 1);
            c.Box(6, 25, 6, 1, 7);
        });

        // ---------- 4. Crystal Veins & Mine Signpost ----------

        static Sprite MakeCrystalVein(bool rich)
        {
            return Draw(26, 24, c =>
            {
                // Dark rocky base
                c.Oval(13, 4, 11, 4, 1);
                c.Oval(13, 5, 10, 3, 25);
                c.Oval(12, 6, 8, 2, 23);
                if (!rich)
                {
                    c.Box(9, 6, 3, 3, 11);
                    c.Box(15, 6, 2, 2, 11);
                    return;
                }
                // Central prism spire
                c.Box(10, 6, 6, 15, 1);
                c.Box(11, 6, 4, 14, 11);
                c.Box(12, 7, 3, 12, 12);
                c.Box(12, 10, 2, 8, 13);
                c.Px(13, 19, 5);
                // Left crystal shard
                c.Box(5, 6, 5, 10, 1);
                c.Box(6, 7, 3, 8, 14);
                c.Box(7, 8, 2, 6, 12);
                c.Px(7, 14, 13);
                // Right crystal shard
                c.Box(16, 6, 5, 11, 1);
                c.Box(17, 7, 3, 9, 11);
                c.Box(17, 8, 2, 7, 13);
                c.Px(18, 15, 5);
            });
        }

        internal static readonly Sprite CrystalVeinFull = MakeCrystalVein(true);
        internal static readonly Sprite CrystalVeinSpent = MakeCrystalVein(false);

        internal static readonly Sprite MineSign = Draw(26, 32, c =>
        {
            // Post
            c.Box(11, 0, 4, 29, 1);
            c.Box(12, 1, 2, 27, 9);
            // Arrow board pointing west/left
            c.Box(2, 17, 21, 9, 1);
            c.Box(3, 18, 19, 7, 9);
            c.Box(4, 19, 17, 5, 10);
            c.Box(5, 21, 11, 1, 27);
            c.Px(4, 21, 7);
            c.Px(5, 22, 7);
            c.Px(5, 20, 7);
            // Hanging crystal lamp on right arm
            c.Box(15, 27, 8, 2, 1);
            c.Box(19, 12, 4, 5, 1);
            c.Box(20, 13, 2, 3, 13);
            c.Px(20, 15, 5);
            // Small crystal outcrop at base
            c.Box(6, 1, 4, 6, 1);
            c.Box(7, 2, 2, 4, 12);
            c.Px(7, 5, 13);
        });

        // ---------- 5. Blooming Garden Bower & Butterflies ----------

        static Sprite MakeBloomBower(bool rich)
        {
            return Draw(28, 24, c =>
            {
                c.Oval(14, 5, 12, 4, 1);
                c.Oval(14, 6, 11, 4, 15);
                c.Oval(14, 8, 9, 4, 16);
                if (!rich) return;
                // Rose & marigold blossoms
                void Blossom(int x, int y, int mid, int light)
                {
                    c.Disc(x, y, 3, 1);
                    c.Disc(x, y, 2, mid);
                    c.Px(x, y + 1, light);
                    c.Px(x, y, 7);
                }
                Blossom(8, 10, 17, 18);
                Blossom(14, 13, 18, 19);
                Blossom(20, 10, 17, 18);
                Blossom(11, 7, 6, 7);
                Blossom(17, 7, 18, 19);
            });
        }

        internal static readonly Sprite BloomBowerFull = MakeBloomBower(true);
        internal static readonly Sprite BloomBowerPicked = MakeBloomBower(false);

        internal static readonly Sprite ButterflyOpen = Draw(10, 8, c =>
        {
            c.Box(4, 1, 2, 6, 1);
            c.Box(1, 3, 3, 4, 18);
            c.Box(6, 3, 3, 4, 18);
            c.Box(2, 1, 2, 2, 7);
            c.Box(6, 1, 2, 2, 7);
            c.Px(2, 5, 19);
            c.Px(7, 5, 19);
        }, .5f, 18f);

        internal static readonly Sprite ButterflyClosed = Draw(10, 8, c =>
        {
            c.Box(4, 1, 2, 6, 1);
            c.Box(3, 3, 1, 4, 18);
            c.Box(6, 3, 1, 4, 18);
            c.Px(3, 5, 7);
            c.Px(6, 5, 7);
        }, .5f, 18f);

        // ---------- 6. Kiln Living-Coal Hearth & Master Anvil ----------

        internal static readonly Sprite KilnHearth = Draw(34, 30, c =>
        {
            // Stone masonry kiln body
            c.Box(2, 0, 30, 22, 1);
            c.Box(3, 1, 28, 20, 25);
            c.Box(4, 2, 26, 18, 23);
            // Chimney cap
            c.Box(8, 21, 18, 8, 1);
            c.Box(9, 22, 16, 6, 25);
            c.Box(7, 27, 20, 3, 1);
            c.Box(8, 28, 18, 1, 24);
            // Glowing living-coal firebox arch
            c.Box(8, 4, 18, 12, 1);
            c.Box(9, 5, 16, 10, 20);
            c.Box(11, 6, 12, 8, 21);
            c.Box(13, 7, 8, 5, 7);
            c.Box(15, 8, 4, 3, 22);
        });

        internal static readonly Sprite MasterAnvil = Draw(26, 20, c =>
        {
            // Timber stump base
            c.Box(6, 0, 14, 9, 1);
            c.Box(7, 1, 12, 7, 8);
            c.Box(8, 2, 10, 5, 9);
            // Iron anvil waist and horn
            c.Box(8, 8, 10, 4, 1);
            c.Box(9, 9, 8, 3, 25);
            c.Box(2, 12, 22, 6, 1);
            c.Box(3, 13, 20, 4, 23);
            c.Box(5, 16, 16, 1, 24);
            // Glowing hot ingot resting on top
            c.Box(9, 17, 8, 2, 21);
            c.Box(11, 17, 4, 1, 22);
        });

        internal static readonly Sprite QuenchTrough = Draw(22, 14, c =>
        {
            c.Box(1, 0, 20, 12, 1);
            c.Box(2, 1, 18, 10, 9);
            c.Box(3, 7, 16, 4, 28);
            c.Box(5, 8, 12, 2, 13);
            c.Box(7, 9, 5, 1, 5);
        });

        // ---------- 7. Sea-Lane Lantern Buoy & Wake ----------

        internal static readonly Sprite SeaBuoy = Draw(16, 24, c =>
        {
            // Water ring
            c.Oval(8, 3, 7, 2, 13, 160);
            // Painted float hull
            c.Oval(8, 6, 5, 4, 1);
            c.Oval(8, 6, 4, 3, 26);
            c.Box(5, 6, 6, 2, 27);
            // Lantern cage
            c.Box(6, 10, 4, 9, 1);
            c.Box(7, 11, 2, 7, 7);
            c.Box(7, 13, 2, 3, 22);
            c.Box(5, 18, 6, 3, 1);
            c.Box(6, 19, 4, 1, 24);
        });

        internal static readonly Sprite ShipWake = Draw(24, 8, c =>
        {
            c.Box(2, 3, 20, 2, 13, 150);
            c.Box(6, 2, 14, 1, 5, 130);
            c.Box(10, 5, 10, 1, 5, 110);
        }, .5f, 16f);
    }
}
