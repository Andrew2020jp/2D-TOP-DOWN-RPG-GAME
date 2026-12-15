using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        const int LoadoutSize = HarborArmory.SlotCount;
        int armorySlot;

        // The loadout, weapon cards and preview form a grid, unlike the other menus.
        // Navigate by screen position, including the shorter last row.
        bool ArmoryNavigation(Gamepad pad)
        {
            var keys = Keyboard.current;
            if (keys != null)
                for (int i = 0; i < LoadoutSize; i++)
                    if (keys[Key.Digit1 + i].wasPressedThisFrame || keys[Key.Numpad1 + i].wasPressedThisFrame)
                    {
                        buttons[i].onClick.Invoke();
                        return true;
                    }
            bool Left() => pad != null && (pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame);
            bool Right() => pad != null && (pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame);
            if (pad != null && (pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame))
            {
                int step = pad.leftShoulder.wasPressedThisFrame ? -1 : 1;
                buttons[(armorySlot + step + LoadoutSize) % LoadoutSize].onClick.Invoke();
                return true;
            }
            Vector2 dir;
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Left()) dir = Vector2.left;
            else if (Input.GetKeyDown(KeyCode.RightArrow) || Right()) dir = Vector2.right;
            else if (Input.GetKeyDown(KeyCode.UpArrow) ||
                (pad != null && (pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame))) dir = Vector2.up;
            else if (Input.GetKeyDown(KeyCode.DownArrow) ||
                (pad != null && (pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame))) dir = Vector2.down;
            else return false;
            int next = focus;
            float best = float.MaxValue;
            for (int i = 0; i < buttons.Count; i++)
            {
                Vector2 delta = buttons[i].transform.position - buttons[focus].transform.position;
                float forward = Vector2.Dot(delta, dir);
                if (forward <= 1) continue;
                float offset = Mathf.Abs(Vector2.Dot(delta, Vector2.Perpendicular(dir)));
                float score = forward + offset * 2.5f;
                if (score < best) { best = score; next = i; }
            }
            Select(next);
            return true;
        }

        RectTransform ArmoryTile(Transform parent, string name, float x, float y, float w, float h, bool marked, Action action)
        {
            var rim = Panel(parent, x, y, w, h, marked ? Mint : Edge).rectTransform;
            rim.name = name;
            var face = Panel(rim, 0, 0, w - 4, h - 4, Color.white);
            face.raycastTarget = true;
            var button = rim.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            Register(button, action, false);
            var colors = button.colors;
            colors.normalColor = marked ? Hex(0x204751) : Blue;
            colors.highlightedColor = colors.selectedColor = marked ? Hex(0x24666a) : Hex(0x35517c);
            button.colors = colors;
            return rim;
        }

        string PriceLine(HarborArmory.Recipe price)
        {
            string text = price.gold + " G";
            if (price.wood > 0) text += "   " + price.wood + " wood";
            if (price.herbs > 0) text += "   " + price.herbs + " herbs";
            if (price.ore > 0) text += "   " + price.ore + " ore";
            void Part(int id, int need)
            {
                if (need > 0) text += "   " + HarborArmory.Materials[id] + " " + game.Bag.forgeStock[id] + "/" + need;
            }
            Part(price.material, price.units);
            Part(HarborArmory.Shard, price.shards);
            Part(HarborArmory.Core, price.cores);
            return text;
        }

        void Equipment(Action close, bool smith = false, int target = -1, int preview = -1,
            string message = null, int selected = -1)
        {
            var inventory = ActiveInventory.Instance;
            if (!inventory || inventory.Count == 0) return;
            Begin(Page.Equipment, close);
            var data = game.Armory;
            if (target < 0) target = Mathf.Max(0, inventory.SelectedSlot);
            armorySlot = target;
            if (preview < 0) preview = smith ? HarborArmory.Spear : inventory.IdAt(target);
            bool owned = game.CanWield(preview);
            var info = inventory.CatalogInfo(preview);
            var entry = HarborArmory.Catalog[preview];
            int existing = data.SlotOf(preview);
            int rank = data.RefineLevel(preview);
            var price = game.AllAccess || !game.Progress.WeaponReady(preview,game.Growth.Level) ? default : data.Cost(preview, game.Progress);
            var panel = Frame(root, 0, 0, 1160, 648);
            Label(panel, smith ? "Bram's smithy" : "Armory", -365, 266, 352, 54, 36, Gold, TextAnchor.MiddleLeft, true);
            string totals = smith ? GoldNow + " G     " + game.Spare(0) + " wood     " + game.Spare(1) +
                " herbs     " + game.Spare(2) + " ore" : game.AvailableWeapons + " / " + HarborArmory.WeaponCount + " collected";
            Label(panel, totals, 280, 268, 520, 38, 21, Mint, TextAnchor.MiddleRight, true);
            Panel(panel, 0, 226, 1082, 2, Edge);
            Label(panel, "LOADOUT", -457, 197, 170, 28, 16, Grey, TextAnchor.MiddleLeft, true);
            Label(panel, "Slot " + (target + 1), -308, 197, 103, 28, 17, Mint, TextAnchor.MiddleRight, true);
            Label(panel, "COLLECTION", -42, 197, 386, 28, 16, Grey, TextAnchor.MiddleLeft, true);
            Label(panel, owned ? "WEAPON DETAILS" : "HOW TO UNLOCK", 357, 197, 364, 28, 16, Grey, TextAnchor.MiddleLeft, true);

            // Selecting a destination or browsing a locked weapon never changes gear.
            for (int i = 0; i < LoadoutSize; i++)
            {
                int slot = i;
                int id = inventory.IdAt(slot);
                var item = inventory.Info(slot);
                bool active = slot == inventory.SelectedSlot;
                var tile = ArmoryTile(panel, "Target slot " + (i+1), -400, 138 - i * 76, 285, 68,
                    target == i, () => Equipment(close, smith, slot, preview, null, slot));
                Label(tile, (i+1).ToString(), -120, 0, 33, 32, 21, target == i ? Mint : Grey, TextAnchor.MiddleCenter, true);
                // A reserved catalogue ID is not gear the player can use yet.
                if (!game.CanWield(id) || !item) continue;
                if (inventory.Icon(i)) Panel(tile, -79, 0, 46, 46, Color.white, inventory.Icon(i)).preserveAspect = true;
                Label(tile, item.Title, 43, 11, 178, 26, 18, Cream, TextAnchor.MiddleLeft, true);
                int level = data.RefineLevel(id);
                string tag = active ? "In hand" : slot == inventory.PreviousSlot ? "Quick swap" : "Ready";
                Label(tile, tag + (level > 0 ? "   +" + level : ""), 43, -13, 178, 22, 15, active ? Mint : Grey, TextAnchor.MiddleLeft);
            }

            for (int i = 0; i < HarborArmory.WeaponCount; i++)
            {
                int id = i, slot = data.SlotOf(id);
                bool open = game.CanWield(id);
                float x = -174 + 132 * (i % 3), y = 129 - 95 * (i / 3);
                var card = ArmoryTile(panel, "Preview " + HarborArmory.Catalog[id].key, x, y, 123, 87,
                    id == preview, () => Equipment(close, smith, target, id));
                var icon = inventory.CatalogIcon(id);
                if (icon) Panel(card, 0, 13, 48, 48, open ? Color.white : Hex(0x8999b2), icon).preserveAspect = true;
                if (open && slot >= 0) Label(card, (slot + 1).ToString(), -45, 27, 22, 20, 15, Mint, TextAnchor.MiddleCenter, true);
                if (!open)
                {
                    Panel(card, 43, 26, 15, 12, Gold);
                    Panel(card, 43, 33, 11, 8, Gold);
                    Panel(card, 43, 32, 6, 4, Ink);
                    Panel(card, 43, 26, 3, 5, Ink);
                }
                else if (data.RefineLevel(id) > 0) Label(card, "+" + data.RefineLevel(id), 42, 26, 30, 20, 15, Gold);
                Label(card, HarborArmory.Catalog[i].title, 0, -25, 115, 30, 15, open ? Cream : Grey, TextAnchor.MiddleCenter, true);
            }
            Label(panel, "At Bram's\nForge & refine", 90, -156, 122, 73, 16, Gold, TextAnchor.MiddleCenter, true);

            var details = Panel(panel, 358, -14, 366, 374, Blue).rectTransform;
            Panel(details, 0, 183, 366, 4, owned ? Mint : Gold);
            var art = inventory.CatalogIcon(preview);
            if (art) Panel(details, -128, 129, 83, 83, Color.white, art).preserveAspect = true;
            Label(details, entry.style + (owned ? "    /    +" + rank : "    /    LOCKED"), 39, 145, 236, 24, 15,
                owned ? Mint : Gold, TextAnchor.MiddleLeft, true);
            Label(details, entry.title, 43, 113, 244, 40, 24, Cream, TextAnchor.MiddleLeft, true);
            Panel(details, 0, 79, 322, 2, Edge);
            void Stat(float x, string key, string value)
            {
                Label(details, key, x, 54, 110, 23, 14, Grey, TextAnchor.MiddleCenter, true);
                Label(details, value, x, 24, 109, 33, 22, Cream, TextAnchor.MiddleCenter, true);
            }
            int hits = preview == HarborArmory.Scattergun ? 5 : preview == HarborArmory.FrostGrimoire ? 2 : 1;
            Stat(-110, "DAMAGE", info ? info.Damage + (hits == 1 ? "" : " x " + hits) : "-");
            Stat(0, "COOLDOWN", info ? info.Cooldown.ToString("0.##") + " s" : "-");
            Stat(110, "RANGE", (info && info.Reach > 0 ? info.Reach : entry.range).ToString("0.#") + " m");
            string spend = HarborArmory.Energy(preview, rank) + " STA" +
                (HarborArmory.Mana(preview) > 0 ? " + " + HarborArmory.Mana(preview) + " MP" : "");
            Label(details, spend + (rank >= 5 ? "   /   AWAKENED" : ""), 0, -6, 326, 22, 16, Gold, TextAnchor.MiddleCenter, true);
            Label(details, rank >= 5 ? HarborArmory.Milestone(preview, rank) : entry.trait, 0, -36, 326, 40, 16, Cream);
            string hint = !owned ? "Locked" : existing < 0 ? "In collection. Choose a slot on the left." :
                existing == target ? "Already in slot " + (target+1) + "." :
                "Swap slots " + (existing+1) + " and " + (target+1) + ".";
            if (smith && owned && price.gold > 0)
            {
                if (game.Bag.forgeStock[price.material] < price.units)
                    hint = HarborArmory.Sources[price.material];
                else if (game.Bag.forgeStock[HarborArmory.Shard] < price.shards)
                    hint = HarborArmory.Sources[HarborArmory.Shard];
                else if (game.Bag.forgeStock[HarborArmory.Core] < price.cores)
                    hint = HarborArmory.Sources[HarborArmory.Core];
                else hint = HarborArmory.Milestone(preview, rank+1);
            }
            Label(details, hint, 0, -77, 328, 52, 17, owned ? Mint : Gold);
            if (owned && info)
            {
                string verb = existing < 0 ? "Equip in slot " : existing == target ? "Wield slot " : "Swap into slot ";
                ActionButton(details, verb + (target+1), 0, -141, 306, () =>
                {
                    if (inventory.Assign(target, preview))
                    {
                        PlayChime();
                        Equipment(close, smith, target, preview, entry.title + " equipped in slot " + (target+1) + ".");
                    }
                }, true, 47);
            }
            else Label(details, price.gold > 0 ? "Forge for  " + PriceLine(price) : "Unavailable", 0, -141, 332, 62, 18, Grey, TextAnchor.MiddleCenter, true);

            Panel(panel, 0, -219, 1082, 2, Edge);
            if (smith && price.gold > 0)
            {
                string verb = owned ? "Refine to +" + (rank+1) : "Forge";
                string cost = PriceLine(price);
                bool enough = price.Affordable(GoldNow, game.Bag, game.Progress);
                Label(panel, message ?? (enough ? cost : "Need   " + cost), -277, -264, 526, 54, 18,
                    enough || message != null ? Mint : Gold, TextAnchor.MiddleLeft, true);
                ActionButton(panel, verb, 151, -264, 274, () =>
                {
                    void Again(string note) => Equipment(close, true, target, preview, note);
                    if (!enough) { Again("Short on supplies. Recipe   /   " + cost); return; }
                    Confirm(verb + "   /   " + entry.title, cost + (owned ? "\n" + HarborArmory.Milestone(preview, rank+1) : ""),
                        verb, () => {
                            bool done = game.CraftEquipment(preview, owned ? rank : -1);
                            if (done) PlayChime();
                            Again(done ? entry.title + (owned ? " refined to +" + (rank+1) : " added to your collection.") : "No supplies spent.");
                        }, () => Again(null));
                }, enough, 47);
            }
            else
            {
                string help = smith ? (!owned ? "Locked" :
                    rank >= HarborArmory.ChapterOneMax ? "Awakened   /   Chapter 1 maximum reached." :
                    game.Progress.RefineCap == 2 ? "Defeat the Kiln Warden to unlock +3 and lower stamina costs." :
                    game.Progress.RefineCap == 3 ? "Defeat the Tide Oracle to unlock +4." :
                    "Recover 3 inland relics to unlock +5 awakening.") :
                    (HarborSettings.UsingPad ? HarborSettings.PadTabs : "1 - 5") + "  select a slot. Choose a weapon, then confirm on the right.";
                Label(panel, message ?? help, -130, -264, 820, 52, 18, message != null ? Mint : Grey, TextAnchor.MiddleLeft);
            }
            ActionButton(panel, smith ? "Back to shop" : "Back", 423, -264, 235, close, false, 47);
            Select(selected < 0 ? LoadoutSize + preview : selected);
        }
    }
}
