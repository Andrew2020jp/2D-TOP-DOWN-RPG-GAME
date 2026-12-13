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

    private void Awake()
    {
        flash = GetComponent<Flash>();
        knockback = GetComponent<Knockback>();
    }

    private void Start()
    {
        currentHealth = startingHealth;
    }

    private bool defeated;

    public void TakeDamage(int damage)
    {
        if (defeated) return;
        currentHealth -= damage;
        knockback.GetKnockedBack(PlayerController.Instance.transform, knockBackThrust);
        StartCoroutine(flash.FlashRoutine());

        StartCoroutine(CheckDetectDeathRoutine());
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
            BossBuffs bossBuffs = GetComponent<BossBuffs>();
            bool boss = bossBuffs || GetComponent<BossCD>() || GetComponent<SlimeKingAI>() ||
                GetComponent<SpiderBossAI>() || GetComponent<BigGhostAi>() || GetComponent<CrystalKnightAI>();
            Cinderport.HarborGame.AwardExperience(boss ? 60 : 12);
            if (TryGetComponent<FlagRaiser>(out var flag)) flag.MarkDefeated();
            if (bossBuffs != null)
            {
                Debug.Log("SUCCESS: BossBuffs found! Triggering GrantBossBuffs.");
                bossBuffs.GrantBossBuffs();
            }
            Instantiate(deathVFXPrefab, transform.position, Quaternion.identity);
            GetComponent<PickUpSpawner>().DropItems();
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
