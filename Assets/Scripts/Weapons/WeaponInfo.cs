using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "New Weapon")]
public class WeaponInfo : ScriptableObject
{
    public GameObject weaponPrefab;
    public float weaponCooldown;
    public int weaponDamage;
    public float weaponRange;

    // Use the same values in the equipment screen, attacks and hit detection.
    public int Damage => PlayerStatManager.Instance
        ? Mathf.RoundToInt(PlayerStatManager.Instance.GetAdjustedDamage(weaponDamage))
        : weaponDamage + Cinderport.HarborGame.HarborBonus;
    public float Cooldown => PlayerStatManager.Instance
        ? PlayerStatManager.Instance.GetAdjustedCooldown(weaponCooldown) : Mathf.Max(.1f, weaponCooldown);
    public string Title => name == "BroadSword" ? "Broadsword" : name == "GoldGun" ? "Gold Gun" : name;
    public int Cost => weaponPrefab && weaponPrefab.TryGetComponent(out GoldGun gold) ? gold.Cost : 0;
}
