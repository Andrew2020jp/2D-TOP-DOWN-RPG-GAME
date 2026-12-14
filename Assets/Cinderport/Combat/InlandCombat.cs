using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Cinderport
{
    // Upgrades every original (inland) scene when it becomes ready: legacy field enemies get
    // InlandEnemy, and the five legacy bosses become three-phase InlandBoss encounters that
    // use the same telegraphs, sounds and roll / guard / perfect-parry rules as the Harbor bosses.
    internal static class InlandCombat
    {
        static GameObject sceneRoot;
        static Transform fallbackKnock;
        static AudioSource sceneVoice;
        static readonly RaycastHit2D[] castHits = new RaycastHit2D[24];
        static readonly Collider2D[] overlapHits = new Collider2D[24];
        internal static readonly Vector2 PlayerCenterOffset = new Vector2(0f, -0.11f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            // Removing first keeps the hook single even when domain reload is disabled.
            HarborGame.OnSceneReady -= UpgradeScene;
            HarborGame.OnSceneReady += UpgradeScene;
        }

        // A scene-level holder for bursts and per-enemy decorations. It unloads with the scene.
        internal static Transform FxRoot
        {
            get
            {
                if (sceneRoot == null)
                {
                    sceneRoot = new GameObject("Inland Combat");
                    sceneRoot.AddComponent<InlandWatcher>();
                }
                return sceneRoot.transform;
            }
        }

        // =====================================================================
        // scene upgrade
        // =====================================================================

        internal static void UpgradeScene(string sceneName, int zone)
        {
            if (zone >= 0) return;
            try
            {
                Transform root = FxRoot;
                if (root.TryGetComponent(out InlandWatcher watcher)) watcher.scene = sceneName;
                UpgradeBoss(sceneName);
                UpgradeField(sceneName);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        static void UpgradeBoss(string sceneName)
        {
            int id = HarborMarket.InlandIdForScene(sceneName);
            if (id < 0) return;
            GameObject found = FindBoss(id);
            if (found == null || found.GetComponent<InlandBoss>() != null) return;

            PrepareBossBody(found);
            InlandBoss boss = found.AddComponent<InlandBoss>();
            boss.Begin(id, sceneName);
            if (HarborGame.Instance) HarborGame.Instance.ActiveInlandBoss = boss;
        }

        static GameObject FindBoss(int id)
        {
            switch (id)
            {
                case 0: return First<SlimeKingAI>();
                case 1:
                {
                    GameObject g = First<BigGhostAi>();
                    if (g != null) return g;
                    foreach (EnemyHealth e in UnityEngine.Object.FindObjectsOfType<EnemyHealth>())
                        if (e && e.name.Contains("Big Ghost")) return e.gameObject;
                    return null;
                }
                case 2: return First<CrystalKnightAI>();
                case 3:
                {
                    GameObject g = First<GrapeBossAI>();
                    return g != null ? g : First<BossShrink>();
                }
                case 4: return First<SpiderBossAI>();
            }
            return null;
        }

        static GameObject First<T>() where T : Component
        {
            foreach (T c in UnityEngine.Object.FindObjectsOfType<T>())
            {
                if (c == null || !c.gameObject.activeInHierarchy) continue;
                if (c.TryGetComponent(out EnemyHealth h) && h.Defeated) continue;
                return c.gameObject;
            }
            return null;
        }

        static void PrepareBossBody(GameObject go)
        {
            // Retire the legacy brains and attack scripts; the body, health, rewards and flags stay.
            Vector3? shrinkScale = null;
            if (go.TryGetComponent(out BossShrink shrink))
            {
                FieldInfo f = typeof(BossShrink).GetField("initialScale", BindingFlags.Instance | BindingFlags.NonPublic);
                if (f != null && f.GetValue(shrink) is Vector3 s && s.sqrMagnitude > 0.0001f) shrinkScale = s;
            }
            Retire<CrystalKnightAI>(go);
            Retire<GrapeBossAI>(go);
            Retire<BossShrink>(go);
            Retire<SlimeKingAI>(go);
            Retire<BigGhostAi>(go);
            Retire<SpiderBossAI>(go);
            Retire<EnemyAI>(go);
            Retire<EnemyPathfinding>(go);
            Retire<Shooter>(go);
            foreach (MonoBehaviour mb in go.GetComponents<MonoBehaviour>())
                if (mb is IEnemy && mb.enabled) { mb.StopAllCoroutines(); mb.enabled = false; }
            if (shrinkScale.HasValue) go.transform.localScale = shrinkScale.Value;

            Transform player = PlayerController.Instance ? PlayerController.Instance.transform : null;
            if (go.TryGetComponent(out SlimeKingAI king) && king.player == null) king.player = player;
            if (go.TryGetComponent(out SpiderBossAI spider) && spider.player == null) spider.player = player;

            if (!go.TryGetComponent(out EnemyHealth _)) go.AddComponent<EnemyHealth>();

            if (!go.TryGetComponent(out Rigidbody2D rb)) rb = go.AddComponent<Rigidbody2D>();
            rb.velocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.None;
            rb.simulated = true;

            if (go.GetComponent<Collider2D>() == null)
            {
                CircleCollider2D c = go.AddComponent<CircleCollider2D>();
                SpriteRenderer sr = go.GetComponentInChildren<SpriteRenderer>();
                float r = 0.6f;
                if (sr != null && sr.sprite != null)
                {
                    Vector3 lossy = go.transform.lossyScale;
                    float sx = Mathf.Max(0.01f, Mathf.Abs(lossy.x));
                    r = Mathf.Clamp(Mathf.Min(sr.bounds.extents.x, sr.bounds.extents.y) * 0.8f / sx, 0.2f, 3f);
                }
                c.radius = r;
            }
        }

        static void Retire<T>(GameObject go) where T : MonoBehaviour
        {
            foreach (T mb in go.GetComponents<T>())
            {
                if (mb == null) continue;
                mb.StopAllCoroutines();
                mb.enabled = false;
            }
        }

        internal static void UpgradeField(string sceneName)
        {
            foreach (EnemyHealth e in UnityEngine.Object.FindObjectsOfType<EnemyHealth>())
            {
                if (e == null || e.Defeated || !e.isActiveAndEnabled) continue;
                if (e.StartingHealth == int.MinValue) continue; // invulnerable gates and blockers
                if (e.GetComponent<InlandEnemy>() != null || e.GetComponent<InlandBoss>() != null) continue;
                if (e.GetComponent<HarborBoss>() != null || e.GetComponent<WayfarerEnemy>() != null) continue;
                // A legacy boss outside its own hall keeps its authored brain; it still gets the polish.
                InlandEnemy enemy = e.gameObject.AddComponent<InlandEnemy>();
                enemy.Begin(sceneName);
            }
        }

        // =====================================================================
        // scene tiers and themes
        // =====================================================================

        // 0 = early fields, 1 = deeper roads, 2 = boss halls.
        internal static int Tier(string scene)
        {
            if (HarborMarket.InlandIdForScene(scene) >= 0) return 2;
            switch (scene)
            {
                case HarborPlaces.BellRuins:
                case HarborPlaces.IvyMaze:
                case HarborPlaces.ThornMaze:
                case HarborPlaces.SunkenGrove:
                case HarborPlaces.ChapelYard:
                case HarborPlaces.ClockHouse:
                case HarborPlaces.WaystoneHall:
                case HarborPlaces.OldCrossing:
                    return 1;
                case HarborPlaces.CrystalKeep:
                case HarborPlaces.BriarKeep:
                case HarborPlaces.GhostCourt:
                case HarborPlaces.SlimeKingsHall:
                case HarborPlaces.SpiderDen:
                    return 2;
            }
            return 0;
        }

        // The elemental hue that tints a scene's enemies.
        internal static Color SceneHue(string scene)
        {
            switch (scene)
            {
                case HarborPlaces.BellRuins: return new Color(1f, 0.78f, 0.35f);
                case HarborPlaces.IvyMaze: return new Color(0.42f, 1f, 0.5f);
                case HarborPlaces.ThornMaze: return new Color(1f, 0.42f, 0.72f);
                case HarborPlaces.SunkenGrove: return new Color(0.3f, 0.95f, 0.85f);
                case HarborPlaces.ChapelYard: return new Color(0.72f, 0.55f, 1f);
                case HarborPlaces.ClockHouse: return new Color(1f, 0.62f, 0.25f);
                case HarborPlaces.WaystoneHall: return new Color(0.45f, 0.75f, 1f);
                case HarborPlaces.OldCrossing: return new Color(0.7f, 1f, 0.3f);
            }
            int id = HarborMarket.InlandIdForScene(scene);
            if (id >= 0) return InlandBoss.ThemeMain(id);
            return new Color(1f, 0.38f, 0.32f);
        }

        // =====================================================================
        // shared helpers
        // =====================================================================

        internal static bool TryGetPlayerPoint(out Vector2 p)
        {
            PlayerHealth ph = PlayerHealth.Instance;
            if (ph == null || ph.isDead)
            {
                p = default;
                return false;
            }
            p = (Vector2)ph.transform.position + PlayerCenterOffset;
            return true;
        }

        internal static bool PlayerAlive => PlayerHealth.Instance != null && !PlayerHealth.Instance.isDead;

        internal static bool CanAct => !HarborGame.Blocked && Time.timeScale > 0f && PlayerAlive;

        internal static void Hurt(Transform knock, int damage, Vector2 from, bool canParry = true)
        {
            PlayerHealth ph = PlayerHealth.Instance;
            if (ph == null || ph.isDead || damage <= 0 || HarborGame.Blocked) return;
            if (knock == null)
            {
                if (fallbackKnock == null)
                {
                    fallbackKnock = new GameObject("Inland Knock Source").transform;
                    fallbackKnock.SetParent(FxRoot, false);
                }
                knock = fallbackKnock;
            }
            knock.position = from;
            try
            {
                ph.ResolveHit(damage, knock, canParry);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        // A 2D one-shot that outlives the enemy that triggered it.
        internal static void Play(string kind, float volume, float pitch = 1f)
        {
            if (sceneVoice == null)
            {
                sceneVoice = FxRoot.gameObject.AddComponent<AudioSource>();
                sceneVoice.playOnAwake = false;
                sceneVoice.spatialBlend = 0f;
            }
            sceneVoice.pitch = pitch;
            AudioClip clip = BossArt.Synth(kind);
            if (clip != null) sceneVoice.PlayOneShot(clip, volume);
        }

        internal static void Shake()
        {
            if (!HarborSettings.Shake) return;
            ScreenShakeManager s = ScreenShakeManager.Instance;
            if (s == null) return;
            try { s.ShakeScreen(); } catch (Exception) { /* no impulse source in this scene */ }
        }

        internal static Color A(Color c, float a) { c.a = a; return c; }

        // Solid level geometry only: no triggers, no actors, nothing the caller owns.
        internal static bool IsWall(Collider2D c, Transform self)
        {
            if (c == null || c.isTrigger) return false;
            Transform t = c.transform;
            if (self != null && (t == self || t.IsChildOf(self))) return false;
            if (c.GetComponentInParent<PlayerController>() != null) return false;
            if (c.GetComponentInParent<EnemyHealth>() != null) return false;
            if (c.GetComponentInParent<InlandHazard>() != null) return false;
            Rigidbody2D body = c.attachedRigidbody;
            if (body != null && body.bodyType == RigidbodyType2D.Dynamic) return false;
            return true;
        }

        // Furthest the caller can travel from `from` toward `to` with a circle of `radius`
        // without entering a wall. Colliders already overlapping the start are ignored so a
        // body that spawned against decoration can still walk out of it.
        internal static Vector2 Sweep(Vector2 from, Vector2 to, float radius, Transform self)
        {
            Vector2 delta = to - from;
            float dist = delta.magnitude;
            if (dist < 0.0001f) return to;
            Vector2 dir = delta / dist;
            int n = Physics2D.CircleCastNonAlloc(from, Mathf.Max(0.05f, radius), dir, castHits, dist);
            float best = dist;
            for (int i = 0; i < n; i++)
            {
                RaycastHit2D h = castHits[i];
                if (h.distance <= 0.001f || !IsWall(h.collider, self)) continue;
                if (h.distance < best) best = h.distance;
            }
            if (best >= dist) return to;
            return from + dir * Mathf.Max(0f, best - 0.04f);
        }

        internal static float WallDistance(Vector2 from, Vector2 dir, float max, Transform self)
        {
            int n = Physics2D.RaycastNonAlloc(from, dir, castHits, max);
            float best = max;
            for (int i = 0; i < n; i++)
            {
                RaycastHit2D h = castHits[i];
                if (h.distance <= 0.001f || !IsWall(h.collider, self)) continue;
                if (h.distance < best) best = h.distance;
            }
            return best;
        }

        internal static bool LineOfSight(Vector2 a, Vector2 b, Transform self)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 0.01f) return true;
            return WallDistance(a, d / len, len, self) >= len - 0.01f;
        }

        internal static bool Clear(Vector2 p, float radius, Transform self)
        {
            int n = Physics2D.OverlapCircleNonAlloc(p, Mathf.Max(0.05f, radius), overlapHits);
            for (int i = 0; i < n; i++)
                if (IsWall(overlapHits[i], self)) return false;
            return true;
        }

        internal static Vector2 ClampTo(Rect r, Vector2 p)
        {
            return new Vector2(Mathf.Clamp(p.x, r.xMin, r.xMax), Mathf.Clamp(p.y, r.yMin, r.yMax));
        }

        // A fighting rect around `center`, pulled in from the nearest walls on each side.
        internal static Rect ArenaAround(Vector2 center, float margin, Transform self)
        {
            const float maxX = 6.5f, maxY = 4.5f, minX = 2.5f, minY = 2f;
            float right = Mathf.Clamp(WallDistance(center, Vector2.right, maxX + margin, self) - margin, minX, maxX);
            float left = Mathf.Clamp(WallDistance(center, Vector2.left, maxX + margin, self) - margin, minX, maxX);
            float up = Mathf.Clamp(WallDistance(center, Vector2.up, maxY + margin, self) - margin, minY, maxY);
            float down = Mathf.Clamp(WallDistance(center, Vector2.down, maxY + margin, self) - margin, minY, maxY);
            return Rect.MinMaxRect(center.x - left, center.y - down, center.x + right, center.y + up);
        }

        internal static void ClearChildren(Transform root)
        {
            if (root == null) return;
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                Transform c = root.GetChild(i);
                if (c != null) UnityEngine.Object.Destroy(c.gameObject);
            }
        }
    }

    // Catches enemies spawned after the scene became ready (summons, late spawners).
    internal sealed class InlandWatcher : MonoBehaviour
    {
        internal string scene;
        float next = 1.5f;

        void Update()
        {
            if (string.IsNullOrEmpty(scene) || HarborGame.Blocked) return;
            next -= Time.deltaTime;
            if (next > 0f) return;
            next = 1.5f;
            try { InlandCombat.UpgradeField(scene); }
            catch (Exception e) { Debug.LogException(e, this); scene = null; }
        }
    }

    // =========================================================================
    // hazards (shared by InlandEnemy and InlandBoss)
    // =========================================================================

    // Every hazard lives under its owner's hazard root, so the owner can wipe all of them at once.
    internal abstract class InlandHazard : MonoBehaviour
    {
        public const float PlayerRadius = 0.28f;
        protected Transform knock;
        protected Transform self;

        protected static T Spawn<T>(Transform root, Transform knock, Transform self, string name, Vector2 position) where T : InlandHazard
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = position;
            T h = go.AddComponent<T>();
            h.knock = knock;
            h.self = self;
            return h;
        }

        protected static bool Frozen => HarborGame.Blocked || Time.timeScale <= 0f;

        protected void Hurt(int damage, Vector2 from, bool canParry = true)
        {
            InlandCombat.Hurt(knock, damage, from, canParry);
        }

        protected static Color A(Color c, float a) { c.a = a; return c; }
    }

    // A ground marking that fills during the warning, with a timing ring closing in, then strikes once.
    internal sealed class InlandStrike : InlandHazard
    {
        enum Shape { Circle, Line }

        Shape shape;
        float radius, length, width, angle, warn, linger = 0.32f, t;
        int damage;
        bool struck, hit, hold, dropFx;
        Color color;
        Action<Vector2> onStrike;
        SpriteRenderer baseSr, fill, edgeA, edgeB, dial, flash, dropper, dropGlow;

        public Vector2 Origin => transform.position;
        public float Angle => angle;
        public float Length => length;

        public static InlandStrike Circle(Transform root, Transform knock, Vector2 center, float radius, float warn,
                                          int damage, Color color, Action<Vector2> onStrike = null, bool falling = false)
        {
            InlandStrike s = Spawn<InlandStrike>(root, knock, null, "Inland Telegraph Circle", center);
            s.shape = Shape.Circle;
            s.radius = radius;
            s.Setup(warn, damage, color, onStrike);
            s.baseSr = BossArt.NewSprite(s.transform, "Base", BossArt.Disc, A(color, 0.12f), BossArt.GroundOrder);
            s.fill = BossArt.NewSprite(s.transform, "Fill", BossArt.Disc, A(color, 0.3f), BossArt.GroundOrder + 1);
            s.edgeA = BossArt.NewSprite(s.transform, "Edge", BossArt.Ring, A(color, 0.7f), BossArt.GroundOrder + 2);
            s.dial = BossArt.NewSprite(s.transform, "Timing", BossArt.Ring, A(Color.Lerp(color, Color.white, 0.4f), 0.8f), BossArt.GroundOrder + 3);
            s.flash = BossArt.NewSprite(s.transform, "Flash", BossArt.Disc, A(Color.white, 0f), BossArt.GroundOrder + 4);
            float d = radius * 2f;
            s.baseSr.transform.localScale = s.edgeA.transform.localScale = s.flash.transform.localScale = new Vector3(d, d, 1f);
            s.fill.transform.localScale = Vector3.zero;
            s.dial.transform.localScale = new Vector3(d * 2.2f, d * 2.2f, 1f);
            if (falling)
            {
                s.dropFx = true;
                s.dropGlow = BossArt.NewSprite(s.transform, "Drop Glow", BossArt.SoftDisc, A(color, 0f), BossArt.FxOrder);
                s.dropper = BossArt.NewSprite(s.transform, "Drop", BossArt.Disc, A(Color.Lerp(color, Color.white, 0.5f), 0f), BossArt.FxOrder + 1);
                s.dropper.transform.localScale = Vector3.one * 0.42f;
                s.dropGlow.transform.localScale = Vector3.one * 1.2f;
            }
            return s;
        }

        // origin = start of the lane, angle in degrees; the lane extends `length` along it.
        public static InlandStrike Line(Transform root, Transform knock, Vector2 origin, float angleDeg, float length, float width,
                                        float warn, int damage, Color color, Action<Vector2> onStrike = null)
        {
            InlandStrike s = Spawn<InlandStrike>(root, knock, null, "Inland Telegraph Lane", origin);
            s.shape = Shape.Line;
            s.width = width;
            s.Setup(warn, damage, color, onStrike);
            s.baseSr = BossArt.NewSprite(s.transform, "Base", BossArt.Square, A(color, 0.12f), BossArt.GroundOrder);
            s.fill = BossArt.NewSprite(s.transform, "Fill", BossArt.Square, A(color, 0.3f), BossArt.GroundOrder + 1);
            s.edgeA = BossArt.NewSprite(s.transform, "EdgeA", BossArt.Square, A(color, 0.75f), BossArt.GroundOrder + 2);
            s.edgeB = BossArt.NewSprite(s.transform, "EdgeB", BossArt.Square, A(color, 0.75f), BossArt.GroundOrder + 2);
            s.flash = BossArt.NewSprite(s.transform, "Flash", BossArt.Square, A(Color.white, 0f), BossArt.GroundOrder + 4);
            s.SetLine(origin, angleDeg, length);
            return s;
        }

        void Setup(float warn, int damage, Color color, Action<Vector2> onStrike)
        {
            this.warn = Mathf.Max(0.05f, warn);
            this.damage = damage;
            this.color = color;
            this.onStrike = onStrike;
        }

        // Stays fully charged (visual only) until Release(), used to preview a charge lane.
        public InlandStrike Hold() { hold = true; damage = 0; return this; }

        public void Release()
        {
            hold = false;
            t = Mathf.Max(t, warn);
        }

        public void Move(Vector2 center)
        {
            if (!struck) transform.position = center;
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

        bool Contains(Vector2 p)
        {
            if (shape == Shape.Circle) return Vector2.Distance(p, transform.position) <= radius + PlayerRadius;
            Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            Vector2 d = p - (Vector2)transform.position;
            float along = Vector2.Dot(d, dir);
            float perp = Mathf.Abs(d.x * -dir.y + d.y * dir.x);
            return along >= -PlayerRadius && along <= length + PlayerRadius && perp <= width * 0.5f + PlayerRadius;
        }

        Vector2 Nearest(Vector2 p)
        {
            if (shape == Shape.Circle) return transform.position;
            Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            float along = Mathf.Clamp(Vector2.Dot(p - (Vector2)transform.position, dir), 0f, length);
            return (Vector2)transform.position + dir * along;
        }

        void Update()
        {
            if (Frozen) return;
            t += Time.deltaTime;
            if (!struck)
            {
                if (hold && t > warn) t = warn;
                float k = Mathf.Clamp01(t / warn);
                float pulse = 0.55f + 0.4f * Mathf.Sin(t * Mathf.Lerp(8f, 30f, k));
                if (shape == Shape.Circle)
                {
                    float d = radius * 2f * k;
                    fill.transform.localScale = new Vector3(d, d, 1f);
                    float dd = radius * 2f * Mathf.Lerp(2.2f, 1f, k);
                    dial.transform.localScale = new Vector3(dd, dd, 1f);
                    dial.color = A(k > 0.85f ? Color.white : Color.Lerp(color, Color.white, 0.4f), 0.35f + 0.6f * k);
                }
                else
                {
                    fill.transform.localPosition = new Vector3(length * k * 0.5f, 0f, 0f);
                    fill.transform.localScale = new Vector3(length * k, width, 1f);
                }
                baseSr.color = A(color, 0.1f + 0.08f * k);
                fill.color = A(color, 0.22f + 0.18f * k);
                edgeA.color = A(Color.Lerp(color, Color.white, k * 0.5f), pulse);
                if (edgeB != null) edgeB.color = edgeA.color;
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
                    if (dial != null) dial.enabled = false;
                    if (dropFx) { dropper.enabled = false; dropGlow.enabled = false; }
                    if (damage > 0 && InlandCombat.TryGetPlayerPoint(out Vector2 p) && Contains(p))
                    {
                        hit = true;
                        Hurt(damage, Nearest(p));
                    }
                    try { onStrike?.Invoke(transform.position); }
                    catch (Exception e) { Debug.LogException(e, this); }
                }
                return;
            }
            float fk = Mathf.Clamp01(t / linger);
            flash.color = A(Color.Lerp(Color.white, color, fk), (1f - fk) * 0.9f);
            fill.color = A(color, (1f - fk) * 0.5f);
            baseSr.color = A(color, (1f - fk) * 0.15f);
            edgeA.color = A(color, 1f - fk);
            if (edgeB != null) edgeB.color = edgeA.color;
            if (!hit && damage > 0 && t <= 0.08f && InlandCombat.TryGetPlayerPoint(out Vector2 q) && Contains(q))
            {
                hit = true;
                Hurt(damage, Nearest(q));
            }
            if (t >= linger) Destroy(gameObject);
        }
    }

    // A glowing bolt. It can curve toward the player, and pops on walls.
    internal sealed class InlandBolt : InlandHazard
    {
        Vector2 velocity;
        float radius, life, turnRate, accel, maxSpeed, age;
        int damage;
        Color color;
        SpriteRenderer core, glow;

        public static InlandBolt Fire(Transform root, Transform knock, Transform self, Vector2 position, Vector2 velocity,
                                      float radius, int damage, Color color, float life = 5f, float turnRate = 0f,
                                      float accel = 0f, float maxSpeed = 9f)
        {
            InlandBolt b = Spawn<InlandBolt>(root, knock, self, "Inland Bolt", position);
            b.velocity = velocity;
            b.radius = radius;
            b.damage = damage;
            b.color = color;
            b.life = life;
            b.turnRate = turnRate;
            b.accel = accel;
            b.maxSpeed = maxSpeed;
            b.glow = BossArt.NewSprite(b.transform, "Glow", BossArt.SoftDisc, A(color, 0f), BossArt.FxOrder);
            b.glow.transform.localScale = Vector3.one * radius * 5f;
            b.core = BossArt.NewSprite(b.transform, "Core", BossArt.Disc, Color.Lerp(color, Color.white, 0.55f), BossArt.FxOrder + 1);
            b.core.transform.localScale = Vector3.one * radius * 2.1f;
            TrailRenderer trail = b.gameObject.AddComponent<TrailRenderer>();
            BossArt.Apply(trail);
            trail.time = 0.2f;
            trail.startWidth = radius * 1.7f;
            trail.endWidth = 0f;
            trail.minVertexDistance = 0.05f;
            trail.startColor = A(color, 0.6f);
            trail.endColor = A(color, 0f);
            trail.sortingLayerName = "Default";
            trail.sortingOrder = BossArt.FxOrder - 1;
            return b;
        }

        void Update()
        {
            if (Frozen) return;
            float dt = Time.deltaTime;
            age += dt;
            if (turnRate > 0f && age < life * 0.7f && InlandCombat.TryGetPlayerPoint(out Vector2 target))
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
            glow.color = A(color, 0.45f * Mathf.Clamp01(age / 0.12f));

            if (age > 0.06f && InlandCombat.TryGetPlayerPoint(out Vector2 p) &&
                Vector2.Distance(p, transform.position) <= radius + PlayerRadius)
            {
                Hurt(damage, transform.position);
                Pop();
                return;
            }
            if (age > 0.12f && !InlandCombat.Clear(transform.position, radius * 0.5f, self))
            {
                Pop();
                return;
            }
            if (age >= life) Pop();
        }

        void Pop()
        {
            BossArt.Burst(transform.parent != null ? transform.parent : InlandCombat.FxRoot, transform.position,
                color, Color.white, 7, 0.6f, 2f, 0.05f, 0.12f, 0.32f);
            Destroy(gameObject);
        }
    }

    // An expanding shockwave ring with one bright gap the player can step through.
    internal sealed class InlandRing : InlandHazard
    {
        const int Points = 72;
        float r, speed, maxR, band, gapCenter, gapHalf, preview, age;
        int damage;
        bool hit;
        Color color;
        LineRenderer line;
        SpriteRenderer gapMarker;

        public static InlandRing Emit(Transform root, Transform knock, Vector2 center, float speed, float band,
                                      float gapCenterDeg, float gapWidthDeg, int damage, Color color, float maxRadius,
                                      float preview = 0.45f)
        {
            InlandRing w = Spawn<InlandRing>(root, knock, null, "Inland Ring Wave", center);
            w.speed = speed;
            w.band = band;
            w.gapCenter = gapCenterDeg;
            w.gapHalf = Mathf.Max(0f, gapWidthDeg * 0.5f);
            w.damage = damage;
            w.color = color;
            w.preview = preview;
            w.maxR = Mathf.Max(2f, maxRadius);
            w.r = 0.6f;
            w.line = w.gameObject.AddComponent<LineRenderer>();
            BossArt.Apply(w.line);
            w.line.useWorldSpace = false;
            w.line.positionCount = Points;
            w.line.widthMultiplier = band;
            w.line.numCapVertices = 2;
            w.line.sortingLayerName = "Default";
            w.line.sortingOrder = BossArt.GroundOrder + 6;
            w.gapMarker = BossArt.NewSprite(w.transform, "Gap", BossArt.SoftDisc, A(Color.white, 0f), BossArt.GroundOrder + 7);
            w.gapMarker.transform.localScale = Vector3.one * 1.4f;
            w.gapMarker.enabled = w.gapHalf > 0f;
            w.Draw();
            return w;
        }

        void Draw()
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

        void Update()
        {
            if (Frozen) return;
            age += Time.deltaTime;
            bool live = age >= preview;
            if (live) r += speed * Time.deltaTime;
            Draw();
            float fade = 1f - Mathf.Clamp01((r - maxR * 0.6f) / (maxR * 0.4f));
            float flicker = live ? 1f : 0.45f + 0.35f * Mathf.Sin(age * 30f);
            Color c = A(Color.Lerp(Color.white, color, live ? 0.6f : 0.2f), fade * flicker);
            line.startColor = line.endColor = c;
            gapMarker.color = A(Color.white, (live ? 0.4f : 0.85f) * fade);
            if (live && !hit && InlandCombat.TryGetPlayerPoint(out Vector2 p))
            {
                Vector2 d = p - (Vector2)transform.position;
                if (Mathf.Abs(d.magnitude - r) <= band * 0.5f + PlayerRadius)
                {
                    float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                    if (gapHalf <= 0f || Mathf.Abs(Mathf.DeltaAngle(ang, gapCenter)) > gapHalf - 4f)
                    {
                        hit = true;
                        Hurt(damage, transform.position);
                    }
                }
            }
            if (r >= maxR) Destroy(gameObject);
        }
    }

    // A lingering ground hazard (venom, poison) that fades in, bites while stood in, then fades out.
    internal sealed class InlandPatch : InlandHazard
    {
        float radius, duration, age, tick;
        int damage;
        Color color;
        SpriteRenderer pool, rim, sheen;

        public static InlandPatch Create(Transform root, Transform knock, Vector2 center, float radius, float duration,
                                         int damage, Color color)
        {
            InlandPatch p = Spawn<InlandPatch>(root, knock, null, "Inland Patch", center);
            p.radius = radius;
            p.duration = Mathf.Max(0.5f, duration);
            p.damage = damage;
            p.color = color;
            float d = radius * 2f;
            p.pool = BossArt.NewSprite(p.transform, "Pool", BossArt.Disc, A(color, 0f), BossArt.GroundOrder + 1);
            p.rim = BossArt.NewSprite(p.transform, "Rim", BossArt.Ring, A(color, 0f), BossArt.GroundOrder + 2);
            p.sheen = BossArt.NewSprite(p.transform, "Sheen", BossArt.SoftDisc, A(Color.white, 0f), BossArt.GroundOrder + 3);
            p.pool.transform.localScale = p.rim.transform.localScale = new Vector3(d, d * 0.82f, 1f);
            p.sheen.transform.localScale = new Vector3(d * 0.6f, d * 0.4f, 1f);
            p.sheen.transform.localPosition = new Vector3(-radius * 0.2f, radius * 0.15f, 0f);
            return p;
        }

        void Update()
        {
            if (Frozen) return;
            age += Time.deltaTime;
            float fadeIn = Mathf.Clamp01(age / 0.35f);
            float fadeOut = Mathf.Clamp01((duration - age) / 0.6f);
            float k = Mathf.Min(fadeIn, fadeOut);
            float wobble = 1f + 0.04f * Mathf.Sin(age * 5f);
            pool.transform.localScale = new Vector3(radius * 2f * wobble, radius * 1.64f * wobble, 1f);
            pool.color = A(color, 0.38f * k);
            rim.color = A(Color.Lerp(color, Color.white, 0.3f), (0.55f + 0.2f * Mathf.Sin(age * 6f)) * k);
            sheen.color = A(Color.white, 0.18f * k);
            tick -= Time.deltaTime;
            if (age > 0.35f && fadeOut > 0.3f && tick <= 0f && InlandCombat.TryGetPlayerPoint(out Vector2 p))
            {
                Vector2 d = p - (Vector2)transform.position;
                d.y /= 0.82f;
                if (d.magnitude <= radius + PlayerRadius * 0.5f)
                {
                    tick = 0.5f;
                    Hurt(damage, transform.position, false);
                }
            }
            if (age >= duration) Destroy(gameObject);
        }
    }

    // A sprite that fades and grows, then removes itself (afterimages, roars, sparks).
    internal sealed class InlandFade : MonoBehaviour
    {
        SpriteRenderer sr;
        float life, age, alpha;
        Vector3 scaleA, scaleB;

        public static InlandFade Create(Transform root, Sprite sprite, Vector2 position, Vector3 scaleA, Vector3 scaleB,
                                        Color color, float alpha, float life, int order, bool flipX = false,
                                        Quaternion? rotation = null)
        {
            SpriteRenderer sr = BossArt.NewSprite(root, "Inland Fade", sprite, InlandCombat.A(color, alpha), order);
            sr.flipX = flipX;
            sr.transform.position = position;
            sr.transform.rotation = rotation ?? Quaternion.identity;
            sr.transform.localScale = scaleA;
            InlandFade f = sr.gameObject.AddComponent<InlandFade>();
            f.sr = sr;
            f.life = Mathf.Max(0.05f, life);
            f.alpha = alpha;
            f.scaleA = scaleA;
            f.scaleB = scaleB;
            return f;
        }

        void Update()
        {
            age += Time.deltaTime;
            float k = Mathf.Clamp01(age / life);
            transform.localScale = Vector3.Lerp(scaleA, scaleB, 1f - (1f - k) * (1f - k));
            Color c = sr.color;
            c.a = alpha * (1f - k);
            sr.color = c;
            if (age >= life) Destroy(gameObject);
        }
    }
}
