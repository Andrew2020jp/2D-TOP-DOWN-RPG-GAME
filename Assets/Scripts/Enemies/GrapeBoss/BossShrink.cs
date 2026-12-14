using System.Collections;
using UnityEngine;

// Assumes you have your IEnemy interface defined somewhere
// public interface IEnemy { void Attack(); }

public class BossShrink : MonoBehaviour, IEnemy
{
    [Header("Boss Health Settings")]
    [Tooltip("The number of times the boss can attack (and shrink) before it dies.")]
    [SerializeField] private int shotsUntilDeath = 10;

    [Header("Attack Settings")]
    [Tooltip("The projectile prefab to be fired.")]
    [SerializeField] private GameObject projectilePrefab;

    [Tooltip("The total number of projectiles to fire in a single volley.")]
    [SerializeField] private int projectilesPerVolley = 5;

    [Tooltip("The radius around the player where projectiles will randomly land.")]
    [SerializeField] private float spreadRadiusAroundPlayer = 5f;

    private int shotsFired;
    internal int TotalVolleys => Mathf.Max(1, shotsUntilDeath);
    internal int VolleysLeft => Mathf.Max(0, TotalVolleys - shotsFired);
    internal bool Finishing => shotsFired >= TotalVolleys && !defeated;
    private Vector3 initialScale;
    private SpriteRenderer spriteRenderer;
    private Flash flash; // --- NEW: Reference to the Flash script ---

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        flash = GetComponent<Flash>(); // --- NEW: Get the Flash component on startup ---
    }

    private void Start()
    {
        initialScale = transform.localScale;
    }

    public void Attack()
    {
        if (defeated || Finishing || !Cinderport.InlandCombat.CanAct || !PlayerController.Instance) return;

        FacePlayer();
        FireProjectileVolley();
        ShrinkAndCheckDeath();
    }

    private void FacePlayer()
    {
        if (transform.position.x < PlayerController.Instance.transform.position.x)
        {
            spriteRenderer.flipX = false;
        }
        else
        {
            spriteRenderer.flipX = true;
        }
    }

    private bool defeated;

    // The Grape Boss cannot be hit; the player wins by outlasting every volley.
    // Pay the same boss reward as the other keeps, start its respawn timer and
    // save at the safe checkpoint before the boss disappears.
    private void Defeat()
    {
        if (defeated) return;
        defeated = true;
        if (PlayerHealth.Instance != null && !PlayerHealth.Instance.isDead)
        {
            var buffs = GetComponent<BossBuffs>();
            if (buffs != null) buffs.GrantBossBuffs();
            var cooldown = GetComponent<BossCD>();
            if (cooldown != null && !string.IsNullOrEmpty(cooldown.bossId) && FlagHolder.Instance != null)
                FlagHolder.Instance.RecordBossDefeat(cooldown.bossId);
            if (TryGetComponent<Cinderport.IBossEncounter>(out var encounter)) encounter.OnBossDefeated();
            else
            {
                Cinderport.HarborGame.AwardExperience(60);
                Cinderport.HarborGame.OriginalBossDefeated();
            }
        }
        var audioCtrl = GetComponent<EnemyAudioController>();
        if (audioCtrl != null)
            audioCtrl.PlayDeathSoundAndDestroy();
        else
            Destroy(gameObject);
    }

    private void ShrinkAndCheckDeath()
    {
        shotsFired++;

        // --- NEW: Trigger the flash effect right when it shrinks ---
        if (flash != null)
        {
            StartCoroutine(flash.FlashRoutine());
        }

        if (Finishing)
        {
            // Keep the exit closed until the final fruit has landed.
            StartCoroutine(ResolveFinalVolley());
        }
        else
        {
            float scaleMultiplier = 1.0f - ((float)shotsFired / TotalVolleys);
            transform.localScale = initialScale * scaleMultiplier;
        }
    }

    private IEnumerator ResolveFinalVolley()
    {
        var fruit = projectilePrefab.GetComponent<GrapeBossProjectile>();
        if (fruit) yield return new WaitForSeconds(fruit.FlightTime);
        // Splatter remains live briefly after the fruit disappears.
        yield return new WaitForSeconds(GrapeLandSplatter.HitWindow);
        yield return new WaitForFixedUpdate();
        if (Cinderport.InlandCombat.PlayerAlive) Defeat();
    }

    private void FireProjectileVolley()
    {
        if (PlayerController.Instance == null) return;

        Vector2 playerPosition = PlayerController.Instance.transform.position;

        for (int i = 0; i < projectilesPerVolley; i++)
        {
            Vector2 targetPosition;

            if (i == 0)
            {
                targetPosition = playerPosition;
            }
            else
            {
                Vector2 randomOffset = Random.insideUnitCircle * spreadRadiusAroundPlayer;
                targetPosition = playerPosition + randomOffset;
            }

            GameObject projectile = Instantiate(projectilePrefab, transform.position, Quaternion.identity);

            GrapeBossProjectile projectileScript = projectile.GetComponent<GrapeBossProjectile>();
            if (projectileScript != null)
            {
                projectileScript.Initialize(targetPosition);
            }
        }
    }
}
