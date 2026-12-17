using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Cinemachine;

public class PlayerHealth : Singleton<PlayerHealth>
{
    public bool isDead { get; private set; }
    public bool IsAtFullHealth => currentHealth >= MaxLife;
    public bool IsShieldActive { get; private set; }
    public int Life => currentHealth;
    private int guardCredit;
    private int HealthBonus => Cinderport.HarborGame.Instance ? Cinderport.HarborGame.Instance.Growth.HealthBonus : 0;
    public int MaxLife => maxHealth + HealthBonus;
    public float DefenseMultiplier => damageReductionMultiplier;

    public void RestoreLife(int maximum, int life, float defense)
    {
        maxHealth = Mathf.Max(1, maximum - HealthBonus);
        currentHealth = Mathf.Clamp(life, 1, MaxLife);
        damageReductionMultiplier = Mathf.Clamp(defense, .1f, 1f);
        UpdateHealthSlider();
    }

    [SerializeField] private int maxHealth = 3;
    [SerializeField] private float knockBackThrustAmount = 10f;
    [SerializeField] private float damageRecoveryTime = 1f;
    [SerializeField] private float damageReductionMultiplier = 1f; // 1.0 = normal, 0.8 = 20% less damage
    [SerializeField] private Color shieldTintColor = new Color(0.4f, 0.85f, 1f, 1f);

    private Slider healthSlider;
    private int currentHealth;
    private bool canTakeDamage = true;
    private Knockback knockback;
    private Flash flash;
    private SpriteRenderer spriteRenderer;

    public CinemachineVirtualCamera vcam;
    public GameObject player;

    const string HEALTH_SLIDER_TEXT = "Health Slider";
    public string TOWN_TEXT = Cinderport.HarborPlaces.LanternWood;
    readonly int DEATH_HASH = Animator.StringToHash("Death");

    protected override void Awake()
    {
        base.Awake();

        flash = GetComponent<Flash>();
        knockback = GetComponent<Knockback>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        isDead = false;
        currentHealth = MaxLife;

        UpdateHealthSlider();
    }

    private void OnCollisionStay2D(Collision2D other)
    {
        if (other.gameObject.TryGetComponent<EnemyHealth>(out var eh) &&
            (eh.Defeated || eh.CurrentHealth == 0 || Cinderport.EnemyStatus.StunnedOn(eh))) return;
        if (other.gameObject.TryGetComponent<Cinderport.InlandBoss>(out var inlandBoss) && inlandBoss.SuppressContact) return;
        // The opening slime deals one telegraphed landing hit. Its body stays solid.
        if (other.gameObject.TryGetComponent<Cinderport.InlandEnemy>(out var field) && field.Opening) return;
        EnemyAI enemy = other.gameObject.GetComponent<EnemyAI>();

        if (enemy)
        {
            ResolveHit(1, other.transform, true, contact:true);
        }else if(other.gameObject.TryGetComponent<SlimeKingAI>(out var bossEnemy))
        {
            ResolveHit(bossEnemy.slimeKingContactDamage, other.transform, true, contact:true);
        }
    }

    public void HealPlayer() => HealAmount(1);

    internal void HealAmount(int amount)
    {
        int healed = Mathf.Min(amount, MaxLife - currentHealth);
        if (healed <= 0) return;
        currentHealth += healed;
        Cinderport.CombatJuice.Heal(transform.position, healed);
        UpdateHealthSlider();
    }

    public void ActivateShield(float duration)
    {
        if (IsShieldActive) { return; }
        StartCoroutine(ShieldRoutine(duration));
    }

    private IEnumerator ShieldRoutine(float duration)
    {
        IsShieldActive = true;
        spriteRenderer.color = shieldTintColor;
        yield return new WaitForSeconds(duration);
        spriteRenderer.color = Color.white;
        IsShieldActive = false;
    }

    public void TakeDamage(int damageAmount, Transform hitTransform) => ResolveHit(damageAmount, hitTransform, true);

    internal void ResolveHit(int damageAmount, Transform hitTransform, bool canParry, bool contact=false,
        float recoveryLimit = float.PositiveInfinity)
    {
        if (isDead || Cinderport.HarborGame.Blocked || Cinderport.ArenaView.Missing || !canTakeDamage || IsShieldActive) { return; }

        if (Cinderport.HarborGame.Instance)
            damageAmount = Cinderport.HarborGame.Instance.FightingBoss
                ? Cinderport.HarborProgress.BossImpact(damageAmount)
                : Cinderport.HarborProgress.FieldImpact(damageAmount);

        // Rolls, perfect guards and counters ignore the hit; a held guard reduces it.
        bool blocked = false;
        var defense = Cinderport.HeroDefense.Instance;
        if (defense && defense.gameObject == gameObject)
        {
            damageAmount = defense.Absorb(damageAmount, hitTransform, out blocked, canParry, contact);
            if (damageAmount < 0) { return; }
        }

        if (Cinderport.HarborWorld.Solo) { Cinderport.HarborWorld.Solo.SoloHurt(damageAmount); return; }
        // Calculate reduced damage (Rounding to nearest int since your health is int)
        float mult = damageReductionMultiplier * (Cinderport.HarborGame.GuardBuffActive ? Cinderport.HarborMarket.GuardBuffMultiplier : 1f);
        int finalDamage = Mathf.RoundToInt(damageAmount * mult);
        if (finalDamage < 1 && damageAmount > 0) finalDamage = 1; // Ensure they take at least 1 damage
        float thrust = knockBackThrustAmount * Cinderport.HeroDefense.KnockScale(blocked);

        // Keep the crystal arena's repeated hits from carrying the player
        // all the way back across the entrance between movement inputs.
        if (Cinderport.HarborGame.Instance && Cinderport.HarborGame.Instance.SceneName == Cinderport.HarborPlaces.CrystalKeep)
            thrust = Mathf.Min(thrust, 4f);
        if (Cinderport.HarborGame.Instance)
            finalDamage = Cinderport.HarborGame.Instance.Growth.Mitigate(finalDamage, ref guardCredit);
        if (finalDamage > 0 && !blocked && Cinderport.HarborParty.CoverHero(this)) finalDamage--;
        if (Cinderport.HarborGame.Instance && Cinderport.HarborGame.Instance.InBeginning)
            finalDamage = Mathf.Min(finalDamage, Mathf.Max(0, currentHealth - 1));
        canTakeDamage = false;
        StartCoroutine(DamageRecoveryRoutine(Mathf.Min(damageRecoveryTime, recoveryLimit)));
        if (finalDamage == 0)
        {
            // A held guard shows its own feedback and only pushes the player back a little.
            if (blocked) { if (hitTransform) knockback.GetKnockedBack(hitTransform, thrust); }
            else Cinderport.HarborGame.Guarded();
            return;
        }
        if (defense) defense.InterruptDrink();
        var party=Cinderport.HarborGame.Instance ? Cinderport.HarborGame.Instance.Party : null;
        if(party) party.CancelAid();
        ScreenShakeManager.Instance.ShakeScreen();
        knockback.GetKnockedBack(hitTransform, thrust);
        StartCoroutine(flash.FlashRoutine());
        Cinderport.CombatJuice.HitPlayer(transform.position, Mathf.Min(currentHealth, finalDamage));
        currentHealth -= finalDamage;
        UpdateHealthSlider();
        CheckIfPlayerDeath();
    }

    private void CheckIfPlayerDeath()
    {
        if (currentHealth <= 0 && !isDead)
        {
            isDead = true;
            if (ActiveWeapon.Instance) Destroy(ActiveWeapon.Instance.gameObject);
            currentHealth = 0;
            Debug.Log("Player Death");
            GetComponent<Animator>().SetTrigger(DEATH_HASH);
            StartCoroutine(DeathLoadSceneRoutine());
        }
    }

    private IEnumerator DeathLoadSceneRoutine()
    {
        yield return new WaitForSecondsRealtime(1.35f);
        // Never replace a scene already loading through a gate with a legacy reload.
        while (Cinderport.HarborGame.Instance && Cinderport.HarborGame.Instance.Busy) yield return null;
        if (!isDead || (Cinderport.HarborGame.Instance && Cinderport.HarborGame.Instance.InMenu)) yield break;
        if (Cinderport.HarborGame.Instance)
        {
            Cinderport.HarborGame.Instance.Interface.Defeat();
            yield break;
        }
        Destroy(gameObject);
        SceneManager.LoadScene(Cinderport.HarborPlaces.BuildName(TOWN_TEXT));
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (player == null)
            player = GameObject.FindWithTag("Player");

        GameObject sp = GameObject.Find(TOWN_TEXT);
        if (sp != null && player != null)
            player.transform.position = sp.transform.position;

        if (vcam == null)
            vcam = FindObjectOfType<CinemachineVirtualCamera>();
        if (vcam != null && player != null)
            vcam.Follow = player.transform;

        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private IEnumerator DamageRecoveryRoutine(float duration)
    {
        yield return new WaitForSeconds(duration);
        canTakeDamage = true;
    }

    private void UpdateHealthSlider()
    {
        if (Cinderport.HarborGame.Instance) return;
        if (!healthSlider)
            healthSlider = GameObject.Find(HEALTH_SLIDER_TEXT)?.GetComponent<Slider>();
        if (!healthSlider) return;

        healthSlider.maxValue = MaxLife;
        healthSlider.value = currentHealth;
    }

    public void BuffMaxHealth(int amount)
    {
        if (isDead || amount <= 0) return;
        maxHealth += amount;
        currentHealth += amount; // Heal the player for the amount gained
        UpdateHealthSlider();
    }

    public void BuffDefense(float reductionPercent)
    {
        // Example: reductionPercent = 0.1f (10% reduction)
        damageReductionMultiplier -= reductionPercent;

        // Clamp it so player doesn't become invincible (min 10% damage taken)
        if (damageReductionMultiplier < 0.1f) damageReductionMultiplier = 0.1f;
    }
}
