using System;

namespace Cinderport
{
    internal enum KnightMove { Rush, Return, Sweep, Feint, Plunge, Moonfall, Rise, Waves, Flank }

    // Shuffle whole phrases. Both waves occupy one beat, and a return cut
    // always follows its outward rush. Each duel owns its random stream.
    internal sealed class KnightCombo
    {
        readonly Random random;
        readonly KnightMove[] moves = new KnightMove[8];
        readonly KnightMove[] blocks = new KnightMove[5];
        bool lastFlank;
        internal int Count { get; private set; }
        internal KnightMove this[int beat] => moves[beat];

        internal KnightCombo(int seed)
        {
            random = new Random(seed);
            moves[0] = moves[1] = KnightMove.Rush;
            moves[2] = KnightMove.Feint;
            Count = 3;
        }

        internal void Roll(bool moonlit, bool frenzy, bool desperate, bool opening = false)
        {
            // Each phase shows its signature move first. Subsequent chains
            // change their opener so repeatedly counting beats won't work.
            var previous = moves[0];
            int n = 0;
            if (moonlit)
            {
                blocks[n++] = KnightMove.Waves;
                blocks[n++] = random.Next(2)==0 ? KnightMove.Moonfall : KnightMove.Feint;
                if (frenzy) blocks[n++] = KnightMove.Rise;
                if (desperate) blocks[n++] = KnightMove.Rush;
            }
            else
            {
                blocks[n++] = KnightMove.Rush;
                blocks[n++] = random.Next(2)==0 ? KnightMove.Sweep : KnightMove.Feint;
            }
            // Alternate aerial and ground approaches. At 20% health the
            // added rising cut already comes after a flanking step.
            lastFlank = moonlit && !frenzy && (opening || !lastFlank);
            blocks[n++] = lastFlank ? KnightMove.Flank : KnightMove.Plunge;
            for (int i=n-1; i>0; i--)
            {
                int j = random.Next(i+1);
                (blocks[i],blocks[j]) = (blocks[j],blocks[i]);
            }
            if (opening && moonlit)
            {
                int start = Array.IndexOf(blocks, desperate ? KnightMove.Rush : KnightMove.Waves, 0, n);
                (blocks[0],blocks[start]) = (blocks[start],blocks[0]);
            }
            else if (blocks[0]==previous)
            {
                int j = random.Next(1,n);
                (blocks[0],blocks[j]) = (blocks[j],blocks[0]);
            }
            Count = 0;
            for (int i=0; i<n; i++)
            {
                var move = blocks[i];
                moves[Count++] = move;
                if (move==KnightMove.Waves) moves[Count++] = KnightMove.Rush;
                if (moonlit && (move==KnightMove.Waves || move==KnightMove.Rush))
                    moves[Count++] = KnightMove.Return;
            }
        }
    }
}
