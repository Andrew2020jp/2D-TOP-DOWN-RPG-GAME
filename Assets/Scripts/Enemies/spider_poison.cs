using UnityEngine;

public class PoisonProjectile : MonoBehaviour
{
    public float speed = 10f;
    public float lifetime = 3f;
    public int damage = 1;

    // Spider Den has a copy of this component on the spider boss body itself. There it would
    // push the boss sideways every frame, delete the boss after `lifetime` seconds and remove
    // it when it touched the player. On anything that is an enemy it stays inert.
    private bool onEnemyBody;

    void Awake()
    {
        onEnemyBody = GetComponent<SpiderBossAI>() != null || GetComponent<EnemyHealth>() != null;
        if (onEnemyBody) enabled = false;
    }

    void Start()
    {
        if (onEnemyBody) return;
        Destroy(gameObject, lifetime);
    }

    void Update()
    {
        if (onEnemyBody) return;
        // Moves the projectile in its "forward" direction (Right in 2D)
        transform.Translate(Vector2.right * speed * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Physics messages still arrive on a disabled component.
        if (onEnemyBody) return;
        if (other.isTrigger) return;
        Cinderport.HarborParty.Trigger(other, damage);
        PlayerHealth hero = other.GetComponentInParent<PlayerHealth>();
        if (hero != null || other.CompareTag("Player"))
        {
            // Goes through the hero's roll, guard and perfect-guard rules like any other hit.
            if (hero != null) hero.TakeDamage(damage, transform);
            Destroy(gameObject);
        }
    }
}
