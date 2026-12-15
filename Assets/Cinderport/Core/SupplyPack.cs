using System;

namespace Cinderport
{
    // Field supplies, shop consumables, and the regrowth clock of every gathering node.
    // The clock lives in the pack so scene changes, saves and loads never reset it.
    // Kinds: 0 wood, 1 herbs, 2 ore, 3 tonics, 4 elixirs, 5 whetstones, 6 wards, 7 draughts.
    [Serializable]
    public sealed class SupplyPack
    {
        public const int Nodes = 31;
        public const int Kinds = 8;
        public const int Limit = 99;
        public const int TonicCap = 5, ElixirCap = 2, BuffCap = 2;
        public const float LongestRegrow = 600f;

        // Raw materials stack to 99; field consumables use Chapter 1 pouch caps.
        public static int CarryCap(int kind)
        {
            switch (kind)
            {
                case 3: return TonicCap;
                case 4: return ElixirCap;
                case 5:
                case 6:
                case 7: return BuffCap;
                default: return Limit;
            }
        }
        const int AllNodes = int.MaxValue >> (31 - Nodes);

        public int[] forgeStock = new int[HarborArmory.MaterialCount];
        public int quickDrink; // Zero keeps the original tonic-first automatic selection.
        public int AutoDrink => tonics > 0 || elixirs == 0 ? HarborMarket.Tonic : HarborMarket.Elixir;
        public int DrinkItem => quickDrink != 0 ? quickDrink : AutoDrink;
        public int quickBuff; // zero-based offset from Whetstone
        public int BuffItem => HarborMarket.Whetstone + quickBuff;

        // Start at the bottle currently shown, including when Armory is on Automatic.
        // Returning the current kind leaves Automatic intact if no other bottle is carried.
        public int NextDrink => NextCarried(DrinkItem, HarborMarket.Tonic, HarborMarket.Elixir);
        public int NextBuff => NextCarried(BuffItem, HarborMarket.Whetstone, HarborMarket.Draught);

        int NextCarried(int current, int first, int last)
        {
            int candidate = current;
            for (int i = first; i < last; i++)
            {
                candidate = candidate == last ? first : candidate + 1;
                if (Count(candidate) > 0) return candidate;
            }
            return current;
        }

        public int AddMaterial(int id, int count)
        {
            if ((uint)id >= HarborArmory.Materials.Length || count <= 0) return 0;
            int added = Math.Min(count, Limit - forgeStock[id]);
            forgeStock[id] += added;
            return added;
        }

        public int wood, herbs, ore, tonics;
        public int elixirs, whetstones, wards, draughts;
        // Seconds left until node i can be gathered again. Zero means ready.
        public float[] regrow = new float[Nodes];
        // Bit i is set once node i has been gathered. Only the first gather pays XP.
        public int gathered;

        public int Count(int kind)
        {
            switch (kind)
            {
                case 0: return wood;
                case 1: return herbs;
                case 2: return ore;
                case 3: return tonics;
                case 4: return elixirs;
                case 5: return whetstones;
                case 6: return wards;
                case 7: return draughts;
                default: return 0;
            }
        }

        // Returns how many were actually added (the pack holds at most Limit of each kind).
        internal int Add(int kind, int amount)
        {
            if ((uint)kind >= Kinds || amount <= 0) return 0;
            int have = Count(kind);
            int gain = Math.Min(amount, Limit - have);
            if (gain <= 0) return 0;
            Set(kind, have + gain);
            return gain;
        }

        internal bool Take(int kind, int amount = 1)
        {
            if ((uint)kind >= Kinds || amount <= 0 || Count(kind) < amount) return false;
            Set(kind, Count(kind) - amount);
            return true;
        }

        internal bool Full(int kind) => Count(kind) >= Limit;
        internal bool FullForCarry(int kind) => Count(kind) >= CarryCap(kind);

        internal int AddCapped(int kind, int amount)
        {
            if ((uint)kind >= Kinds || amount <= 0) return 0;
            int have = Count(kind);
            int gain = Math.Min(amount, Math.Max(0, CarryCap(kind) - have));
            if (gain <= 0) return 0;
            Set(kind, have + gain);
            return gain;
        }

        void Set(int kind, int value)
        {
            switch (kind)
            {
                case 0: wood = value; break;
                case 1: herbs = value; break;
                case 2: ore = value; break;
                case 3: tonics = value; break;
                case 4: elixirs = value; break;
                case 5: whetstones = value; break;
                case 6: wards = value; break;
                case 7: draughts = value; break;
            }
        }

        public SupplyPack Copy()
        {
            Ensure();
            return new SupplyPack
            {
                forgeStock = (int[])forgeStock.Clone(), quickBuff = quickBuff, quickDrink = quickDrink,
                wood = wood, herbs = herbs, ore = ore, tonics = tonics,
                elixirs = elixirs, whetstones = whetstones, wards = wards, draughts = draughts,
                regrow = (float[])regrow.Clone(), gathered = gathered
            };
        }

        public bool Valid
        {
            get
            {
                if (quickDrink != 0 && quickDrink != HarborMarket.Tonic && quickDrink != HarborMarket.Elixir) return false;
                if (forgeStock == null || forgeStock.Length != HarborArmory.MaterialCount || (uint)quickBuff > 2) return false;
                foreach (int value in forgeStock) if ((uint)value > Limit) return false;
                if (wood < 0 || herbs < 0 || ore < 0 || tonics < 0 ||
                    elixirs < 0 || whetstones < 0 || wards < 0 || draughts < 0) return false;
                if (wood > Limit || herbs > Limit || ore > Limit || tonics > Limit ||
                    elixirs > Limit || whetstones > Limit || wards > Limit || draughts > Limit) return false;
                if (regrow == null || regrow.Length != Nodes) return false;
                if ((gathered & ~AllNodes) != 0) return false;
                foreach (float t in regrow)
                    if (float.IsNaN(t) || t < 0 || t > LongestRegrow) return false;
                return true;
            }
        }

        public void Tick(float delta)
        {
            if (!(delta > 0) || float.IsInfinity(delta)) return;
            Ensure();
            for (int i = 0; i < Nodes; i++)
                if (regrow[i] > 0) regrow[i] = Math.Max(0, regrow[i] - delta);
        }

        internal bool Ready(int node)
        {
            if ((uint)node >= Nodes) return false;
            Ensure();
            return regrow[node] <= 0;
        }

        internal float Left(int node)
        {
            if ((uint)node >= Nodes) return 0;
            Ensure();
            return regrow[node];
        }

        internal void Deplete(int node, float seconds)
        {
            if ((uint)node >= Nodes) return;
            Ensure();
            regrow[node] = Math.Min(LongestRegrow, Math.Max(0, seconds));
        }

        // True only the first time a node is gathered.
        internal bool FirstGather(int node)
        {
            if ((uint)node >= Nodes) return false;
            int bit = 1 << node;
            if ((gathered & bit) != 0) return false;
            gathered |= bit;
            return true;
        }

        // Older or hand-edited saves may lack the clock. Keep counts, start nodes ready.
        void Ensure()
        {
            if (regrow != null && regrow.Length == Nodes) return;
            var fixedClock = new float[Nodes];
            if (regrow != null) Array.Copy(regrow, fixedClock, Math.Min(regrow.Length, Nodes));
            regrow = fixedClock;
        }
    }
}
