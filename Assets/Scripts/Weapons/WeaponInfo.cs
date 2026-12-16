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
    public int Id => HarborArmory.IdByName(name);
    public int Rank => HarborGame.Instance ? HarborGame.Instance.Armory.RefineLevel(Id) : 0;
    public int Energy => HarborArmory.Energy(Id, Rank);
    public int Mana => HarborArmory.Mana(Id);
    public int Damage => DamageAt(Rank);
    internal int StrikeDamage => ActiveWeapon.Instance && ActiveWeapon.Instance.HeavyStrike
        ? HarborArmory.HeavyDamage(Damage) : Damage;
    internal int DamageAt(int rank)
    {
        int value = weaponDamage + rank + (rank >= 5 && Id == HarborArmory.GoldGun ? 2 : 0);
        return PlayerStatManager.Instance ? Mathf.RoundToInt(PlayerStatManager.Instance.GetAdjustedDamage(value))
            : value + HarborGame.HarborBonus;
    }
    public float Reach => weaponRange * (Rank >= 5 && (Id == HarborArmory.Spear || Id == HarborArmory.KilnHammer || Id == HarborArmory.Oathblade) ? 1.25f : 1f);
    public float Cooldown => Mathf.Max(.1f, (Rank >= 5 && Id >= 0 && Id < HarborArmory.GoldGun ? .85f : 1f) * (PlayerStatManager.Instance
        ? PlayerStatManager.Instance.GetAdjustedCooldown(weaponCooldown) : weaponCooldown));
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
