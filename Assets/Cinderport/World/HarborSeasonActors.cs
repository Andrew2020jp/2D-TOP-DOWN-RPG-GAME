using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Cinderport
{
    // Procedural 16-PPU pixel art shared by the seasonal weather, rare herbs, stalls and night monsters.
    internal static class SeasonArt
    {
        static Sprite[] rainDrops, rainSplashes, stalkerFrames, lunarFrames;
        static Sprite rainbloom, rainbud, dayAwning, nightAwning, closedSign, solid;

        internal static Sprite Paint(string name, string[] rows, string keys, Color32[] palette, float pivotY = 0f, float ppu = 16f)
        {
            int h = rows.Length;
            int w = rows[0].Length;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "Season_" + name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                string row = rows[y];
                int destY = h - 1 - y;
                for (int x = 0; x < w; x++)
                {
                    int idx = keys.IndexOf(row[x]);
                    px[destY * w + x] = idx >= 0 ? palette[idx] : new Color32(0, 0, 0, 0);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, pivotY), ppu, 0, SpriteMeshType.FullRect);
            sprite.name = tex.name;
            SpriteContour.Remember(tex, px);
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        static Color32 Hex(int rgb, byte a = 255) =>
            new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, a);

        internal static Sprite Solid => solid ? solid : (solid = Paint("Solid",
            new[] { "##", "##" }, ".#", new[] { Hex(0, 0), Hex(0xffffff) }, .5f, 2f));

        internal static Sprite[] RainDrops
        {
            get
            {
                if (rainDrops != null) return rainDrops;
                var pal = new[] { Hex(0, 0), Hex(0x9bc8ff, 95), Hex(0xc2e2ff, 175), Hex(0xeaf6ff, 235) };
                rainDrops = new[]
                {
                    Paint("Drop0", new[] { ":", "+", "#", "#" }, ".:+#", pal, .5f, 16f),
                    Paint("Drop1", new[] { ":", ":", "+", "+", "#", "#" }, ".:+#", pal, .5f, 16f),
                    Paint("Drop2", new[] { ":", ":", "+", "+", "+", "#", "#", "#" }, ".:+#", pal, .5f, 16f)
                };
                return rainDrops;
            }
        }

        internal static Sprite[] RainSplashes
        {
            get
            {
                if (rainSplashes != null) return rainSplashes;
                var pal = new[] { Hex(0, 0), Hex(0xaad8ff, 150), Hex(0xe8f7ff, 220) };
                rainSplashes = new[]
                {
                    Paint("Splash0", new[] { ".#.", "#+#" }, ".+#", pal, .5f, 16f),
                    Paint("Splash1", new[] { "+...+", ".+.#." }, ".+#", pal, .5f, 16f)
                };
                return rainSplashes;
            }
        }

        internal static Sprite Rainbloom
        {
            get
            {
                if (rainbloom) return rainbloom;
                var pal = new[]
                {
                    Hex(0, 0),
                    Hex(0x162436), // k dark outline
                    Hex(0x1d5d5b), // d deep leaf
                    Hex(0x36a288), // g mid leaf
                    Hex(0x4fd5df), // c cyan petal
                    Hex(0xa8f8ff), // b bright petal
                    Hex(0xf6fffd), // w dew highlight
                    Hex(0xffe788)  // y golden stamen
                };
                rainbloom = Paint("Rainbloom", new[]
                {
                    "......kk......",
                    "....kkbwkk....",
                    "...kcbwwbck...",
                    "..kccbwwbcck..",
                    "..kccbyybcck..",
                    "...kccbbcck...",
                    "..kkdkcckdkk..",
                    ".kdgdkkkkdgdk.",
                    "kdggdkddkdggdk",
                    ".kddgkddkgddk.",
                    "..kkddggddkk..",
                    "....kddddk....",
                    ".....kkkk....."
                }, ".kdgcbyw", pal, 0f, 14f);
                return rainbloom;
            }
        }

        internal static Sprite Rainbud
        {
            get
            {
                if (rainbud) return rainbud;
                var pal = new[] { Hex(0, 0), Hex(0x162436), Hex(0x1e4e4f), Hex(0x2e7d78), Hex(0x5eb2bd) };
                rainbud = Paint("Rainbud", new[]
                {
                    "....kk....",
                    "...kcck...",
                    "..kdgcdk..",
                    ".kdggdgdk.",
                    "..kddddk..",
                    "...kkkk..."
                }, ".kdgc", pal, 0f, 16f);
                return rainbud;
            }
        }

        internal static Sprite[] StalkerFrames
        {
            get
            {
                if (stalkerFrames != null) return stalkerFrames;
                var pal = new[]
                {
                    Hex(0, 0),
                    Hex(0x140d24), // k outline
                    Hex(0x2b1d4a), // d shadow body
                    Hex(0x4b337a), // m mid violet
                    Hex(0x7c5bc4), // l highlight violet
                    Hex(0xffb84d), // y glowing eye
                    Hex(0xfff1b8)  // w bright glint
                };
                stalkerFrames = new[]
                {
                    Paint("Stalker0", new[]
                    {
                        "....kk..kk....",
                        "...klk..klk...",
                        "..kmmkkkkmmk..",
                        "..kmmmmmmmmk..",
                        ".kmdmmdmmdmdk.",
                        ".kmdywddwydmk.",
                        ".kmddddddddmk.",
                        "..kmddmmddmk..",
                        ".kddmmmmmmddk.",
                        ".kdmmddddmmdk.",
                        "kddmddddddmddk",
                        "kd.kdd..ddk.dk",
                        "k..kd....dk..k",
                        "....k....k...."
                    }, ".kdmlwy", pal, .12f, 12f),
                    Paint("Stalker1", new[]
                    {
                        "...kk....kk...",
                        "..klk....klk..",
                        "..kmmkkkkmmk..",
                        "..kmmmmmmmmk..",
                        ".kmdmmdmmdmdk.",
                        ".kmdywddwydmk.",
                        ".kmddddddddmk.",
                        "..kmddmmddmk..",
                        ".kddmmmmmmddk.",
                        "kddmmddddmmddk",
                        ".kdmddddddmdk.",
                        "..kkdd..ddkk..",
                        "...k.k..k.k...",
                        ".............."
                    }, ".kdmlwy", pal, .12f, 12f),
                    // The ears fold down, then the claws reach beyond the face.
                    Paint("StalkerBrace", new[] {
                        "..............", "..............", "..............", "..............",
                        ".kk........kk.", ".klkk....kklk.", "..kmmkkkkmmk..", ".kmmmmmmmmmmk.",
                        ".kmdmmdmmdmdk.", ".kddywddwyddk.", "kmdmmddddmmdmk", "kddkmmmmmmkddk",
                        ".kkdkddddkdkk.", "....k....k...."
                    }, ".kdmlwy", pal, .12f, 12f),
                    Paint("StalkerClaws", new[] {
                        "..................", "......kk..kk......", ".....klk..klk.....", "....kmmkkkkmmk....",
                        ".k..kmmmmmmmmk..k.", "klkkmdmmdmmdmdkklk", "klmmmdywddwydmmmlk", ".kmmddddddddddmmk.",
                        "..kdkmddmmddmkdk..", "...kddmmmmmmddk...", "....kkddddddkk....", ".....kdd..ddk.....",
                        "......kd..dk......", ".......k..k......."
                    }, ".kdmlwy", pal, .12f, 12f),
                    Paint("StalkerTuck", new[] {
                        "..............", "....kk..kk....", "...klk..klk...", "..kmmkkkkmmk..",
                        "..kmmmmmmmmk..", ".kmdmmdmmdmdk.", ".kmddyyddyyk..", ".kmddmddmddk..",
                        "..kmmddddmmk..", "..kkmmmmmmkk..", "...kddddddk...", "....kdkkdk....",
                        ".....k..k.....", ".............."
                    }, ".kdmlwy", pal, .12f, 12f)
                };
                return stalkerFrames;
            }
        }

        internal static Sprite[] LunarFrames
        {
            get
            {
                if (lunarFrames != null) return lunarFrames;
                var pal = new[]
                {
                    Hex(0, 0),
                    Hex(0x16223b), // k outline
                    Hex(0x2e4a7c), // d deep moon blue
                    Hex(0x5c89c9), // m mid lunar blue
                    Hex(0xa8d8ff), // l silver cyan
                    Hex(0xe8f9ff), // w pure moonlight
                    Hex(0xffe792)  // y star gold
                };
                lunarFrames = new[]
                {
                    Paint("Lunar0", new[]
                    {
                        ".....kwwk.....",
                        "....kwllwk....",
                        "...kwl..lwk...",
                        "....kkwwkk....",
                        "...kmmwwmmk...",
                        "..kmdmwwmdmk..",
                        "..kmdywwydmk..",
                        "..kmddddddmk..",
                        ".klddmmmmddlk.",
                        ".kllmmwwmmllk.",
                        "kdlmddddddmldk",
                        "kd.kdmddmdk.dk",
                        ".k..kd..dk..k.",
                        ".....k..k....."
                    }, ".kdmlwy", pal, .12f, 11f),
                    Paint("Lunar1", new[]
                    {
                        "....kwwwwk....",
                        "...kwl..lwk...",
                        "...kw....wk...",
                        "....kkwwkk....",
                        "...kmmwwmmk...",
                        "..kmdmwwmdmk..",
                        "..kmdywwydmk..",
                        "..kmddddddmk..",
                        ".klddmmmmddlk.",
                        "kdllmmwwmmlldk",
                        ".klmddddddmlk.",
                        "..kkdmddmdkk..",
                        "...k.k..k.k...",
                        ".............."
                    }, ".kdmlwy", pal, .12f, 11f),
                    Paint("LunarBrace", new[] {
                        "..............", "..............", "....kwwwwk....", "...kwllllwk...",
                        "...kkwwwwkk...", "...kmmwwmmk...", "..kmdmwwmdmk..", "..kmdywwydmk..",
                        "..kmddddddmk..", "..kllmmmmllk..", "...kllwwllk...", "...kkddddkk...",
                        "....kdkkdk....", ".....k..k....."
                    }, ".kdmlwy", pal, .12f, 11f),
                    Paint("LunarLunge", new[] {
                        "..............", "..............", "..............", ".kk..kwwk..kk.",
                        "kllkkwllwkkllk", "kdmkwl..lwkmdk", ".kdkkwwwwkkdk.", "..kdmmwwmmdk..",
                        ".kmdymwwmydmk.", ".klmddddddmlk.", "kdllmmwwmmlldk", "kdkddmmmmddkdk",
                        ".k.kkddddkk.k.", ".....kkkk....."
                    }, ".kdmlwy", pal, .12f, 11f),
                    Paint("LunarNova", new[] {
                        "........kwwk........", ".......kwllwk.......", "......kw....wk......", ".kk....kkwwkk....kk.",
                        "klwk..kmmwwmmk..kwlk", "kmlwkkmdmwwmdmkkwlmk", ".kmlwkmdywwydmkwlmk.", "..kmlwmddddddmwlmk..",
                        "...kdllmmwwmmlldk...", "....kdmddwwddmdk....", ".....kdddmmdddk.....", "......kkddddkk......",
                        ".......kkddkk.......", ".........kk........."
                    }, ".kdmlwy", pal, .12f, 11f),
                    Paint("LunarTuck", new[] {
                        "..............", ".....kwwk.....", "....kwllwk....", "...kw....wk...",
                        "....kkwwkk....", "...kmmllmmk...", "..kmdmllmdmk..", "..kmdyddydmk..",
                        "..kmddddddmk..", "..kkldmmdllk..", "...kmlwwlmk...", "....kddddk....",
                        ".....kkkk.....", ".............."
                    }, ".kdmlwy", pal, .12f, 11f)
                };
                return lunarFrames;
            }
        }

        internal static Sprite DayAwning
        {
            get
            {
                if (dayAwning) return dayAwning;
                var pal = new[]
                {
                    Hex(0, 0),
                    Hex(0x2d1b22), // k outline
                    Hex(0x6e3b28), // w wood
                    Hex(0xa8643a), // b light wood
                    Hex(0xd9593d), // r terracotta
                    Hex(0xf7e3b5), // c cream stripe
                    Hex(0x47a872), // g herb green
                    Hex(0xffcb66)  // y warm gold
                };
                dayAwning = Paint("DayAwning", new[]
                {
                    ".kkkkkkkkkkkkkkkkkk.",
                    "krrccrrccrrccrrccrrk",
                    "krrccrrccrrccrrccrrk",
                    "krrccrrccrrccrrccrrk",
                    "krrccrrccrrccrrccrrk",
                    ".krrkcckrrkcckrrkcck",
                    "..kk.kk.kk.kk.kk.kk.",
                    "..kw............wk..",
                    "..kw............wk..",
                    "..kw..kggk.kyyk.wk..",
                    ".kbbbbbbbbbbbbbbbbk.",
                    ".kwwwwwwwwwwwwwwwwk.",
                    ".kwwkbbbbbbbbbbkwwk.",
                    ".kwwkwwwwwwwwwwkwwk.",
                    ".kkkkkkkkkkkkkkkkkk."
                }, ".kwbrcgy", pal, 0f, 10f);
                return dayAwning;
            }
        }

        internal static Sprite NightAwning
        {
            get
            {
                if (nightAwning) return nightAwning;
                var pal = new[]
                {
                    Hex(0, 0),
                    Hex(0x161128), // k outline
                    Hex(0x3a2b57), // w dark indigo wood
                    Hex(0x5e4587), // b violet trim
                    Hex(0x2a245c), // n night cloth
                    Hex(0x8867c4), // p lilac stripe
                    Hex(0xffba49), // y lantern amber
                    Hex(0xfff4bd)  // l bright flame
                };
                nightAwning = Paint("NightAwning", new[]
                {
                    ".kkkkkkkkkkkkkkkkkk.",
                    "knnpnnpnnpnnpnnpnnpk",
                    "knnpnnpnnpnnpnnpnnpk",
                    "knnpnnpnnpnnpnnpnnpk",
                    "knnpnnpnnpnnpnnpnnpk",
                    ".kyk.kk.kyk.kk.kyk..",
                    ".klk....klk....klk..",
                    "..kw............wk..",
                    "..kw............wk..",
                    "..kw..klyk.kppk.wk..",
                    ".kbbbbbbbbbbbbbbbbk.",
                    ".kwwwwwwwwwwwwwwwwk.",
                    ".kwwkbbbbbbbbbbkwwk.",
                    ".kwwkwwwwwwwwwwkwwk.",
                    ".kkkkkkkkkkkkkkkkkk."
                }, ".kwbnpyl", pal, 0f, 10f);
                return nightAwning;
            }
        }

        internal static Sprite ClosedSign
        {
            get
            {
                if (closedSign) return closedSign;
                var pal = new[]
                {
                    Hex(0, 0),
                    Hex(0x21182b), // k
                    Hex(0x63402f), // w
                    Hex(0x9b6b49), // b
                    Hex(0xe8d5b0)  // c
                };
                closedSign = Paint("ClosedSign", new[]
                {
                    ".kkkkkkkk.",
                    "kbbbbbbbbk",
                    "kbccccccbk",
                    "kbcbccbcbk",
                    "kbccccccbk",
                    "kwwwwwwwwk",
                    ".kkkwwkkk.",
                    "....ww....",
                    "....ww....",
                    "...kwwk..."
                }, ".kwbc", pal, 0f, 12f);
                return closedSign;
            }
        }
    }

    // Smooth camera-following day/night/moon/rain visuals that immediately yield indoors.
    internal sealed class HarborSeasonAtmosphere : MonoBehaviour
    {
        const int DropCount = 84;
        const int SplashCount = 28;
        const int MoteCount = 18;
        const int OrderVeil = 36;
        const int OrderHeroGlow = 37;
        const int OrderMote = 38;
        const int OrderSplash = 38;
        const int OrderRain = 39;

        struct LightState
        {
            public Light2D light;
            public Color baseColor;
            public float baseIntensity;
        }

        struct Drop
        {
            public Transform t;
            public SpriteRenderer r;
            public Vector2 p;
            public float fall, endY;
            public bool on;
        }

        struct Splash
        {
            public Transform t;
            public SpriteRenderer r;
            public Vector2 p;
            public float age;
            public bool on;
        }

        struct Mote
        {
            public Transform t;
            public SpriteRenderer r;
            public Vector2 p, v;
            public float age, life, phase;
            public bool on;
        }

        HarborWorld world;
        Camera cam;
        Transform outdoorRoot, veilT, heroGlowT;
        readonly SpriteRenderer[] leaves=new SpriteRenderer[12];

        readonly int[] leafTurns=new int[12];
        void DriftLeaves()
        {
            for(int i=0;i<leaves.Length;i++)
            {
                var leaf=leaves[i];
                if(!leaf)
                {
                    leaf=leaves[i]=BossArt.NewSprite(outdoorRoot,"Windblown leaf",BossArt.Square,
                        world.area==0 ? new Color(1,.59f,.17f) : new Color(.71f,.86f,.29f),3);
                }
                float phase=clock*(.17f+.01f*(i%4))+i*.71f;
                float t=Mathf.Repeat(phase,1);
                if(leafTurns[i]!=(int)phase+1)
                {
                    leafTurns[i]=(int)phase+1;
                    leaf.transform.position=(Vector2)cam.transform.position+new Vector2(RandRange(-10,7),RandRange(-3,7));
                }
                float sway=t*Mathf.PI*4+i;
                leaf.transform.position+=new Vector3(.68f+.69f*Mathf.Cos(sway),-.68f-.25f*Mathf.Sin(sway),0)*Time.deltaTime;
                leaf.transform.localScale=new Vector3(.095f,.05f*Mathf.Sin(sway),1);
                leaf.transform.localRotation=Quaternion.Euler(0,0,32*Mathf.Cos(sway));
                var tint=leaf.color;
                tint.a=Mathf.Clamp01(Mathf.Min(t,.93f-t)*5)*.82f;
                leaf.color=tint;
            }
        }
        SpriteRenderer veil, heroGlow;
        readonly List<LightState> globals = new List<LightState>();
        readonly Drop[] drops = new Drop[DropCount];
        readonly Splash[] splashes = new Splash[SplashCount];
        readonly Mote[] motes = new Mote[MoteCount];

        Color curVeil = Color.clear;
        float curRain, curMotes, curHeroGlow, clock;
        bool initialized, hidden, seeded;
        Vector2 viewCenter;
        Rect viewRect;
        uint rng = 0x6D2B79F5u;

        internal void Begin(HarborWorld owner)
        {
            world = owner;
            cam = Camera.main;
            CacheGlobalLights();
            BuildVisuals();
            initialized = true;
            ApplyInstant();
        }

        void CacheGlobalLights()
        {
            globals.Clear();
            foreach (var light in FindObjectsOfType<Light2D>())
            {
                if (!light || light.lightType != Light2D.LightType.Global) continue;
                globals.Add(new LightState
                {
                    light = light,
                    baseColor = light.color,
                    baseIntensity = light.intensity
                });
            }
        }

        void BuildVisuals()
        {
            outdoorRoot = new GameObject("Seasons Outdoor").transform;
            outdoorRoot.SetParent(transform, false);

            veil = BossArt.NewSprite(outdoorRoot, "Sky Veil", SeasonArt.Solid, Color.clear, OrderVeil);
            veil.enabled = false;
            veilT = veil.transform;

            heroGlow = BossArt.NewSprite(outdoorRoot, "Night Lantern", BossArt.SoftDisc, Color.clear, world.area==0 ? -7 : OrderHeroGlow);
            heroGlow.enabled = false;
            heroGlowT = heroGlow.transform;
            heroGlowT.localScale = Vector3.one * 4.4f;

            var dropSprites = SeasonArt.RainDrops;
            for (int i = 0; i < DropCount; i++)
            {
                var sr = BossArt.NewSprite(outdoorRoot, "Raindrop", dropSprites[i % dropSprites.Length], Color.white, OrderRain);
                sr.enabled = false;
                drops[i] = new Drop { t = sr.transform, r = sr };
            }

            var splashSprites = SeasonArt.RainSplashes;
            for (int i = 0; i < SplashCount; i++)
            {
                var sr = BossArt.NewSprite(outdoorRoot, "RainSplash", splashSprites[0], Color.white, OrderSplash);
                sr.enabled = false;
                splashes[i] = new Splash { t = sr.transform, r = sr };
            }

            for (int i = 0; i < MoteCount; i++)
            {
                var sr = BossArt.NewSprite(outdoorRoot, "NightMote", BossArt.SoftDisc, Color.white, OrderMote);
                sr.enabled = false;
                sr.transform.localScale = Vector3.one * .26f;
                motes[i] = new Mote { t = sr.transform, r = sr };
            }
        }

        void ApplyInstant()
        {
            var g = HarborGame.Instance;
            if (!g || !world) return;
            var p = g.Progress;
            bool sheltered = world.IsSheltered;
            hidden = sheltered;
            if (outdoorRoot) outdoorRoot.gameObject.SetActive(!sheltered);
            ComputeTargets(p, sheltered, out Color lightTint, out float lightScale, out Color targetVeil, out float targetRain, out float targetMotes, out float targetGlow);
            curVeil = targetVeil;
            curRain = targetRain;
            curMotes = targetMotes;
            curHeroGlow = targetGlow;
            ApplyLights(lightTint, lightScale, 1f);
            seeded = false;
        }

        void LateUpdate()
        {
            if (!initialized || !world) return;
            if (!cam) cam = Camera.main;
            var g = HarborGame.Instance;
            if (!g || !cam) return;
            var p = g.Progress;

            bool sheltered = world.IsSheltered;
            if (sheltered != hidden)
            {
                hidden = sheltered;
                if (outdoorRoot) outdoorRoot.gameObject.SetActive(!sheltered);
                if (sheltered) ClearParticles();
                else seeded = false;
            }

            float dt = Time.timeScale > 0f ? Mathf.Min(Time.deltaTime, .05f) : 0f;
            clock += dt;

            ComputeTargets(p, sheltered, out Color lightTint, out float lightScale, out Color targetVeil, out float targetRain, out float targetMotes, out float targetGlow);
            float blend = dt > 0f ? 1f - Mathf.Exp(-dt * 2.4f) : 1f;
            ApplyLights(lightTint, lightScale, blend);

            if (sheltered) return;

            curVeil = Color.Lerp(curVeil, targetVeil, blend);
            curRain = Mathf.Lerp(curRain, targetRain, dt > 0f ? 1f - Mathf.Exp(-dt * 1.8f) : 1f);
            curMotes = Mathf.Lerp(curMotes, targetMotes, blend);
            curHeroGlow = Mathf.Lerp(curHeroGlow, targetGlow, blend);

            ReadView();
            if (!seeded) SeedParticles();

            UpdateVeil();
            UpdateHeroGlow(p.FullMoon);
            if (dt > 0f)
            {
                if(world.area<=0) DriftLeaves();
                UpdateRain(dt, p.IsNight);
                UpdateSplashes(dt);
                UpdateMotes(dt, p.FullMoon);
            }
        }

        void ComputeTargets(HarborProgress p, bool sheltered, out Color lightTint, out float lightScale,
            out Color veilColor, out float rain, out float moteTarget, out float glow)
        {
            if (sheltered || world.area == 1 || world.area == 2)
            {
                lightTint = Color.white;
                lightScale = 1f;
                veilColor = Color.clear;
                rain = 0f;
                moteTarget = 0f;
                glow = 0f;
                return;
            }

            // Story storm in Cinderport already renders its own HarborFestival rain and veil.
            bool harborStoryStorm = world.area == 0 && !world.InFrontier && p.journey && p.sawStorm && p.stage < HarborProgress.Complete;
            bool festivalRaining = harborStoryStorm && p.stage <= HarborProgress.Shrine;

            float h = p.Hour + p.Minute / 60f;
            bool fullMoon = p.FullMoon;

            if (h >= 7f && h < 17f)
            {
                lightTint = Color.white;
                lightScale = 1f;
                veilColor = new Color(1f, .98f, .92f, 0f);
                moteTarget = 0f;
                glow = 0f;
            }
            else if (h >= 5f && h < 7f)
            {
                float t = (h - 5f) * .5f; // 0 at 05:00 -> 1 at 07:00
                Color nightLight = fullMoon ? new Color(.72f, .86f, 1f) : new Color(.48f, .60f, .95f);
                Color dawnLight = new Color(1f, .84f, .68f);
                lightTint = t < .5f ? Color.Lerp(nightLight, dawnLight, t * 2f) : Color.Lerp(dawnLight, Color.white, (t - .5f) * 2f);
                lightScale = Mathf.Lerp(.68f, 1f, t);
                Color startVeil = new Color(.14f, .19f, .40f, .24f);
                Color peakDawn = new Color(1f, .62f, .42f, .11f);
                veilColor = t < .5f ? Color.Lerp(startVeil, peakDawn, t * 2f) : Color.Lerp(peakDawn, Color.clear, (t - .5f) * 2f);
                moteTarget = (1f - t) * .4f;
                glow = (1f - t) * .25f;
            }
            else if (h >= 17f && h < 20f)
            {
                float t = (h - 17f) / 3f; // 0 at 17:00 -> 1 at 20:00
                Color duskLight = new Color(1f, .72f, .54f);
                Color nightLight = new Color(.48f, .60f, .95f);
                lightTint = t < .55f ? Color.Lerp(Color.white, duskLight, t / .55f) : Color.Lerp(duskLight, nightLight, (t - .55f) / .45f);
                lightScale = Mathf.Lerp(1f, .62f, t);
                Color peakDusk = new Color(.96f, .48f, .34f, .14f);
                Color endVeil = new Color(.07f, .11f, .28f, .28f);
                veilColor = t < .55f ? Color.Lerp(Color.clear, peakDusk, t / .55f) : Color.Lerp(peakDusk, endVeil, (t - .55f) / .45f);
                moteTarget = Mathf.Clamp01((t - .4f) / .6f) * .7f;
                glow = Mathf.Clamp01((t - .45f) / .55f) * .35f;
            }
            else if (fullMoon)
            {
                lightTint = new Color(.74f, .88f, 1f);
                lightScale = .74f;
                veilColor = new Color(.16f, .27f, .50f, .20f);
                moteTarget = 1f;
                glow = .34f;
            }
            else
            {
                lightTint = new Color(.46f, .58f, .94f);
                lightScale = .58f;
                veilColor = new Color(.06f, .10f, .26f, .29f);
                moteTarget = .8f;
                glow = .44f;
            }

            // Port sprites are mostly unlit. Carry dusk into their colour through the sky layer.
            if (world.area==0 && !harborStoryStorm)
            {
                float darkness = h>=17 ? Mathf.Clamp01((h-17)/3) : Mathf.Clamp01((7-h)/2);
                veilColor = Color.Lerp(veilColor, fullMoon ? new Color(.12f,.23f,.52f,.34f)
                    : new Color(.025f,.055f,.24f,.51f), darkness);
            }
            if (harborStoryStorm) veilColor.a *= .55f;

            if (p.Raining)
            {
                lightTint = Color.Lerp(lightTint, new Color(.64f, .76f, .94f), .36f);
                lightScale *= .86f;
                Color rainVeil = p.IsNight ? new Color(.07f, .14f, .28f, .34f) : new Color(.22f, .33f, .52f, .16f);
                veilColor = Color.Lerp(veilColor, rainVeil, .55f);
                rain = festivalRaining ? .22f : 1f;
                moteTarget *= .25f;
            }
            else
            {
                rain = 0f;
            }
            if (world.area < 0) veilColor.a = Mathf.Min(veilColor.a, .19f);
        }

        void ApplyLights(Color tint, float scale, float blend)
        {
            // Lit characters also receive the sky overlay, even on unlit port backgrounds.
            if (world.area != 1 && world.area != 2)
            {
                tint.r = Mathf.Max(.72f, tint.r);
                tint.g = Mathf.Max(.81f, tint.g);
                scale = Mathf.Max(.81f, scale);
            }
            for (int i = 0; i < globals.Count; i++)
            {
                var st = globals[i];
                if (!st.light) continue;
                Color wantColor = st.baseColor * tint;
                float wantIntensity = st.baseIntensity * scale;
                st.light.color = Color.Lerp(st.light.color, wantColor, blend);
                st.light.intensity = Mathf.Lerp(st.light.intensity, wantIntensity, blend);
            }
        }

        void ReadView()
        {
            float h = cam.orthographicSize;
            float w = h * cam.aspect;
            Vector2 c = cam.transform.position;
            if (seeded && (Mathf.Abs(c.x - viewCenter.x) > w * 1.4f || Mathf.Abs(c.y - viewCenter.y) > h * 1.4f))
                seeded = false;
            viewCenter = c;
            viewRect = new Rect(c.x - w, c.y - h, w * 2f, h * 2f);
        }

        void ClearParticles()
        {
            for (int i = 0; i < DropCount; i++) { drops[i].on = false; if (drops[i].r) drops[i].r.enabled = false; }
            for (int i = 0; i < SplashCount; i++) { splashes[i].on = false; if (splashes[i].r) splashes[i].r.enabled = false; }
            for (int i = 0; i < MoteCount; i++) { motes[i].on = false; if (motes[i].r) motes[i].r.enabled = false; }
        }

        void SeedParticles()
        {
            seeded = true;
            ClearParticles();
            int targetDrops = Mathf.RoundToInt(DropCount * curRain);
            for (int i = 0; i < targetDrops; i++) SpawnDrop(true);
            int targetMotes = Mathf.RoundToInt(MoteCount * curMotes);
            for (int i = 0; i < targetMotes; i++) SpawnMote(true);
        }

        void UpdateVeil()
        {
            veil.enabled = curVeil.a > .004f;
            if (!veil.enabled) return;
            veil.color = curVeil;
            veilT.position = new Vector3(viewCenter.x, viewCenter.y, 0f);
            veilT.localScale = new Vector3(viewRect.width * 1.4f + 8f, viewRect.height * 1.4f + 8f, 1f);
        }

        void UpdateHeroGlow(bool fullMoon)
        {
            var pc = PlayerController.Instance;
            bool show = pc && curHeroGlow > .02f;
            heroGlow.enabled = show;
            if (!show) return;
            heroGlowT.position = pc.transform.position + Vector3.up * .4f;
            float pulse = .94f + .06f * Mathf.Sin(clock * 2.4f);
            heroGlowT.localScale = Vector3.one * (4.3f * pulse);
            heroGlow.color = fullMoon
                ? new Color(.74f, .92f, 1f, curHeroGlow * .55f)
                : new Color(1f, .80f, .44f, curHeroGlow * .55f);
        }

        void UpdateRain(float dt, bool night)
        {
            int live = 0;
            float wind = 2.6f;
            var tilt = Quaternion.Euler(0f, 0f, Mathf.Atan2(wind, 15f) * Mathf.Rad2Deg);
            Color tint = night ? new Color(.68f, .82f, 1f, .38f) : new Color(.78f, .88f, 1f, .42f);

            for (int i = 0; i < DropCount; i++)
            {
                ref var d = ref drops[i];
                if (!d.on) continue;
                d.p.x += wind * dt;
                d.p.y -= d.fall * dt;
                if (d.p.y <= d.endY)
                {
                    d.on = false;
                    d.r.enabled = false;
                    if (Rand() < .42f) SpawnSplash(new Vector2(d.p.x, d.endY));
                    continue;
                }
                if (d.p.x > viewRect.xMax + 3f || d.p.x < viewRect.xMin - 6f)
                {
                    d.on = false;
                    d.r.enabled = false;
                    continue;
                }
                live++;
                d.t.position = d.p;
                d.t.localRotation = tilt;
                d.r.color = tint;
            }

            int want = Mathf.RoundToInt(DropCount * curRain);
            int missing = want - live;
            for (int k = 0; k < 10 && missing > 0; k++, missing--) SpawnDrop(false);
        }

        void SpawnDrop(bool prewarm)
        {
            for (int i = 0; i < DropCount; i++)
            {
                if (drops[i].on) continue;
                ref var d = ref drops[i];
                d.fall = RandRange(13f, 17f);
                d.endY = RandRange(viewRect.yMin - .4f, viewRect.yMax - .5f);
                d.p = new Vector2(
                    RandRange(viewRect.xMin - 3f, viewRect.xMax + 1f),
                    prewarm ? RandRange(d.endY, viewRect.yMax + 1.5f) : viewRect.yMax + RandRange(.2f, 2f));
                d.on = true;
                d.r.enabled = true;
                d.t.position = d.p;
                return;
            }
        }

        void SpawnSplash(Vector2 pos)
        {
            for (int i = 0; i < SplashCount; i++)
            {
                if (splashes[i].on) continue;
                ref var s = ref splashes[i];
                s.p = pos;
                s.age = 0f;
                s.on = true;
                s.r.enabled = true;
                s.t.position = pos;
                return;
            }
        }

        void UpdateSplashes(float dt)
        {
            var sprites = SeasonArt.RainSplashes;
            for (int i = 0; i < SplashCount; i++)
            {
                ref var s = ref splashes[i];
                if (!s.on) continue;
                s.age += dt;
                if (s.age >= .24f) { s.on = false; s.r.enabled = false; continue; }
                float k = s.age / .24f;
                s.r.sprite = sprites[k < .5f ? 0 : 1];
                s.r.color = new Color(.80f, .90f, 1f, .44f * (1f - k));
            }
        }

        void UpdateMotes(float dt, bool fullMoon)
        {
            int live = 0;
            Color baseCol = fullMoon ? new Color(.74f, .95f, 1f, 1f) : new Color(1f, .86f, .42f, 1f);
            for (int i = 0; i < MoteCount; i++)
            {
                ref var m = ref motes[i];
                if (!m.on) continue;
                m.age += dt;
                m.p += new Vector2(m.v.x + Mathf.Sin(clock * 1.4f + m.phase) * .28f, m.v.y + Mathf.Cos(clock * 1.1f + m.phase) * .18f) * dt;
                if (m.age >= m.life || !viewRect.Contains(m.p))
                {
                    m.on = false;
                    m.r.enabled = false;
                    continue;
                }
                live++;
                float t = m.age / m.life;
                float fade = Mathf.Sin(t * Mathf.PI);
                float twinkle = .55f + .45f * Mathf.Sin(clock * 3.6f + m.phase);
                m.t.position = m.p;
                Color c = baseCol;
                c.a = fade * twinkle * curMotes * (fullMoon ? .72f : .58f);
                m.r.color = c;
            }

            int want = Mathf.RoundToInt(MoteCount * curMotes);
            if (live < want) SpawnMote(false);
        }

        void SpawnMote(bool prewarm)
        {
            for (int i = 0; i < MoteCount; i++)
            {
                if (motes[i].on) continue;
                ref var m = ref motes[i];
                m.p = new Vector2(RandRange(viewRect.xMin + .5f, viewRect.xMax - .5f),
                    RandRange(viewRect.yMin + .5f, viewRect.yMax - .5f));
                m.v = new Vector2(RandRange(-.16f, .16f), RandRange(.08f, .24f));
                m.life = RandRange(4f, 7.5f);
                m.age = prewarm ? RandRange(0f, m.life * .8f) : 0f;
                m.phase = RandRange(0f, 6.28f);
                m.on = true;
                m.r.enabled = true;
                m.t.position = m.p;
                return;
            }
        }

        float Rand()
        {
            rng ^= rng << 13;
            rng ^= rng >> 17;
            rng ^= rng << 5;
            return (rng & 0x00ffffffu) / 16777216f;
        }

        float RandRange(float a, float b) => a + (b - a) * Rand();
    }

    // Wilderness-only nocturnal monster: Nightshade Stalker (regular night) & Moonlit Phantom (Full Moon night).
    // Uses EnemyHealth + IEnemyHooks so every weapon, projectile, skill, companion and counter interacts seamlessly.
    internal sealed class HarborNightMonster : MonoBehaviour, IEnemyHooks
    {
        const float AggroRange = 6.8f;
        const float LeashRange = 10.5f;

        EnemyHealth health;
        Transform hero;
        SpriteRenderer body, aura, shadow, warning, dial, barBack, barFill;
        Sprite[] frames;
        AudioSource voice;
        Vector2 home, origin, impact;
        Color hue;
        bool fullMoon, aiming, novaAttack, dead;
        int maxHp, attackCount;
        float ready, windup, windDuration, radius, blink, animClock, recovery;

        internal SpriteRenderer Body => body;
        internal bool IsFullMoon => fullMoon;
        internal bool Alive => !dead && health && !health.Defeated && health.CurrentHealth > 0;

        internal void Begin(bool isFullMoon, Vector2 homePoint, Transform target, int tier, bool fieldScene)
        {
            fullMoon = isFullMoon;
            home = homePoint;
            hero = target;
            transform.position = home;

            maxHp = fullMoon ? 16 + tier * 3 : 10 + tier * 2;
            hue = fullMoon ? new Color(.64f, .92f, 1f) : new Color(.70f, .44f, 1f);
            frames = fullMoon ? SeasonArt.LunarFrames : SeasonArt.StalkerFrames;

            var col = gameObject.AddComponent<CircleCollider2D>();
            col.radius = fullMoon ? .64f : .54f;
            col.isTrigger = true;

            var rb = gameObject.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;

            // Add EnemyHealth, then a disabled InlandEnemy guard AFTER this component so
            // InlandCombat.UpgradeField leaves our custom night monster untouched while
            // EnemyHealth routes IEnemyHooks cleanly to HarborNightMonster.
            health = gameObject.AddComponent<EnemyHealth>();
            health.ScaleHealth(maxHp);
            var guard = gameObject.AddComponent<InlandEnemy>();
            guard.enabled = false;

            int baseOrder = fieldScene ? 3 : -4;
            shadow = BossArt.NewSprite(transform, "Shadow", BossArt.Ellipse, new Color(.04f, .02f, .12f, .50f), fieldScene ? 0 : -20);
            shadow.transform.localPosition = Vector3.down * .28f;
            shadow.transform.localScale = new Vector3(fullMoon ? 1.45f : 1.18f, .38f, 1f);

            aura = BossArt.NewSprite(transform, "Aura", BossArt.SoftDisc, new Color(hue.r, hue.g, hue.b, .34f), baseOrder - 1);
            aura.transform.localPosition = Vector3.up * .48f;
            aura.transform.localScale = Vector3.one * (fullMoon ? 2.4f : 1.85f);

            body = BossArt.NewSprite(transform, "Body", frames[0], Color.white, baseOrder);
            body.transform.localScale = Vector3.one * (fullMoon ? 1.24f : 1.08f);

            barBack = BossArt.NewSprite(transform, "BarBack", BossArt.Square, new Color(.06f, .04f, .12f, .9f), baseOrder + 1);
            barBack.transform.localPosition = Vector3.up * (fullMoon ? 1.55f : 1.32f);
            barBack.transform.localScale = new Vector3(fullMoon ? 1.56f : 1.32f, .15f, 1f);

            barFill = BossArt.NewSprite(barBack.transform, "BarFill", BossArt.Square, hue, baseOrder + 2);
            RefreshBar();

            Color warnColor = hue;
            warnColor.a = .28f;
            warning = BossArt.NewSprite(transform, "Warning", BossArt.Disc, warnColor, fieldScene ? 1 : -28);
            dial = BossArt.NewSprite(transform, "Dial", BossArt.Ring, hue, fieldScene ? 2 : -26);
            warning.enabled = dial.enabled = false;

            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;

            ready = Random.Range(1.0f, 1.6f);
            BossArt.Burst(transform.parent, home + Vector2.up * .4f, hue, Color.white, 10, .6f, 2.2f, .04f, .09f, .45f);
        }

        void RefreshBar()
        {
            if (!barFill || !health) return;
            float ratio = Mathf.Clamp01(health.CurrentHealth / (float)Mathf.Max(1, maxHp));
            barFill.transform.localScale = new Vector3(.93f * ratio, .58f, 1f);
            barFill.transform.localPosition = new Vector3((ratio - 1f) * .465f, 0f, 0f);
        }

        void Update()
        {
            if (dead || !Alive || HarborGame.Blocked || !hero || !PlayerHealth.Instance || PlayerHealth.Instance.isDead)
                return;

            float dt = Time.deltaTime;
            animClock += dt;
            blink = Mathf.Max(0f, blink - dt);

            int frame = ((int)(animClock * (fullMoon ? 3.2f : 4.2f))) & 1;
            recovery = Mathf.Max(0, recovery - dt);
            if (aiming)
                frame = windup <= (novaAttack ? .14f : .22f) ? (novaAttack ? 4 : 3) : 2;
            else if (recovery > .19f) frame = novaAttack ? 4 : 3;
            else if (recovery > 0 || blink > 0) frame = frames.Length - 1;
            body.sprite = frames[frame];
            body.color = blink > 0f && HarborSettings.Flashes ? Color.white * 1.4f : Color.white;
            body.transform.localPosition = Vector3.up * (.10f + .08f * Mathf.Sin(animClock * 3.4f));

            float auraPulse = .88f + .16f * Mathf.Sin(animClock * 2.8f);
            aura.transform.localScale = Vector3.one * ((fullMoon ? 2.4f : 1.85f) * auraPulse);

            TryGetComponent(out EnemyStatus status);
            if (status && status.Stunned) return;
            float moveScale = status ? status.MoveScale : 1f;

            Vector2 heroPos = hero.position;
            Vector2 at = transform.position;
            body.flipX = aiming && !novaAttack ? impact.x < origin.x : heroPos.x < at.x;

            if (!aiming)
            {
                float distToHero = Vector2.Distance(at, heroPos);
                float homeDist = Vector2.Distance(home, heroPos);
                bool alert = distToHero < AggroRange && homeDist < LeashRange;

                Vector2 goal = alert
                    ? home + Vector2.ClampMagnitude(heroPos - home, fullMoon ? 4.8f : 4.2f)
                    : home + new Vector2(.9f * Mathf.Cos(animClock * .8f), .45f * Mathf.Sin(animClock * .8f));

                if (alert && distToHero < (fullMoon ? 2.1f : 1.55f)) goal = at;

                float speed = (alert ? (fullMoon ? 2.65f : 2.35f) : 1.45f) * moveScale;
                Vector2 next = Vector2.MoveTowards(at, goal, speed * dt);
                transform.position = InlandCombat.Sweep(at, next, .38f, transform);

                if (!alert || distToHero > (fullMoon ? 5.2f : 4.1f)) return;
                ready -= dt;
                if (ready > 0f) return;

                origin = transform.position;
                attackCount++;
                novaAttack = fullMoon && (attackCount % 2 == 1);
                impact = novaAttack ? origin : heroPos;
                windDuration = novaAttack ? .95f : .82f;
                windup = windDuration;
                radius = novaAttack ? 2.05f : (fullMoon ? 1.38f : 1.18f);
                aiming = true;
                warning.enabled = dial.enabled = true;
                warning.transform.localScale = Vector3.one * (radius * 2f);
                voice.PlayOneShot(BossArt.Synth("blip"), .30f);
                return;
            }

            windup -= dt;
            if (!novaAttack && windup > windDuration * .52f) impact = heroPos;
            if (!novaAttack && windup < .22f)
            {
                Vector2 step = Vector2.Lerp(origin, impact, 1f - Mathf.Clamp01(windup / .22f));
                transform.position = InlandCombat.Sweep(transform.position, step, .38f, transform);
            }

            warning.transform.position = dial.transform.position = impact;
            dial.transform.localScale = Vector3.one * (radius * 2f * Mathf.Clamp01(windup / windDuration) + .22f);
            dial.color = windup < .20f ? Color.white : hue;

            if (windup > 0f) return;

            aiming = warning.enabled = dial.enabled = false;
            voice.PlayOneShot(BossArt.Synth(novaAttack ? "splash" : "thud"), .44f);
            BossArt.Burst(transform.parent, impact, hue, Color.white, novaAttack ? 18 : 12,
                1.4f, 3.8f, .06f, .12f, .42f, 0f, radius * .35f);

            new HarborParty.Strike().Disc(impact, radius + .18f, fullMoon ? 2 : 1);
            if (Vector2.Distance(heroPos, impact) <= radius + .18f)
                PlayerHealth.Instance.TakeDamage(fullMoon ? 2 : 1, transform);

            if (novaAttack && InlandCombat.FxRoot)
            {
                for (int i = 0; i < 4; i++)
                {
                    float ang = (i * 90f + 45f) * Mathf.Deg2Rad;
                    Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                    InlandBolt.Fire(InlandCombat.FxRoot, transform, transform, impact + dir * .45f,
                        dir * 4.4f, .24f, 1, hue, 2.2f);
                }
            }

            recovery = .29f;
            ready = fullMoon ? 1.45f : 1.75f;
        }

        public void OnDamaged(int amount)
        {
            if (dead) return;
            blink = .10f;
            RefreshBar();
            BossArt.Burst(transform.parent, (Vector2)transform.position + Vector2.up * .35f, hue, Color.white,
                6, .8f, 2.6f, .04f, .09f, .32f);
            if (voice) voice.PlayOneShot(BossArt.Synth("thud"), .30f);
            if (hero)
            {
                Vector2 at = transform.position;
                Vector2 away = (at - (Vector2)hero.position).normalized;
                transform.position = InlandCombat.Sweep(at, at + away * .36f, .38f, transform);
            }
        }

        public void OnKilled()
        {
            if (dead) return;
            dead = true;
            aiming = false;
            if (warning) warning.enabled = false;
            if (dial) dial.enabled = false;

            Vector2 at = transform.position;
            BossArt.Burst(transform.parent, at + Vector2.up * .3f, hue, Color.white, fullMoon ? 22 : 16,
                1.2f, 4.0f, .05f, .12f, .52f);

            var g = HarborGame.Instance;
            if (g)
            {
                g.Progress.RecordNightHunt();
                int gold = fullMoon ? 22 : 10;
                int dust = fullMoon ? 4 : 2;
                int bonusXp = fullMoon ? 20 : 10;
                if (EconomyManager.Instance) EconomyManager.Instance.AddGold(gold);
                g.Progress.AddDust(dust);
                int xp = g.Progress.ShareCombatXp(g.Growth, bonusXp);
                string extra = "";
                if (fullMoon)
                {
                    if (g.Bag.AddMaterial(HarborArmory.Shard, 1) > 0) extra += "   +1 Cinder shard";
                    if (g.Progress.AddRainHerbs(1)) extra += "   +1 Rainbloom";
                }
                g.Save();
                if (g.Interface) g.Interface.PlayChime();
                string title = fullMoon ? "Moonlit Phantom" : "Nightshade Stalker";
                g.Notify(title + " vanquished!   +" + gold + " G   +" + dust + " Skill dust" +
                    (xp > 0 ? "   +" + xp + " XP" : "") + extra);
            }
        }

        internal void DissolveAtDawn()
        {
            if (dead) return;
            dead = true;
            BossArt.Burst(transform.parent, (Vector2)transform.position + Vector2.up * .3f,
                new Color(1f, .86f, .52f), Color.white, 12, .7f, 2.2f, .04f, .09f, .5f);
            Destroy(gameObject);
        }
    }
}
