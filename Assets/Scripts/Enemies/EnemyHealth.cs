using System.Collections;
using Cinderport;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [SerializeField] private int startingHealth = 3;
    [SerializeField] private GameObject deathVFXPrefab;
    [SerializeField] private float knockBackThrust = 15f;

    private int currentHealth;
    private Knockback knockback;
    private Flash flash;

    // Boss scripts read this pool so their phases follow the damage the player deals.
    public int CurrentHealth => currentHealth;
    public int StartingHealth => startingHealth;
    public bool Defeated => defeated;
    public void ScaleHealth(int newMax)
    {
        if (defeated || Invulnerable || newMax <= 0) return;
        startingHealth = newMax;
        currentHealth = newMax;
    }

    // Late spawns can be hit before the field watcher assigns their tier.
    // Increase the pool by the difference without undoing those hits.
    internal void RaiseFieldHealth(int minimum)
    {
        if (defeated || Invulnerable || currentHealth <= 0 || minimum <= startingHealth) return;
        currentHealth += minimum - startingHealth;
        startingHealth = minimum;
    }

    // Gates such as the ghost blocker use int.MinValue to mean "cannot be destroyed".
    private bool Invulnerable => startingHealth == int.MinValue;

    private void Awake()
    {
        flash = GetComponent<Flash>();
        knockback = GetComponent<Knockback>();
        currentHealth = startingHealth;
    }

    private bool defeated;

    public void TakeDamage(int damage) => ReceiveHit(damage, HitKind.Normal);

    // All attacks use the same health pool. Feedback reflects the actual loss
    // after boss limits and overkill, including hits during the death flash.
    internal int ReceiveHit(int damage, HitKind kind, float thrust = -1f)
        => ReceiveHitFrom(damage, kind, thrust, null);

    internal int ReceiveHitFrom(int damage, HitKind kind, float thrust, Vector2? impactOrigin)
    {
        if (defeated || damage <= 0) return 0;
        if (Invulnerable)
        {
            if (flash) StartCoroutine(flash.FlashRoutine());
            return 0;
        }
        if (currentHealth <= 0) return 0;
        bool boss = TryGetComponent<IBossEncounter>(out var encounter);
        if (boss) damage = encounter.FilterDamage(damage);
        if (damage <= 0) return 0;
        damage = Mathf.Min(currentHealth, damage);
        currentHealth -= damage;
        CombatJuice.HitEnemy(transform.position, damage, kind);
        if (!boss && currentHealth==0 && (GetComponent<EnemyAI>() || GetComponent<InlandEnemy>()))
            CombatJuice.FinishingBlow(this,TryGetComponent<HarborNightMonster>(out var night) ? night.Body : GetComponent<SpriteRenderer>());
        if (TryGetComponent<IEnemyHooks>(out var hooks)) hooks.OnDamaged(damage);
        if (!boss && currentHealth > 0)
        {
            EnemyStatus.Apply(gameObject, kind);
            if (knockback && thrust != 0)
            {
                float force = thrust < 0 ? knockBackThrust : thrust;
                if (impactOrigin.HasValue) knockback.PushFrom(impactOrigin.Value, force);
                else if (PlayerController.Instance) knockback.GetKnockedBack(PlayerController.Instance.transform, force);
            }
        }
        if (flash)
        {
            StartCoroutine(flash.FlashRoutine());
            if (currentHealth == 0) StartCoroutine(CheckDetectDeathRoutine());
        }
        else DetectDeath();
        return damage;
    }

    private IEnumerator CheckDetectDeathRoutine()
    {
        yield return new WaitForSeconds(flash.GetRestoreMatTime());
        DetectDeath();
    }

    public void DetectDeath()
    {
        if (currentHealth <= 0 && !defeated)
        {
            defeated = true;
            bool alive = PlayerHealth.Instance != null && !PlayerHealth.Instance.isDead;
            BossBuffs bossBuffs = GetComponent<BossBuffs>();
            bool boss = bossBuffs || GetComponent<BossCD>() || GetComponent<SlimeKingAI>() ||
                GetComponent<SpiderBossAI>() || GetComponent<BigGhostAi>() || GetComponent<CrystalKnightAI>() ||
                name.Contains("Big Ghost");
            if (alive)
            {
                // Record permanent changes before the victory save so relics,
                // shortcuts, cooldowns and the one-time buff land together.
                if (TryGetComponent<FlagRaiser>(out var flag)) flag.MarkDefeated();
                if (bossBuffs) bossBuffs.GrantBossBuffs();
                if (TryGetComponent<IBossEncounter>(out var encounter)) encounter.OnBossDefeated();
                else
                {
                    HarborGame.AwardExperience(boss ? 60 : 12);
                    if (TryGetComponent<IEnemyHooks>(out var hooks)) hooks.OnKilled();
                    var game = HarborGame.Instance;
                    if (game && (boss || hooks != null || GetComponent<EnemyAI>()))
                        game.CollectForgeLoot(game.FieldMaterial(name), boss);
                    if (boss) HarborGame.OriginalBossDefeated();
                }
            }
            if (deathVFXPrefab) Instantiate(deathVFXPrefab, transform.position, Quaternion.identity);
            if (TryGetComponent<PickUpSpawner>(out var drops)) drops.DropItems();
            EnemyAudioController audioCtrl = GetComponent<EnemyAudioController>();

            if (audioCtrl != null)
            {
                audioCtrl.PlayDeathSoundAndDestroy();
            }
            else
            {
                // Fallback if you forgot to add the script
                Destroy(gameObject);
            }
        }
    }
}
