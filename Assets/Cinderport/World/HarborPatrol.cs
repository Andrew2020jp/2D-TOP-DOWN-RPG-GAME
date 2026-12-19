using UnityEngine;

namespace Cinderport
{
    // Each walk is a short loop around the resident's original scene marker.
    // Plan on departure and cast from the actual body on every physics step.
    internal sealed class HarborPatrol
    {
        const float Attention = 2.05f, Acceleration = 2.9f;
        static readonly RaycastHit2D[] Hits = new RaycastHit2D[16];
        static readonly ContactFilter2D Solids = new ContactFilter2D { useTriggers = false };
        readonly Rigidbody2D body;
        readonly BoxCollider2D box;
        readonly Vector2 home;
        readonly Vector2[] stops;
        readonly float pace;
        readonly int resident;
        readonly System.Collections.Generic.List<Rect> canopies;
        int next, round;
        float wait, speed;
        Vector2 goal;
        bool moving, left;

        internal bool LooksLeft => left;
        internal Vector2 Foot => body.position;

        internal HarborPatrol(int id, BoxCollider2D collider, Vector2[] waypoints, System.Collections.Generic.List<Rect> crowns)
        {
            resident = id;
            canopies = crowns;
            box = collider;
            body = box.attachedRigidbody;
            goal = home = body.position;
            stops = waypoints;
            pace = .83f + (id * 3 % 7) * .048f;
            left = (id & 1) != 0;
            wait = .17f + (id * 17 % 23) * .084f;
        }

        internal void Step(Vector2 player, float dt)
        {
            Vector2 here = Foot;
            Vector2 visitor = player - here;
            if (visitor.sqrMagnitude < Attention * Attention)
            {
                if (Mathf.Abs(visitor.x) > .12f) left = visitor.x < 0;
                wait = .5f;
                speed = 0;
                return;
            }

            if (wait > 0)
            {
                wait -= dt;
                if (!moving && wait <= .54f && wait > .54f-dt && ((resident + next + round) & 1)==0)
                    left = !left;
                return;
            }
            if (!moving && !ChooseStop(here)) { Rest(.93f); return; }

            Vector2 delta = goal - here;
            float d = delta.magnitude;
            if (d < .012f) { Rest(1.12f + (resident + next + round*3) % 7 * .29f); return; }
            if (Mathf.Abs(delta.x) > .06f) left = delta.x < 0;
            speed = Mathf.MoveTowards(speed, Mathf.Min(pace, Mathf.Sqrt(2*Acceleration*d)), Acceleration*dt);
            float step = Mathf.Min(d, speed * dt);
            if (Blocked(delta / d, step + .045f)) { Rest(.84f); return; }
            body.MovePosition(here + delta * (step / d));
        }

        bool Blocked(Vector2 dir, float dist)
        {
            int n = box.Cast(dir, Solids, Hits, dist);
            for (int i = 0; i < n; i++)
            {
                var c = Hits[i].collider;
                if (!c || c.isTrigger) continue;
                var comp = c.GetComponentInParent<HarborCompanionBody>();
                if (comp && comp.following) continue;
                return true;
            }
            return false;
        }

        void Rest(float seconds)
        {
            moving = false;
            speed = 0;
            wait = seconds;
        }

        bool ChooseStop(Vector2 from)
        {
            bool authored = stops != null && stops.Length > 0;
            int count = authored ? stops.Length : 3;
            int target = next++;
            if (next > count) { next = 0; round++; }
            if (target == count) return TryPath(from, home);
            if (authored) return TryPath(from, home + stops[target]);
            // Give neighbours different stops. Rotate the route on the next lap.
            float start = (resident * 137 + target * 117 + round * 41) * Mathf.Deg2Rad;
            for (int i = 0; i < 12; i++)
            {
                float a = start + (i % 6) * Mathf.PI / 3;
                var offset = new Vector2(Mathf.Cos(a), .69f*Mathf.Sin(a));
                Vector2 candidate = home + offset * (i < 6 ? 2.1f : 1.17f);
                if ((candidate-from).sqrMagnitude < .65f || !PortPlan.Land(candidate.x,candidate.y)) continue;
                // A trunk cast alone allows a long idle under the leaves.
                // Respect authored stops, but keep random walks in sight.
                bool covered=false;
                foreach(var crown in canopies)
                    if(crown.Contains(candidate)) { covered=true; break; }
                if (!covered && TryPath(from, candidate)) return true;
            }
            return TryPath(from, home);
        }

        bool TryPath(Vector2 from, Vector2 to)
        {
            Vector2 delta = to - from;
            float length = delta.magnitude;
            if (length < .14f || Blocked(delta / length, length + .09f)) return false;
            // Avoid cutting across the channel or the gap between two piers.
            int samples = Mathf.CeilToInt(length * 4);
            for (int i=1;i<=samples;i++)
            {
                Vector2 p = from + delta * ((float)i / samples);
                if (!PortPlan.Land(p.x,p.y) && !PortPlan.Deck(p.x,p.y)) return false;
            }
            goal = to;
            moving = true;
            return true;
        }
    }
}
