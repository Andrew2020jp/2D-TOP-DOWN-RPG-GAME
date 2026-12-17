using UnityEngine;

namespace Cinderport
{
    // The pivot of every drawing is on the floor. Only the sprite moves;
    // never turn a stagger, a shield lunge or a hovering robe into physics.
    internal struct CompanionMotion
    {
        static readonly Sprite[,] art = new Sprite[3,4], rest = new Sprite[3,4];
        static readonly Sprite[,] techniques = new Sprite[3,4];
        internal static Sprite Rest(int id,int pose) => Drawing(rest,"Idle",id,pose);

        internal static Sprite Idle(int id, float time)
        {
            if (time < 0 || time >= 1.65f) return null;
            return Rest(id,time < .28f ? 0 : time < .62f ? 1 : time < 1.17f ? 2 : time < 1.45f ? 1 : 0);
        }

        internal static Sprite Frame(int id, int pose) => Drawing(art,"Motion",id,pose);
        internal static Sprite Technique(int id, int pose) => Drawing(techniques,"Technique",id,pose);

        static Sprite Drawing(Sprite[,] art, string action, int id, int pose)
        {
            if (!art[id,pose])
            {
                var sheet = Resources.LoadAll<Sprite>("Companions/Companion"+action);
                foreach (var sprite in sheet)
                    for (int i=0; i<3; i++)
                        for (int j=0; j<4; j++)
                            if (sprite.name == HarborCompanions.All[i].key + action + "_" + j)
                                art[i,j] = sprite;
            }
            return art[id,pose];
        }

        internal static Sprite Cast(int id, Sprite[] frames, int rank, int slot, float phase)
        {
            // Brace before contact, hold the flying silhouette through release,
            // or lift the bell and sweep it down across the original contact frames.
            if (rank == 3 && slot >= 0)
            {
                bool accent = id == 0 ? phase >= .28f && phase < 1 :
                    id == 1 ? phase >= .45f && phase < (slot == 0 ? 1.28f : 1.92f) :
                    phase >= .54f && phase < 1.27f || slot == 1 && phase >= 1.8f && phase < 2.25f;
                if (accent) return Frame(id,3);
            }
            return HarborParty.AttackPose(frames, phase / 3);
        }

        // The paired anticipation/contact drawings have sole pivots. The jump
        // arc ends exactly at phase 1 for a slam, and spans release for a shot.
        static float Arc(float t) => 4 * Mathf.Clamp01(t) * Mathf.Clamp01(1-t);

        internal static Sprite Attack(int id, Sprite[] frames, int rank, CompanionMove move,
            float phase, Vector2 direction, out Vector2 offset)
        {
            int slot = CompanionTactics.Secondary(move) ? 1 : 0;
            offset = CompanionSkillFx.Pose(id * 3 + slot, rank, phase, direction);
            if (frames.Length < 6) return Cast(id, frames, rank, slot, phase);
            float lift = rank == 3 ? 1.18f : rank == 2 ? 1.09f : 1;
            switch (move)
            {
                case CompanionMove.ShieldLift:
                    offset = Vector2.up * (.10f * lift * Arc(phase - .73f))
                        + direction * (.12f * Arc((phase - .6f) / 1.65f) - .06f * Arc(phase));
                    if (phase < .37f) return frames[1];
                    if (phase < 1) return Technique(id,0);
                    if (phase < 1.66f) return Technique(id,1);
                    return phase < 2.38f ? frames[2] : frames[5];
                case CompanionMove.GroundSlam:
                    offset = Vector2.up * (.33f * lift * Arc((phase - .2f) / .8f));
                    if (phase < .23f) return Technique(id,0);
                    if (phase < .49f) return Technique(id,1);
                    if (phase < 1) return Technique(id,2);
                    if (phase < 1.73f) return Technique(id,3);
                    return phase < 2.42f ? Frame(id,3) : frames[1];
                case CompanionMove.VaultShot:
                    float hop = Arc((phase - .36f) / 1.8f);
                    offset = (.26f * Vector2.up - .16f * direction) * (hop * lift);
                    if (phase < .74f) return Technique(id,0);
                    if (phase < 1.64f) return Technique(id,1);
                    return phase < 2.34f ? frames[4] : frames[5];
                case CompanionMove.Moonfrost:
                    offset = Vector2.up * (.25f * lift * Arc((phase - .12f) / .88f));
                    if (phase < .28f) return frames[1];
                    if (phase < 1) return Technique(id,2);
                    if (phase < 1.78f) return Technique(id,3);
                    return phase < 2.46f ? frames[4] : frames[0];
                case CompanionMove.Mend:
                    offset = Vector2.up * (.13f * lift * Arc((phase - .65f) / 1.75f));
                    if (phase < .68f) return Technique(id,0);
                    if (phase < 1.63f) return Technique(id,1);
                    return phase < 2.12f ? Frame(id,3) : phase < 2.53f ? frames[1] : frames[0];
                case CompanionMove.BellSweep:
                    offset = direction * (.13f * Arc((phase - .66f) / 1.6f) - .08f * Arc(phase));
                    if (phase < .32f) return frames[0];
                    if (phase < 1) return Technique(id,2);
                    if (phase < 1.66f) return Technique(id,3);
                    return phase < 2.32f ? frames[4] : frames[5];
                case CompanionMove.BellEcho:
                    if (phase < .42f) return frames[1];
                    if (phase < 1) return Frame(id,3);
                    return phase < 1.58f ? frames[3] : phase < 2.34f ? frames[4] : frames[0];
                default:
                    return Cast(id, frames, rank, slot, phase);
            }
        }

        int previous;
        bool initialized, left;
        float hitAt, riseAt;
        public CompanionMotion(int hp)
        {
            this = default;
            previous = hp;
            initialized = true;
            hitAt = riseAt = float.NegativeInfinity;
        }

        // Solo defeat freezes simulation immediately. Its short fall is the
        // only reaction timed on the unscaled menu clock.
        internal Vector2 React(SpriteRenderer body, int id, int hp, int max, bool walking, bool casting, float now)
        {
            if (!initialized) this = new CompanionMotion(hp);
            if (hp < previous)
            {
                hitAt = now;
                riseAt = float.NegativeInfinity;
                left = body.flipX;
            }
            else if (hp > 0 && previous == 0)
            {
                riseAt = now;
                hitAt = float.NegativeInfinity;
            }
            previous = hp;
            float hit = now - hitAt, rise = now - riseAt;
            Vector2 offset = Vector2.zero;
            float angle = 0;
            int pose = -1;
            if (hp == 0)
            {
                pose = hit < .11f ? 0 : hit < .29f ? 1 : 2;
                float fall = Mathf.Clamp01((hit-.29f)/.14f);
                offset.y = .073f*Mathf.Sin(Mathf.PI*fall);
            }
            else if (!casting && rise < .48f)
            {
                pose = rise < .09f ? 2 : rise < .32f ? 1 : -1;
                angle = -7 * Mathf.Sin(Mathf.PI * rise/.48f);
                offset.y = .058f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((rise-.29f)/.19f));
            }
            else if (hit < .28f)
            {
                float t = hit/.28f;
                if (!casting) pose = t < .52f ? 0 : 1;
                float kick = Mathf.Sin(Mathf.PI*Mathf.Sqrt(t));
                offset.x = -kick * (casting ? .04f : .12f);
                angle = 6 * kick;
            }
            else if (!casting && !walking && hp*3 <= max)
            {
                // Two short breaths followed by a longer exhale.
                float t = (now + id*.23f)*Mathf.PI*2;
                float breath = Mathf.Sin(t) + .36f*Mathf.Sin(2*t);
                pose = 1;
                left = body.flipX;
                angle = 2.7f * breath - 2;
                offset.y = .017f * breath;
            }
            if (pose >= 0)
            {
                body.sprite = Frame(id,pose);
                body.flipX = left;
            }
            if (body.flipX) { angle = -angle; offset.x = -offset.x; }
            body.transform.localRotation = Quaternion.Euler(0,0,angle);
            return offset;
        }
    }
}
