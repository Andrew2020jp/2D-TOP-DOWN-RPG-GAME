using System;
using UnityEngine;
using UnityEngine.UI;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        static readonly Color QuestBlue=Hex(0x77caff);
        Button questButton;

        // Read the live inventory and milestones, even between checkpoints.
        void QuestList(int offset,int direction=0,bool errands=false)
        {
            Begin(Page.Quests,Pause);
            var p=game.Progress;
            var frame=Frame(root,0,0,980,636);
            Label(frame,"Quests",0,273,888,44,32,Cream,TextAnchor.MiddleLeft,true);
            Label(frame,CurrentPlace(),148,272,592,36,18,Grey,TextAnchor.MiddleRight);

            var main=Panel(frame,0,191,888,96,Hex(0x302839)).rectTransform;
            Panel(main,-442,0,4,96,Gold);
            Label(main,"MAIN QUEST    /    "+Chapter(p),0,22,846,24,16,Gold,TextAnchor.MiddleLeft,true);
            string mail=RoadMail(p);
            if (mail!="") Label(main,mail,190,22,466,24,16,Cream,TextAnchor.MiddleRight);
            Label(main,p.stage>=HarborProgress.Legend && !p.OnWatch ? (p.WatchOffer ? "Epilogue available at Bell Square   /   Speak to Mara" : "Main story complete") : game.Objective,
                0,-12,846,46,22,Gold,TextAnchor.MiddleLeft);

            string category=errands ? "ERRANDS" : "CINDERPORT";
            Label(frame,"SIDE QUESTS    /    "+category,0,111,888,32,17,QuestBlue,TextAnchor.MiddleLeft,true);
            string progress=errands ? "Story supplies are set aside" :
                p.NeedsSupplies ? "Mend Orin's ferry first" :
                p.NeedsLetter ? "Collect Pip's letter first" :
                p.NeedsChart ? "Fix the compass with Nessa first" :
                p.TalesFinished+" / "+HarborProgress.TaleCount+" complete";
            Label(frame,progress,222,111,444,32,16,QuestBlue,TextAnchor.MiddleRight);

            int selected=0;
            ActionButton(frame,"Back",-354,-255,180,Pause,true);
            ActionButton(frame,errands?"Stories":"Errands",-155,-255,178,()=>QuestList(offset,errands:!errands));
            Panel(frame,0,-212,888,1,Edge);
            if(errands)
            {
                QuestErrands(frame,p);
                Select(1);
                return;
            }

            const int count=5;
            var available=p.AvailableTales();
            for(int row=0;row<count && offset+row<available.Count;row++)
            {
                int id=available[offset+row];
                var tale=HarborTales.All[id];
                int step=p.TaleStep(id);
                bool tracked=p.trackedTale==id+1;
                var item=Panel(frame,0,55-row*58,888,54,tracked ? Hex(0x204468) : Blue).rectTransform;
                Panel(item,-442,0,4,54,QuestBlue);
                Label(item,tale.title,-292,0,258,46,19,QuestBlue,TextAnchor.MiddleLeft,true);
                Label(item,BeatHint(tale.beats[step]),10,0,336,46,17,QuestBlue,TextAnchor.MiddleLeft);
                Label(item,(step+1)+" / "+tale.beats.Length,230,0,88,42,16,QuestBlue);
                ActionButton(item,tracked?"Untrack":"Track",358,0,140,()=>ToggleTale(id),false,40);
            }
            if(available.Count==0) Label(frame,"All harbor stories complete.",0,20,888,44,21,QuestBlue);
            if(offset>0)
            {
                if(direction!=0) selected=buttons.Count;
                ActionButton(frame,"Previous",34,-255,164,()=>QuestList(offset-count,-1));
            }
            int pages=Math.Max(1,(available.Count+count-1)/count);
            if(pages>1) Label(frame,(offset/count+1)+" / "+pages,184,-255,104,40,18,Cream);
            if(offset+count<available.Count)
            {
                if(direction>0 || (direction<0 && offset==0)) selected=buttons.Count;
                ActionButton(frame,"Next",354,-255,180,()=>QuestList(offset+count,1));
            }
            Select(selected);
        }

        void QuestErrands(RectTransform frame,HarborProgress p)
        {
            int row=0;
            void Show(HarborErrand job)
            {
                if(job.Done(p) || (job.IsField && !p.Met(job.citizen))) return;
                var item=Panel(frame,0,66-row++*41,888,39,Blue).rectTransform;
                Panel(item,-442,0,4,39,QuestBlue);
                Label(item,job.title,-310,0,222,42,18,QuestBlue,TextAnchor.MiddleLeft,true);
                Label(item,HarborPeople.Name(job.citizen)+"   /   "+HarborPeople.Location(job.citizen),
                    -44,0,300,42,17,QuestBlue,TextAnchor.MiddleLeft);
                Label(item,job.cost,196,0,174,42,16,QuestBlue);
                Label(item,job.Ready(p,game.Bag)?"Deliver":"Gather",360,0,122,42,17,QuestBlue,TextAnchor.MiddleRight,true);
            }
            foreach(var job in HarborErrand.Field) Show(job);
            foreach(var job in HarborErrand.All) Show(job);
            if(p.pilotMet && !p.pennantRaised)
            {
                var item=Panel(frame,0,66-row++*41,888,39,Blue).rectTransform;
                Panel(item,-442,0,4,39,QuestBlue);
                Label(item,"The Three Colours",-310,0,222,42,18,QuestBlue,TextAnchor.MiddleLeft,true);
                Label(item,p.FlagsFound<3 ? "Last Watch Atoll   /   Look for blue markers" : "Hoist the flags at the south jetty",42,0,454,42,17,QuestBlue);
                Label(item,p.FlagsFound+" / 3",360,0,122,42,17,QuestBlue,TextAnchor.MiddleRight,true);
            }
            if(row==0) Label(frame,"No outstanding requests.",0,20,888,44,21,QuestBlue);
        }
    }
}
