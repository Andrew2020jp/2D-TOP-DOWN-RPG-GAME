using UnityEngine;

public class TeleporterTp : MonoBehaviour
{
    [SerializeField] private Transform[] teleportDestinations;

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Unity can deliver a trigger to a disabled behaviour. Decorative pads
        // and empty legacy prefabs must never move or heal the traveler.
        if (!isActiveAndEnabled || teleportDestinations == null || teleportDestinations.Length == 0 ||
            !other.CompareTag("Player") || Cinderport.HarborGame.Blocked) return;
        var chosen = teleportDestinations[Random.Range(0, teleportDestinations.Length)];
        if (!chosen) return;
        Cinderport.HarborGame.RestoreStatus(true);
        if (Cinderport.HarborGame.Instance)
            Cinderport.HarborGame.Instance.Position(chosen.position);
        else
            other.transform.position = chosen.position;
    }
}
