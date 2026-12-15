using System;
using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        void Chronicles(Action close)
        {
            Begin(Page.People,close);
            var p=game.Progress;
            var f=Frame(root,0,0,930,600);
            Label(f,"Chronicles    /    Three futures",0,233,830,45,31,Gold);
            Label(f,"Your decisions shape the ending and the neighbor who stays in town.",0,177,852,42,19,Cream);
            for(int i=0;i<3;i++)
            {
                int id=i;
                var b=HarborCrossings.At(p,id);
                bool active=p.trackedChronicle==id+1, done=p.ChapterStep(id)==10;
                var row=Panel(f,0,88-i*107,820,98,Ink).transform;
                Label(row,HarborCrossings.Titles[id]+"    "+p.ChapterStep(id)+"/10",-110,20,531,38,23,Gold,TextAnchor.MiddleLeft,true);
                string location=b.room==4?"Chart Library / Lost Archive":HarborWorld.RoomNames[b.room];
                Label(row,location+"    /    "+b.name,-110,-19,531,31,17,Cream,TextAnchor.MiddleLeft);
                ActionButton(row,done?"Read ending":active?"Stop":"Track",269,0,217,()=>{
                    if(done) {StoryBox(b.name,b.text,null,null,_=>Chronicles(close),()=>Chronicles(close));return;}
                    p.trackedChronicle=active?0:id+1;
                    if(!active){p.trackedTale=0;mapPinSpot=mapPinLandmark=-1;}
                    game.Save();Play();
                    Notify(active?"Tracking stopped":game.Area==0?location:"Take the ferry to Cinderport.");
                },active);
            }
            ActionButton(f,"Back",0,-228,239,close);Select(0);
        }
        void StoryBox(string title,string text,string a,string b,Action<bool> decide,Action close)
        {
            Begin(a==null?Page.Dialog:Page.People,close);
            var f=Frame(root,0,-112,854,376);
            Label(f,title,0,128,758,46,26,Gold,TextAnchor.MiddleLeft,true);
            Label(f,text,0,39,758,115,22,Cream,TextAnchor.MiddleLeft);
            if(a==null)
            {
                advance=()=>decide(false);
                ActionButton(f,"Continue   ["+HarborSettings.UseHint+"]",207,-105,302,advance,true);
            }
            else
            {
                Label(f,HarborSettings.UsingPad?"A    Choose":"Enter    Choose",0,-42,600,32,16,Mint);
                ActionButton(f,a,-182,-106,336,()=>decide(false));
                ActionButton(f,b,182,-106,336,()=>decide(true));
            }
            Select(0);
        }
        internal void ReadChapter(int id)
        {
            if((uint)id>=3) return;
            var p=game.Progress;
            var beat=HarborCrossings.At(p,id);
            int step=p.ChapterStep(id);
            StoryBox(beat.name,beat.text,beat.a,beat.b,alt=>{
                if(step==10)
                {
                    Play();
                    if((p.epilogueGifts&1<<id)!=0) return;
                    p.epilogueGifts|=1<<id;
                    int ending=p.Outcome(id);
                    if(ending==0) EconomyManager.Instance.AddGold(80);
                    if(ending==1) p.AddDust(10);
                    if(ending==2) game.Bag.AddMaterial(HarborArmory.Shard,6);
                    game.Save();
                    Notify(ending==0?"Neighbor's gift    +80 gold":ending==1?"Neighbor's gift    +10 skill dust":"Neighbor's gift    +6 cinder shards");
                    return;
                }
                if(!p.ResolveChapter(id,step,alt)) return;
                if(step==9) HarborGame.AwardExperience(100);
                game.Save();
                var next=HarborCrossings.At(p,id);
                if(step==9) StoryBox(next.name,next.text,null,null,_=>{Play();Notify("Visit your new neighbor in "+HarborWorld.RoomNames[next.room]);},Play);
                else {Play();Notify(next.room==4?"Chart Library    /    Lost Archive":HarborWorld.RoomNames[next.room]+"    /    "+next.name);}
            },Play);
        }
        internal void MeetTraveler(int id)
        {
            var p=game.Progress;
            var line=HarborCrossings.Road[id].Split('|');
            StoryBox(line[0],line[1],line[2],line[3],alt=>{
                Play();
                if(!p.ResolveIncident(id,alt)) return;
                if(alt) p.AddDust(2);
                else EconomyManager.Instance.AddGold(14);
                HarborGame.AwardExperience(12);
                game.Save();Notify(line[alt?3:2]+(alt?"    /    +2 skill dust":"    /    +14 gold"));
            },Play);
        }
        void IncidentLog(Action close)
        {
            Begin(Page.People,close);
            var p=game.Progress;
            var f=Frame(root,0,0,966,625);
            Label(f,"Along the road",0,247,842,49,31,Gold);
            Label(f,"Travelers appear outdoors. After a meeting, allow two hours of world time.",0,194,844,46,18,Cream);
            for(int i=0;i<12;i++)
            {
                var line=HarborCrossings.Road[i].Split('|');
                bool seen=(p.incidentMask&1<<i)!=0;
                var row=Panel(f,i<6?-217:217,130-i%6*61,417,54,Ink).transform;
                Label(row,seen?line[0]:"?",-93,0,197,49,17,seen?Gold:Grey);
                Label(row,seen?line[(p.incidentChoices&1<<i)!=0?3:2]:"Unseen",102,0,186,47,16,seen?Mint:Grey);
            }
            ActionButton(f,"Back",0,-245,225,close);Select(0);
        }
    }
}
