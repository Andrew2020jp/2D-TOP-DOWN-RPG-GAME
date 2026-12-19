using UnityEngine;

namespace Cinderport
{
    // Direct references to the existing L01 and L03 sprite sheets. Playing
    // the legacy Attack clip would also fire its projectile animation events.
    public sealed class FieldAttacks : ScriptableObject
    {
        public Sprite[] hop;
        public Sprite[] grape;
        static FieldAttacks saved;
        internal static FieldAttacks Load() => saved ? saved : saved=Resources.Load<FieldAttacks>("FieldAttacks");
    }
}
