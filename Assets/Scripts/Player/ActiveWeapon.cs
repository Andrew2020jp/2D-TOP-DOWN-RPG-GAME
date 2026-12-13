using System.Collections.Generic;
using Cinderport;
using UnityEngine;
using UnityEngine.InputSystem;

public class ActiveWeapon : Singleton<ActiveWeapon>
{
    private sealed class EquippedItem
    {
        internal MonoBehaviour actor;
        internal float readyAt, cooldown;
    }

    private readonly Dictionary<WeaponInfo, EquippedItem> items = new Dictionary<WeaponInfo, EquippedItem>();
    private EquippedItem active;
    public MonoBehaviour CurrentActiveWeapon => active?.actor;
    private PlayerControls controls;
    private bool held;
    private int equipFrame, tapThrough = -1;

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this) return;
        controls = new PlayerControls();
        controls.Combat.Attack.started += BeginAttack;
        controls.Combat.Attack.canceled += _ => held = false;
    }

    private void OnEnable()
    {
        if (controls == null) return;
        HarborSettings.Register(controls);
        controls.Combat.Enable();
    }

    private void OnDisable()
    {
        CancelAttack();
        HarborSettings.Unregister(controls);
        controls?.Disable();
    }

    private void OnDestroy() { controls?.Dispose(); }

    private void BeginAttack(InputAction.CallbackContext context)
    {
        held = !HarborGame.Blocked && !(context.control.device is Mouse mouse &&
            (SkillCooldownUI.PointerOverBar || SkillCooldownUI.Contains(mouse.position.ReadValue())));
        // Keep a very short click even when it begins and ends on the swap frame.
        tapThrough = held ? Time.frameCount + 1 : -1;
    }

    private void CancelAttack()
    {
        held = false;
        tapThrough = -1;
    }

    // Each prefab is instantiated once per player. Switching never starts a
    // cooldown, nor does switching back bypass an attack already in recovery.
    internal bool Equip(WeaponInfo info)
    {
        if (!info || !info.weaponPrefab) return false;
        if (!items.TryGetValue(info, out var next) || !next.actor)
        {
            var instance = Instantiate(info.weaponPrefab, transform, false);
            var actor = instance.GetComponent<IWeapon>() as MonoBehaviour;
            if (!actor)
            {
                Destroy(instance);
                return false;
            }
            next = new EquippedItem { actor = actor };
            items[info] = next;
        }
        if (active == next) return true;
        if (CurrentActiveWeapon) CurrentActiveWeapon.gameObject.SetActive(false);
        // The hitbox belongs to the player, not the weapon animator. The
        // animation's closing event will not run after an interrupted swing.
        var hitbox = PlayerController.Instance.GetWeaponCollider();
        if (hitbox) hitbox.gameObject.SetActive(false);
        active = next;
        active.actor.gameObject.SetActive(true);
        equipFrame = Time.frameCount;
        // Never spend coins just because attack was held while scrolling.
        if (active.actor is GoldGun) CancelAttack();
        return true;
    }

    public float Remaining(WeaponInfo info, out float duration)
    {
        duration = 0;
        if (!info || !items.TryGetValue(info, out var item)) return 0;
        duration = item.cooldown;
        return Mathf.Max(0, item.readyAt - Time.time);
    }

    // Resolve the selection and pointer input before starting an attack.
    private void LateUpdate()
    {
        if (HarborGame.Blocked || !PlayerHealth.Instance || PlayerHealth.Instance.isDead)
        {
            CancelAttack();
            return;
        }
        if ((!held && Time.frameCount > tapThrough) || !CurrentActiveWeapon ||
            Time.frameCount == equipFrame || Time.time < active.readyAt) return;
        tapThrough = -1;
        if (CurrentActiveWeapon is GoldGun gold && !gold.CanAfford)
        {
            held = false;
            if (HarborGame.Instance) HarborGame.Instance.Notify("Not enough gold. Choose another weapon.");
            return;
        }
        var weapon = (IWeapon)CurrentActiveWeapon;
        active.cooldown = weapon.GetWeaponInfo().Cooldown;
        active.readyAt = Time.time + active.cooldown;
        weapon.Attack();
    }
}
