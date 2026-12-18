namespace Cinderport
{
    // Chapter 1 boss first-victory illustrations and journal gallery catalog.
    // Unlock state derives directly from existing quest/inland flags so older saves stay compatible.
    public static class HarborAftermath
    {
        public const int SecretOffset = 7, TrialOffset = SecretOffset + 2, CoastOffset = TrialOffset + 3, Knight = CoastOffset + 3, Bellmaw = Knight + 1, Count = Bellmaw + 1;
        public const int Kiln = 0, Tide = 1, InlandOffset = 2;

        public readonly struct Entry
        {
            public readonly int id;
            public readonly HarborSong battle;
            public readonly string art, place, title, caption;

            public Entry(int id, HarborSong battle, string art, string place, string title, string caption)
            {
                this.id = id;
                this.battle = battle;
                this.art = art;
                this.place = place;
                this.title = title;
                this.caption = caption;
            }
        }

        public static readonly Entry[] All = {
            new Entry(0, HarborSong.Ironheart, "AftermathKiln", "West Kiln", "A flame to carry", "\"I thought it would burn.\""),
            new Entry(1, HarborSong.Undertow, "AftermathTide", "Tide Shrine", "The moon held still", "\"The moon held still.\""),
            new Entry(2, HarborSong.CrownBounce, "AftermathSlime", "Slime King's Hall", "It almost fits", "\"It almost fits.\""),
            new Entry(3, HarborSong.VeilWaltz, "AftermathGhost", "Ghost Court", "Morning watch", "\"Morning watch. At last.\""),
            new Entry(4, HarborSong.Shattertide, "AftermathCrystal", "Crystal Keep", "It followed me home", "\"It followed me home.\""),
            new Entry(5, HarborSong.BriarReel, "AftermathBriar", "Briar Keep", "One drop", "\"One drop. Then another.\""),
            new Entry(6, HarborSong.SilkSnare, "AftermathSpider", "Spider Den", "Wheels on the road", "\"Wheels on the road again.\""),
            new Entry(7, HarborSong.CopperPulse, "AftermathCopper", "Prism Mine", "The bell below", "The last tick sounded like a knock."),
            new Entry(8, HarborSong.Eclipse, "AftermathMoon", "Moonvault", "A thread of sky", "For one minute, every star went still."),
            new Entry(9, HarborSong.Undertoll, "AftermathKael","Keelgrave","All aboard","Kael counts the passengers twice. This time the captain makes it home."),
            new Entry(10, HarborSong.EventHorizon, "AftermathLuna","Starfall Vault","An open sky","Luna closes her atlas. The last star finds its own way back."),
            new Entry(11, HarborSong.ThornDance, "AftermathAria","Thornheart","The first bloom","Aria leaves the collar in the moss. The grove can breathe again."),
            new Entry(12, HarborSong.Breakers, "AftermathSaltback","Amber Shoals","True north","All three needles turn together. The old shell slips beneath the foam."),
            new Entry(13, HarborSong.Airmail, "AftermathGull","The Sunken Hold","Last delivery","One dry letter. The gull knows the way."),
            new Entry(14, HarborSong.Starwake, "AftermathRay","Starlit Breakwater","A second sky","The lamps go out one by one. The stars keep swimming."),
            new Entry(Knight, HarborSong.Vigil, "AftermathKnight","The Last Ferry","Your turn now",
                "His sister's note is folded into the boat.  \"I'm home, big brother. Your turn.\""),
            new Entry(Bellmaw, HarborSong.Soundings, "AftermathBellmaw","Last Watch Atoll","An unbroken voice",
                "She sings again. This time there is no iron in the sound.")
        };

        // One response per companion, in gallery order. Only a first win queues a line.
        static readonly string[,] Reflections = {
            { "My hands are warm. I haven't even taken my gloves off.", "See the blue at the heart of that flame? Just like a star.", "I'll carry the coal a while. Let your hands rest." },
            { "I can take the ferry out past the reef again.", "Look down. You can see the whole moon between the waves.", "For a moment I could hear you breathing over the sea." },
            { "Should we put a chin strap on that crown?", "The little ones have elected a hat.", "Did you see him lift the brim so the little one could see?" },
            { "Go on, old watchman. I'll take the morning shift.", "I left a space for that sunrise in my sketchbook.", "I hope he gets to sleep in tomorrow." },
            { "That little red light has been riding on my shield.", "Hold the prism still. I want to sketch where the light falls.", "You can stop brushing your sleeve. It's only the light." },
            { "A sprout in a cup. My sister started her garden that way.", "One more drop and you can see the sky in that cup.", "Keep the roots wrapped in my scarf until we find soil." },
            { "Hear those wheels? I used to hate that rattle.", "I can draw the road all the way to market now.", "The medicine cart will get through before winter." },
            { "I knocked back. Silly, I know.", "I counted the space between ticks. The last one took longer.", "I kept my hand on the stone until the ticking stopped." },
            { "There. That's the star we steer by on the night crossing.", "For one whole minute I could have traced the sky by hand.", "I held my breath until the stars moved again." },
            { "Twelve. I counted twice. He was there both times.", "Kael never looked at the shore. He kept counting faces.", "Kael's hands finally stopped shaking." },
            { "Luna, leave a copy of that chart for the ferry, will you?", "I think I'll leave the last page of my atlas blank.", "Luna put her pencil down just to watch the sky." },
            { "Aria, I can carry that bell for the walk home.", "When the bell went quiet, I heard a bird in the grove.", "I was afraid to touch him. Then he leaned into my hand." },
            { "We used to steer by that shell on foggy days.", "Every needle points north again.", "Those barnacles must have tickled." },
            { "I know that seal. It's from the old pilot house.", "The wind will carry her straight to port.", "I hope someone still lives at that address." },
            { "Keep your oars still. Let her pass.", "My atlas is missing half the sky.", "Even her shadow shines." },
            { "He saved that seat for her all these years.", "One light in the window. One on the water.", "Look. He's buttoning his cloak for the walk home." },
            { "She kept the skiff afloat through the storm.", "I can feel the bass note in my boots.", "Listen. She's singing it for us again." }
        };

        public static string Reflection(int id, int speaker) =>
            (uint)id < Count && (uint)speaker < Reflections.GetLength(1) ? Reflections[id,speaker] : null;

        public static int ForHarborBoss(int bossIndex) =>
            bossIndex == 0 ? Kiln : bossIndex == 1 ? Tide : -1;

        public static int ForInlandBoss(int inlandBossId) =>
            (uint)inlandBossId < HarborProgress.InlandBossCount ? InlandOffset + inlandBossId : -1;

        public static bool Unlocked(HarborProgress p, int id)
        {
            if (p == null || (uint)id >= Count) return false;
            if (id == Kiln) return p.stage >= HarborProgress.Shrine;
            if (id == Tide) return p.stage >= HarborProgress.Collect;
            if (id == Knight) return p.knightFreed;
            if (id == Bellmaw) return p.bellmawFreed;
            if (id >= CoastOffset) return p.CoastWon(id-CoastOffset);
            if (id >= TrialOffset) return p.WonDepth(id-TrialOffset);
            if (id >= SecretOffset) return p.Fallen(id - SecretOffset);
            return p.InlandCleared(id - InlandOffset);
        }

        public static int UnlockedCount(HarborProgress p)
        {
            int n = 0;
            for (int i = 0; i < Count; i++)
                if (Unlocked(p, i)) n++;
            return n;
        }
    }
}
