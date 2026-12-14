using System.Collections;
using System.Collections.Generic;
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
    // Gates such as the ghost blocker use int.MinValue to mean "cannot be destroyed".
    private bool Invulnerable => startingHealth == int.MinValue;

    private void Awake()
    {
        flash = GetComponent<Flash>();
        knockback = GetComponent<Knockback>();
        currentHealth = startingHealth;
    }

    private bool defeated;

    public void TakeDamage(int damage)
    {
        if (defeated || damage <= 0) return;
        if (Invulnerable)
        {
            if (flash) StartCoroutine(flash.FlashRoutine());
            return;
        }
        if (TryGetComponent<Cinderport.IBossEncounter>(out var bossEncounter))
        {
            damage = bossEncounter.FilterDamage(damage);
            if (damage <= 0) return;
        }
        currentHealth -= damage;
        if (TryGetComponent<Cinderport.IEnemyHooks>(out var hooks)) hooks.OnDamaged(damage);
        if (knockback && PlayerController.Instance && !TryGetComponent<Cinderport.IBossEncounter>(out _))
            knockback.GetKnockedBack(PlayerController.Instance.transform, knockBackThrust);
        if (flash)
        {
            StartCoroutine(flash.FlashRoutine());
            StartCoroutine(CheckDetectDeathRoutine());
        }
        else
        {
            DetectDeath();
        }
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
                if (TryGetComponent<Cinderport.IBossEncounter>(out var bossEncounter))
                    bossEncounter.OnBossDefeated();
                else
                {
                    Cinderport.HarborGame.AwardExperience(boss ? 60 : 12);
                    if (TryGetComponent<Cinderport.IEnemyHooks>(out var hooks)) hooks.OnKilled();
                }
                if (TryGetComponent<FlagRaiser>(out var flag)) flag.MarkDefeated();
                if (bossBuffs != null)
                {
                    Debug.Log("SUCCESS: BossBuffs found! Triggering GrantBossBuffs.");
                    bossBuffs.GrantBossBuffs();
                }
                if (boss) Cinderport.HarborGame.OriginalBossDefeated();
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
