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
        static Sprite[] breakFrames;
        static Sprite[] counterFrames;
        SpriteRenderer body, footprint;
        PlayerController controller;
        HeroDefense defense;
        PlayerHealth health;
        Vector2 previous;
        TravelerGait gait;
        float blinkAt;
        int pose;
        int breakPose = -1;
        int counterPose = -1;
        CounterPoseArt counterArt;
        TravelerDrink drink;
        bool sipping, sipLeft;
        int counterWeapon;
        bool counterLeft;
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

        // Keep each planted foot at the same height. The last three entries are
        // small pivot variations on the kneel and rise, never shifts to the body.
        static Sprite[] BreakFrames()
        {
            int[] tops = { 60,65,69,94,435,449,475,508,841,789,784,765 };
            Sprite At(int id,int cell,int centre,int sole) =>
                HarborArt.TravelerBreakFrame(id,new RectInt(cell%4*362,tops[cell],362,sole+10-tops[cell]),centre,sole);
            return new[] {
                At(0,0,190,340), At(1,1,577,340), At(2,2,919,340), At(3,3,1248,340),
                At(4,4,175,684), At(5,5,532,686), At(6,6,889,686), At(7,7,1253,685),
                At(8,8,187,1049), At(9,9,532,1047), At(10,10,899,1049), At(11,11,1262,1048),
                At(12,5,537,685), At(13,5,529,687), At(14,10,908,1049)
            };
        }

        // Normalized timing keeps hit stop, pause and recovery tied to combat time.
        static readonly (float until,int frame)[] BreakSequence = {
            (.045f,0), (.105f,1), (.16f,2), (.21f,3), (.25f,4), (.29f,5), (.33f,6),
            (.44f,7), (.49f,8), (.54f,5), (.60f,4), (.64f,12), (.68f,13), (.73f,5),
            (.79f,9), (.85f,10), (.89f,14), (.94f,10), (1f,11)
        };

        static int StaggerFrame(float progress)
        {
            foreach (var step in BreakSequence)
                if (progress < step.until) return step.frame;
            return 11;
        }

        // The sword crosses the nominal column boundaries in both the high
        // and low cuts. Keep the entire blade and anchor the stance at the boots.
        static Sprite[] CounterFrames()
        {
            Sprite At(int id, int left, int right, int centre, int sole) => HarborArt.TravelerCounterFrame(id,
                new RectInt(left, id / 4 * 362, right - left, 362), centre, sole);
            return new[] {
                At(0,60,310,179,337), At(1,370,748,510,337), At(2,748,1050,888,337), At(3,1140,1430,1262,337),
                At(4,60,310,185,694), At(5,370,725,546,686), At(6,725,1040,900,694), At(7,1130,1420,1268,694),
                At(8,60,320,178,1055), At(9,360,750,517,1064), At(10,750,1110,899,1054), At(11,1140,1440,1266,1055)
            };
        }

        internal static Sprite ChallengePose(bool ready)
        {
            if(counterFrames==null || !counterFrames[0]) counterFrames=CounterFrames();
            return counterFrames[ready?3:0];
        }

        void CounterPose()
        {
            counterWeapon = defense.CounterWeapon;
            if (counterWeapon == HarborArmory.Sword && (counterFrames == null || !counterFrames[0]))
                counterFrames = CounterFrames();
            var dir = defense.CounterDirection;
            int row = dir == Vector2.zero ? (gait.Vertical ? (gait.Up ? 8 : 4) : 0)
                : Mathf.Abs(dir.y) >= Mathf.Abs(dir.x) ? (dir.y > 0 ? 8 : 4) : 0;
            counterLeft = row == 0 && (dir == Vector2.zero ? gait.Left : dir.x < 0);
            // Damage lands on press. Anticipation belongs to the perfect guard,
            // so even a same-frame counter goes straight to the forward cut.
            float t = defense.CounterProgress;
            float extend = counterWeapon switch {
                HarborArmory.KilnHammer => .23f,
                HarborArmory.TwinDaggers => .26f,
                HarborArmory.Spear => .54f,
                HarborArmory.Bow => .32f,
                HarborArmory.GoldGun => .25f,
                _ => .4f
            };
            counterPose = row + (!defense.Countering ? 0 : t < extend ? 1 : t < .72f ? 2 : 3);
        }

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
            if (breakFrames == null || !breakFrames[0]) breakFrames = BreakFrames();
            body.sprite = sideFrames[0];
            footprint = BossArt.NewSprite(transform, "Traveler shadow", BossArt.Ellipse,
                new Color(.07f,.04f,.16f,.48f), body.sortingOrder - 1);
            footprint.transform.localPosition = new Vector3(0,-.42f,0);
            if(!GetComponent<HarborFootfalls>()) gameObject.AddComponent<HarborFootfalls>();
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
            else if (HeroTargetLock.TryDirection(transform.position, out var facing)) input = facing;
            gait.Advance(input.x, input.y, rolling ? 0 : distance, Time.time);

            useVertical = false;
            breakPose = -1;
            counterPose = -1;
            if (health && health.isDead) { pose = 11; return; }
            if (defense && defense.Staggered)
            {
                breakPose = StaggerFrame(defense.StaggerProgress);
                return;
            }
            if (rolling) { pose = 10; return; }
            if (defense && defense.Drinking) { pose=0; return; }
            if (defense && (defense.Countering || (defense.CounterReady && defense.Guarding)) && !HarborWorld.Solo)
            {
                CounterPose();
                return;
            }
            if (defense && defense.Guarding && !gait.Vertical)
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
                pose = Mathf.Repeat(Time.time, health && health.Life*3<=health.MaxLife ? .84f : 2.25f) < .50f ? 1 : 0;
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
                pose = Mathf.Repeat(Time.time, health && health.Life*3<=health.MaxLife ? .84f : 2.25f) < .50f ? 7 : 4;
            }
        }

        void StaggerStars()
        {
            bool show=breakPose>=0 && defense && defense.Staggered && !health.isDead && !HarborWorld.Solo;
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
                float lean=breakPose==7 || breakPose==8 ? .29f : .12f;
                star.transform.localPosition=new Vector3((body.flipX?-lean:lean)+.38f*Mathf.Cos(angle),
                    body.sprite.bounds.max.y+.10f+.082f*Mathf.Sin(angle),0);
                star.transform.localRotation=Quaternion.Euler(0,0,45);
                star.transform.localScale=Vector3.one*(.095f+.023f*Mathf.Sin(angle))*Mathf.Clamp01((1-t)*7);
            }
        }

        internal void FinishDrink(int kind)
        {
            drink ??= new TravelerDrink(body);
            drink.Restore(kind);
        }

        void LateUpdate()
        {
            if (Time.timeScale > 0) UpdatePose();
            bool grip = counterPose >= 0 && counterWeapon != HarborArmory.Sword;
            body.sprite = grip ? CounterPoseArt.Frame(counterPose,counterWeapon) : counterPose >= 0 ? counterFrames[counterPose] :
                breakPose>=0 ? breakFrames[breakPose] : useVertical ? verticalFrames[pose] : sideFrames[pose];
            bool combatPose = !useVertical && (pose == 3 || pose == 10 || pose == 11);
            body.flipX = counterPose >= 0 ? counterLeft :
                breakPose>=0 ? defense.BreakFacingLeft : combatPose && controller ? controller.FacingLeft : gait.Left;
            bool canShowDrink = defense && health && !health.isDead && !HarborWorld.Solo &&
                !(HarborGame.Instance && HarborGame.Instance.Busy);
            drink?.DrawRecovery(body,canShowDrink);
            if (canShowDrink && defense.Drinking)
            {
                if (!sipping) sipLeft=gait.Vertical && controller ? controller.FacingLeft : gait.Left;
                sipping=true;
                body.flipX=sipLeft;
                drink ??= new TravelerDrink(body);
                drink.Draw(body,1-defense.DrinkRemaining,defense.DrinkKind);
            }
            else if (canShowDrink && sipping && drink.ReturnProgress < 1 && !defense.HoldsAttacks &&
                (!controller || controller.AttackFacing == Vector2.zero))
            {
                body.flipX=sipLeft;
                drink.Draw(body,1,defense.DrinkKind,returning:true);
            }
            else
            {
                sipping=false;
                drink?.Hide();
            }
            if (grip)
            {
                counterArt ??= new CounterPoseArt(transform);
                counterArt.Draw(body,counterWeapon,counterPose,defense.CounterProgress,defense.CounterDirection);
            }
            else counterArt?.Hide();
            StaggerStars();
            footprint.sortingLayerID = body.sortingLayerID;
            footprint.sortingOrder = body.sortingOrder - 1;
            float shadowW = !useVertical && pose == 11 ? 1.2f : !useVertical && pose == 10 ? .68f : .84f;
            if (counterPose >= 0) shadowW = counterPose % 4 == 1 ? 1.04f : .9f;
            if (breakPose>=0)
            {
                // Keep the shadow planted through the breathing and tremor frames.
                float t = defense.StaggerProgress;
                float kneel = Mathf.InverseLerp(.16f,.29f,t) * Mathf.InverseLerp(.85f,.73f,t);
                shadowW = Mathf.Lerp(.84f,1.16f,kneel);
            }
            footprint.transform.localScale = new Vector3(shadowW, .22f, 1);
        }
    }
}
