using System;
using System.Collections.Generic;
using UnityEngine;

namespace Cinderport
{
    // Marker attached to both home companion blockers and active following bodies
    // so combat projectiles, boss leaps, waylight landings, patrols and foraging
    // never mistake companions for level walls.
    public sealed class HarborCompanionBody : MonoBehaviour
    {
        public int companionId;
        public bool following;
    }

    // Drives recruited companions as physical Dynamic bodies with solid CircleCollider2D
    // feet, 4-beat directional walk cycles, pairwise separation, and narrow-corridor yield.
    public sealed class HarborParty : MonoBehaviour
    {
        static readonly Sprite[][] SheetCache = new Sprite[HarborCompanions.Count][];
        // TravelerSkin places the hero's transform 0.44 units above the boot sole.
        const float HeroFootOffset = .44f;
        const float BodyRadius = CompanionSpacing.BodyRadius;
        const float MinSeparation = CompanionSpacing.MinSeparation;
        const float TrailSpacing = CompanionSpacing.TrailSpacing;

        sealed class Actor
        {
            public readonly int id;
            public readonly Transform root;
            public readonly Rigidbody2D rb;
            public readonly CircleCollider2D collider;
            public readonly SpriteRenderer body;
            public readonly SpriteRenderer shadow;
            public readonly Sprite[] frames;
            public CompanionGait gait;
            public Vector2 prevVisualPos;
            public Vector2 anchorSlot;
            public Vector2 lastTarget;
            public float yieldTimer;
            public bool playerIgnored;

            public Actor(int id, Transform root, Rigidbody2D rb, CircleCollider2D collider,
                SpriteRenderer body, SpriteRenderer shadow, Sprite[] frames, Vector2 startPos)
            {
                this.id = id;
                this.root = root;
                this.rb = rb;
                this.collider = collider;
                this.body = body;
                this.shadow = shadow;
                this.frames = frames;
                prevVisualPos = startPos;
                anchorSlot = startPos;
            }
        }

        readonly List<Actor> actors = new List<Actor>();
        readonly List<Vector2> trail = new List<Vector2>(160);
        readonly HashSet<Collider2D> ignoredHostiles = new HashSet<Collider2D>();
        readonly Collider2D[] probeHits = new Collider2D[24];
        readonly float[] fanX = new float[HarborCompanions.Count];
        readonly float[] fanY = new float[HarborCompanions.Count];
        readonly float[] posX = new float[HarborCompanions.Count];
        readonly float[] posY = new float[HarborCompanions.Count];
        readonly float[] slotX = new float[HarborCompanions.Count];
        readonly float[] slotY = new float[HarborCompanions.Count];
        readonly int[] slotOrder = new int[HarborCompanions.Count];
        bool rollPassThrough;

        Transform player;
        PlayerController playerController;
        SpriteRenderer playerSprite;
        Collider2D playerCollider;
        Material sharedSpriteMat;
        Vector2 lastPlayerFeet;
        Vector2 anchorFeet;
        Vector2 lastMoveDir = Vector2.right;
        bool initialized;
        bool formationAnchored;
        float nextHostileScan;

        public int ActiveCount => actors.Count;

        internal static Sprite[] LoadFrames(int id)
        {
            if ((uint)id >= HarborCompanions.Count) return null;
            if (SheetCache[id] != null && SheetCache[id].Length > 0 && SheetCache[id][0])
                return SheetCache[id];
            string key = HarborCompanions.All[id].key;
            var loaded = Resources.LoadAll<Sprite>("Companions/" + key);
            if (loaded != null && loaded.Length >= 9)
            {
                Array.Sort(loaded, (a, b) => string.CompareOrdinal(a.name, b.name));
                return SheetCache[id] = loaded;
            }
            var fallback = HarborArt.CompanionPortrait(id);
            return SheetCache[id] = new[] { fallback };
        }

        Vector2 HeroFeet => (Vector2)player.position + Vector2.down * HeroFootOffset;

        internal void Bind(Transform hero)
        {
            player = hero;
            playerController = hero ? hero.GetComponent<PlayerController>() : null;
            playerSprite = hero ? hero.GetComponent<SpriteRenderer>() : null;
            playerCollider = null;
            if (hero)
            {
                foreach (var c in hero.GetComponents<Collider2D>())
                    if (!c.isTrigger) { playerCollider = c; break; }
            }
            sharedSpriteMat = playerSprite && playerSprite.sharedMaterial ? playerSprite.sharedMaterial : BossArt.SpriteMat;
            Refresh(-1);
        }

        internal void Refresh(int newlyRecruitedId = -1)
        {
            var prevPos = new Dictionary<int, Vector2>();
            for (int i = 0; i < actors.Count; i++)
            {
                if (actors[i].root)
                {
                    prevPos[actors[i].id] = actors[i].rb ? actors[i].rb.position : (Vector2)actors[i].root.position;
                    Destroy(actors[i].root.gameObject);
                }
            }
            actors.Clear();
            ignoredHostiles.Clear();

            var game = HarborGame.Instance;
            if (!game || !player) return;
            var progress = game.Progress;
            int baseOrder = playerSprite ? playerSprite.sortingOrder : 0;
            int layerId = playerSprite ? playerSprite.sortingLayerID : 0;
            var world = game.World;
            bool preserveExisting = newlyRecruitedId >= 0 || prevPos.Count > 0;

            var placed = new List<Vector2>();
            if (preserveExisting)
                foreach (var kv in prevPos)
                    if (progress.Following(kv.Key)) placed.Add(kv.Value);
            for (int id = 0; id < HarborCompanions.Count; id++)
            {
                if (!progress.Following(id)) continue;
                var frames = LoadFrames(id);
                if (frames == null || frames.Length == 0 || !frames[0]) continue;
                var profile = HarborCompanions.All[id];

                Vector2 spawnPos;
                if (id == newlyRecruitedId && world && world.HasHomeCompanion(id))
                {
                    spawnPos = world.CompanionPoint(id);
                    placed.Add(spawnPos);
                }
                else if (preserveExisting && prevPos.TryGetValue(id, out var kept))
                {
                    spawnPos = kept;
                }
                else
                {
                    spawnPos = FindClearSlot(HeroFeet, lastMoveDir, placed.Count, HarborCompanions.Count, placed);
                    placed.Add(spawnPos);
                }

                var go = new GameObject("Follower " + profile.key) { layer = player.gameObject.layer };
                go.transform.SetParent(transform, false);
                go.transform.position = new Vector3(spawnPos.x, spawnPos.y, 0);

                var rb = go.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.gravityScale = 0;
                rb.freezeRotation = true;
                rb.mass = .42f;
                rb.drag = 0;
                rb.angularDrag = 0;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                rb.position = spawnPos;

                var col = go.AddComponent<CircleCollider2D>();
                col.radius = BodyRadius;
                col.offset = new Vector2(0, BodyRadius);
                col.isTrigger = false;

                var marker = go.AddComponent<HarborCompanionBody>();
                marker.companionId = id;
                marker.following = true;

                var body = go.AddComponent<SpriteRenderer>();
                body.sprite = frames[0];
                body.sortingLayerID = layerId;
                body.sortingOrder = baseOrder - 1;
                if (sharedSpriteMat) body.sharedMaterial = sharedSpriteMat;

                var shadow = BossArt.NewSprite(go.transform, "Shadow", BossArt.Ellipse,
                    new Color(.07f, .04f, .16f, .46f), baseOrder - 2);
                shadow.sortingLayerID = layerId;
                shadow.transform.localPosition = new Vector3(0, -.02f, 0);
                shadow.transform.localScale = new Vector3(.76f, .21f, 1);

                var actor = new Actor(id, go.transform, rb, col, body, shadow, frames, spawnPos);
                actor.gait.SetFacing(HeroFeet.x - spawnPos.x, HeroFeet.y - spawnPos.y);
                actors.Add(actor);
            }

            if (preserveExisting && actors.Count > 0)
            {
                Vector2 feet = HeroFeet;
                lastPlayerFeet = feet;
                anchorFeet = feet;
                formationAnchored = true;
                trail.Clear();
                trail.Add(feet);
                initialized = true;
            }
            else
            {
                SnapToPlayer();
            }
            ScanHostiles(true);
        }

        internal void SnapToPlayer()
        {
            if (!player) return;
            Vector2 feet = HeroFeet;
            lastPlayerFeet = feet;
            anchorFeet = feet;
            formationAnchored = true;
            trail.Clear();
            trail.Add(feet);

            var placed = new List<Vector2>(actors.Count);
            for (int i = 0; i < actors.Count; i++)
            {
                var actor = actors[i];
                Vector2 slot = FindClearSlot(feet, lastMoveDir, i, actors.Count, placed);
                placed.Add(slot);
                actor.rb.velocity = Vector2.zero;
                actor.rb.position = slot;
                actor.root.position = new Vector3(slot.x, slot.y, 0);
                actor.prevVisualPos = slot;
                actor.anchorSlot = slot;
                actor.yieldTimer = 0;
                actor.gait.SetFacing(lastMoveDir.x, lastMoveDir.y);
                SetPlayerIgnored(actor, false);
            }
            initialized = true;
        }

        internal void SetRollPassThrough(bool active)
        {
            rollPassThrough = active;
            if (!active) return;
            for (int i = 0; i < actors.Count; i++)
                SetPlayerIgnored(actors[i], true);
        }

        void SetPlayerIgnored(Actor actor, bool ignore)
        {
            if (!playerCollider || !actor.collider || actor.playerIgnored == ignore) return;
            Physics2D.IgnoreCollision(playerCollider, actor.collider, ignore);
            actor.playerIgnored = ignore;
        }

        bool IsClearSpot(Vector2 feetPos, List<Vector2> alreadyPlaced, Vector2 heroFeet)
        {
            if (Vector2.Distance(feetPos, heroFeet) < .86f) return false;
            for (int i = 0; i < alreadyPlaced.Count; i++)
                if (Vector2.Distance(feetPos, alreadyPlaced[i]) < MinSeparation) return false;

            Vector2 center = feetPos + new Vector2(0, BodyRadius);
            int count = Physics2D.OverlapCircleNonAlloc(center, BodyRadius + .05f, probeHits);
            for (int i = 0; i < count; i++)
            {
                var c = probeHits[i];
                if (!c) continue;
                if (c.GetComponent<AreaExit>() || c.GetComponent<ToRandomScene>() || c.GetComponent<TeleporterTp>())
                    return false;
                if (c.isTrigger) continue;
                if (player && c.transform.root == player.root) return false;
                if (c.GetComponentInParent<EnemyHealth>() || c.GetComponentInParent<HarborBoss>()) continue;
                if (c.name.Contains("Confiner") || c.GetComponentInParent<Camera>()) continue;
                return false;
            }
            // Also verify no solid wall lies straight between hero and candidate spot.
            Vector2 heroCenter = heroFeet + new Vector2(0, BodyRadius);
            Vector2 delta = center - heroCenter;
            float dist = delta.magnitude;
            if (dist > .05f)
            {
                var hits = Physics2D.RaycastAll(heroCenter, delta / dist, dist);
                for (int i = 0; i < hits.Length; i++)
                {
                    var c = hits[i].collider;
                    if (!c || c.isTrigger) continue;
                    if (player && c.transform.root == player.root) continue;
                    if (c.GetComponentInParent<HarborCompanionBody>() != null) continue;
                    if (c.GetComponentInParent<EnemyHealth>() || c.GetComponentInParent<HarborBoss>()) continue;
                    if (c.name.Contains("Confiner") || c.GetComponentInParent<Camera>()) continue;
                    return false;
                }
            }
            return true;
        }

        Vector2 FindClearSlot(Vector2 heroFeet, Vector2 facingDir, int slotIndex, int totalCount, List<Vector2> alreadyPlaced)
        {
            int n = Mathf.Clamp(totalCount, 1, HarborCompanions.Count);
            CompanionSpacing.IdleFan(facingDir.x, facingDir.y, n, fanX, fanY);
            if (slotIndex < n)
            {
                Vector2 preferred = heroFeet + new Vector2(fanX[slotIndex], fanY[slotIndex]);
                if (IsClearSpot(preferred, alreadyPlaced, heroFeet)) return preferred;
            }

            float baseAngle = Mathf.Atan2(-facingDir.y, -facingDir.x);
            float[] radii = { 1.02f, 1.38f, 1.82f, 2.25f };
            for (int r = 0; r < radii.Length; r++)
            {
                float rad = radii[r];
                for (int step = 0; step < 16; step++)
                {
                    int signed = step == 0 ? 0 : ((step & 1) == 1 ? (step + 1) / 2 : -(step / 2));
                    float a = baseAngle + signed * (Mathf.PI / 8f);
                    Vector2 cand = heroFeet + new Vector2(Mathf.Cos(a) * rad, Mathf.Sin(a) * rad);
                    if (IsClearSpot(cand, alreadyPlaced, heroFeet)) return cand;
                }
            }
            // Last-resort tight fallback: keep separated along opposite angle even in tiny pockets.
            float fallbackAngle = baseAngle + (slotIndex - 1) * .55f;
            return heroFeet + new Vector2(Mathf.Cos(fallbackAngle), Mathf.Sin(fallbackAngle)) * (.92f + slotIndex * .12f);
        }

        void ScanHostiles(bool force = false)
        {
            if (actors.Count == 0) return;
            if (!force && Time.time < nextHostileScan) return;
            nextHostileScan = Time.time + .45f;

            void IgnoreAll(Component[] list)
            {
                for (int i = 0; i < list.Length; i++)
                {
                    if (!list[i]) continue;
                    foreach (var c in list[i].GetComponentsInChildren<Collider2D>(true))
                    {
                        if (!c || c.isTrigger || !ignoredHostiles.Add(c)) continue;
                        for (int a = 0; a < actors.Count; a++)
                            if (actors[a].collider) Physics2D.IgnoreCollision(actors[a].collider, c, true);
                    }
                }
            }

            IgnoreAll(FindObjectsOfType<EnemyHealth>());
            IgnoreAll(FindObjectsOfType<HarborBoss>());
            IgnoreAll(FindObjectsOfType<WayfarerEnemy>());
            IgnoreAll(FindObjectsOfType<BossShrink>());
        }

        void FixedUpdate()
        {
            if (!player || actors.Count == 0 || Time.timeScale <= 0) return;
            ScanHostiles();

            Vector2 feet = HeroFeet;
            if (!initialized || Vector2.Distance(feet, lastPlayerFeet) > 3.5f)
            {
                SnapToPlayer();
                return;
            }

            Vector2 heroDelta = feet - lastPlayerFeet;
            Vector2 moveIntent = playerController ? playerController.MoveIntent : Vector2.zero;
            if (moveIntent.sqrMagnitude > .01f) lastMoveDir = moveIntent.normalized;
            else if (heroDelta.sqrMagnitude > .0004f) lastMoveDir = heroDelta.normalized;

            if (formationAnchored && Vector2.Distance(feet, anchorFeet) > .34f)
            {
                formationAnchored = false;
                trail.Clear();
                trail.Add(anchorFeet);
                trail.Add(feet);
            }
            else if (!formationAnchored)
            {
                if (trail.Count == 0 || Vector2.Distance(feet, trail[trail.Count - 1]) >= .12f)
                {
                    trail.Add(feet);
                    if (trail.Count > 160) trail.RemoveAt(0);
                }
            }
            lastPlayerFeet = feet;

            bool heroRolling = rollPassThrough || (HeroDefense.Instance && HeroDefense.Instance.Rolling);
            float dt = Time.fixedDeltaTime;
            float trailTotal = TrailLength();
            CompanionSpacing.IdleFan(lastMoveDir.x, lastMoveDir.y, actors.Count, fanX, fanY);

            // Cache current physics positions and compute candidate slots once,
            // then assign via minimum-distance bijection so companions never cross paths on U-turns.
            int n = actors.Count;
            var positions = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                positions[i] = actors[i].rb.position;
                posX[i] = positions[i].x;
                posY[i] = positions[i].y;
            }

            for (int s = 0; s < n; s++)
            {
                Vector2 pt;
                float wantDist = TrailSpacing * (s + 1);
                if (formationAnchored)
                    pt = actors[s].anchorSlot;
                else if (trailTotal >= wantDist * .85f)
                    pt = SampleTrail(wantDist);
                else
                    pt = feet + new Vector2(fanX[s], fanY[s]);
                slotX[s] = pt.x;
                slotY[s] = pt.y;
            }
            if (formationAnchored)
            {
                for (int i = 0; i < n; i++) slotOrder[i] = i;
            }
            else
            {
                CompanionSpacing.AssignSlots(n, posX, posY, slotX, slotY, slotOrder);
            }

            for (int i = 0; i < n; i++)
            {
                var actor = actors[i];
                Vector2 pos = positions[i];
                float distToHero = Vector2.Distance(pos, feet);

                // Rescue followers stuck far behind a corner.
                if (distToHero > 6.2f)
                {
                    var others = new List<Vector2>(n);
                    for (int j = 0; j < n; j++) if (j != i) others.Add(positions[j]);
                    Vector2 rescue = FindClearSlot(feet, lastMoveDir, i, n, others);
                    actor.rb.velocity = Vector2.zero;
                    actor.rb.position = rescue;
                    actor.prevVisualPos = rescue;
                    positions[i] = rescue;
                    continue;
                }

                int assigned = slotOrder[i];
                Vector2 target = new Vector2(slotX[assigned], slotY[assigned]);
                actor.lastTarget = target;

                Vector2 vel = Vector2.zero;
                Vector2 toTarget = target - pos;
                float targetErr = toTarget.magnitude;
                if (targetErr > .10f)
                {
                    float speed = Mathf.Min(6.4f, Mathf.Lerp(1.6f, 6.4f, Mathf.Clamp01((targetErr - .10f) / 1.1f)));
                    vel += (toTarget / targetErr) * speed;
                }

                // Pairwise separation keeps all 3 companions cleanly spaced and never stacked.
                for (int j = 0; j < actors.Count; j++)
                {
                    if (j == i) continue;
                    Vector2 diff = pos - positions[j];
                    float d = diff.magnitude;
                    if (d < MinSeparation)
                    {
                        Vector2 pushDir = d > .001f ? diff / d : new Vector2(i < j ? -1f : 1f, i == 1 ? .5f : -.5f).normalized;
                        float strength = (MinSeparation - d) / MinSeparation;
                        vel += pushDir * (4.6f * strength + .85f);
                    }
                }

                // Keep comfortable clearance behind the hero and sidestep when hero walks toward us.
                Vector2 fromHero = pos - feet;
                bool heroPushingIntoUs = false;
                if (distToHero < .88f)
                {
                    Vector2 away = distToHero > .001f ? fromHero / distToHero : -lastMoveDir;
                    float strength = (.88f - distToHero) / .88f;
                    vel += away * (4.2f * strength + .6f);
                }
                if (moveIntent.sqrMagnitude > .04f && distToHero < 1.35f)
                {
                    Vector2 mDir = moveIntent.normalized;
                    Vector2 toMe = distToHero > .001f ? fromHero / distToHero : mDir;
                    float alignment = Vector2.Dot(mDir, toMe);
                    bool touchingHero = playerCollider && actor.collider &&
                        (Physics2D.Distance(playerCollider, actor.collider).isOverlapped ||
                         Physics2D.Distance(playerCollider, actor.collider).distance < .08f);
                    if (alignment > .20f || touchingHero)
                    {
                        Vector2 perp = new Vector2(-mDir.y, mDir.x);
                        float cross = mDir.x * fromHero.y - mDir.y * fromHero.x;
                        float side = Mathf.Abs(cross) > .05f ? Mathf.Sign(cross) : ((i & 1) == 0 ? 1f : -1f);
                        vel += (perp * side * 3.8f + toMe * 1.4f);
                        if ((touchingHero && alignment > .10f) || (distToHero < .96f && alignment > .40f))
                            heroPushingIntoUs = true;
                    }
                }

                // Narrow-corridor anti-deadlock: remain solid normally, yield briefly only during roll
                // or if the hero pushes directly into a wedged follower in a 1-tile hallway.
                if (heroPushingIntoUs) actor.yieldTimer += dt;
                else actor.yieldTimer = Mathf.Max(0, actor.yieldTimer - dt * 2f);

                bool wantIgnore = heroRolling || actor.yieldTimer > .10f;
                if (wantIgnore) SetPlayerIgnored(actor, true);
                else if (actor.playerIgnored && distToHero > .78f) SetPlayerIgnored(actor, false);

                // Stop cleanly inside dead-zone when uncrowded.
                if (vel.sqrMagnitude < .04f) actor.rb.velocity = Vector2.zero;
                else actor.rb.velocity = Vector2.ClampMagnitude(vel, 6.8f);
            }
        }

        void LateUpdate()
        {
            if (!player || actors.Count == 0 || Time.timeScale <= 0) return;
            Vector2 feet = HeroFeet;
            int playerOrder = playerSprite ? playerSprite.sortingOrder : 0;
            int layerId = playerSprite ? playerSprite.sortingLayerID : 0;

            for (int i = 0; i < actors.Count; i++)
            {
                var actor = actors[i];
                Vector2 cur = actor.root.position;
                Vector2 moved = cur - actor.prevVisualPos;
                float moveLen = moved.magnitude;
                actor.prevVisualPos = cur;

                if (moveLen > .002f)
                    actor.gait.Advance(moved.x, moved.y, moveLen, Time.time);
                else
                {
                    actor.gait.Advance(0, 0, 0, Time.time);
                    if (!actor.gait.Walking && Vector2.Distance(cur, actor.lastTarget) < .35f && lastMoveDir.sqrMagnitude > .01f)
                        actor.gait.SetFacing(lastMoveDir.x, lastMoveDir.y);
                }

                if (actor.frames.Length >= 9)
                {
                    actor.body.sprite = actor.frames[actor.gait.Frame];
                    actor.body.flipX = actor.gait.FlipX;
                }
                else
                {
                    actor.body.sprite = actor.frames[0];
                    actor.body.flipX = moved.x < -.001f;
                }

                int order = cur.y > feet.y ? playerOrder - 1 : playerOrder + 1;
                actor.body.sortingLayerID = layerId;
                actor.body.sortingOrder = order;
                actor.shadow.sortingLayerID = layerId;
                actor.shadow.sortingOrder = order - 1;
            }
        }

        float TrailLength()
        {
            float total = 0;
            for (int i = trail.Count - 1; i > 0; i--)
                total += Vector2.Distance(trail[i], trail[i - 1]);
            return total;
        }

        Vector2 SampleTrail(float distanceBack)
        {
            if (trail.Count == 0) return HeroFeet;
            float walked = 0;
            for (int i = trail.Count - 1; i > 0; i--)
            {
                Vector2 a = trail[i];
                Vector2 b = trail[i - 1];
                float seg = Vector2.Distance(a, b);
                if (walked + seg >= distanceBack && seg > .0001f)
                {
                    float t = (distanceBack - walked) / seg;
                    return Vector2.Lerp(a, b, t);
                }
                walked += seg;
            }
            return trail[0];
        }
    }
}
