using UnityEngine;

public class Destructible : MonoBehaviour
{
    [SerializeField] private GameObject destroyVFX;
    private bool broken;

#if CINDERPORT_DESKTOP_PREVIEW
    // The baked demo predates the chest flag and uses a double-size collider.
    private bool treasureChest;
    private void Awake()
    {
        treasureChest = name == "Treasure box" || name.StartsWith("Treasure box (", System.StringComparison.Ordinal);
        if (!treasureChest) return;
        // Match the project prefab. The lid must not hide the player's face.
        if (TryGetComponent<SpriteRenderer>(out var lid)) lid.sortingOrder = -1;
        if (TryGetComponent<CapsuleCollider2D>(out var body))
        {
            body.offset = new Vector2(0, -.1f);
            body.size = new Vector2(.94f, .74f);
        }
    }
#else
    [SerializeField] private bool treasureChest;
#endif
    internal bool IsChest => treasureChest;

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Keep enemy shots from looting chests before the player arrives.
        if (other.TryGetComponent<DamageSource>(out _) ||
            (!treasureChest && other.TryGetComponent<Projectile>(out _))) Break();
    }

    internal void Break()
    {
        // Destroy is deferred, so simultaneous contacts can reach the same box.
        if (broken) return;
        broken = true;
        if (TryGetComponent<PickUpSpawner>(out var loot)) loot.DropItems();
        if (destroyVFX) Instantiate(destroyVFX, transform.position, Quaternion.identity);
        Destroy(gameObject);
    }
}
