using System.Collections.Generic;
using Cinderport;
using UnityEngine;

public class DamageSource : MonoBehaviour
{
    private int damage;
    private HitKind kind;
    private bool blade, ranged;
    private readonly HashSet<Component> struck = new HashSet<Component>();

    private void OnEnable()
    {
        // Projectiles keep their launch stats. The reusable blade reads them each time it opens.
        struck.Clear();
        damage = 0;
        blade = PlayerController.Instance && PlayerController.Instance.GetWeaponCollider() == transform;
        ranged = !blade && (TryGetComponent<Projectile>(out _) || TryGetComponent<MagicLaser>(out _));
        // A stationary hero can be asleep when a new swing opens against a
        // static target. Wake the attached body so it receives the trigger.
        if (blade && TryGetComponent<Collider2D>(out var shape) && shape.attachedRigidbody)
            shape.attachedRigidbody.WakeUp();
        kind = HitKind.Normal;
        var active = ActiveWeapon.Instance;
        if (!active || !(active.CurrentActiveWeapon is IWeapon weapon)) return;
        damage = weapon.GetWeaponInfo().StrikeDamage;
        if (blade && active.HeavyStrike) kind = HitKind.Slam;
        else if (blade && active.SwordComboStep == 3)
        {
            damage += Mathf.Max(1, damage / 2);
            kind = HitKind.Slam;
        }
    }

    private void OnTriggerEnter2D(Collider2D other) => Hit(other);

    // Projectile also calls this before destroying its object. Unity can
    // invoke either trigger first, so both paths share the same struck set.
    internal void Hit(Collider2D other)
    {
        if (!isActiveAndEnabled || damage <= 0 || !PlayerHealth.Instance || PlayerHealth.Instance.isDead) return;
        var target = ArmoryStrike.Target(other);
        if (!target || struck.Contains(target)) return;
        if (blade && !ArmoryStrike.Visible(transform.position, other, target)) return;
        struck.Add(target);
        if (blade && target is TheBeginning yard) { yard.BladeHit(); return; }
        ArmoryStrike.Apply(target, damage, kind, kind == HitKind.Slam ? 7f : -1f, ranged);
    }

    // Consecutive swings can reopen before physics observes a trigger exit.
    private void OnTriggerStay2D(Collider2D other)
    {
        if (blade) Hit(other);
    }
}
