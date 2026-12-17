using UnityEngine;

namespace Cinderport
{
    // These effects own no gameplay state. In particular, the travelling
    // lights follow the actual recipient after the heal has already resolved.
    internal sealed class CompanionCast : MonoBehaviour
    {
        static readonly string[] Cues = {
            "shield strike", "earth fall", "trail wind",
            "nova", "frost chord", "moon breath",
            "bell song", "bell peal", "warm heart"
        };

        internal static void Sound(int key, int rank)
        {
            if (rank == 3) HarborParty.PlayCue(Cues[key], key%3 == 2 ? .14f : .36f);
        }

        internal static void Burst(Transform root, Vector2 at, Color a, Color b, int count,
            float minSpeed,float maxSpeed,float minSize,float maxSize,float life,int order)
        {
            float opacity = HarborParty.EffectOpacity;
            a.a *= opacity;
            b.a *= opacity;
            BossArt.Burst(root,at,a,b,Mathf.CeilToInt(count*opacity),minSpeed,maxSpeed,minSize,maxSize,life,order:order);
        }

        internal static void Impact(Transform root, Vector2 at, bool slam)
        {
            if (slam && !HarborParty.GiveCounterSpace) InlandCombat.Shake();
            var dust = new Color(.92f,.67f,.41f);
            CompanionCast.Burst(root, at, dust, new Color(1,.93f,.7f), slam ? 10 : 6,
                .55f, slam ? 3.25f : 1.85f, .045f, .12f, .23f, order: 10);
            InlandFade.Companion(root, BossArt.FineRing, at, new Vector3(.4f,.15f,1),
                new Vector3(slam ? 3.3f : 1.75f,slam ? 1.05f : .48f,1),dust,.85f,.22f,10);
        }

        SpriteRenderer[] motes, lines;
        SpriteRenderer circle;
        Vector2 origin, end, trackingOffset;
        Transform recipient;
        float age, duration;
        int rank;
        bool stars;

        static CompanionCast Begin(Transform root, Vector2 at, int rank, bool stars)
        {
            var fx = new GameObject(stars ? "Luna constellation" : "Mending fireflies").AddComponent<CompanionCast>();
            fx.transform.SetParent(root,false);
            fx.transform.position = fx.origin = at;
            fx.stars = stars;
            fx.rank = rank;
            fx.motes = new SpriteRenderer[stars ? 5 : rank+3];
            for (int i=0; i<fx.motes.Length; i++)
                fx.motes[i] = BossArt.NewSprite(fx.transform,"Light",CompanionSkillFx.Mark(3),Color.clear,13);
            return fx;
        }

        internal static void Constellation(Transform parent, Vector2 at, int rank)
        {
            if (rank < 2) return;
            var fx = Begin(parent,at,rank,true);
            fx.duration = rank == 3 ? .68f : .5f;
            fx.circle = BossArt.NewSprite(fx.transform,"Orbit",BossArt.FineRing,Color.clear,9);
            if (rank == 3)
            {
                fx.lines = new SpriteRenderer[5];
                for (int i=0; i<5; i++)
                    fx.lines[i] = BossArt.NewSprite(fx.transform,"Ray",BossArt.Square,Color.clear,9);
            }
        }

        internal static void Heal(Transform root, Vector2 from, Transform target, Vector2 to, int rank)
        {
            var fx = Begin(root,from,rank,false);
            fx.end = to;
            fx.recipient = target;
            if (target) fx.trackingOffset = to - (Vector2)target.position;
            fx.duration = Mathf.Clamp(.35f + Vector2.Distance(from,to)*.055f,.4f,.72f);
        }

        internal static void Echo(Transform root, Vector2 from, Vector2 to, int rank)
        {
            Color gold = CompanionSkillFx.Tint(7);
            float alpha = HarborSettings.Flashes ? .92f : .5f;
            int notes = Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(from, to) * 1.4f), 3, 8);
            for (int i = 1; i < notes; i++)
            {
                float t = (float)i / notes;
                var at = Vector2.Lerp(from, to, t) + Vector2.up * (.32f * Mathf.Sin(t * Mathf.PI * 2));
                InlandFade.Companion(root, CompanionSkillFx.Mark(7), at, Vector3.one * (.17f + .08f*t),
                    Vector3.zero, gold, alpha, .16f + .24f*t, 12);
            }
            InlandFade.Companion(root, BossArt.FineRing, to, Vector3.one * .27f,
                Vector3.one * 1.18f, gold, alpha, .29f, 12);
            CompanionSkillFx.Play(root, 7, rank, to, .65f);
        }

        void Update()
        {
            age += Time.deltaTime;
            if (age >= duration) { Destroy(gameObject); return; }
            float t = age/duration;
            float alpha = (HarborSettings.Flashes ? 1 : .52f) * HarborParty.EffectOpacity;
            if (stars) DrawStars(t,alpha);
            else DrawHeal(t,alpha);
        }

        void DrawStars(float t,float light)
        {
            float fade = Mathf.Sin(t*Mathf.PI);
            float r = (rank == 3 ? 1.04f : .8f)*Mathf.SmoothStep(.32f,1,t*3);
            var blue = new Color(.48f,.86f,1,light * .72f * fade);
            circle.color = blue;
            circle.transform.localScale = new Vector3(2.07f*r,1.16f*r,1);
            for (int i=0; i<5; i++)
            {
                float a = i * 2*Mathf.PI/5 + 2.5f*t;
                var mote = motes[i];
                mote.transform.localPosition = new Vector2(Mathf.Cos(a)*r, Mathf.Sin(a)*r*.56f);
                mote.transform.localScale = Vector3.one * (.13f+.14f*fade);
                mote.color = new Color(.92f,.97f,1,light*fade);
            }
            if (lines == null) return;
            for (int i=0; i<5; i++)
            {
                var p = motes[i].transform.localPosition;
                var q = motes[(i+2)%5].transform.localPosition;
                var ray = lines[i].transform;
                ray.localPosition = (p+q)*.5f;
                ray.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(q.y-p.y,q.x-p.x)*Mathf.Rad2Deg);
                ray.localScale = new Vector3((q-p).magnitude,.022f,1);
                lines[i].color = blue;
            }
        }

        void DrawHeal(float t,float light)
        {
            if (recipient) end = (Vector2)recipient.position + trackingOffset;
            Vector2 path = end-origin;
            Vector2 side = path.sqrMagnitude < .04f ? Vector2.right : Vector2.Perpendicular(path.normalized);
            for (int i=0; i<motes.Length; i++)
            {
                float u = Mathf.Clamp01(t*1.32f - i*.32f/(motes.Length-1));
                float arc = Mathf.Sin(Mathf.PI*u);
                float sway = .34f*Mathf.Sin(i*2.4f + u*5);
                var mote = motes[i];
                mote.transform.localPosition = path*u + arc*(side*sway + Vector2.up*(.58f + i*.05f));
                mote.transform.localScale = Vector3.one * ((.17f+.05f*rank)*Mathf.Sqrt(Mathf.Max(0,arc)));
                mote.color = new Color(i%2==0 ? .36f : .79f,1,.62f,light*Mathf.Clamp01(arc*4));
            }
        }
    }
}
