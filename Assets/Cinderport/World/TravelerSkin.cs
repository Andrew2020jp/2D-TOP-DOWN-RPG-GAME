using UnityEngine;

namespace Cinderport
{
    // Keep the controller, aim, hit box, shield tint and hit flash on the original
    // renderer. Apply hand-aligned 4-directional poses after the Animator, before roll echoes.
    [DefaultExecutionOrder(-50), DisallowMultipleComponent]
    public sealed class TravelerSkin : MonoBehaviour
    {
        static readonly int[] VerticalSteps = { 0, 1, 0, 2 };

        static Sprite[] sideFrames;
        static Sprite[] verticalFrames;
        SpriteRenderer body, footprint;
        PlayerController controller;
        HeroDefense defense;
        PlayerHealth health;
        Vector2 previous;
        TravelerGait gait;
        float blinkAt;
        int pose;
        SpriteRenderer[] stars;
        bool useVertical;

        static Sprite Frame(int id, int x, int y, int width, int height, int centre, int sole) =>
            HarborArt.TravelerFrame(id, new RectInt(x,y,width,height),centre,sole);

        static Sprite VFrame(int id, int x, int y, int width, int height, int centre, int sole) =>
            HarborArt.TravelerVerticalFrame(id, new RectInt(x,y,width,height),centre,sole);

        static Sprite[] SideFrames() => new[] {
            Frame(0,  79, 61,202,282,190,337),  // rest
            Frame(1, 426, 61,218,282,552,337),  // scarf in the wind
            Frame(2, 802, 61,209,282,914,337),  // blink
            Frame(3,1151, 94,223,249,1265,337), // guard
            Frame(4,  72,411,226,282,182,690),  // stride, contact, lift
            Frame(5, 445,411,221,285,551,690),
            Frame(6, 807,401,219,295,911,690),
            Frame(7,1157,407,228,289,1268,690),
            Frame(8,  80,763,221,293,187,1050),
            Frame(9, 429,749,226,307,542,1050),
            Frame(10,790,813,237,243,909,1050), // tuck
            Frame(11,1122,860,282,196,1256,1050) // fallen
        };

        static Sprite[] VerticalFrames() => new[] {
            VFrame(0,   62,  34, 177, 282,  152, 311), // down idle
            VFrame(1,  368,  34, 177, 282,  458, 311), // down step left
            VFrame(2,  673,  34, 178, 282,  764, 311), // down step right
            VFrame(3,  979,  34, 178, 282, 1069, 311), // down blink
            VFrame(4,   66, 378, 178, 282,  152, 655), // up idle
            VFrame(5,  372, 378, 178, 286,  456, 659), // up step left
            VFrame(6,  678, 378, 177, 286,  766, 659), // up step right
            VFrame(7,  965, 378, 196, 282, 1069, 655)  // up scarf breeze
        };

        internal static Sprite CampFrame(bool vertical,int index)
        {
            if(vertical) return (verticalFrames ??= VerticalFrames())[index];
            return (sideFrames ??= SideFrames())[index];
        }

        void Awake()
        {
            body = GetComponent<SpriteRenderer>();
            controller = GetComponent<PlayerController>();
            defense = GetComponent<HeroDefense>();
            health = GetComponent<PlayerHealth>();
            if (sideFrames == null || !sideFrames[0]) sideFrames = SideFrames();
            if (verticalFrames == null || !verticalFrames[0]) verticalFrames = VerticalFrames();
            body.sprite = sideFrames[0];
            footprint = BossArt.NewSprite(transform, "Traveler shadow", BossArt.Ellipse,
                new Color(.07f,.04f,.16f,.48f), body.sortingOrder - 1);
            footprint.transform.localPosition = new Vector3(0,-.42f,0);
            previous = transform.position;
            blinkAt = Time.time + 3.4f;
        }

        void UpdatePose()
        {
            Vector2 p = transform.position;
            Vector2 delta = p - previous;
            float distance = delta.magnitude;
            previous = p;

            var input = controller ? controller.MoveIntent : Vector2.zero;
            if (!defense) defense = GetComponent<HeroDefense>();
            bool rolling = defense && defense.Rolling;
            // Feed the committed direction through the normal pose selection so
            // standing still after a swing keeps the traveler facing the target.
            Vector2 attack = controller ? controller.AttackFacing : Vector2.zero;
            if (rolling) input = defense.RollDirection;
            else if (attack != Vector2.zero) input = attack;
            gait.Advance(input.x, input.y, rolling ? 0 : distance, Time.time);

            useVertical = false;
            if (health && health.isDead) { pose = 11; return; }
            if (defense && defense.Staggered)
            {
                // Brace, crumple, fall, then rise in two steps. Never rotate the collider.
                float t=defense.StaggerProgress;
                pose=t<.08f ? 3 : t<.18f ? 10 : t<.72f ? 11 : t<.86f ? 10 : 3;
                return;
            }
            if (rolling) { pose = 10; return; }
            if (defense && (defense.Countering || defense.Guarding) && !gait.Vertical)
            {
                pose = 3;
                return;
            }

            if (!gait.Vertical)
            {
                if (gait.Walking) { pose = 4 + gait.Step; return; }
                if (Time.time >= blinkAt)
                {
                    if (Time.time < blinkAt + .095f) { pose = 2; return; }
                    blinkAt = Time.time + 3.1f + Mathf.Repeat(Time.time, 1.6f);
                }
                pose = Mathf.Repeat(Time.time, 2.25f) < .62f ? 1 : 0;
                return;
            }

            useVertical = true;
            int rowBase = gait.Up ? 4 : 0;
            if (gait.Walking)
            {
                pose = rowBase + VerticalSteps[gait.Step];
                return;
            }
            if (!gait.Up)
            {
                if (Time.time >= blinkAt)
                {
                    if (Time.time < blinkAt + .095f) { pose = 3; return; }
                    blinkAt = Time.time + 3.1f + Mathf.Repeat(Time.time, 1.6f);
                }
                pose = 0;
            }
            else
            {
                pose = Mathf.Repeat(Time.time, 2.25f) < .62f ? 7 : 4;
            }
        }

        void StaggerStars()
        {
            bool show=defense && defense.Staggered && !health.isDead && !HarborWorld.Solo;
            if(!show && stars==null) return;
            if(stars==null) stars=new SpriteRenderer[4];
            for(int i=0;i<stars.Length;i++)
            {
                if(!stars[i]) stars[i]=BossArt.NewSprite(transform,"Dazed",BossArt.Square,
                    new Color(1,.84f,.32f),body.sortingOrder+2);
                var star=stars[i];
                star.enabled=show;
                if(!show) continue;
                float t=defense.StaggerProgress, angle=Time.time*6+i*1.571f;
                star.sortingLayerID=body.sortingLayerID;
                star.sortingOrder=body.sortingOrder+2;
                star.transform.localPosition=new Vector3(.38f*Mathf.Cos(angle),
                    (pose==11?.62f:.91f)+.082f*Mathf.Sin(angle),0);
                star.transform.localRotation=Quaternion.Euler(0,0,45);
                star.transform.localScale=Vector3.one*(.095f+.023f*Mathf.Sin(angle))*Mathf.Clamp01((1-t)*7);
            }
        }

        void LateUpdate()
        {
            if (Time.timeScale > 0) UpdatePose();
            body.sprite = useVertical ? verticalFrames[pose] : sideFrames[pose];
            bool combatPose = !useVertical && (pose == 3 || pose == 10 || pose == 11);
            body.flipX = combatPose && controller ? controller.FacingLeft : gait.Left;
            StaggerStars();
            footprint.sortingLayerID = body.sortingLayerID;
            footprint.sortingOrder = body.sortingOrder - 1;
            float shadowW = !useVertical && pose == 11 ? 1.2f : !useVertical && pose == 10 ? .68f : .84f;
            footprint.transform.localScale = new Vector3(shadowW, .22f, 1);
        }
    }
}
