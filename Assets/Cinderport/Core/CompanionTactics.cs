namespace Cinderport
{
    // Different deliveries of the same six skills share their rank and cooldown.
    internal enum CompanionMove
    {
        None, ShieldDrive, ShieldLift, GroundSlam,
        StarShot, VaultShot, Moonfrost,
        Mend, BellSweep, BellEcho
    }

    internal static class CompanionTactics
    {
        internal static bool Secondary(CompanionMove move) => move is CompanionMove.GroundSlam
            or CompanionMove.Moonfrost or CompanionMove.BellSweep or CompanionMove.BellEcho;

        internal static float Radius(int id, bool relic) =>
            id == HarborCompanions.Aria ? (relic ? 3.05f : 2.25f) : (relic ? 2.95f : 2.2f);

        internal static float Windup(int id, CompanionMove move) => move switch
        {
            CompanionMove.GroundSlam => .26f,
            CompanionMove.Moonfrost => .24f,
            _ => HarborCompanions.Combat[id].windup
        };

        // Remember completed primary attacks only. A canceled windup or an
        // intervening area attack should not make the next strike look identical.
        internal static CompanionMove Shield(float distance, float radius, bool primary, bool secondary,
            bool crowded, bool guarding, CompanionMove last)
        {
            if (secondary && distance <= radius && (crowded || !primary))
                return CompanionMove.GroundSlam;
            if (!primary || distance > HarborCompanions.Combat[HarborCompanions.Kael].engageRange)
                return CompanionMove.None;
            return guarding || distance < .92f || last == CompanionMove.ShieldDrive
                ? CompanionMove.ShieldLift : CompanionMove.ShieldDrive;
        }

        internal static CompanionMove Staff(float distance, bool primary, bool secondary,
            bool clustered, CompanionMove last)
        {
            if (secondary && (clustered || !primary)) return CompanionMove.Moonfrost;
            if (!primary) return CompanionMove.None;
            return distance < 2.25f || last == CompanionMove.StarShot
                ? CompanionMove.VaultShot : CompanionMove.StarShot;
        }

        internal static CompanionMove Bell(bool wounded, float healIn, bool critical, bool ready,
            float distance, float radius)
        {
            if (wounded && healIn <= 0) return CompanionMove.Mend;
            if (!ready || critical && healIn < .6f ||
                distance > HarborCompanions.Combat[HarborCompanions.Aria].detectRange)
                return CompanionMove.None;
            return distance <= radius ? CompanionMove.BellSweep : CompanionMove.BellEcho;
        }
    }
}
