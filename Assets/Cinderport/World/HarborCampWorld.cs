using System.Collections.Generic;
using UnityEngine;

namespace Cinderport
{
    // Scene-local controller for Chapter 1 camp world story sites, combat-safety checks,
    // cooked meal buff ticking, and companion relic passive boosts.
    public sealed class HarborCampWorld : MonoBehaviour
    {
        static readonly Collider2D[] ScanHits = new Collider2D[48];
        static readonly Color[] CompanionColors = {
            new Color(1f, .76f, .34f),
            new Color(.42f, .92f, 1f),
            new Color(.46f, .96f, .72f)
        };
        static readonly int[] CompanionIcons = { 0, 4, 1 };

        static HarborCampWorld active;
        static float lastHurtAt = -99f;
        internal static bool RecentlyHurt => Time.time - lastHurtAt < 3.5f;

        sealed class Marker
        {
            public int compId, stage;
            public string prompt;
            public Vector2 point;
            public GameObject root;
            public SpriteRenderer halo, ring, gem;
        }

        readonly List<Marker> markers = new List<Marker>();
        string currentScene;
        int currentZone;
        int lastLife = -1;
        float mendTimer;
        const int StoryPoint = 580;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            HarborGame.OnSceneReady -= OnSceneReady;
            HarborGame.OnSceneReady += OnSceneReady;
        }

        static void OnSceneReady(string sceneName, int zone)
        {
            if (active) Destroy(active.gameObject);
            var go = new GameObject("Harbor Camp World");
            active = go.AddComponent<HarborCampWorld>();
            active.Bind(sceneName, zone);
        }

        internal static void RefreshCurrentMarkers()
        {
            if (active) active.RebuildMarkers();
        }

        internal static bool CanMakeCamp(out string reason)
        {
            reason = null;
            var game = HarborGame.Instance;
            var life = PlayerHealth.Instance;
            if (!game || !life || life.isDead || game.Busy || game.InMenu)
            {
                reason = "Cannot make camp right now.";
                return false;
            }
            if (game.InArena || HarborPlaces.IsBoss(game.SceneName) ||
                (game.ActiveInlandBoss != null && !game.ActiveInlandBoss.IsDefeated))
            {
                reason = "Cannot make camp inside a boss arena.";
                return false;
            }
            if (game.World && game.World.Inside && game.World.IsSheltered)
            {
                reason = "Step outside before pitching camp.";
                return false;
            }
            if (RecentlyHurt)
            {
                reason = "Wait until combat settles before making camp.";
                return false;
            }
            if (PlayerController.Instance)
            {
                Vector2 pos = PlayerController.Instance.transform.position;
                // Only the immediate clearing needs to be safe at a designated fire.
                int n = Physics2D.OverlapCircleNonAlloc(pos, 3.25f, ScanHits);
                for (int i = 0; i < n; i++)
                {
                    var col = ScanHits[i];
                    if (!col || !col.enabled) continue;
                    var target = ArmoryStrike.Target(col);
                    if (HarborCompanionCombat.IsValidHostile(target))
                    {
                        reason = "Hostile creatures are nearby. Clear the area first.";
                        return false;
                    }
                    var ai = col.GetComponentInParent<EnemyAI>();
                    if (ai && ai.isActiveAndEnabled && ai.gameObject.activeInHierarchy)
                    {
                        var eh = ai.GetComponent<EnemyHealth>();
                        if (!eh || (!eh.Defeated && eh.CurrentHealth > 0 && eh.StartingHealth != int.MinValue))
                        {
                            reason = "Hostile creatures are nearby. Clear the area first.";
                            return false;
                        }
                    }
                }
            }
            return true;
        }

        void Bind(string sceneName, int zone)
        {
            currentScene = sceneName;
            currentZone = zone;
            lastLife = PlayerHealth.Instance ? PlayerHealth.Instance.Life : -1;
            RebuildMarkers();
        }

        void OnDestroy()
        {
            if (active == this) active = null;
        }

        // Use the same nearest-object selection, gamepad hints and input lock as
        // residents. A nearby harvestable or waylight cannot steal the entire site.
        internal static void CheckSite(Vector2 here,ref float best,ref int nearest)
        {
            if (!active) return;
            foreach (var marker in active.markers)
            {
                float distance = Vector2.Distance(here,marker.point);
                if (distance >= best) continue;
                best=distance;
                nearest=StoryPoint+marker.compId;
            }
        }

        internal static bool IsSite(int id) => (uint)(id-StoryPoint)<HarborCompanions.Count;
        static Marker Site(int id) => active ? active.markers.Find(m=>m.compId==id-StoryPoint) : null;
        internal static string SiteLabel(int id) => Site(id)?.prompt ?? "Investigate";
        internal static void Visit(int id)
        {
            var m=Site(id);
            if (m==null || HarborGame.Instance.Progress.CompanionStory(m.compId)!=m.stage) return;
            HarborGame.Instance.Interface.ShowCampStoryStep(m.compId,m.stage,active.RebuildMarkers);
        }

        void ClearMarkers()
        {
            for (int i = 0; i < markers.Count; i++)
                if (markers[i].root) Destroy(markers[i].root);
            markers.Clear();
        }

        void RebuildMarkers()
        {
            ClearMarkers();
            var game = HarborGame.Instance;
            if (!game || string.IsNullOrEmpty(currentScene)) return;
            var p = game.Progress;
            int baseOrder = currentZone < 0 ? 2 : -4;

            for (int id = 0; id < HarborCompanions.Count; id++)
            {
                if (!HarborCamp.HasWorldStep(p, id, out var step)) continue;
                if (step.scene != currentScene) continue;

                var root = new GameObject("Story Marker " + step.markerName);
                root.transform.SetParent(transform, false);
                root.transform.position = new Vector3(step.x, step.y, 0f);

                Color tint = CompanionColors[id];
                var shade = BossArt.NewSprite(root.transform, "Shadow", BossArt.Ellipse, new Color(.06f, .04f, .14f, .48f), baseOrder - 2);
                shade.transform.localScale = new Vector3(.92f, .28f, 1f);

                var halo = BossArt.NewSprite(root.transform, "Halo", BossArt.SoftDisc, new Color(tint.r, tint.g, tint.b, .38f), baseOrder - 1);
                halo.transform.localPosition = new Vector3(0f, .18f, 0f);
                halo.transform.localScale = new Vector3(1.9f, 1.15f, 1f);

                var ring = BossArt.NewSprite(root.transform, "Ring", BossArt.Ring, new Color(tint.r, tint.g, tint.b, .85f), baseOrder);
                ring.transform.localPosition = new Vector3(0f, .14f, 0f);
                ring.transform.localScale = new Vector3(1.15f, .52f, 1f);

                var icon = HarborArt.Place(root.transform, "Icon", HarborArt.Supply(CompanionIcons[id]), new Vector2(0f, .06f), .74f, baseOrder + 1);
                icon.color = Color.Lerp(Color.white, tint, .22f);

                var gem = BossArt.NewSprite(root.transform, "Beacon", BossArt.Square, tint, baseOrder + 2);
                gem.transform.localPosition = new Vector3(0f, 1.05f, 0f);
                gem.transform.localScale = Vector3.one * .18f;
                gem.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);

                markers.Add(new Marker
                {
                    compId = id,
                    stage = p.CompanionStory(id),
                    prompt = HarborCompanions.All[id].name + ": " + step.promptLabel,
                    point = new Vector2(step.x, step.y),
                    root = root,
                    halo = halo,
                    ring = ring,
                    gem = gem
                });
            }
        }

        void Update()
        {
            var game = HarborGame.Instance;
            var life = PlayerHealth.Instance;
            if (!game || !life) return;
            if (lastLife >= 0 && life.Life < lastLife) lastHurtAt = Time.time;
            lastLife = life.Life;

            if (!HarborGame.Blocked && !life.isDead)
            {
                float dt = Time.deltaTime;
                var p = game.Progress;
                p.TickCampMeal(dt);

                if (p.CampMealGentleMend && life.Life < life.MaxLife)
                {
                    mendTimer += dt;
                    if (mendTimer >= 24f)
                    {
                        mendTimer = 0f;
                        life.HealPlayer();
                        if (PlayerController.Instance)
                        {
                            Vector2 at = (Vector2)PlayerController.Instance.transform.position + Vector2.up * .25f;
                            BossArt.Burst(InlandCombat.FxRoot, at, new Color(.58f, 1f, .76f), Color.white,
                                5, .4f, 1.2f, .04f, .07f, .3f, order: 12);
                        }
                    }
                }
                else mendTimer = 0f;
            }

            UpdateMarkers(game);
        }

        void UpdateMarkers(HarborGame game)
        {
            float pulse = .5f + .5f * Mathf.Sin(Time.time * 3.4f);
            bool inside = game.World && game.World.Inside;

            for (int i = 0; i < markers.Count; i++)
            {
                var m = markers[i];
                if (!m.root) continue;
                bool visible = !(currentZone == 0 && inside);
                if (m.root.activeSelf != visible) m.root.SetActive(visible);
                if (!visible) continue;

                if (m.halo)
                {
                    Color c = m.halo.color;
                    c.a = .24f + .26f * pulse;
                    m.halo.color = c;
                }
                if (m.ring)
                    m.ring.transform.localScale = new Vector3(1.1f + .16f * pulse, .5f + .08f * pulse, 1f);
                if (m.gem)
                    m.gem.transform.localPosition = new Vector3(0f, 1.02f + .12f * pulse, 0f);

            }
        }
    }
}
