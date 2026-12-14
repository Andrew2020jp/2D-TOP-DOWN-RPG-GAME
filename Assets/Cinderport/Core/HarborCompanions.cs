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
    }
}
