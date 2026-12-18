using System;

namespace Cinderport
{
    // IDs are part of the save format. The first five match the original UICanvas order.
    public static class HarborArmory
    {
        public const int Sword = 0, Staff = 1, Bow = 2, BroadSword = 3, GoldGun = 4;
        public const int Spear = 5, Scattergun = 6, TwinDaggers = 7, KilnHammer = 8, TideBoomerang = 9, FrostGrimoire = 10, Oathblade = 11;
        public const int SlotCount = 2, LegacyCount = 5, WeaponCount = 12, MaxRefine = 10, ChapterOneMax = 5;

        // Weapons that can fire the returning bell note. Oathblade's own
        // traveling crescent is resolved separately when it reaches its target.
        internal static bool RangedWeapon(int id) => id==Bow || id==Staff || id==GoldGun ||
            id==Scattergun || id==TideBoomerang || id==FrostGrimoire;

        // All lanes and the close-range pulse share a single hit per enemy.
        // Spread is the angle between adjacent lanes. No lanes means a radial attack.
        internal readonly struct Counter
        {
            internal readonly string name;
            internal readonly float radius, reach, width, spread;
            internal readonly int damage, lanes;
            internal Counter(string name, int damage, float radius, float reach, float width, int lanes = 1, float spread = 0)
            {
                this.name = name;
                this.damage = damage;
                this.radius = radius;
                this.reach = reach;
                this.width = width;
                this.lanes = lanes;
                this.spread = spread;
            }
            internal float Angle(int lane) => (lane - (lanes - 1) * .5f) * spread;
        }

        internal static Counter Riposte(int id) => id switch {
            Sword => new Counter("Rising edge", 4, 2.4f, 4.6f, 1.5f),
            Staff => new Counter("Starburst", 4, 3.3f, 0, 0, 0),
            Bow => new Counter("Snap shot", 5, .85f, 8, .78f),
            BroadSword => new Counter("Grand cleave", 5, 1.6f, 3.7f, 1.35f, 5, 23),
            GoldGun => new Counter("Gilded shot", 5, .8f, 9, .55f),
            Spear => new Counter("Piercing thrust", 5, 1, 5.8f, 1.05f),
            Scattergun => new Counter("Flare volley", 4, 1, 4.8f, .95f, 5, 13),
            TwinDaggers => new Counter("Cross cut", 6, 1.5f, 2.6f, 1.7f),
            KilnHammer => new Counter("Furnace quake", 5, 2.7f, 0, 0, 0),
            TideBoomerang => new Counter("Undertow", 4, 2.7f, 5.4f, 1.8f),
            FrostGrimoire => new Counter("Ice bloom", 4, 1.3f, 5.5f, 1, 3, 19),
            Oathblade => new Counter("Moonrise", 6, 1.6f, 6.5f, 1.84f),
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };
        public const int Gel = 0, Spirit = 1, Chitin = 2, Spark = 3, Shard = 4, Core = 5;
        // IDs 6–13 are reserved for four later pairs of regional materials.
        public const int MaterialCount = 14;
        public static readonly string[] Materials = { "Slime gel", "Ectoplasm", "Chitin", "Spark", "Cinder shard", "Boss core" };
        public static readonly string[] Sources = {
            "Slime gel: hunt slimes in Sunken Grove.",
            "Ectoplasm: hunt ghosts or defeat the Tide Oracle.",
            "Chitin: hunt in Waystone Hall or defeat the Brood Weaver.",
            "Spark: hunt in Briar Hollow or defeat the Kiln Warden.",
            "Cinder shards: defeat heralds or challenge a boss.",
            "Boss cores: defeat any boss. Rematches count."
        };
        static readonly int[] Exertion = { 7, 8, 12, 24, 6, 15, 20, 7, 30, 18, 10, 14 };

        public static int Energy(int id, int rank)
        {
            if ((uint)id >= WeaponCount) return 0;
            int cost = Exertion[id];
            return rank < 3 ? cost : (cost * 9 + 5) / 10;
        }

        public static int HeavyCost(int energy) => (energy * 8 + 4) / 5;
        public static int HeavyDamage(int damage) => (damage * 9 + 4) / 5;
        public static int Mana(int id) => id == Staff ? 3 : id == FrostGrimoire ? 4 : 0;

        public static string Milestone(int id, int rank)
        {
            if (rank == 3) return "+1 damage. Stamina cost falls to " + Energy(id, rank) + ".";
            if (rank != 5) return "+1 damage.";
            switch (id)
            {
                case Oathblade: return "Awaken: moonlight travels 25% farther.";
                case GoldGun: return "Awaken: +2 extra damage per shot.";
                case KilnHammer: return "Awaken: 25% wider shockwave.";
                case TideBoomerang: return "Awaken: 50% faster return.";
                case Spear: return "Awaken: 25% longer thrust.";
                case Scattergun: return "Awaken: tighter spread.";
                case TwinDaggers: return "Awaken: critical hits restore 8 STA.";
                case FrostGrimoire: return "Awaken: 25% faster shards.";
                default: return "Awaken: 15% shorter cooldown.";
            }
        }
        public const int LegacyMask = (1 << LegacyCount) - 1, AllMask = (1 << WeaponCount) - 1;

        // The blade is a physical pickup even in free exploration.
        internal const int RoamingMask = AllMask & ~(1 << Oathblade);

        public readonly struct Recipe
        {
            public readonly int gold, wood, herbs, ore, material, units, shards, cores;

            public Recipe(int gold, int wood, int herbs, int ore, int material = 0, int units = 0, int shards = 0, int cores = 0)
            {
                this.gold = gold;
                this.wood = wood;
                this.herbs = herbs;
                this.ore = ore;
                this.material = material;
                this.units = units;
                this.shards = shards;
                this.cores = cores;
            }

            public bool Affordable(int money, SupplyPack bag, HarborProgress quest) =>
                gold > 0 && money >= gold && bag != null && quest != null &&
                quest.Spare(bag, 0) >= wood && quest.Spare(bag, 1) >= herbs && quest.Spare(bag, 2) >= ore &&
                bag.forgeStock[material] >= units && bag.forgeStock[Shard] >= shards && bag.forgeStock[Core] >= cores;
        }

        public readonly struct Entry
        {
            public readonly string key, title, style, trait, unlockHint;
            public readonly int baseDamage;
            public readonly float cooldown, range;
            public readonly Recipe forge;

            // Existing equipment keeps its own authored WeaponInfo stats.
            public Entry(string key, string title, string style, string trait, float range,
                int damage = 0, float cooldown = 0, Recipe forge = default, string unlockHint = "")
            {
                this.key = key;
                this.title = title;
                this.style = style;
                this.trait = trait;
                this.range = range;
                baseDamage = damage;
                this.cooldown = cooldown;
                this.forge = forge;
                this.unlockHint = unlockHint;
            }
        }

        public static readonly Entry[] Catalog = {
            new Entry("Sword", "Sword", "MELEE", "Two quick cuts lead into a stronger third slash.", 1.8f),
            new Entry("Staff", "Staff", "MAGIC", "A piercing beam that cuts through foes.", 8),
            new Entry("Bow", "Bow", "RANGED", "Loose an arrow without spending ammo.", 12),
            new Entry("BroadSword", "Broadsword", "HEAVY", "A heavy cleave with a wide arc.", 2.4f),
            new Entry("GoldGun", "Gold Gun", "RAPID", "Rapid fire. Each shot costs 1 gold.", 20),
            new Entry("HarborSpear", "Harbor Spear", "PIERCE", "Thrust through a line of foes and push them back.",
                3.1f, 3, .56f, new Recipe(10, 2, 0, 1), "Forge at Bram's smithy in Cinderport."),
            new Entry("FlintlockScattergun", "Flintlock Scattergun", "SPREAD", "Five sparks fan out. No gold cost.",
                8.5f, 2, 1.08f, new Recipe(24, 2, 0, 3), "Open 3 salvage chests or forge at Bram's."),
            new Entry("TwinDaggers", "Twin Daggers", "CRITICAL", "Every third hit deals double damage and restores 4 STA.",
                1.75f, 1, .26f, new Recipe(20, 0, 2, 2), "Defeat any inland boss to unlock."),
            new Entry("KilnHammer", "Kiln Hammer", "STUN", "Wind up a shockwave that stuns ordinary foes for 0.9 s.",
                2.5f, 6, 1.15f, new Recipe(32, 3, 0, 4), "Defeat the Kiln Warden to unlock."),
            new Entry("TideBoomerang", "Tide Boomerang", "RETURN", "Hits each way. Catch it to recover 8 STA.",
                9.5f, 3, 1.12f, new Recipe(28, 0, 3, 3), "Defeat the Tide Oracle to unlock."),
            new Entry("FrostGrimoire", "Frost Grimoire", "FROST", "Twin seeking shards slow ordinary foes by 45% for 2.5 s.",
                11, 2, .8f, new Recipe(30, 0, 4, 2), "Recover 3 inland relics to unlock."),
            new Entry("Oathblade", "Oathblade", "MOONLIGHT", "Light cuts rise and fall. Counters add a wave.",
                6.4f, 5, .51f, unlockHint: "Claim the knight's sword at the Last Ferry.")
        };

        // Boss and milestone weapons cannot be forged ahead of their story unlock.
        public static bool CanForge(int id, HarborProgress p)
        {
            if ((uint)id >= WeaponCount || id < LegacyCount || id == Oathblade) return false;
            if (p == null || !p.journey) return true;
            switch (id)
            {
                case KilnHammer: return p.stage >= HarborProgress.Shrine;
                case TideBoomerang: return p.stage >= HarborProgress.Collect;
                case TwinDaggers: return p.InlandCount >= 1;
                case FrostGrimoire: return p.InlandCount >= 3;
                default: return true;
            }
        }

        internal static Recipe Refinement(int id, int next)
        {
            bool arcane = id == Staff || id == FrostGrimoire || id == TideBoomerang;
            bool ranged = id == Bow || id == Scattergun || id == GoldGun || id == TwinDaggers;
            int part = arcane ? Spirit : ranged ? (next % 2 == 0 ? Gel : Spark) : Chitin;
            int grade = (next + 1) / 2;
            int wood = arcane ? 0 : grade;
            int herbs = arcane ? grade + 1 : 0;
            int ore = arcane ? grade : next;
            return new Recipe(8 + 4 * next + 2 * next * (next - 1), wood, herbs, ore,
                part, next - 1, Math.Max(0, next - 2), next == 5 ? 1 : 0);
        }

        public static int IdByName(string name)
        {
            for (int i = 0; i < Catalog.Length; i++)
                if (Catalog[i].key == name || Catalog[i].title == name) return i;
            return -1;
        }

        internal static int CountBits(int bits)
        {
            int n = 0;
            while (bits > 0) { bits &= bits - 1; n++; }
            return n;
        }
    }

    [Serializable]
    public sealed class ArmoryData
    {
        public int fresh;
        public int unlocked = HarborArmory.LegacyMask;
        public int[] loadout = { HarborArmory.Sword, HarborArmory.Staff };
        public int[] refine = new int[HarborArmory.WeaponCount];

        public static ArmoryData Create(bool freeRoam) => new ArmoryData {
            unlocked = freeRoam ? HarborArmory.RoamingMask : HarborArmory.LegacyMask
        };

        internal bool TakeOathblade(HarborProgress quest)
        {
            if (!quest.knightFreed || IsUnlocked(HarborArmory.Oathblade)) return false;
            unlocked |= 1 << HarborArmory.Oathblade;
            return true;
        }

        public ArmoryData Copy()
        {
            var result = (ArmoryData)MemberwiseClone();
            result.loadout = (int[])loadout.Clone();
            result.refine = (int[])refine.Clone();
            return result;
        }

        public bool Valid
        {
            get
            {
                if ((unlocked & HarborArmory.LegacyMask) != HarborArmory.LegacyMask ||
                    (unlocked & ~HarborArmory.AllMask) != 0 || (fresh & ~unlocked) != 0 ||
                    loadout == null || loadout.Length != HarborArmory.SlotCount ||
                    refine == null || refine.Length != HarborArmory.WeaponCount) return false;
                int seen = 0;
                foreach (int id in loadout)
                {
                    if (!IsUnlocked(id) || (seen & (1 << id)) != 0) return false;
                    seen |= 1 << id;
                }
                for (int i = 0; i < refine.Length; i++)
                    if ((uint)refine[i] > HarborArmory.MaxRefine || (refine[i] != 0 && !IsUnlocked(i))) return false;
                return true;
            }
        }

        public bool IsUnlocked(int id) => (uint)id < HarborArmory.WeaponCount && (unlocked & (1 << id)) != 0;
        public int UnlockedCount => HarborArmory.CountBits(unlocked);
        public int SlotOf(int id) => Array.IndexOf(loadout, id);
        public int RefineLevel(int id) => (uint)id < refine.Length ? refine[id] : 0;

        // Migrate the in-hand weapon and quick swap, keeping earned gear in the collection.
        public bool ImportFiveSlots(ref int slot, ref int previous)
        {
            if (loadout == null || loadout.Length != HarborArmory.LegacyCount || (uint)slot >= loadout.Length)
                return false;
            int seen = 0;
            foreach (int id in loadout)
            {
                if (!IsUnlocked(id) || (seen & (1 << id)) != 0) return false;
                seen |= 1 << id;
            }
            if ((uint)previous >= loadout.Length || previous == slot) previous = slot == 0 ? 1 : 0;
            int hand = loadout[slot], reserve = loadout[previous];
            slot = slot == 1 ? 1 : 0;
            previous = 1 - slot;
            loadout = slot == 0 ? new[] { hand, reserve } : new[] { reserve, hand };
            return true;
        }

        public bool EquipToSlot(int slot, int id)
        {
            if ((uint)slot >= HarborArmory.SlotCount || !IsUnlocked(id)) return false;
            int existing = SlotOf(id);
            if (existing >= 0) loadout[existing] = loadout[slot];
            loadout[slot] = id;
            return true;
        }

        public HarborArmory.Recipe Cost(int id) => Cost(id, null);

        public HarborArmory.Recipe Cost(int id, HarborProgress quest)
        {
            if ((uint)id >= HarborArmory.WeaponCount) return default;
            if (!IsUnlocked(id)) return HarborArmory.CanForge(id, quest) ? HarborArmory.Catalog[id].forge : default;
            int rank = refine[id];
            int cap = quest != null ? quest.RefineCap : HarborArmory.ChapterOneMax;
            return rank < cap && rank < HarborArmory.ChapterOneMax ? HarborArmory.Refinement(id, rank + 1) : default;
        }

        // The caller supplies the rank seen at confirmation (-1 for a locked weapon).
        // A stale click must not turn into an extra refinement or spend delivery items.
        public bool TryCraft(int id, int expectedRank, int money, SupplyPack bag, HarborProgress quest, out int spent)
        {
            spent = 0;
            var price = Cost(id, quest);
            if (!price.Affordable(money, bag, quest) || (IsUnlocked(id) ? refine[id] : -1) != expectedRank)
                return false;
            if (price.wood > 0) bag.Take(0, price.wood);
            if (price.herbs > 0) bag.Take(1, price.herbs);
            if (price.ore > 0) bag.Take(2, price.ore);
            bag.forgeStock[price.material] -= price.units;
            bag.forgeStock[HarborArmory.Shard] -= price.shards;
            bag.forgeStock[HarborArmory.Core] -= price.cores;
            spent = price.gold;
            if (expectedRank < 0) { unlocked |= 1 << id; fresh |= 1 << id; }
            else refine[id]++;
            return true;
        }

        // Also grant retroactive rewards on migration. Never discard a previously forged item.
        public int SyncProgress(HarborProgress p)
        {
            int before = unlocked;
            if (!p.journey) unlocked |= HarborArmory.RoamingMask;
            if (p.stage >= HarborProgress.Shrine) unlocked |= 1 << HarborArmory.KilnHammer;
            if (p.stage >= HarborProgress.Collect) unlocked |= 1 << HarborArmory.TideBoomerang;
            if (p.InlandCount >= 1) unlocked |= 1 << HarborArmory.TwinDaggers;
            if (p.InlandCount >= 3) unlocked |= 1 << HarborArmory.FrostGrimoire;
            if (HarborArmory.CountBits(p.chests) >= 3) unlocked |= 1 << HarborArmory.Scattergun;
            if(p.journey) fresh |= unlocked & ~before;
            return unlocked & ~before;
        }
    }
}
