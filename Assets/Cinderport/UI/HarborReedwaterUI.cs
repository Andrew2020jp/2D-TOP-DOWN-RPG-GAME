using UnityEngine;
using Kind=Cinderport.Frontier.Kind;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        internal void ReedwaterVisit(Frontier.Site site,int index)
        {
            var p=game.Progress;
            if(site.kind==Kind.NetKeeper)
            {
                string line=p.reedBells==15 ? "Hear that? Three notes for home. Even in fog, the little boats can find the channel now." :
                    p.reedBells==7 ? "That's my daughter's tune. She used to ring the little one first. Help me hang them on the nets again?" :
                    !p.FoundBell(0) ? "Fog took our three channel bells. The first was on a skiff that ran aground on the southwest beach." :
                    !p.FoundBell(1) ? "That low note carries for miles! Try the old watchtower next, on the east bank of the river up north." :
                    "One more note. The keeper took a bell to the east store, past the jelly and down the hill from the blue gate.";
                StoryBox("Ivo    /    Three bells in the fog",line,null,null,_=>{
                    Play();
                    if(!p.ReturnBells()) return;
                    HarborGame.AwardExperience(60);
                    game.Save();
                    Notify("Three bells in the fog    /    +4 Skill Dust    +60 XP");
                    PlayChime();
                },Play);
                return;
            }
            if(site.kind==Kind.Cook)
            {
                StoryBox("Pella    /    Fish kitchen","I save the oil for my tonic. Bring me a Silverfin and I'll fill a bottle for the road.    /    Silverfin: "+p.silverFish,
                    "Trade 1 Silverfin","Leave",leave=>{
                        Play();
                        if(leave) return;
                        if(p.silverFish<1) { Notify("Look for the floats by the river.");return; }
                        if(game.Bag.AddCapped(HarborMarket.Tonic,1)==0) { Notify("Your tonic pouch is full.");return; }
                        p.silverFish--;
                        game.Save();
                        Notify("Pella's kitchen    /    +1 River Tonic");
                    },Play);
                return;
            }
            if(p.FoundBell(site.id)) { Notify("The chest is empty.");return; }
            string note=site.id==0 ? "A brass bell is caught in a knot of wet rope. Someone carved a tiny fishing boat inside the rim." :
                site.id==1 ? "A bell wrapped in wool, still warm from the watch fire. The tag reads: Ring twice if the lights go out." :
                "A child's drawing shows three bells on a string. The smallest one lies under it, tied with a red ribbon.";
            StoryBox(site.name,note,null,null,_=>{
                Play();
                if(!p.SalvageBell(site.id)) return;
                game.World.OpenSalvage(index);
                int loot=game.Bag.AddMaterial(HarborArmory.Shard,1);
                game.Save();
                Notify((loot>0?"+1 Cinder Shard    /    ":"")+(p.reedBells==7 ? "Return to Ivo by the pier." : "Channel bell found. Speak to Ivo."));
                PlayChime();
            },Play);
        }
    }
}
