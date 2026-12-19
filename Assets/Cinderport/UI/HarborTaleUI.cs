using System;
using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        internal static readonly string[] Keepsakes={"Heart spring","Moon silk","Runner's clasp","Pilot glass"};
        static readonly string[] Effects={"+2 attack","+2 MP per second","+8 stamina per second","+20% combat XP"};
        static readonly string[] StoryArcs={"Mine bell","Mail boat","Foxes","Eighth light","Hearth","Winds","Sky"};

        static string BeatHint(HarborTales.Beat beat,int room=-1)
        {
            if(beat==null) return "";
            if(room==1 && beat.room==HarborWorld.ArchiveRoom) return "Loose page   /   Lost Archive";
            if(room>=0 && room!=beat.room) return "Exit south   /   "+BeatHint(beat);
            if(room<0 && beat.room==HarborWorld.ArchiveRoom) return "Chart Library   /   Lost Archive";
            string district=beat.room<0 ? PortPlan.District(beat.point) : HarborWorld.RoomNames[beat.room];
            return district+"   /   "+beat.label;
        }

        string TrackedTaleGuide()
        {
            var p=game.Progress;
            // Keep a selected port story queued while the ferry is closed.
            if(p.NeedsChart) return "Tracked   /   "+game.Objective;
            return game.Area==0 ? BeatHint(HarborTales.Current(p)) : "Take the ferry to Cinderport.";
        }

        void ToggleTale(int id)
        {
            var p=game.Progress;
            bool active=p.trackedTale==id+1;
            if(active) p.trackedTale=0;
            else
            {
                if(!p.Track(id)) return;
                p.trackedChronicle=0;
                ClearMapPin();
            }
            game.Save();
            Play();
            Notify(active ? "Returned to the main story." : TrackedTaleGuide());
        }

        Action leaveTales;
        void OpenTales(int arc,Action close)
        {
            leaveTales=close;
            Tales(arc);
        }

        void Tales(int arc,int selected=-1)
        {
            Begin(Page.People,leaveTales);
            var p=game.Progress;
            var f=Frame(root,0,0,1000,620);
            Label(f,"Stories",-376,252,166,54,32,Gold,TextAnchor.MiddleLeft,true);
            ActionButton(f,"Adventures",-155,252,238,()=>Adventures(arc),true,46);
            Label(f,p.TalesFinished+" / "+HarborProgress.TaleCount+" stories     "+p.CacheCountFound+" / 10 caches",221,250,458,42,20,Mint,TextAnchor.MiddleRight);
            for(int i=0;i<StoryArcs.Length;i++)
            {
                int index=i;
                ActionButton(f,StoryArcs[i],-393+131*i,181,126,()=>Tales(index),arc==i,44);
            }
            for(int i=0;i<3;i++)
            {
                int id=arc*3+i;
                if(id>=HarborProgress.TaleCount) break;
                int step=p.TaleStep(id);
                bool done=p.TaleDone(id);
                bool active=p.trackedTale==id+1;
                var tale=HarborTales.All[id];
                float y=92-106*i;
                var row=Panel(f,0,y,914,97,Ink).rectTransform;
                Label(row,tale.title,-144,23,578,31,22,done?Mint:Gold,TextAnchor.MiddleLeft,true);
                Label(row,done ? tale.beats[step-1].Text(p.SecondChoice(id)) : !p.CanTrack(id) ? "Follow the previous lead first." :
                    tale.hook+"\n"+BeatHint(tale.beats[step]),-122,-15,624,53,17,Cream,TextAnchor.MiddleLeft);
                if(step>0) ActionButton(row,"Notes",240,0,88,()=>TaleNotes(id,step-1),false,44);
                if(p.CanTrack(id))
                    ActionButton(row,active?"Stop "+step+"/"+tale.beats.Length:"Track "+step+"/"+tale.beats.Length,366,0,144,()=>ToggleTale(id),active);
                else if(done)
                {
                    int index=buttons.Count;
                    ActionButton(row,"Replay",366,0,144,
                        ()=>Show(TalePicture(id,p),()=>Tales(arc,index),"Back to stories"),false,44);
                }
                else Label(row,"Sealed",366,0,144,40,18,Grey);
            }
            ActionButton(f,"Back",-369,-240,172,leaveTales);
            ActionButton(f,"Gear",-182,-240,176,()=>ShowKeepsakes(()=>Tales(arc)));
            ActionButton(f,"Harbor news",20,-240,192,()=>News(arc));
            int bosses=buttons.Count;
            ActionButton(f,"Bosses",192,-240,132,()=>VictoryGallery(()=>Tales(arc,bosses)));
            if(p.northernLetter) ActionButton(f,"Last page",360,-240,174,()=>NorthPage(()=>Tales(arc)),true);
            else Label(f,p.CanReadNorth?"A page waits in Moonvault.":"",360,-240,174,57,17,Mint);
            Select(selected<0 ? arc+1 : selected);
        }

        void TaleNotes(int id,int index)
        {
            void Close() => Tales(id/3);
            Begin(Page.People,Close);
            var p=game.Progress;
            var story=HarborTales.All[id];
            var beat=story.beats[index];
            var f=Frame(root,0,0,826,426);
            Label(f,story.title+"    /    "+(index+1)+" of "+p.TaleStep(id),0,147,740,42,26,Gold);
            Label(f,BeatHint(beat),0,91,720,32,18,Mint);
            Label(f,beat.Text(p.SecondChoice(id)),0,12,698,110,22,Cream,TextAnchor.MiddleLeft);
            if(beat.answer!=null) Label(f,(beat.choice ? "Story path    " : "Answer    ")+(beat.choice && p.SecondChoice(id)?beat.decoy:beat.answer),0,-62,700,33,18,Mint);
            if(index>0) ActionButton(f,"Previous",-225,-139,196,()=>TaleNotes(id,index-1));
            ActionButton(f,"Back",0,-139,196,Close);
            if(index+1<p.TaleStep(id)) ActionButton(f,"Next",225,-139,196,()=>TaleNotes(id,index+1));
            Select(0);
        }

        void News(int arc)
        {
            Begin(Page.People,()=>Tales(arc));
            var f=Frame(root,0,0,932,620);
            Label(f,"Dispatches   /   The roads reopen",0,241,824,48,30,Gold);
            int n=0;
            foreach(var item in HarborRebirthCatalog.RebirthLedger)
            {
                bool won=game.Progress.RebirthActive(item.id);
                Label(f,item.boss,-294,171-53*n,234,47,18,won?Gold:Grey,TextAnchor.MiddleLeft,true);
                Label(f,won?item.summary:"No word yet from "+item.area+".",122,171-53*n++,558,47,17,won?Cream:Grey,TextAnchor.MiddleLeft);
            }
            ActionButton(f,"Back",0,-240,224,()=>Tales(arc));
            Select(0);
        }

        void ShowKeepsakes(Action close)
        {
            Begin(Page.People,close);
            var f=Frame(root,0,0,782,528);
            var p=game.Progress;
            Label(f,"Keepsakes   /   Wear one",0,193,650,49,30,Gold);
            for(int i=0;i<4;i++)
            {
                int id=i;
                int y=107-69*i;
                bool worn=p.wornKeepsake==i+1;
                Label(f,Keepsakes[i],-238,y,198,44,21,Gold,TextAnchor.MiddleLeft,true);
                Label(f,Effects[i],-10,y,229,44,18,Cream);
                if(p.HasKeepsake(i))
                    ActionButton(f,worn?"Remove":"Equip",233,y,180,()=>{
                        p.wornKeepsake=worn?0:id+1;
                        game.Save(); ShowKeepsakes(close);
                    },worn,44);
                else Label(f,HarborWorld.RoomNames[i==0?5:i==1?7:i+6],233,y,194,45,18,Grey);
            }
            ActionButton(f,"Back",0,-193,214,close);
            Select(0);
        }

        internal void KeepsakeShop(int shop)
        {
            Begin(Page.Shop,Play);
            var p=game.Progress;
            int id=shop+2;
            var f=Frame(root,0,0,728,416);
            Label(f,HarborWorld.RoomNames[shop+8],0,142,556,47,30,Gold);
            Label(f,Keepsakes[id]+"     /     "+Effects[id],0,68,596,43,24,Cream);
            Label(f,shop==0?"Cast from the bell that called the miners home.":"The last clear piece of the mail boat's window.",0,12,597,52,19,Mint);
            int gold=EconomyManager.Instance.CurrentGold;
            Label(f,"Purse   "+gold+" G",0,-50,387,36,19,Gold);
            ActionButton(f,"Leave",-147,-126,252,Play);
            if(p.HasKeepsake(id)) ActionButton(f,"Gear",143,-126,252,()=>ShowKeepsakes(Play),true);
            else ActionButton(f,"Buy   /   60 G",143,-126,252,()=>{
                if(p.HasKeepsake(id) || !EconomyManager.Instance.SpendGold(60)) { Play(); Notify("You need 60 gold."); return; }
                p.keepsakes|=1<<id;
                game.Save(); ShowKeepsakes(Play);
            },gold>=60);
            Select(0);
        }

        internal void ReadEvidence(HarborTales.Beat beat)
        {
            Begin(beat.answer==null ? Page.Dialog : Page.People,Play);
            var p=game.Progress;
            int id=p.trackedTale-1, step=p.TaleStep(id);
            int length=HarborProgress.TaleLength(id);
            bool last=step+1==length;
            var f=Frame(root,0,-146,872,338);
            Label(f,HarborTales.All[id].title+"   /   "+beat.label+"    "+(step+1)+"/"+length,0,107,765,48,25,Gold,TextAnchor.MiddleLeft,true);
            Label(f,beat.Text(p.SecondChoice(id)),0,26,766,111,23,Cream,TextAnchor.MiddleLeft);
            void Accept() => Resolve(false);
            void Resolve(bool second)
            {
                int skill=id-HarborProgress.LessonStart+1;
                bool learning=last && skill>0 && !p.LearnedSkill(skill);
                int before=last ? PendingLetters() : 0;
                if(!p.AdvanceTale(id,step,second)) return;
                if(last)
                {
                    p.AddDust(3);
                    EconomyManager.Instance.AddGold(20);
                    HarborGame.AwardExperience(35);
                }
                int mail=last ? PendingLetters() & ~before : 0;
                p.unreadLetters |= mail;
                game.Save();
                string letter=mail!=0 ? "New letter    /    Companions" : null;
                if(!last)
                {
                    Play();
                    Notify(BeatHint(HarborTales.Current(p)));
                    return;
                }
                Show(TalePicture(id,p),()=>{
                    if(learning) { LearnedSkill(skill,letter); return; }
                    Play();
                    Notify("+20 gold   +3 skill dust    /    "+(letter ?? "Stories   "+p.TalesFinished+" of "+HarborProgress.TaleCount));
                });
            }
            if(beat.answer==null)
            {
                advance=Accept;
                ActionButton(f,(last?"Complete":"Continue")+"   ["+HarborSettings.UseHint+"]",243,-98,272,Accept,true);
            }
            else
            {
                string prompt=beat.choice ? "Your decision" : "Check the clues";
                Label(f,prompt+(HarborSettings.UsingPad?"    /    "+HarborSettings.ConfirmPad+"   Choose":"    /    Enter   Choose"),0,-56,540,25,15,beat.choice ? Gold : Mint);
                int side=beat.choice || (id+step/2)%2==0 ? -1 : 1;
                ActionButton(f,beat.answer,side*172,-98,297,Accept);
                ActionButton(f,beat.decoy,-side*172,-98,297,()=>{
                    if(beat.choice) Resolve(true);
                    else { Play(); Notify("That doesn't fit the evidence. Try again."); }
                });
            }
            Select(beat.answer!=null && !beat.choice && (id+step/2)%2!=0 ? 1 : 0);
        }

        void LearnedSkill(int skill,string letter=null)
        {
            Begin(Page.People,Play);
            var f=Frame(root,0,0,676,396);
            Panel(f,0,101,92,92,Color.white,HarborArt.SkillIcon(skill));
            bool upgraded = skill == HarborProgress.FireSkill && game.Progress.lesson == OpeningLesson.Finished;
            Label(f,upgraded ? "Ember grew into Fireball" : "Learned "+HarborSkills.All[skill].name,0,20,592,50,30,Gold);
            Label(f,HarborSkills.All[skill].description,0,-41,554,68,19,Cream);
            if(letter!=null) Label(f,letter,0,-161,550,23,15,Mint);
            ActionButton(f,upgraded ? "View skill" : "Equip now",-139,-122,242,()=>SkillBook(Play,skill),true);
            ActionButton(f,"Later",139,-122,242,Play);
            Select(0);
        }

        internal void WaitForMoon(Action enter)
        {
            var p=game.Progress;
            int minutes=(3*1440+20*60-p.TotalMinutes%(4*1440)+4*1440)%(4*1440);
            Begin(Page.People,Play);
            var f=Frame(root,0,0,722,344);
            Label(f,"The moon stair",0,107,598,49,30,Gold);
            Label(f,"Moonlight fills the steps every fourth night.\nWait "+((minutes+59)/60)+" h and enter Moonvault? Time will pass across the harbor.",0,22,632,91,21,Cream);
            ActionButton(f,"Leave",-150,-97,264,Play);
            ActionButton(f,"Wait and enter",150,-97,264,()=>{
                p.AdvanceMinutes(minutes); game.Save(); enter();
            },true);
            Select(1);
        }

        internal void NorthPage(Action close)
        {
            Begin(Page.People,close);
            Backdrop("Moonvault");
            var f=Frame(root,0,0,729,455);
            Label(f,"The eighth light",0,157,640,48,32,Gold);
            Label(f,"Pip,\n\nThe storm came to hide our harbor. Every lamp we lit gave the ice another star to steer by.\n\nIf the snow reaches your window, turn my compass over. The eighth light is under the crown of the north.\n\nYou know my handwriting.",0,4,596,247,21,Cream,TextAnchor.MiddleLeft);
            ActionButton(f,"Fold the letter",0,-168,240,close,true);
            Select(0);
        }
    }
}
