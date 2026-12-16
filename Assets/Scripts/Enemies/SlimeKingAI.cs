using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SlimeKingAI : MonoBehaviour
{
    public Transform player;            // Reference to the player's transform
    public int teleportHealthThreshold = 60; // Health threshold for teleportation
    public float teleportCooldown = 5f; // Cooldown time between each teleport can be activated
    public float detectionRange = 30f;   // Distance at which the Slime King detects the player 
    public float moveSpeed = 3f;        // Speed of movement towards the player
    public float attackRange = 1f;      // Range to trigger attack
    public float attackCooldown = 2.5f;   // Time between attacks
    public int slimeKingContactDamage = 2; // Slime King's damage

    public GameObject slimePrefab;
    public int numberOfSlimesToSpawn = 5;
    public float spawnRadius = 2f;
    public float spawnDelay = 1.5f;
    public float spawnHealthThreshold = 20f;

    private bool hasSpawnedSlimes = false;

    public float explosionRadius = 5f;
    // public int explosionDamage = 10;
    public float teleportAnimationDuration = 0.8f;   // Time it takes for slime king to teleport to the player(animation duration)
    private float lastTeleportTime = 0f;
    private float retryLandingAt;
    private float nextAttackTime = 0f;  // Timer for the attack cooldown

    private bool isTeleporting = false; // flag to check if slimeking is teleporting

    [SerializeField] private int startingHealth = 60;
    [SerializeField] private GameObject deathVFXPrefab;
    [SerializeField] private float knockBackThrust = 2f;

    public int currentHealth;
    private Knockback knockback;
    private Flash flash;
    // When the prefab also has EnemyHealth, that component takes every hit.
    // The phases then read its pool instead of a second, untouched one.
    private EnemyHealth health;
    private Collider2D footprint;
    // The authored phase points as shares of the authored pool. Read against the live pool
    // every frame, so they still hold if another system rescales EnemyHealth after Start.
    private float teleportShare = 1f;
    private float spawnShare = 0f;
    // Scale before a teleport began, restored if the teleport is cut short.
    private Vector3 teleportBaseScale;
    private bool slimesReleased;

    private int TeleportThreshold => health
        ? Mathf.RoundToInt(teleportShare * health.StartingHealth) : teleportHealthThreshold;
    private float SpawnThreshold => health ? spawnShare * health.StartingHealth : spawnHealthThreshold;

    private void Start()
    {
        currentHealth = health ? health.CurrentHealth : startingHealth;
        player = ResolvePlayer();
    }

    private void Awake()
    {
        flash = GetComponent<Flash>();
        knockback = GetComponent<Knockback>();
        health = GetComponent<EnemyHealth>();
        footprint = GetComponent<Collider2D>();
        if (startingHealth > 0)
        {
            teleportShare = (float)teleportHealthThreshold / startingHealth;
            spawnShare = spawnHealthThreshold / startingHealth;
        }
        teleportBaseScale = transform.localScale;
    }

    // The player persists across scenes, so a reference set in the scene or found by tag
    // can point at a duplicate that is destroyed on load, or at a body replaced on respawn.
    private Transform ResolvePlayer()
    {
        if (PlayerController.Instance) return PlayerController.Instance.transform;
        if (player) return player;
        var playerObj = GameObject.FindGameObjectWithTag("Player");
        return playerObj ? playerObj.transform : null;
    }

    // A disabled or deactivated boss must not keep a half-finished teleport or summon.
    private void OnDisable()
    {
        StopAllCoroutines();
        if (isTeleporting && teleportBaseScale.sqrMagnitude > 0f) transform.localScale = teleportBaseScale;
        if (hasSpawnedSlimes && !slimesReleased) hasSpawnedSlimes = false;
        isTeleporting = false;
        deathCheckPending = false;
    }

    private void Update()
    {
        if (health)
        {
            if (health.Defeated)
            {
                if (isTeleporting) OnDisable();
                StopAllCoroutines();
                return;
            }
            currentHealth = health.CurrentHealth;
        }
        // Without EnemyHealth this script owns the pool; finish a death whose flash wait was cut off.
        else if (!defeated && currentHealth <= 0 && !deathCheckPending)
        {
            DetectDeath();
            return;
        }
        if (!player || (PlayerController.Instance && player != PlayerController.Instance.transform))
            player = ResolvePlayer();
        // player is destroyed a moment after death; stop acting until the scene reloads
        if (player == null) { return; }
        // No teleports onto the player during dialogue, menus or after a defeat.
        if (Cinderport.HarborGame.Blocked || (PlayerHealth.Instance && PlayerHealth.Instance.isDead)) return;

        if (TryGetComponent<Cinderport.InlandBoss>(out var encounter) && encounter.Committed) return;
        if (!isTeleporting)
        {
            if(currentHealth <= SpawnThreshold && !hasSpawnedSlimes)
            {
                // Start spawning slimes around when health fall below threshold
                StartCoroutine(SpawnSlimesRoutine());
            }
            else
            {
                // check if teleportation skill is available
                HandleTeleportation();

                // if not teleporting, continue detecting the player and move towards them
                if (!isTeleporting) DetectPlayerAndMove(encounter);
            }
        }
    }

    void HandleTeleportation()
    {
        // Check if health fall below the threshold for teleportation skill to be activated(and if time has passed enough)
        if (currentHealth <= TeleportThreshold && Time.time >= lastTeleportTime + teleportCooldown &&
            Time.time >= retryLandingAt)
        {
            StartCoroutine(TeleportAnimation());
        }
    }

    IEnumerator TeleportAnimation()
    {
        Vector3 target = player.position;
        target.z = transform.position.z;
        if (TryGetComponent<Cinderport.InlandBoss>(out var encounter))
        {
            // Land beside the ring so the growing body can't shove a stationary
            // player out of the strike, or pin a dodging player against a wall.
            if (footprint)
            {
                Vector2 extents = footprint.bounds.extents;
                float radius = Mathf.Max(extents.x, extents.y);
                Vector2 towardKing = (transform.position - target).normalized;
                if (towardKing.sqrMagnitude < .01f) towardKing = Vector2.up;
                Vector2 centre = target;
                Vector2 offset = footprint.bounds.center - transform.position;
                bool found = false;
                for (int i = 0; i < 16; i++)
                {
                    Vector2 direction = Quaternion.Euler(0, 0, i * 22.5f) * towardKing;
                    Vector2 landing = centre + direction * (radius + .8f);
                    // Don't offer a counterattack from across a wall or on the opposite bank.
                    if (!Cinderport.InlandCombat.LineOfSight(centre, landing, transform)) continue;
                    bool clear = footprint is CapsuleCollider2D capsule
                        ? Cinderport.InlandCombat.ClearLanding(landing, capsule)
                        : Cinderport.InlandCombat.Clear(landing, radius, transform);
                    if (!clear) continue;
                    target = new Vector3(landing.x - offset.x, landing.y - offset.y, target.z);
                    found = true;
                    break;
                }
                // A narrow bridge may not fit the king. Keep approaching instead of
                // hitting the player from the other bank and advertising a false opening.
                if (!found)
                {
                    retryLandingAt = Time.time + .45f;
                    yield break;
                }
            }
            encounter.MarkAttack();
            nextAttackTime = Time.time + attackCooldown;
        }

        isTeleporting = true;
        // Shrink
        float elapsedTime = 0f;
        Vector3 originalScale = transform.localScale;
        teleportBaseScale = originalScale;

        while (elapsedTime < teleportAnimationDuration / 2)
        {
            transform.localScale = Vector3.Lerp(originalScale, Vector3.zero, elapsedTime / (teleportAnimationDuration / 2));
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        // Ensure fully shrunk
        transform.localScale = Vector3.zero;

        if (player == null)
        {
            transform.localScale = originalScale;
            isTeleporting = false;
            yield break;
        }

        // Commit to the marked location even if the player rolls away.
        transform.position = target;
        if (TryGetComponent<Rigidbody2D>(out var body))
        {
            body.position = target;
            body.velocity = Vector2.zero;
        }

        // Growing
        elapsedTime = 0f;
        while (elapsedTime < teleportAnimationDuration / 2)
        {
            transform.localScale = Vector3.Lerp(Vector3.zero, originalScale, elapsedTime / (teleportAnimationDuration / 2));
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        transform.localScale = originalScale;

        lastTeleportTime = Time.time;

        isTeleporting = false;
    }

    IEnumerator SpawnSlimesRoutine()
    {
        hasSpawnedSlimes = true;
        slimesReleased = false;
        isTeleporting = true;

        yield return new WaitForSeconds(spawnDelay);

        if (slimePrefab)
        {
            for(int i = 0; i < numberOfSlimesToSpawn; i++)
            {
                Vector2 spawnPosition = (Vector2)transform.position + Random.insideUnitCircle.normalized * spawnRadius;
                Instantiate(slimePrefab, spawnPosition, Quaternion.identity);
            }
        }
        slimesReleased = true;

        isTeleporting = false;
    }

    void DetectPlayerAndMove(Cinderport.InlandBoss encounter)
    {
        float distanceToPlayer = Vector2.Distance(transform.position, player.position);

        if (distanceToPlayer <= detectionRange)
        {
            // The scaled capsule alone is wider than the authored melee reach.
            float gap = encounter && footprint
                ? Vector2.Distance(footprint.ClosestPoint(player.position), player.position)
                : distanceToPlayer;
            if (gap > attackRange || (encounter && !Cinderport.InlandCombat.LineOfSight(
                player.position, transform.position, transform)))
            {
                MoveTowardsPlayer();
            }
            else if (Time.time >= nextAttackTime)
            {
                if (encounter) encounter.MarkAttack();
                nextAttackTime = Time.time + attackCooldown;
            }
        }
    }

    void MoveTowardsPlayer()
    {
        Vector2 direction = (player.position - transform.position).normalized;
        transform.Translate(direction * moveSpeed * Time.deltaTime);
    }

    private bool defeated;
    private bool deathCheckPending;

    public void TakeDamage(int damage)
    {
        if (health)
        {
            health.TakeDamage(damage);
            currentHealth = health.CurrentHealth;
            return;
        }
        if (defeated || damage <= 0 || currentHealth <= 0) return;
        damage = Mathf.Min(currentHealth, damage);
        currentHealth -= damage;
        Cinderport.CombatJuice.HitEnemy(transform.position, damage, Cinderport.HitKind.Normal);
        if (knockback && PlayerController.Instance)
            knockback.GetKnockedBack(PlayerController.Instance.transform, knockBackThrust);
        if (flash)
        {
            StartCoroutine(flash.FlashRoutine());
            if (currentHealth <= 0)
            {
                deathCheckPending = true;
                StartCoroutine(CheckDetectDeathRoutine());
            }
        }
        else
        {
            DetectDeath();
        }
    }

    private IEnumerator CheckDetectDeathRoutine()
    {
        yield return new WaitForSeconds(flash.GetRestoreMatTime());
        deathCheckPending = false;
        DetectDeath();
    }

    public void DetectDeath()
    {
        if (currentHealth <= 0 && !defeated)
        {
            defeated = true;
            StopAllCoroutines();
            if (!GetComponent<EnemyHealth>() && PlayerHealth.Instance != null && !PlayerHealth.Instance.isDead)
            {
                Cinderport.HarborGame.AwardExperience(60);
                Cinderport.HarborGame.OriginalBossDefeated();
            }
            if (deathVFXPrefab) Instantiate(deathVFXPrefab, transform.position, Quaternion.identity);
            if (TryGetComponent<PickUpSpawner>(out var drops)) drops.DropItems();
            Destroy(gameObject);
        }
    }
}
