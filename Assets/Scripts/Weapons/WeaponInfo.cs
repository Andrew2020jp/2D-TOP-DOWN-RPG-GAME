using Cinderport;
using UnityEngine;

[CreateAssetMenu(menuName = "New Weapon")]
public class WeaponInfo : ScriptableObject
{
    public GameObject weaponPrefab;
    public float weaponCooldown;
    public int weaponDamage;
    public float weaponRange;

    // Use the same values in the equipment screen, attacks and hit detection.
    public int Damage
    {
        get
        {
            int rank = HarborGame.Instance ? HarborGame.Instance.Armory.RefineLevel(HarborArmory.IdByName(name)) : 0;
            int value = weaponDamage + rank;
            return PlayerStatManager.Instance ? Mathf.RoundToInt(PlayerStatManager.Instance.GetAdjustedDamage(value))
                : value + HarborGame.HarborBonus;
        }
    }
    public float Cooldown => PlayerStatManager.Instance
        ? PlayerStatManager.Instance.GetAdjustedCooldown(weaponCooldown) : Mathf.Max(.1f, weaponCooldown);
    public string Title
    {
        get
        {
            int id = HarborArmory.IdByName(name);
            return id < 0 ? name : HarborArmory.Catalog[id].title;
        }
    }
    public int Cost => weaponPrefab && weaponPrefab.TryGetComponent(out GoldGun gold) ? gold.Cost : 0;
}
