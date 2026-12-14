using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Cinderport
{
    // Renders recruited companions following the player with 4-directional walk cycles.
    // Followers have no colliders so they never block narrow corridors or take hits.
    public sealed class HarborParty : MonoBehaviour
    {
        static readonly int[] WalkCycle = { 0, 1, 0, 2 };
        static readonly Sprite[][] SheetCache = new Sprite[HarborCompanions.Count][];

        readonly struct Actor
        {
            public readonly int id;
            public readonly Transform root;
            public readonly SpriteRenderer body;
            public readonly SpriteRenderer shadow;
            public readonly Sprite[] frames;

            public Actor(int id, Transform root, SpriteRenderer body, SpriteRenderer shadow, Sprite[] frames)
            {
                this.id = id;
                this.root = root;
                this.body = body;
                this.shadow = shadow;
                this.frames = frames;
            }
        }

        readonly List<Actor> actors = new List<Actor>();
        readonly TravelerGait[] gaits = new TravelerGait[HarborCompanions.Count];
        readonly List<Vector2> trail = new List<Vector2>(64);
        Transform player;
        SpriteRenderer playerSprite;
        Vector2 lastPlayerPos;
        bool initialized;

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

        internal void Bind(Transform hero)
        {
            player = hero;
            playerSprite = hero ? hero.GetComponent<SpriteRenderer>() : null;
            Refresh();
        }

        internal void SnapToPlayer()
        {
            if (!player) return;
            Vector2 p = player.position;
            lastPlayerPos = p;
            trail.Clear();
            trail.Add(p);
            for (int i = 0; i < actors.Count; i++)
            {
                var offset = new Vector2(-(i + 1) * .85f, (i % 2 == 0 ? -.18f : .18f));
                Vector2 pos = p + offset;
                actors[i].root.position = new Vector3(pos.x, pos.y, 0);
                gaits[actors[i].id] = default;
            }
        }

        internal void Refresh()
        {
            for (int i = 0; i < actors.Count; i++)
                if (actors[i].root) Destroy(actors[i].root.gameObject);
            actors.Clear();

            var game = HarborGame.Instance;
            if (!game || !player) return;
            var progress = game.Progress;
            int baseOrder = playerSprite ? playerSprite.sortingOrder : 0;
            int layerId = playerSprite ? playerSprite.sortingLayerID : 0;

            for (int id = 0; id < HarborCompanions.Count; id++)
            {
                if (!progress.Following(id)) continue;
                var frames = LoadFrames(id);
                if (frames == null || frames.Length == 0 || !frames[0]) continue;
                var profile = HarborCompanions.All[id];
                var go = new GameObject("Follower " + profile.key);
                go.transform.SetParent(transform, false);
                var body = go.AddComponent<SpriteRenderer>();
                body.sprite = frames[0];
                body.sortingLayerID = layerId;
                body.sortingOrder = baseOrder - 1;
                if (BossArt.SpriteMat) body.sharedMaterial = BossArt.SpriteMat;
                var shadow = BossArt.NewSprite(go.transform, "Shadow", BossArt.Ellipse,
                    new Color(.07f, .04f, .16f, .46f), baseOrder - 2);
                shadow.sortingLayerID = layerId;
                shadow.transform.localPosition = new Vector3(0, -.04f, 0);
                shadow.transform.localScale = new Vector3(.82f, .22f, 1);
                actors.Add(new Actor(id, go.transform, body, shadow, frames));
            }
            initialized = false;
            SnapToPlayer();
            initialized = true;
        }

        void LateUpdate()
        {
            if (!player || actors.Count == 0 || Time.timeScale <= 0) return;
            Vector2 p = player.position;
            if (!initialized || Vector2.Distance(p, lastPlayerPos) > 3.5f)
            {
                SnapToPlayer();
                initialized = true;
                return;
            }

            if (trail.Count == 0 || Vector2.Distance(p, trail[trail.Count - 1]) >= .12f)
            {
                trail.Add(p);
                if (trail.Count > 120) trail.RemoveAt(0);
            }
            lastPlayerPos = p;

            int playerOrder = playerSprite ? playerSprite.sortingOrder : 0;
            int layerId = playerSprite ? playerSprite.sortingLayerID : 0;
            float dt = Time.deltaTime;
            float maxStep = 6.4f * dt;

            for (int i = 0; i < actors.Count; i++)
            {
                var actor = actors[i];
                float targetDist = 1.05f * (i + 1);
                Vector2 target = SampleTrail(targetDist);
                // Slight lateral fan when multiple companions stand behind the player.
                if (actors.Count > 1)
                    target += new Vector2(0, (i - (actors.Count - 1) * .5f) * .16f);

                Vector2 current = actor.root.position;
                Vector2 diff = target - current;
                float dist = diff.magnitude;
                Vector2 moved = Vector2.zero;
                if (dist > .06f)
                {
                    float step = Mathf.Min(dist, maxStep);
                    moved = diff * (step / dist);
                    current += moved;
                    actor.root.position = new Vector3(current.x, current.y, 0);
                }

                float moveLen = moved.magnitude;
                ref var gait = ref gaits[actor.id];
                if (moveLen > .001f)
                    gait.Advance(moved.x, moved.y, moveLen, Time.time);
                else
                    gait.Advance(0, 0, 0, Time.time);

                if (actor.frames.Length >= 9)
                {
                    int row = gait.Vertical ? (gait.Up ? 2 : 0) : 1;
                    int col = gait.Walking ? WalkCycle[gait.Step % 4] : 0;
                    actor.body.sprite = actor.frames[row * 3 + col];
                    actor.body.flipX = !gait.Vertical && gait.Left;
                }
                else
                {
                    actor.body.sprite = actor.frames[0];
                    actor.body.flipX = moved.x < -.001f;
                }

                int order = current.y > p.y ? playerOrder - 1 : playerOrder + 1;
                actor.body.sortingLayerID = layerId;
                actor.body.sortingOrder = order;
                actor.shadow.sortingLayerID = layerId;
                actor.shadow.sortingOrder = order - 1;
            }
        }

        Vector2 SampleTrail(float distanceBack)
        {
            if (trail.Count == 0) return player.position;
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
