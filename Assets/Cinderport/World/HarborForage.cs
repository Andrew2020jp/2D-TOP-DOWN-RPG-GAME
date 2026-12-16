using System.Collections.Generic;
using UnityEngine;

namespace Cinderport
{
    // Gathering nodes on the original maps and the harbor routes. Each node has a
    // fixed id (its index in Patches) so the regrowth clock in SupplyPack stays
    // valid across scenes and saves. Ready nodes carry a solid footprint collider
    // that clears on harvest and waits for the spot to empty before regrowing.
    public sealed partial class HarborWorld
    {
        public const int GatherBase = 100;
        internal static bool IsGather(int action) => action >= GatherBase && action < GatherBase + Patches.Length;
        internal static readonly string[] SupplyNames = { "Wood", "Herbs", "Ore" };
        static readonly float[] RegrowSeconds = { 40f, 50f, 65f };
        static readonly float[] BodyScale = { 1f, .82f, .88f };
        static readonly float[] FootprintLift = { .26f, .22f, .24f };
        static readonly Color[] SupplyTint = {
            new Color(.86f,.6f,.32f), new Color(.5f,.96f,.44f), new Color(.68f,.82f,1f)
        };
        const float Reach = 1.62f, Lift = .32f, PluckTime = .22f, PopTime = .42f, FlyTime = .5f;
        const int FirstGatherXp = 4;

        readonly struct Patch
        {
            internal readonly int kind;
            internal readonly string scene;
            internal readonly Vector2 point;
            internal Patch(string scene, int kind, float x, float y)
            {
                this.scene = scene; this.kind = kind; point = new Vector2(x, y);
            }
        }

        // Spots were checked against the walkable survey of each map and kept at least
        // ~1.8 units from residents, chests, ferry signs and gates.
        static readonly Patch[] Patches = {
            // Lantern Wood. Hero starts near (-1.88,-0.66).
            new Patch(HarborGame.Home, 0, -.55f, -.25f),   // 0  first wood, 1.4 from spawn
            new Patch(HarborGame.Home, 0, 2.6f, -1.4f),    // 1
            new Patch(HarborGame.Home, 0, -3.9f, 2.6f),    // 2  on the way to Orin
            new Patch(HarborGame.Home, 1, .9f, -2.4f),     // 3
            new Patch(HarborGame.Home, 1, 2.9f, 2f),       // 4
            new Patch(HarborGame.Home, 2, 7.6f, -5.6f),    // 5
            // Eastwatch: ore between the west entry and Nessa.
            new Patch(HarborPeople.Crossing, 2, -13.2f, -1.8f), // 6
            new Patch(HarborPeople.Crossing, 2, -12.3f, 2.8f),  // 7
            new Patch(HarborPeople.Crossing, 2, -7.6f, -2.1f),  // 8
            new Patch(HarborPeople.Crossing, 1, -3.4f, 5f),     // 9
            // Old ruins.
            new Patch(HarborPeople.Ruins, 2, -7f, 2.7f),        // 10
            new Patch(HarborPeople.Ruins, 2, 10.6f, 1.4f),      // 11
            new Patch(HarborPeople.Ruins, 1, -10.9f, 2.6f),     // 12
            // Courtyard.
            new Patch(HarborPeople.Yard, 0, 7.6f, -4.2f),       // 13
            new Patch(HarborPeople.Yard, 0, 13.2f, -4.2f),      // 14
            new Patch(HarborPeople.Yard, 1, -4f, 3.6f),         // 15
            new Patch(HarborPeople.Yard, 1, 2f, -6.4f),         // 16
            // Harbor and its two routes.
            new Patch("Cinderport", 1, 24.8f, -4.8f),             // 17
            new Patch("Cinderport", 2, -32.4f, -3.4f),            // 18
            new Patch("Ashen Causeway", 2, 3.4f, -1.2f),        // 19
            new Patch("Ashen Causeway", 2, -12.6f, -1.5f),      // 20
            new Patch("Saltwind Reach", 1, -3.2f, 1f),          // 21
            new Patch("Saltwind Reach", 2, 12.6f, -1.6f),       // 22
            new Patch("Cinderport", 0, -38.05f, -25.6f),        // 23  Shipyard
            new Patch("Cinderport", 0, -33.7f, 19.4f),         // 24  Copper Orchard
            new Patch("Cinderport", 1, -25.4f, 19.4f),         // 25
            new Patch("Cinderport", 2, -3.2f, 29.4f),          // 26  High Lanterns
            new Patch("Cinderport", 0, 25.8f, 27.4f),          // 27  Windmill Hill
            new Patch("Cinderport", 1, 33.8f, 18.7f),          // 28
            new Patch("Cinderport", 2, 55.8f, -5.6f),          // 29  Tidewatch
            new Patch("Cinderport", 1, 40.75f, -26.1f)         // 30  Beacon Isle
        };

        sealed class Plot
        {
            internal int id, kind, phase; // phase 0 idle, 1 growing back, 2 being picked
            internal Vector2 at;
            internal SpriteRenderer body, glow, shade;
            internal Collider2D solid;
            internal Vector3 size;
            internal bool shown;
            internal float clock, glowLevel;
        }

        sealed class Flyer
        {
            internal SpriteRenderer sprite;
            internal Vector2 from;
            internal float age;
        }

        readonly List<Plot> plots = new List<Plot>();
        readonly List<Flyer> flyers = new List<Flyer>();
        AudioSource pouch;

        static SupplyPack Pack => HarborGame.Instance ? HarborGame.Instance.Bag : null;
        string ForageScene => area < 0 ? field : (area < Names.Length ? Names[area] : null);

        internal void BuildForage()
        {
            plots.Clear();
            string scene = ForageScene;
            if (string.IsNullOrEmpty(scene) || area == 1 || area == 2) return;
            var bag = Pack;
            bool fieldMap = area < 0;
            for (int i = 0; i < Patches.Length && i < SupplyPack.Nodes; i++)
            {
                var patch = Patches[i];
                if (patch.scene != scene) continue;
                Vector2 at = Mark("Supply " + i, patch.point.x, patch.point.y);
                var plot = new Plot { id = i, kind = patch.kind, at = at };
                plot.shade = HarborArt.Place(transform, "Supply shadow", BossArt.Ellipse, at, 1, fieldMap ? 0 : -25);
                plot.shade.transform.localScale = new Vector3(.82f, .24f, 1);
                plot.glow = HarborArt.Place(transform, "Supply glow", BossArt.SoftDisc, at + Vector2.up * .08f, 1, fieldMap ? 1 : -9);
                plot.glow.transform.localScale = new Vector3(1.7f, .8f, 1);
                plot.body = SceneArt("Supply " + i) ?? HarborArt.Place(transform, SupplyNames[patch.kind], HarborArt.Supply(patch.kind), at,
                    BodyScale[patch.kind], fieldMap ? 2 : -5);
                plot.size = plot.body.transform.localScale;
                if (fieldMap)
                {
                    plot.shade.transform.localPosition = new Vector3(at.x, at.y, .70f);
                    plot.glow.transform.localPosition = new Vector3(at.x, at.y + .08f, .64f);
                    var pos = plot.body.transform.position;
                    plot.body.transform.position = new Vector3(pos.x, pos.y, .58f);
                }
                var blocker = new GameObject("Supply block " + i) { layer = gameObject.layer };
                blocker.transform.SetParent(transform, false);
                blocker.transform.position = new Vector3(at.x, at.y, 0);
                // A ready node blocks exactly where it is drawn at rest. The
                // outline lives on its own body, so a pluck animation never
                // moves it into the hero.
                var outline = SpriteContour.Solid(plot.body);
                outline.transform.SetParent(blocker.transform, true);
                plot.solid = outline;
                plot.shown = bag != null && bag.Ready(i);
                Show(plot, plot.shown);
                plots.Add(plot);
            }
            if (plots.Count > 0 && !pouch)
            {
                pouch = gameObject.AddComponent<AudioSource>();
                pouch.playOnAwake = false;
            }
        }

        void Show(Plot plot, bool visible)
        {
            plot.body.enabled = plot.glow.enabled = visible;
            if (plot.solid) plot.solid.enabled = visible;
            plot.body.transform.localScale = plot.size;
            plot.body.transform.localRotation = Quaternion.identity;
            plot.body.color = Color.white;
            plot.shade.color = new Color(.07f, .04f, .16f, visible ? .45f : .16f);
            plot.phase = 0;
            plot.clock = 0;
        }

        internal void UpdateForage(ref float best, ref int nearest)
        {
            if (plots.Count == 0 && flyers.Count == 0) return;
            var bag = Pack;
            float dt = Time.deltaTime, now = Time.time;
            Vector2 hero = player ? (Vector2)player.position : Spawn;
            int chosen = -1;
            float pick = Reach;
            foreach (var plot in plots)
            {
                bool ready = bag != null && bag.Ready(plot.id);
                if (plot.phase != 2)
                {
                    if (ready && !plot.shown) { if (!Occupied(plot)) Grow(plot); }
                    else if (!ready && plot.shown) { plot.shown = false; Show(plot, false); }
                }
                if (area < 0 && plot.shown)
                {
                    float split = plot.at.y + FootprintLift[plot.kind];
                    bool front = hero.y < split;
                    plot.body.sortingOrder = front ? 0 : 2;
                    plot.glow.sortingOrder = front ? 0 : 1;
                }
                Animate(plot, dt, now);
                if (!ready || !plot.shown || plot.phase == 2) continue;
                float d = Vector2.Distance(hero, plot.at + Vector2.up * Lift);
                if (d < pick) { pick = d; chosen = plot.id; }
            }
            if (chosen >= 0)
            {
                // A ready node in reach beats signs, gates and chests, but never a
                // person who is standing closer than it.
                bool person = HarborPeople.Local(nearest) || (area == 0 && nearest >= 0 && nearest < 4);
                // A letter hand-off is explicit. A freshly regrown branch beside
                // Linn must not steal the action while the player faces her.
                bool delivering = HarborPeople.Local(nearest) && best <= 1.55f &&
                    HarborMail.Pending(HarborGame.Instance.Progress, nearest - HarborPeople.First) >= 0;
                if (!delivering && (pick < best || !person)) { best = pick; nearest = GatherBase + chosen; }
            }
            Fly(dt, hero);
        }

        bool Occupied(Plot plot)
        {
            if (!plot.solid) return false;
            var bounds = plot.solid.bounds;
            // Disabled colliders report empty bounds: measure the outline itself.
            if (bounds.size == Vector3.zero && plot.solid is PolygonCollider2D shape)
            {
                bounds = new Bounds(shape.transform.TransformPoint(shape.GetPath(0)[0]), Vector3.zero);
                for (int k = 0; k < shape.pathCount; k++)
                    foreach (var point in shape.GetPath(k)) bounds.Encapsulate(shape.transform.TransformPoint(point));
            }
            Vector2 centre = bounds.center;
            Vector2 box = (Vector2)bounds.size + new Vector2(.18f, .18f);
            foreach (var hit in Physics2D.OverlapBoxAll(centre, box, 0))
            {
                if (!hit || hit.isTrigger || hit == plot.solid) continue;
                var comp = hit.GetComponentInParent<HarborCompanionBody>();
                if (comp && comp.following) continue;
                if (player && hit.transform.root == player.root) return true;
                var rb = hit.attachedRigidbody;
                if (rb && rb.bodyType == RigidbodyType2D.Dynamic) return true;
            }
            return false;
        }

        void Grow(Plot plot)
        {
            plot.shown = true;
            Show(plot, true);
            plot.phase = 1;
            plot.body.transform.localScale = Vector3.zero;
            BossArt.Burst(transform, plot.at + Vector2.up * .35f, SupplyTint[plot.kind], Color.white, 5, .3f, .9f, .03f, .07f, .45f);
        }

        void Animate(Plot plot, float dt, float now)
        {
            if (!plot.shown) return;
            var t = plot.body.transform;
            plot.clock += dt;
            if (plot.phase == 2)
            {
                float k = Mathf.Clamp01(plot.clock / PluckTime);
                t.localScale = new Vector3(plot.size.x * (1 + .3f * k), plot.size.y * (1 - .75f * k), 1);
                var c = Color.white; c.a = 1 - k;
                plot.body.color = c;
                var g = SupplyTint[plot.kind]; g.a = .5f * (1 - k);
                plot.glow.color = g;
                if (k >= 1) { plot.shown = false; Show(plot, false); }
                return;
            }
            float grow = 1;
            if (plot.phase == 1)
            {
                float k = Mathf.Clamp01(plot.clock / PopTime);
                // Ease out with a small overshoot.
                grow = 1 + 2.2f * Mathf.Pow(k - 1, 3) + 1.2f * Mathf.Pow(k - 1, 2);
                if (k >= 1) { plot.phase = 0; grow = 1; }
            }
            bool focus = Nearby == GatherBase + plot.id;
            float near = player ? Vector2.Distance(player.position, plot.at) : 99;
            float target = focus ? 1 : near < 2.4f ? .35f : 0;
            plot.glowLevel = Mathf.MoveTowards(plot.glowLevel, target, dt * 4);
            float h = plot.glowLevel;
            float pulse = .5f + .5f * Mathf.Sin(now * 4.2f + plot.id);
            float bob = 1 + .045f * h * pulse;
            t.localScale = new Vector3(plot.size.x * grow, plot.size.y * grow * bob, 1);
            // Herbs and saplings lean in the wind. Ore stays put and glints instead.
            float sway = plot.kind == 2 ? 0 : (plot.kind == 1 ? 3.2f : 1.4f) * Mathf.Sin(now * 1.7f + plot.id * 1.3f);
            t.localRotation = Quaternion.Euler(0, 0, sway);
            float tone = .86f + .14f * h;
            plot.body.color = new Color(tone, tone, tone, 1);
            var glow = SupplyTint[plot.kind];
            float glint = plot.kind == 2 ? .06f * Mathf.Max(0, Mathf.Sin(now * 2.3f + plot.id * 2f)) : 0;
            glow.a = .1f + glint + .42f * h * (.7f + .3f * pulse);
            plot.glow.color = glow;
        }

        void Fly(float dt, Vector2 hero)
        {
            Vector2 goal = hero + Vector2.up * .6f;
            for (int i = flyers.Count - 1; i >= 0; i--)
            {
                var f = flyers[i];
                if (!f.sprite) { flyers.RemoveAt(i); continue; }
                f.age += dt;
                float k = Mathf.Clamp01(f.age / FlyTime);
                float ease = k * k * (3 - 2 * k);
                Vector2 p = Vector2.Lerp(f.from, goal, ease) + Vector2.up * (1.1f * Mathf.Sin(k * Mathf.PI));
                f.sprite.transform.position = p;
                f.sprite.transform.localScale = Vector3.one * Mathf.Lerp(.55f, .2f, k);
                var c = Color.white; c.a = 1 - k * k;
                f.sprite.color = c;
                if (k >= 1)
                {
                    Destroy(f.sprite.gameObject);
                    flyers.RemoveAt(i);
                }
            }
        }

        Plot FindPlot(int node)
        {
            foreach (var plot in plots) if (plot.id == node) return plot;
            return null;
        }

        internal bool ResourcePoint(int kind, out Vector2 at)
        {
            at = Vector2.zero;
            var bag = Pack;
            if (bag == null) return false;
            Vector2 from = player ? (Vector2)player.position : Spawn;
            float best = float.MaxValue;
            bool found = false;
            foreach (var plot in plots)
            {
                if (plot.kind != kind || !plot.shown || plot.phase == 2 || !bag.Ready(plot.id)) continue;
                float d = (plot.at - from).sqrMagnitude;
                if (d < best) { best = d; at = plot.at; found = true; }
            }
            return found;
        }

        internal string GatherLabel(int action)
        {
            if (!IsGather(action)) return "";
            int node = action - GatherBase;
            int kind = Patches[node].kind;
            var bag = Pack;
            if (bag != null && !bag.Ready(node))
                return SupplyNames[kind] + " regrows in " + Mathf.CeilToInt(bag.Left(node)) + "s";
            return kind == 0 ? "Gather wood" : kind == 1 ? "Gather herbs" : "Gather ore";
        }

        internal void Gather(int action)
        {
            if (!IsGather(action)) return;
            var g = HarborGame.Instance;
            var bag = Pack;
            int node = action - GatherBase;
            var plot = FindPlot(node);
            if (!g || bag == null || plot == null || !plot.shown || plot.phase == 2) return;
            if (player && Vector2.Distance(player.position, plot.at + Vector2.up * Lift) > Reach + .6f) return;
            int kind = plot.kind;
            string name = SupplyNames[kind];
            if (!bag.Ready(node))
            {
                g.Notify(name + " regrows in " + Mathf.CeilToInt(bag.Left(node)) + "s");
                return;
            }
            if (bag.Add(kind, 1) == 0)
            {
                g.Notify("Your pack can't hold more " + name.ToLowerInvariant() + " (" + SupplyPack.Limit + ")");
                return;
            }
            bag.Deplete(node, RegrowSeconds[kind]);
            int xp = bag.FirstGather(node) ? g.Growth.Earn(FirstGatherXp) : 0;

            plot.phase = 2;
            plot.clock = 0;
            if (plot.solid) plot.solid.enabled = false;
            var fly = HarborArt.Place(transform, "Picked " + name, HarborArt.Supply(kind), plot.at, .55f, 20);
            flyers.Add(new Flyer { sprite = fly, from = plot.at + Vector2.up * .2f });
            BossArt.Burst(transform, plot.at + Vector2.up * .4f, SupplyTint[kind], Color.white, 9, .6f, 1.8f, .035f, .08f, .5f, .4f);
            if (pouch)
            {
                pouch.pitch = (kind == 0 ? .85f : kind == 1 ? 1.25f : 1.55f) * Random.Range(.94f, 1.06f);
                pouch.PlayOneShot(BossArt.Synth(kind == 1 ? "blip" : "thud"), kind == 1 ? .3f : .42f);
            }

            g.Save();
            string text = "+1 " + name + "   /   " + bag.Count(kind) + " in pack";
            if (xp > 0) text += "   /   +" + xp + " XP" + (g.LevelReady ? "   /   Level up at a waylight" : "");
            g.Notify(text);
        }
    }
}
