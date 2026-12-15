using System.Collections.Generic;
using Cinderport;
using UnityEngine;

public class DamageSource : MonoBehaviour
{
    private int damage;
    private HitKind kind;
    private readonly HashSet<Component> struck = new HashSet<Component>();

    private void OnEnable()
    {
        // Projectiles keep their launch stats. The reusable blade reads them each time it opens.
        struck.Clear();
        damage = 0;
        kind = HitKind.Normal;
        var active = ActiveWeapon.Instance;
        if (!active || !(active.CurrentActiveWeapon is IWeapon weapon)) return;
        damage = weapon.GetWeaponInfo().Damage;
        if (active.SwordComboStep == 3 && !GetComponent<Projectile>() && !GetComponent<MagicLaser>())
        {
            damage += Mathf.Max(1, damage / 2);
            kind = HitKind.Slam;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (damage <= 0 || !PlayerHealth.Instance || PlayerHealth.Instance.isDead) return;
        var target = ArmoryStrike.Target(other);
        if (!target || !struck.Add(target)) return;
        ArmoryStrike.Apply(target, damage, kind, kind == HitKind.Slam ? 7f : -1f);
    }
}
