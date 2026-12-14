namespace Cinderport
{
    public interface IBossEncounter
    {
        string Title { get; }
        string Hint { get; }
        string Status { get; }
        int Health { get; }
        int MaxHealth { get; }
        bool IsDefeated { get; }
        int FilterDamage(int rawDamage);
        void OnBossDefeated();
    }

    public interface IEnemyHooks
    {
        void OnDamaged(int amount);
        void OnKilled();
    }

    public static class HarborMarket
    {
        public const int ShopApothecary = 0, ShopSmithy = 1, ShopOutfitter = 2;
        public const int Tonic = 3, Elixir = 4, Whetstone = 5, Ward = 6, Draught = 7;

        public const float AttackBuffDuration = 60f;
        public const float GuardBuffDuration = 60f;
        public const float SpeedBuffDuration = 45f;
        public const float DrinkCooldown = 5f;
        public const int WhetstoneBonus = 3;
        public const float GuardBuffMultiplier = 0.65f;
        public const float SpeedBuffMoveMultiplier = 1.28f;
        public const float SpeedBuffCooldownScale = 0.75f;

        // Sunburst Elixir unlocks in shops once the lighthouse is relit (Chapter 1.5+).
        public static bool AvailableInShop(int kind, HarborProgress p)
        {
            if ((uint)kind >= Items.Length) return false;
            if (kind == Elixir && p != null && p.journey && p.stage < HarborProgress.Complete) return false;
            return true;
        }

        public readonly struct ItemInfo
        {
            public readonly int kind, buyPrice, sellPrice, icon;
            public readonly string name, effect, shortTag;
            public ItemInfo(int kind, string name, string effect, string shortTag, int buyPrice, int sellPrice, int icon)
            {
                this.kind = kind; this.name = name; this.effect = effect; this.shortTag = shortTag;
                this.buyPrice = buyPrice; this.sellPrice = sellPrice; this.icon = icon;
            }
        }

        public static readonly ItemInfo[] Items = {
            new ItemInfo(0, "Timber Wood", "Craft or deliver to harbor builders.", "WOOD", 4, 2, 0),
            new ItemInfo(1, "River Herbs", "Brew tonics or deliver to gardeners.", "HERB", 4, 2, 1),
            new ItemInfo(2, "Iron Ore", "Repair tools or trade at the forge.", "ORE", 5, 3, 2),
            new ItemInfo(3, "River Tonic", "Restore +5 HP and +18 MP.", "TONIC", 8, 4, 3),
            new ItemInfo(4, "Sunburst Elixir", "Fully restore HP, MP and Stamina.", "ELIXIR", 16, 8, 6),
            new ItemInfo(5, "Cinder Whetstone", "+3 Attack power for 60 seconds.", "ATK+3", 18, 9, 4),
            new ItemInfo(6, "Aegis Salve", "-35% damage taken for 60 seconds.", "WARD", 18, 9, 7),
            new ItemInfo(7, "Gale Draught", "+28% speed & faster skills for 45s.", "HASTE", 14, 7, 5)
        };

        public static readonly string[] ShopNames = {
            "Sera's Apothecary",
            "Bram's Forge & Provisions",
            "Traveler's Supply Market"
        };

        public static readonly int[][] ShopStock = {
            new[] { Tonic, Elixir, Ward, Draught, 1 },
            new[] { Whetstone, Ward, Elixir, 2, 0 },
            new[] { Tonic, Elixir, Whetstone, Ward, Draught }
        };

        public readonly struct InlandBossInfo
        {
            public readonly int id, gold, xp;
            public readonly string scene, title, relic, route;
            public InlandBossInfo(int id, string scene, string title, string relic, string route, int gold, int xp)
            {
                this.id = id; this.scene = scene; this.title = title; this.relic = relic;
                this.route = route; this.gold = gold; this.xp = xp;
            }
        }

        public static readonly InlandBossInfo[] InlandBosses = {
            new InlandBossInfo(0, "Slime King's Hall", "Tide-Crowned Slime King", "Tidegel Crown",
                "Bell Ruins -> Slime King's Hall", 25, 60),
            new InlandBossInfo(1, "Ghost Court", "Dread Magistrate", "Warden's Seal",
                "Bell Ruins -> Chapel Yard -> Ghost Court", 25, 65),
            new InlandBossInfo(2, "Crystal Keep", "Crystal Warden", "Prism Heart",
                "Eastwatch -> Hedge Maze -> Lantern Bridge -> Crystal Keep", 30, 75),
            new InlandBossInfo(3, "Briar Keep", "Briar Sovereign", "Thorn Chalice",
                "Eastwatch -> Sunken Grove -> Briar Hollow -> Briar Keep", 30, 75),
            new InlandBossInfo(4, "Spider Den", "Brood Weaver", "Silk Astrolabe",
                "Ferry / Waystone Hall -> Old Crossing -> Spider Den", 30, 80)
        };

        public static int InlandIdForScene(string scene)
        {
            for (int i = 0; i < InlandBosses.Length; i++)
                if (InlandBosses[i].scene == scene) return i;
            return -1;
        }
    }
}
