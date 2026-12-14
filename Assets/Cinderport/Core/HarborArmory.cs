using System;

namespace Cinderport
{
    // IDs are part of the save format. The first five match the original UICanvas order.
    public static class HarborArmory
    {
        public const int Sword = 0, Staff = 1, Bow = 2, BroadSword = 3, GoldGun = 4;
        public const int Spear = 5, Scattergun = 6, TwinDaggers = 7, KilnHammer = 8, TideBoomerang = 9, FrostGrimoire = 10;
        public const int SlotCount = 5, LegacyCount = 5, WeaponCount = 11, MaxRefine = 3;
        public const int LegacyMask = (1 << LegacyCount) - 1, AllMask = (1 << WeaponCount) - 1;

        public readonly struct Recipe
        {
            public readonly int gold, wood, herbs, ore;

            public Recipe(int gold, int wood, int herbs, int ore)
            {
                this.gold = gold;
                this.wood = wood;
                this.herbs = herbs;
                this.ore = ore;
            }

            public bool Affordable(int money, SupplyPack bag, HarborProgress quest) =>
                gold > 0 && money >= gold && bag != null && quest != null &&
                quest.Spare(bag, 0) >= wood && quest.Spare(bag, 1) >= herbs && quest.Spare(bag, 2) >= ore;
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
            new Entry("Sword", "Sword", "MELEE", "Quick cuts at close range.", 1.8f),
            new Entry("Staff", "Staff", "MAGIC", "A piercing beam. Costs no MP.", 8),
            new Entry("Bow", "Bow", "RANGED", "Loose an arrow without spending ammo.", 12),
            new Entry("BroadSword", "Broadsword", "HEAVY", "A heavy cleave with a wide arc.", 2.4f),
            new Entry("GoldGun", "Gold Gun", "RAPID", "Rapid fire. Each shot costs 1 gold.", 20),
            new Entry("HarborSpear", "Harbor Spear", "PIERCE", "Thrust through a line of foes and push them back.",
                3.1f, 3, .56f, new Recipe(10, 2, 0, 1), "Forge at Bram's smithy in Cinderport."),
            new Entry("FlintlockScattergun", "Flintlock Scattergun", "SPREAD", "Five sparks fan out. No gold cost.",
                8.5f, 2, 1.08f, new Recipe(24, 2, 0, 3), "Open 3 salvage chests or forge at Bram's."),
            new Entry("TwinDaggers", "Twin Daggers", "CRITICAL", "Every third connecting slash deals double damage.",
                1.75f, 1, .26f, new Recipe(20, 0, 2, 2), "Defeat any inland boss to unlock."),
            new Entry("KilnHammer", "Kiln Hammer", "STUN", "Wind up a shockwave that stuns ordinary foes for 0.9 s.",
                2.5f, 6, 1.15f, new Recipe(32, 3, 0, 4), "Defeat the Kiln Warden to unlock."),
            new Entry("TideBoomerang", "Tide Boomerang", "RETURN", "Cuts through foes once on each leg of its flight.",
                9.5f, 3, 1.12f, new Recipe(28, 0, 3, 3), "Defeat the Tide Oracle to unlock."),
            new Entry("FrostGrimoire", "Frost Grimoire", "FROST", "Twin seeking shards slow ordinary foes by 45% for 2.5 s.",
                11, 2, .8f, new Recipe(30, 0, 4, 2), "Recover 3 inland relics to unlock.")
        };

        // Boss and milestone weapons cannot be forged ahead of their story unlock.
        public static bool CanForge(int id, HarborProgress p)
        {
            if ((uint)id >= WeaponCount || id < LegacyCount) return false;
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

        internal static readonly Recipe[] Refinements = {
            new Recipe(12, 1, 0, 1), new Recipe(20, 0, 2, 2), new Recipe(32, 2, 2, 3)
        };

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
        public int unlocked = HarborArmory.LegacyMask;
        public int[] loadout = { 0, 1, 2, 3, 4 };
        public int[] refine = new int[HarborArmory.WeaponCount];

        public static ArmoryData Create(bool freeRoam) => new ArmoryData {
            unlocked = freeRoam ? HarborArmory.AllMask : HarborArmory.LegacyMask
        };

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
                    (unlocked & ~HarborArmory.AllMask) != 0 ||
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
            int cap = quest != null ? quest.RefineCap : HarborArmory.MaxRefine;
            return rank < cap && rank < HarborArmory.MaxRefine ? HarborArmory.Refinements[rank] : default;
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
            spent = price.gold;
            if (expectedRank < 0) unlocked |= 1 << id;
            else refine[id]++;
            return true;
        }

        // Also grant retroactive rewards on migration. Never discard a previously forged item.
        public int SyncProgress(HarborProgress p)
        {
            int before = unlocked;
            if (!p.journey) unlocked = HarborArmory.AllMask;
            if (p.stage >= HarborProgress.Shrine) unlocked |= 1 << HarborArmory.KilnHammer;
            if (p.stage >= HarborProgress.Collect) unlocked |= 1 << HarborArmory.TideBoomerang;
            if (p.InlandCount >= 1) unlocked |= 1 << HarborArmory.TwinDaggers;
            if (p.InlandCount >= 3) unlocked |= 1 << HarborArmory.FrostGrimoire;
            if (HarborArmory.CountBits(p.chests) >= 3) unlocked |= 1 << HarborArmory.Scattergun;
            return unlocked & ~before;
        }
    }
}
