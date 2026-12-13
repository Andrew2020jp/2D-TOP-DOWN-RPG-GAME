using System;

namespace Cinderport
{
    // Stable, explicit quest stages keep dialogue, gate access and rewards in sync.
    [Serializable]
    public sealed class HarborProgress
    {
        public const int Commission = 0, Kiln = 1, Shrine = 2, Collect = 3, Complete = 4;
        public const int MaxRank = 3;
        public int stage;
        public int forgeRank;

        public int Price => 10 + forgeRank * 10;
        public int AttackBonus => forgeRank + (stage == Complete ? 1 : 0);
        public bool CanEnter(int index) =>
            (index == 0 || index == 1) && (stage == index + Kiln || stage == Complete);

        public bool Valid => stage >= Commission && stage <= Complete &&
                             forgeRank >= 0 && forgeRank <= MaxRank;

        public int TalkToCaptain()
        {
            if (stage == Commission) { stage = Kiln; return 10; }
            if (stage == Collect) { stage = Complete; return 30; }
            return 0;
        }

        public int Defeat(int index)
        {
            if (!CanEnter(index) || stage == Complete) return 0;
            stage++;
            return index == 0 ? 20 : 30;
        }

        public bool TryForge(int gold, out int cost)
        {
            cost = 0;
            if (forgeRank >= MaxRank || gold < Price) return false;
            cost = Price;
            forgeRank++;
            return true;
        }
    }
}
