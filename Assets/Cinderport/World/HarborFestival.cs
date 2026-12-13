using UnityEngine;

namespace Cinderport
{
    // Sky and sea over the harbor islands: the lantern festival at dusk, the storm that
    // puts the lighthouse out, the rain easing after each shrine, and the dawn after it.
    // Everything is pooled, simulated only around the camera and frozen while paused.
    public sealed class HarborFestival : MonoBehaviour
    {
        const float PPU = 16f, MaxStep = .05f;
        const float MinX = -59, MaxX = 59, MinY = -34, MaxY = 33;
        // Ground and water are drawn at -50, buildings at -17 and people from -4 upwards.
        // World-space text sits at 60, so nothing here is drawn above 44.
        const int OrderWave = -48, OrderMirror = -47, OrderBoat = -46, OrderLamp = -45,
            OrderBeam = -44, OrderSplash = -43, OrderShadow = -42, OrderVeil = -6,
            OrderRain = 40, OrderSkyGlow = 41, OrderSky = 42, OrderGull = 44;
        const int WaveCount = 80, BoatCount = 9, GullCount = 10, LanternCount = 12,
            DropCount = 160, SplashCount = 48;
        // The beam turns once every 16 s. Squash makes its circle read as the sea plane.
        const float BeamLength = 15f, BeamSquash = .62f, BeamSpread = .2f, BeamTurn = 16f;
        const float SunriseTime = 10f;

        enum Phase { Festival, Storm, Easing, Still, Dawn }

        struct Mood
        {
            public Color veil, crest;
            public float rain, wave, boats, glow, gulls, lanterns, beam;
        }

        struct Wave
        {
            public Transform t; public SpriteRenderer r;
            public Vector2 p, v; public float age, life, scale; public bool foam, on;
        }

        struct Boat
        {
            public Transform t; public SpriteRenderer hull, lamp, glow, mirror, streak;
            public Vector2 p; public float heading, speed, fade, bob, rank, think, scale;
            public bool on, leaving;
        }

        struct Gull
        {
            public Transform t, st; public SpriteRenderer r, sr;
            public Vector2 p, v; public float phase; public bool on;
        }

        struct SkyLantern
        {
            public Transform t, gt; public SpriteRenderer r, g;
            public Vector2 p, v; public float age, delay, life, sway; public bool on;
        }

        struct Drop
        {
            public Transform t; public SpriteRenderer r;
            public Vector2 p; public float fall, endY; public bool on;
        }

        struct Splash
        {
            public Transform t; public SpriteRenderer r;
            public Vector2 p; public float age; public bool water, on;
        }

        // ---------- pixel art (rows read top to bottom) ----------

        static readonly string[][] WaveArt = {
            new[] { "..++..", ".+..+." },
            new[] { "..###..", ".#...#+" },
            new[] { "...##...", "..#..#+.", "+#....++" }
        };
        static readonly string[][] FoamArt = {
            new[] { ".+#+.+#+.", "+.+.#.+.+" },
            new[] { "+#+.+#+.+", ".+.#.+.#." }
        };
        static readonly string[] BoatArt = {
            ".....W.....",
            "....WSW....",
            "...WWSSW...",
            "WWWWWWWWWWW",
            ".SWWWWWWWS.",
            "..DDDDDDD.."
        };
        static readonly string[] LampArt = { ".d.", "oYo", "oYo", ".d." };
        static readonly string[] SkyLampArt = { ".dd.", "oYYo", "oYYo", "oYYo", ".rr." };
        static readonly string[][] GullArt = {
            new[] { ".........", ".##...##.", "#..#g#..#", "....g...." },
            new[] { "#.......#", ".#.....#.", "..##g##..", "....g...." },
            new[] { "....g....", "..##g##..", ".#.....#.", "#.......#" }
        };
        static readonly string[][] RingArt = {
            new[] { ".###.", "#...#", ".###." },
            new[] { "..###..", "+#...#+", "..###.." },
            new[] { "..+++++..", "+#.....#+", "..+++++.." }
        };
        static readonly string[][] SplashArt = {
            new[] { ".#.", "#.#" },
            new[] { "#...#", "....." }
        };
        static readonly string[][] DropArt = {
            new[] { ":", "+", "+", "#", "#", "#" },
            new[] { ":", ":", "+", "+", "+", "#", "#", "#" },
            new[] { ":", ":", "+", "+", "+", "+", "#", "#", "#", "#" }
        };
        static readonly string[] ShadowArt = { ".++++.", "++++++", ".++++." };
        static readonly string[] SolidArt = { "##", "##" };

        // ---------- state ----------

        Camera cam;
        Vector2 beamOrigin;
        Transform root;
        Texture2D atlas, beamTex;
        Sprite[] waveSprites, foamSprites, gullSprites, ringSprites, splashSprites, dropSprites;
        Sprite boatSprite, lampSprite, skyLampSprite, shadowSprite, solidSprite, beamSprite;
        Sprite[] owned;
        int ownedCount;

        readonly Wave[] waves = new Wave[WaveCount];
        readonly Boat[] boats = new Boat[BoatCount];
        readonly Gull[] gulls = new Gull[GullCount];
        readonly SkyLantern[] lanterns = new SkyLantern[LanternCount];
        readonly Drop[] drops = new Drop[DropCount];
        readonly Splash[] splashes = new Splash[SplashCount];
        SpriteRenderer veil, beam;
        Transform veilT, beamT;

        Mood mood;
        Phase phase;
        bool active, hidden, seeded;
        float clock, sunrise, nextFlock, nextLanterns;
        float beamCos = 1, beamSin;
        Rect view;
        Vector2 viewCentre, hero;
        uint seed = 0x9E3779B9u;

        // ---------- entry ----------

        internal void Begin(Camera camera, Vector2 lighthouse)
        {
            Release();
            cam = camera ? camera : Camera.main;
            beamOrigin = lighthouse;
            seed ^= (uint)(Mathf.Abs(lighthouse.x * 7919f + lighthouse.y * 104729f) + 1);
            if (seed == 0) seed = 0x9E3779B9u;
            BuildArt();
            BuildPools();
            phase = CurrentPhase();
            mood = Target(phase, 0);
            sunrise = 0;
            clock = 0;
            nextFlock = R(2f, 6f);
            nextLanterns = R(3f, 8f);
            hidden = false;
            seeded = false;
            active = true;
        }

        void LateUpdate()
        {
            if (!active || !cam || Time.timeScale == 0) return;
            bool inside = Inside();
            if (inside != hidden)
            {
                hidden = inside;
                root.gameObject.SetActive(!inside);
                if (!inside)
                {
                    // Story may have moved on indoors: return to the current weather at once.
                    phase = CurrentPhase();
                    mood = Target(phase, 0);
                    sunrise = 0;
                    seeded = false;
                }
            }
            if (inside) return;
            float dt = Mathf.Min(Time.deltaTime, MaxStep);
            if (dt <= 0) return;
            clock += dt;

            ReadView();
            if (!seeded) Seed();

            var next = CurrentPhase();
            if (next != phase)
            {
                if (next == Phase.Dawn && phase != Phase.Festival)
                {
                    sunrise = SunriseTime;
                    Flock(6, true);
                    nextFlock = R(2f, 4f);
                }
                phase = next;
            }
            if (sunrise > 0) sunrise = Mathf.Max(0, sunrise - dt);
            Blend(Target(phase, sunrise), dt);

            UpdateVeil();
            UpdateBeam();
            UpdateWaves(dt);
            UpdateBoats(dt);
            UpdateGulls(dt);
            UpdateLanterns(dt);
            UpdateRain(dt);
            UpdateSplashes(dt);
        }

        void OnDestroy() => Release();

        // ---------- story and mood ----------

        static bool Inside()
        {
            var game = HarborGame.Instance;
            return game && game.World && game.World.Inside;
        }

        static Phase CurrentPhase()
        {
            var game = HarborGame.Instance;
            if (!game) return Phase.Festival;
            var p = game.Progress;
            if (p.journey && p.sawStorm && p.stage < HarborProgress.Complete)
                return p.stage <= HarborProgress.Kiln ? Phase.Storm :
                    p.stage == HarborProgress.Shrine ? Phase.Easing : Phase.Still;
            return p.stage >= HarborProgress.Complete ? Phase.Dawn : Phase.Festival;
        }

        static Mood Target(Phase p, float sunriseLeft)
        {
            switch (p)
            {
                case Phase.Storm:
                    return new Mood { veil = new Color(.09f, .13f, .33f, .26f), crest = new Color(.78f, .87f, .97f, .66f),
                        rain = 1, wave = 1, boats = 0, glow = 0, gulls = 0, lanterns = 0, beam = 0 };
                case Phase.Easing:
                    return new Mood { veil = new Color(.1f, .14f, .35f, .22f), crest = new Color(.8f, .88f, .98f, .6f),
                        rain = .42f, wave = .78f, boats = 0, glow = 0, gulls = 0, lanterns = 0, beam = 0 };
                case Phase.Still:
                    return new Mood { veil = new Color(.12f, .16f, .38f, .18f), crest = new Color(.82f, .9f, 1f, .52f),
                        rain = 0, wave = .55f, boats = 0, glow = 0, gulls = .08f, lanterns = 0, beam = 0 };
                case Phase.Dawn:
                    var dawn = new Mood { veil = new Color(1f, .86f, .62f, .05f), crest = new Color(1f, .93f, .78f, .58f),
                        rain = 0, wave = .45f, boats = .5f, glow = .35f, gulls = 1, lanterns = 0, beam = .35f };
                    if (sunriseLeft > 0)
                    {
                        // A rose glow swells for the first few seconds, then settles into morning.
                        float t = 1 - sunriseLeft / SunriseTime;
                        float swell = t < .3f ? t / .3f : 1 - (t - .3f) / .7f;
                        dawn.veil = Color.Lerp(dawn.veil, new Color(1f, .56f, .46f, .2f), Mathf.SmoothStep(0, 1, swell));
                    }
                    return dawn;
                default:
                    return new Mood { veil = new Color(.98f, .5f, .34f, .07f), crest = new Color(.86f, .93f, 1f, .5f),
                        rain = 0, wave = .5f, boats = 1, glow = 1, gulls = .3f, lanterns = 1, beam = 1 };
            }
        }

        void Blend(Mood t, float dt)
        {
            float slow = 1 - Mathf.Exp(-dt * .45f), mid = 1 - Mathf.Exp(-dt * .7f), fast = 1 - Mathf.Exp(-dt * 1.4f);
            mood.veil = Color.Lerp(mood.veil, t.veil, mid);
            mood.crest = Color.Lerp(mood.crest, t.crest, mid);
            mood.rain = Mathf.Lerp(mood.rain, t.rain, slow);
            mood.wave = Mathf.Lerp(mood.wave, t.wave, slow);
            mood.boats = Mathf.Lerp(mood.boats, t.boats, mid);
            mood.glow = Mathf.Lerp(mood.glow, t.glow, mid);
            mood.gulls = Mathf.Lerp(mood.gulls, t.gulls, mid);
            mood.lanterns = Mathf.Lerp(mood.lanterns, t.lanterns, mid);
            mood.beam = Mathf.Lerp(mood.beam, t.beam, fast);
        }

        // ---------- view ----------

        void ReadView()
        {
            float h = cam.orthographicSize, w = h * cam.aspect;
            Vector2 c = cam.transform.position;
            // A ferry ride or a respawn moves the camera at once: start the area afresh.
            if (seeded && (Mathf.Abs(c.x - viewCentre.x) > w * 1.5f || Mathf.Abs(c.y - viewCentre.y) > h * 1.5f))
                seeded = false;
            viewCentre = c;
            view = new Rect(c.x - w, c.y - h, 2 * w, 2 * h);
            var player = PlayerController.Instance;
            hero = player ? (Vector2)player.transform.position + new Vector2(0, .55f) : new Vector2(1e5f, 1e5f);
        }

        void Seed()
        {
            seeded = true;
            for (int i = 0; i < WaveCount; i++) Hide(ref waves[i].on, waves[i].r);
            for (int i = 0; i < BoatCount; i++)
            {
                ref var b = ref boats[i];
                b.on = false; b.fade = 0;
                ShowBoat(ref b, false);
            }
            for (int i = 0; i < GullCount; i++) { Hide(ref gulls[i].on, gulls[i].r); gulls[i].sr.enabled = false; }
            for (int i = 0; i < LanternCount; i++) { Hide(ref lanterns[i].on, lanterns[i].r); lanterns[i].g.enabled = false; }
            for (int i = 0; i < DropCount; i++) Hide(ref drops[i].on, drops[i].r);
            for (int i = 0; i < SplashCount; i++) Hide(ref splashes[i].on, splashes[i].r);

            int want = WaveTarget();
            for (int tries = 0, made = 0; tries < want * 4 && made < want; tries++)
                if (SpawnWave(true)) made++;
            for (int i = 0; i < BoatCount; i++)
                if (boats[i].rank < mood.boats)
                    for (int tries = 0; tries < 10 && !boats[i].on; tries++) SpawnBoat(ref boats[i], true);
            int rain = RainTarget();
            for (int i = 0; i < rain; i++) SpawnDrop(true);
        }

        static void Hide(ref bool on, SpriteRenderer r) { on = false; r.enabled = false; }

        bool Near(Vector2 p, float margin) =>
            p.x > view.xMin - margin && p.x < view.xMax + margin && p.y > view.yMin - margin && p.y < view.yMax + margin;

        // Above the hero the sky effects thin out, so they never hide the player.
        float Clear(Vector2 p)
        {
            float dx = p.x - hero.x, dy = p.y - hero.y, d2 = dx * dx + dy * dy;
            return d2 >= 1.69f ? 1 : .35f + .65f * (d2 / 1.69f);
        }

        static bool Sea(float x, float y) =>
            x > MinX && x < MaxX && y > MinY && y < MaxY && !PortPlan.Land(x, y) && !PortPlan.Deck(x, y);

        // ---------- veil and lighthouse ----------

        void UpdateVeil()
        {
            var c = mood.veil;
            veil.enabled = c.a > .004f;
            if (!veil.enabled) return;
            veil.color = c;
            veilT.localPosition = new Vector3(viewCentre.x, viewCentre.y, 0);
            // Oversized so a camera that moves after this script still sees no edge.
            float s = 1.3f * PPU / 2f;
            veilT.localScale = new Vector3(view.width * s + 24, view.height * s + 24, 1);
        }

        void UpdateBeam()
        {
            float angle = clock * (Mathf.PI * 2f / BeamTurn);
            beamCos = Mathf.Cos(angle);
            beamSin = Mathf.Sin(angle);
            bool shown = mood.beam > .01f && Near(beamOrigin, BeamLength);
            beam.enabled = shown;
            if (!shown) return;
            float dx = beamCos, dy = beamSin * BeamSquash, len = Mathf.Sqrt(dx * dx + dy * dy);
            beamT.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dy, dx) * Mathf.Rad2Deg);
            beamT.localScale = new Vector3(len, .75f + .25f * len, 1);
            beam.color = new Color(1f, .9f, .56f, .17f * mood.beam);
        }

        // How brightly the beam lights a point on the water, 0 to 1.
        float BeamHit(Vector2 p)
        {
            if (!beam.enabled) return 0;
            float dx = p.x - beamOrigin.x, dy = (p.y - beamOrigin.y) / BeamSquash;
            float along = dx * beamCos + dy * beamSin;
            if (along < .6f || along > BeamLength) return 0;
            float perp = Mathf.Abs(dx * beamSin - dy * beamCos), edge = along * BeamSpread;
            if (perp > edge) return 0;
            return (1 - perp / edge) * (1 - along / BeamLength) * mood.beam;
        }

        // ---------- waves ----------

        int WaveTarget() => (int)(WaveCount * (.45f + .55f * mood.wave));

        void UpdateWaves(float dt)
        {
            int live = 0;
            for (int i = 0; i < WaveCount; i++)
            {
                ref var w = ref waves[i];
                if (!w.on) continue;
                w.age += dt;
                w.p += w.v * dt;
                if (w.age >= w.life || !Near(w.p, 2))
                {
                    Hide(ref w.on, w.r);
                    continue;
                }
                live++;
                float t = w.age / w.life;
                w.r.sprite = w.foam ? foamSprites[t < .5f ? 0 : 1] : waveSprites[Mathf.Min(2, (int)(t * 3))];
                var c = mood.crest;
                float glint = BeamHit(w.p);
                if (glint > 0) c = Color.Lerp(c, new Color(1f, .87f, .52f, 1f), glint * .8f);
                c.a = Mathf.Min(1, c.a * Mathf.Sin(t * Mathf.PI) * (1 + 1.3f * glint) * (w.foam ? .8f : 1));
                w.r.color = c;
                w.t.localPosition = w.p;
            }
            int missing = WaveTarget() - live;
            for (int k = 0; k < 8 && missing > 0; k++)
                if (SpawnWave(false)) missing--;
        }

        bool SpawnWave(bool seeding)
        {
            int slot = -1;
            for (int i = 0; i < WaveCount; i++) if (!waves[i].on) { slot = i; break; }
            if (slot < 0) return false;
            var p = new Vector2(R(view.xMin - 1, view.xMax + 1), R(view.yMin - 1, view.yMax + 1));
            if (!Sea(p.x, p.y) || !Sea(p.x - .4f, p.y) || !Sea(p.x + .4f, p.y)) return false;
            ref var w = ref waves[slot];
            w.foam = !Sea(p.x - .95f, p.y) || !Sea(p.x + .95f, p.y) || !Sea(p.x, p.y + .7f) || !Sea(p.x, p.y - .7f);
            w.p = p;
            w.life = R(1.5f, 3f) * (1.25f - .4f * mood.wave);
            w.age = seeding ? R(0, w.life * .8f) : 0;
            float drift = Wind() * .06f;
            w.v = w.foam ? new Vector2(R(-.03f, .03f), 0) : new Vector2(drift + R(-.05f, .05f), R(-.02f, .02f));
            w.scale = w.foam ? 1 : 1 + .35f * mood.wave * R();
            w.t.localScale = new Vector3(w.scale, w.scale, 1);
            w.r.flipX = R() < .5f;
            w.on = true;
            w.r.enabled = true;
            w.t.localPosition = p;
            return true;
        }

        float Wind() => .15f + 4f * mood.rain;

        // ---------- wish boats ----------

        void UpdateBoats(float dt)
        {
            int spawns = 2;
            for (int i = 0; i < BoatCount; i++)
            {
                ref var b = ref boats[i];
                bool wanted = b.rank < mood.boats;
                if (!b.on)
                {
                    if (wanted && spawns-- > 0) SpawnBoat(ref b, false);
                    continue;
                }
                b.think -= dt;
                if (b.think <= 0)
                {
                    b.think = R(.35f, .6f);
                    b.heading += R(-.15f, .15f);
                    if (!Ahead(b.p, b.heading, b.scale))
                    {
                        bool turned = false;
                        for (int k = 0; k < 5 && !turned; k++)
                        {
                            float h = b.heading + R(1f, 2.6f) * (R() < .5f ? -1 : 1);
                            if (Ahead(b.p, h, b.scale)) { b.heading = h; turned = true; }
                        }
                        if (!turned) b.leaving = true;
                    }
                }
                if (!b.leaving)
                {
                    var step = new Vector2(Mathf.Cos(b.heading), Mathf.Sin(b.heading)) * (b.speed * dt);
                    if (Sea(b.p.x + step.x, b.p.y + step.y)) b.p += step;
                    else b.think = 0;
                }
                bool keep = wanted && !b.leaving && Near(b.p, 4);
                b.fade = Mathf.MoveTowards(b.fade, keep ? 1 : 0, dt / 2.2f);
                if (b.fade <= 0 && !keep)
                {
                    b.on = false;
                    ShowBoat(ref b, false);
                    continue;
                }
                DrawBoat(ref b);
            }
        }

        bool Ahead(Vector2 p, float heading, float scale)
        {
            float c = Mathf.Cos(heading), s = Mathf.Sin(heading), reach = .9f * scale;
            float ax = p.x + c * reach, ay = p.y + s * reach;
            return Sea(ax, ay) && Sea(ax - s * .35f, ay + c * .35f) && Sea(ax + s * .35f, ay - c * .35f);
        }

        void SpawnBoat(ref Boat b, bool seeding)
        {
            var p = new Vector2(R(view.xMin - 3, view.xMax + 3), R(view.yMin - 3, view.yMax + 3));
            bool outside = !Near(p, -.5f);
            float dx = p.x - hero.x, dy = p.y - hero.y;
            // Boats drift in from beyond the screen; only a few fade in on open water in view.
            if (!seeding && !outside && (R() > .35f || dx * dx + dy * dy < 9)) return;
            if (!Sea(p.x, p.y) || !Sea(p.x - .5f, p.y) || !Sea(p.x + .5f, p.y) || !Sea(p.x, p.y - .45f)) return;
            b.p = p;
            b.heading = R(0, Mathf.PI * 2);
            b.speed = R(.1f, .2f);
            b.bob = R(0, 6.3f);
            b.think = 0;
            b.scale = R(1f, 1.15f);
            b.fade = seeding ? R(.5f, 1f) : 0;
            b.leaving = false;
            b.on = true;
            b.t.localScale = new Vector3(b.scale, b.scale, 1);
            ShowBoat(ref b, true);
            DrawBoat(ref b);
        }

        static void ShowBoat(ref Boat b, bool on)
        {
            b.hull.enabled = on; b.lamp.enabled = on; b.glow.enabled = on;
            b.mirror.enabled = on; b.streak.enabled = on;
        }

        void DrawBoat(ref Boat b)
        {
            float bob = Mathf.Sin(clock * 1.6f + b.bob) * .035f;
            b.t.localPosition = new Vector3(b.p.x, b.p.y + bob, 0);
            bool left = Mathf.Cos(b.heading) < 0;
            b.hull.flipX = left;
            b.mirror.flipX = left;
            // The lantern sits near the stern; its flame breathes slowly, never flashes.
            float stern = left ? .19f : -.19f;
            b.lamp.transform.localPosition = new Vector3(stern, .19f, 0);
            float breathe = .86f + .14f * Mathf.Sin(clock * 1.3f + b.bob * 2);
            float glow = mood.glow * b.fade;
            b.hull.color = new Color(1, 1, 1, b.fade);
            b.lamp.color = new Color(1, 1, 1, b.fade * (.45f + .55f * mood.glow));
            b.glow.transform.localPosition = new Vector3(stern, .31f, 0);
            b.glow.color = new Color(1f, .7f, .36f, .3f * glow * breathe);
            b.glow.enabled = glow > .01f;
            float wobble = 1 + .05f * Mathf.Sin(clock * 3.1f + b.bob);
            b.mirror.transform.localScale = new Vector3(wobble, .75f, 1);
            b.mirror.color = new Color(.55f, .66f, .9f, .2f * b.fade);
            b.streak.transform.localPosition = new Vector3(stern, -.3f, 0);
            b.streak.transform.localScale = new Vector3(.16f * wobble, .5f, 1);
            b.streak.color = new Color(1f, .74f, .4f, .17f * glow * breathe);
            b.streak.enabled = glow > .01f;
        }

        // ---------- gulls ----------

        void UpdateGulls(float dt)
        {
            if (mood.gulls > .04f)
            {
                nextFlock -= dt;
                if (nextFlock <= 0)
                {
                    Flock(mood.gulls > .6f ? RI(2, 5) : RI(1, 3), false);
                    nextFlock = Mathf.Lerp(16f, 4.5f, mood.gulls) * R(.7f, 1.3f);
                }
            }
            for (int i = 0; i < GullCount; i++)
            {
                ref var g = ref gulls[i];
                if (!g.on) continue;
                g.phase += dt;
                g.p += g.v * dt;
                if (!Near(g.p, 3.5f))
                {
                    Hide(ref g.on, g.r);
                    g.sr.enabled = false;
                    continue;
                }
                // Short bursts of flapping between long glides.
                float cycle = Mathf.Repeat(g.phase, 2.6f);
                int frame = cycle < .9f ? ((int)(cycle * 9) & 1) == 0 ? 1 : 2 : 0;
                g.r.sprite = gullSprites[frame];
                float y = g.p.y + Mathf.Sin(g.phase * 1.7f) * .08f;
                g.t.localPosition = new Vector3(g.p.x, y, 0);
                g.r.color = new Color(1, 1, 1, Clear(g.p));
                g.st.localPosition = new Vector3(g.p.x + .7f, y - 2.1f, 0);
            }
        }

        void Flock(int count, bool rising)
        {
            float dir = R() < .5f ? 1 : -1;
            float startX = dir > 0 ? view.xMin - 1.5f : view.xMax + 1.5f;
            float baseY = rising ? view.yMin + view.height * .2f : view.yMin + view.height * R(.2f, .85f);
            float vy = rising ? R(.35f, .7f) : R(-.3f, .3f);
            for (int i = 0, n = 0; i < GullCount && n < count; i++)
            {
                ref var g = ref gulls[i];
                if (g.on) continue;
                g.p = new Vector2(startX - dir * (n * .75f + R(0, .4f)), baseY + R(-.7f, .7f) + n * .18f);
                g.v = new Vector2(dir * R(2f, 2.6f), vy + R(-.1f, .1f));
                g.phase = R(0, 2.6f);
                g.r.flipX = dir < 0;
                g.on = true;
                g.r.enabled = true;
                g.sr.enabled = true;
                n++;
            }
        }

        // ---------- sky lanterns ----------

        void UpdateLanterns(float dt)
        {
            if (mood.lanterns > .3f)
            {
                nextLanterns -= dt;
                if (nextLanterns <= 0)
                {
                    ReleaseLanterns(RI(3, 6));
                    nextLanterns = R(14f, 24f);
                }
            }
            for (int i = 0; i < LanternCount; i++)
            {
                ref var l = ref lanterns[i];
                if (!l.on) continue;
                if (l.delay > 0) { l.delay -= dt; continue; }
                l.age += dt;
                l.p += new Vector2(l.v.x + Mathf.Sin(l.age * .9f + l.sway) * .1f, l.v.y) * dt;
                if (l.age >= l.life || l.p.y > view.yMax + 2 || !Near(l.p, 4))
                {
                    Hide(ref l.on, l.r);
                    l.g.enabled = false;
                    continue;
                }
                float a = Mathf.Min(1, l.age / 1.5f) * Mathf.Min(1, (l.life - l.age) / 3f) * mood.lanterns * Clear(l.p);
                float s = 1 - .25f * (l.age / l.life);
                l.r.enabled = true;
                l.g.enabled = true;
                l.t.localPosition = l.p;
                l.t.localScale = new Vector3(s, s, 1);
                l.r.color = new Color(1, 1, 1, a);
                l.gt.localPosition = l.p + new Vector2(0, .14f * s);
                l.gt.localScale = Vector3.one * (.75f * s);
                l.g.color = new Color(1f, .64f, .3f, .24f * a);
            }
        }

        void ReleaseLanterns(int count)
        {
            float x = view.xMin + view.width * R(.15f, .85f);
            if (Mathf.Abs(x - hero.x) < 3) x += x < viewCentre.x ? -4 : 4;
            var start = new Vector2(x, view.yMin - .6f);
            var v = new Vector2(R(-.12f, .18f), R(.32f, .45f));
            float lean = R() < .5f ? -.45f : .45f;
            for (int i = 0, n = 0; i < LanternCount && n < count; i++)
            {
                ref var l = ref lanterns[i];
                if (l.on) continue;
                l.p = start + new Vector2(n * lean + R(-.2f, .2f), -n * .55f);
                l.v = v + new Vector2(R(-.03f, .03f), R(-.03f, .03f));
                l.age = 0;
                l.delay = n * .35f;
                l.life = (view.height + 4f) / l.v.y;
                l.sway = R(0, 6.3f);
                l.on = true;
                l.r.enabled = false;
                l.g.enabled = false;
                n++;
            }
        }

        // ---------- rain ----------

        int RainTarget()
        {
            float area = Mathf.Clamp(view.width * view.height / (22f * 12.4f), .6f, 1f);
            return Mathf.Min(DropCount, (int)(DropCount * mood.rain * area));
        }

        void UpdateRain(float dt)
        {
            int live = 0;
            float wind = Wind();
            var tilt = Quaternion.Euler(0, 0, Mathf.Atan2(wind, 16f) * Mathf.Rad2Deg);
            for (int i = 0; i < DropCount; i++)
            {
                ref var d = ref drops[i];
                if (!d.on) continue;
                d.p.x += wind * dt;
                d.p.y -= d.fall * dt;
                if (d.p.y <= d.endY)
                {
                    Hide(ref d.on, d.r);
                    if (R() < .6f) SpawnSplash(new Vector2(d.p.x, d.endY));
                    continue;
                }
                if (d.p.x > view.xMax + 3 || d.p.x < view.xMin - 8)
                {
                    Hide(ref d.on, d.r);
                    continue;
                }
                live++;
                d.t.localPosition = d.p;
                d.t.localRotation = tilt;
                d.r.color = new Color(.72f, .8f, 1f, .3f * Clear(d.p));
            }
            int missing = RainTarget() - live;
            for (int k = 0; k < 14 && missing > 0; k++, missing--) SpawnDrop(false);
        }

        void SpawnDrop(bool seeding)
        {
            int slot = -1;
            for (int i = 0; i < DropCount; i++) if (!drops[i].on) { slot = i; break; }
            if (slot < 0) return;
            ref var d = ref drops[slot];
            d.fall = R(14f, 18f);
            float lead = Wind() * (view.height + 2) / d.fall;
            d.endY = R(view.yMin - .5f, view.yMax - .5f);
            d.p = new Vector2(R(view.xMin - lead, view.xMax + 1), seeding ? R(d.endY, view.yMax + 2) : view.yMax + R(0, 2));
            d.r.sprite = dropSprites[RI(0, 3)];
            d.on = true;
            d.r.enabled = true;
            d.t.localPosition = d.p;
        }

        void SpawnSplash(Vector2 p)
        {
            for (int i = 0; i < SplashCount; i++)
            {
                ref var s = ref splashes[i];
                if (s.on) continue;
                s.p = p;
                s.age = 0;
                s.water = Sea(p.x, p.y);
                s.on = true;
                s.r.enabled = true;
                s.t.localPosition = p;
                return;
            }
        }

        void UpdateSplashes(float dt)
        {
            for (int i = 0; i < SplashCount; i++)
            {
                ref var s = ref splashes[i];
                if (!s.on) continue;
                s.age += dt;
                float life = s.water ? .4f : .22f;
                if (s.age >= life) { Hide(ref s.on, s.r); continue; }
                float t = s.age / life;
                s.r.sprite = s.water ? ringSprites[Mathf.Min(2, (int)(t * 3))] : splashSprites[t < .5f ? 0 : 1];
                s.r.color = s.water ? new Color(.78f, .87f, 1f, .42f * (1 - t)) : new Color(.8f, .86f, 1f, .38f * (1 - t));
            }
        }

        // ---------- building ----------

        void BuildPools()
        {
            root = new GameObject("Harbor festival").transform;
            root.SetParent(transform, false);

            veil = Renderer("Dusk veil", solidSprite, OrderVeil, out veilT);
            beam = Renderer("Lighthouse beam", beamSprite, OrderBeam, out beamT);
            beamT.localPosition = beamOrigin;

            for (int i = 0; i < WaveCount; i++)
                waves[i].r = Renderer("Wave", waveSprites[0], OrderWave, out waves[i].t);
            for (int i = 0; i < BoatCount; i++)
            {
                ref var b = ref boats[i];
                b.hull = Renderer("Wish boat", boatSprite, OrderBoat, out b.t);
                b.lamp = Child(b.t, lampSprite, OrderBoat);
                b.glow = Child(b.t, BossArt.SoftDisc, OrderLamp);
                b.mirror = Child(b.t, boatSprite, OrderMirror);
                b.mirror.flipY = true;
                b.streak = Child(b.t, BossArt.SoftDisc, OrderMirror);
                b.glow.transform.localScale = new Vector3(.95f, .95f, 1);
                // Boats are dropped in a fixed order as the storm thins the water.
                b.rank = (i + .5f) / BoatCount;
                ShowBoat(ref b, false);
            }
            for (int i = 0; i < GullCount; i++)
            {
                gulls[i].r = Renderer("Gull", gullSprites[0], OrderGull, out gulls[i].t);
                gulls[i].sr = Renderer("Gull shadow", shadowSprite, OrderShadow, out gulls[i].st);
                gulls[i].sr.color = new Color(.05f, .04f, .12f, .16f);
            }
            for (int i = 0; i < LanternCount; i++)
            {
                lanterns[i].r = Renderer("Sky lantern", skyLampSprite, OrderSky, out lanterns[i].t);
                lanterns[i].g = Renderer("Sky lantern glow", BossArt.SoftDisc, OrderSkyGlow, out lanterns[i].gt);
            }
            for (int i = 0; i < DropCount; i++)
                drops[i].r = Renderer("Rain", dropSprites[0], OrderRain, out drops[i].t);
            for (int i = 0; i < SplashCount; i++)
                splashes[i].r = Renderer("Splash", ringSprites[0], OrderSplash, out splashes[i].t);
        }

        SpriteRenderer Renderer(string label, Sprite sprite, int order, out Transform t)
        {
            var sr = BossArt.NewSprite(root, label, sprite, Color.white, order);
            sr.enabled = false;
            t = sr.transform;
            return sr;
        }

        static SpriteRenderer Child(Transform parent, Sprite sprite, int order)
        {
            var sr = BossArt.NewSprite(parent, "Part", sprite, Color.white, order);
            sr.enabled = false;
            return sr;
        }

        // All small sprites share one point-filtered atlas so they batch together.
        void BuildArt()
        {
            const int size = 64;
            atlas = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Harbor festival atlas", filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave
            };
            var px = new Color32[size * size];
            owned = new Sprite[32];
            ownedCount = 0;
            int ax = 1, ay = 1, row = 0;
            RectInt Paint(string[] rows)
            {
                int h = rows.Length, w = rows[0].Length;
                if (ax + w + 1 > size) { ax = 1; ay += row + 1; row = 0; }
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        px[(ay + y) * size + ax + x] = Palette(rows[h - 1 - y][x]);
                var r = new RectInt(ax, ay, w, h);
                ax += w + 1;
                row = Mathf.Max(row, h);
                return r;
            }
            RectInt[] PaintAll(string[][] set)
            {
                var r = new RectInt[set.Length];
                for (int i = 0; i < set.Length; i++) r[i] = Paint(set[i]);
                return r;
            }
            var boatR = Paint(BoatArt);
            var lampR = Paint(LampArt);
            var skyR = Paint(SkyLampArt);
            var gullR = PaintAll(GullArt);
            var waveR = PaintAll(WaveArt);
            var foamR = PaintAll(FoamArt);
            var ringR = PaintAll(RingArt);
            var splashR = PaintAll(SplashArt);
            var dropR = PaintAll(DropArt);
            var shadowR = Paint(ShadowArt);
            var solidR = Paint(SolidArt);
            atlas.SetPixels32(px);
            atlas.Apply(false, true);

            boatSprite = Make(atlas, boatR, new Vector2(.5f, 1f / 6), PPU);
            lampSprite = Make(atlas, lampR, new Vector2(.5f, 0), PPU);
            skyLampSprite = Make(atlas, skyR, new Vector2(.5f, .5f), PPU);
            gullSprites = MakeAll(gullR);
            waveSprites = MakeAll(waveR);
            foamSprites = MakeAll(foamR);
            ringSprites = MakeAll(ringR);
            splashSprites = MakeAll(splashR);
            dropSprites = MakeAll(dropR);
            shadowSprite = Make(atlas, shadowR, new Vector2(.5f, .5f), PPU);
            solidSprite = Make(atlas, new RectInt(solidR.x + 1, solidR.y + 1, 1, 1), new Vector2(.5f, .5f), PPU / 2f);

            // A soft cone, pivoted at the lamp. Bilinear keeps the edges gentle.
            const int bw = 128, bh = 64;
            beamTex = new Texture2D(bw, bh, TextureFormat.RGBA32, false)
            {
                name = "Harbor festival beam", filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave
            };
            var cone = new Color32[bw * bh];
            for (int y = 0; y < bh; y++)
                for (int x = 0; x < bw; x++)
                {
                    float u = (x + .5f) / bw, across = Mathf.Abs((y + .5f) / bh * 2 - 1) * .25f;
                    float spread = across / u / BeamSpread;
                    float a = (1 - Mathf.SmoothStep(.55f, 1f, spread)) * Mathf.SmoothStep(0, .08f, u) * Mathf.Pow(1 - u, 1.3f);
                    cone[y * bw + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255));
                }
            beamTex.SetPixels32(cone);
            beamTex.Apply(false, true);
            beamSprite = Make(beamTex, new RectInt(0, 0, bw, bh), new Vector2(0, .5f), bw / BeamLength);
        }

        Sprite[] MakeAll(RectInt[] rects)
        {
            var s = new Sprite[rects.Length];
            for (int i = 0; i < rects.Length; i++)
                s[i] = Make(atlas, rects[i], new Vector2(.5f, .5f), PPU);
            return s;
        }

        Sprite Make(Texture2D tex, RectInt r, Vector2 pivot, float ppu)
        {
            var s = Sprite.Create(tex, new Rect(r.x, r.y, r.width, r.height), pivot, ppu, 0, SpriteMeshType.FullRect);
            s.name = tex.name;
            s.hideFlags = HideFlags.DontSave;
            if (ownedCount == owned.Length) System.Array.Resize(ref owned, owned.Length * 2);
            owned[ownedCount++] = s;
            return s;
        }

        static Color32 Palette(char c)
        {
            switch (c)
            {
                case '#': return new Color32(255, 255, 255, 255);
                case '+': return new Color32(255, 255, 255, 140);
                case ':': return new Color32(255, 255, 255, 70);
                case 'W': return new Color32(246, 238, 220, 255);
                case 'S': return new Color32(206, 196, 186, 255);
                case 'D': return new Color32(150, 150, 168, 255);
                case 'd': return new Color32(92, 52, 40, 255);
                case 'o': return new Color32(255, 140, 52, 255);
                case 'Y': return new Color32(255, 226, 140, 255);
                case 'r': return new Color32(255, 110, 60, 255);
                case 'g': return new Color32(178, 184, 200, 255);
                default: return new Color32(0, 0, 0, 0);
            }
        }

        // ---------- cleanup ----------

        void Release()
        {
            active = false;
            if (root) Destroy(root.gameObject);
            root = null;
            for (int i = 0; i < ownedCount; i++) if (owned[i]) Destroy(owned[i]);
            ownedCount = 0;
            if (atlas) Destroy(atlas);
            if (beamTex) Destroy(beamTex);
            atlas = beamTex = null;
        }

        // ---------- random (no allocation, independent of UnityEngine.Random) ----------

        float R()
        {
            seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5;
            return (seed & 0xFFFFFF) / 16777216f;
        }
        float R(float a, float b) => a + (b - a) * R();
        int RI(int a, int b) => a + Mathf.Min(b - a - 1, (int)(R() * (b - a)));
    }
}
