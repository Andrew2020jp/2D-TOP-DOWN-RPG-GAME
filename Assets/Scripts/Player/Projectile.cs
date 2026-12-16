using UnityEngine;

public class Projectile : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 22f;
    [SerializeField] private GameObject particleOnHitPrefabVFX;
    [SerializeField] private bool isEnemyProjectile = false;
    [SerializeField] private float projectileRange = 10f;

    private Vector3 startPosition;

    private void Start()
    {
        startPosition = transform.position;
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
            if (particleOnHitPrefabVFX) Instantiate(particleOnHitPrefabVFX, transform.position, transform.rotation);
            Destroy(gameObject);
            return;
        }
        if (!other.isTrigger && (enemyHealth || slimeKing || guardian || indestructible || player))
        {
            if ((player && isEnemyProjectile) || ((enemyHealth || slimeKing || guardian) && !isEnemyProjectile)){
                if (player) player.TakeDamage(1, transform);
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
