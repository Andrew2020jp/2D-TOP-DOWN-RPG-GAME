using System;
using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        // The pause screen and the in-game shortcut share the same equipment list.
        void Equipment(Action close)
        {
            var inventory = ActiveInventory.Instance;
            if (!inventory || inventory.Count == 0) return;
            Begin(Page.Equipment, close);
            var panel = Frame(root, 0, 0, 890, 606);
            Label(panel, "Equipment", -234, 242, 330, 52, 34, Gold, TextAnchor.MiddleLeft, true);
            var current = inventory.Info(inventory.SelectedSlot);
            var other = inventory.Info(inventory.PreviousSlot);
            if (other && other != current)
                Label(panel, "Quick swap   [ " + (HarborSettings.UsingPad ? "RS" : HarborSettings.KeyName(9)) + " ]    " + other.Title,
                    210, 241, 381, 40, 19, Mint, TextAnchor.MiddleRight, true);

            Panel(panel, 0, 202, 800, 2, Edge);
            Label(panel, "SLOT", -365, 173, 68, 31, 15, Grey, TextAnchor.MiddleCenter, true);
            Label(panel, "WEAPON", -178, 173, 176, 31, 15, Grey, TextAnchor.MiddleLeft, true);
            Label(panel, "DAMAGE", 70, 173, 92, 31, 15, Grey, TextAnchor.MiddleCenter, true);
            Label(panel, "COOLDOWN", 193, 173, 115, 31, 15, Grey, TextAnchor.MiddleCenter, true);

            int selected = 0;
            for (int i = 0; i < ActiveInventory.SlotCount; i++)
            {
                int slot = i;
                var info = inventory.Info(slot);
                if (!info) continue;
                int row = buttons.Count;
                bool active = slot == inventory.SelectedSlot;
                if (active) selected = row;
                float y = 123 - row * 61;
                Panel(panel, 0, y, 804, 57, active ? Hex(0x283d54) : row % 2 == 0 ? Blue : Hex(0x17213b));
                if (active) Panel(panel, -400, y, 4, 57, Mint);
                Label(panel, HarborSettings.UsingPad ? SkillCooldownUI.PadHint(slot) : (slot + 1).ToString(),
                    -365, y, 62, 33, 20, active ? Mint : Grey, TextAnchor.MiddleCenter, true);
                var icon = inventory.Icon(slot);
                Panel(panel, -308, y, 45, 45, Hex(0xd6ae72));
                if (icon) Panel(panel, -308, y, 36, 36, Color.white, icon).preserveAspect = true;
                Label(panel, info.Title, -132, y+11, 268, 28, 20, Cream, TextAnchor.MiddleLeft, true);
                Label(panel, Description(info), -132, y-12, 268, 24, 16, Grey, TextAnchor.MiddleLeft);
                Label(panel, info.Damage.ToString(), 70, y, 80, 31, 20, Cream, TextAnchor.MiddleCenter, true);
                Label(panel, info.Cooldown.ToString("0.##") + " s", 193, y, 106, 31, 20, Cream);
                ActionButton(panel, active ? "Equipped" : "Equip", 329, y, 132, () =>
                {
                    if (inventory.Equip(slot)) close();
                }, active, 39);
            }
            Panel(panel, 0, -165, 800, 2, Edge);
            Label(panel, HarborSettings.UsingPad ? "D-pad selects a weapon. Press the right stick to swap back." :
                "Scroll to cycle. Middle click swaps back. Each weapon keeps its own cooldown.",
                0, -192, 808, 32, 17, Grey);
            Label(panel, HarborSettings.UsingPad ? "Y   Heal      /      RB   Lightning      /      LB   Shield      /      RT   Attack" :
                "Gamepad   /   D-pad  1 - 4     "+HarborSettings.FifthHint+"  5     Press right stick to swap",
                -95, -244, 609, 42, 17, Mint, TextAnchor.MiddleLeft);
            ActionButton(panel, "Back", 316, -244, 164, close, false, 42);
            Select(selected);
        }

        static string Description(WeaponInfo info)
        {
            var actor = info.weaponPrefab.GetComponent<IWeapon>();
            if (actor is GoldGun) return "Costs " + info.Cost + " gold per shot";
            if (actor is BroadSword) return "Heavy swing, long recovery";
            if (actor is Sword) return "Fast close-range swings";
            if (actor is Staff) return "Magic beam, no MP cost";
            if (actor is Bow) return "Ranged, no ammo cost";
            return "";
        }
    }
}
