namespace Cinderport
{
    // Keep side jobs separate from the rescue. A job is paid only once, when
    // the player explicitly hands over the materials at the end of the visit.
    internal sealed class HarborErrand
    {
        internal readonly int citizen, wood, herbs, ore;
        internal readonly string title, cost, request, thanks;
        readonly int mark;

        HarborErrand(int bit,int who,int wood,int herbs,int ore,string name,string cost,string request,string thanks)
        {
            mark=1<<bit;
            citizen=who;
            this.wood=wood;
            this.herbs=herbs;
            this.ore=ore;
            title=name;
            this.cost=cost;
            this.request=request;
            this.thanks=thanks;
        }

        internal static readonly HarborErrand[] All={
            new HarborErrand(0,29,1,0,1,"A steady crane","1 wood + 1 ore",
                "A plank for the floor and a bit of ore for the hook. Can you spare both?",
                "Pull the rope now. Look at that barrel swing! I owe you a day's wages."),
            new HarborErrand(1,38,0,2,0,"The mint bed","2 herbs",
                "If you have two fresh herbs, I can grow a whole bed from the cuttings.",
                "See the little shoots? By spring, every boat on this coast will have a pot of mint."),
            new HarborErrand(2,40,2,0,0,"A quiet wheel","2 wood",
                "Two lengths of wood will replace the broken teeth on that wheel. Mind the splinters!",
                "Tick, tock. Tick, tock. I'd forgotten how lovely an ordinary noise can be."),
            new HarborErrand(3,42,0,0,2,"Red channel glass","2 ore",
                "Two chunks of ore will make a pair of red lamps. One for each side of the bridge.",
                "I left a bubble in each lamp. When the light hits it, you'll see two little stars.")
        };

        // Discovered in conversation. Keep these off the harbor checklist.
        internal static readonly HarborErrand[] Field = {
            new HarborErrand(4,4,0,2,0,"A hive in the rain","2 herbs",
                "The rain washed out my salve. Can you spare two herbs for the stings?",
                "Crush the leaves before mixing in honey. Your salve will keep all winter."),
            new HarborErrand(5,5,2,0,1,"The broken target","2 wood + 1 ore",
                "Our practice target blew down. Two planks and a piece of ore would put it right.",
                "The new target still stands. Come practice whenever you like.")
        };
        internal bool IsField => citizen == 4 || citizen == 5;
        internal string Reward => citizen == 4 ? "Heal learned" : citizen == 5 ? "Bow unlocked" : "";

        internal static HarborErrand For(int id)
        {
            foreach (var job in Field) if (job.citizen==id) return job;
            foreach (var job in All) if (job.citizen==id) return job;
            return null;
        }

        internal bool Done(HarborProgress p) => (p.favors & mark)!=0;
        internal bool Ready(HarborProgress p,SupplyPack bag) =>
            !Done(p) && p.Spare(bag,0)>=wood && p.Spare(bag,1)>=herbs && p.Spare(bag,2)>=ore;

        internal bool Deliver(HarborProgress p,SupplyPack bag)
        {
            if (!Ready(p,bag)) return false;
            bag.wood-=wood;
            bag.herbs-=herbs;
            bag.ore-=ore;
            p.favors|=mark;
            return true;
        }
    }
}
