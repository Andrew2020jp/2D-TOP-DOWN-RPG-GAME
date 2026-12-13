using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class InventorySlot : MonoBehaviour
{
    [SerializeField] private WeaponInfo weaponInfo;

#if CINDERPORT_DESKTOP_PREVIEW
    internal void Assign(WeaponInfo info) => weaponInfo = info;
#endif

    public WeaponInfo GetWeaponInfo()
    {
        return weaponInfo;
    }
}
