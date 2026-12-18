using UnityEngine;

namespace Cinderport
{
    // Movement and damage have different silhouettes. The stable core blocks feet
    // while the existing hit trigger still answers the blade, spells and counters.
    public static class BossBody
    {
        const float Skin = .025f;
        static readonly RaycastHit2D[] hits = new RaycastHit2D[24];
        static readonly Collider2D[] nearby = new Collider2D[24];

        public static CapsuleCollider2D Attach(Transform root, int encounter)
        {
            // World units at the resting pose. Leave claws, sails, wings, swords
            // and the whale's tail out of the shape so a player can circle them.
            (float width, float height, float y) = encounter switch
            {
                HarborAftermath.SecretOffset     => (2.28f, 1.86f, -.10f), // clock shell
                HarborAftermath.SecretOffset + 1 => (1.16f, 1.58f,  .02f), // moth
                HarborAftermath.TrialOffset      => (1.64f, 1.62f,  .18f), // diving suit
                HarborAftermath.TrialOffset + 1  => (1.52f, 1.15f,  .19f), // star
                HarborAftermath.TrialOffset + 2  => (1.38f, 1.72f, -.21f), // stag
                HarborAftermath.CoastOffset      => (2.03f, 1.72f, -.06f), // shell
                HarborAftermath.CoastOffset + 1  => (1.44f, 1.05f, -.12f), // gull
                HarborAftermath.CoastOffset + 2  => (1.55f, 1.25f,  .03f), // ray
                HarborAftermath.Knight           => ( .89f, 1.58f, -.12f),
                HarborAftermath.Bellmaw          => (2.76f, 1.94f, -.25f),
                _ => throw new System.ArgumentOutOfRangeException(nameof(encounter))
            };
            var shape = new GameObject("Solid body").AddComponent<CapsuleCollider2D>();
            shape.transform.SetParent(root, false);
            shape.gameObject.layer = root.gameObject.layer;
            shape.direction = width > height ? CapsuleDirection2D.Horizontal : CapsuleDirection2D.Vertical;
            shape.size = new Vector2(width, height);
            shape.offset = Vector2.up * y;
            return shape;
        }

        // Scripted rushes can cover more than a body in a frame. Sweep the full
        // displacement before writing the transform. Keep the warning and its
        // damage test on the original world coordinates.
        internal static Vector2 Advance(CapsuleCollider2D shape, Vector2 goal, out bool stopped)
        {
            stopped = false;
            var player = HeroDefense.Instance ? HeroDefense.Instance.BodyShape : null;
            if (!shape || !shape.enabled || !player || !player.isActiveAndEnabled) return goal;
            Vector2 start = shape.transform.position;
            Vector2 delta = goal - start;
            float distance = delta.magnitude;
            if (distance < .0001f) return goal;
            Vector2 direction = delta / distance;
            Vector2 centre = start + shape.offset;
            var bounds = player.bounds;
            Vector2 toPlayer = (Vector2)bounds.center - centre;
            if (Vector2.Dot(direction, toPlayer) <= 0) return goal;
            Vector2 reach = (Vector2)bounds.extents + shape.size * .5f;
            if (Mathf.Abs(toPlayer.x) > reach.x + Mathf.Abs(delta.x) + Skin ||
                Mathf.Abs(toPlayer.y) > reach.y + Mathf.Abs(delta.y) + Skin) return goal;
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(1 << player.gameObject.layer);
            int count = Physics2D.CapsuleCast(centre, shape.size, shape.direction, 0,
                direction, filter, hits, distance + Skin);
            for (int i = 0; i < count; i++)
            {
                if (hits[i].collider != player) continue;
                stopped = true;
                return start + direction * Mathf.Max(0, hits[i].distance - Skin);
            }
            return goal;
        }

        // The player may have walked onto the mark during a leap, dive or blink.
        // Move the landing body, never the player or the advertised point of impact.
        internal static Vector2 Land(CapsuleCollider2D shape, Vector2 goal, Vector2 from, Rect arena)
        {
            var player = HeroDefense.Instance ? HeroDefense.Instance.BodyShape : null;
            if (!shape || !player || !player.isActiveAndEnabled) return goal;
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(Physics2D.GetLayerCollisionMask(shape.gameObject.layer));
            var root = shape.attachedRigidbody.transform;
            bool Clear(Vector2 at)
            {
                int count = Physics2D.OverlapCapsule(at + shape.offset, shape.size + Vector2.one * (2 * Skin),
                    shape.direction, 0, filter, nearby);
                for (int i = 0; i < count; i++)
                    if (nearby[i] == player || InlandCombat.IsWall(nearby[i], root)) return false;
                return count < nearby.Length;
            }
            if (Clear(goal)) return goal;
            Vector2 away = goal + shape.offset - (Vector2)player.bounds.center;
            if (away.sqrMagnitude < .001f) away = from - goal;
            if (away.sqrMagnitude < .001f) away = Vector2.up;
            away.Normalize();
            for (int ring = 1; ring <= 10; ring++)
            {
                for (int n = 0; n < 12; n++)
                {
                    int side = (n % 2 == 0 ? -n : n + 1) / 2;
                    Vector2 at = goal + (Vector2)(Quaternion.Euler(0, 0, side * 30) * away) * (ring * .22f);
                    if (arena.Contains(at) && Clear(at)) return at;
                }
            }
            return from;
        }
    }
}
