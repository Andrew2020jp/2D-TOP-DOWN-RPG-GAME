using UnityEngine;

// Legacy component kept only so older scenes or prefabs never lose a script reference.
// The single hotbar in SkillCooldownUI manages its own fade and visibility.
[RequireComponent(typeof(CanvasGroup))]
public class InventoryFade : MonoBehaviour
{
    [SerializeField] private float fadedAlpha = 0.05f;
    [SerializeField] private float fadeSpeed = 5f;
    [SerializeField] private float bufferZone = 30f;

    private void Awake()
    {
        var group = GetComponent<CanvasGroup>();
        if (group)
        {
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
        }
        enabled = false;
    }

    public void SetPlayer(Transform newPlayer) { }
}
