using UnityEngine;

namespace Cinderport
{
    // Keep dialogue, quest progress and the guest book tied to the character,
    // even when the scene object is renamed or moved.
    [DisallowMultipleComponent, RequireComponent(typeof(SpriteRenderer))]
    public sealed class HarborResident : MonoBehaviour
    {
        [SerializeField] int residentId;
        public int Id => residentId;
        public string Character => HarborPeople.All[residentId].name;
        public string Role => HarborPeople.All[residentId].role;
        public bool Valid => (uint)residentId < HarborPeople.All.Length;

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            if (!Valid) return;
            UnityEditor.Handles.Label(transform.position + Vector3.up * 1.65f, Character + "  /  " + Role);
        }
#endif
    }
}
