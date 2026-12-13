using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ActiveInventory : Singleton<ActiveInventory>
{
    private int activeSlotIndexNum = 0;
    public int SelectedSlot => activeSlotIndexNum;

    public void RestoreSlot(int index)
    {
        if (!PlayerHealth.Instance || PlayerHealth.Instance.isDead || !ActiveWeapon.Instance ||
            index < 0 || index >= transform.childCount) return;
        var slot = transform.GetChild(index).GetComponentInChildren<InventorySlot>();
        if (slot != null && slot.GetWeaponInfo() != null) ToggleActiveHighlight(index);
    }

    private PlayerControls playerControls;

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this) return;
        playerControls = new PlayerControls();
    }

    private void Start()
    {
        // Some maps ship with fewer weapons. Keep the original slot indices for
        // shortcuts and saves without drawing a selectable-looking empty cell.
        foreach (Transform cell in transform)
        {
            var slot = cell.GetComponentInChildren<InventorySlot>(true);
            if (slot && !slot.GetWeaponInfo()) cell.gameObject.SetActive(false);
        }
        var grid = GetComponent<UnityEngine.UI.GridLayoutGroup>();
        if (grid) grid.childAlignment = TextAnchor.MiddleCenter;
        playerControls.Inventory.Keyboard.performed += ctx => ToggleActiveSlot((int)ctx.ReadValue<float>());
    }

    private void OnEnable()
    {
        if (playerControls == null) return;
        playerControls.Enable();
    }

    private void OnDisable() { playerControls?.Disable(); }
    private void OnDestroy() { playerControls?.Dispose(); }

    public void EquipStartingWeapon()
    {
        ToggleActiveHighlight(0);
    }

    private void ToggleActiveSlot(int numValue)
    {
        if (!Cinderport.HarborGame.Blocked) RestoreSlot(numValue - 1);
    }

    private void ToggleActiveHighlight(int indexNum)
    {
        activeSlotIndexNum = indexNum;

        foreach (Transform inventorySlot in this.transform)
        {
            inventorySlot.GetChild(0).gameObject.SetActive(false);
        }

        this.transform.GetChild(indexNum).GetChild(0).gameObject.SetActive(true);

        ChangeActiveWeapon();
    }

    private void ChangeActiveWeapon()
    {

        if (ActiveWeapon.Instance.CurrentActiveWeapon != null)
        {
            Destroy(ActiveWeapon.Instance.CurrentActiveWeapon.gameObject);
        }

        Transform childTransform = transform.GetChild(activeSlotIndexNum);
        InventorySlot inventorySlot = childTransform.GetComponentInChildren<InventorySlot>();
        WeaponInfo weaponInfo = inventorySlot != null ? inventorySlot.GetWeaponInfo() : null;

        if (weaponInfo == null || weaponInfo.weaponPrefab == null)
        {
            ActiveWeapon.Instance.WeaponNull();
            return;
        }

        GameObject newWeapon = Instantiate(weaponInfo.weaponPrefab, ActiveWeapon.Instance.transform);

        //ActiveWeapon.Instance.transform.rotation = Quaternion.Euler(0, 0, 0);
        //newWeapon.transform.parent = ActiveWeapon.Instance.transform;

        ActiveWeapon.Instance.NewWeapon(newWeapon.GetComponent<MonoBehaviour>());
    }
}
