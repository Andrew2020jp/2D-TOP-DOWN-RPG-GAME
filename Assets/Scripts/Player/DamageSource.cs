using UnityEngine;

public class DamageSource : MonoBehaviour
{
    private int launchDamage;

    private void Awake()
    {
        // A projectile keeps the damage of the weapon that fired it. The
        // player's reusable melee collider reads the weapon on each swing.
        if (GetComponent<Projectile>() || GetComponent<MagicLaser>()) launchDamage = EquippedDamage();
    }

    private static int EquippedDamage()
    {
        var active = ActiveWeapon.Instance;
        if (!active || !(active.CurrentActiveWeapon is IWeapon weapon)) return 0;
        int damage = weapon.GetWeaponInfo().weaponDamage;
        return PlayerStatManager.Instance
            ? Mathf.RoundToInt(PlayerStatManager.Instance.GetAdjustedDamage(damage))
            : damage + Cinderport.HarborGame.HarborBonus;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!PlayerHealth.Instance || PlayerHealth.Instance.isDead) return;
        var guardian = other.GetComponent<Cinderport.HarborBoss>();
        var enemy = other.GetComponent<EnemyHealth>();
        var king = other.GetComponent<SlimeKingAI>();
        if (!guardian && !enemy && !king) return;
        int damage = launchDamage > 0 ? launchDamage : EquippedDamage();
        if (damage <= 0) return;
        if (guardian) guardian.TakeDamage(damage);
        else if (enemy) enemy.TakeDamage(damage);
        else king.TakeDamage(damage);
    }
}
