using System;
using UnityEngine;

namespace Cinderport
{
    // Sera's Apothecary, Bram's Forge & Provisions and the Traveler's Supply Market.
    // Every row and service button refreshes the page in place so the gold,
    // vitals and pack counts on screen always match the save.
    public sealed partial class HarborUI
    {
        static readonly string[] ShopFlavor = {
            "Sera's teas mend body and spirit. Resting here is always free.",
            "Bram's anvil rings day and night: tempers, charms and travel kit.",
            "Fresh stock from every road. Spare wood, herbs and ore sell here too."
        };

        string VitalsLine()
        {
            var life = PlayerHealth.Instance;
            var sta = Stamina.Instance;
            string hp = life ? "HP  " + life.Life + " / " + life.MaxLife : "HP  -";
            string mp = "MP  " + Mathf.FloorToInt(game.Mana) + " / " + game.Growth.MaxMana;
            string st = sta ? "STA  " + sta.CurrentStamina + " / " + sta.MaxStamina : "STA  -";
            return hp + "      " + mp + "      " + st;
        }

        static int GoldNow => EconomyManager.Instance ? EconomyManager.Instance.CurrentGold : 0;

        internal void OpenShop(int shopId, Action close, int selected = 0, string message = null)
        {
            if ((uint)shopId >= HarborMarket.ShopNames.Length) shopId = HarborMarket.ShopOutfitter;
            if (close == null) close = Play;
            Begin(Page.Shop, close);
            var frame = Frame(root, 0, 0, 980, 620);
            var p = game.Progress;
            var bag = game.Bag;
            int gold = GoldNow;

            // Header: shop name, purse and vitals.
            Label(frame, HarborMarket.ShopNames[shopId], -222, 262, 470, 52, 32, Gold, TextAnchor.MiddleLeft, true);
            Label(frame, gold + " G", 300, 274, 320, 32, 24, Gold, TextAnchor.MiddleRight, true);
            Label(frame, VitalsLine(), 250, 247, 420, 26, 16, Cream, TextAnchor.MiddleRight);
            Panel(frame, 0, 222, 900, 2, Edge);
            Label(frame, message ?? ShopFlavor[shopId], 0, 197, 880, 34, 19, message == null ? Gold : Mint,
                TextAnchor.MiddleCenter, true);

            // Stock rows.
            int[] stock = HarborMarket.ShopStock[shopId];
            for (int i = 0; i < stock.Length; i++)
            {
                var info = HarborMarket.Items[stock[i]];
                int kind = info.kind, slot = buttons.Count;
                int cap = SupplyPack.CarryCap(kind);
                bool available = HarborMarket.AvailableInShop(kind, p);
                bool full = bag.FullForCarry(kind);
                float y = 146 - i * 66;
                var row = Panel(frame, 0, y, 900, 60, Blue).transform;
                Panel(row, -418, 0, 50, 50, available ? Color.white : Hex(0x8896b0), HarborArt.ItemIcon(info.kind)).preserveAspect = true;
                Label(row, info.name, -262, 12, 236, 28, 19, available ? Gold : Grey, TextAnchor.MiddleLeft, true);
                string countLine = cap < SupplyPack.Limit ? "Pouch   " + bag.Count(kind) + " / " + cap : "In pack   x " + bag.Count(kind);
                Label(row, available ? countLine : "Relight beacon", -262, -14, 236, 24, 16, available ? (full ? Gold : Mint) : Grey, TextAnchor.MiddleLeft);
                Label(row, info.effect, 40, 0, 340, 50, 17, available ? Cream : Grey, TextAnchor.MiddleLeft);
                string btnLabel = !available ? "Locked" : full ? "Pouch full" : "Buy   /   " + info.buyPrice + " G";
                ActionButton(row, btnLabel, 340, 0, 196, () =>
                {
                    int before = game.Bag.Count(kind);
                    string result = game.BuyItem(kind);
                    if (game.Bag.Count(kind) > before) PlayChime();
                    OpenShop(shopId, close, slot, result);
                }, false, 44);
            }
            Panel(frame, 0, -166, 900, 2, Edge);

            // Services: the marker changes only when the deal actually went through.
            void Deal(string title, float x, float width, Func<int> marker, Func<string> act)
            {
                int slot = buttons.Count;
                ActionButton(frame, title, x, -204, width, () =>
                {
                    int before = marker();
                    string result = act();
                    if (marker() != before) PlayChime();
                    OpenShop(shopId, close, slot, result);
                }, false, 46);
            }

            if (shopId == HarborMarket.ShopApothecary)
            {
                Deal("Rest for free   /   HP, MP & STA", -225, 440, () => 0, () =>
                {
                    var life = PlayerHealth.Instance;
                    if (!life || life.isDead) return "You cannot rest right now.";
                    PlayChime();
                    return game.Service(2);
                });
                bool max = p.vitalityRelics >= HarborProgress.MaxVitalityRelics;
                Deal("Vitality Charm (+2 Max HP)   /   " + (max ? "MAX" : p.VitalityPrice + " G"), 225, 440,
                    () => game.Progress.vitalityRelics, () => game.BuyRelic(0));
            }
            else if (shopId == HarborMarket.ShopSmithy)
            {
                bool tempered = p.forgeRank >= HarborProgress.MaxRank;
                Deal("All weapons (+1 ATK)   /   " + (tempered ? "MAX" : p.Price + " G"), -225, 440,
                    () => game.Progress.forgeRank, () => game.Service(1));
                bool max = p.staminaRelics >= HarborProgress.MaxStaminaRelics;
                Deal("Windrunner Charm (+15 Stamina)   /   " + (max ? "MAX" : p.StaminaPrice + " G"), 225, 440,
                    () => game.Progress.staminaRelics, () => game.BuyRelic(1));
            }
            else
            {
                string[] names = { "Wood", "Herbs", "Ore" };
                for (int k = 0; k < 3; k++)
                {
                    int kind = k;
                    var info = HarborMarket.Items[kind];
                    Deal("Sell " + names[k] + " (+" + info.sellPrice + " G)   x " + game.Spare(kind), (k - 1) * 300, 288,
                        () => GoldNow, () => game.SellSupply(kind));
                }
            }

            int packSlot = buttons.Count;
            ActionButton(frame, "Open backpack", -300, -260, 290, () => Pack(() => OpenShop(shopId, close, packSlot)), false, 46);
            if (shopId == HarborMarket.ShopSmithy)
            {
                int smith = buttons.Count;
                ActionButton(frame, "Forge & refine", 0, -260, 284, () =>
                    Equipment(() => OpenShop(shopId, close, smith), true), true, 46);
            }
            else Label(frame, HarborSettings.UsingPad || !HarborSettings.HasDrinkKey ? "Supplies carry over between shops." :
                "Press H in the field to quick-drink.", 0, -260, 270, 44, 15, Grey);
            ActionButton(frame, "Leave", 300, -260, 290, close, true, 46);
            Select(Mathf.Clamp(selected, 0, buttons.Count - 1));
        }
    }
}
