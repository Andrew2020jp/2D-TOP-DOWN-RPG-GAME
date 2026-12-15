using UnityEngine;

namespace Cinderport
{
    // One short, local animation per skill event. All sizes and timing are visual:
    // an extra crest or a second ripple never produces an extra hit.
    internal sealed class CompanionSkillFx : MonoBehaviour
    {
        static readonly Color[] Colors = {
            new Color(1,.74f,.17f), new Color(1,.48f,.15f), new Color(.56f,1,.58f),
            new Color(.53f,.81f,1), new Color(.37f,.96f,1), new Color(.73f,.62f,1),
            new Color(.4f,1,.69f), new Color(1,.83f,.29f), new Color(1,.55f,.72f)
        };
        static readonly Sprite[] marks = new Sprite[9];
        internal static Color Tint(int key) => Colors[key];
        internal static Sprite Mark(int key)
        {
            if (marks[key]) return marks[key];
            return marks[key] = key switch
            {
                0 => CompanionFlourish.Art(0,0),
                1 => CompanionFlourish.Glyph("Amber spire",
                    "....#....","...###...","...###...","..#####..","..#####..","..#####..",".#######.",".##.####.","#..###..#"),
                2 => CompanionFlourish.Glyph("Trail wing",
                    ".........",".......##","....#####","..######.",".####....","######...",".###.....","..#......","........."),
                3 => CompanionFlourish.Art(1,1),
                4 => CompanionFlourish.Glyph("Ice flower",
                    "....#....",".#..#..#.","..#.#.#..","...###...","#########","...###...","..#.#.#..",".#..#..#.","....#...."),
                5 => CompanionFlourish.Glyph("Moon",
                    "...###...","..##.....",".##......","###......","###......","###.....#",".###...##","..######.","...####.."),
                6 => CompanionFlourish.Glyph("Mending light",
                    ".........","...###...","...###...",".#######.",".#######.",".#######.","...###...","...###...","........."),
                7 => CompanionFlourish.Art(2,2),
                _ => CompanionFlourish.Glyph("Tender heart",
                    ".........",".###.###.","#########","#########","#########",".#######.","..#####..","...###...","....#....")
            };
        }

        // Pose offsets are relative to the boot pivot. Each clip begins and ends
        // at rest, including when played on the shorter solo-trial timeline.
        internal static Vector2 Pose(int key, int rank, float phase, Vector2 facing)
        {
            if (rank < 2 || phase <= 0 || phase >= 3) return Vector2.zero;
            float charge = Mathf.Sin(Mathf.PI * Mathf.Clamp01(phase));
            float release = Mathf.Sin(Mathf.PI * Mathf.Clamp01((phase - 1) * .5f));
            float rise = Mathf.Sin(Mathf.PI * phase / 3);
            float weight = rank == 3 ? 1 : .57f;
            Vector2 forward = facing.sqrMagnitude > .001f ? facing.normalized : Vector2.right;
            switch (key)
            {
                case 0: return (forward * (.19f * release - .10f * charge)
                    + Vector2.up * (.065f * release - .034f * charge)) * weight;
                case 1: return Vector2.up * (weight * (.24f * charge - .05f * release));
                case 3: return (.18f * rise * Vector2.up - .13f * release * forward) * weight;
                case 4: return Vector2.up * (.21f * rise * weight);
                case 6: return Vector2.up * (.095f * rise * weight);
                case 7: return (forward * (.09f * charge - .07f * release) + Vector2.up * (.06f * rise)) * weight;
                default: return Vector2.zero;
            }
        }

        SpriteRenderer halo, echo;
        SpriteRenderer[] accents;
        int key, rank;
        float age, span, radius, heading;
        bool Passive => key % 3 == 2;

        internal static void Play(Transform root, int key, int rank, Vector2 at, float radius = 1,
            Vector2 direction = default)
        {
            if (rank < 1 || (rank == 1 && key % 3 != 2)) return;
            if (key % 3 == 2) CompanionCast.Sound(key,rank);
            var fx = new GameObject(HarborCompanions.SkillNames[key] + " accents").AddComponent<CompanionSkillFx>();
            fx.transform.SetParent(root, false);
            fx.transform.position = at;
            fx.key = key;
            fx.rank = Mathf.Min(rank,3);
            fx.radius = radius;
            fx.heading = Mathf.Atan2(direction.y, direction.x);
            fx.span = fx.Passive ? .62f : (key == 6 ? .72f : .46f) + (rank >= 3 ? .1f : 0);
            int count = fx.Passive ? fx.rank : key == 0 ? fx.rank : rank >= 3 ? 8 : 5;
            fx.accents = new SpriteRenderer[count];
            for (int i=0; i<count; i++)
                fx.accents[i] = BossArt.NewSprite(fx.transform, "Glyph", Mark(key), Tint(key), 14);
            fx.halo = BossArt.NewSprite(fx.transform, "Glow", BossArt.SoftDisc, Tint(key), 10);
            if (!fx.Passive && fx.rank == 3)
                fx.echo = BossArt.NewSprite(fx.transform, "Echo", BossArt.FineRing, Tint(key), 11);
            fx.Draw(0);
        }

        void Update()
        {
            age += Time.deltaTime;
            if (age >= span) Destroy(gameObject);
            else Draw(age / span);
        }

        static Vector2 Axis(float angle) => new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));

        void Draw(float t)
        {
            float visibility = HarborParty.EffectOpacity;
            float light = (HarborSettings.Flashes ? 1 : .48f) * visibility;
            Color hue = Tint(key);
            float fade = Mathf.SmoothStep(0,1,t * 7) * (1 - Mathf.SmoothStep(0,1,(t - .25f) / .75f));
            float travel = 1 - (1-t)*(1-t);
            halo.transform.localScale = Vector3.one * (Passive ? .7f : Mathf.Min(2.7f, (.85f + .62f * travel) * radius));
            halo.color = InlandCombat.A(hue, fade * light * (Passive ? .24f : rank == 3 ? .58f : .34f));
            if (echo)
            {
                float u = Mathf.Clamp01((t - .16f) * 1.25f);
                float diameter = radius * (.34f + 1.65f * Mathf.Sqrt(u));
                echo.transform.localScale = new Vector3(diameter, key == 1 ? diameter * .57f : diameter, 1);
                echo.color = InlandCombat.A(Color.Lerp(hue,Color.white,.44f), light * .68f * Mathf.Sin(u * Mathf.PI));
            }
            for (int i=0; i<accents.Length; i++)
            {
                var sr = accents[i];
                float u = Mathf.Clamp01((t - .045f * (i % 3)) * 1.1f);
                float ease = 1 - (1-u)*(1-u);
                float angle = i * Mathf.PI * 2 / accents.Length;
                float turn = 0, size = rank == 3 ? .35f : .26f;
                float aspect = 1;
                Vector2 offset;
                if (Passive || key == 6)
                {
                    float x = (i - (accents.Length-1)*.5f) / accents.Length;
                    offset = new Vector2(x * (Passive ? .89f : 1.76f) + .08f * Mathf.Sin(angle + t*5),
                        u * (Passive ? .56f : 1.18f) + .16f * Mathf.Cos(angle));
                    size *= Passive ? .76f : (i%2 == 0 ? 1 : .65f);
                }
                else if (key == 0)
                {
                    offset = Axis(heading) * (.74f*ease - i*.23f);
                    turn = heading * Mathf.Rad2Deg;
                    size = .75f + .6f * ease - i*.12f;
                }
                else if (key == 1)
                {
                    offset = Vector2.Scale(Axis(angle),new Vector2(1,.58f)) * (radius * (.24f + .65f * ease));
                    aspect = 1 + 1.65f * Mathf.Sin(u*Mathf.PI);
                    offset.y += size * aspect * .36f;
                    turn = -18 * Mathf.Cos(angle);
                }
                else
                {
                    float orbit = key == 4 ? .75f : key == 7 ? -.38f : 1.3f;
                    offset = Axis(angle + ease * orbit) * (radius * (.22f + ease * .72f));
                    turn = key == 7 ? 18f * Mathf.Sin(angle + t*6) : t * 135;
                    if (i%2 == 1) size *= .72f;
                }
                sr.transform.localPosition = offset;
                sr.transform.localRotation = Quaternion.Euler(0,0,turn);
                size *= Mathf.Sqrt(Mathf.Max(0,Mathf.Sin(u*Mathf.PI)));
                sr.transform.localScale = new Vector3(size, size * aspect, 1);
                sr.color = InlandCombat.A(Color.Lerp(hue, Color.white,
                    light * (rank == 3 && i%2 == 0 ? .8f : .18f)), fade*visibility);
            }
        }
    }
}
