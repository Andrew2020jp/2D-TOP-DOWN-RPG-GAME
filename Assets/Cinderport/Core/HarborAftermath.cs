namespace Cinderport
{
    // Chapter 1 boss first-victory illustrations and journal gallery catalog.
    // Unlock state derives directly from existing quest/inland flags so older saves stay compatible.
    public static class HarborAftermath
    {
        public const int SecretOffset = 7, TrialOffset = SecretOffset + 2, Count = TrialOffset + 3;
        public const int Kiln = 0, Tide = 1, InlandOffset = 2;

        public readonly struct Entry
        {
            public readonly int id;
            public readonly string art, place, title, caption;

            public Entry(int id, string art, string place, string title, string caption)
            {
                this.id = id;
                this.art = art;
                this.place = place;
                this.title = title;
                this.caption = caption;
            }
        }

        public static readonly Entry[] All = {
            new Entry(0, "AftermathKiln", "West Kiln", "A flame to carry", "\"I thought it would burn.\""),
            new Entry(1, "AftermathTide", "Tide Shrine", "The moon held still", "\"The moon held still.\""),
            new Entry(2, "AftermathSlime", "Slime King's Hall", "It almost fits", "\"It almost fits.\""),
            new Entry(3, "AftermathGhost", "Ghost Court", "Morning watch", "\"Morning watch. At last.\""),
            new Entry(4, "AftermathCrystal", "Crystal Keep", "It followed me home", "\"It followed me home.\""),
            new Entry(5, "AftermathBriar", "Briar Keep", "One drop", "\"One drop. Then another.\""),
            new Entry(6, "AftermathSpider", "Spider Den", "Wheels on the road", "\"Wheels on the road again.\""),
            new Entry(7, "AftermathCopper", "Prism Mine", "The bell below", "The last tick sounded like a knock."),
            new Entry(8, "AftermathMoon", "Moonvault", "A thread of sky", "For one minute, every star went still."),
            new Entry(9,"AftermathKael","Keelgrave","All aboard","Kael counts the passengers twice. This time the captain makes it home."),
            new Entry(10,"AftermathLuna","Starfall Vault","An open sky","Luna closes her atlas. The last star finds its own way back."),
            new Entry(11,"AftermathAria","Thornheart","The first bloom","Aria leaves the collar in the moss. The grove can breathe again.")
        };

        public static int ForHarborBoss(int bossIndex) =>
            bossIndex == 0 ? Kiln : bossIndex == 1 ? Tide : -1;

        public static int ForInlandBoss(int inlandBossId) =>
            (uint)inlandBossId < HarborProgress.InlandBossCount ? InlandOffset + inlandBossId : -1;

        public static bool Unlocked(HarborProgress p, int id)
        {
            if (p == null || (uint)id >= Count) return false;
            if (id == Kiln) return p.stage >= HarborProgress.Shrine;
            if (id == Tide) return p.stage >= HarborProgress.Collect;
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
