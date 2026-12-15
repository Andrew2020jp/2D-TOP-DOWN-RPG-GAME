using UnityEngine;

namespace Cinderport
{
    // A scene has four independently editable floors, or one guardian room.
    public sealed class TrialStage : MonoBehaviour
    {
        [Range(0,11)] public int floor;
        public bool arena;
        public Transform arrival;
        public Transform[] sites;
        public Transform patrols;
        public SpriteRenderer guardian;

        public static string SceneName(int floor,bool arena) =>
            (arena ? HarborDepths.Bosses : HarborDepths.Names)[floor/4];

        void Awake()
        {
            // The editor displays every floor side by side. Never briefly overlap the port.
            gameObject.SetActive(false);
        }
    }
}
