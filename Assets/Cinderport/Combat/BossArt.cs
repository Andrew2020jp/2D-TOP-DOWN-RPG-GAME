using System.Collections.Generic;
using UnityEngine;

namespace Cinderport
{
    // Runtime-generated pixel textures, materials, particles and synthesized sounds
    // shared by the Harbor bosses. Nothing here needs an asset or the Editor.
    internal static class BossArt
    {
        public const int GroundOrder = -40;   // telegraphs and decals (ground is -50)
        public const int FxOrder = -3;        // above the guardian, below the player and weapons

        private static Material spriteMat;
        private static Material softParticleMat;
        private static Material pixelParticleMat;
        private static Sprite disc, softDisc, ring, fineRing, square, ellipse, counterWave;
        private static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private static readonly Dictionary<string, AudioClip> loaded = new Dictionary<string, AudioClip>();

        // ---------- materials ----------

        public static Material SpriteMat
        {
            get
            {
                if (spriteMat == null)
                {
                    // Sprites/Default is in Always Included Shaders, so this also works in builds.
                    Shader shader = Shader.Find("Sprites/Default");
                    if (shader != null)
                    {
                        spriteMat = new Material(shader) { name = "HarborBoss Unlit", hideFlags = HideFlags.DontSave };
                    }
                }
                return spriteMat;
            }
        }

        private static Material ParticleMat(bool soft)
        {
            Material m = soft ? softParticleMat : pixelParticleMat;
            if (m == null && SpriteMat != null)
            {
                m = new Material(SpriteMat) { name = soft ? "HarborBoss Soft Particle" : "HarborBoss Pixel Particle", hideFlags = HideFlags.DontSave };
                m.mainTexture = soft ? SoftDisc.texture : Square.texture;
                if (soft) { softParticleMat = m; } else { pixelParticleMat = m; }
            }
            return m;
        }

        public static void Apply(Renderer r)
        {
            if (SpriteMat != null) { r.sharedMaterial = SpriteMat; }
        }

        // ---------- sprites (1 world unit wide, centre pivot) ----------

        public static Sprite Disc => disc != null ? disc : (disc = MakeSprite("disc", 24, (x, y, n) =>
        {
            float d = Dist(x, y, n);
            return d <= 1f ? 1f : 0f;
        }));

        public static Sprite SoftDisc => softDisc != null ? softDisc : (softDisc = MakeSprite("softdisc", 32, (x, y, n) =>
        {
            float d = Dist(x, y, n);
            return Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d);
        }, FilterMode.Bilinear));

        public static Sprite Ring => ring != null ? ring : (ring = MakeSprite("ring", 48, (x, y, n) =>
        {
            float d = Dist(x, y, n);
            return d <= 1f && d >= 0.86f ? 1f : 0f;
        }));

        public static Sprite FineRing => fineRing ? fineRing : (fineRing = MakeSprite("fine ring", 96, (x, y, n) =>
            Mathf.Clamp01((.029f - Mathf.Abs(Dist(x,y,n) - .966f)) * 48f), FilterMode.Bilinear));

        public static Sprite Square => square != null ? square : (square = MakeSprite("square", 4, (x, y, n) => 1f));

        public static Sprite CounterWave => counterWave ? counterWave : (counterWave = MakeSprite("counter wave", 32, (x, y, n) =>
        {
            float height = (y + .5f) * 2f / n - 1f;
            float edge = 1f - height * height;
            float depth = edge - (x + .5f) / n;
            return depth >= 0 && depth < .28f * edge ? 1f : 0f;
        }));

        public static Sprite Ellipse => ellipse != null ? ellipse : (ellipse = MakeSprite("ellipse", 24, (x, y, n) =>
        {
            float d = Dist(x, y, n);
            return d <= 1f ? Mathf.Lerp(1f, 0.55f, d * d) : 0f;
        }));

        private static float Dist(int x, int y, int n)
        {
            float cx = (x + 0.5f) / n * 2f - 1f;
            float cy = (y + 0.5f) / n * 2f - 1f;
            return Mathf.Sqrt(cx * cx + cy * cy);
        }

        private static Sprite MakeSprite(string name, int n, System.Func<int, int, int, float> alpha, FilterMode filter = FilterMode.Point)
        {
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                name = "HarborBoss " + name,
                filterMode = filter,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            Color32[] px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha(x, y, n)) * 255f);
                    px[y * n + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            Sprite s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n, 0, SpriteMeshType.FullRect);
            s.name = tex.name;
            s.hideFlags = HideFlags.DontSave;
            return s;
        }

        public static SpriteRenderer NewSprite(Transform parent, string name, Sprite sprite, Color color, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingLayerName = "Default";
            sr.sortingOrder = order;
            Apply(sr);
            return sr;
        }

        // Fallback body art when no frames were supplied: a 2.2-unit tall pixel figure.
        public static Sprite FallbackBody(int index)
        {
            const int w = 22, h = 26;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "HarborBoss fallback " + index,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            Color clear = new Color(0, 0, 0, 0);
            Color[] px = new Color[w * h];
            for (int i = 0; i < px.Length; i++) { px[i] = clear; }
            if (index == 0)
            {
                Color iron = new Color(0.22f, 0.18f, 0.2f), rim = new Color(0.45f, 0.3f, 0.25f), core = new Color(1f, 0.55f, 0.15f), hot = new Color(1f, 0.9f, 0.5f);
                for (int y = 2; y < 22; y++)
                {
                    for (int x = 3; x < 19; x++)
                    {
                        bool edge = x == 3 || x == 18 || y == 2 || y == 21;
                        px[y * w + x] = edge ? rim : iron;
                    }
                }
                for (int y = 0; y < 3; y++) { for (int x = 4; x < 9; x++) { px[y * w + x] = iron; } for (int x = 13; x < 18; x++) { px[y * w + x] = iron; } }
                for (int y = 9; y < 16; y++) { for (int x = 8; x < 14; x++) { px[y * w + x] = (x == 10 || x == 11) && y > 10 && y < 14 ? hot : core; } }
                for (int y = 22; y < 25; y++) { for (int x = 7; x < 15; x++) { px[y * w + x] = rim; } }
                px[23 * w + 9] = hot; px[23 * w + 12] = hot;
            }
            else
            {
                Color bell = new Color(0.25f, 0.75f, 0.95f, 0.95f), deep = new Color(0.12f, 0.35f, 0.8f, 0.95f), glow = new Color(0.85f, 1f, 1f);
                for (int y = 12; y < 25; y++)
                {
                    for (int x = 2; x < 20; x++)
                    {
                        float dx = (x - 10.5f) / 9f, dy = (y - 12f) / 13f;
                        if (dx * dx + dy * dy <= 1f) { px[y * w + x] = dy > 0.75f ? glow : (dx * dx + dy * dy > 0.7f ? deep : bell); }
                    }
                }
                for (int t = 0; t < 5; t++)
                {
                    int x0 = 4 + t * 3;
                    for (int y = 1; y < 12; y++) { int x = x0 + ((y / 3) % 2 == 0 ? 0 : 1); if (x < w) { px[y * w + x] = t % 2 == 0 ? bell : deep; } }
                }
                px[18 * w + 8] = glow; px[18 * w + 13] = glow;
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            Sprite s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), h / 2.2f, 0, SpriteMeshType.FullRect);
            s.hideFlags = HideFlags.DontSave;
            return s;
        }

        // ---------- particles ----------

        private static ParticleSystem MakeSystem(Transform parent, Vector2 position, string name, bool soft, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            Material m = ParticleMat(soft);
            if (m != null) { r.sharedMaterial = m; }
            r.sortingLayerName = "Default";
            r.sortingOrder = order;
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = 400;
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.25f)));
            return ps;
        }

        public static void Burst(Transform parent, Vector2 position, Color a, Color b, int count,
                                 float speedMin, float speedMax, float sizeMin, float sizeMax,
                                 float life, float gravity = 0f, float radius = 0.1f, bool soft = false, int order = FxOrder)
        {
            if (parent == null) { return; }
            ParticleSystem ps = MakeSystem(parent, position, "Boss Burst", soft, order);
            ParticleSystem.MainModule main = ps.main;
            main.loop = false;
            main.duration = 0.1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.55f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.gravityModifier = gravity;
            main.stopAction = ParticleSystemStopAction.Destroy;
            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Clamp(count, 1, 300)) });
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = Mathf.Max(0.01f, radius);
            ps.Play();
        }

        public static ParticleSystem Loop(Transform parent, Vector2 position, Color a, Color b, float rate,
                                          float speed, float sizeMin, float sizeMax, float life, float gravity,
                                          Vector2 box, bool soft = false, int order = FxOrder)
        {
            ParticleSystem ps = MakeSystem(parent, position, "Boss Emitter", soft, order);
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.gravityModifier = gravity;
            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = rate;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(Mathf.Max(0.01f, box.x), Mathf.Max(0.01f, box.y), 0.01f);
            ps.Play();
            return ps;
        }

        // ---------- audio ----------

        public static AudioClip Load(string path)
        {
            if (loaded.TryGetValue(path, out AudioClip c) && c != null) { return c; }
            c = Resources.Load<AudioClip>(path);
            loaded[path] = c;
            return c;
        }

        // Small procedurally synthesized effects so each boss has its own voice.
        static float ChimeTone(float t, float frequency, float decay)
        {
            if (t < 0) return 0;
            float x = t * (2*Mathf.PI*frequency);
            return Mathf.Min(1,t*180) * Mathf.Exp(-decay*t) * (Mathf.Sin(x)+.23f*Mathf.Sin(x*2.014f));
        }

        public static AudioClip Synth(string kind)
        {
            if (clips.TryGetValue(kind, out AudioClip cached) && cached != null) { return cached; }
            const int rate = 22050;
            float dur = kind switch
            {
                "shield strike" => .36f, "earth fall" => .49f, "trail wind" => .31f,
                "nova" => .64f, "frost chord" => .71f, "moon breath" => .47f,
                "bell song" => .84f, "bell peal" => .82f, "warm heart" => .45f,
                "buckler" => .31f, "blade clash" => .46f,
                "starlight" => .48f,
                "handbell" => .84f,
                "whoosh" => 0.42f,
                "blip" => 0.13f,
                "chime" => 0.35f,
                "boom" => 0.6f,
                "sizzle" => 0.5f,
                "splash" => 0.55f,
                "whale song" => 1.78f, "breaker" => .86f, "tail rush" => 1.37f,
                "rain bed" => 2.4f, "pulse" => .45f, "breath" => .64f,
                "thud" => 0.16f,
                _ => 0.2f
            };
            int n = Mathf.CeilToInt(dur * rate);
            float[] data = new float[n];
            System.Random rng = new System.Random(kind.GetHashCode());
            float phase = 0f, lp = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float u = i / (float)n;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float s;
                switch (kind)
                {
                    case "rain bed":
                    case "breath":
                        lp += .25f*(noise-lp);
                        lp2 += .055f*(lp-lp2);
                        s=(lp-lp2)*(kind=="breath" ? Mathf.Sin(Mathf.PI*u) : .8f+.1f*Mathf.Cos(2*Mathf.PI*u));
                        break;
                    case "pulse":
                        float beat=t<.19f ? t : t-.19f;
                        s=Mathf.Sin(beat*380)*Mathf.Exp(-24*beat)*(t<.19f ? 1f : .62f);
                        break;
                    case "planks":
                    case "gravel":
                    case "leaves":
                        lp+=.42f*(noise-lp);
                        float tone=kind=="planks"?850:kind=="gravel"?1350:0;
                        s=(lp+(tone==0?0:Mathf.Sin(t*tone)*.6f))*Mathf.Exp(-(tone==0?14:33)*t);
                        break;
                    case "shield strike":
                    case "earth fall":
                        bool slam = kind == "earth fall";
                        phase += (slam ? 64+138*Mathf.Exp(-32*t) : 93+170*Mathf.Exp(-45*t))/rate;
                        lp += .17f*(noise-lp);
                        s = .58f*Mathf.Sin(phase*2*Mathf.PI)*Mathf.Exp(-6*u)
                            + .7f*lp*Mathf.Exp(-12*u)
                            + .28f*ChimeTone(t-.024f,slam ? 147 : 882,15);
                        break;
                    case "paper fold":
                        lp += .36f*(noise-lp);
                        s=(noise-lp)*Mathf.Sin(Mathf.PI*u)*(.14f+.68f*Mathf.Abs(Mathf.Sin(u*8)));
                        break;
                    case "trail wind":
                        lp += .11f*(noise-lp);
                        s = lp*Mathf.Sin(Mathf.PI*u) + .26f*ChimeTone(t,392,13);
                        break;
                    case "nova":
                    case "frost chord":
                        float frequency = kind == "nova" ? 587.33f : 440;
                        s = .32f*ChimeTone(t,frequency,10) + .26f*ChimeTone(t-.068f,frequency*1.5f,9)
                            + .23f*ChimeTone(t-.14f,frequency*2,8);
                        break;
                    case "moon breath":
                        s = .27f*ChimeTone(t,659,10) + .16f*ChimeTone(t-.08f,988,13);
                        break;
                    case "bell song":
                    case "bell peal":
                        float b = kind == "bell song" ? 523.25f : 659.25f;
                        s = .34f*ChimeTone(t,b,6) + .24f*ChimeTone(t-.13f,b*1.5f,7)
                            + .17f*ChimeTone(t-.22f,b*2,9);
                        break;
                    case "warm heart":
                        s = .36f*ChimeTone(t,330,13) + .24f*ChimeTone(t-.11f,440,13);
                        break;
                    case "blade clash":
                        // A brief scrape followed by two inharmonic steel partials.
                        s=.54f*noise*Mathf.Exp(-155*t)+.48f*ChimeTone(t,891,11)
                            +.27f*ChimeTone(t,1673,14)+.15f*ChimeTone(t,2592,26);
                        break;
                    case "buckler":
                        phase += Mathf.Lerp(178,54,Mathf.Sqrt(u))/rate;
                        s = .52f*Mathf.Sin(phase*2*Mathf.PI)*Mathf.Exp(-6*u)
                            + (.32f*noise+.15f*Mathf.Sin(t*2*Mathf.PI*1290))*Mathf.Exp(-23*u);
                        break;
                    case "starlight":
                        phase += (480+820*Mathf.Sin(Mathf.Min(1,u*3)*Mathf.PI*.5f))/rate;
                        s = (.23f*Mathf.Sin(phase*2*Mathf.PI)+.1f*Mathf.Sin(phase*3*Mathf.PI))*Mathf.Exp(-4*u);
                        break;
                    case "handbell":
                        float a = t*2*Mathf.PI*523.25f;
                        s = (.33f*Mathf.Sin(a)+.14f*Mathf.Sin(a*2.01f)+.08f*Mathf.Sin(a*3.03f))*Mathf.Exp(-5*u);
                        break;
                    case "whoosh":
                    {
                        float cut = Mathf.Lerp(0.03f, 0.25f, Mathf.Sin(u * Mathf.PI));
                        lp += (noise - lp) * cut;
                        s = lp * Mathf.Sin(u * Mathf.PI) * 1.6f;
                        break;
                    }
                    case "blip":
                    {
                        float f = Mathf.Lerp(950f, 300f, u);
                        phase += f / rate;
                        s = Mathf.Sin(phase * 2f * Mathf.PI) * (1f - u) * (1f - u) * 0.6f;
                        break;
                    }
                    case "chime":
                    {
                        s = (Mathf.Sin(t * 2f * Mathf.PI * 660f) + 0.5f * Mathf.Sin(t * 2f * Mathf.PI * 990f)) * Mathf.Exp(-7f * u) * 0.35f;
                        break;
                    }
                    case "boom":
                    {
                        float f = Mathf.Lerp(85f, 38f, u);
                        phase += f / rate;
                        lp += (noise - lp) * 0.08f;
                        s = Mathf.Sin(phase * 2f * Mathf.PI) * Mathf.Exp(-4f * u) * 0.8f + lp * Mathf.Exp(-9f * u) * 0.9f;
                        break;
                    }
                    case "sizzle":
                    {
                        float crackle = rng.NextDouble() < 0.02 ? 1f : 0.25f;
                        lp += (noise - lp) * 0.6f;
                        s = (noise - lp) * crackle * (1f - u) * 0.5f;
                        break;
                    }
                    case "whale song":
                    {
                        // Rising fifth with a breathy, falling overtone.
                        float pitch=98+49*Mathf.Sin(u*Mathf.PI)+2.4f*Mathf.Sin(t*17);
                        phase+=2*Mathf.PI*pitch/rate;
                        lp+=.08f*(noise-lp);
                        s=(.53f*Mathf.Sin(phase)+.21f*Mathf.Sin(phase*2.006f)+
                            .12f*Mathf.Sin(phase*3.01f)+.15f*lp)*Mathf.Sin(Mathf.PI*u);
                        break;
                    }
                    case "tail rush":
                    {
                        // The air and the undertone climb together as the tail
                        // draws back. Leave room for the breaking wave on impact.
                        lp+=Mathf.Lerp(.025f,.32f,u*u)*(noise-lp);
                        lp2+=.024f*(lp-lp2);
                        phase+=2*Mathf.PI*(70+94*u*u)/rate;
                        float lift=Mathf.SmoothStep(0,1,u)*Mathf.Min(1,(1-u)*9);
                        s=lift*(.68f*lp+1.13f*lp2+.29f*Mathf.Sin(phase)+.12f*Mathf.Sin(phase*1.505f));
                        break;
                    }
                    case "breaker":
                    {
                        lp+=.15f*(noise-lp);
                        lp2+=.019f*(lp-lp2);
                        float foam=Mathf.Min(1,14*u)*(1-u);
                        phase+=2*Mathf.PI*(85-38*u)/rate;
                        s=foam*(.83f*lp+1.1f*lp2+.25f*Mathf.Sin(phase)*Mathf.Exp(-5*u));
                        break;
                    }
                    case "splash":
                    {
                        lp += (noise - lp) * Mathf.Lerp(0.35f, 0.05f, u);
                        lp2 += (lp - lp2) * 0.3f;
                        float bubble = Mathf.Sin(t * 2f * Mathf.PI * (420f + 300f * Mathf.Sin(t * 40f))) * 0.15f * (1f - u);
                        s = (lp2 * 1.8f + bubble) * Mathf.Exp(-3.5f * u);
                        break;
                    }
                    case "thud":
                    {
                        float f = Mathf.Lerp(120f, 55f, u);
                        phase += f / rate;
                        s = Mathf.Sin(phase * 2f * Mathf.PI) * (1f - u) * (1f - u) * 0.7f;
                        break;
                    }
                    default:
                        s = 0f;
                        break;
                }
                // short fade in/out to avoid clicks
                float edge = Mathf.Min(1f, i / 64f, (n - i) / 64f);
                data[i] = Mathf.Clamp(s * edge, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create("HarborBoss " + kind, n, 1, rate, false);
            clip.SetData(data, 0);
            clip.hideFlags = HideFlags.DontSave;
            clips[kind] = clip;
            return clip;
        }
    }
}
