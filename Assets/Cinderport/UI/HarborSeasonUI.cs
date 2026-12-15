using System;
using UnityEngine;

namespace Cinderport
{
    // Daytime Herb Stall, Cinderport Night Market and seasonal resident dialogue.
    public sealed partial class HarborUI
    {
        internal void SeasonChat(string speakerName, string speakerRole, Sprite portrait, string[] dialogue, int index = 0)
        {
            if (dialogue == null || dialogue.Length == 0) { Play(); return; }
            index = Mathf.Clamp(index, 0, dialogue.Length - 1);
            Begin(Page.Dialog, Play);
            var frame = Frame(root, 0, -151, 840, 304);
            if (portrait)
            {
                var image = Panel(frame, -309, 12, 128, 160, Color.white, portrait);
                image.preserveAspect = true;
            }
            Label(frame, speakerName, -60, 93, 290, 43, 27, Gold, TextAnchor.MiddleLeft, true);
            Label(frame, speakerRole, 222, 93, 270, 35, 17, Mint, TextAnchor.MiddleRight);
            Label(frame, dialogue[index], 76, 21, 562, 87, 21, Cream, TextAnchor.MiddleLeft);

            bool end = index + 1 == dialogue.Length;
            advance = () =>
            {
                if (!end) SeasonChat(speakerName, speakerRole, portrait, dialogue, index + 1);
                else Play();
            };

            ActionButton(frame, "Leave", -117, -85, 172, Play);
            string confirmKey = HarborSettings.UsingPad ? "B" : HarborSettings.KeyName(8);
            ActionButton(frame, (end ? "Goodbye" : "Next") + "    [" + confirmKey + "]", 189, -85, 325, advance, true);
            Label(frame, (index + 1) + "  /  " + dialogue.Length, -308, -102, 150, 28, 16, Grey);
            Select(1);
        }

        void ApplySeasonBuff(int kind)
        {
            var life = PlayerHealth.Instance;
            if (!life || life.isDead || game.Busy || game.InMenu) return;
            if (game.Bag.Add(kind, 1) > 0) game.UseConsumable(kind);
        }

        internal void OpenDayStall(int selected = 0, string message = null)
        {
            var p = game.Progress;
            var bag = game.Bag;
            if (p.IsNight)
            {
                Play();
                Notify("Clara's Sunlit Stall is closed for the night (open 05:00 - 19:59).");
                return;
            }

            Begin(Page.Shop, Play);
            var frame = Frame(root, 0, 0, 980, 620);
            int gold = GoldNow;

            Label(frame, "Clara's Sunlit Herb Stall", -210, 262, 500, 52, 31, Gold, TextAnchor.MiddleLeft, true);
            Label(frame, gold + " G    /    Rainblooms x " + p.rainHerbs, 262, 274, 400, 32, 22, Mint, TextAnchor.MiddleRight, true);
            Label(frame, VitalsLine(), 250, 247, 420, 26, 16, Cream, TextAnchor.MiddleRight);
            Panel(frame, 0, 222, 900, 2, Edge);

            string flavor = p.Raining
                ? "Rain is falling! Fresh Rainblooms open outdoors across the coast — bring them here."
                : "Daytime market (05:00 - 19:59). Bram's Forge and Sera's Apothecary stay open all night.";
            Label(frame, message ?? flavor, 0, 197, 880, 34, 18, message == null ? Gold : Mint, TextAnchor.MiddleCenter, true);

            void Row(float y, Sprite icon, string title, string sub, string effect, string btn, Func<string> act, bool highlight = false)
            {
                int slot = buttons.Count;
                var row = Panel(frame, 0, y, 900, 62, Blue).transform;
                if (icon) Panel(row, -418, 0, 48, 48, Color.white, icon).preserveAspect = true;
                Label(row, title, -252, 13, 256, 28, 19, Gold, TextAnchor.MiddleLeft, true);
                Label(row, sub, -252, -14, 256, 24, 15, Mint, TextAnchor.MiddleLeft);
                Label(row, effect, 46, 0, 340, 50, 17, Cream, TextAnchor.MiddleLeft);
                ActionButton(row, btn, 340, 0, 196, () => OpenDayStall(slot, act()), highlight, 44);
            }

            // 1. Rainbloom Tea (instant full restore + 60s Ward)
            Row(142, SeasonArt.Rainbloom, "Steep Rainbloom Tea", "Have " + p.rainHerbs + " Rainbloom",
                "Restore full HP, MP & STA + 60s Ward (-35% dmg).", "1 Rainbloom", () =>
                {
                    if (!p.SpendRainHerbs(1)) return "Gather a Rainbloom outdoors while it is raining.";
                    HarborGame.RestoreStatus(false);
                    ApplySeasonBuff(HarborMarket.Ward);
                    game.Save();
                    PlayChime();
                    return "Drank Rainbloom Tea!   Full restore + 60s Aegis Ward.";
                }, p.rainHerbs > 0);

            // 2. Press Rainbloom into River Tonic + Gold
            Row(72, HarborArt.Supply(3), "Press Rainbloom Tonic", "Tonics  " + bag.Count(HarborMarket.Tonic) + " / " + SupplyPack.TonicCap,
                "Trade 1 Rainbloom for +1 River Tonic and +10 G.", "1 Rainbloom", () =>
                {
                    if (p.rainHerbs < 1) return "You need 1 Rainbloom gathered in the rain.";
                    if (bag.FullForCarry(HarborMarket.Tonic)) return "Your River Tonic pouch is already full.";
                    p.SpendRainHerbs(1);
                    bag.AddCapped(HarborMarket.Tonic, 1);
                    if (EconomyManager.Instance) EconomyManager.Instance.AddGold(10);
                    game.Save();
                    PlayChime();
                    return "Pressed +1 River Tonic and +10 G from your Rainbloom!";
                });

            // 3. Sell Rainbloom
            Row(2, SeasonArt.Rainbloom, "Sell Rainbloom", "Rare rain-only coastal herb",
                "Clara pays 12 G each (Vesper pays more at night).", "Sell   /   +12 G", () =>
                {
                    if (!p.SpendRainHerbs(1)) return "No Rainblooms in your satchel.";
                    if (EconomyManager.Instance) EconomyManager.Instance.AddGold(12);
                    game.Save();
                    PlayChime();
                    return "Sold 1 Rainbloom for +12 G.";
                });

            // 4. Discount Daytime River Tonic
            Row(-68, HarborArt.Supply(3), "Fresh River Tonic", "Daytime special   /   " + bag.Count(HarborMarket.Tonic) + " / " + SupplyPack.TonicCap,
                "Restore +5 HP and +18 MP (1 G daytime discount).", "Buy   /   7 G", () =>
                {
                    if (!EconomyManager.Instance) return "Shop unavailable.";
                    if (bag.FullForCarry(HarborMarket.Tonic)) return "River Tonic pouch is full (" + SupplyPack.TonicCap + " max).";
                    if (EconomyManager.Instance.CurrentGold < 7) return "Need 7 G for Fresh River Tonic.";
                    EconomyManager.Instance.SpendGold(7);
                    bag.AddCapped(HarborMarket.Tonic, 1);
                    game.Save();
                    PlayChime();
                    return "Bought Fresh River Tonic   /   " + bag.Count(HarborMarket.Tonic) + " / " + SupplyPack.TonicCap;
                });

            // 5. Gale Draught
            Row(-138, HarborArt.Supply(5), "Gale Draught", "Pouch   " + bag.Count(HarborMarket.Draught) + " / " + SupplyPack.BuffCap,
                "+28% movement speed & faster skills for 45s.", "Buy   /   14 G", () =>
                {
                    int before = bag.Count(HarborMarket.Draught);
                    string res = game.BuyItem(HarborMarket.Draught);
                    if (bag.Count(HarborMarket.Draught) > before) PlayChime();
                    return res;
                });

            Panel(frame, 0, -196, 900, 2, Edge);
            int packSlot = buttons.Count;
            ActionButton(frame, "Open backpack", -300, -248, 280, () => Pack(() => OpenDayStall(packSlot)), false, 46);
            Label(frame, "Day " + p.Day + "   /   " + p.ClockLabel + "   (" + p.PhaseName + ")", 0, -248, 300, 40, 17, Grey);
            ActionButton(frame, "Leave", 300, -248, 280, Play, true, 46);
            Select(Mathf.Clamp(selected, 0, buttons.Count - 1));
        }

        internal void OpenNightMarket(int selected = 0, string message = null)
        {
            var p = game.Progress;
            var bag = game.Bag;
            if (!p.IsNight)
            {
                Play();
                Notify("Vesper's Night Market opens at dusk (20:00 - 04:59).");
                return;
            }

            Begin(Page.Shop, Play);
            var frame = Frame(root, 0, 0, 1000, 640);
            int gold = GoldNow;
            bool fullMoon = p.FullMoon;

            string title = fullMoon ? "Vesper's Night Market   /   FULL MOON" : "Vesper's Night Market";
            Label(frame, title, -200, 272, 540, 50, 29, fullMoon ? Mint : Gold, TextAnchor.MiddleLeft, true);
            Label(frame, gold + " G    /    Rainblooms x " + p.rainHerbs, 265, 282, 420, 32, 21, Mint, TextAnchor.MiddleRight, true);
            Label(frame, VitalsLine(), 255, 255, 420, 24, 15, Cream, TextAnchor.MiddleRight);
            Panel(frame, 0, 232, 920, 2, Edge);

            string flavor = fullMoon
                ? "The Full Moon hangs bright! Rare lunar wares are on the table, and Moonlit Phantoms roam the wilds."
                : "Open 20:00 - 04:59. Trade Rainbloom herbs, stock night curios, or claim bounties on night monsters.";
            Label(frame, message ?? flavor, 0, 207, 900, 34, 18, message == null ? (fullMoon ? Mint : Gold) : Mint, TextAnchor.MiddleCenter, true);

            void Row(float y, Sprite icon, string itemTitle, string sub, string effect, string btn, Func<string> act, bool highlight = false)
            {
                int slot = buttons.Count;
                var row = Panel(frame, 0, y, 920, 58, Blue).transform;
                if (icon) Panel(row, -428, 0, 44, 44, Color.white, icon).preserveAspect = true;
                Label(row, itemTitle, -260, 12, 264, 26, 18, highlight ? Mint : Gold, TextAnchor.MiddleLeft, true);
                Label(row, sub, -260, -13, 264, 22, 14, Grey, TextAnchor.MiddleLeft);
                Label(row, effect, 44, 0, 346, 48, 16, Cream, TextAnchor.MiddleLeft);
                ActionButton(row, btn, 348, 0, 200, () => OpenNightMarket(slot, act()), highlight, 42);
            }

            // 1. Night-exclusive Sunburst Elixir bargain
            int elixirPrice = fullMoon ? 10 : 14;
            Row(152, HarborArt.Supply(6), fullMoon ? "Lunar Sunburst Elixir" : "Smuggled Sunburst Elixir",
                "Pouch  " + bag.Count(HarborMarket.Elixir) + " / " + SupplyPack.ElixirCap + (fullMoon ? "   /   Full Moon deal" : "   /   Night price"),
                "Fully restore HP, MP and Stamina anytime.", "Buy   /   " + elixirPrice + " G", () =>
                {
                    if (!EconomyManager.Instance) return "Shop unavailable.";
                    if (bag.FullForCarry(HarborMarket.Elixir)) return "Elixir pouch is full (" + SupplyPack.ElixirCap + " max).";
                    if (EconomyManager.Instance.CurrentGold < elixirPrice) return "Need " + elixirPrice + " G.";
                    EconomyManager.Instance.SpendGold(elixirPrice);
                    bag.AddCapped(HarborMarket.Elixir, 1);
                    if (fullMoon) p.AddDust(2);
                    game.Save();
                    PlayChime();
                    return fullMoon ? "Bought Lunar Elixir + 2 Skill dust!" : "Bought Sunburst Elixir   /   " + bag.Count(HarborMarket.Elixir) + " / " + SupplyPack.ElixirCap;
                }, fullMoon);

            // 2. Night Battle Curio (Whetstone + Ward choice / Whetstone discount)
            Row(88, HarborArt.Supply(4), "Nightforged Whetstone",
                "Pouch  " + bag.Count(HarborMarket.Whetstone) + " / " + SupplyPack.BuffCap + "   /   Save 3 G",
                "+3 Attack power for 60 seconds.", "Buy   /   15 G", () =>
                {
                    if (!EconomyManager.Instance) return "Shop unavailable.";
                    if (bag.FullForCarry(HarborMarket.Whetstone)) return "Whetstone pouch is full (" + SupplyPack.BuffCap + " max).";
                    if (EconomyManager.Instance.CurrentGold < 15) return "Need 15 G.";
                    EconomyManager.Instance.SpendGold(15);
                    bag.AddCapped(HarborMarket.Whetstone, 1);
                    game.Save();
                    PlayChime();
                    return "Bought Cinder Whetstone   /   " + bag.Count(HarborMarket.Whetstone) + " / " + SupplyPack.BuffCap;
                });

            // 3. Rainbloom Moondew Brew (1 Rainbloom -> Full heal + Attack & Ward buffs!)
            Row(24, SeasonArt.Rainbloom, "Moondew Brew",
                "Have " + p.rainHerbs + " Rainbloom",
                "Full HP/MP/STA + 60s Attack (+3) & Ward (-35% dmg).", "1 Rainbloom", () =>
                {
                    if (!p.SpendRainHerbs(1)) return "Gather a Rainbloom in the rain first.";
                    HarborGame.RestoreStatus(false);
                    ApplySeasonBuff(HarborMarket.Whetstone);
                    ApplySeasonBuff(HarborMarket.Ward);
                    game.Save();
                    PlayChime();
                    return "Moondew Brew!   Full restore + 60s Attack & Aegis Ward!";
                }, p.rainHerbs > 0);

            // 4. Rainbloom Alchemist Exchange (2 Rainbloom -> +6 Skill Dust & +1 Cinder Shard)
            Row(-40, SeasonArt.Rainbloom, "Rainbloom Alchemy",
                "Skill dust  " + p.skillDust + "   /   Shards  " + bag.forgeStock[HarborArmory.Shard],
                "Exchange 2 Rainblooms for +6 Skill dust & +1 Cinder shard.", "2 Rainblooms", () =>
                {
                    if (!p.SpendRainHerbs(2)) return "Need 2 Rainblooms for Vesper's alchemy exchange.";
                    p.AddDust(6);
                    bag.AddMaterial(HarborArmory.Shard, 1);
                    game.Save();
                    PlayChime();
                    return "Alchemist exchange!   +6 Skill dust & +1 Cinder shard.";
                });

            // 5. Sell Rainbloom at Night Market top price (+15 G)
            Row(-104, SeasonArt.Rainbloom, "Sell Rainbloom (Night Rate)",
                "Have " + p.rainHerbs + " Rainbloom   /   Best price",
                "Vesper buys rare rain herbs for 15 G each.", "Sell   /   +15 G", () =>
                {
                    if (!p.SpendRainHerbs(1)) return "No Rainblooms to sell.";
                    if (EconomyManager.Instance) EconomyManager.Instance.AddGold(15);
                    game.Save();
                    PlayChime();
                    return "Sold 1 Rainbloom to Vesper for +15 G!";
                });

            // 6. Special row: Full Moon Lunar Charm (permanent +2 Max HP) OR Night Hunt Bounty
            bool charmOwned = p.HasNightCurio(0);
            if (fullMoon && !charmOwned)
            {
                Row(-168, SeasonArt.LunarFrames[0], "Lunar Tide Charm (Full Moon)",
                    "Permanent charm   /   One per journey",
                    "+2 Permanent Max HP & full recovery.", p.rainHerbs > 0 ? "25 G + 1 Herb" : "35 G", () =>
                    {
                        if (!EconomyManager.Instance || !PlayerHealth.Instance) return "Unavailable.";
                        bool useHerb = p.rainHerbs > 0;
                        int cost = useHerb ? 25 : 35;
                        if (EconomyManager.Instance.CurrentGold < cost) return "Need " + cost + " G" + (useHerb ? " and 1 Rainbloom." : ".");
                        if (useHerb && !p.SpendRainHerbs(1)) return "Need 1 Rainbloom.";
                        EconomyManager.Instance.SpendGold(cost);
                        p.ClaimNightCurio(0);
                        PlayerHealth.Instance.BuffMaxHealth(2);
                        HarborGame.RestoreStatus(false);
                        game.Save();
                        PlayChime();
                        return "Lunar Tide Charm!   +2 Permanent Max HP & full recovery!";
                    }, true);
            }
            else
            {
                bool bounty1Done = p.HasNightCurio(1);
                bool bounty2Done = p.HasNightCurio(2);
                int need = !bounty1Done ? 1 : 3;
                bool allDone = bounty1Done && bounty2Done;
                string sub = allDone ? "All night hunt bounties claimed (" + p.nightHunts + " slain)"
                    : "Night monsters slain: " + p.nightHunts + " / " + need;
                string rewardDesc = !bounty1Done ? "Slay 1 wilderness night monster for +15 G & +3 Skill dust."
                    : !bounty2Done ? "Slay 3 wilderness night monsters for +30 G & +1 Cinder shard."
                    : "The wild roads remember your lantern. Safe travels!";
                Row(-168, SeasonArt.StalkerFrames[0], "Night Hunt Bounty", sub, rewardDesc,
                    allDone ? "Claimed" : (p.nightHunts >= need ? "Claim bounty" : "Hunt at night"), () =>
                    {
                        if (allDone) return "All night hunt bounties have been claimed.";
                        if (p.nightHunts < need) return "Hunt night monsters in wild inland maps after 20:00 (" + p.nightHunts + " / " + need + ").";
                        if (!bounty1Done)
                        {
                            p.ClaimNightCurio(1);
                            if (EconomyManager.Instance) EconomyManager.Instance.AddGold(15);
                            p.AddDust(3);
                            game.Save();
                            PlayChime();
                            return "Night Hunt Bounty I claimed!   +15 G & +3 Skill dust.";
                        }
                        p.ClaimNightCurio(2);
                        if (EconomyManager.Instance) EconomyManager.Instance.AddGold(30);
                        bag.AddMaterial(HarborArmory.Shard, 1);
                        game.Save();
                        PlayChime();
                        return "Night Hunt Bounty II claimed!   +30 G & +1 Cinder shard.";
                    }, !allDone && p.nightHunts >= need);
            }

            Panel(frame, 0, -212, 920, 2, Edge);
            int packSlot = buttons.Count;
            ActionButton(frame, "Open backpack", -310, -260, 280, () => Pack(() => OpenNightMarket(packSlot)), false, 46);
            Label(frame, "Day " + p.Day + "   /   " + p.ClockLabel + "   /   " + (fullMoon ? "Full Moon" : "Night"), 0, -260, 320, 40, 17, fullMoon ? Mint : Grey);
            ActionButton(frame, "Leave", 310, -260, 280, Play, true, 46);
            Select(Mathf.Clamp(selected, 0, buttons.Count - 1));
        }
    }
}
