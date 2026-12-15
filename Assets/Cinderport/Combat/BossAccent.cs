using UnityEngine;

namespace Cinderport
{
    // World-space accents. No time-scale changes, camera overrides or hit boxes.
    internal sealed class BossAccent : MonoBehaviour
    {
        static readonly Color Gold = new Color(1f, .77f, .23f);
        static readonly Color Ivory = new Color(1f, .95f, .76f);
        SpriteRenderer[] marks;
        Color tint;
        bool finishing;
        float age;

        // A steady final edge makes the impact timing readable even with flashes disabled.
        internal static float WarningOpacity(float t)
        {
            float beat = HarborSettings.Flashes ? .13f * Mathf.Sin(t * 15) : 0;
            return Mathf.Lerp(.62f + beat, 1, Mathf.InverseLerp(.6f, .9f, t));
        }

        internal static void Break(Vector2 at)
        {
            var root = InlandCombat.FxRoot;
            for (int side = -1; side <= 1; side += 2)
            {
                InlandFade.Create(root, BossArt.CounterWave, at + Vector2.right * (.27f * side),
                    new Vector3(.4f, .96f, 1), new Vector3(1.45f, 1.9f, 1), Gold, .94f, .45f, 11, side < 0);
            }
            BossArt.Burst(root, at, Gold, Ivory, 12, 1, 3, .05f, .13f, .38f, 12);
            InlandCombat.Play("buckler", .4f);
        }

        internal static void Finish(Vector2 at)
        {
            Spawn(at, Gold, true);
            InlandCombat.Play("whoosh", .48f);
        }

        internal static void Phase(Vector2 at, Color theme) => Spawn(at, theme, false);

        static void Spawn(Vector2 at, Color theme, bool finish)
        {
            var go = new GameObject(finish ? "Guard finisher" : "Phase crest");
            go.transform.SetParent(InlandCombat.FxRoot, false);
            go.transform.position = at;
            var fx = go.AddComponent<BossAccent>();
            fx.tint = theme;
            fx.finishing = finish;
            fx.marks = new SpriteRenderer[finish ? 4 : 10];
            for (int i = 0; i < fx.marks.Length; i++)
                fx.marks[i] = BossArt.NewSprite(go.transform, "Glint",
                    finish ? BossArt.CounterWave : BossArt.Square, Color.clear, finish ? 12 + i : 9);
        }

        void Update()
        {
            float before = age;
            age += Time.deltaTime;
            if (finishing && before < .115f && age >= .115f)
            {
                var root = transform.parent;
                BossArt.Burst(root, transform.position, tint, Ivory, 16, 2, 5, .04f, .11f, .35f, 16);
                InlandCombat.Play("thud", .54f);
                if (HarborSettings.Flashes) InlandFade.Create(root, BossArt.SoftDisc, transform.position,
                    Vector3.one * 1.1f, Vector3.one * 2.3f, Ivory, .49f, .16f, 11);
                InlandCombat.Shake();
            }
            if (age > (finishing ? .42f : .84f)) { Destroy(gameObject); return; }
            for (int i = 0; i < marks.Length; i++)
            {
                var mark = marks[i];
                var tr = mark.transform;
                if (finishing)
                {
                    // Two staggered sweeps, each with a narrow ivory cutting edge.
                    int side = i < 2 ? 1 : -1;
                    bool edge = i % 2 == 1;
                    float t = Mathf.Clamp01((age - (side < 0 ? .105f : 0)) / .3f);
                    float travel = Mathf.SmoothStep(0, 1, t * 2);
                    tr.localRotation = Quaternion.Euler(0, 0, side * (64 - travel * 38));
                    tr.localPosition = tr.localRotation * Vector3.right * (travel - .5f + (edge ? .08f : 0));
                    tr.localScale = new Vector3(edge ? .38f : .8f, 1.4f + 1.65f * travel, 1);
                    mark.color = InlandCombat.A(edge ? Ivory : tint, Mathf.Min(1, t * 11) * (1 - t));
                }
                else
                {
                    // A crown of coloured shards converges, then rises clear of the floor tells.
                    float t = age / .84f;
                    float lift = Mathf.SmoothStep(0, 1, (t - .4f) / .6f);
                    float a = i * (2 * Mathf.PI / marks.Length) + 2.5f * t;
                    float radius = 1.85f - Mathf.SmoothStep(0, 1.2f, t * 2.5f) + .8f * lift;
                    tr.localPosition = new Vector3(Mathf.Cos(a) * radius, .66f + Mathf.Sin(a) * .48f + 1.48f * lift);
                    tr.localRotation = Quaternion.Euler(0, 0, 45 - Mathf.Cos(a) * 37);
                    tr.localScale = new Vector3(.095f, .19f + .27f * lift, 1);
                    mark.color = InlandCombat.A(i % 3 == 0 ? Ivory : tint, Mathf.Sin(t * Mathf.PI));
                }
            }
        }
    }
}
