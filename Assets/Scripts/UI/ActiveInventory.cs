using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Cinderport;

// Keep stable slot numbers in saves even if a scene has gaps in its inventory.
public class ActiveInventory : Singleton<ActiveInventory>
{
    public const int SlotCount = HarborArmory.SlotCount;
    private readonly WeaponInfo[] catalog = new WeaponInfo[HarborArmory.WeaponCount];
    private readonly Sprite[] icons = new Sprite[HarborArmory.WeaponCount];
    private float nextSwapHint;
    private int lastSwapFrame = -1;
    public int SelectedSlot { get; private set; } = -1;
    public int PreviousSlot { get; private set; } = -1;
    public int Count { get; private set; }
    internal int Revision { get; private set; }

    internal int IdAt(int slot) => (uint)slot >= SlotCount ? -1 :
        HarborGame.Instance ? HarborGame.Instance.Armory.loadout[slot] : slot;
    internal WeaponInfo CatalogInfo(int id) => (uint)id < catalog.Length ? catalog[id] : null;
    internal Sprite CatalogIcon(int id) => (uint)id < icons.Length ? icons[id] : null;
    public WeaponInfo Info(int slot) => CatalogInfo(IdAt(slot));
    public Sprite Icon(int slot) => CatalogIcon(IdAt(slot));

    protected override void Awake()
    {
        base.Awake();
        // The active icon is shared. Read all five defaults before it changes.
        // Hide it until gameplay starts, including on a duplicate scene canvas.
        var row = transform.Find("Loadout");
        if (row) row.gameObject.SetActive(false);
        else
        {
            // Old serialized scenes only have legacy grid cells.
            foreach (Transform child in transform) child.gameObject.SetActive(false);
            foreach (var fade in GetComponents<InventoryFade>()) fade.enabled = false;
        }
        if (Instance != this) return;
        for (int i = 0; i < HarborArmory.LegacyCount; i++)
        {
            var cell = row ? (i == 0 ? row.Find("Slot 1") : transform.Find("Reserve/Slot " + (i+1))) : i < transform.childCount ? transform.GetChild(i) : null;
            if (!cell) continue;
            var source = cell.GetComponentInChildren<InventorySlot>(true);
            if (!row) cell.gameObject.SetActive(false);
            var info = source ? source.GetWeaponInfo() : null;
            if (!info || !info.weaponPrefab || info.weaponPrefab.GetComponent<IWeapon>() == null) continue;
            catalog[i] = info;
            var icon = cell.Find(row ? "Icon" : "Image");
            if (icon && icon.TryGetComponent(out Image image)) icons[i] = image.sprite;
            if (!icons[i] && info.weaponPrefab.TryGetComponent(out SpriteRenderer sprite)) icons[i] = sprite.sprite;
            Count++;
        }

        // Build templates once under the persistent canvas. The inactive
        // container keeps them out of the scene and out of the live bar.
        var templates = new GameObject("Armory templates");
        templates.SetActive(false);
        templates.transform.SetParent(transform, false);
        ArmoryArt.BuildNewCatalog(templates.transform, catalog, icons);
    }

    private void OnDestroy()
    {
        for (int id = HarborArmory.LegacyCount; id < catalog.Length; id++)
            if (catalog[id]) Destroy(catalog[id]);
    }

    // Replacing the active slot must replace the actual actor too. A swap
    // follows the displaced weapon for X, while cooldowns stay on WeaponInfo.
    internal bool Assign(int slot, int id)
    {
        var game = HarborGame.Instance;
        if (!game || game.Busy || !CanEquip || (uint)slot >= SlotCount ||
            !game.CanWield(id) || !CatalogInfo(id)) return false;
        int old = IdAt(SelectedSlot), previous = IdAt(PreviousSlot);
        if (!ActiveWeapon.Instance.Equip(catalog[id])) return false;
        game.Armory.EquipToSlot(slot, id);
        SelectedSlot = slot;
        int alternate = game.Armory.SlotOf(old != id ? old : previous);
        if (alternate < 0 || alternate == slot) alternate = game.Armory.SlotOf(previous);
        PreviousSlot = alternate >= 0 && alternate != slot ? alternate : Step(slot, 1);
        Revision++;
        game.Save();
        return true;
    }

    private static bool CanEquip => PlayerHealth.Instance && !PlayerHealth.Instance.isDead && ActiveWeapon.Instance;

    public void EquipStartingWeapon() => RestoreSlot(0);

    bool Available(int slot) => Info(slot) && (!HarborGame.Instance || HarborGame.Instance.CanWield(IdAt(slot)));

    public void RestoreSlot(int index, int previous = -1)
    {
        if (!CanEquip) return;
        if (!Available(index)) index = Step(-1, 1);
        // Old saves made in all-access mode may name two unavailable weapons.
        if (index < 0 && HarborGame.Instance && HarborGame.Instance.CanWield(HarborArmory.Sword))
        {
            HarborGame.Instance.Armory.EquipToSlot(0, HarborArmory.Sword);
            index = 0;
        }
        if (!Equip(index)) return;
        PreviousSlot = Available(previous) && previous != index ? previous : Step(index, 1);
    }

    private int Step(int current, int direction)
    {
        for (int step = 1; step <= SlotCount; step++)
        {
            int target = (current + direction * step + SlotCount) % SlotCount;
            if (Available(target)) return target;
        }
        return -1;
    }

    // Only gameplay requests show feedback. Restores and Armory use Equip/Assign directly.
    internal void Cycle() => RequestSwap(Step(SelectedSlot, 1));

    private void RequestSwap(int target)
    {
        if (HarborWorld.Solo || HarborGame.Blocked || !CanEquip || lastSwapFrame == Time.frameCount) return;
        lastSwapFrame = Time.frameCount; // A HUD click and a shortcut must not switch twice.
        if (target != SelectedSlot && Available(target))
        {
            Equip(target);
            return;
        }
        // Step wraps to the current slot when it's the only usable weapon.
        var game = HarborGame.Instance;
        if (!game || Time.unscaledTime < nextSwapHint) return;
        nextSwapHint = Time.unscaledTime + 4f;
        game.Notify(game.AvailableWeapons > 1
            ? "Equip a second weapon in Armory to switch."
            : "You have one weapon. Find another to switch.");
    }

    internal bool Equip(int index)
    {
        if (!CanEquip || !Available(index)) return false;
        if (!ActiveWeapon.Instance.Equip(Info(index))) return false;
        if (SelectedSlot != index) PreviousSlot = SelectedSlot;
        SelectedSlot = index;
        return true;
    }

    private void Update()
    {
        if (Cinderport.HarborWorld.Solo || HarborGame.Blocked || !CanEquip) return;
        var keyboard = Keyboard.current;
        var pad = Gamepad.current;
        var mouse = Mouse.current;
        int target = -1;
        if (keyboard != null)
        {
            // Edge detection also lets 1 + 2 be held together without selecting
            // 1 again when 2 is released, unlike a single composite Value action.
            for (int i = 0; i < SlotCount; i++)
            {
                if (keyboard[Key.Digit1 + i].wasPressedThisFrame ||
                    keyboard[Key.Numpad1 + i].wasPressedThisFrame) target = i;
            }
        }
        if (target >= 0 && target == SelectedSlot) return;
        if (pad != null)
        {
            if (pad.dpad.up.isPressed || pad.dpad.down.isPressed) return;
            if (pad.dpad.right.wasPressedThisFrame) target = Step(SelectedSlot, 1);
            else if (pad.dpad.left.wasPressedThisFrame) target = Step(SelectedSlot, -1);
        }
        if (target < 0)
        {
            bool swap = HarborSettings.QuickSwap || Input.GetMouseButtonDown(2) ||
                (mouse != null && mouse.middleButton.wasPressedThisFrame) ||
                (pad != null && (pad.rightStickButton.wasPressedThisFrame ||
                    (!HarborSettings.DirectSpells && pad.buttonNorth.wasPressedThisFrame)));
            float scroll = mouse != null ? mouse.scroll.ReadValue().y : 0;
            if (Mathf.Abs(scroll) < .01f) scroll = Input.mouseScrollDelta.y;
            if (swap) target = Step(SelectedSlot, 1);
            else if (Mathf.Abs(scroll) >= .01f) target = Step(SelectedSlot, scroll < 0 ? 1 : -1);
        }
        if (target >= 0) RequestSwap(target);
    }
}
