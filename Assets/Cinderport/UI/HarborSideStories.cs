using System;
using System.Collections.Generic;
using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        // Each ending has a new beat after the last line of dialogue. A lesson
        // remembers the decision already on the save, including on replay.
        readonly struct Ending
        {
            readonly string picture, first, second;
            internal Ending(string art,string line,string other=null)
            {
                picture=art; first=line; second=other;
            }
            internal Shot Scene(string heading,bool alternate=false) =>
                new Shot(picture,heading,alternate && second!=null ? second : first,Signal.Chime);
        }

        static readonly Ending[] TaleEndings={
            new Ending("TaleThread","I'm halfway through telling Finn how I found him when I see the end of the bell rope. A clean cut."),
            new Ending("TaleSupper","Nila washes two bowls. Finn washes the third. They argue over who gets to dry it."),
            new Ending("TaleReefBell","I put my ear to the silent bell. Somewhere beyond the reef, three knocks come back."),
            new Ending("TaleRiver","One drop from the hold, one from the bay. Only the bay leaves a ring of salt."),
            new Ending("TaleWake","Ivo turns the little drawing toward the morning light. The two lighthouses line up."),
            new Ending("TaleGullPost","The gull holds out one leg. Ivo takes the letter. Out comes the other leg, asking for a fish."),
            new Ending("TaleNest","I take my hand off the latch. Three little noses twitch in the cold air. The roots can stay."),
            new Ending("TaleGlass","The first snowflake melts on a silver nose. The second disappears in a sneeze."),
            new Ending("TalePeaks","Rue traces three peaks on the crate. For an instant I can see the mountains through the glass."),
            new Ending("TaleSeven","Lumi counts the little lights again. Even the shadow of her hand skips over the middle one."),
            new Ending("TaleMeridian","The last beam goes straight through the wall. I follow it out across the water until the sky runs out."),
            new Ending("TaleInk","I start to copy the letter. The loop of my first stroke fits the old ink exactly."),
            new Ending("TaleWire","A spark races along the pipe. Two little ears pop up at the far end, still chewing a carrot.",
                "The lunch tin makes a fine drum. A tiny paw taps twice and a spark jumps the length of the wire."),
            new Ending("TaleSky","Each little sun catches a flash of blue as the swallow banks away from the window.",
                "The painted flock holds still. The real one sweeps up over the roof, safe at last."),
            new Ending("TaleLoaf","Nell cuts the first slice for her father. He saves the heel for tomorrow's starter.",
                "Every guest brought an ember. Nell needs both hands to carry her father's slice."),
            new Ending("TaleFrost","One small paw fits the print. A larger one steps down beside it. The glass frosts over.",
                "The cub drops the tuft. She has found a much warmer patch of fur to bury her nose in."),
            new Ending("TaleSail","The wind turns. Penn closes his eyes and steers the whole inn through the reef.",
                "Far out at the reef the little warning sings. Penn's hand makes a small, sure turn toward home."),
            new Ending("TaleSteps","We leave a little space for Gran. On the third turn I could swear another heel taps the floor.",
                "A hand catches mine on the third turn. Kit has even got the fiddler dancing."),
            new Ending("TaleWish","One light above the harbor. One bright mark on the boy's map. Two chairs pulled up for breakfast.",
                "The boy tucks his borrowed star away. From the quay a familiar hand waves good morning."),
            new Ending("TaleDawn","A hundred mornings went by while Sia worked. This one waits for her in the palm of her hand.",
                "The glow goes quietly from bed to bed. Sia holds out her hand and dawn settles there too.")
        };

        static Shot[] TalePicture(int id,HarborProgress progress)
        {
            var title=HarborTales.All[id].title;
            return new[]{TaleEndings[id].Scene("STORIES   /   "+title.ToUpperInvariant(),progress.SecondChoice(id))};
        }

        static Shot[] ErrandPicture(HarborErrand job)
        {
            var ending=job.citizen switch {
                29 => new Ending("FavorCrane","Tarn trusts the hook with a full barrel. I trust it with an empty one first."),
                38 => new Ending("FavorMint","Fern pinches off a sprig for the ferry. Even the sail smells of mint now."),
                40 => new Ending("FavorWheel","Oat closes his eyes. Two new wooden teeth and the mill is keeping time again."),
                42 => new Ending("FavorChannel","Two red lamps above the channel. Two tiny stars inside the glass. Rusk lets me find them myself."),
                4 => new Ending("FavorHoney","Ada shows me how to crush a leaf into honey. By the time the rain stops, the sting has faded."),
                5 => new Ending("FavorTarget","Bryn steps aside. My first arrow misses. The second catches the very edge of the straw."),
                _ => throw new ArgumentOutOfRangeException(nameof(job))
            };
            return new[]{ending.Scene(HarborPeople.Name(job.citizen).ToUpperInvariant()+"   /   "+job.title.ToUpperInvariant())};
        }

        // Keep each voyage memory and its reveal rule together. The voyage
        // and side-story galleries never invoke a quest or payment callback.
        static IEnumerable<(bool seen,Shot shot)> VoyagePages(HarborProgress p)
        {
            yield return (p.watchCalled,WatchCall[0]);
            yield return (p.watchSailed,CastOff);
            for(int i=0;i<WatchClueShots.Length;i++)
                yield return (p.watchSailed && (p.oceanFinds & 1<<i)!=0,WatchClueShots[i]);
            yield return (p.atollLanded,ShoreLeave[0]);
            yield return (p.pilotMet,Pilot[0]);
            yield return (p.PoolOpen || p.bellmawFreed,SlackWater[0]);
            yield return (p.watchAwake,FirstToll[0]);
            yield return (p.bellmawFreed,HomeTide[0]);
            yield return (p.pennantRaised,FlagScene[0]);
        }

        static IEnumerable<HarborErrand> Favors()
        {
            foreach(var job in HarborErrand.All) yield return job;
            foreach(var job in HarborErrand.Field) yield return job;
        }

        void SideMemories(Action close,bool stories=false,int selected=0)
        {
            Begin(Page.People,close);
            var p=game.Progress;
            var frame=Frame(root,0,0,1180,630);
            Label(frame,stories ? "Side stories" : "The last voyage and favors",0,259,924,50,31,Gold,TextAnchor.MiddleCenter,true);
            void PageAt(float x,float y,int width,bool seen,string title,Shot[] picture)
            {
                if(!seen)
                {
                    Panel(frame,x,y,width,48,Ink);
                    Label(frame,"Not yet seen",x,y,width,38,16,Grey);
                    return;
                }
                int index=buttons.Count;
                ActionButton(frame,title,x,y,width,()=>Show(picture,()=>SideMemories(close,stories,index),"Back to memories"));
            }
            if(stories)
            {
                Label(frame,"Completed stories    "+p.TalesFinished+" / "+HarborProgress.TaleCount,0,201,714,38,20,Mint);
                for(int i=0;i<HarborProgress.TaleCount;i++)
                    PageAt((i/5-1.5f)*280,130-i%5*68,269,p.TaleDone(i),HarborTales.All[i].title,TalePicture(i,p));
            }
            else
            {
                var columns=new[]{"The crossing","Beyond the fog","Helping hands"};
                for(int i=0;i<columns.Length;i++)
                    Label(frame,columns[i],(i-1)*377,199,350,36,20,Mint,TextAnchor.MiddleCenter,true);
                int row=0;
                foreach(var page in VoyagePages(p))
                {
                    var shot=page.shot;
                    string title=shot.title.Substring(shot.title.IndexOf('/')+1).Trim();
                    if(shot.art=="StoryPennant") title="THE THREE COLOURS";
                    PageAt(row<5 ? -377 : 0,146-58*(row<5 ? row : row-5),354,page.seen,title,new[]{shot});
                    row++;
                }
                row=0;
                foreach(var job in Favors())
                    PageAt(377,146-58*row++,354,job.Done(p),job.title,ErrandPicture(job));
            }
            Panel(frame,0,-193,1112,2,Edge);
            ActionButton(frame,stories?"Voyage and favors":"Side stories",-377,-247,354,()=>SideMemories(close,!stories));
            ActionButton(frame,"Back",377,-247,354,close,true);
            Select(selected);
        }
    }
}
