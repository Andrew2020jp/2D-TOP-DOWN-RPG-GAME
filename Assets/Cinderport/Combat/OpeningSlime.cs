using UnityEngine;

namespace Cinderport
{
    // L01 waits off the route to the gate until the second bell rings.
    public sealed class OpeningSlime : MonoBehaviour
    {
        public EnemyAI prefab;
        public Sprite[] hop;

        internal EnemyAI actor { get; private set; }
        internal float Fill => Mathf.Clamp01(elapsed / Windup);

        internal void Spawn()
        {
            if (actor) return;
            actor = Instantiate(prefab, transform.position, Quaternion.identity, transform);
            actor.gameObject.AddComponent<InlandEnemy>().Begin(HarborPlaces.Beginning, this);
        }

        const float Reach = 3.1f, Radius = 1.08f, Windup = 1.5f, Flight = .34f;
        static readonly Color Sky = new Color(.44f, .93f, 1f);
        static readonly Color Brass = new Color(1, .79f, .25f);

        SpriteRenderer body, ring, dial;
        Rigidbody2D rb;
        Animator animator;
        Vector2 start, target, landing;
        float elapsed, rest;
        internal bool Winding { get; private set; }
        internal bool Gold { get; private set; }
        internal bool Answer => actor && HeroDefense.Instance && HeroDefense.Instance.CounterReady &&
            Vector2.Distance(actor.transform.position, HeroDefense.Instance.transform.position) < Reach;

        internal void Bind(SpriteRenderer sprite, Rigidbody2D physics, EnemyPathfinding path)
        {
            body = sprite;
            rb = physics;
            animator = actor.GetComponent<Animator>();
            actor.enabled = path.enabled = false;
            rb.bodyType = RigidbodyType2D.Kinematic;
            Vector2 perch = transform.position;
            // Continue can put the traveler exactly where the idle slime sat.
            if (InlandCombat.TryGetPlayerPoint(out var p) && Vector2.Distance(p, perch) < 1.2f)
            {
                foreach (var dir in new[] { Vector2.down, Vector2.right, Vector2.left, Vector2.up })
                {
                    var shift = perch + dir * 1.35f;
                    if (Vector2.Distance(p, shift) >= 1.2f && InlandCombat.Clear(shift, .62f, actor.transform))
                    {
                        perch = shift;
                        break;
                    }
                }
            }
            rb.position = perch;
            body.flipX = true;
            ring = BossArt.NewSprite(transform, "Landing", BossArt.Ring, Sky, 1);
            dial = BossArt.NewSprite(transform, "Guard timing", BossArt.FineRing, Color.white, 2);
            ring.transform.localScale = Vector3.one * (Radius * 2);
            Cancel();
        }

        // The same clock drives the artwork, ring, sound and damage. The
        // landing locks early enough to leave on foot, with no forced duel.
        internal bool Approach(Vector2 hero, bool visible)
        {
            Vector2 home = transform.position;
            if (!Winding)
            {
                bool close = visible && Vector2.Distance(home, hero) <= Reach &&
                    Vector2.Distance(rb.position, hero) <= Reach;
                if (rest > 0) { rest -= Time.deltaTime; return close; }
                if (!close)
                {
                    elapsed = 0;
                    if (Vector2.Distance(rb.position, home) > .05f && Vector2.Distance(hero, rb.position) > 1.2f)
                    {
                        var back = InlandCombat.Sweep(rb.position, home, .5f, actor.transform);
                        rb.MovePosition(Vector2.MoveTowards(rb.position, back, Time.deltaTime * 1.65f));
                    }
                    return false;
                }
                if ((elapsed += Time.deltaTime) < .32f) return true;
                elapsed = 0;
                start = rb.position;
                Winding = true;
                animator.enabled = false;
                ring.enabled = dial.enabled = true;
                ring.color = Sky;
                dial.color = Color.white;
                InlandCombat.Play("blip", .27f, .88f);
                Aim(hero);
            }
            elapsed += Time.deltaTime;
            if (elapsed < .44f && visible) Aim(hero);
            float launch = Windup - Flight;
            float flight = Mathf.Clamp01((elapsed - launch) / Flight);
            body.sprite = hop[elapsed < launch ? Mathf.Min(6, (int)(elapsed * 8)) : 7 + Mathf.Min(7, (int)(flight * 8))];
            if (elapsed >= launch)
                rb.MovePosition(Vector2.Lerp(start, landing, flight));

            float k = Mathf.Clamp01(elapsed / (Windup - HeroDefense.PerfectWindow));
            dial.transform.localScale = Vector3.one * (Radius * 2 + 2.2f * (1f - k));
            if (!Gold && k >= 1)
            {
                Gold = true;
                ring.color = dial.color = Brass;
                InlandCombat.Play("blip", .48f, 1.45f);
            }
            if (elapsed < Windup) return true;

            Cancel();
            rest = 1.6f;
            if (Vector2.Distance(target, hero) <= Radius && InlandCombat.LineOfSight(rb.position, hero, actor.transform))
                PlayerHealth.Instance.ResolveHit(1, actor.transform, true);
            InlandCombat.Play("thud", .32f);
            BossArt.Burst(InlandCombat.FxRoot, target, Sky, Color.white, HarborSettings.Flashes ? 9 : 4,
                1.25f, 2.4f, .05f, .1f, .24f);
            return true;
        }

        void Aim(Vector2 hero)
        {
            target = hero;
            body.flipX = hero.x < start.x;
            // Stop short so the player and the slime are both visible at impact.
            landing = InlandCombat.Sweep(start, hero + Vector2.ClampMagnitude(start - hero, 1.05f), .52f, actor.transform);
            ring.transform.position = dial.transform.position = target;
        }

        internal void Cancel()
        {
            Winding = Gold = false;
            elapsed = 0;
            rest = .65f;
            if (ring) ring.enabled = false;
            if (dial) dial.enabled = false;
            if (animator) animator.enabled = true;
        }
    }
}
