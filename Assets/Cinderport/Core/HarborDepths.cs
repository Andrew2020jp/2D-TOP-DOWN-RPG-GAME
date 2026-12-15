using System;
using System.Collections.Generic;

namespace Cinderport
{
    public sealed partial class HarborProgress
    {
        public int depthWins, depthCaches, playedSeconds;
        public long depthSeals;
        internal void SoloXp(int id, int amount)
        {
            if (!Recruited(id) || amount <= 0) return;
            int xp = CompanionXp(id);
            xp += Math.Min(amount, int.MaxValue - xp);
            if (id == 0) kaelXp = xp;
            else if (id == 1) lunaXp = xp;
            else ariaXp = xp;
        }
        public bool WonDepth(int id) => (uint)id<3 && (depthWins & 1<<id)!=0;
        public int Seals(int floor) => (uint)floor<12 ? (int)(depthSeals>>(3*floor))&7 : 0;
        public bool DepthOpen(int floor) => (uint)floor<12 && Recruited(floor/4) &&
            (floor%4==0 || Seals(floor-1)==7);
        public bool ClaimSeal(int floor,int seal)
        {
            if(!DepthOpen(floor) || (uint)seal>=3 || (Seals(floor)&1<<seal)!=0) return false;
            depthSeals|=1L<<(3*floor+seal);
            return true;
        }
        public bool ClaimDepthCache(int floor)
        {
            if(!DepthOpen(floor) || (depthCaches&1<<floor)!=0) return false;
            depthCaches|=1<<floor;
            return true;
        }
        public bool FinishDepth(int id)
        {
            if((uint)id>=3 || WonDepth(id) || Seals(id*4+3)!=7) return false;
            depthWins|=1<<id;
            AddCompanionBond(id,20);
            return true;
        }
        public bool ValidDepths
        {
            get
            {
                if(playedSeconds<0 || (ulong)depthSeals>=1UL<<36 || (uint)depthWins>=8 || (uint)depthCaches>=4096) return false;
                for(int f=0;f<12;f++)
                {
                    if(!DepthOpen(f) && (Seals(f)!=0 || (depthCaches&1<<f)!=0)) return false;
                    if(f%4==3 && WonDepth(f/4) && Seals(f)!=7) return false;
                }
                return true;
            }
        }
    }

    // A spanning tree guarantees a route to every landmark. Extra passages link distant branches.
    internal sealed class HarborDepths
    {
        internal static readonly string[] Gear={"Pilot’s Knot","Meridian Lens","Rainbell Charm"};
        internal static readonly string[] Memories={
            "The ferry came back empty. Under the last bench, a child had scratched a tally of twelve.",
            "Eleven life belts. The captain gave his own to the smallest passenger.",
            "His log is dry. He wrapped it in his coat and tied it to the bell rope.",
            "Eleven voices answer. I ring a twelfth time for the man who stayed behind.",
            "My teacher marked an empty patch of sky. I thought her hand had slipped.",
            "The stars move together. Something between the lens and the sky is swallowing their light.",
            "I turn the lens around. Every missing star is caught in its silver backing.",
            "The last star is a guide for ships in fog. I have to let it go, even if my chart stays blank.",
            "The evening rain brought three patients to my door. Each had a thorn under the tongue.",
            "The orchard smells of medicine. Someone has been boiling the wrong leaves.",
            "Under the brambles a white hart is calling. Its collar is caught in the roots.",
            "Each time the hart struggles the thorns tighten. I put down the shears and ring my bell."
        };
        internal static readonly string[] Names={"Keelgrave","Starfall Vault","Thornheart"};
        internal static readonly string[] Bosses={"Drowned Captain","Star Eater","Thorn Matron"};
        internal static readonly string[] Floors={"Pilgrim Wharf","The Bilge","Salvage Yard","Last Crossing",
            "Lens Hall","Twilight Orrery","Broken Zenith","The Far Sky",
            "Seed Store","Hollow Orchard","Briar Choir","White Hart Grove"};
        internal static readonly string[] Clues={
            "A lost pilot rang twice for help. The bell echoed each strike once. How many sounds reached the shore?",
            "The captain saved the log before his gold. Salt erased every word except the first letter of each line. What spells the route?",
            "A wreck points east. Its shadow stretches west across the reef. What rose behind the bow?",
            "Every name in the book is crossed out except one. The captain let everyone else take the lifeboat. Who stayed?",
            "Luna holds a lens to three stars. Two vanish behind a roof. How many stars remain in the sky?",
            "A brass moon makes half a turn at noon and another half at midnight. Where does it point after a day?",
            "The Star Eater swallows the brightest point first. How can the keeper guide it away from the town?",
            "A second sky shivers underfoot. Ripples cross the moon when you drop a stone. Where is the missing star?",
            "Aria planted a seed in each of three beds. Only one bed was watered. Which page holds the first green shoot?",
            "The orchard fell silent when the bees left. Which visitor can carry pollen between two distant trees?",
            "The bells ring high, low, low, then repeat. Which note comes after the sixth?",
            "An iron collar bites into the hart. The vines are trying to pry it loose. Which should we break?"};
        internal static readonly string[] Answers={"Four","The initials","The sun","The captain","Three","Where it began","Light a hill beacon","In the water","The damp page","A bee","High","The collar"};
        internal static readonly string[] Other={"Two","The last words","The tide","The passengers","One","Opposite","Light every street","Above the roof","The dry page","A root","Low","The vines"};
        internal readonly int width,height;
        internal readonly bool[] path;
        // Entry, riddle, echo, sentry, cache, stairs.
        internal readonly int[] sites=new int[6];
        internal HarborDepths(int floor)
        {
            width=21+4*(floor%4); height=15+2*(floor%4);
            path=new bool[width*height];
            var rng=new Random(7129+floor*197);
            var stack=new Stack<int>();
            int start=sites[0]=width+1;
            path[start]=true; stack.Push(start);
            int[] dirs={1,-1,width,-width};
            var options=new int[4];
            while(stack.Count>0)
            {
                int at=stack.Peek(),n=0;
                foreach(int d in dirs)
                {
                    int b=at+d*2;
                    if(b>width && b<path.Length-width && Math.Abs(b%width-at%width)<=2 && !path[b]) options[n++]=d;
                }
                if(n==0){stack.Pop();continue;}
                int dir=options[rng.Next(n)];
                path[at+dir]=path[at+2*dir]=true;
                stack.Push(at+2*dir);
            }
            for(int y=1;y<height-1;y++)
                for(int x=1;x<width-1;x++)
                    if(((x+y)&1)==1 && rng.Next(10)==0) path[y*width+x]=true;
            // Choose well-spaced sites by walking distance, not straight-line distance.
            int[] distance=new int[path.Length];
            for(int i=0;i<distance.Length;i++) distance[i]=int.MaxValue;
            int[] order={5,1,2,3,4};
            foreach(int site in order)
            {
                var queue=new Queue<int>();
                distance[start]=0;queue.Enqueue(start);
                while(queue.Count>0)
                {
                    int a=queue.Dequeue();
                    foreach(int d in dirs)
                        if(path[a+d] && distance[a]+1<distance[a+d])
                        { distance[a+d]=distance[a]+1;queue.Enqueue(a+d); }
                }
                int best=0;
                for(int i=0;i<path.Length;i++)
                    if(path[i] && distance[i]>best){best=distance[i];start=i;}
                sites[site]=start;
            }
        }
    }
}
