using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Cinderport;

public class PlayerController : Singleton<PlayerController>
{
    Vector2 actionFacing;
    float actionUntil;
    internal Vector2 AttackFacing => Time.time < actionUntil ? actionFacing :
        ActiveWeapon.Instance && ActiveWeapon.Instance.Striking ? ActiveWeapon.Instance.Direction : Vector2.zero;

    internal void FaceAttack(Vector2 dir, float duration = 0)
    {
        actionFacing = dir;
        actionUntil = Time.time + duration;
        FacingLeft = dir.x < 0;
    }
    public bool FacingLeft { get; private set; }
    internal Vector2 MoveIntent => isActiveAndEnabled && !Cinderport.HarborGame.Blocked &&
        !knockback.GettingKnockedBack ? movement : Vector2.zero;

    [SerializeField] private float moveSpeed = 1f;
    [SerializeField] private float dashSpeed = 4f;
    [SerializeField] private TrailRenderer myTrailRenderer;
    [SerializeField] private Transform weaponCollider;

    [Header("Skills")]
    [SerializeField] private float healCooldown = 1f;
    [SerializeField] private int spinAttackDamage = 2;
    [SerializeField] private float spinAttackRadius = 2.5f;
    [SerializeField] private float spinAttackCooldown = 4f;
    [SerializeField] private float shieldDuration = 3f;
    [SerializeField] private float shieldCooldown = 10f;

    private PlayerControls playerControls;
    private Vector2 movement;
    private Rigidbody2D rb;
    private Animator myAnimator;
    private Knockback knockback;
    private float startingMoveSpeed;

    private Cinderport.HeroDefense defense;
    readonly float[] extraTimers = new float[6];
    internal int Fury { get; private set; }
    internal void Charge(int amount) => Fury = Mathf.Min(100, Fury + amount);
    internal int SkillAt(int slot) => HarborGame.Instance ? HarborGame.Instance.Progress.Skill(slot) : slot;
    private int spellSlot;
    const float SpellBuffer = .18f;
    int pendingSlot = -1, pendingSpell;
    bool pendingSpellPad;
    float spellDeadline;
    internal int SelectedSpellSlot
    {
        get
        {
            var game = HarborGame.Instance;
            return game ? game.Progress.FindSpellSlot(spellSlot, game.AllAccess) : -1;
        }
    }
    internal float SpellHintUntil { get; private set; }

    private float healCooldownTimer = 0f;
    private float spinAttackCooldownTimer = 0f;
    private float shieldCooldownTimer = 0f;

    // 0 = ready, 1 = just used; the skill UI reads these to draw cooldown overlays
    private static float SkillScale => (Cinderport.HarborGame.Instance
        ? Cinderport.HarborGame.Instance.Growth.CooldownScale : 1f) * Cinderport.HarborGame.SpeedCooldownScale;
    public float HealCooldownProgress { get { return healCooldown > 0 ? Mathf.Clamp01(healCooldownTimer / healCooldown) : 0f; } }
    public float SpinAttackCooldownProgress { get { return spinAttackCooldown > 0 ? Mathf.Clamp01(spinAttackCooldownTimer / spinAttackCooldown) : 0f; } }
    public float ShieldCooldownProgress { get { return shieldCooldown > 0 ? Mathf.Clamp01(shieldCooldownTimer / shieldCooldown) : 0f; } }

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this) return;

        playerControls = new PlayerControls();
        rb = GetComponent<Rigidbody2D>();
        myAnimator = GetComponent<Animator>();
        knockback = GetComponent<Knockback>();
        // Older scenes can still supply a player without the new components.
        defense = GetComponent<Cinderport.HeroDefense>();
        if (!defense) defense = gameObject.AddComponent<Cinderport.HeroDefense>();
        if (!GetComponent<Cinderport.HeroTargetLock>()) gameObject.AddComponent<Cinderport.HeroTargetLock>();
        if (!GetComponent<Cinderport.TravelerSkin>()) gameObject.AddComponent<Cinderport.TravelerSkin>();
    }

    private void Start()
    {
        playerControls.Combat.Dash.performed += _ => Dash();
        playerControls.Combat.Heal.performed += ctx => SpellInput(ctx, 0);
        playerControls.Combat.SpinAttack.performed += ctx => SpellInput(ctx, 1);
        playerControls.Combat.Shield.performed += ctx => SpellInput(ctx, 2);

        startingMoveSpeed = moveSpeed;

        ActiveInventory.Instance.EquipStartingWeapon();
    }

    private void OnEnable()
    {
        if (playerControls == null) return;
        Cinderport.HarborSettings.Register(playerControls);
        playerControls.Enable();
    }

    private void OnDisable()
    {
        ClearPendingSpell();
        Cinderport.HarborSettings.Unregister(playerControls);
        playerControls?.Disable();
    }

    private void OnDestroy() { playerControls?.Dispose(); }

    private void Update()
    {
        PlayerInput();
        TickSkillCooldowns();
    }

    private void TickSkillCooldowns()
    {
        // Advance timers at the current rate so a Focus upgrade keeps the same fraction charged.
        float elapsed = Time.deltaTime / SkillScale;
        for (int i = 0; i < extraTimers.Length; i++)
            extraTimers[i] = Mathf.Max(0, extraTimers[i] - elapsed);
        if (healCooldownTimer > 0f) { healCooldownTimer -= elapsed; }
        if (spinAttackCooldownTimer > 0f) { spinAttackCooldownTimer -= elapsed; }
        if (shieldCooldownTimer > 0f) { shieldCooldownTimer -= elapsed; }
    }

    private void FixedUpdate()
    {
        AdjustPlayerFacingDirection();
        Move();
    }

    public Transform GetWeaponCollider()
    {
        return weaponCollider;
    }

    Vector2 trailDirection;
    float trailUntil;
    readonly RaycastHit2D[] trailHits = new RaycastHit2D[24];

    internal void CancelTrail() => trailUntil = 0;

    // Use the player's body to shorten the step before a wall, actor or exit.
    // Movement input always takes over immediately.
    internal void EnterTrail(Vector2 direction, float distance)
    {
        CancelTrail();
        if (!rb || direction == Vector2.zero || moveSpeed <= 0) return;
        Physics2D.SyncTransforms();
        // Sweep the traveler's footprint only. The weapon trigger and camera
        // bounds can overlap the body on the frame the scene becomes active.
        var origin = rb.position + InlandCombat.PlayerCenterOffset;
        int count = Physics2D.CircleCastNonAlloc(origin, .38f, direction, trailHits, distance + .14f);
        if (count == trailHits.Length) return;
        for (int i=0; i<count; i++)
        {
            var hit = trailHits[i];
            var other = hit.collider;
            if (hit.distance <= .001f || !other || other.transform.IsChildOf(transform)) continue;
            if (other.isTrigger && !other.GetComponent<AreaExit>() && !other.GetComponent<ToRandomScene>()) continue;
            distance = Mathf.Min(distance, hit.distance - .14f);
        }
        if (distance < .15f) return;
        trailDirection = direction;
        trailUntil = Time.time + distance / (moveSpeed * HarborGame.SpeedMoveScale);
    }

    private void PlayerInput()
    {
        movement = playerControls.Movement.Move.ReadValue<Vector2>();
        if (Time.time < trailUntil)
        {
            if (movement.sqrMagnitude > .0001f || knockback.GettingKnockedBack ||
                defense && (defense.Rolling || defense.Guarding || defense.Drinking) ||
                ActiveWeapon.Instance && ActiveWeapon.Instance.Striking)
                trailUntil = 0;
            else movement = trailDirection;
        }

        myAnimator.SetFloat("moveX", movement.x);
        myAnimator.SetFloat("moveY", movement.y);
    }

    private void Move()
    {
        if (Cinderport.HarborGame.Blocked || knockback.GettingKnockedBack || PlayerHealth.Instance.isDead) return;

        // A roll keeps the direction it started with and moves on its own.
        if (defense && defense.Rolling)
        {
            defense.RollStep(Time.fixedDeltaTime);
            return;
        }
        float scale = (defense ? defense.MoveScale : 1f) * Cinderport.HarborGame.SpeedMoveScale;
        Vector2 step = movement * (moveSpeed * scale * Time.fixedDeltaTime);
        rb.MovePosition(rb.position + (defense ? defense.WalkStep(step) : step));
    }

    private void AdjustPlayerFacingDirection()
    {
        Vector2 aimDirection = AttackFacing;
        if (aimDirection == Vector2.zero) aimDirection = AimInput.GetAimDirection(transform.position);
        if (defense && defense.Rolling && Mathf.Abs(defense.RollDirection.x) > .05f)
            aimDirection = defense.RollDirection;

        FacingLeft = aimDirection.x < 0f;
    }

    private void Dash()
    {
        if (Cinderport.HarborGame.Blocked || PlayerHealth.Instance == null || PlayerHealth.Instance.isDead) return;
        // Roll toward the move input or else the aim.
        // The old dash covered moveSpeed * dashSpeed for 0.2 s; the roll scales from that.
        if (defense) defense.RequestRoll(playerControls.Movement.Move.ReadValue<Vector2>(), startingMoveSpeed * dashSpeed * .2f, myTrailRenderer);
    }

    internal float SkillDuration(int index) =>
        (index == 0 ? healCooldown : index == 1 ? spinAttackCooldown : index == 2 ? shieldCooldown :
            HarborSkills.Get(index).seconds) * SkillScale;

    internal float SkillProgress(int index) =>
        index == 0 ? HealCooldownProgress : index == 1 ? SpinAttackCooldownProgress : index == 2 ? ShieldCooldownProgress :
            extraTimers[index - 3] / HarborSkills.Get(index).seconds;

    internal float SkillRemaining(int index) => SkillDuration(index) * SkillProgress(index);

    private void SpellInput(InputAction.CallbackContext ctx, int slot)
    {
        // Use the device that fired the action, even on the first frame after switching.
        bool pad = ctx.control.device is Gamepad;
        if (!pad || !HarborSettings.CycleSpells)
        {
            UseSkill(slot, pad);
            return;
        }
        // North is handled exclusively by ActiveInventory in this layout.
        if (slot == 0 || !InlandCombat.CanAct) return;
        var game = HarborGame.Instance;
        if (!game) return;
        int current = SelectedSpellSlot;
        if (current < 0)
        {
            game.Notify("No spells equipped. Choose a learned spell in Armory.");
            return;
        }
        if (slot == 1)
            spellSlot = game.Progress.FindSpellSlot(current + 1, game.AllAccess);
        else
            UseSkill(current, true);
        SpellHintUntil = Time.time + 1.35f;
    }

    // The pointer shortcut is a mouse cast. Input actions arrive before the
    // HUD updates its device hints, so carry their source through buffering.
    internal void UseSkill(int index, bool pad = false)
    {
        if ((uint)index >= 3 || !InlandCombat.CanAct) return;
        ClearPendingSpell();
        if (HarborWorld.Solo)
        {
            if (!Acting) HarborWorld.Solo.SoloCast(index);
            return;
        }
        if (SpellInterrupted) return;
        int id = SkillAt(index);
        if (!HarborGame.Instance) return;
        if (!HarborGame.Instance.CanUseSkill(id))
        {
            HarborGame.Instance.Notify("Empty slot   /   Learn from side stories, then equip in Skills.");
            return;
        }
        spellSlot = index;
        float remaining = SkillRemaining(id);
        if (Acting || remaining > 0)
        {
            if (remaining > SpellBuffer || !CanBufferSpell(id)) return;
            pendingSlot = index;
            pendingSpell = id;
            pendingSpellPad = pad;
            spellDeadline = Time.time + SpellBuffer;
            return;
        }
        CastSpell(id, pad);
    }

    bool SpellInterrupted => (defense && (defense.Staggered || defense.Drinking || defense.RollPending)) ||
        (knockback && knockback.GettingKnockedBack);

    bool CanBufferSpell(int id)
    {
        if ((id == 0 && PlayerHealth.Instance.IsAtFullHealth) || (id == 2 && PlayerHealth.Instance.IsShieldActive)) return false;
        var skill = HarborSkills.Get(id);
        if (id >= 7) return Fury >= skill.cost;
        return skill.stamina ? Stamina.Instance && Stamina.Instance.CurrentStamina >= skill.cost :
            HarborGame.Instance.Mana >= skill.cost;
    }

    internal void ClearPendingSpell() => pendingSlot = -1;

    // Resolve after defense and cooldowns update. A dodge always takes priority.
    // Keep the original spell identity across loadout changes and only pay on cast.
    void LateUpdate()
    {
        if (pendingSlot < 0) return;
        if (Time.time > spellDeadline || !InlandCombat.CanAct || SpellInterrupted || HarborWorld.Solo ||
            !HarborGame.Instance || SkillAt(pendingSlot) != pendingSpell || !HarborGame.Instance.CanUseSkill(pendingSpell))
        {
            ClearPendingSpell();
            return;
        }
        if (Acting || SkillRemaining(pendingSpell) > 0) return;
        ClearPendingSpell();
        CastSpell(pendingSpell, pendingSpellPad);
    }

    void CastSpell(int id, bool pad)
    {
        switch (id)
        {
            case 0: Heal(); break;
            case 1: SpinAttack(); break;
            case 2: Shield(); break;
            default:
                if (extraTimers[id - 3] > 0) return;
                var skill = HarborSkills.Get(id);
                if (id >= 7)
                {
                    if (Fury < 100) { HarborGame.Instance.Notify("Build Fury with hits, perfect guards or perfect rolls."); return; }
                    Fury = 0;
                }
                else if (skill.stamina)
                {
                    if (!Stamina.Instance || !Stamina.Instance.Spend(skill.cost))
                    { HarborGame.Instance.Notify("Need " + skill.cost + " stamina."); return; }
                }
                else if (!HarborGame.SpendMana(skill.cost)) return;
                extraTimers[id - 3] = skill.seconds;
                HarborSkills.Cast(id, transform, pad);
                break;
        }
    }

    private bool Acting => defense && defense.HoldsSkills;

    private void Heal()
    {
        if (Cinderport.HarborGame.Blocked || PlayerHealth.Instance == null || PlayerHealth.Instance.isDead || Acting) return;
        if (healCooldownTimer > 0f || PlayerHealth.Instance.isDead) { return; }
        if (PlayerHealth.Instance.IsAtFullHealth || !Stamina.Instance || !Stamina.Instance.Spend(Stamina.HealCost)) { return; }

        int bonus = HarborGame.Instance ? HarborGame.Instance.Progress.PassiveRank(HarborCompanions.Aria) : 0;
        if (HarborGame.Instance && HarborGame.Instance.Progress.ActiveRelic(HarborCompanions.Aria)) bonus++;
        if (bonus > 0 && PlayerHealth.Instance.Life + 1 < PlayerHealth.Instance.MaxLife)
            HarborParty.Passive(HarborCompanions.Aria);
        for (int i = 0; i <= bonus; i++) PlayerHealth.Instance.HealPlayer();
        healCooldownTimer = healCooldown;
    }

    private void SpinAttack()
    {
        if (Cinderport.HarborGame.Blocked || PlayerHealth.Instance == null || PlayerHealth.Instance.isDead || Acting) return;
        if (spinAttackCooldownTimer > 0f || PlayerHealth.Instance.isDead) { return; }
        if (!Cinderport.HarborGame.SpendMana(Cinderport.HeroGrowth.LightningCost)) return;

        // damage benefits from the same stat buffs as normal weapons
        int damage = spinAttackDamage + Cinderport.HarborGame.HarborBonus;
        if (PlayerStatManager.Instance != null)
        {
            damage = Mathf.RoundToInt(PlayerStatManager.Instance.GetAdjustedDamage(spinAttackDamage));
        }

        // God of War style storm: glowing nova + arc cage + sky bolts,
        // hitting everything inside 3 times while it lasts
        LightningStorm.Create(transform, spinAttackRadius, damage);
        PlayThunderSound();
        ScreenShakeManager.Instance.ShakeScreen();
        spinAttackCooldownTimer = spinAttackCooldown;
    }

    private void PlayThunderSound()
    {
        AudioClip thunder = Resources.Load<AudioClip>("SkillSfx/thunder");
        if (thunder == null) { return; }

        // played as 2D audio so the volume doesn't drop off with camera distance
        GameObject audioObject = new GameObject("Thunder SFX");
        AudioSource source = audioObject.AddComponent<AudioSource>();
        source.clip = thunder;
        source.volume = 0.7f;
        source.spatialBlend = 0f;
        source.Play();
        Destroy(audioObject, thunder.length);
    }

    private void Shield()
    {
        if (Cinderport.HarborGame.Blocked || PlayerHealth.Instance == null || PlayerHealth.Instance.isDead || Acting) return;
        if (shieldCooldownTimer > 0f || PlayerHealth.Instance.IsShieldActive) return;

        if (!Cinderport.HarborGame.SpendMana(Cinderport.HeroGrowth.ShieldCost)) return;
        PlayerHealth.Instance.ActivateShield(shieldDuration);
        shieldCooldownTimer = shieldCooldown;
    }
}
