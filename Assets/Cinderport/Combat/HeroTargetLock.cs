using UnityEngine;
using UnityEngine.InputSystem;

namespace Cinderport
{
    // Free movement is independent of aim. Only scan when acquiring or switching.
    [DefaultExecutionOrder(-70)]
    internal sealed class HeroTargetLock : MonoBehaviour
    {
        static HeroTargetLock current;
        static Sprite reticle;
        readonly Collider2D[] hits = new Collider2D[160];
        Component foe;
        Collider2D body;
        SpriteRenderer marker;
        bool stickReady;
        int? retargetScene;
        float markerHeight;
        float blocked;
        bool Valid => body && body.enabled && body.gameObject.activeInHierarchy && HarborCompanionCombat.IsValidHostile(foe);
        internal static Component Target => current && current.Valid ? current.foe : null;

        internal static bool TryDirection(Vector3 origin, out Vector2 direction)
        {
            direction = Target ? ((Vector2)(current.body.bounds.center - origin)).normalized : Vector2.zero;
            return direction != Vector2.zero;
        }

        void OnEnable() => current = this;
        void OnDisable()
        {
            Release();
            if (current == this) current = null;
        }

        void Release()
        {
            retargetScene = null;
            foe = null;
            body = null;
            blocked = 0;
            if (marker) marker.enabled = false;
        }

        // Wait until the whole strike has resolved. A cleave can remove several candidates.
        internal static void Killed(Component victim)
        {
            if (!current || current.foe != victim) return;
            current.Release();
            if (HarborSettings.AutoLock && HarborWorld.Current)
                current.retargetScene = HarborWorld.Current.GetInstanceID();
        }

        static bool Visible(Camera cam, Vector3 p)
        {
            if (!cam) return false;
            var v = cam.WorldToViewportPoint(p);
            return v.z > 0 && v.x > 0 && v.y > 0 && v.x < 1 && v.y < 1;
        }

        void Pick(Vector2 aim, bool switching, float radius=10f)
        {
            Vector2 here = transform.position;
            Vector2 origin = switching ? (Vector2)body.bounds.center : here;
            var cam = Camera.main;
            float best = float.MaxValue;
            int n = Physics2D.OverlapCircleNonAlloc(here, radius, hits);
            Component pick = null;
            Collider2D collider = null;
            for (int i=0; i<n; ++i)
            {
                var hit = hits[i];
                var enemy = ArmoryStrike.Target(hit);
                if (enemy == foe || !HarborCompanionCombat.IsValidHostile(enemy) || !Visible(cam, hit.bounds.center)) continue;
                Vector2 delta = (Vector2)hit.bounds.center - origin;
                float alignment = Vector2.Dot(aim.normalized, delta.normalized);
                if (switching && alignment < .38f) continue;
                float cost = delta.magnitude - alignment * (switching ? 6 : 3);
                if (cost >= best || !ArmoryStrike.Visible(here, hit, enemy)) continue;
                best = cost;
                pick = enemy;
                collider = hit;
            }
            if (!pick) return;
            body = collider;
            foe = pick;
            markerHeight = foe is WayfarerEnemy spirit && !spirit.ChapterBoss ? 1.54f : body.bounds.extents.y + .4f;
            blocked = 0;
            if (!marker)
            {
                if (!reticle) reticle = CompanionFlourish.Glyph("Focus", "....#....","...#.#...","..#...#..",
                    ".#.....#.","#...#...#",".#.....#.","..#...#..","...#.#...","....#....");
                marker = BossArt.NewSprite(transform,"Focus",reticle,new Color(1,.87f,.36f),54);
                marker.transform.localScale = Vector3.one * .48f;
            }
        }

        void Update()
        {
            var game = HarborGame.Instance;
            if (!InlandCombat.PlayerAlive || (game && game.Busy)) { Release(); return; }
            // The first frame back from the title card suppresses attacks. A
            // distinct lock press on the playable quay is safe to accept.
            bool openingLock = Time.timeScale>0 && game && !game.InMenu && game.UsingWatchKit &&
                game.Interface && game.Interface.IsPlaying && HarborSettings.LockPressed;
            if ((HarborGame.Blocked && !openingLock) || (game && game.Interface && !game.Interface.IsPlaying))
            {
                if (marker) marker.enabled = false;
                stickReady = false;
                return;
            }
            if (retargetScene.HasValue)
            {
                bool resume=HarborWorld.Current && retargetScene.Value==HarborWorld.Current.GetInstanceID();
                retargetScene=null;
                if (HarborSettings.LockPressed) return;
                if (resume && HarborSettings.AutoLock) Pick(Vector2.zero,false,7f);
                stickReady=false;
            }
            // Keep an existing lock across the short dive. The disabled hurtbox
            // cannot be targeted again until Bellmaw breaks the surface.
            if (foe is WayfarerEnemy whale && whale && whale.isActiveAndEnabled && whale.Submerged)
            {
                if (marker) marker.enabled=false;
                if (HarborSettings.LockPressed) Release();
                return;
            }
            if (!Valid) Release();
            var pad = Gamepad.current;
            Vector2 stick = pad == null ? Vector2.zero : pad.rightStick.ReadValue();
            if (HarborSettings.LockPressed)
            {
                if (foe) { Release(); return; }
                Vector2 aim = stick;
                if (Keyboard.current != null && Keyboard.current[HarborSettings.LockKey].wasPressedThisFrame &&
                    Mouse.current != null && Camera.main)
                    aim = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue()) - transform.position;
                Pick(aim, false);
                stickReady = false;
                if (!foe && game) game.Notify("No enemy in sight.");
            }
            if (!foe) return;
            if (stick.sqrMagnitude < .12f) stickReady = true;
            if (stickReady && stick.sqrMagnitude > .5f)
            {
                Pick(stick, true);
                stickReady = false;
            }
            Vector2 here = transform.position;
            if (((Vector2)body.bounds.center - here).sqrMagnitude > 144) { Release(); return; }
            blocked = Visible(Camera.main,body.bounds.center) && ArmoryStrike.Visible(here,body,foe)
                ? 0 : blocked + Time.deltaTime;
            if (blocked > .35f) { Release(); return; }
            marker.enabled = true;
        }

        void LateUpdate()
        {
            if (marker && marker.enabled && body)
                marker.transform.position = body.bounds.center + Vector3.up * (markerHeight + .04f * Mathf.Sin(Time.time * 6));
        }
    }
}
