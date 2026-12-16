using System.Collections.Generic;
using Cinderport;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-60)] // Commit attack direction before TravelerSkin renders the pose.
public class ActiveWeapon : Singleton<ActiveWeapon>
{
    private sealed class EquippedItem
    {
        internal MonoBehaviour actor;
        internal Renderer[] artwork;
        internal bool stowed;
        internal float readyAt, cooldown;
    }

    private readonly Dictionary<WeaponInfo, EquippedItem> items = new Dictionary<WeaponInfo, EquippedItem>();
    private EquippedItem active;
    internal int AttacksStarted { get; private set; }
    public MonoBehaviour CurrentActiveWeapon => active?.actor;
    static float ReachOf(WeaponInfo info) => info.Reach > 0 ? info.Reach : HarborArmory.Catalog[HarborArmory.Sword].range;
    private PlayerControls controls;
    private bool held, padAttack;
    private Vector2 strike;
    private float strikeUntil;
    private float lastAttackAt = float.NegativeInfinity;
    private float lightBufferedUntil = float.NegativeInfinity;
    private float heavyBufferedUntil = float.NegativeInfinity;
    // Keep the committed attack for delayed animation events, even after trigger release.
    internal bool HeavyStrike { get; private set; }
    private float swordComboUntil;
    private int swordStep;
    internal bool Striking => Time.time < strikeUntil || (meleeContact && meleeContact.gameObject.activeSelf);
    internal bool RecentlyAttacked => Time.time - lastAttackAt < 2.4f;
    internal int SwordComboStep => active?.actor is Sword && Time.time < swordComboUntil ? swordStep : 0;
    internal Vector2 Direction => Striking ? strike : AimInput.GetAimDirection(transform.position);

    // The classic blades and staff mirror their art about the grip. The contact
    // polygon always points along local +X, including diagonal and vertical cuts.
    internal void PointWeapon(Vector2 dir)
    {
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        bool blade = CurrentActiveWeapon is Sword || CurrentActiveWeapon is BroadSword;
        var rotation = Quaternion.Euler(0, 0, angle);
        transform.rotation = (blade || CurrentActiveWeapon is Staff) && dir.x < 0
            ? Quaternion.Euler(0, 180, 180-angle) : rotation;
        if (blade && meleeContact) meleeContact.rotation = rotation;
    }

    private int equipFrame, attackFrame = -1;
    private bool hidden;
    private float drawUntil;
    private Transform meleeContact, restingBlade;
    private Vector3 basePosition, baseScale;
    private Quaternion baseRotation;
    private Vector3 shownScale = Vector3.one;

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this) return;
        shownScale = transform.localScale;
        controls = new PlayerControls();
        controls.Combat.Attack.started += BeginAttack;
        controls.Combat.HeavyAttack.performed += context =>
        {
            var defense = HeroDefense.Instance;
            if (HarborGame.Blocked || (defense && defense.BlocksBuffer)) return;
            padAttack = context.control.device is Gamepad;
            attackFrame = Time.frameCount;
            lightBufferedUntil = float.NegativeInfinity;
            heavyBufferedUntil = Time.time + .2f;
        };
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
        ReleasePose();
        CancelAttack();
        HarborSettings.Unregister(controls);
        controls?.Disable();
    }

    private void OnDestroy() { controls?.Dispose(); }

    private bool recovering;

    private void BeginAttack(InputAction.CallbackContext context)
    {
        recovering = false;
        padAttack = context.control.device is Gamepad;
        held = !HarborGame.Blocked && !(context.control.device is Mouse mouse &&
            (SkillCooldownUI.PointerOverBar || SkillCooldownUI.Contains(mouse.position.ReadValue())));
        // Right after a perfect guard the press becomes the counter instead of a swing.
        var defense = HeroDefense.Instance;
        if (held && !HarborWorld.Solo && defense && defense.TryCounter(padAttack))
        {
            CancelAttack();
            return;
        }
        if (!held || (defense && defense.BlocksBuffer)) return;
        attackFrame = Time.frameCount;
        if (!padAttack && !HarborWorld.Solo && CurrentActiveWeapon is Oathblade &&
            Keyboard.current != null && Keyboard.current.shiftKey.isPressed)
        {
            held = false;
            lightBufferedUntil = float.NegativeInfinity;
            heavyBufferedUntil = Time.time + .2f;
            return;
        }
        heavyBufferedUntil = float.NegativeInfinity;
        lightBufferedUntil = Time.time + .18f;
    }

    internal void ClearPending()
    {
        lightBufferedUntil = heavyBufferedUntil = float.NegativeInfinity;
        attackFrame = -1;
    }

    private void CancelAttack()
    {
        held = false;
        ClearPending();
        ClearSwordChain();
    }

    private void ClearSwordChain()
    {
        swordComboUntil = 0;
        swordStep = 0;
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
            next = new EquippedItem { actor = actor, artwork = instance.GetComponentsInChildren<Renderer>(true) };
            items[info] = next;
        }
        if (active == next) return true;
        ReleasePose();
        drawUntil = CurrentActiveWeapon ? Time.time + 1.5f : 0;
        if (CurrentActiveWeapon) CurrentActiveWeapon.gameObject.SetActive(false);
        // The hitbox belongs to the player, not the weapon animator. The
        // animation's closing event will not run after an interrupted swing.
        meleeContact = PlayerController.Instance.GetWeaponCollider();
        if (meleeContact) meleeContact.gameObject.SetActive(false);
        if (meleeContact && (next.actor is Sword || next.actor is BroadSword) &&
            meleeContact.TryGetComponent<PolygonCollider2D>(out var blade))
        {
            // Swing along local +X. Both directions of the animation use the same arc.
            float reach = ReachOf(info);
            var arc = new Vector2[10];
            for (int i = 0; i <= 8; i++)
            {
                float angle = (i - 4) * 15 * Mathf.Deg2Rad;
                arc[i + 1] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * reach;
            }
            blade.SetPath(0, arc);
        }
        strikeUntil = 0;
        HeavyStrike = false;
        if (attackFrame != Time.frameCount) ClearPending();
        ClearSwordChain();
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

    // Pose the artwork for a single rendered frame. Give the animator its
    // own transform back before it evaluates the next frame or a new attack.
    private void ReleasePose()
    {
        if (!restingBlade) return;
        restingBlade.localPosition = basePosition;
        restingBlade.localRotation = baseRotation;
        restingBlade.localScale = baseScale;
        restingBlade = null;
    }

    private void Update()
    {
        if (!HarborGame.Blocked) ReleasePose();
    }

    // Put equipment away when exploring. Only the renderers are hidden, so
    // swapping, aiming and the first attack never have to wait for an animation.
    private void Present(HeroDefense defense)
    {
        if (!CurrentActiveWeapon || !PlayerController.Instance) return;
        var game = HarborGame.Instance;
        bool locked = defense && defense.HoldsAttacks;
        bool striking = meleeContact && meleeContact.gameObject.activeSelf;
        bool stow = locked || (!held && !striking && Time.time >= drawUntil && !(game && game.InArena));
        if (active.stowed != stow)
        {
            active.stowed = stow;
            foreach (var renderer in active.artwork)
                if (renderer) renderer.forceRenderingOff = stow;
        }
        // The original idle poses orbit the old, taller character's head.
        // Anchor just the resting blade at the forward hand. During a swing
        // the existing animation takes over. Its hit box is on the player.
        if (stow || striking) return;
        bool large = active.actor is BroadSword;
        if (!large && !(active.actor is Sword)) return;
        bool left = PlayerController.Instance.FacingLeft;
        float sign = left ? -1 : 1;
        float tilt = large ? 49f : 33f;
        Vector2 hand = (Vector2)transform.position + new Vector2((large ? .26f : .23f) * sign, large ? -.19f : -.15f);
        float radians = tilt * Mathf.Deg2Rad;
        Vector2 along = new Vector2(sign * Mathf.Cos(radians),Mathf.Sin(radians));
        Vector2 centre = hand + along * (large ? .46f : .41f);
        if (!restingBlade)
        {
            restingBlade = active.actor.transform;
            basePosition = restingBlade.localPosition;
            baseRotation = restingBlade.localRotation;
            baseScale = restingBlade.localScale;
        }
        if (large) restingBlade.localScale = baseScale * .72f;
        restingBlade.SetPositionAndRotation(new Vector3(centre.x,centre.y,transform.position.z),
            Quaternion.Euler(0,left ? 180 : 0,tilt - (large ? 90 : 0)));
    }

    // Resolve the selection and pointer input before starting an attack.
    private void LateUpdate()
    {
        // Hide the weapon while tumbling; no swing starts during a roll, guard or counter.
        // A held attack button resumes once the action ends.
        var defense = HeroDefense.Instance;
        bool tumbling = defense && defense.Rolling;
        if (tumbling != hidden)
        {
            hidden = tumbling;
            transform.localScale = hidden ? Vector3.zero : shownScale;
        }
        if (HarborGame.Blocked || !PlayerHealth.Instance || PlayerHealth.Instance.isDead)
        {
            CancelAttack();
            return;
        }
        bool heldBack = defense && (defense.HoldsAttacks || defense.RollPending);
        if (defense && defense.BlocksBuffer) ClearPending();
        bool heavy = Time.time <= heavyBufferedUntil;
        if (HarborWorld.Solo)
        {
            if ((heavy || held || Time.time <= lightBufferedUntil) && !heldBack && HarborWorld.Solo.CanSoloSwing)
            {
                ClearPending();
                HarborWorld.Solo.SoloCast(-1, heavy);
            }
            ClearSwordChain();
            drawUntil = 0;
            if (active != null && !active.stowed)
            {
                active.stowed = true;
                foreach (var renderer in active.artwork) if (renderer) renderer.forceRenderingOff = true;
            }
            return;
        }
        if (heldBack) ClearSwordChain();
        bool newPress = heavy || Time.time <= lightBufferedUntil;
        bool attack = !heldBack && (held || newPress) &&
            CurrentActiveWeapon && Time.frameCount != equipFrame && Time.time >= active.readyAt;
        if (!attack)
        {
            Present(defense);
            return;
        }
        ClearPending();
        if (CurrentActiveWeapon is GoldGun gold && !gold.CanAfford)
        {
            held = false;
            Present(defense);
            if (HarborGame.Instance) HarborGame.Instance.Notify("Not enough gold. Choose another weapon.");
            return;
        }
        var weapon = (IWeapon)CurrentActiveWeapon;
        var info = weapon.GetWeaponInfo();
        var stamina = Stamina.Instance;
        int energy = heavy ? HarborArmory.HeavyCost(info.Energy) : info.Energy;
        bool oath = CurrentActiveWeapon is Oathblade;
        bool sword = CurrentActiveWeapon is Sword;
        bool reserveRoll = sword && held && !newPress;
        int reserve = reserveRoll && stamina ? Mathf.Min(stamina.MaxStamina, energy + Stamina.RollCost) : energy;
        int resumeAt = reserveRoll && stamina ? Mathf.Min(stamina.MaxStamina, reserve + 8) : reserve;
        // Validate every resource before charging any of them. A multi-hit cast pays once.
        bool tired = energy > 0 && (!stamina || stamina.CurrentStamina < reserve);
        int mana = info.Mana;
        // A held swing can resume after a breather. Never queue a released tap.
        if (tired || (recovering && stamina && stamina.CurrentStamina < resumeAt))
        {
            if (!recovering && HarborGame.Instance)
                HarborGame.Instance.Notify(reserveRoll ? "Recovering stamina. You can still roll."
                    : "Recover stamina. Hold [ "+HarborSettings.AttackHint+" ] to resume.");
            recovering = held;
            Present(defense);
            return;
        }
        recovering = false;
        if (mana > 0 && !HarborGame.SpendMana(mana))
        {
            CancelAttack();
            Present(defense);
            return;
        }
        if (energy > 0) stamina.Spend(energy);
        drawUntil = Time.time + 2.35f;
        active.cooldown = info.Cooldown;
        HeavyStrike = heavy;
        if (heavy)
        {
            ClearSwordChain();
            active.cooldown = Mathf.Max(oath ? Oathblade.TwinRecovery : .68f, active.cooldown * 1.5f);
        }
        else if (sword)
        {
            swordStep = SwordComboStep % 3 + 1;
            // The first two cuts link quickly. The stronger third cut has a recovery beat.
            active.cooldown *= swordStep == 3 ? 1.3f : .8f;
            active.cooldown = Mathf.Max(active.cooldown, .34f);
            swordComboUntil = Time.time + active.cooldown + .4f;
        }
        active.readyAt = Time.time + active.cooldown;
        if (defense && (heavy || (sword && swordStep == 3) || info.Id == HarborArmory.BroadSword || info.Id == HarborArmory.KilnHammer))
            defense.CommitHeavySwing();
        ReleasePose();
        bool melee = CurrentActiveWeapon is Sword || CurrentActiveWeapon is BroadSword ||
            info.Id == HarborArmory.Spear || info.Id == HarborArmory.TwinDaggers || info.Id == HarborArmory.KilnHammer;
        if (oath && !heavy) melee = true;
        float reach = oath && !heavy ? Oathblade.CloseReach : ReachOf(info);
        strike = AimInput.AttackDirection(transform.position, reach, melee, padAttack || (heavy && !oath));
        strikeUntil = Time.time + Mathf.Min(heavy ? .42f : .32f, active.cooldown);
        PointWeapon(strike);
        PlayerController.Instance.FaceAttack(strike);
        weapon.Attack();
        if (heavy && !oath)
        {
            Vector2 at = (Vector2)transform.position + strike * .5f;
            var angle = Quaternion.Euler(0, 0, Mathf.Atan2(strike.y, strike.x) * Mathf.Rad2Deg);
            InlandFade.Create(InlandCombat.FxRoot, melee ? ArmoryArt.Cut : BossArt.Ring, at,
                Vector3.one * .45f, Vector3.one * (melee ? 2.2f : 1.1f),
                new Color(1f, .68f, .22f), .88f, .24f, 10, rotation: angle);
        }
        AttacksStarted++;
        lastAttackAt = Time.time;
        Present(defense);
    }
}
