using UnityEngine;

namespace Cinderport
{
    // Build pressure with the controlled character. Only the boss's own recovery
    // can become a break, so a primed meter never cancels a committed attack.
    internal sealed class BossGuard
    {
        internal const int Capacity = 6;
        internal int Pressure { get; private set; }
        internal bool Open => Time.time < expires;
        internal float Remaining => Mathf.Clamp01((expires - Time.time) / Window);
        const float Window = 1.6f;
        float expires, rebuildAt;

        internal static BossGuard For(Component target)
        {
            if (target is WayfarerEnemy room) return room.CounterOnly ? null : room.Guard;
            if (target is HarborBoss port) return port.Guard;
            if (target is EnemyHealth pool && pool.TryGetComponent<InlandBoss>(out var boss)) return boss.Guard;
            return null;
        }

        internal void Connect(HitKind kind)
        {
            int gain = HeroDefense.Instance && HeroDefense.Instance.Countering ? 3 :
                kind == HitKind.Slam || kind == HitKind.Critical ? 2 : 1;
            AddPressure(gain);
        }

        internal void AddPressure(int gain)
        {
            if (Open || Time.time < rebuildAt) return;
            Pressure = Mathf.Min(Capacity, Pressure + gain);
        }

        internal float Recovery(Component owner, float normal)
        {
            if (Pressure < Capacity || LastStand.Casting(owner)) return normal;
            Pressure = 0;
            expires = Time.time + Window;
            rebuildAt = expires;
            BossAccent.Break(owner.transform.position);
            return Mathf.Max(normal, Window + .15f);
        }

        internal void Close() => expires = 0;

        // Use the normal damage dispatcher once. Boss hit limits, phase floors,
        // invulnerability and first-win rewards are still authoritative.
        internal int Finish(Component target, int damage, float thrust, bool ranged = false)
        {
            Vector2 at = target.transform.position;
            int dealt = ArmoryStrike.Resolve(target, Mathf.Max(damage * 2, damage + 5), HitKind.Critical, thrust, null, ranged);
            if (dealt > 0)
            {
                Close();
                BossAccent.Finish(at);
            }
            return dealt;
        }
    }
}
