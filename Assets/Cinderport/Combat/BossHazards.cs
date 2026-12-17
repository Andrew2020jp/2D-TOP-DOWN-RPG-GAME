using System;
using UnityEngine;

namespace Cinderport
{
    // Every danger a Harbor boss creates lives under the boss's hazard root, so the boss can
    // wipe all of them at once (phase change, player death, boss death or destruction).
    internal abstract class BossHazard : MonoBehaviour
    {
        public const float PlayerRadius = 0.28f;
        protected HarborBoss owner;
        protected HarborParty.Strike partyHit;

        protected static T Spawn<T>(HarborBoss owner, string name, Vector2 position) where T : BossHazard
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(owner.HazardRoot, false);
            go.transform.position = position;
            go.layer = owner.gameObject.layer;
            T h = go.AddComponent<T>();
            h.owner = owner;
            return h;
        }

        protected bool OwnerGone => owner == null || owner.IsDefeated;

        protected static bool PlayerPoint(out Vector2 p) => HarborBoss.TryGetPlayerPoint(out p);

        protected void Hurt(int damage, Vector2 from)
        {
            if (owner != null) { owner.HurtPlayer(damage, from); }
        }

        protected static Color A(Color c, float a) { c.a = a; return c; }
    }

    // A ground marking that fills up during the warning and then strikes once.
    internal sealed class TelegraphStrike : BossHazard, ICompanionWarning
    {
        private enum Shape { Circle, Line }

        private Shape shape;
        private float radius, length, width, angle;
        private float warn, active, linger = 0.35f;
        private int damage;
        private Color color;
        private float t;
        private bool struck, hit, hold;
        private Action<Vector2> onStrike;
        private bool dropFx;
        private SpriteRenderer baseSr, edgeA, edgeB, fill, flash, dropper, dropGlow;

        public Vector2 Origin => transform.position;
        public float Angle => angle;

        void OnEnable() => HarborParty.Warnings.Add(this);
        void OnDisable() => HarborParty.Warnings.Remove(this);
        bool ICompanionWarning.Threatens(Vector2 point)
        {
            if (OwnerGone) return false;
            // Furnace Rush locks its heading for the final .48 seconds.
            // The charging body does the damage, not the painted lane.
            if (hold) return warn - t <= .45f && Contains(point);
            return damage > 0 && (struck ? t <= active : t >= .1f && warn - t <= .72f) && Contains(point);
        }

        public static TelegraphStrike Circle(HarborBoss owner, Vector2 center, float radius, float warn, float active,
                                             int damage, Color color, Action<Vector2> onStrike = null, bool falling = false)
        {
            TelegraphStrike s = Spawn<TelegraphStrike>(owner, "Boss Telegraph Circle", center);
            s.shape = Shape.Circle;
            s.radius = radius;
            s.Setup(warn, active, damage, color, onStrike);
            s.baseSr = BossArt.NewSprite(s.transform, "Base", BossArt.Disc, A(color, 0.12f), BossArt.GroundOrder);
            s.fill = BossArt.NewSprite(s.transform, "Fill", BossArt.Disc, A(color, 0.3f), BossArt.GroundOrder + 1);
            s.edgeA = BossArt.NewSprite(s.transform, "Edge", BossArt.Ring, A(color, 0.7f), BossArt.GroundOrder + 2);
            s.flash = BossArt.NewSprite(s.transform, "Flash", BossArt.Disc, A(Color.white, 0f), BossArt.GroundOrder + 3);
            float d = radius * 2f;
            s.baseSr.transform.localScale = s.edgeA.transform.localScale = s.flash.transform.localScale = new Vector3(d, d, 1f);
            s.fill.transform.localScale = Vector3.zero;
            if (falling)
            {
                s.dropFx = true;
                s.dropGlow = BossArt.NewSprite(s.transform, "Drop Glow", BossArt.SoftDisc, A(color, 0f), BossArt.FxOrder);
                s.dropper = BossArt.NewSprite(s.transform, "Drop", BossArt.Disc, A(Color.Lerp(color, Color.white, 0.5f), 0f), BossArt.FxOrder + 1);
                s.dropper.transform.localScale = Vector3.one * 0.45f;
                s.dropGlow.transform.localScale = Vector3.one * 1.3f;
            }
            return s;
        }

        // origin = start of the line, angle in degrees, the line extends `length` along angle.
        public static TelegraphStrike Line(HarborBoss owner, Vector2 origin, float angleDeg, float length, float width,
                                           float warn, float active, int damage, Color color, Action<Vector2> onStrike = null)
        {
            TelegraphStrike s = Spawn<TelegraphStrike>(owner, "Boss Telegraph Line", origin);
            s.shape = Shape.Line;
            s.width = width;
            s.Setup(warn, active, damage, color, onStrike);
            s.baseSr = BossArt.NewSprite(s.transform, "Base", BossArt.Square, A(color, 0.12f), BossArt.GroundOrder);
            s.fill = BossArt.NewSprite(s.transform, "Fill", BossArt.Square, A(color, 0.3f), BossArt.GroundOrder + 1);
            s.edgeA = BossArt.NewSprite(s.transform, "EdgeA", BossArt.Square, A(color, 0.75f), BossArt.GroundOrder + 2);
            s.edgeB = BossArt.NewSprite(s.transform, "EdgeB", BossArt.Square, A(color, 0.75f), BossArt.GroundOrder + 2);
            s.flash = BossArt.NewSprite(s.transform, "Flash", BossArt.Square, A(Color.white, 0f), BossArt.GroundOrder + 3);
            s.SetLine(origin, angleDeg, length);
            return s;
        }

        private void Setup(float warn, float active, int damage, Color color, Action<Vector2> onStrike)
        {
            this.warn = Mathf.Max(0.05f, warn);
            this.active = Mathf.Max(0f, active);
            this.damage = damage;
            this.color = color;
            this.onStrike = onStrike;
        }

        // Visual-only lane that stays fully charged until Release() (used for the charge preview).
        public TelegraphStrike Hold() { hold = true; damage = 0; return this; }

        public void Release()
        {
            hold = false;
            t = Mathf.Max(t, warn);
        }

        public void SetLine(Vector2 origin, float angleDeg, float len)
        {
            transform.position = origin;
            angle = angleDeg;
            length = Mathf.Max(0.1f, len);
            transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
            Vector3 mid = new Vector3(length * 0.5f, 0f, 0f);
            baseSr.transform.localPosition = flash.transform.localPosition = mid;
            baseSr.transform.localScale = flash.transform.localScale = new Vector3(length, width, 1f);
            edgeA.transform.localPosition = new Vector3(length * 0.5f, width * 0.5f, 0f);
            edgeB.transform.localPosition = new Vector3(length * 0.5f, -width * 0.5f, 0f);
            edgeA.transform.localScale = edgeB.transform.localScale = new Vector3(length, 0.07f, 1f);
        }

        public void Recolor(Color c)
        {
            color = c;
        }

        private bool Contains(Vector2 p)
        {
            if (shape == Shape.Circle)
            {
                return Vector2.Distance(p, transform.position) <= radius + PlayerRadius;
            }
            Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            Vector2 d = p - (Vector2)transform.position;
            float along = Vector2.Dot(d, dir);
            float perp = Mathf.Abs(d.x * -dir.y + d.y * dir.x);
            return along >= -PlayerRadius && along <= length + PlayerRadius && perp <= width * 0.5f + PlayerRadius;
        }

        private Vector2 NearestCenterPoint(Vector2 p)
        {
            if (shape == Shape.Circle) { return transform.position; }
            Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            float along = Mathf.Clamp(Vector2.Dot(p - (Vector2)transform.position, dir), 0f, length);
            return (Vector2)transform.position + dir * along;
        }

        private void Update()
        {
            if (OwnerGone) { Destroy(gameObject); return; }
            t += Time.deltaTime;

            if (!struck)
            {
                if (hold && t > warn) { t = warn; }
                float k = Mathf.Clamp01(t / warn);
                float pulse = BossAccent.WarningOpacity(k);
                if (shape == Shape.Circle)
                {
                    float d = radius * 2f * k;
                    fill.transform.localScale = new Vector3(d, d, 1f);
                }
                else
                {
                    fill.transform.localPosition = new Vector3(length * k * 0.5f, 0f, 0f);
                    fill.transform.localScale = new Vector3(length * k, width, 1f);
                }
                baseSr.color = A(color, 0.1f + 0.08f * k);
                fill.color = A(color, 0.22f + 0.18f * k);
                edgeA.color = A(Color.Lerp(color, Color.white, k * k * .8f), pulse);
                if (edgeB != null) { edgeB.color = edgeA.color; }

                if (dropFx)
                {
                    float dropTime = Mathf.Min(0.45f, warn * 0.6f);
                    float dk = Mathf.Clamp01((t - (warn - dropTime)) / dropTime);
                    dropper.color = A(dropper.color, dk > 0f ? 1f : 0f);
                    dropGlow.color = A(color, dk > 0f ? 0.6f : 0f);
                    float height = Mathf.Lerp(6f, 0f, dk * dk);
                    dropper.transform.localPosition = dropGlow.transform.localPosition = new Vector3(0f, height, 0f);
                }

                if (t >= warn && !hold)
                {
                    struck = true;
                    t = 0f;
                    if (dropFx) { dropper.enabled = false; dropGlow.enabled = false; }
                    onStrike?.Invoke(transform.position);
                }
                return;
            }

            // strike / linger
            float life = active + linger;
            float fk = Mathf.Clamp01(t / life);
            flash.color = A(Color.Lerp(Color.white, color, fk), (1f - fk) * 0.9f);
            fill.color = A(color, (1f - fk) * 0.5f);
            baseSr.color = A(color, (1f - fk) * 0.15f);
            edgeA.color = A(color, 1f - fk);
            if (edgeB != null) { edgeB.color = edgeA.color; }

            if (damage > 0 && t <= active) partyHit.Test(damage, Contains);
            if (!hit && damage > 0 && t <= active && PlayerPoint(out Vector2 p) && Contains(p))
            {
                hit = true;
                Hurt(damage, NearestCenterPoint(p));
            }
            if (t >= life) { Destroy(gameObject); }
        }
    }

    internal sealed class BossProjectile : BossHazard, ICompanionShot
    {
        void OnEnable() => HarborParty.Shots.Add(this);
        void OnDisable() => HarborParty.Shots.Remove(this);
        bool ICompanionShot.Incoming(Vector2 center, out Vector2 motion)
        {
            motion = velocity;
            return damage > 0 && !OwnerGone && age >= CompanionTactics.ShotDelay &&
                HarborParty.InPath(center - (Vector2)transform.position, velocity, radius + PlayerRadius, life - age) &&
                InlandCombat.LineOfSight(transform.position, center, owner.transform);
        }

        private Vector2 velocity;
        private float radius, life, turnRate, accel, maxSpeed, age;
        private int damage;
        private Color color;
        private Rect bounds;
        private SpriteRenderer core, glow;

        public static BossProjectile Fire(HarborBoss owner, Vector2 position, Vector2 velocity, float radius, int damage,
                                          Color color, float life = 6f, float turnRate = 0f, float accel = 0f, float maxSpeed = 8f)
        {
            BossProjectile p = Spawn<BossProjectile>(owner, "Boss Projectile", position);
            p.velocity = velocity;
            p.radius = radius;
            p.damage = damage;
            p.color = color;
            p.life = life;
            p.turnRate = turnRate;
            p.accel = accel;
            p.maxSpeed = maxSpeed;
            p.bounds = owner.Arena;
            p.glow = BossArt.NewSprite(p.transform, "Glow", BossArt.SoftDisc, A(color, 0.45f), BossArt.FxOrder);
            p.glow.transform.localScale = Vector3.one * radius * 5f;
            p.core = BossArt.NewSprite(p.transform, "Core", BossArt.Disc, Color.Lerp(color, Color.white, 0.55f), BossArt.FxOrder + 1);
            p.core.transform.localScale = Vector3.one * radius * 2.1f;

            TrailRenderer trail = p.gameObject.AddComponent<TrailRenderer>();
            BossArt.Apply(trail);
            trail.time = 0.22f;
            trail.startWidth = radius * 1.7f;
            trail.endWidth = 0f;
            trail.minVertexDistance = 0.05f;
            trail.startColor = A(color, 0.6f);
            trail.endColor = A(color, 0f);
            trail.sortingLayerName = "Default";
            trail.sortingOrder = BossArt.FxOrder - 1;
            return p;
        }

        private void Update()
        {
            if (OwnerGone) { Destroy(gameObject); return; }
            float dt = Time.deltaTime;
            age += dt;

            if (turnRate > 0f && PlayerPoint(out Vector2 target))
            {
                Vector2 want = (target - (Vector2)transform.position).normalized;
                float current = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
                float desired = Mathf.Atan2(want.y, want.x) * Mathf.Rad2Deg;
                float next = Mathf.MoveTowardsAngle(current, desired, turnRate * dt);
                float speed = velocity.magnitude;
                velocity = new Vector2(Mathf.Cos(next * Mathf.Deg2Rad), Mathf.Sin(next * Mathf.Deg2Rad)) * speed;
            }
            if (accel != 0f)
            {
                float speed = Mathf.Clamp(velocity.magnitude + accel * dt, 0.5f, maxSpeed);
                velocity = velocity.normalized * speed;
            }
            transform.position += (Vector3)(velocity * dt);

            float pulse = 1f + 0.15f * Mathf.Sin(age * 18f);
            core.transform.localScale = Vector3.one * radius * 2.1f * pulse;
            float fadeIn = Mathf.Clamp01(age / 0.12f);
            glow.color = A(color, 0.45f * fadeIn);

            if (age > .08f) partyHit.Disc(transform.position, radius + PlayerRadius, damage);
            if (age > 0.08f && PlayerPoint(out Vector2 p) && Vector2.Distance(p, transform.position) <= radius + PlayerRadius)
            {
                Hurt(damage, transform.position);
                Pop();
                return;
            }

            Vector2 pos = transform.position;
            bool outside = pos.x < bounds.xMin - 1.5f || pos.x > bounds.xMax + 1.5f || pos.y < bounds.yMin - 1.5f || pos.y > bounds.yMax + 1.5f;
            if (outside) { Destroy(gameObject); return; }
            if (age >= life) { Pop(); }
        }

        private void Pop()
        {
            if (owner != null)
            {
                BossArt.Burst(owner.HazardRoot, transform.position, color, Color.white, 8, 0.6f, 2f, 0.06f, 0.14f, 0.35f);
            }
            Destroy(gameObject);
        }
    }

    // Expanding shockwave ring with one gap the player can walk through.
    internal sealed class RingWave : BossHazard
    {
        private const int Points = 72;
        private float r, speed, maxR, band, gapCenter, gapHalf, preview, age;
        private int damage;
        private bool hit;
        private Color color;
        private LineRenderer line;
        private SpriteRenderer gapMarker;

        public static RingWave Emit(HarborBoss owner, Vector2 center, float speed, float band, float gapCenterDeg,
                                    float gapWidthDeg, int damage, Color color, float preview = 0.45f)
        {
            RingWave w = Spawn<RingWave>(owner, "Boss Ring Wave", center);
            w.speed = speed;
            w.band = band;
            w.gapCenter = gapCenterDeg;
            w.gapHalf = gapWidthDeg * 0.5f;
            w.damage = damage;
            w.color = color;
            w.preview = preview;
            w.r = 0.6f;
            Rect a = owner.Arena;
            w.maxR = Mathf.Sqrt(a.width * a.width + a.height * a.height) + 1f;
            w.line = w.gameObject.AddComponent<LineRenderer>();
            BossArt.Apply(w.line);
            w.line.useWorldSpace = false;
            w.line.positionCount = Points;
            w.line.widthMultiplier = band;
            w.line.numCapVertices = 2;
            w.line.sortingLayerName = "Default";
            w.line.sortingOrder = BossArt.GroundOrder + 4;
            w.gapMarker = BossArt.NewSprite(w.transform, "Gap", BossArt.SoftDisc, A(Color.white, 0f), BossArt.GroundOrder + 5);
            w.gapMarker.transform.localScale = Vector3.one * 1.4f;
            w.Draw();
            return w;
        }

        private void Draw()
        {
            float start = gapCenter + gapHalf;
            float span = 360f - gapHalf * 2f;
            for (int i = 0; i < Points; i++)
            {
                float a = (start + span * i / (Points - 1)) * Mathf.Deg2Rad;
                line.SetPosition(i, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f));
            }
            float g = gapCenter * Mathf.Deg2Rad;
            gapMarker.transform.localPosition = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f) * (r + 0.4f);
        }

        bool InWave(Vector2 point)
        {
            Vector2 d = point - (Vector2)transform.position;
            return Mathf.Abs(d.magnitude - r) <= band * .5f + PlayerRadius &&
                Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, gapCenter)) > gapHalf - 4f;
        }

        private void Update()
        {
            if (OwnerGone) { Destroy(gameObject); return; }
            age += Time.deltaTime;
            bool live = age >= preview;
            if (live) { r += speed * Time.deltaTime; }
            Draw();

            float fade = 1f - Mathf.Clamp01((r - maxR * 0.6f) / (maxR * 0.4f));
            float flicker = live ? 1f : 0.45f + 0.35f * Mathf.Sin(age * 30f);
            Color c = A(Color.Lerp(Color.white, color, live ? 0.6f : 0.2f), fade * flicker);
            line.startColor = line.endColor = c;
            gapMarker.color = A(Color.white, (live ? 0.35f : 0.8f) * fade);

            if (live) partyHit.Test(damage, InWave);
            if (live && !hit && PlayerPoint(out Vector2 p) && InWave(p))
            {
                hit = true;
                Hurt(damage, transform.position);
            }
            if (r >= maxR) { Destroy(gameObject); }
        }
    }

    // A wall of water that sweeps across the whole arena, leaving one bright safe lane.
    internal sealed class SweepWave : BossHazard
    {
        private bool alongX;     // the wall moves along X (wall is vertical) or along Y
        private float dirSign, gapCenter, gapSize, thickness, speed, warn, pos, start, end, age;
        private int damage;
        private bool hit, moving;
        private Color color;
        private Rect arena;
        private SpriteRenderer wallA, wallB, crestA, crestB, laneFill, laneEdgeA, laneEdgeB, startStrip;
        private ParticleSystem sprayA, sprayB;

        public bool Finished { get; private set; }

        public static SweepWave Launch(HarborBoss owner, bool alongX, bool positive, float gapCenter, float gapSize,
                                       float thickness, float speed, float warn, int damage, Color color)
        {
            Rect a = owner.Arena;
            SweepWave w = Spawn<SweepWave>(owner, "Boss Tidal Wave", a.center);
            w.alongX = alongX;
            w.dirSign = positive ? 1f : -1f;
            w.arena = a;
            float lo = alongX ? a.yMin : a.xMin, hi = alongX ? a.yMax : a.xMax;
            w.gapSize = Mathf.Min(gapSize, hi - lo - 0.5f);
            w.gapCenter = Mathf.Clamp(gapCenter, lo + w.gapSize * 0.5f, hi - w.gapSize * 0.5f);
            w.thickness = thickness;
            w.speed = speed;
            w.warn = warn;
            w.damage = damage;
            w.color = color;
            float min = alongX ? a.xMin : a.yMin, max = alongX ? a.xMax : a.yMax;
            w.start = positive ? min - thickness * 0.5f : max + thickness * 0.5f;
            w.end = positive ? max + thickness : min - thickness;
            w.pos = w.start;

            Color deep = A(color, 0.85f);
            w.wallA = BossArt.NewSprite(w.transform, "Wall A", BossArt.Square, deep, BossArt.FxOrder - 2);
            w.wallB = BossArt.NewSprite(w.transform, "Wall B", BossArt.Square, deep, BossArt.FxOrder - 2);
            Color foam = new Color(0.9f, 1f, 1f, 0.95f);
            w.crestA = BossArt.NewSprite(w.transform, "Crest A", BossArt.Square, foam, BossArt.FxOrder - 1);
            w.crestB = BossArt.NewSprite(w.transform, "Crest B", BossArt.Square, foam, BossArt.FxOrder - 1);
            w.laneFill = BossArt.NewSprite(w.transform, "Safe Lane", BossArt.Square, A(Color.white, 0.12f), BossArt.GroundOrder);
            w.laneEdgeA = BossArt.NewSprite(w.transform, "Lane Edge A", BossArt.Square, A(Color.white, 0.8f), BossArt.GroundOrder + 1);
            w.laneEdgeB = BossArt.NewSprite(w.transform, "Lane Edge B", BossArt.Square, A(Color.white, 0.8f), BossArt.GroundOrder + 1);
            w.startStrip = BossArt.NewSprite(w.transform, "Start Strip", BossArt.Square, A(color, 0.5f), BossArt.GroundOrder + 2);

            float span = alongX ? a.width : a.height;
            Vector2 laneCenter = alongX ? new Vector2(a.center.x, w.gapCenter) : new Vector2(w.gapCenter, a.center.y);
            Place(w.laneFill, laneCenter, alongX ? new Vector2(span, w.gapSize) : new Vector2(w.gapSize, span));
            Vector2 offA = alongX ? new Vector2(0f, w.gapSize * 0.5f) : new Vector2(w.gapSize * 0.5f, 0f);
            Vector2 edgeSize = alongX ? new Vector2(span, 0.06f) : new Vector2(0.06f, span);
            Place(w.laneEdgeA, laneCenter + offA, edgeSize);
            Place(w.laneEdgeB, laneCenter - offA, edgeSize);
            float stripPos = positive ? min + 0.2f : max - 0.2f;
            Place(w.startStrip, alongX ? new Vector2(stripPos, a.center.y) : new Vector2(a.center.x, stripPos),
                  alongX ? new Vector2(0.4f, a.height) : new Vector2(a.width, 0.4f));

            w.wallA.enabled = w.wallB.enabled = w.crestA.enabled = w.crestB.enabled = false;
            return w;
        }

        private static void Place(SpriteRenderer sr, Vector2 center, Vector2 size)
        {
            sr.transform.position = center;
            sr.transform.localScale = new Vector3(Mathf.Max(0f, size.x), Mathf.Max(0f, size.y), 1f);
        }

        // world point from (along, across) coordinates
        private Vector2 P(float along, float across) => alongX ? new Vector2(along, across) : new Vector2(across, along);

        private void LayoutWall()
        {
            float lo = alongX ? arena.yMin : arena.xMin, hi = alongX ? arena.yMax : arena.xMax;
            float gLo = gapCenter - gapSize * 0.5f, gHi = gapCenter + gapSize * 0.5f;
            float lenA = Mathf.Max(0f, gLo - lo), lenB = Mathf.Max(0f, hi - gHi);
            Vector2 sizeA = alongX ? new Vector2(thickness, lenA) : new Vector2(lenA, thickness);
            Vector2 sizeB = alongX ? new Vector2(thickness, lenB) : new Vector2(lenB, thickness);
            Place(wallA, P(pos, lo + lenA * 0.5f), sizeA);
            Place(wallB, P(pos, gHi + lenB * 0.5f), sizeB);
            float crestPos = pos + dirSign * thickness * 0.45f;
            Vector2 crestSizeA = alongX ? new Vector2(0.18f, lenA) : new Vector2(lenA, 0.18f);
            Vector2 crestSizeB = alongX ? new Vector2(0.18f, lenB) : new Vector2(lenB, 0.18f);
            Place(this.crestA, P(crestPos, lo + lenA * 0.5f), crestSizeA);
            Place(this.crestB, P(crestPos, gHi + lenB * 0.5f), crestSizeB);
            if (sprayA != null)
            {
                sprayA.transform.position = P(crestPos, lo + lenA * 0.5f);
                sprayB.transform.position = P(crestPos, gHi + lenB * 0.5f);
            }
        }

        bool InWall(Vector2 point)
        {
            float along = alongX ? point.x : point.y;
            float across = alongX ? point.y : point.x;
            return Mathf.Abs(along - pos) <= thickness * .5f + PlayerRadius &&
                Mathf.Abs(across - gapCenter) > gapSize * .5f - .05f;
        }

        private void Update()
        {
            if (OwnerGone) { Destroy(gameObject); return; }
            age += Time.deltaTime;

            if (!moving)
            {
                float k = Mathf.Clamp01(age / warn);
                float pulse = 0.5f + 0.45f * Mathf.Sin(age * Mathf.Lerp(8f, 26f, k));
                startStrip.color = A(color, 0.25f + 0.5f * pulse);
                laneEdgeA.color = laneEdgeB.color = A(Color.white, 0.4f + 0.5f * pulse);
                laneFill.color = A(Color.white, 0.08f + 0.12f * k);
                if (age >= warn)
                {
                    moving = true;
                    startStrip.enabled = false;
                    wallA.enabled = wallB.enabled = crestA.enabled = crestB.enabled = true;
                    float lo = alongX ? arena.yMin : arena.xMin, hi = alongX ? arena.yMax : arena.xMax;
                    float gLo = gapCenter - gapSize * 0.5f, gHi = gapCenter + gapSize * 0.5f;
                    Color foam = new Color(0.85f, 1f, 1f, 0.9f);
                    sprayA = BossArt.Loop(transform, transform.position, foam, color, 40f, 1.4f, 0.05f, 0.13f, 0.5f, -0.1f,
                                          alongX ? new Vector2(0.2f, gLo - lo) : new Vector2(gLo - lo, 0.2f));
                    sprayB = BossArt.Loop(transform, transform.position, foam, color, 40f, 1.4f, 0.05f, 0.13f, 0.5f, -0.1f,
                                          alongX ? new Vector2(0.2f, hi - gHi) : new Vector2(hi - gHi, 0.2f));
                    owner.PlaySfx(BossArt.Synth("splash"), 0.8f);
                }
                return;
            }

            pos += dirSign * speed * Time.deltaTime;
            LayoutWall();
            laneEdgeA.color = laneEdgeB.color = A(Color.white, 0.45f);

            partyHit.Test(damage, InWall);
            if (!hit && PlayerPoint(out Vector2 p) && InWall(p))
            {
                hit = true;
                Hurt(damage, P(pos - dirSign * .5f, alongX ? p.y : p.x));
            }

            bool done = dirSign > 0f ? pos >= end : pos <= end;
            if (done)
            {
                Finished = true;
                Destroy(gameObject);
            }
        }
    }

    // Burning / boiling ground that hurts while standing in it (player i-frames limit the rate).
    internal sealed class LingeringPatch : BossHazard, ICompanionWarning
    {
        void OnEnable() => HarborParty.Warnings.Add(this);
        void OnDisable() => HarborParty.Warnings.Remove(this);
        bool ICompanionWarning.Threatens(Vector2 point)
        {
            float margin = radius + PlayerRadius * .5f + .1f;
            return damage > 0 && !OwnerGone && age < duration - .3f &&
                (point - (Vector2)transform.position).sqrMagnitude <= margin * margin;
        }

        private float radius, arm, duration, age;
        private int damage;
        private Color color;
        private SpriteRenderer disc, glow;
        private ParticleSystem flames;

        public static LingeringPatch Create(HarborBoss owner, Vector2 center, float radius, float duration, int damage, Color color)
        {
            LingeringPatch l = Spawn<LingeringPatch>(owner, "Boss Patch", center);
            l.radius = radius;
            l.arm = 0.4f;
            l.duration = duration;
            l.damage = damage;
            l.color = color;
            l.glow = BossArt.NewSprite(l.transform, "Glow", BossArt.SoftDisc, A(color, 0f), BossArt.GroundOrder + 6);
            l.glow.transform.localScale = Vector3.one * radius * 3f;
            l.disc = BossArt.NewSprite(l.transform, "Disc", BossArt.Disc, A(color, 0f), BossArt.GroundOrder + 7);
            l.disc.transform.localScale = Vector3.one * radius * 2f;
            l.flames = BossArt.Loop(l.transform, center, Color.Lerp(color, Color.white, 0.4f), color, 14f, 0.6f, 0.06f, 0.14f, 0.6f, -0.25f,
                                    new Vector2(radius * 1.4f, radius * 0.8f));
            return l;
        }

        private void Update()
        {
            if (OwnerGone) { Destroy(gameObject); return; }
            age += Time.deltaTime;
            float fadeIn = Mathf.Clamp01(age / arm);
            float fadeOut = Mathf.Clamp01((duration - age) / 0.4f);
            float a = Mathf.Min(fadeIn, fadeOut);
            float flicker = 0.85f + 0.15f * Mathf.Sin(age * 23f + transform.position.x);
            disc.color = A(color, 0.45f * a * flicker);
            glow.color = A(color, 0.35f * a);
            if (age >= duration - 0.4f && flames != null)
            {
                ParticleSystem.EmissionModule em = flames.emission;
                em.enabled = false;
            }
            if (age >= arm && age < duration - .3f)
                new HarborParty.Strike().Disc(transform.position, radius + PlayerRadius * .5f, damage);
            if (age >= arm && age < duration - 0.3f && PlayerPoint(out Vector2 p) &&
                Vector2.Distance(p, transform.position) <= radius + PlayerRadius * 0.5f)
            {
                // A hot floor has no incoming blow to turn into a counter.
                // Rolls still avoid it and a held guard still costs stamina.
                owner.HurtPlayer(damage, transform.position, false);
            }
            if (age >= duration) { Destroy(gameObject); }
        }
    }

    // Fading copy of the boss sprite used for dashes and teleports. Harmless.
    internal sealed class Afterimage : MonoBehaviour
    {
        private SpriteRenderer sr;
        private float life, age;
        private Color color;

        public static void Create(Transform root, SpriteRenderer source, Color tint, float life)
        {
            if (root == null || source == null || source.sprite == null) { return; }
            GameObject go = new GameObject("Boss Afterimage");
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
            go.transform.localScale = source.transform.lossyScale;
            Afterimage a = go.AddComponent<Afterimage>();
            a.sr = go.AddComponent<SpriteRenderer>();
            a.sr.sprite = source.sprite;
            a.sr.flipX = source.flipX;
            a.sr.sortingLayerName = "Default";
            a.sr.sortingOrder = source.sortingOrder - 1;
            BossArt.Apply(a.sr);
            a.color = tint;
            a.sr.color = tint;
            a.life = life;
        }

        private void Update()
        {
            age += Time.deltaTime;
            float k = Mathf.Clamp01(age / life);
            Color c = color;
            c.a = color.a * (1f - k);
            sr.color = c;
            if (k >= 1f) { Destroy(gameObject); }
        }
    }
}
