using UnityEngine;

public class Projectile : MonoBehaviour, Cinderport.ICompanionShot
{
    [SerializeField] private float moveSpeed = 22f;
    [SerializeField] private GameObject particleOnHitPrefabVFX;
    [SerializeField] private bool isEnemyProjectile = false;
    [SerializeField] private float projectileRange = 10f;

    private Vector3 startPosition;
    private float launchedAt;
    private CircleCollider2D hitbox;
    internal Transform FiredBy { get; set; }

    private void Start()
    {
        startPosition = transform.position;
    }

    private void OnEnable()
    {
        if (!isEnemyProjectile) return;
        launchedAt = Time.time;
        hitbox = GetComponent<CircleCollider2D>();
        if (hitbox) Cinderport.HarborParty.Shots.Add(this);
    }

    private void OnDisable()
    {
        if (isEnemyProjectile) Cinderport.HarborParty.Shots.Remove(this);
    }

    bool Cinderport.ICompanionShot.Incoming(Vector2 center, out Vector2 motion)
    {
        motion = transform.right * moveSpeed;
        if (!hitbox || !hitbox.enabled || moveSpeed <= 0 || Time.time - launchedAt < Cinderport.CompanionTactics.ShotDelay)
            return false;
        var bounds = hitbox.bounds;
        float remaining = (projectileRange - Vector3.Distance(transform.position, startPosition)) / moveSpeed;
        return Cinderport.HarborParty.InPath(center - (Vector2)bounds.center, motion,
            bounds.extents.x + Cinderport.CompanionSpacing.BodyRadius, remaining) &&
            Cinderport.InlandCombat.LineOfSight(bounds.center, center, transform);
    }

    // Advance once per physics step. At low frame rates a whole rendered
    // frame of motion could skip both edges of a chest between trigger checks.
    private void FixedUpdate()
    {
        MoveProjectile();
        DetectFireDistance();
    }

    public void UpdateProjectileRange(float projectileRange)
    {
        this.projectileRange = projectileRange;
    }

    public void UpdateMoveSpeed(float moveSpeed)
    {
        this.moveSpeed = moveSpeed;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isEnemyProjectile) Cinderport.HarborParty.Trigger(other, 1);
        EnemyHealth enemyHealth = other.gameObject.GetComponent<EnemyHealth>();
        SlimeKingAI slimeKing = other.gameObject.GetComponent<SlimeKingAI>();
        var guardian = other.GetComponent<Cinderport.HarborBoss>();
        Indestructible indestructible = other.gameObject.GetComponent<Indestructible>();
        PlayerHealth player = other.gameObject.GetComponent<PlayerHealth>();

        if (!isEnemyProjectile && other.GetComponent<Cinderport.WayfarerEnemy>())
        {
            if (TryGetComponent<DamageSource>(out var source)) source.Hit(other);
            if (particleOnHitPrefabVFX) Instantiate(particleOnHitPrefabVFX, transform.position, transform.rotation);
            Destroy(gameObject);
            return;
        }
        if (!other.isTrigger && (enemyHealth || slimeKing || guardian || indestructible || player))
        {
            if ((player && isEnemyProjectile) || ((enemyHealth || slimeKing || guardian) && !isEnemyProjectile)){
                if (player) player.TakeDamage(1, transform);
                else if (!isEnemyProjectile && TryGetComponent<DamageSource>(out var source)) source.Hit(other);
                if (particleOnHitPrefabVFX) Instantiate(particleOnHitPrefabVFX, transform.position, transform.rotation);
                Destroy(gameObject);
            } else if (!other.isTrigger && indestructible)
            {
                if (particleOnHitPrefabVFX) Instantiate(particleOnHitPrefabVFX, transform.position, transform.rotation);
                Destroy(gameObject);
            }
        }
    }

    private void DetectFireDistance()
    {
        if (Vector3.Distance(transform.position, startPosition) > projectileRange)
        {
            Destroy(gameObject);
        }
    }

    private void MoveProjectile()
    {
        transform.Translate(Vector3.right * Time.fixedDeltaTime * moveSpeed);
    }
}
