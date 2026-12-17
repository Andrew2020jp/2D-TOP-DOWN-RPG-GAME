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
    // Run after PlayerController.FixedUpdate so trail and velocity stay in exact lockstep with hero & camera.
    [DefaultExecutionOrder(20)]
    public sealed partial class HarborParty : MonoBehaviour
    {
        static readonly Sprite[][] SheetCache = new Sprite[HarborCompanions.Count][];
        static readonly Sprite[][] AttackCache = new Sprite[HarborCompanions.Count][];
        // TravelerSkin places the hero's transform 0.44 units above the boot sole.
        const float HeroFootOffset = .44f;
        const float BodyRadius = CompanionSpacing.BodyRadius;
        const float MinSeparation = CompanionSpacing.MinSeparation;
        const float HeroClearance = CompanionSpacing.HeroClearance;
        static readonly float[] SpawnRadii = { CompanionSpacing.LeadGap, 2.4f, 3.05f, 4.1f, 1.45f, 1.02f };

        enum CombatState { None, Windup, Active, Recover }

        sealed class Actor
        {
            public readonly int id;
            public readonly Transform root;
            public readonly Rigidbody2D rb;
            public readonly CircleCollider2D collider;
            public readonly SpriteRenderer body;
            public readonly SpriteRenderer shadow;
            public readonly Sprite[] frames;
            public readonly Sprite[] attackFrames;
            public bool grounded;
            public CompanionGait gait;
            public CompanionMotion motion;
            public Vector2 previousFeet;
            public Vector2 travelVelocity;
            public Vector2 anchorSlot;
            public Vector2? battleSlot;
            public float passingSide;
            public float yieldTimer;
            public bool playerIgnored;
            public CombatState combatState;
            public float stateTimer;
            public bool secondary;
            public Vector2 combatDir = Vector2.right;
            public Component combatTarget, focus;
            public SpriteRenderer healthBar, healthFill;
            public float hurtUntil, passiveReady, braceUntil, stillSince;
            public bool covering;
            public Vector2 castPoint;

            public Actor(int id, Transform root, Rigidbody2D rb, CircleCollider2D collider,
                SpriteRenderer body, SpriteRenderer shadow, Sprite[] frames, Sprite[] attackFrames, Vector2 startPos)
            {
                this.id = id;
                this.root = root;
                this.rb = rb;
                this.collider = collider;
                this.body = body;
                this.shadow = shadow;
                this.frames = frames;
                this.attackFrames = attackFrames;
                previousFeet = startPos;
                anchorSlot = startPos;
            }
        }

        // Roster timers survive rebuilding the formation when a companion rests.
        readonly float[,] readyAt = new float[HarborCompanions.Count, 2];
        readonly List<Actor> actors = new List<Actor>();
        readonly List<Vector2> trail = new List<Vector2>(160);
        readonly HashSet<Collider2D> ignoredHostiles = new HashSet<Collider2D>();
        readonly Collider2D[] probeHits = new Collider2D[24];
        readonly float[] fanX = new float[HarborCompanions.Count];
        readonly float[] fanY = new float[HarborCompanions.Count];
        readonly Vector2[] positions = new Vector2[HarborCompanions.Count];
        readonly float[] posX = new float[HarborCompanions.Count];
        readonly float[] posY = new float[HarborCompanions.Count];
        readonly float[] slotX = new float[HarborCompanions.Count];
        readonly float[] slotY = new float[HarborCompanions.Count];
        readonly int[] slotOrder = new int[HarborCompanions.Count];
        bool rollPassThrough;

        Transform player;
        PlayerController playerController;
        Rigidbody2D playerBody;
        SpriteRenderer playerSprite;
        Collider2D playerCollider;
        Material sharedSpriteMat;
        AudioSource sound;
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

        internal static Sprite AttackPose(Sprite[] frames, int phase, float progress)
        {
            int index = frames.Length >= 6 ? phase * 2 + (progress >= .5f ? 1 : 0) : phase;
            return frames[index];
        }

        internal static Sprite AttackPose(Sprite[] frames, float progress)
        {
            float time = Mathf.Clamp01(progress) * 3;
            int phase = Mathf.Min(2, (int)time);
            return AttackPose(frames, phase, time - phase);
        }

        internal static Sprite[] LoadAttackFrames(int id)
        {
            if ((uint)id >= HarborCompanions.Count) return null;
            if (AttackCache[id] != null && AttackCache[id].Length >= 3 && AttackCache[id][0])
                return AttackCache[id];
            string key = HarborCompanions.All[id].key + "Attack";
            var loaded = Resources.LoadAll<Sprite>("Companions/" + key);
            if (loaded != null && loaded.Length >= 3)
            {
                Array.Sort(loaded, (a, b) => string.CompareOrdinal(a.name, b.name));
                var sheet = Resources.LoadAll<Sprite>("Companions/AttackPoses");
                string prefix = HarborCompanions.All[id].key + "Pose_";
                var a = Array.Find(sheet, frame => frame.name == prefix + "0");
                var b = Array.Find(sheet, frame => frame.name == prefix + "1");
                var c = Array.Find(sheet, frame => frame.name == prefix + "2");
                // Two poses per phase. Keep the original contact and recovery art.
                if (!a || !b || !c) return AttackCache[id] = loaded;
                if (id == HarborCompanions.Kael)
                    return AttackCache[id] = new[] { loaded[0], a, loaded[1], b, c, loaded[2] };
                if (id == HarborCompanions.Luna)
                    return AttackCache[id] = new[] { loaded[0], a, b, loaded[1], c, loaded[2] };
                return AttackCache[id] = new[] { a, loaded[0], b, c, loaded[1], loaded[2] };
            }
            return AttackCache[id] = Array.Empty<Sprite>();
        }

        Vector2 HeroFeet => (playerBody ? playerBody.position : (Vector2)player.position) + Vector2.down * HeroFootOffset;

        internal void Bind(Transform hero, Vector2 entryDirection)
        {
            HarborGame.Instance.Progress.EndGuest();
            safeSince = Time.time;
            // Leave the walk-in lane ahead of the traveler open, including westbound gates.
            if (entryDirection != Vector2.zero) lastMoveDir = entryDirection.normalized;
            player = hero;
            playerController = hero ? hero.GetComponent<PlayerController>() : null;
            playerBody = hero ? hero.GetComponent<Rigidbody2D>() : null;
            playerSprite = hero ? hero.GetComponent<SpriteRenderer>() : null;
            playerCollider = null;
            if (hero)
            {
                foreach (var c in hero.GetComponents<Collider2D>())
                    if (!c.isTrigger) { playerCollider = c; break; }
            }
            if (!sound)
            {
                sound = gameObject.AddComponent<AudioSource>();
                sound.playOnAwake = false;
            }
            sharedSpriteMat = playerSprite && playerSprite.sharedMaterial ? playerSprite.sharedMaterial : BossArt.SpriteMat;
            ResetMood();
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
            nextFormation = 0;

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
                if (!progress.Following(id) && !progress.Guest(id)) continue;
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
                // Match the hero's interpolation mode (None) so followers move in exact
                // lockstep with the player & camera and never smear/ghost while walking.
                rb.interpolation = playerBody ? playerBody.interpolation : RigidbodyInterpolation2D.None;
                rb.position = spawnPos;

                var col = go.AddComponent<CircleCollider2D>();
                col.radius = BodyRadius;
                col.offset = new Vector2(0, BodyRadius);
                col.isTrigger = false;

                var marker = go.AddComponent<HarborCompanionBody>();
                marker.companionId = id;
                marker.following = true;

                // Keep breathing and footfall animation off the physics body and its shadow.
                var visual = new GameObject("Pose") { layer = go.layer };
                visual.transform.SetParent(go.transform, false);
                var body = visual.AddComponent<SpriteRenderer>();
                body.sprite = frames[0];
                body.sortingLayerID = layerId;
                body.sortingOrder = baseOrder - 1;
                if (sharedSpriteMat) body.sharedMaterial = sharedSpriteMat;

                var shadow = BossArt.NewSprite(go.transform, "Shadow", BossArt.Ellipse,
                    new Color(.07f, .04f, .16f, .46f), baseOrder - 2);
                shadow.sortingLayerID = layerId;
                shadow.transform.localPosition = new Vector3(0, -.02f, 0);
                shadow.transform.localScale = new Vector3(.76f, .21f, 1);

                var attackFrames = LoadAttackFrames(id);
                var actor = new Actor(id, go.transform, rb, col, body, shadow, frames, attackFrames, spawnPos);
                actor.stillSince = Time.time;
                actor.motion = new CompanionMotion(progress.CompanionHp(id));
                actor.gait.SetFacing(HeroFeet.x - spawnPos.x, HeroFeet.y - spawnPos.y);
                slotOrder[actors.Count] = actors.Count;
                AddHealthBar(actor);
                actors.Add(actor);
                if (progress.CompanionHp(id)==0) SetDown(actor,true);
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

        // A fallen follower stays where aid can reach them. The body remains
        // in the world, but cannot be pushed or pin the hero in a narrow doorway.
        void SetDown(Actor actor, bool down)
        {
            if (actor.grounded == down) return;
            actor.grounded = down;
            actor.rb.velocity = Vector2.zero;
            actor.rb.constraints = down ? RigidbodyConstraints2D.FreezeAll : RigidbodyConstraints2D.FreezeRotation;
            actor.previousFeet = actor.rb.position;
            actor.travelVelocity = Vector2.zero;
            actor.gait = default;
            actor.covering = false;
            actor.braceUntil = actor.yieldTimer = 0;
            CancelCombat(actor);
            SetPlayerIgnored(actor, down || rollPassThrough);
        }

        internal void SnapToPlayer(bool keepFallen = false)
        {
            if (!player) return;
            ClearOrders();
            ResetMood();
            Vector2 feet = HeroFeet;
            lastPlayerFeet = feet;
            anchorFeet = feet;
            formationAnchored = true;
            trail.Clear();
            trail.Add(feet);

            var placed = new List<Vector2>(actors.Count);
            if (keepFallen)
                foreach (var member in actors)
                    if (member.grounded) placed.Add(member.rb.position);
            for (int i = 0; i < actors.Count; i++)
            {
                var actor = actors[i];
                if (keepFallen && actor.grounded) continue;
                Vector2 slot = FindClearSlot(feet, lastMoveDir, i, actors.Count, placed);
                placed.Add(slot);
                actor.rb.velocity = Vector2.zero;
                actor.rb.position = slot;
                actor.root.position = new Vector3(slot.x, slot.y, 0);
                actor.previousFeet = slot;
                actor.travelVelocity = Vector2.zero;
                actor.anchorSlot = slot;
                actor.passingSide = 0;
                actor.stillSince = Time.time;
                actor.covering = false;
                actor.braceUntil = 0;
                actor.yieldTimer = 0;
                CancelCombat(actor);
                slotOrder[i] = i;
                actor.gait = default;
                actor.gait.SetFacing(lastMoveDir.x, lastMoveDir.y);
                SetPlayerIgnored(actor, actor.grounded);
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
                // A snap repositions the whole group. Only alreadyPlaced represents
                // their new positions, including anyone staying down at the old spot.
                if (c.transform.parent == transform && c.GetComponent<HarborCompanionBody>()) continue;
                if (c.GetComponent<HarborCompanionBody>() || InlandCombat.IsWall(c, transform)) return false;
            }
            // Test the full body width and ignore moving actors just as we do in battle.
            Vector2 start = heroFeet + Vector2.up * BodyRadius;
            return InlandCombat.Sweep(start, center, BodyRadius, transform) == center;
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

            // Include exact horizontal and vertical candidates even after a diagonal approach.
            const float increment = Mathf.PI / 8f;
            float baseAngle = Mathf.Round(Mathf.Atan2(-facingDir.y, -facingDir.x) / increment) * increment;
            for (int r = 0; r < SpawnRadii.Length; r++)
            {
                float rad = SpawnRadii[r];
                for (int step = 0; step < 16; step++)
                {
                    int signed = step == 0 ? 0 : ((step & 1) == 1 ? (step + 1) / 2 : -(step / 2));
                    float a = baseAngle + signed * increment;
                    Vector2 cand = heroFeet + new Vector2(Mathf.Cos(a) * rad, Mathf.Sin(a) * rad);
                    if (IsClearSpot(cand, alreadyPlaced, heroFeet)) return cand;
                }
            }
            // In a pocket too small for the party, compress the line on this side of the wall.
            float fallbackAngle = baseAngle + (slotIndex - 1) * .55f;
            Vector2 start = heroFeet + Vector2.up * BodyRadius;
            Vector2 end = start + new Vector2(Mathf.Cos(fallbackAngle), Mathf.Sin(fallbackAngle)) * (.92f + slotIndex * .12f);
            return InlandCombat.Sweep(start, end, BodyRadius, transform) - Vector2.up * BodyRadius;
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
                SnapToPlayer(keepFallen:true);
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
            var game = HarborGame.Instance;
            var life = PlayerHealth.Instance;
            bool combatAllowed = game && !HarborGame.Blocked && !game.InMenu && (game.Area != 0 || game.World.FightingGuardian) &&
                life && !life.isDead &&
                !(game.Progress.NeedsChart && (game.SceneName == HarborGame.Home || game.SceneName == HarborPeople.Crossing));

            if (game && !HarborGame.Blocked && life && !life.isDead)
            {
                UpdateOrders(feet, heroDelta, moveIntent, dt);
                RecoverAllies(game, feet);
                CheckSurroundings(game, feet, combatAllowed);
            }
            if (combatAllowed && Time.time >= nextContact)
            {
                nextContact = Time.time + .08f;
                foreach (var member in actors)
                    if (game.Progress.FightingFit(member.id)) CheckContact(member, member.rb.position);
            }
            // Cache current physics positions and compute candidate slots once,
            // then assign via minimum-distance bijection so companions never cross paths on U-turns.
            int n = actors.Count;
            for (int i = 0; i < n; i++)
            {
                if (game) SetDown(actors[i], game.Progress.CompanionHp(actors[i].id)==0);
                positions[i] = actors[i].rb.position;
                posX[i] = positions[i].x;
                posY[i] = positions[i].y;
            }

            for (int s = 0; s < n; s++)
            {
                Vector2 pt = formationAnchored ? actors[s].anchorSlot
                    : SampleTrail(feet, CompanionSpacing.TrailDistance(s), actors[s].anchorSlot);
                slotX[s] = pt.x;
                slotY[s] = pt.y;
            }
            if (formationAnchored)
            {
                for (int i = 0; i < n; i++) slotOrder[i] = i;
            }
            else
            {
                CompanionSpacing.AssignSlots(n, posX, posY, slotX, slotY, slotOrder, changeCost: .12f);
            }

            bool fighting = combatAllowed && !regrouping;
            if (fighting) PlanBattleLine(game, feet);

            for (int i = 0; i < n; i++)
            {
                var actor = actors[i];
                if (actor.grounded) continue;
                Vector2 pos = positions[i];
                actor.covering = false;
                float distToHero = Vector2.Distance(pos, feet);

                // Rescue followers stuck far behind a corner.
                if (distToHero > 6.2f)
                {
                    var others = new List<Vector2>(n);
                    for (int j = 0; j < n; j++) if (j != i) others.Add(positions[j]);
                    Vector2 rescue = FindClearSlot(feet, lastMoveDir, i, n, others);
                    actor.rb.velocity = Vector2.zero;
                    actor.rb.position = rescue;
                    CancelCombat(actor);
                    actor.anchorSlot = rescue;
                    actor.passingSide = 0;
                    actor.previousFeet = rescue;
                    actor.travelVelocity = Vector2.zero;
                    actor.gait = default;
                    actor.gait.SetFacing(lastMoveDir.x, lastMoveDir.y);
                    positions[i] = rescue;
                    continue;
                }

                int assigned = slotOrder[i];
                Vector2 target = new Vector2(slotX[assigned], slotY[assigned]);
                // Face the motion that survived wall and body contacts, not a
                // steering request into a blocked tile. Sample once per physics step.
                Vector2 travel = pos - actor.previousFeet;
                actor.previousFeet = pos;
                actor.travelVelocity = Vector2.Lerp(actor.travelVelocity, travel / dt, 16f * dt);
                actor.gait.Follow(actor.travelVelocity.x, actor.travelVelocity.y, travel.magnitude, Time.fixedTime);

                bool overrideVelocity = false;
                Vector2 combatVel = Vector2.zero;
                bool protect = false;
                if (fighting && game.Progress.FightingFit(actor.id))
                {
                    protect = actor.id == HarborCompanions.Kael && Critical(life);
                    if (actor.battleSlot.HasValue && !protect) target = actor.battleSlot.Value;
                    StepCombat(actor, pos, feet, game.Progress.CompanionLevel(actor.id), dt, ref target, ref overrideVelocity, ref combatVel);
                    if (protect) protect = GuardHero(actor,feet,ref target);
                }
                else
                {
                    CancelCombat(actor);
                    if(life && life.isDead && game.Progress.FightingFit(actor.id))
                    {
                        var beside=feet+new Vector2(actor.id==0 ? -1 : actor.id==1 ? 0 : 1,actor.id==1 ? 1.1f : .14f);
                        if(InlandCombat.LineOfSight(pos,beside,actor.root)) target=beside;
                    }
                }

                if (!overrideVelocity && !protect && life && !life.isDead)
                {
                    // Once stopped, ignore short corrections. Never quantize an ongoing walk.
                    if (!actor.battleSlot.HasValue && !actor.focus && actor.rb.velocity.sqrMagnitude < .0025f &&
                        (target - pos).sqrMagnitude < .4f * .4f) target = pos;
                    target = PassHero(actor, pos, feet, target);
                }

                // Proportional arrival has no minimum speed: a slow stick
                // produces steady small steps instead of alternating catch-up and idle.
                Vector2 vel = overrideVelocity ? combatVel
                    : Vector2.ClampMagnitude((target - pos) * 12f, 6.4f);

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
                        vel += pushDir * (10f * strength);
                    }
                }

                // Keep comfortable clearance behind the hero and sidestep when hero walks toward us.
                Vector2 fromHero = pos - feet;
                bool heroPushingIntoUs = false;
                float clearance = protect || !life || life.isDead ? .88f : HeroClearance;
                if (distToHero < clearance)
                {
                    Vector2 away = distToHero > .001f ? fromHero / distToHero : -lastMoveDir;
                    // A shield charge or a folded trail must not shove an idle player.
                    float radialSpeed = Vector2.Dot(vel, away);
                    vel += away * Mathf.Max(0, (clearance - distToHero) * 8f - radialSpeed);
                }
                if (moveIntent.sqrMagnitude > .04f && distToHero < 1.35f)
                {
                    Vector2 mDir = moveIntent.normalized;
                    Vector2 toMe = distToHero > .001f ? fromHero / distToHero : mDir;
                    float alignment = Vector2.Dot(mDir, toMe);
                    bool touchingHero = playerCollider && actor.collider &&
                        Physics2D.Distance(playerCollider, actor.collider).distance < .08f;
                    if (alignment > .20f || touchingHero)
                    {
                        Vector2 perp = new Vector2(-mDir.y, mDir.x);
                        float cross = mDir.x * fromHero.y - mDir.y * fromHero.x;
                        float side = Mathf.Abs(cross) > .05f ? Mathf.Sign(cross) : ((i & 1) == 0 ? 1f : -1f);
                        float urgency = touchingHero ? 1f : Mathf.InverseLerp(1.35f, .92f, distToHero)
                            * Mathf.InverseLerp(.20f, .55f, alignment);
                        vel += (perp * side * 3.8f + toMe * 1.4f) * urgency;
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

                // Stop cleanly inside dead-zone when uncrowded, and smooth velocity transitions
                // to avoid 1-frame micro-oscillations at separation boundaries.
                Vector2 desiredVel = vel.sqrMagnitude < .0025f ? Vector2.zero : Vector2.ClampMagnitude(vel, 6.8f);
                actor.rb.velocity = desiredVel == Vector2.zero
                    ? Vector2.zero
                    : Vector2.MoveTowards(actor.rb.velocity, desiredVel, 52f * dt);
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
                Vector2 offset = Vector2.zero;
                if (actor.combatState != CombatState.None && actor.attackFrames != null && actor.attackFrames.Length >= 3)
                {
                    int pose = actor.combatState == CombatState.Windup ? 0 :
                        actor.combatState == CombatState.Active ? 1 : 2;
                    var timing = HarborCompanions.Combat[actor.id];
                    float duration = pose == 0 ? timing.windup : pose == 1 ? timing.active : timing.recover;
                    float part = Mathf.Clamp01(1 - actor.stateTimer / duration);
                    int slot = actor.secondary ? 1 : 0;
                    int rank = HarborGame.Instance.Progress.CompanionRank(actor.id, slot);
                    offset = CompanionSkillFx.Pose(actor.id * 3 + slot, rank, pose + part, actor.combatDir);
                    actor.body.sprite = CompanionMotion.Cast(actor.id, actor.attackFrames, rank, slot, pose + part);
                    actor.body.flipX = actor.combatDir.x < -.02f;
                }
                else if (actor.frames.Length >= 9)
                {
                    actor.body.sprite = actor.frames[actor.gait.Frame];
                    actor.body.flipX = actor.gait.FlipX;
                }
                else
                {
                    actor.body.sprite = actor.frames[0];
                    actor.body.flipX = actor.gait.FlipX;
                }

                bool guarding = actor.covering && (!actor.gait.Walking || Time.time < actor.braceUntil)
                    && actor.combatState == CombatState.None;
                if (guarding)
                {
                    actor.body.sprite = Time.time < actor.braceUntil ? CompanionMotion.Frame(actor.id,3)
                        : CompanionMotion.Rest(actor.id,2);
                    actor.body.flipX = guardDirection.x < 0;
                }
                RestPose(actor,actor.combatState != CombatState.None);
                float motion = 0;
                if (actor.combatState == CombatState.None)
                {
                    // The sprite pivot is at the sole. Let the knees take the
                    // weight on contact, then settle into a staggered idle breath.
                    motion = actor.gait.Walking
                        ? .012f * Mathf.Cos(Mathf.PI * actor.gait.StepPhase)
                        : .009f * Mathf.Sin(Time.time * (2.4f + .11f * actor.id) + actor.id * 2f);
                }
                Transform poseTransform = actor.body.transform;
                var progress = HarborGame.Instance.Progress;
                offset += actor.motion.React(actor.body, actor.id, progress.CompanionHp(actor.id),
                    progress.CompanionMaxHp(actor.id), actor.gait.Walking, guarding || actor.combatState != CombatState.None, Time.time);
                float cheer=Time.time-victoryAt;
                if(actor.id==0 && cheer>=0 && cheer<.86f && !actor.gait.Walking && progress.FightingFit(0))
                    offset.y+=.16f*Mathf.Abs(Mathf.Sin(cheer*2*Mathf.PI/.86f));
                poseTransform.localPosition = offset;
                float height = Mathf.MoveTowards(poseTransform.localScale.y, 1 + motion, .38f * Time.deltaTime);
                poseTransform.localScale = new Vector3(1, height, 1);

                int order = cur.y > feet.y ? playerOrder - 1 : playerOrder + 1;
                actor.body.sortingLayerID = layerId;
                actor.body.sortingOrder = order;
                actor.shadow.sortingLayerID = layerId;
                actor.shadow.sortingOrder = order - 1;
                DisplayHealth(actor, layerId, order);
            }
        }

        void StepCombat(Actor actor, Vector2 pos, Vector2 heroFeet, int companionLevel, float dt,
            ref Vector2 moveTarget, ref bool overrideVelocity, ref Vector2 combatVel)
        {
            var spec = HarborCompanions.Combat[actor.id];
            // Redirect an uncommitted offensive chime without spending its cooldown.
            if (actor.id == HarborCompanions.Aria && actor.secondary && actor.combatState == CombatState.Windup &&
                Critical(PlayerHealth.Instance) && Time.time >= readyAt[actor.id,0])
            {
                actor.secondary = false;
                actor.combatTarget = null;
                actor.combatDir = (heroFeet-pos).normalized;
            }
            bool healing = actor.id == HarborCompanions.Aria && !actor.secondary;
            if (actor.combatState == CombatState.Windup && !healing &&
                !HarborCompanionCombat.IsValidHostile(actor.combatTarget))
                CancelCombat(actor);
            if (actor.combatState != CombatState.None)
            {
                if(actor.combatState==CombatState.Windup && actor.stateTimer==spec.windup)
                    CompanionFlourish.Play(InlandCombat.FxRoot,actor.id,pos+Vector2.up*.48f,
                        actor.id==HarborCompanions.Luna ? actor.combatDir*.6f : actor.combatDir,
                        actor.secondary ? 1 : 0);
                actor.stateTimer -= dt;
                if (actor.combatState == CombatState.Windup)
                {
                    overrideVelocity = true;
                    combatVel = Vector2.zero;
                    if (actor.stateTimer <= 0)
                    {
                        actor.combatState = CombatState.Active;
                        actor.stateTimer = spec.active;
                        int slot = actor.secondary ? 1 : 0;
                        var progress = HarborGame.Instance.Progress;
                        int rank = progress.CompanionRank(actor.id, slot);
                        CompanionCast.Sound(actor.id * 3 + slot, rank);
                        readyAt[actor.id, slot] = Time.time + spec.active + spec.recover +
                            (actor.secondary ? HarborCompanions.SecondaryCooldown : HarborCompanions.ActionCooldown(actor.id, companionLevel));
                        if (actor.secondary && actor.id != HarborCompanions.Aria)
                        {
                            bool frost = actor.id == HarborCompanions.Luna;
                            HarborCompanionCombat.ExecutePulse(frost ? actor.castPoint : pos + Vector2.up * .25f, frost, rank);
                        }
                        else if (actor.id == HarborCompanions.Kael)
                        {
                            HarborCompanionCombat.ExecuteKaelBash(pos, actor.combatDir, companionLevel, sound, rank);
                            combatVel = actor.combatDir * 5.2f;
                        }
                        else if (actor.id == HarborCompanions.Luna)
                        {
                            HarborCompanionCombat.ExecuteLunaCast(pos, actor.combatDir, actor.combatTarget, companionLevel, sound, rank);
                        }
                        else if (actor.id == HarborCompanions.Aria)
                        {
                            HarborCompanionCombat.ExecuteAriaChime(pos, heroFeet, !actor.secondary, companionLevel, sound, rank);
                        }
                    }
                    return;
                }
                if (actor.combatState == CombatState.Active)
                {
                    overrideVelocity = true;
                    combatVel = !actor.secondary && actor.id == HarborCompanions.Kael
                        ? actor.combatDir * Mathf.Lerp(0f, 4.6f, Mathf.Clamp01(actor.stateTimer / spec.active))
                        : Vector2.zero;
                    if (actor.stateTimer <= 0)
                    {
                        actor.combatState = CombatState.Recover;
                        actor.stateTimer = spec.recover;
                    }
                    return;
                }
                // Recover in the assigned position while finishing the follow-through.
                if (actor.stateTimer <= 0)
                {
                    actor.combatState = CombatState.None;
                    actor.combatTarget = null;
                }
                return;
            }

            bool primaryReady = Time.time >= readyAt[actor.id, 0];
            bool secondaryReady = Time.time >= readyAt[actor.id, 1];
            if (!primaryReady && !secondaryReady) return;
            actor.secondary = false;
            if (actor.id != HarborCompanions.Aria && !primaryReady)
            {
                Vector2 center = pos + Vector2.up * .25f;
                float range = actor.id == HarborCompanions.Kael ? 2.2f : spec.detectRange;
                if (ChooseEnemy(actor, center, heroFeet, range, spec.detectRange + 1f, out var foe, out var point))
                {
                    actor.secondary = true;
                    actor.combatTarget = foe;
                    actor.castPoint = point;
                    actor.combatDir = (point - center).normalized;
                    actor.combatState = CombatState.Windup;
                    actor.stateTimer = spec.windup;
                    overrideVelocity = true;
                    combatVel = Vector2.zero;
                }
                return;
            }

            if (actor.id == HarborCompanions.Kael)
            {
                if (ChooseEnemy(actor, pos + Vector2.up * .25f, heroFeet,
                        spec.detectRange + 1.2f, spec.detectRange, out var target, out var targetPt))
                {
                    Vector2 delta = targetPt - (pos + Vector2.up * .25f);
                    float d = delta.magnitude;
                    if (d <= spec.engageRange)
                    {
                        actor.combatDir = d > .01f ? delta / d : lastMoveDir;
                        actor.combatTarget = target;
                        actor.combatState = CombatState.Windup;
                        actor.stateTimer = spec.windup;
                        overrideVelocity = true;
                        combatVel = Vector2.zero;
                    }
                    else if (!Critical(PlayerHealth.Instance) && target != formationEnemy)
                    {
                        // A nearer target can be visible to Kael before the next group scan.
                        moveTarget = BattleSlot(actor, heroFeet, targetPt) ?? moveTarget;
                    }
                }
            }
            else if (actor.id == HarborCompanions.Luna)
            {
                if (ChooseEnemy(actor, pos + Vector2.up * .30f, heroFeet,
                        spec.detectRange, spec.detectRange + 1.0f, out var target, out var targetPt))
                {
                    Vector2 delta = targetPt - (pos + Vector2.up * .30f);
                    actor.combatDir = delta.sqrMagnitude > .001f ? delta.normalized : lastMoveDir;
                    actor.combatTarget = target;
                    actor.combatState = CombatState.Windup;
                    actor.stateTimer = spec.windup;
                    overrideVelocity = true;
                    combatVel = Vector2.zero;
                }
            }
            else if (actor.id == HarborCompanions.Aria)
            {
                var life = PlayerHealth.Instance;
                var game = HarborGame.Instance;
                bool needHeal = life && !life.isDead && life.Life < life.MaxLife;
                Actor patient = primaryReady && !needHeal ? WoundedAlly() : null;
                if (primaryReady && (needHeal || patient != null))
                {
                    Vector2 toHero = (patient != null ? patient.rb.position : heroFeet) - pos;
                    actor.combatDir = toHero.sqrMagnitude > .01f ? toHero.normalized : lastMoveDir;
                    actor.combatState = CombatState.Windup;
                    actor.stateTimer = spec.windup;
                    overrideVelocity = true;
                    combatVel = Vector2.zero;
                }
                else if (secondaryReady && ChooseEnemy(actor, pos + Vector2.up * .25f, heroFeet,
                             spec.detectRange, spec.detectRange, out var target, out var targetPt))
                {
                    bool needMana = game && game.Mana < game.Growth.MaxMana - 1f;
                    bool foeClose = Vector2.Distance(targetPt, pos) < 2.25f;
                    if ((needMana || foeClose) && !(Critical(life) && readyAt[actor.id,0]-Time.time < .6f))
                    {
                        Vector2 delta = targetPt - pos;
                        actor.combatDir = delta.sqrMagnitude > .01f ? delta.normalized : lastMoveDir;
                        actor.secondary = true;
                        actor.combatTarget = target;
                        actor.combatState = CombatState.Windup;
                        actor.stateTimer = spec.windup;
                        overrideVelocity = true;
                        combatVel = Vector2.zero;
                    }
                }
            }
        }

        // The newest partial segment must participate every tick even when
        // the hero hasn't walked far enough to store another permanent point.
        Vector2 SampleTrail(Vector2 tip, float distanceBack, Vector2 initialSlot)
        {
            float remaining = distanceBack;
            for (int i = trail.Count - 1; i >= 0; i--)
            {
                Vector2 point = trail[i];
                float length = Vector2.Distance(tip, point);
                if (length >= remaining && length > 0)
                    return Vector2.Lerp(tip, point, remaining / length);
                remaining -= length;
                tip = point;
            }
            // Until there is enough history, feed the original formation into
            // the trail progressively, without rotating it around each new turn.
            return Vector2.Lerp(tip, initialSlot, remaining / distanceBack);
        }
    }
}
