using System;
using System.Collections.Generic;
using UnityEngine;

namespace Cinderport
{
    // Pixel staging for the five original-map guardians: wind-up, release and
    // recovery beats that sit on top of the existing telegraphs. Visual only.
    // Nothing here changes timing, damage or hit areas. Every beat waits while
    // the game is paused or blocked, and the reduced-flash setting dims the
    // bright accents. Large shapes stay faint so the player and warnings show.
    [DisallowMultipleComponent]
    internal sealed class InlandBossShow : MonoBehaviour
    {
        // Palette from ART_BIBLE section 01.
        static readonly Color Lamp = new Color(.965f, .74f, .39f);      // Lantern gold / 航灯の金 / 航灯金
        static readonly Color Paper = new Color(1f, .94f, .81f);        // Letter white / 便箋の白 / 信纸白
        static readonly Color Ink = new Color(.047f, .07f, .165f);      // Harbor ink / 港の墨色 / 深港墨
        static readonly Color Leaf = new Color(.36f, .72f, .3f);
        static readonly Color Berry = new Color(.55f, .3f, .85f);

        const int Ground = -2;                  // alongside InlandStrike's base, below actors
        // Inland tilemaps are at -4/-3. Keep small accents above the body, under the timing dial.
        const int Fx = 1;

        struct Beat
        {
            public float left;
            public Action act;
            public InlandStrike mark;
            public bool needsMark;
        }

        readonly List<Beat> beats = new List<Beat>();
        InlandBoss boss;
        int id = -1;
        SpiderBossAI spider;
        BossShrink grape;
        CrystalKnightAI knight;
        Color theme;
        float lastCue = -9;
        float trailUntil, nextTrail;

        SpiderBossAI.BossState lastSpider;
        bool wasChanneling, wasExposed, wasResting;
        int lastVolleys = -1;

        internal static InlandBossShow Attach(InlandBoss owner, int bossId)
        {
            var show = owner.GetComponent<InlandBossShow>();
            if (!show) show = owner.gameObject.AddComponent<InlandBossShow>();
            show.boss = owner;
            show.id = bossId;
            show.theme = InlandBoss.ThemeMain(bossId);
            show.spider = owner.GetComponent<SpiderBossAI>();
            show.grape = owner.GetComponent<BossShrink>();
            show.knight = owner.GetComponent<CrystalKnightAI>();
            if (show.spider) show.lastSpider = show.spider.CurrentState;
            if (show.grape) show.lastVolleys = show.grape.VolleysLeft;
            return show;
        }

        // ---------------------------------------------------------------- helpers

        static bool Frozen => HarborGame.Blocked || Time.timeScale <= 0f;
        static bool Bright => HarborSettings.Flashes;
        static float Lum => Bright ? 1f : .55f;
        static int Count(int n) => Bright ? n : Mathf.Max(2, n / 2);
        Color Glint => Bright ? Color.white : Color.Lerp(theme, Paper, .35f);
        bool Live => boss && !boss.IsDefeated && boss.Health > 0 && isActiveAndEnabled;
        static Transform Root => InlandCombat.FxRoot;

        SpriteRenderer Body()
        {
            SpriteRenderer best = null;
            float area = 0;
            foreach (var sr in GetComponentsInChildren<SpriteRenderer>())
            {
                if (!sr.enabled || !sr.sprite || sr.color.a < .2f) continue;
                Vector3 s = sr.bounds.size;
                if (s.x * s.y > area) { area = s.x * s.y; best = sr; }
            }
            return best;
        }

        Bounds BodyBounds()
        {
            var sr = Body();
            return sr ? sr.bounds : new Bounds(transform.position, Vector3.one);
        }

        Vector2 Center => BodyBounds().center;
        Vector2 Feet { get { var b = BodyBounds(); return new Vector2(b.center.x, b.min.y + b.size.y * .12f); } }
        Vector2 Crown { get { var b = BodyBounds(); return new Vector2(b.center.x, b.max.y - b.size.y * .1f); } }

        static void Fade(Sprite s, Vector2 at, Vector3 a, Vector3 b, Color c, float alpha, float life, int order,
            float angle = 0)
            => InlandFade.Create(Root, s, at, a, b, c, alpha * Lum, life, order,
                rotation: Quaternion.Euler(0, 0, angle));

        static void Diamond(Vector2 at, float size, Color c, float life, int order = Fx) =>
            Fade(BossArt.Square, at, Vector3.one * size, Vector3.one * size * .3f, c, .95f, life, order, 45);

        // A thin straight stroke, e.g. a taut web strand or a glinting crystal line.
        static void Stroke(Vector2 from, float angle, float length, float width, float grow, Color c, float alpha,
            float life, int order)
        {
            Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            Fade(BossArt.Square, from + dir * length * .5f, new Vector3(length, width, 1),
                new Vector3(length * grow, width * .5f, 1), c, alpha, life, order, angle);
        }

        void Afterimage(float alpha, float life, Vector3 drift = default)
        {
            var sr = Body();
            if (!sr) return;
            var f = InlandFade.Create(Root, sr.sprite, (Vector2)sr.transform.position + (Vector2)drift,
                sr.transform.lossyScale, sr.transform.lossyScale * 1.06f, theme, alpha * Lum, life,
                sr.sortingOrder - 1, sr.flipX, sr.transform.rotation);
            var copy = f.GetComponent<SpriteRenderer>();
            copy.sortingLayerID = sr.sortingLayerID;
            copy.flipY = sr.flipY;
        }

        void After(float seconds, Action act, InlandStrike mark = null)
        {
            beats.Add(new Beat { left = seconds, act = act, mark = mark, needsMark = mark != null });
        }

        internal void Cancel()
        {
            beats.Clear();
            trailUntil = 0;
        }

        void OnDisable() => Cancel();

        // ---------------------------------------------------------------- hooks from InlandBoss

        // The controller has just committed to its main move.
        internal void Attack()
        {
            if (!Live || !InlandCombat.CanAct) return;
            lastCue = Time.time;
            switch (id)
            {
                case 0: KingGather(); break;
                case 1: GhostSigil(); break;
                case 2: KnightRelease(); break;
            }
        }

        // A warning marking was placed; stage the moment it resolves.
        internal void Telegraph(InlandStrike mark, float warn)
        {
            if (!mark || !Live) return;
            Vector2 at = mark.Origin;
            float angle = mark.Angle, length = mark.Length;
            bool lane = mark.name.Contains("Lane");
            if (id == 2) After(Mathf.Max(0, warn - .45f), () => KnightDrop(at), mark);
            After(warn, () => Impact(at, lane, angle, length), mark);
        }

        // The guardian has finished a move and opened itself up.
        internal void Recover(float seconds)
        {
            if (!Live || !InlandCombat.CanAct) return;
            if (id == 4) SpiderLand();
            else if (id == 1 && Time.time - lastCue > .2f) GhostSettle(seconds);
        }

        // ---------------------------------------------------------------- update

        void Update()
        {
            if (!boss || Frozen) return;
            for (int i = 0; i < beats.Count; i++)
            {
                var b = beats[i];
                b.left -= Time.deltaTime;
                beats[i] = b;
            }
            for (int i = beats.Count - 1; i >= 0; i--)
            {
                var b = beats[i];
                if (b.left > 0) continue;
                beats.RemoveAt(i);
                // A marking cleared early (defeat, scene change) cancels its finish.
                if ((b.needsMark && !b.mark) || !Live) continue;
                b.act?.Invoke();
            }
            if (!Live)
            {
                beats.Clear();
                return;
            }
            if (!InlandCombat.CanAct) return;
            PollSpider();
            PollGrape();
            PollKnight();
            if (Time.time < trailUntil && Time.time >= nextTrail)
            {
                nextTrail = Time.time + .07f;
                Afterimage(.38f, .28f);
            }
        }

        void PollSpider()
        {
            if (!spider) return;
            var now = spider.CurrentState;
            if (now != lastSpider)
            {
                if (now == SpiderBossAI.BossState.Attack) SpiderSpit();
                else if (now == SpiderBossAI.BossState.Leap) SpiderCrouch();
            }
            lastSpider = now;
        }

        void PollGrape()
        {
            if (!grape) return;
            bool channel = grape.IsChanneling, exposed = grape.IsExposed;
            int volleys = grape.VolleysLeft;
            if (channel && !wasChanneling) GrapeCurl();
            if (exposed && !wasExposed) GrapeExposed();
            if (lastVolleys >= 0 && volleys < lastVolleys) GrapeVolley(volleys <= 4);
            wasChanneling = channel;
            wasExposed = exposed;
            lastVolleys = volleys;
        }

        void PollKnight()
        {
            if (!knight) return;
            bool resting = knight.IsResting;
            if (resting && !wasResting) KnightRest();
            wasResting = resting;
        }

        // ---------------------------------------------------------------- shared impact

        void Impact(Vector2 at, bool lane, float angle, float length)
        {
            switch (id)
            {
                case 0: KingSplash(at); break;
                case 1:
                    if (lane) GhostLane(at, angle, length);
                    else GenericPop(at);
                    break;
                case 2: KnightShatter(at); break;
                case 4: SpiderVenom(at); break;
                default: GenericPop(at); break;
            }
        }

        void GenericPop(Vector2 at)
        {
            BossArt.Burst(Root, at, theme, Glint, Count(12), 1.5f, 3.5f, .05f, .11f, .45f, order: Fx);
            Fade(BossArt.FineRing, at, Vector3.one * .6f, Vector3.one * 3f, theme, .4f, .38f, Ground);
        }

        // ---------------------------------------------------------------- 0 · Tide-Crowned Slime King
        // Squash, a crown glint and droplets drawn up as the body vanishes;
        // a squashed splash ring and a gold crown pop on landing.

        void KingGather()
        {
            Vector2 feet = Feet, crown = Crown;
            Fade(BossArt.Ellipse, feet, new Vector3(2.2f, .8f, 1), new Vector3(.6f, .25f, 1), theme, .35f, .45f, Ground);
            BossArt.Burst(Root, feet, theme, Color.Lerp(theme, Paper, .5f), Count(14), .6f, 2.2f, .06f, .12f, .5f,
                gravity: -.35f, radius: .6f, order: Fx);
            Diamond(crown, .3f, Lamp, .35f);
            After(.12f, () => Diamond(Crown + new Vector2(.18f, .06f), .18f, Glint, .25f));
            InlandCombat.Play("whoosh", .22f, 1.35f);
        }

        void KingSplash(Vector2 at)
        {
            Fade(BossArt.Ellipse, at, new Vector3(1.2f, .5f, 1), new Vector3(3.6f, 1.5f, 1), theme, .42f, .5f, Ground);
            Fade(BossArt.FineRing, at, new Vector3(.8f, .4f, 1), new Vector3(3.2f, 1.4f, 1), Glint, .5f, .32f, Ground);
            BossArt.Burst(Root, at, theme, Color.Lerp(theme, Paper, .6f), Count(20), 2.2f, 4.6f, .06f, .13f, .55f,
                gravity: 1.4f, radius: .4f, order: Fx);
            After(.08f, () => Diamond(Crown, .34f, Lamp, .4f));
            // A few droplets fall back as the king re-forms.
            After(.25f, () => BossArt.Burst(Root, Center, theme, theme, Count(6), .4f, 1.1f, .05f, .09f, .6f,
                gravity: 1.8f, radius: .5f, order: Fx));
        }

        // ---------------------------------------------------------------- 1 · Dread Magistrate
        // A hollow court seal tightens under the robe; wisps trail the lane sweep;
        // the robe sags into a slow afterimage while resting.

        void GhostSigil()
        {
            Vector2 feet = Feet;
            Fade(BossArt.Ring, feet, Vector3.one * 2.8f, Vector3.one * .7f, theme, .4f, .55f, Ground);
            Fade(BossArt.FineRing, feet, Vector3.one * .5f, Vector3.one * 2.4f, Color.Lerp(theme, Paper, .4f), .35f, .6f, Ground);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90 + 45;
                Vector2 o = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad) * .5f) * 1.1f;
                After(i * .07f, () => Diamond(feet + o, .16f, Paper, .45f, Ground + 1));
            }
            BossArt.Burst(Root, Center, theme, Paper, Count(10), .3f, 1f, .05f, .1f, .8f, gravity: -.4f, radius: .7f,
                order: Fx);
            Afterimage(.3f, .5f);
            InlandCombat.Play("whoosh", .2f, .7f);
        }

        void GhostLane(Vector2 origin, float angle, float length)
        {
            Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            Stroke(origin, angle, length, .14f, 1.02f, Glint, .45f, .3f, Fx);
            int steps = Bright ? 6 : 3;
            for (int i = 0; i < steps; i++)
            {
                Vector2 p = origin + dir * length * (i + .5f) / steps;
                After(i * .04f, () => BossArt.Burst(Root, p, theme, Paper, 4, .3f, 1.2f, .05f, .1f, .55f,
                    gravity: -.5f, radius: .25f, order: Fx));
            }
        }

        void GhostSettle(float seconds)
        {
            Afterimage(.3f, Mathf.Min(.7f, seconds * .5f), new Vector3(0, -.12f));
            BossArt.Burst(Root, Feet, theme, Ink, Count(8), .2f, .6f, .06f, .12f, .9f, gravity: .2f, radius: .6f,
                order: Fx);
        }

        // ---------------------------------------------------------------- 2 · Crystal Warden
        // Facets flash one after another and a straight line lights toward the
        // target; a crystal falls and shatters; spent shards drop while resting.

        void KnightRelease()
        {
            var b = BodyBounds();
            for (int i = 0; i < 3; i++)
            {
                Vector2 p = (Vector2)b.center + new Vector2((i - 1) * b.extents.x * .55f, (i % 2 == 0 ? .3f : -.1f) * b.extents.y);
                After(i * .06f, () => Diamond(p, .22f, Glint, .3f));
            }
            if (InlandCombat.TryGetPlayerPoint(out Vector2 hero))
            {
                Vector2 from = Feet, d = hero - from;
                float len = Mathf.Min(d.magnitude, 3.2f);
                if (len > .3f)
                    Stroke(from, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, len, .1f, 1f, theme, .38f, .4f, Ground);
            }
            BossArt.Burst(Root, b.center, theme, Glint, Count(8), 1.2f, 2.6f, .04f, .09f, .35f, radius: .3f, order: Fx);
        }

        void KnightDrop(Vector2 at)
        {
            // Shimmer on the floor just before the crystal lands.
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120 + 30;
                Vector2 o = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad) * .55f) * .9f;
                After(i * .08f, () => Diamond(at + o, .14f, Color.Lerp(theme, Paper, .5f), .3f, Ground + 1));
            }
        }

        void KnightShatter(Vector2 at)
        {
            BossArt.Burst(Root, at, theme, Glint, Count(16), 2f, 4.4f, .05f, .12f, .5f, gravity: 1.2f, radius: .3f,
                order: Fx);
            for (int i = 0; i < 4; i++)
                Stroke(at, i * 45 + 22.5f, .9f, .07f, 2.2f, Color.Lerp(theme, Paper, .4f), .4f, .3f, Ground);
            Fade(BossArt.FineRing, at, Vector3.one * .5f, Vector3.one * 2.8f, theme, .35f, .35f, Ground);
        }

        void KnightRest()
        {
            var b = BodyBounds();
            BossArt.Burst(Root, new Vector2(b.center.x, b.max.y - b.extents.y * .3f), theme, Color.Lerp(theme, Ink, .3f),
                Count(10), .3f, 1f, .05f, .1f, .8f, gravity: 1.6f, radius: b.extents.x * .6f, order: Fx);
            Fade(BossArt.Ellipse, Feet, new Vector3(1.6f, .5f, 1), new Vector3(2.2f, .7f, 1), Ink, .28f, 1f, Ground);
        }

        // ---------------------------------------------------------------- 3 · Briar Sovereign
        // Briars curl inward while channeling; ripe fruit bursts on each volley;
        // a gold core pulse marks the opening.

        void GrapeCurl()
        {
            var bounds=BodyBounds();
            Vector2 c=bounds.center;
            float reach=Mathf.Clamp(bounds.extents.x+.36f,1.22f,3.65f);
            var vine=Color.Lerp(Leaf,Lamp,.32f);
            Fade(BossArt.FineRing,c,Vector3.one*reach*2.15f,Vector3.one*reach*1.44f,vine,.46f,.64f,Fx);
            for(int i=0;i<8;i++)
            {
                float a=i*45+22.5f;
                Vector2 dir=new Vector2(Mathf.Cos(a*Mathf.Deg2Rad),Mathf.Sin(a*Mathf.Deg2Rad));
                var tip=c+dir*reach;
                After(i*.035f,()=>{
                    Stroke(tip,a+144,reach*.51f,.09f,.45f,vine,.62f,.45f,Fx);
                    Diamond(tip,.26f,Paper,.38f);
                });
            }
            BossArt.Burst(Root,c,Leaf,theme,Count(10),.4f,1.2f,.06f,.12f,.6f,radius:reach,order:Fx);
        }

        void GrapeVolley(bool late)
        {
            Vector2 c = Center;
            BossArt.Burst(Root, c, Berry, theme, Count(late ? 14 : 10), 1.6f, 3.6f, .07f, .14f, .5f,
                gravity: .9f, radius: .35f, order: Fx);
            Fade(BossArt.Disc, c, Vector3.one * .5f, Vector3.one * 1.5f, theme, .3f, .22f, Fx);
            Diamond(Crown, .2f, Leaf, .3f);
        }

        void GrapeExposed()
        {
            Vector2 c = Center;
            Fade(BossArt.FineRing, c, Vector3.one * .5f, Vector3.one * 2.4f, Lamp, .55f, .45f, Fx);
            After(.18f, () => Fade(BossArt.FineRing, c, Vector3.one * .5f, Vector3.one * 1.8f, Lamp, .4f, .4f, Fx));
            BossArt.Burst(Root, c, Lamp, Glint, Count(10), 1f, 2.4f, .04f, .09f, .5f, radius: .25f, order: Fx);
        }

        // ---------------------------------------------------------------- 4 · Brood Weaver
        // Venom beads at the fangs before a spit; web strands draw taut before a
        // leap, a green trail follows the jump and dust and venom mark the landing.

        Vector2 Fangs => spider && spider.shootPoint ? (Vector2)spider.shootPoint.position : Center;

        void SpiderSpit()
        {
            Fade(BossArt.Ring, Fangs, Vector3.one * .9f, Vector3.one * .2f, theme, .5f, .3f, Fx);
            After(.12f, () => Diamond(Fangs, .14f, Glint, .2f));
            After(.3f, () =>
            {
                Vector2 at = Fangs;
                BossArt.Burst(Root, at, theme, Color.Lerp(theme, Paper, .3f), Count(spider && spider.phaseTwo ? 12 : 7),
                    1.4f, 3f, .05f, .1f, .35f, gravity: .6f, radius: .1f, order: Fx);
            });
        }

        void SpiderCrouch()
        {
            var bounds=BodyBounds();
            Vector2 c=bounds.center;
            float reach=Mathf.Clamp(Mathf.Max(bounds.extents.x,bounds.extents.y)+.8f,2.25f,3.7f);
            for(int i=0;i<6;i++)
            {
                float a=i*60+30;
                Vector2 ray=new Vector2(Mathf.Cos(a*Mathf.Deg2Rad),Mathf.Sin(a*Mathf.Deg2Rad));
                Stroke(c+ray*.5f,a,reach-.5f,.067f,.28f,Paper,.66f,.4f,Fx);
                Diamond(c+ray*reach,.21f,Paper,.28f);
            }
            Fade(BossArt.Ellipse, Feet, new Vector3(1.8f, .6f, 1), new Vector3(1.1f, .4f, 1), Ink, .3f, .4f, Ground);
            After(.4f, () =>
            {
                BossArt.Burst(Root, Feet, Paper, theme, Count(10), .8f, 2f, .06f, .12f, .4f, gravity: .4f, radius: .5f,
                    order: Fx);
                trailUntil = Time.time + .5f;
                nextTrail = Time.time;
                InlandCombat.Play("whoosh", .25f, 1.1f);
            });
        }

        void SpiderLand()
        {
            trailUntil = 0;
            Vector2 feet = Feet;
            Fade(BossArt.Ellipse, feet, new Vector3(1f, .4f, 1), new Vector3(3.4f, 1.2f, 1), Paper, .3f, .45f, Ground);
            BossArt.Burst(Root, feet, Paper, Color.Lerp(theme, Ink, .4f), Count(14), 1.2f, 2.8f, .06f, .12f, .45f,
                gravity: .8f, radius: .6f, order: Fx);
            for (int i = 0; i < 3; i++)
            {
                Vector2 o = UnityEngine.Random.insideUnitCircle * .9f;
                o.y *= .5f;
                Fade(BossArt.Ellipse, feet + o, new Vector3(.3f, .14f, 1), new Vector3(.55f, .24f, 1), theme, .45f, 1f, Ground);
            }
        }

        void SpiderVenom(Vector2 at)
        {
            BossArt.Burst(Root, at, theme, Color.Lerp(theme, Paper, .3f), Count(14), 1.4f, 3.2f, .06f, .12f, .5f,
                gravity: .9f, radius: .5f, order: Fx);
            Fade(BossArt.Ellipse, at, new Vector3(1.2f, .6f, 1), new Vector3(3.2f, 1.6f, 1), theme, .32f, .5f, Ground);
        }
    }
}
