using System;
using UnityEngine;

namespace Cinderport
{
    // Native Cinderport UI screens for post-boss World Rebirth interactions:
    // Rebirth NPC dialogue, Milo's Silk-Road Caravan Market, the Kiln Masterwork
    // Hearth, and the South Pier Shipping & World Rebirth Ledger.
    public sealed partial class HarborUI
    {
        internal void ShowRebirthDialog(string speaker, string role, Sprite portrait, int gazeId,
            string[] dialogLines, string confirmText = "Goodbye", Action onConfirm = null)
        {
            if (dialogLines == null || dialogLines.Length == 0) { Play(); return; }
            void ShowPage(int idx)
            {
                Begin(Page.Dialog, Play);
                var frame = Frame(root, 0, -151, 840, 304);
                if (portrait)
                {
                    var image = Panel(frame, -309, 12, 128, 160, Color.white, portrait);
                    image.preserveAspect = true;
                    if (gazeId >= 0) HarborGaze.Portrait(image, gazeId);
                }
                Label(frame, speaker, -60, 93, 290, 43, 27, Gold, TextAnchor.MiddleLeft, true);
                Label(frame, role, 222, 93, 270, 35, 17, Mint, TextAnchor.MiddleRight);
                Label(frame, dialogLines[idx], 76, 21, 562, 87, 21, Cream, TextAnchor.MiddleLeft);
                bool end = idx + 1 >= dialogLines.Length;
                string btnText = end ? confirmText : "Next";
                advance = () =>
                {
                    if (!end) { ShowPage(idx + 1); return; }
                    if (onConfirm != null) onConfirm();
                    else Play();
                };
                ActionButton(frame, "Leave", -117, -85, 172, Play);
                string confirmKey = HarborSettings.UsingPad ? "B" : HarborSettings.KeyName(8);
                ActionButton(frame, btnText + "    [" + confirmKey + "]", 189, -85, 325, advance, true);
                Label(frame, (idx + 1) + "  /  " + dialogLines.Length, -308, -102, 150, 28, 16, Grey);
                Select(1);
            }
            ShowPage(0);
        }

        internal void OpenCaravanShop(Action close = null, int selected = 0, string message = null)
        {
            if (close == null) close = Play;
            Begin(Page.Shop, close);
            var frame = Frame(root, 0, 0, 980, 636);
            var p = game.Progress;
            var bag = game.Bag;
            int gold = GoldNow;

            Label(frame, "Milo's Silk-Road Caravan", -210, 270, 500, 50, 31, Gold, TextAnchor.MiddleLeft, true);
            Label(frame, gold + " G", 300, 282, 320, 32, 24, Gold, TextAnchor.MiddleRight, true);
            Label(frame, VitalsLine(), 250, 255, 420, 26, 16, Cream, TextAnchor.MiddleRight);
            Panel(frame, 0, 232, 900, 2, Edge);
            Label(frame, message ?? "With the Spider Den cleared, rare forge stock rolls straight into Cinderport.",
                0, 207, 880, 32, 18, message == null ? Gold : Mint, TextAnchor.MiddleCenter, true);

            var stock = HarborRebirthCatalog.CaravanStock;
            for (int i = 0; i < stock.Length; i++)
            {
                var offer = stock[i];
                int slot = buttons.Count;
                float y = 158 - i * 58;
                int owned = offer.isDust ? p.skillDust : bag.forgeStock[offer.materialId];
                bool full = !offer.isDust && owned >= SupplyPack.Limit;

                var row = Panel(frame, 0, y, 900, 52, Blue).transform;
                Panel(row, -420, 0, 44, 44, Color.white, HarborArt.Supply(offer.iconKind)).preserveAspect = true;
                Label(row, offer.name, -264, 10, 240, 26, 19, Gold, TextAnchor.MiddleLeft, true);
                Label(row, "Owned   x " + owned, -264, -12, 240, 22, 15, Mint, TextAnchor.MiddleLeft);
                Label(row, offer.detail, 38, 0, 344, 44, 16, Cream, TextAnchor.MiddleLeft);
                string btnLabel = full ? "Pack full" : "Buy   /   " + offer.price + " G";
                ActionButton(row, btnLabel, 340, 0, 196, () =>
                {
                    if (!EconomyManager.Instance) { OpenCaravanShop(close, slot, "Trade unavailable right now."); return; }
                    if (full) { OpenCaravanShop(close, slot, "Your pack cannot hold more " + offer.name + "."); return; }
                    if (EconomyManager.Instance.CurrentGold < offer.price)
                    {
                        OpenCaravanShop(close, slot, "Need " + offer.price + " G for " + offer.name + ".");
                        return;
                    }
                    EconomyManager.Instance.SpendGold(offer.price);
                    if (offer.isDust) game.Progress.AddDust(offer.quantity);
                    else game.Bag.AddMaterial(offer.materialId, offer.quantity);
                    game.Save();
                    PlayChime();
                    OpenCaravanShop(close, slot, "Purchased " + offer.name + "!");
                }, false, 40);
            }

            Panel(frame, 0, -184, 900, 2, Edge);

            bool giftOpen = !p.RebirthClaimed(HarborProgress.RebirthSpider);
            int giftSlot = buttons.Count;
            ActionButton(frame, giftOpen ? "Claim Opened Road Gift (+15 G, +2 Chitin, +1 Draught)" : "Opened Road Gift claimed",
                0, -218, 660, () =>
                {
                    if (!game.Progress.ClaimRebirth(HarborProgress.RebirthSpider))
                    {
                        OpenCaravanShop(close, giftSlot, "You already claimed Milo's Opened Road Gift.");
                        return;
                    }
                    if (EconomyManager.Instance) EconomyManager.Instance.AddGold(15);
                    game.Bag.AddMaterial(HarborArmory.Chitin, 2);
                    int draughts = game.Bag.AddCapped(HarborMarket.Draught, 1);
                    if (draughts == 0 && EconomyManager.Instance) EconomyManager.Instance.AddGold(10);
                    game.Save();
                    PlayChime();
                    OpenCaravanShop(close, giftSlot, draughts > 0
                        ? "Claimed +15 G, +2 Chitin & +1 Gale Draught!"
                        : "Claimed +25 G & +2 Chitin (Draught pouch full)!");
                }, giftOpen, 42);

            int packSlot = buttons.Count;
            ActionButton(frame, "Open backpack", -230, -274, 280, () => Pack(() => OpenCaravanShop(close, packSlot)), false, 44);
            ActionButton(frame, "Leave", 230, -274, 280, close, true, 44);
            Select(Mathf.Clamp(selected, 0, buttons.Count - 1));
        }

        internal void OpenKilnForge(Action close = null, int selected = 0, string message = null)
        {
            if (close == null) close = Play;
            Begin(Page.Shop, close);
            var frame = Frame(root, 0, 0, 980, 636);
            var p = game.Progress;
            var bag = game.Bag;
            int gold = GoldNow;

            Label(frame, "Kiln Masterwork Hearth", -210, 270, 500, 50, 31, Gold, TextAnchor.MiddleLeft, true);
            Label(frame, gold + " G   /   Ore " + game.Spare(2) + "   Spark " + bag.forgeStock[HarborArmory.Spark] +
                "   Shard " + bag.forgeStock[HarborArmory.Shard] + "   Core " + bag.forgeStock[HarborArmory.Core],
                148, 272, 620, 34, 17, Mint, TextAnchor.MiddleRight, true);
            Panel(frame, 0, 232, 900, 2, Edge);
            Label(frame, message ?? "The Warden's living coal now tempers permanent masterwork upgrades.",
                0, 206, 880, 32, 18, message == null ? Gold : Mint, TextAnchor.MiddleCenter, true);

            var works = HarborRebirthCatalog.Masterworks;
            for (int i = 0; i < works.Length; i++)
            {
                var spec = works[i];
                int slot = buttons.Count;
                float y = 142 - i * 88;
                bool forged = p.MasterworkForged(spec.id);
                bool canAfford = !forged && spec.Affordable(gold, bag, p);

                var row = Panel(frame, 0, y, 900, 78, Blue).transform;
                Label(row, spec.name, -280, 20, 300, 28, 21, forged ? Mint : Gold, TextAnchor.MiddleLeft, true);
                Label(row, spec.effect, 60, 20, 360, 28, 19, Mint, TextAnchor.MiddleLeft, true);
                Label(row, spec.lore, -120, -6, 620, 24, 15, Cream, TextAnchor.MiddleLeft);
                string costLine = spec.gold + " G" +
                    (spec.wood > 0 ? "   " + spec.wood + " Wood" : "") +
                    (spec.ore > 0 ? "   " + spec.ore + " Ore" : "") +
                    (spec.materialQty > 0 ? "   " + spec.materialQty + " " + HarborArmory.Materials[spec.materialId] : "") +
                    (spec.shards > 0 ? "   " + spec.shards + " Shard" : "") +
                    (spec.cores > 0 ? "   " + spec.cores + " Core" : "");
                Label(row, forged ? "Permanently forged onto your gear" : "Cost:   " + costLine,
                    -120, -27, 620, 22, 15, forged ? Mint : (canAfford ? Gold : Grey), TextAnchor.MiddleLeft);

                ActionButton(row, forged ? "Forged" : "Forge", 344, 0, 184, () =>
                {
                    if (game.Progress.MasterworkForged(spec.id))
                    {
                        OpenKilnForge(close, slot, spec.name + " is already forged.");
                        return;
                    }
                    if (!EconomyManager.Instance || !spec.Affordable(EconomyManager.Instance.CurrentGold, game.Bag, game.Progress))
                    {
                        OpenKilnForge(close, slot, "Not enough gold or materials for " + spec.name + ".");
                        return;
                    }
                    if (!game.Progress.TryClaimMasterwork(spec.id))
                    {
                        OpenKilnForge(close, slot, "Unable to forge " + spec.name + ".");
                        return;
                    }
                    EconomyManager.Instance.SpendGold(spec.gold);
                    spec.SpendMaterials(game.Bag);
                    if (spec.id == 0 && PlayerStatManager.Instance) PlayerStatManager.Instance.BuffAttack(1f);
                    else if (spec.id == 1 && PlayerHealth.Instance) PlayerHealth.Instance.BuffDefense(.08f);
                    else if (spec.id == 2 && PlayerStatManager.Instance) PlayerStatManager.Instance.BuffCooldown(.06f);
                    game.Save();
                    PlayChime();
                    OpenKilnForge(close, slot, "Forged " + spec.name + "!   (" + spec.effect + ")");
                }, canAfford, 46);
            }

            Panel(frame, 0, -108, 900, 2, Edge);

            // Repeatable practical hearth quench: craft a Cinder Whetstone & restore status.
            int quenchSlot = buttons.Count;
            bool fullWhet = bag.FullForCarry(HarborMarket.Whetstone);
            ActionButton(frame, fullWhet ? "Whetstone pouch full (" + SupplyPack.BuffCap + " max)" : "Quench Cinder Whetstone  /  8 G, 1 Ore, 1 Spark",
                -225, -156, 440, () =>
                {
                    if (game.Bag.FullForCarry(HarborMarket.Whetstone))
                    {
                        OpenKilnForge(close, quenchSlot, "Whetstone pouch is full (" + SupplyPack.BuffCap + " max).");
                        return;
                    }
                    if (!EconomyManager.Instance || EconomyManager.Instance.CurrentGold < 8 ||
                        game.Spare(2) < 1 || game.Bag.forgeStock[HarborArmory.Spark] < 1)
                    {
                        OpenKilnForge(close, quenchSlot, "Need 8 G, 1 spare Iron Ore and 1 Spark.");
                        return;
                    }
                    EconomyManager.Instance.SpendGold(8);
                    game.Bag.Take(2, 1);
                    game.Bag.forgeStock[HarborArmory.Spark]--;
                    game.Bag.AddCapped(HarborMarket.Whetstone, 1);
                    HarborGame.RestoreStatus(false);
                    game.Save();
                    PlayChime();
                    OpenKilnForge(close, quenchSlot, "Quenched +1 Cinder Whetstone & restored HP, MP, Stamina!");
                }, false, 48);

            // One-time Living-Coal Starter Shards, then free Hearth Rest.
            int coalSlot = buttons.Count;
            bool hasCoalGift = !p.RebirthClaimed(HarborProgress.RebirthKiln);
            ActionButton(frame, hasCoalGift ? "Take Living-Coal Shards (+2 Shards, +2 Spark)" : "Warm by the Kiln Hearth (Free Restore)",
                225, -156, 440, () =>
                {
                    if (!game.Progress.RebirthClaimed(HarborProgress.RebirthKiln) &&
                        game.Progress.ClaimRebirth(HarborProgress.RebirthKiln))
                    {
                        game.Bag.AddMaterial(HarborArmory.Shard, 2);
                        game.Bag.AddMaterial(HarborArmory.Spark, 2);
                        game.Save();
                        PlayChime();
                        OpenKilnForge(close, coalSlot, "Gathered +2 Cinder Shards & +2 Spark from the cooled kiln!");
                        return;
                    }
                    HarborGame.RestoreStatus(false);
                    PlayChime();
                    OpenKilnForge(close, coalSlot, "Hearth warmth restored full HP, MP & Stamina.");
                }, hasCoalGift, 48);

            Panel(frame, 0, -214, 900, 2, Edge);

            int packSlot = buttons.Count;
            ActionButton(frame, "Open backpack", -300, -264, 280, () => Pack(() => OpenKilnForge(close, packSlot)), false, 46);
            int smithSlot = buttons.Count;
            ActionButton(frame, "Weapon armory", 0, -264, 280, () => Equipment(() => OpenKilnForge(close, smithSlot), true), false, 46);
            ActionButton(frame, "Leave", 300, -264, 280, close, true, 46);
            Select(Mathf.Clamp(selected, 0, buttons.Count - 1));
        }

        internal void ShowShippingLedger(Action close = null)
        {
            if (close == null) close = Play;
            Begin(Page.Shop, close);
            var frame = Frame(root, 0, 0, 980, 628);
            var p = game.Progress;

            Label(frame, "Harbor Shipping & Rebirth Ledger", -160, 266, 580, 48, 30, Gold, TextAnchor.MiddleLeft, true);
            Label(frame, p.RebirthActiveCount + " / " + HarborProgress.RebirthCount + " world changes",
                290, 268, 300, 34, 20, Mint, TextAnchor.MiddleRight, true);
            Panel(frame, 0, 232, 900, 2, Edge);

            string seaSummary = p.RebirthActive(HarborProgress.RebirthTide)
                ? "Active Sea Lanes:  South Pier Inland Ferry   /   Harbor Trade Cutters   /   Eastern Outer Route (from Tidewatch)"
                : "Outer sea lanes remain closed while the Tide Oracle disturbs the bay.";
            Label(frame, seaSummary, 0, 204, 880, 32, 17, Mint, TextAnchor.MiddleCenter, true);

            var ledger = HarborRebirthCatalog.RebirthLedger;
            for (int i = 0; i < ledger.Length; i++)
            {
                var entry = ledger[i];
                bool active = p.RebirthActive(entry.id);
                float y = 148 - i * 52;
                var row = Panel(frame, 0, y, 900, 44, Blue).transform;
                Label(row, active ? "ACTIVE" : "QUIET", -402, 0, 86, 30, 15, active ? Mint : Grey, TextAnchor.MiddleCenter, true);
                Label(row, entry.boss, -265, 0, 180, 32, 18, active ? Gold : Grey, TextAnchor.MiddleLeft, true);
                Label(row, active ? entry.summary : "Defeat " + entry.boss + " to restore this corner of the coast.",
                    68, 0, 460, 34, 16, active ? Cream : Grey, TextAnchor.MiddleLeft);
                Label(row, entry.area, 368, 0, 150, 32, 13, active ? Mint : Grey, TextAnchor.MiddleRight);
            }

            Panel(frame, 0, -214, 900, 2, Edge);
            ActionButton(frame, "Close ledger", 0, -262, 280, close, true, 46);
            Select(0);
        }
    }
}
