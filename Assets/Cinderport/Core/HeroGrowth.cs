using System;

namespace Cinderport
{
    // XP is spent only when a stat is confirmed. The level is derived from
    // committed ranks so a save can never contain unspent or duplicate levels.
    [Serializable]
    public sealed class HeroGrowth
    {
        public enum Stat { Health, Stamina, Magic, Attack, Defense, Focus }
        public const int RankLimit = 6;
        public const int StatCount = 6;
        // Impact is the incoming PvE hit after field/boss scaling, before armor.
        public static int GuardDrain(int impact) => impact<=0 ? 0 : 24+8*Math.Min(impact-1,5);
        public const int LightningCost = 12, ShieldCost = 15;
        public int experience;
        public int[] ranks = new int[StatCount];

        public int Level
        {
            get
            {
                int level = 1;
                foreach (int rank in ranks) level += rank;
                return level;
            }
        }

        public bool Maxed => Level == 1 + RankLimit * StatCount;
        public bool AtCap(int maxLevel, int maxRank) => Level >= maxLevel || Maxed || AllStatsAt(maxRank);
        public int Price => 40 + (Level - 1) * 9;
        public bool Ready => !Maxed && experience >= Price;
        public bool ReadyFor(int maxLevel, int maxRank) => !AtCap(maxLevel, maxRank) && experience >= Price;

        bool AllStatsAt(int maxRank)
        {
            for (int i = 0; i < StatCount; i++)
                if (ranks[i] < maxRank && ranks[i] < RankLimit) return false;
            return true;
        }
        public int HealthBonus => 2 * Rank(Stat.Health);
        public const int StartStamina = 100, StaminaPerRank = 15, MaxBaseStamina = 175;
        public int StaminaBonus => Rank(Stat.Stamina) * StaminaPerRank;
        public int MaxMana => 30 + 10 * Rank(Stat.Magic);
        public float Regen => 3f + .5f * Rank(Stat.Magic);
        public int AttackBonus => Rank(Stat.Attack);
        public int GuardPercent => 6 * Rank(Stat.Defense);
        public int HastePercent => 6 * Rank(Stat.Focus);
        public float CooldownScale => (100 - HastePercent) / 100f;

        public bool Valid
        {
            get
            {
                if (experience < 0 || ranks == null || ranks.Length != StatCount) return false;
                foreach (int rank in ranks)
                    if (rank < 0 || rank > RankLimit) return false;
                return true;
            }
        }

        public HeroGrowth Copy() => new HeroGrowth { experience = experience, ranks = (int[])ranks.Clone() };
        public int Rank(Stat stat) => ranks[(int)stat];

        public int Earn(int amount)
        {
            if (Maxed || amount <= 0) return 0;
            int gain = Math.Min(amount, int.MaxValue - experience);
            experience += gain;
            return gain;
        }

        internal int RepairCompass() => Earn(Level == 1 ? Math.Max(12, Price - experience) : 12);

        public bool Train(Stat stat) => Train(stat, 1 + RankLimit * StatCount, RankLimit);

        public bool Train(Stat stat, int maxLevel, int maxRank)
        {
            int cap = Math.Min(RankLimit, Math.Max(0, maxRank));
            if ((uint)stat >= StatCount || Level >= maxLevel || !Ready || Rank(stat) >= cap) return false;
            experience -= Price;
            ranks[(int)stat]++;
            return true;
        }

        // Original attacks often deal just 1 HP. Carry fractional protection
        // forward in whole percentages so even the first rank has an effect.
        public int Mitigate(int incoming, ref int credit)
        {
            if (incoming <= 0) return 0;
            long saved = (long)incoming * GuardPercent + credit;
            credit = (int)(saved % 100);
            return incoming - (int)(saved / 100);
        }
    }
}
