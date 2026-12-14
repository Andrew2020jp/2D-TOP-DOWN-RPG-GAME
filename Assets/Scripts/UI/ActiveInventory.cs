using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Cinderport;

// Keep stable slot numbers in saves even if a scene has gaps in its inventory.
public class ActiveInventory : Singleton<ActiveInventory>
{
    public const int SlotCount = 5;
    private readonly WeaponInfo[] slots = new WeaponInfo[SlotCount];
    private readonly Sprite[] icons = new Sprite[SlotCount];
    public int SelectedSlot { get; private set; } = -1;
    public int PreviousSlot { get; private set; } = -1;
    public int Count { get; private set; }

    public WeaponInfo Info(int index) => (uint)index < SlotCount ? slots[index] : null;
    public Sprite Icon(int index) => (uint)index < SlotCount ? icons[index] : null;

    protected override void Awake()
    {
        base.Awake();
        // Always silence every legacy cell immediately, including on a duplicate
        // scene canvas that is queued for Destroy on a transition frame.
        for (int i = 0; i < transform.childCount; i++)
            transform.GetChild(i).gameObject.SetActive(false);
        foreach (var fade in GetComponents<InventoryFade>()) fade.enabled = false;
        if (!TryGetComponent(out CanvasGroup group)) group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0;
        group.blocksRaycasts = false;
        group.interactable = false;
        if (Instance != this) return;
        // Keep the owner active for input, but never render or hit-test its
        // legacy cells. The single hotbar uses the cached icons and items.
        for (int i = 0; i < Mathf.Min(SlotCount, transform.childCount); i++)
        {
            var cell = transform.GetChild(i);
            var source = cell.GetComponentInChildren<InventorySlot>(true);
            cell.gameObject.SetActive(false);
            var info = source ? source.GetWeaponInfo() : null;
            if (!info || !info.weaponPrefab || info.weaponPrefab.GetComponent<IWeapon>() == null) continue;
            slots[i] = info;
            foreach (var image in cell.GetComponentsInChildren<Image>(true))
            {
                if (image.transform == cell || image.name == "Active" || !image.sprite) continue;
                icons[i] = image.sprite;
                break;
            }
            if (!icons[i] && info.weaponPrefab.TryGetComponent(out SpriteRenderer sprite)) icons[i] = sprite.sprite;
            Count++;
        }
    }

    private static bool CanEquip => PlayerHealth.Instance && !PlayerHealth.Instance.isDead && ActiveWeapon.Instance;

    public void EquipStartingWeapon() => RestoreSlot(0);

    public void RestoreSlot(int index, int previous = -1)
    {
        if (!CanEquip) return;
        if (!Info(index)) index = Step(-1, 1);
        if (!Equip(index)) return;
        PreviousSlot = Info(previous) && previous != index ? previous : Step(index, 1);
    }

    private int Step(int current, int direction)
    {
        for (int step = 1; step <= SlotCount; step++)
        {
            int target = (current + direction * step + SlotCount) % SlotCount;
            if (slots[target]) return target;
        }
        return -1;
    }

    // The equipment menu can equip while paused. Gameplay inputs are gated separately.
    internal bool Equip(int index)
    {
        if (!CanEquip || !Info(index)) return false;
        if (index == SelectedSlot && ActiveWeapon.Instance.CurrentActiveWeapon) return true;
        if (!ActiveWeapon.Instance.Equip(slots[index])) return false;
        if (SelectedSlot != index) PreviousSlot = SelectedSlot;
        SelectedSlot = index;
        return true;
    }

    private void Update()
    {
        if (HarborGame.Blocked || !CanEquip) return;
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
        if (pad != null)
        {
            if (pad.dpad.up.wasPressedThisFrame) target = 0;
            else if (pad.dpad.right.wasPressedThisFrame) target = 1;
            else if (pad.dpad.down.wasPressedThisFrame) target = 2;
            else if (pad.dpad.left.wasPressedThisFrame) target = 3;
            else if (HarborSettings.FifthPressed(pad)) target = 4;
        }
        if (target < 0)
        {
            bool swap = HarborSettings.QuickSwap || Input.GetMouseButtonDown(2) ||
                (mouse != null && mouse.middleButton.wasPressedThisFrame) ||
                (pad != null && pad.rightStickButton.wasPressedThisFrame);
            float scroll = mouse != null ? mouse.scroll.ReadValue().y : 0;
            if (Mathf.Abs(scroll) < .01f) scroll = Input.mouseScrollDelta.y;
            if (swap) target = PreviousSlot;
            else if (Mathf.Abs(scroll) >= .01f) target = Step(SelectedSlot, scroll < 0 ? 1 : -1);
        }
        if (target >= 0) Equip(target);
    }
}
