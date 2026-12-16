using UnityEngine;
using System.Collections;

public class SpiderBossAI : MonoBehaviour
{
    public enum BossState { Idle, Chase, Attack, Leap }
    private BossState currentState;
    internal BossState CurrentState => currentState;

    [Header("References")]
    public Transform player;
    public Rigidbody2D rb;
    public Animator anim;
    public GameObject poisonProjectilePrefab;
    public Transform shootPoint;
    // Visual child to rotate independently of root/animator (assign the Sprite/Renderer GameObject)
    public Transform visual;

    [Header("Stats")]
    public float maxHP = 200;
    public float currentHP;
    public float moveSpeed = 2.5f;
    public float chaseRange = 10f;
    public float attackRange = 4f;
    public float leapRange = 6f;

    [Header("Cooldowns")]
    public float spitCooldown = 2f;
    private float spitTimer;
    public float leapCooldown = 5f;
    private float leapTimer;

    // Prevent multiple overlapping attack coroutines
    private bool isAttacking = false;
    private bool isLeaping = false;

    [Header("Leap")]
    // The authored one-step impulse. A kinematic body gets the same travel by sweeping.
    public float leapForce = 700f;

    [Header("Phase 2 Settings (HP < 50%)")]
    public bool phaseTwo = false;
    // The saved scene has phaseTwo ticked, which skipped the half-health change entirely.
    // When set, every fight starts in phase one and enters phase two at half health.
    public bool startInPhaseOne = true;
    public float phase2MoveSpeed = 3.5f;
    public float phase2SpitCooldown = 1.2f;
    public float phase2LeapCooldown = 3.5f;

    [Header("Facing")]
    // When visual is assigned we rotate only the visual (prevents Animator/physics conflicts)
    public bool smoothFacing = false;
    public float facingSpeedDegPerSec = 720f;
    public float facingAngleOffset = 180f; // adjust so sprite's artwork forward direction matches player-facing

    // Optional pathfinding component (CrystalKnight style). If present, use it for movement.
    private EnemyPathfinding enemyPathfinding;
    // Player attacks hit EnemyHealth first, so phase two follows that pool when present.
    private EnemyHealth health;

    // Phase-one values, restored when a new fight starts.
    private float baseMoveSpeed, baseSpitCooldown, baseLeapCooldown;
    // The scene's Animator controller only has an "attack" trigger; calls to missing
    // parameters would log a warning every frame.
    private bool animWalking, animSpit, animLeap, animPhase2, animDie, animAttack;
    private static readonly RaycastHit2D[] leapHits = new RaycastHit2D[8];

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
        enemyPathfinding = GetComponent<EnemyPathfinding>();
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        baseMoveSpeed = moveSpeed;
        baseSpitCooldown = spitCooldown;
        baseLeapCooldown = leapCooldown;
        if (startInPhaseOne) phaseTwo = false;
    }

    private void Start()
    {
        if (health) maxHP = health.StartingHealth;
        currentHP = health ? health.CurrentHealth : maxHP;
        currentState = BossState.Idle;
        player = ResolvePlayer();
        ReadAnimatorParameters();
    }

    private void ReadAnimatorParameters()
    {
        if (anim == null || anim.runtimeAnimatorController == null) return;
        foreach (AnimatorControllerParameter p in anim.parameters)
        {
            bool trigger = p.type == AnimatorControllerParameterType.Trigger;
            if (p.name == "Walking" && p.type == AnimatorControllerParameterType.Bool) animWalking = true;
            else if (p.name == "Spit" && trigger) animSpit = true;
            else if (p.name == "Leap" && trigger) animLeap = true;
            else if (p.name == "Phase2" && trigger) animPhase2 = true;
            else if (p.name == "Die" && trigger) animDie = true;
            else if (p.name == "attack" && trigger) animAttack = true;
        }
    }

    private void SetWalking(bool on)
    {
        if (animWalking && anim) anim.SetBool("Walking", on);
    }

    // Spit and Leap use their own triggers when the controller has them, else its "attack".
    private void PlayAttack(string trigger, bool has)
    {
        if (!anim) return;
        if (has) anim.SetTrigger(trigger);
        else if (animAttack) anim.SetTrigger("attack");
    }

    // The player persists across scenes: the scene's own Player is destroyed as a duplicate
    // on load, and a respawn can replace the body. Always follow the live instance.
    private Transform ResolvePlayer()
    {
        if (PlayerController.Instance) return PlayerController.Instance.transform;
        if (player) return player;
        var playerObj = GameObject.FindGameObjectWithTag("Player");
        return playerObj ? playerObj.transform : null;
    }

    // A disabled or deactivated boss drops its attack and can resume cleanly later.
    private void OnDisable()
    {
        StopAllCoroutines();
        EndLeap();
        isAttacking = false;
        if (enemyPathfinding != null) enemyPathfinding.MoveTo(Vector2.zero);
        currentState = BossState.Idle;
    }

    private void Update()
    {
        if (health)
        {
            if (health.Defeated)
            {
                StopAllCoroutines();
                EndLeap();
                return;
            }
            // The pool can be rescaled after Start, so the half-health line follows it.
            maxHP = health.StartingHealth;
            currentHP = health.CurrentHealth;
        }
        if (!player || (PlayerController.Instance && player != PlayerController.Instance.transform))
            player = ResolvePlayer();
        if (player == null) return;
        if (Cinderport.HarborGame.Blocked || (PlayerHealth.Instance && PlayerHealth.Instance.isDead))
        {
            if (!isAttacking && !isLeaping) StopMovement();
            return;
        }

        // Make the boss face the player every frame (rotate visual if set)
        FacePlayer();

        // Phase2 check
        if (!phaseTwo && currentHP <= maxHP * 0.5f)
            EnterPhaseTwo();

        spitTimer -= Time.deltaTime;
        leapTimer -= Time.deltaTime;

        float dist = Vector2.Distance(transform.position, player.position);

        switch (currentState)
        {
            case BossState.Idle:
                if (dist < chaseRange) currentState = BossState.Chase;
                break;

            // Change this section in your Update() Switch
            case BossState.Chase:
                if (isAttacking || isLeaping) break;
                ChasePlayer();

                // Check Leap first (Long range)
                if (dist <= leapRange && dist > attackRange && leapTimer <= 0)
                {
                    StopMovement(); // Helper to reset velocity/pathfinding
                    StartCoroutine(LeapAttack());
                }
                // Check Spit second (Close range)
                else if (dist <= attackRange && spitTimer <= 0)
                {
                    StopMovement();
                    StartCoroutine(SpitAttack());
                }
                break;

            case BossState.Attack:
                if (!isAttacking)
                    StartCoroutine(SpitAttack());
                break;

            case BossState.Leap:
                // LeapAttack owns this state until it lands.
                break;
        }
    }

    // ----------------------- FACING --------------------------
    void FacePlayer()
    {
        if (player == null) return;
        Vector2 dir = (player.position - transform.position);
        if (dir.sqrMagnitude <= Mathf.Epsilon) return;

        float targetAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + facingAngleOffset;

        // If a visual child is assigned, rotate only that transform to avoid animator/physics conflicts.
        if (visual != null)
        {
            Quaternion targetRot = Quaternion.AngleAxis(targetAngle, Vector3.forward);
            if (smoothFacing)
                visual.rotation = Quaternion.RotateTowards(visual.rotation, targetRot, facingSpeedDegPerSec * Time.deltaTime);
            else
                visual.rotation = targetRot;
            return;
        }

        // Fallback: rotate the root (but prefer visual approach)
        Quaternion fallbackRot = Quaternion.AngleAxis(targetAngle, Vector3.forward);
        if (smoothFacing)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, fallbackRot, facingSpeedDegPerSec * Time.deltaTime);
        else
            transform.rotation = fallbackRot;
    }

    // ----------------------- BEHAVIOUR FUNCTIONS --------------------------
    void ChasePlayer()
    {
        SetWalking(true);
        Vector2 dir = (player.position - transform.position).normalized;

        // If there's an EnemyPathfinding component use it (same pattern as CrystalKnightAI).
        if (enemyPathfinding != null)
        {
            enemyPathfinding.Chase(dir, moveSpeed);
            return;
        }

        // Otherwise use Rigidbody2D movement as before.
        if (rb != null)
            rb.MovePosition(rb.position + dir * moveSpeed * Time.deltaTime);
        else
            transform.position = (Vector2)transform.position + dir * moveSpeed * Time.deltaTime;
    }

    void StopMovement()
    {
        if (rb != null) rb.velocity = Vector2.zero;
        if (enemyPathfinding != null) enemyPathfinding.MoveTo(Vector2.zero);
        SetWalking(false);
    }

    IEnumerator SpitAttack()
    {
        isAttacking = true;
        currentState = BossState.Attack;
        SetWalking(false);
        PlayAttack("Spit", animSpit);

        yield return new WaitForSeconds(0.3f); // Wait for animation

        if (player != null && poisonProjectilePrefab != null && shootPoint != null)
        {
            // 1. Calculate direction to the player
            Vector2 direction = (player.position - shootPoint.position).normalized;

            // 2. Convert direction to a rotation (Angle) and apply offset so projectile faces correctly
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            Quaternion rotation = Quaternion.AngleAxis(angle, Vector3.forward);

            // 3. Spawn with the calculated rotation
            Instantiate(poisonProjectilePrefab, shootPoint.position, rotation);
            if (phaseTwo)
            {
                for (int offset = -24; offset <= 24; offset += 48)
                    Instantiate(poisonProjectilePrefab, shootPoint.position, Quaternion.Euler(0, 0, angle + offset));
            }
        }

        spitTimer = spitCooldown;
        yield return new WaitForSeconds(0.4f);

        isAttacking = false;
        currentState = BossState.Chase;
    }

    IEnumerator LeapAttack()
    {
        isLeaping = true;
        currentState = BossState.Leap;
        PlayAttack("Leap", animLeap);

        yield return new WaitForSeconds(0.4f);

        if (player == null)
        {
            EndLeap();
            currentState = BossState.Idle;
            yield break;
        }

        Vector2 leapDirection = (player.position - transform.position).normalized;
        // The pathfinder moves the body every physics step and would cancel the jump.
        if (enemyPathfinding != null) enemyPathfinding.enabled = false;
        if (rb != null && rb.bodyType == RigidbodyType2D.Dynamic)
        {
            rb.AddForce(leapDirection * leapForce);
            leapTimer = leapCooldown;
            yield return new WaitForSeconds(0.5f);
        }
        else if (rb != null)
        {
            // A kinematic body ignores forces: travel at the speed one impulse step would give.
            float speed = leapForce * Time.fixedDeltaTime / Mathf.Max(0.0001f, rb.mass);
            leapTimer = leapCooldown;
            float t = 0f;
            while (t < 0.5f)
            {
                yield return new WaitForFixedUpdate();
                t += Time.fixedDeltaTime;
                SweepMove(leapDirection * speed * Time.fixedDeltaTime);
            }
        }
        else
        {
            transform.position = (Vector2)transform.position + leapDirection * 2f; // fallback impulse
            leapTimer = leapCooldown;
            yield return new WaitForSeconds(0.5f);
        }

        // Stops the sliding movement
        EndLeap();
        if (TryGetComponent<Cinderport.InlandBoss>(out var encounter))
        {
            StopMovement();
            encounter.OpenAfterAttack(1.25f);
            while (encounter && encounter.PausedAfterLeap) yield return null;
        }

        currentState = BossState.Chase;
    }

    // Kinematic sweep that stops short of walls instead of passing through them.
    void SweepMove(Vector2 delta)
    {
        float dist = delta.magnitude;
        if (dist <= 0f) return;
        Vector2 dir = delta / dist;
        int n = rb.Cast(dir, leapHits, dist + 0.02f);
        for (int i = 0; i < n; i++)
        {
            Collider2D c = leapHits[i].collider;
            if (c == null || c.isTrigger || c.attachedRigidbody == rb) continue;
            if (c.GetComponentInParent<Cinderport.HarborCompanionBody>() != null) continue;
            if (player != null && c.transform.IsChildOf(player)) continue;
            dist = Mathf.Min(dist, Mathf.Max(0f, leapHits[i].distance - 0.02f));
        }
        rb.MovePosition(rb.position + dir * dist);
    }

    void EndLeap()
    {
        if (rb != null && rb.bodyType != RigidbodyType2D.Static) rb.velocity = Vector2.zero;
        if (enemyPathfinding != null && !enemyPathfinding.enabled && isLeaping)
        {
            enemyPathfinding.MoveTo(Vector2.zero);
            enemyPathfinding.enabled = true;
        }
        isLeaping = false;
    }

    // ----------------------- DAMAGE & PHASE CHANGE ------------------------

    public void TakeDamage(float dmg)
    {
        if (health)
        {
            health.TakeDamage(Mathf.CeilToInt(dmg));
            currentHP = health.CurrentHealth;
            return;
        }
        if (currentHP <= 0 || dmg <= 0) return;
        currentHP -= dmg;
        if (currentHP <= 0)
            Die();
    }

    void EnterPhaseTwo()
    {
        phaseTwo = true;
        moveSpeed = phase2MoveSpeed;
        spitCooldown = phase2SpitCooldown;
        leapCooldown = phase2LeapCooldown;

        if (animPhase2 && anim) anim.SetTrigger("Phase2");
    }

    // For an encounter that restarts the fight without reloading the scene.
    public void ResetToPhaseOne()
    {
        phaseTwo = false;
        moveSpeed = baseMoveSpeed;
        spitCooldown = baseSpitCooldown;
        leapCooldown = baseLeapCooldown;
    }

    void Die()
    {
        if (!GetComponent<EnemyHealth>()) Cinderport.HarborGame.AwardExperience(60);
        if (animDie && anim) anim.SetTrigger("Die");
        if (rb != null) rb.simulated = false;
        this.enabled = false;
    }
}
