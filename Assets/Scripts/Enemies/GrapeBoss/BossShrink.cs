using System.Collections;
using Cinderport;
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
    private int attempts;
    private BriarGrowth growth;
    private float phaseEnds;
    private float outgoingUntil;
    private bool exposed;
    internal bool IsChanneling => growth && !exposed;
    internal bool IsExposed => growth && exposed;
    internal bool CanBeginVolley => !defeated && !Finishing && !growth;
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
        if (!CanBeginVolley || !InlandCombat.CanAct || !PlayerController.Instance) return;
        FacePlayer();
        attempts++;

        // Alternate open volleys with a visible channeled attack. The channel
        // expires into an ordinary volley if the player focuses on survival.
        if (attempts % 2 == 0 && TryChannelPoint(out Vector2 point))
        {
            exposed = false;
            growth = BriarGrowth.Create(this, point, false);
            phaseEnds = Time.time + (VolleysLeft <= 4 ? 2.65f : 3.2f);
            InlandCombat.Play("whoosh", .35f, .8f);
            return;
        }
        ResolveVolley();
    }

    private void Update()
    {
        if (!growth || Time.time < phaseEnds || !InlandCombat.CanAct) return;
        Destroy(growth.gameObject);
        growth = null;
        if (!exposed) ResolveVolley();
        exposed = false;
    }

    private void OnDisable()
    {
        if (growth) Destroy(growth.gameObject);
        growth = null;
    }

    private bool TryChannelPoint(out Vector2 target)
    {
        Vector2 hero = PlayerController.Instance.transform.position;
        Vector2 toward = ((Vector2)transform.position - hero).normalized;
        for (int i = 0; i < 8; i++)
        {
            Vector2 heading = Quaternion.Euler(0f, 0f, i * 45f) * toward;
            target = hero + heading * 1.8f;
            if (InlandCombat.Clear(target, .44f, null) && InlandCombat.LineOfSight(hero, target, null))
                return true;
        }
        target = default;
        return false;
    }

    internal void BreakBriarGrowth(BriarGrowth hit, bool counter)
    {
        if (!growth || growth != hit || !InlandCombat.CanAct) return;
        Vector2 point = hit.transform.position;
        growth = null;
        InlandCombat.Play("chime", .56f, counter ? 1.18f : .94f);
        BossArt.Burst(InlandCombat.FxRoot, point, new Color(.57f, 1f, .79f), Color.white,
            15, 1f, 4f, .045f, .12f, .4f, order: 12);
        ShrinkAndCheckDeath();
        if (!counter && !Finishing)
        {
            exposed = true;
            growth = BriarGrowth.Create(this, point, true);
            phaseEnds = Time.time + 2.7f;
        }
    }

    private void ResolveVolley()
    {
        FireProjectileVolley();
        var fruit = projectilePrefab ? projectilePrefab.GetComponent<GrapeBossProjectile>() : null;
        outgoingUntil = Time.time + (fruit ? fruit.FlightTime : 0f) + GrapeLandSplatter.HitWindow;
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

    // Finish through the same reward, checkpoint and CG path whether the
    // player outlasts the projectiles or breaks the spell.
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
        // Stay vulnerable until any fruit already in flight has landed.
        float remaining = outgoingUntil - Time.time;
        if (remaining > 0f) yield return new WaitForSeconds(remaining);
        yield return new WaitForFixedUpdate();
        if (Cinderport.InlandCombat.PlayerAlive) Defeat();
    }

    private void FireProjectileVolley()
    {
        if (PlayerController.Instance == null || !projectilePrefab) return;

        Vector2 playerPosition = PlayerController.Instance.transform.position;

        int fruitCount = Mathf.Min(projectilesPerVolley, VolleysLeft <= 4 ? 4 : 3);
        for (int i = 0; i < fruitCount; i++)
        {
            Vector2 targetPosition;

            if (i == 0)
            {
                targetPosition = playerPosition;
            }
            else
            {
                Vector2 direction = Random.insideUnitCircle.normalized;
                float radius = Mathf.Max(1.2f, spreadRadiusAroundPlayer);
                // One late fruit leads a runner. Its shadow stays fixed after launch.
                Vector2 intent = PlayerController.Instance.MoveIntent;
                if (i == 1 && VolleysLeft <= 4 && intent.sqrMagnitude > .1f)
                {
                    direction = intent.normalized;
                    radius = 2.2f;
                }
                targetPosition = playerPosition + direction * radius;
                if (!InlandCombat.Clear(targetPosition, .3f, transform)) continue;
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
