using UnityEngine;

namespace Cinderport
{
    internal static class HarborEncounterSafety
    {
        static readonly Collider2D[] Hits = new Collider2D[64];

        internal static bool EnemiesNearby(Vector2 at, float radius)
        {
            int count = Physics2D.OverlapCircleNonAlloc(at, radius, Hits);
            for (int i = 0; i < count; i++)
            {
                var hit = Hits[i];
                if (HarborCompanionCombat.IsValidHostile(ArmoryStrike.Target(hit))) return true;

                var enemy = hit ? hit.GetComponentInParent<EnemyAI>() : null;
                if (enemy && enemy.isActiveAndEnabled && !enemy.GetComponent<EnemyHealth>()) return true;
            }
            return false;
        }

        internal static bool InCombat(Vector2 at)
        {
            var game = HarborGame.Instance;
            var inland = game ? game.ActiveInlandBoss as InlandBoss : null;
            return game && (game.InArena ||
                inland && !inland.IsDefeated ||
                game.World && game.World.FightingGuardian ||
                HarborCampWorld.RecentlyHurt || ActiveWeapon.Instance && ActiveWeapon.Instance.RecentlyAttacked ||
                EnemiesNearby(at, 6f));
        }
    }
}
