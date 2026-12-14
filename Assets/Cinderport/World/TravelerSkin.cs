using UnityEngine;

namespace Cinderport
{
    // Keep the controller, aim, hit box, shield tint and hit flash on the original
    // renderer. Apply hand-aligned 4-directional poses after the Animator, before roll echoes.
    [DefaultExecutionOrder(-50), DisallowMultipleComponent]
    public sealed class TravelerSkin : MonoBehaviour
    {
        enum Facing { Side, Down, Up }
        static readonly int[] VerticalSteps = { 0, 1, 0, 2 };

        static Sprite[] sideFrames;
        static Sprite[] verticalFrames;
        SpriteRenderer body, footprint;
        HeroDefense defense;
        PlayerHealth health;
        Vector2 previous;
        Facing facing = Facing.Side;
        float stride, holdStep, blinkAt;
        int pose;
        bool useVertical;
        public bool VerticalFacing => useVertical;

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

        void Awake()
        {
            body = GetComponent<SpriteRenderer>();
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

            // Dedicated combat/status poses always use side silhouettes.
            if (health && health.isDead) { useVertical = false; pose = 11; return; }
            if (defense && defense.Rolling) { useVertical = false; pose = 10; return; }
            if (defense && (defense.Guarding || defense.Countering)) { useVertical = false; pose = 3; return; }

            // Measure real motion rather than pressed keys to avoid running in place against walls.
            if (distance > .001f && distance < 1.5f)
            {
                if (Mathf.Abs(delta.y) > Mathf.Abs(delta.x) * 1.1f)
                    facing = delta.y > 0f ? Facing.Up : Facing.Down;
                else if (Mathf.Abs(delta.x) > .0005f)
                    facing = Facing.Side;

                float cycle = facing == Facing.Side ? 6f : 4f;
                float stepLen = facing == Facing.Side ? .38f : .34f;
                stride = Mathf.Repeat(stride + distance / stepLen, cycle);
                holdStep = Time.time + .055f;
            }

            if (facing == Facing.Side)
            {
                useVertical = false;
                if (Time.time < holdStep) { pose = 4 + ((int)stride % 6); return; }
                stride = 0;
                if (Time.time >= blinkAt)
                {
                    if (Time.time < blinkAt + .095f) { pose = 2; return; }
                    blinkAt = Time.time + 3.1f + Mathf.Repeat(Time.time, 1.6f);
                }
                pose = Mathf.Repeat(Time.time, 2.25f) < .62f ? 1 : 0;
                return;
            }

            useVertical = true;
            int rowBase = facing == Facing.Up ? 4 : 0;
            if (Time.time < holdStep)
            {
                pose = rowBase + VerticalSteps[(int)stride % VerticalSteps.Length];
                return;
            }
            stride = 0;
            if (facing == Facing.Down)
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

        void LateUpdate()
        {
            if (Time.timeScale > 0) UpdatePose();
            body.sprite = useVertical ? verticalFrames[pose] : sideFrames[pose];
            if (useVertical) body.flipX = false;
            footprint.sortingLayerID = body.sortingLayerID;
            footprint.sortingOrder = body.sortingOrder - 1;
            float shadowW = !useVertical && pose == 11 ? 1.2f : !useVertical && pose == 10 ? .68f : .84f;
            footprint.transform.localScale = new Vector3(shadowW, .22f, 1);
        }
    }
}
