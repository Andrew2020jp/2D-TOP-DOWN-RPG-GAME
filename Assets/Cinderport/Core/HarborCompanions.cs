namespace Cinderport
{
    // Three recruitable companions (Kael, Luna, Aria), their encounter CGs,
    // home locations, and dialogue. Pure C# so logic tests run outside Unity.
    public static class HarborCompanions
    {
        public const int Count = HarborProgress.CompanionCount;
        public const int Kael = 0, Luna = 1, Aria = 2;
        public const int ActionBase = 90;

        public static bool IsAction(int id) => (uint)(id - ActionBase) < Count;
        public static int FromAction(int id) => id - ActionBase;

        public readonly struct Profile
        {
            public readonly int id, order, indoorRoom;
            public readonly string key, name, role, scene, location;
            public readonly string cgArt, cgTitle, cgCaption, bio, hint;
            public readonly string[] recruitLines, chatLines;
            public readonly float defaultX, defaultY;

            public Profile(
                int id, string key, string name, string role,
                string scene, string location, int indoorRoom,
                float defaultX, float defaultY, int order,
                string cgArt, string cgTitle, string cgCaption,
                string bio, string hint,
                string[] recruitLines, string[] chatLines)
            {
                this.id = id;
                this.key = key;
                this.name = name;
                this.role = role;
                this.scene = scene;
                this.location = location;
                this.indoorRoom = indoorRoom;
                this.defaultX = defaultX;
                this.defaultY = defaultY;
                this.order = order;
                this.cgArt = cgArt;
                this.cgTitle = cgTitle;
                this.cgCaption = cgCaption;
                this.bio = bio;
                this.hint = hint;
                this.recruitLines = recruitLines;
                this.chatLines = chatLines;
            }
        }

        public static readonly Profile[] All = {
            new Profile(
                Kael, "Kael", "Kael", "Ferry Vanguard",
                "Eastwatch", "Eastwatch Ferry", -1,
                6.32f, 5.58f, 2,
                "RecruitKael", "Eastwatch Ferry   /   An Oar and a Shield",
                "\"Grab on! The tide waits for no one, and neither does a good shield.\"",
                "A cheerful shield-bearer who keeps the Eastwatch crossing clear and loves an open road.",
                "Find Kael beside the northeast ferry in Eastwatch.",
                new[] {
                    "Whoa, steady on those planks! I'm Kael. I keep the Eastwatch landing clear of slimes and stray driftwood.",
                    "Heading across the bay or down the inland roads? Bring me along. My round shield's built for rough trails."
                },
                new[] {
                    "My shield's polished and my boots are dry. Ready to head back out whenever you are!"
                }),
            new Profile(
                Luna, "Luna", "Luna", "Star Cartographer",
                "Cinderport", "Star House, Cinderport", 2,
                233.1f, .62f, -5,
                "RecruitLuna", "Star House   /   Charting the Reef",
                "\"Every reef has a bright line through it, if you read the stars right.\"",
                "An astronomer who maps sea-lanes from Star House, tracing constellations over Cinderport.",
                "Find Luna inside Star House in Cinderport.",
                new[] {
                    "Hold on, don't nudge the brass globe—there. That constellation lines up straight with Cinderport's lighthouse.",
                    "I'm Luna. I've been charting the reefs from this loft long enough. Let me walk the real roads with you."
                },
                new[] {
                    "I finished copying the star tables. Say the word and I'll pack my staff."
                }),
            new Profile(
                Aria, "Aria", "Aria", "Clinic Herbalist",
                "Cinderport", "Mint Garden, Cinderport", -1,
                32.85f, .94f, -5,
                "RecruitAria", "Mint Garden   /   After the Rain",
                "\"Hold still. A clean wrap and a bell's chime will keep you on your feet.\"",
                "A gentle herbalist who tends scraped travelers beside the Mint Garden apothecary.",
                "Find Aria beside the apothecary in Mint Garden, Cinderport.",
                new[] {
                    "Oh! You've got rain on your cloak and dust on your boots. Sit a moment—I'm Aria, from the clinic.",
                    "I keep spare bandages and my little brass bell wherever I go. If you'd like company on the road, just ask."
                },
                new[] {
                    "Fresh mint is steeped and my satchel's packed. I'd love to walk with you again."
                })
        };

        public static bool HomeInScene(int id, string scene) =>
            (uint)id < Count && All[id].scene == scene;

        public readonly struct CombatSpec
        {
            public readonly string skillName, skillSummary;
            public readonly float detectRange, engageRange, windup, active, recover;

            public CombatSpec(string skillName, string skillSummary,
                float detectRange, float engageRange, float windup, float active, float recover)
            {
                this.skillName = skillName;
                this.skillSummary = skillSummary;
                this.detectRange = detectRange;
                this.engageRange = engageRange;
                this.windup = windup;
                this.active = active;
                this.recover = recover;
            }
        }

        public static readonly CombatSpec[] Combat = {
            new CombatSpec("Shield Bash", "Melee shield charge with heavy knockback", 4.6f, 1.55f, .12f, .20f, .14f),
            new CombatSpec("Starlight Bolt", "Ranged homing starlight magic bolt", 7.8f, 7.8f, .14f, .22f, .14f),
            new CombatSpec("Mending Chime", "Restores HP & MP when the hero is hurt", 6.5f, 6.5f, .14f, .24f, .16f)
        };

        public const float SecondaryCooldown = 8f;

        public static readonly string[] SkillNames = {
            Combat[Kael].skillName, "Ground Slam", "Trail Pace",
            Combat[Luna].skillName, "Moonfrost", "Clear Mind",
            Combat[Aria].skillName, "Resonance", "Tender Care"
        };

        public static int AttackDamage(int id, int companionLevel)
        {
            int lv = companionLevel < 1 ? 1 : companionLevel;
            if (id == Kael) return 1 + lv / 6;         // 1 (Lv 1-5), 2 (Lv 6-11), 3 (Lv 12+)
            if (id == Luna) return 1 + (lv + 2) / 6;   // 1 (Lv 1-3), 2 (Lv 4-9),  3 (Lv 10+)
            if (id == Aria) return 1;                   // Resonance pulse
            return 0;
        }

        public static float ActionCooldown(int id, int companionLevel)
        {
            int steps = System.Math.Max(0, System.Math.Min(14, companionLevel - 1));
            if (id == Kael) return 2.4f - .03f * steps;
            if (id == Luna) return 2.6f - .05f * steps;
            if (id == Aria) return 9.5f - .15f * steps;
            return 3f;
        }

        public static float BashForce(int level) => 11f + .5f * (level - 1);
        public static float BoltSpeed(int level) => 10.5f + .3f * (level - 1);
        public static int AriaHealAmount(int companionLevel) => companionLevel >= 10 ? 2 : 1;
        public static float AriaManaRestore(int companionLevel) => 4 + (companionLevel - 1) / 3;
    }

    // 4-beat gait for 3x3 companion sheets:
    // Row 0 (0..2) = side 3/4 right (flipX for left)
    // Row 1 (3..5) = front down
    // Row 2 (6..8) = back up
    // Every direction alternates 0 -> 1 -> 0 -> 2 so no foot ever repeats twice in a row.
    public struct CompanionGait
    {
        static readonly int[] Cycle = { 0, 1, 0, 2 };
        enum Facing { Right, Left, Down, Up }
        Facing facing, pendingFacing;
        float fraction, holdUntil, turnAt;
        int step;

        public bool Walking { get; private set; }
        public bool FlipX => facing == Facing.Left;
        public int Row => facing == Facing.Down ? 1 : facing == Facing.Up ? 2 : 0;
        public int Column => Walking ? Cycle[step] : 0;
        public int Frame => Row * 3 + Column;
        // Neutral poses pass over the planted foot. Extended poses take the weight.
        public float StepPhase => step + fraction;

        void Rest()
        {
            step = 0;
            fraction = holdUntil = 0;
        }

        public void SetFacing(float x, float y)
        {
            if (x * x + y * y <= .0001f) return;
            bool vertical = System.Math.Abs(y) > System.Math.Abs(x) * 1.1f;
            var next = vertical ? (y > 0 ? Facing.Up : Facing.Down)
                                : (x < 0 ? Facing.Left : Facing.Right);
            if (next != facing) Rest();
            facing = next;
        }

        public void Advance(float dx, float dy, float distance, float now)
        {
            bool moving = dx * dx + dy * dy > .00001f;
            if (moving)
            {
                var next = Direction(dx, dy);
                if (next != facing) Rest();
                facing = next;
            }
            Step(moving, distance, .44f, now);
        }

        Facing Direction(float x, float y)
        {
            bool vertical = System.Math.Abs(y) * (Row != 0 ? 1.18f : 1f) >= System.Math.Abs(x);
            return vertical ? (y > 0 ? Facing.Up : Facing.Down)
                            : (x < 0 ? Facing.Left : Facing.Right);
        }

        // AI steering includes momentary sideways pushes from other bodies.
        // Only commit sustained turns, carrying the same foot through the turn.
        public void Follow(float vx, float vy, float distance, float now)
        {
            float speed = (float)System.Math.Sqrt(vx * vx + vy * vy);
            bool moving = speed >= (Walking ? .15f : .30f);
            if (moving && distance > .001f)
            {
                var next = Direction(vx, vy);
                if (next != pendingFacing)
                {
                    pendingFacing = next;
                    turnAt = now + .10f;
                }
                if (!Walking || now >= turnAt) facing = next;
            }
            // Shorter steps at a stroll keep feet moving even on a light stick tilt.
            Step(moving, distance, System.Math.Min(.44f, .12f + .08f * speed), now);
        }

        void Step(bool moving, float distance, float stride, float now)
        {
            if (moving && distance > .001f && distance < 1.5f)
            {
                fraction += distance / stride;
                int frames = (int)fraction;
                if (frames > 0)
                {
                    fraction -= frames;
                    step = (step + frames) & 3;
                }
                holdUntil = now + .095f;
            }
            Walking = moving && now < holdUntil;
            if (!Walking) Rest();
        }
    }

    // Pure geometry helpers for companion spacing and anti-stacking separation.
    public static class CompanionSpacing
    {
        public const float BodyRadius = .26f;
        public const float MinSeparation = .88f;
        public const float TrailSpacing = 1.04f;

        // Computes separated candidate offsets behind a facing direction for up to 3 companions.
        // Guaranteed pairwise distance >= MinSeparation and distance from origin >= 0.92.
        public static void IdleFan(float faceX, float faceY, int count, float[] outX, float[] outY)
        {
            float len = (float)System.Math.Sqrt(faceX * faceX + faceY * faceY);
            float bx = len > .001f ? -faceX / len : -1f;
            float by = len > .001f ? -faceY / len : 0f;
            // Perpendicular vector
            float px = -by, py = bx;
            for (int i = 0; i < count; i++)
            {
                if (count == 1)
                {
                    outX[i] = bx * 1.04f;
                    outY[i] = by * 1.04f;
                }
                else if (count == 2)
                {
                    float side = i == 0 ? -.52f : .52f;
                    outX[i] = bx * 1.04f + px * side;
                    outY[i] = by * 1.04f + py * side;
                }
                else
                {
                    // Staggered column behind hero: strictly ordered by distance so
                    // walking forward never causes slot crossings, with pairwise separation >= 0.96.
                    if (i == 0) { outX[i] = bx * 1.02f; outY[i] = by * 1.02f; }
                    else if (i == 1) { outX[i] = bx * 1.90f - px * .48f; outY[i] = by * 1.90f - py * .48f; }
                    else { outX[i] = bx * 2.74f + px * .44f; outY[i] = by * 2.74f + py * .44f; }
                }
            }
        }

        static readonly int[,] Perms3 = {
            { 0, 1, 2 }, { 0, 2, 1 }, { 1, 0, 2 },
            { 1, 2, 0 }, { 2, 0, 1 }, { 2, 1, 0 }
        };

        // A small penalty for changing slots prevents repeated swaps where a
        // hairpin folds the trail over itself. Large reversals still win.
        public static void AssignSlots(int count, float[] posX, float[] posY, float[] slotX, float[] slotY,
            int[] assignment, float changeCost = 0)
        {
            if (count <= 0) return;
            if (count == 1) { assignment[0] = 0; return; }
            if (count == 2)
            {
                float keep = DistSq(posX[0], posY[0], slotX[0], slotY[0]) + DistSq(posX[1], posY[1], slotX[1], slotY[1]);
                float swap = DistSq(posX[0], posY[0], slotX[1], slotY[1]) + DistSq(posX[1], posY[1], slotX[0], slotY[0]);
                if (assignment[0] == 0) swap += 2 * changeCost;
                else keep += 2 * changeCost;
                assignment[0] = swap < keep ? 1 : 0;
                assignment[1] = swap < keep ? 0 : 1;
                return;
            }
            float best = float.MaxValue;
            int bestRow = 0;
            for (int r = 0; r < 6; r++)
            {
                int a = Perms3[r, 0], b = Perms3[r, 1], c = Perms3[r, 2];
                float cost = DistSq(posX[0], posY[0], slotX[a], slotY[a])
                           + DistSq(posX[1], posY[1], slotX[b], slotY[b])
                           + DistSq(posX[2], posY[2], slotX[c], slotY[c]);
                if (a != assignment[0]) cost += changeCost;
                if (b != assignment[1]) cost += changeCost;
                if (c != assignment[2]) cost += changeCost;
                if (cost < best) { best = cost; bestRow = r; }
            }
            assignment[0] = Perms3[bestRow, 0];
            assignment[1] = Perms3[bestRow, 1];
            assignment[2] = Perms3[bestRow, 2];
        }

        static float DistSq(float ax, float ay, float bx, float by)
        {
            float dx = ax - bx, dy = ay - by;
            return dx * dx + dy * dy;
        }
    }
}
