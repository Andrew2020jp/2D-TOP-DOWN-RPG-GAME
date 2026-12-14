using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerController : Singleton<PlayerController>
{
    public bool FacingLeft { get { return facingLeft; } }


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
    private SpriteRenderer mySpriteRender;
    private Knockback knockback;
    private float startingMoveSpeed;

    private bool facingLeft = false;
    private Cinderport.HeroDefense defense;
    private Cinderport.TravelerSkin skin;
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
        mySpriteRender = GetComponent<SpriteRenderer>();
        knockback = GetComponent<Knockback>();
        // Older scenes can still supply a player without the new components.
        defense = GetComponent<Cinderport.HeroDefense>();
        if (!defense) defense = gameObject.AddComponent<Cinderport.HeroDefense>();
        skin = GetComponent<Cinderport.TravelerSkin>();
        if (!skin) skin = gameObject.AddComponent<Cinderport.TravelerSkin>();
    }

    private void Start()
    {
        playerControls.Combat.Dash.performed += _ => Dash();
        playerControls.Combat.Heal.performed += _ => Heal();
        playerControls.Combat.SpinAttack.performed += _ => SpinAttack();
        playerControls.Combat.Shield.performed += _ => Shield();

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

    private void PlayerInput()
    {
        movement = playerControls.Movement.Move.ReadValue<Vector2>();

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
        rb.MovePosition(rb.position + movement * (moveSpeed * scale * Time.fixedDeltaTime));
    }

    private void AdjustPlayerFacingDirection()
    {
        Vector2 aimDirection = AimInput.GetAimDirection(transform.position);
        if (defense && defense.Rolling && Mathf.Abs(defense.RollDirection.x) > .05f)
            aimDirection = defense.RollDirection;

        if (aimDirection.x < 0f)
        {
            if (!skin || !skin.VerticalFacing) mySpriteRender.flipX = true;
            facingLeft = true;
        }
        else
        {
            if (!skin || !skin.VerticalFacing) mySpriteRender.flipX = false;
            facingLeft = false;
        }
    }

    private void Dash()
    {
        if (Cinderport.HarborGame.Blocked || PlayerHealth.Instance == null || PlayerHealth.Instance.isDead) return;
        // The Dash key now rolls: one stamina, toward the move input or else the aim.
        // The old dash covered moveSpeed * dashSpeed for 0.2 s; the roll scales from that.
        if (defense) defense.TryRoll(movement, startingMoveSpeed * dashSpeed * .2f, myTrailRenderer);
    }

    internal float SkillDuration(int index) =>
        (index == 0 ? healCooldown : index == 1 ? spinAttackCooldown : shieldCooldown) * SkillScale;

    internal float SkillProgress(int index) =>
        index == 0 ? HealCooldownProgress : index == 1 ? SpinAttackCooldownProgress : ShieldCooldownProgress;

    internal float SkillRemaining(int index) => SkillDuration(index) * SkillProgress(index);

    internal void UseSkill(int index)
    {
        switch (index)
        {
            case 0: Heal(); break;
            case 1: SpinAttack(); break;
            case 2: Shield(); break;
        }
    }

    private bool Acting => defense && defense.HoldsSkills;

    private void Heal()
    {
        if (Cinderport.HarborGame.Blocked || PlayerHealth.Instance == null || PlayerHealth.Instance.isDead || Acting) return;
        if (healCooldownTimer > 0f || PlayerHealth.Instance.isDead) { return; }
        if (PlayerHealth.Instance.IsAtFullHealth || Stamina.Instance.CurrentStamina <= 0) { return; }

        Stamina.Instance.UseStamina();
        PlayerHealth.Instance.HealPlayer();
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
