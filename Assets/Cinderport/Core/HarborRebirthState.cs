using System;

namespace Cinderport
{
    // Pure C# state extension for persistent post-boss world rebirths, one-time
    // world gifts, and Kiln Masterwork forging rewards. Old saves default safely to 0.
    public sealed partial class HarborProgress
    {
        public const int RebirthCount = HarborAftermath.SecretOffset;
        public const int RebirthKiln = HarborAftermath.Kiln;
        public const int RebirthTide = HarborAftermath.Tide;
        public const int RebirthSlime = HarborAftermath.InlandOffset + 0;
        public const int RebirthGhost = HarborAftermath.InlandOffset + 1;
        public const int RebirthCrystal = HarborAftermath.InlandOffset + 2;
        public const int RebirthBriar = HarborAftermath.InlandOffset + 3;
        public const int RebirthSpider = HarborAftermath.InlandOffset + 4;
        public const int RebirthForgeCount = 3;

        // Bitmask of claimed one-time post-boss world gifts (0..6, matching RebirthCount).
        public int rebirthClaims;
        // Bitmask of forged Kiln Masterwork permanent upgrades (0..2).
        public int rebirthForges;

        public bool RebirthActive(int id) => (uint)id < RebirthCount && HarborAftermath.Unlocked(this, id);
        public int RebirthActiveCount => InlandCount + (stage >= Shrine ? 1 : 0) + (stage >= Collect ? 1 : 0);

        public bool RebirthClaimed(int id) => (uint)id < RebirthCount && (rebirthClaims & (1 << id)) != 0;
        public bool ClaimRebirth(int id)
        {
            if ((uint)id >= RebirthCount || !RebirthActive(id) || RebirthClaimed(id)) return false;
            rebirthClaims |= 1 << id;
            return true;
        }

        public bool MasterworkForged(int id) => (uint)id < RebirthForgeCount && (rebirthForges & (1 << id)) != 0;
        public bool TryClaimMasterwork(int id)
        {
            if ((uint)id >= RebirthForgeCount || !RebirthActive(RebirthKiln) || MasterworkForged(id)) return false;
            rebirthForges |= 1 << id;
            return true;
        }

        public bool RebirthValid =>
            (uint)rebirthClaims < (1 << RebirthCount) &&
            (uint)rebirthForges < (1 << RebirthForgeCount);
    }

    // Pure C# catalog for Caravan Merchant stock and Kiln Masterwork forging recipes.
    public static class HarborRebirthCatalog
    {
        public readonly struct CaravanOffer
        {
            public readonly string name, detail;
            public readonly int price, materialId, quantity, iconKind;
            public readonly bool isDust;

            public CaravanOffer(string name, string detail, int price, int materialId, int quantity, int iconKind, bool isDust = false)
            {
                this.name = name;
                this.detail = detail;
                this.price = price;
                this.materialId = materialId;
                this.quantity = quantity;
                this.iconKind = iconKind;
                this.isDust = isDust;
            }
        }

        public readonly struct MasterworkSpec
        {
            public readonly int id, gold, wood, ore, materialId, materialQty, shards, cores;
            public readonly string name, effect, lore;

            public MasterworkSpec(int id, string name, string effect, string lore,
                int gold, int wood, int ore, int materialId, int materialQty, int shards, int cores)
            {
                this.id = id;
                this.name = name;
                this.effect = effect;
                this.lore = lore;
                this.gold = gold;
                this.wood = wood;
                this.ore = ore;
                this.materialId = materialId;
                this.materialQty = materialQty;
                this.shards = shards;
                this.cores = cores;
            }

            public bool Affordable(int money, SupplyPack bag, HarborProgress quest) =>
                quest != null && bag != null && money >= gold &&
                quest.Spare(bag, 0) >= wood &&
                quest.Spare(bag, 2) >= ore &&
                (materialQty <= 0 || bag.forgeStock[materialId] >= materialQty) &&
                bag.forgeStock[HarborArmory.Shard] >= shards &&
                bag.forgeStock[HarborArmory.Core] >= cores;

            public void SpendMaterials(SupplyPack bag)
            {
                if (wood > 0) bag.Take(0, wood);
                if (ore > 0) bag.Take(2, ore);
                if (materialQty > 0) bag.forgeStock[materialId] -= materialQty;
                if (shards > 0) bag.forgeStock[HarborArmory.Shard] -= shards;
                if (cores > 0) bag.forgeStock[HarborArmory.Core] -= cores;
            }
        }

        public static readonly CaravanOffer[] CaravanStock = {
            new CaravanOffer("Slime Gel", "Refining gel harvested along the calm southern road.", 12, HarborArmory.Gel, 1, 3),
            new CaravanOffer("Chitin", "Clean shell plates recovered past the cleared Spider Den.", 12, HarborArmory.Chitin, 1, 2),
            new CaravanOffer("Ectoplasm", "Bottled lantern mist from the northern chapels.", 14, HarborArmory.Spirit, 1, 7),
            new CaravanOffer("Spark", "Cooled furnace embers traded out of Ember Row.", 14, HarborArmory.Spark, 1, 4),
            new CaravanOffer("Cinder Shard", "Dense kiln-glass shard used in high-rank weapon refining.", 22, HarborArmory.Shard, 1, 8),
            new CaravanOffer("Skill Dust  x2", "Fine resonance powder for companion skill training.", 18, 0, 2, 5, true)
        };

        public static readonly MasterworkSpec[] Masterworks = {
            new MasterworkSpec(
                0, "Ember-Core Edge", "+1 Permanent Attack",
                "Fold living kiln coal into every blade and staff.",
                35, 0, 3, HarborArmory.Spark, 1, 2, 0),
            new MasterworkSpec(
                1, "Kiln-Tempered Plate", "-8% Permanent Damage Taken",
                "Hammer slag-proof plates into your travel cloak lining.",
                40, 2, 3, HarborArmory.Spark, 2, 1, 0),
            new MasterworkSpec(
                2, "Bellows Balance", "-0.06s Permanent Weapon Cooldown",
                "Counterweight every grip with a boss-forged heartstone.",
                45, 0, 2, HarborArmory.Spark, 0, 2, 1)
        };

        public static readonly (int id, string boss, string area, string summary)[] RebirthLedger = {
            (HarborProgress.RebirthKiln, "Kiln Warden", "Ember Row / Ashen Causeway", "Living-coal hearth & Masterwork Forge active"),
            (HarborProgress.RebirthTide, "Tide Oracle", "South Pier / Tidewatch / Saltwind Reach", "Trade cutters sailing & outer sea lane charted"),
            (HarborProgress.RebirthSlime, "Slime King", "Bell Ruins / Lantern Wood / Bell Square", "Friendly pebble-carrying slimes settled ashore"),
            (HarborProgress.RebirthGhost, "Dread Magistrate", "Chapel Yard / Clock House", "Golden morning watch & returning parishioners"),
            (HarborProgress.RebirthCrystal, "Crystal Warden", "Copper Orchard / Lantern Bridge", "Crystal mine route marked & prism ore veins exposed"),
            (HarborProgress.RebirthBriar, "Briar Sovereign", "Mint Gardens / Briar Hollow / Sunken Grove", "Briar-rose gardens & dew blossoms in full bloom"),
            (HarborProgress.RebirthSpider, "Brood Weaver", "Old Crossing / Bell Square", "Cleared silk road & Milo's caravan market open")
        };
    }
}
