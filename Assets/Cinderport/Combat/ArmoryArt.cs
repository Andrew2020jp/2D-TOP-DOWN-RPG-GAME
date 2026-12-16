using System.Collections.Generic;
using UnityEngine;

namespace Cinderport
{
    // Crisp 24x24 pixel sprites and runtime WeaponInfo catalog for the armory weapons.
    // Built at runtime with zero external asset dependency so Unity Editor and standalone builds match.
    internal static class ArmoryArt
    {
        static readonly Dictionary<int, Sprite> icons = new Dictionary<int, Sprite>();
        static Sprite pellet, frostShard, cut, spearTip;

        static readonly Dictionary<char, Color32> Palette = new Dictionary<char, Color32>
        {
            { '.', new Color32(0, 0, 0, 0) },
            { 'k', new Color32(34, 24, 44, 255) },      // dark outline
            { 's', new Color32(198, 214, 230, 255) },   // bright steel
            { 'm', new Color32(126, 146, 170, 255) },   // mid steel
            { 'd', new Color32(72, 82, 104, 255) },     // dark iron
            { 'w', new Color32(158, 98, 60, 255) },     // warm wood
            { 'u', new Color32(102, 58, 38, 255) },     // dark wood
            { 'g', new Color32(246, 198, 86, 255) },    // gold / brass
            { 'y', new Color32(255, 242, 178, 255) },   // bright highlight
            { 'o', new Color32(246, 128, 46, 255) },    // molten ember
            { 'r', new Color32(212, 62, 68, 255) },     // crimson cloth
            { 'c', new Color32(94, 236, 224, 255) },    // sea-glass / frost cyan
            { 'b', new Color32(38, 126, 178, 255) },    // deep sea blue
            { 'i', new Color32(46, 54, 112, 255) },     // indigo cover
            { 'p', new Color32(196, 246, 255, 255) },   // ice white-cyan
        };

        internal static Sprite DrawGrid(string name, string[] rows, float ppu = 20f, float px = .5f, float py = .5f)
        {
            int h = rows.Length, w = rows[0].Length;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                string row = rows[y];
                for (int x = 0; x < w; x++)
                    pixels[(h - 1 - y) * w + x] = Palette.TryGetValue(row[x], out var c) ? c : Palette['.'];
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            var sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(px, py), ppu, 0, SpriteMeshType.FullRect);
            sp.name = name;
            sp.hideFlags = HideFlags.DontSave;
            return sp;
        }

        internal static Sprite Icon(int weaponId)
        {
            if (icons.TryGetValue(weaponId, out var cached) && cached) return cached;
            Sprite sp = null;
            switch (weaponId)
            {
                case HarborArmory.Oathblade:
                    sp = DrawGrid("OathbladeIcon", new[] {
                        ".....................kkk",
                        "....................kppk",
                        "...................kpssk",
                        "..................kpsmk.",
                        ".................kpsmk..",
                        "................kpsmk...",
                        "...............kpsmk....",
                        "..............kpsmk.....",
                        ".............kpsmk......",
                        "............kpsmk.......",
                        "...........kpsmk........",
                        "..........kpsmk.........",
                        ".........kpsmk..........",
                        "....kk..kpsmk...........",
                        "....kskkpsmk............",
                        "....kmskcmk.............",
                        ".....kmygsk.............",
                        ".....kdkgmsk............",
                        "....kwkkkksk............",
                        "...kuk...kkk............",
                        "..kwk...................",
                        ".ksk....................",
                        ".kmk....................",
                        "..k....................."
                    }, 16);
                    break;
                case HarborArmory.Spear:
                    sp = DrawGrid("HarborSpearIcon", new[] {
                        "..................kkk...",
                        ".................kysk...",
                        "................kyssk...",
                        "...............kyssmk...",
                        "..............kssmmk....",
                        ".............kssmmk.....",
                        "............ksmmk.......",
                        "...........kgggk........",
                        "..........kgwgk.........",
                        ".........krkwk..........",
                        "........krrwk...........",
                        ".......krkwk............",
                        ".......kkwk.............",
                        "........wk..............",
                        ".......kwk..............",
                        "......kwuk..............",
                        ".....kwuk...............",
                        "....kwuk................",
                        "...kwuk.................",
                        "..kwuk..................",
                        ".kggk...................",
                        ".kkk....................",
                        "........................",
                        "........................"
                    }, 18f);
                    break;
                case HarborArmory.Scattergun:
                    sp = DrawGrid("ScattergunIcon", new[] {
                        "........................",
                        "........................",
                        "..................kkkk..",
                        ".................kdddk..",
                        "...............kkdmmkk..",
                        ".............kkdmmmdk...",
                        "...........kkdmmmdkk....",
                        ".........kkggmmdkk......",
                        "........kggdddkk........",
                        ".......kddggdk..........",
                        "......kwwggk............",
                        ".....kwwwdk.............",
                        "....kwwwuk..............",
                        "...kwwuuk...............",
                        "..kwwuuk................",
                        ".kwwuuk.................",
                        ".kuuuuk.................",
                        ".kggkk..................",
                        "..kk....................",
                        "........................",
                        "........................",
                        "........................",
                        "........................",
                        "........................"
                    }, 18f);
                    break;
                case HarborArmory.TwinDaggers:
                    sp = DrawGrid("TwinDaggersIcon", new[] {
                        "........................",
                        "..kk................kk..",
                        "..ksk..............ksk..",
                        "...kysk..........ksyk...",
                        "...kssmk........kmssk...",
                        "....kssmk......kmssk....",
                        ".....kssmk....kmssk.....",
                        "......kssmk..kmssk......",
                        ".......kssmkkmssk.......",
                        "........kssmmssk........",
                        "........kmmssmmk........",
                        ".......kggk..kggk.......",
                        "......kggk....kggk......",
                        ".....krrk......krrk.....",
                        "....krrk........krrk....",
                        "...kggk..........kggk...",
                        "...kkk............kkk...",
                        "........................",
                        "........................",
                        "........................",
                        "........................",
                        "........................",
                        "........................",
                        "........................"
                    }, 18f);
                    break;
                case HarborArmory.KilnHammer:
                    sp = DrawGrid("KilnHammerIcon", new[] {
                        "........................",
                        "............kkkkk.......",
                        "..........kkdddddkk.....",
                        ".........kddmmmdddk.....",
                        "........kddmooomdddk....",
                        ".......kddmoyyoomddk....",
                        "......kddmooyyoomddk....",
                        "......kddmmooommddk.....",
                        ".......kdddmmmdddk......",
                        "........kkggdddkk.......",
                        ".........kggwkk.........",
                        "........kwuwk...........",
                        ".......kwuwk............",
                        "......kwuwk.............",
                        ".....kwuwk..............",
                        "....kwuwk...............",
                        "...kwuwk................",
                        "..kwuwk.................",
                        ".kggwk..................",
                        ".kggk...................",
                        "..kk....................",
                        "........................",
                        "........................",
                        "........................"
                    }, 18f);
                    break;
                case HarborArmory.TideBoomerang:
                    sp = DrawGrid("TideBoomerangIcon", new[] {
                        "........................",
                        "........................",
                        "...........kkkkkkk......",
                        ".........kkccccccckk....",
                        ".......kkcpppcccccck....",
                        "......kcpppbbbbbccck....",
                        ".....kcppbbkkkkkggck....",
                        "....kcpbbkk.....kkk.....",
                        "...kcpbbk...............",
                        "...kcpbk................",
                        "..kcpbbk................",
                        "..kcpbk.................",
                        "..kcpbk.................",
                        "..kcpbbk................",
                        "...kcpbbk...............",
                        "...kcppbbk..............",
                        "....kcppbbkk............",
                        ".....kcpppbbkk..........",
                        "......kkggppcck.........",
                        "........kkkkkkk.........",
                        "........................",
                        "........................",
                        "........................",
                        "........................"
                    }, 18f);
                    break;
                case HarborArmory.FrostGrimoire:
                    sp = DrawGrid("FrostGrimoireIcon", new[] {
                        "........................",
                        ".....kkkkkkkkkkkkk......",
                        "....kiiiiiiiiiiiiik.....",
                        "...kigiiiiiiiiiiiigk....",
                        "...kiiiiiiiiiiiiiiik....",
                        "...kiiiiiikckiiiiiik....",
                        "...kiiiiikcpckiiiiik....",
                        "...kiiiikcpppckiiiik....",
                        "...kiiiikcpppckiiiik....",
                        "...kiiiiikcpckiiiiik....",
                        "...kiiiiiikckiiiiiik....",
                        "...kiiiiiiiiiiiiiiik....",
                        "...kiiiiiiiiiiiiiiik....",
                        "...kigiiiiiiiiiiiigk....",
                        "...kiiiiiiiiiiiiiiik....",
                        "...kbbbbbbbbbbbbbbbk....",
                        "...kyyyyyyyyyyyyyyyk....",
                        "...ksssssssssssssssk....",
                        "....kkkkkkkkkkkkkkk.....",
                        "........................",
                        "........................",
                        "........................",
                        "........................",
                        "........................"
                    }, 18f);
                    break;
            }
            if (sp) icons[weaponId] = sp;
            return sp;
        }

        internal static Sprite Pellet => pellet ? pellet : (pellet = DrawGrid("ScatterPellet", new[] {
            "..kkk..",
            ".kgyyk.",
            "kgyoook",
            "kyooook",
            "kgooodk",
            ".kdddk.",
            "..kkk.."
        }, 28f));

        internal static Sprite FrostShard => frostShard ? frostShard : (frostShard = DrawGrid("FrostShard", new[] {
            ".....kkk.....",
            "...kkppckk...",
            "..kpppccbbk..",
            ".kppppccbbbk.",
            "..kpppccbbk..",
            "...kkppckk...",
            ".....kkk....."
        }, 20f));

        internal static Sprite BoomerangBlade => Icon(HarborArmory.TideBoomerang);

        internal static Sprite Cut => cut ? cut : (cut = DrawGrid("Dagger Cut", new[] {
            ".........p......",
            "..........pp....",
            "...........pp...",
            "............pp..",
            "............cpp.",
            ".............pp.",
            ".............cpp",
            ".............cpp",
            ".............cpp",
            ".............cpp",
            ".............pp.",
            "............cpp.",
            "............pp..",
            "...........pp...",
            "..........pp....",
            ".........p......"
        }, 16f));

        internal static Sprite SpearTip => spearTip ? spearTip : (spearTip = DrawGrid("SpearTip", new[] {
            ".........kkkk..",
            ".......kkssyyk.",
            "kkkkkkkggssyyyk",
            "kwwwwwwggssyyyk",
            "kkkkkkkggssmmk.",
            ".......kkmmmmk.",
            ".........kkkk.."
        }, 12f, 0.2f, 0.5f));

        internal static void BuildNewCatalog(Transform container, WeaponInfo[] catalog, Sprite[] catalogIcons)
        {
            for (int id = HarborArmory.LegacyCount; id < HarborArmory.WeaponCount; id++)
            {
                if (catalog[id]) continue;
                var entry = HarborArmory.Catalog[id];
                var icon = Icon(id);
                var info = ScriptableObject.CreateInstance<WeaponInfo>();
                info.name = entry.key;
                info.weaponDamage = entry.baseDamage;
                info.weaponCooldown = entry.cooldown;
                info.weaponRange = entry.range;

                var go = new GameObject(entry.key);
                go.transform.SetParent(container, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = icon;
                sr.sortingOrder = 1;
                BossArt.Apply(sr);
                go.transform.localScale = Vector3.one * 0.72f;

                ArmoryWeaponBase actor = null;
                switch (id)
                {
                    case HarborArmory.Oathblade: actor = go.AddComponent<Oathblade>(); break;
                    case HarborArmory.Spear: actor = go.AddComponent<HarborSpear>(); break;
                    case HarborArmory.Scattergun: actor = go.AddComponent<FlintlockScattergun>(); break;
                    case HarborArmory.TwinDaggers: actor = go.AddComponent<TwinDaggers>(); break;
                    case HarborArmory.KilnHammer: actor = go.AddComponent<KilnHammer>(); break;
                    case HarborArmory.TideBoomerang: actor = go.AddComponent<TideBoomerang>(); break;
                    case HarborArmory.FrostGrimoire: actor = go.AddComponent<FrostGrimoire>(); break;
                }
                actor.Configure(info, id);
                info.weaponPrefab = go;
                catalog[id] = info;
                catalogIcons[id] = icon;
            }
        }
    }
}
