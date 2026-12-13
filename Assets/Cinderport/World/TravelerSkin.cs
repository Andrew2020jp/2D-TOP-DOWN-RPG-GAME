using UnityEngine;

namespace Cinderport
{
    // Keep the controller, aim, hit box, shield tint and hit flash on the original
    // renderer. Apply hand-aligned poses after the Animator, before roll echoes.
    [DefaultExecutionOrder(-50), DisallowMultipleComponent]
    public sealed class TravelerSkin : MonoBehaviour
    {
        static Sprite[] frames;
        SpriteRenderer body, footprint;
        HeroDefense defense;
        PlayerHealth health;
        Vector2 previous;
        float stride, holdStep, blinkAt;
        int pose;

        static Sprite Frame(int id, int x, int y, int width, int height, int centre, int sole) =>
            HarborArt.TravelerFrame(id, new RectInt(x,y,width,height),centre,sole);

        static Sprite[] Frames() => new[] {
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

        void Awake()
        {
            body = GetComponent<SpriteRenderer>();
            defense = GetComponent<HeroDefense>();
            health = GetComponent<PlayerHealth>();
            if (frames == null || !frames[0]) frames = Frames();
            body.sprite = frames[0];
            footprint = BossArt.NewSprite(transform, "Traveler shadow", BossArt.Ellipse,
                new Color(.07f,.04f,.16f,.48f), body.sortingOrder - 1);
            footprint.transform.localPosition = new Vector3(0,-.42f,0);
            previous = transform.position;
            blinkAt = Time.time + 3.4f;
        }

        int ChoosePose()
        {
            Vector2 p = transform.position;
            float distance = Vector2.Distance(p, previous);
            previous = p;
            if (health && health.isDead) return 11;
            if (defense && defense.Rolling) return 10;
            if (defense && (defense.Guarding || defense.Countering)) return 3;
            // Measure motion rather than pressed keys. This avoids running in place
            // against walls and duplicate steps on high refresh rate displays.
            if (distance > .001f && distance < 1.5f)
            {
                stride = Mathf.Repeat(stride + distance / .38f,6);
                holdStep = Time.time + .055f;
            }
            if (Time.time < holdStep) return 4 + (int)stride;
            stride = 0;
            if (Time.time >= blinkAt)
            {
                if (Time.time < blinkAt + .095f) return 2;
                blinkAt = Time.time + 3.1f + Mathf.Repeat(Time.time,1.6f);
            }
            return Mathf.Repeat(Time.time,2.25f) < .62f ? 1 : 0;
        }

        void LateUpdate()
        {
            if (Time.timeScale > 0) pose = ChoosePose();
            body.sprite = frames[pose];
            footprint.sortingLayerID = body.sortingLayerID;
            footprint.sortingOrder = body.sortingOrder - 1;
            footprint.transform.localScale = new Vector3(pose == 11 ? 1.2f : pose == 10 ? .68f : .84f,.22f,1);
        }
    }
}
