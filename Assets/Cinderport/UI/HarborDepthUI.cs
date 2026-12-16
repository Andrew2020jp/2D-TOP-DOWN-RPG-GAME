using System;
using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        void Adventures(int arc)
        {
            void Close()=>Tales(arc);
            Begin(Page.People,Close);
            var p=game.Progress;
            var f=Frame(root,0,0,962,636);
            Label(f,"Companion trials",0,256,820,48,31,Gold);
            Label(f,"Listen to their stories. When invited, touch the glowing stone to play as them.",0,205,866,37,18,Cream);
            for(int i=0;i<3;i++)
            {
                var row=Panel(f,0,124-i*109,856,99,Ink).transform;
                Panel(row,-370,0,88,92,Color.white,HarborArt.CompanionPortrait(i)).preserveAspect=true;
                Label(row,HarborCompanions.All[i].name+"   /   "+HarborDepths.Names[i],-100,21,418,37,22,Gold,TextAnchor.MiddleLeft,true);
                Label(row,HarborWorld.RoomNames[HarborWorld.DepthRooms[i]]+"   /   "+HarborDepths.Bosses[i],-80,-19,458,36,17,Cream,TextAnchor.MiddleLeft);
                int depth=0;
                while(depth<4 && p.Seals(4*i+depth)==7) depth++;
                Label(row,p.WonDepth(i)?HarborDepths.Gear[i]+"\nEquipped":!p.DepthOpen(i*4)?"No invitation":depth==4?"Sanctum open":depth+" / 4 cleared",289,0,219,43,19,Mint);
            }
            ActionButton(f,"Chronicles",-208,-195,380,()=>Chronicles(()=>Adventures(arc)),true);
            ActionButton(f,"Road encounters",208,-195,380,()=>IncidentLog(()=>Adventures(arc)));
            ActionButton(f,"Reedwater trails",-208,-258,380,()=>FrontierLog(()=>Adventures(arc)),false,43);
            ActionButton(f,"Harbor events",112,-258,188,()=>EventLog(()=>Adventures(arc)),false,43);
            ActionButton(f,"Back",310,-258,174,Close,false,43);
            Select(0);
        }
        internal void DepthSelect(int id)
        {
            var p=game.Progress;
            var companion=HarborCompanions.All[id];
            if(!p.DepthOpen(id*4)){Notify("Talk to "+companion.name+" at "+companion.location+".");return;}
            Begin(Page.People,Play);
            var f=Frame(root,0,0,770,570);
            Label(f,companion.name+"   /   "+HarborDepths.Names[id],0,218,680,48,30,Gold);
            Label(f,new[]{"Kael goes alone. Protect the crew with Shield Bash and Ground Slam.",
                "Luna goes alone. Trace the lost stars and freeze spirits with Moonfrost.",
                "Aria goes alone. Ring Mending Chime beside the sick and clear the thorns."}[id],0,145,625,83,20,Cream);
            int latest=0;
            for(int j=0;j<4;j++)
            {
                int floor=id*4+j;
                if(!p.DepthOpen(floor)) break;
                latest=j;
                ActionButton(f,(j+1)+"    /    "+HarborDepths.Floors[floor]+(p.Seals(floor)==7?"    /    Clear":""),0,65-59*j,568,()=>game.World.EnterDepth(floor),false,48);
            }
            if(p.Seals(4*id+3)==7 && !p.WonDepth(id))
            {
                ActionButton(f,"Face "+HarborDepths.Bosses[id],135,-205,349,()=>game.World.EnterDepth(4*id+3,true),true);
                latest++;
            }
            ActionButton(f,"Leave",-199,-205,189,Play);
            Select(latest);
        }
        void TrialDecision(int id)
        {
            Begin(Page.People,Play);
            var f=Frame(root,0,0,812,480);
            Panel(f,-300,87,132,169,Color.white,HarborArt.CompanionPortrait(id)).preserveAspect=true;
            Label(f,HarborCompanions.All[id].name,63,166,525,44,28,Gold,TextAnchor.MiddleLeft,true);
            Label(f,HarborDepths.Questions[id],63,67,525,143,21,Cream,TextAnchor.MiddleLeft);
            Panel(f,0,-24,696,2,Edge);
            void Choose(int answer)
            {
                var w=HarborWorld.Solo;
                if(!w || w.Floor!=id*4 || !game.Progress.MakePromise(id,answer)) return;
                w.ApplyPromise(answer);
                Play();
                w.DepthSolved(1);
                PlayChime();
            }
            ActionButton(f,HarborDepths.Keeps[id],-179,-83,332,()=>Choose(1));
            ActionButton(f,HarborDepths.Releases[id],179,-83,332,()=>Choose(2));
            Label(f,"+4 maximum HP",-179,-135,328,35,18,Mint);
            Label(f,"+2 skill damage",179,-135,328,35,18,Mint);
            Label(f,"This choice stays with you throughout the trial.",0,-188,702,32,16,Grey);
            Select(0);
        }

        internal void TrialEntrance(int id,WayfarerEnemy boss) =>
            ShowEntrance(HarborAftermath.TrialOffset+id,WayfarerEnemy.TrialArt(id),()=>TrialBriefing(id,boss));

        void TrialBriefing(int id,WayfarerEnemy boss)
        {
            var w=game.World;
            void Retreat(){ if(w && w.InDepth) w.CancelTrial(); Play(); }
            Begin(Page.Dialog,Retreat,.24f);
            int choice=game.Progress.Promise(id);
            var color=id==0 ? Hex(0xffc379) : id==1 ? Hex(0xbdb4ff) : Hex(0x9af5b0);
            var header=Panel(root,0,292,Mathf.Max(1280,root.rect.width),145,Ink).rectTransform;
            Panel(header,0,-71,1600,3,color);
            Label(header,HarborDepths.Names[id].ToUpperInvariant(),0,26,750,33,17,color);
            Label(header,HarborDepths.Bosses[id],0,-18,780,60,37,Cream,TextAnchor.MiddleCenter,true);
            var footer=Panel(root,0,-276,Mathf.Max(1280,root.rect.width),176,Ink).rectTransform;
            Panel(footer,0,87,1600,3,color);
            Panel(footer,-460,0,108,138,Color.white,HarborArt.CompanionPortrait(id)).preserveAspect=true;
            Label(footer,HarborCompanions.All[id].name,-64,47,627,34,21,color,TextAnchor.MiddleLeft,true);
            Label(footer,choice>0 ? HarborDepths.Vows[id,choice-1] : HarborDepths.Memories[id*4+3],-64,-12,627,82,20,Cream,TextAnchor.MiddleLeft);
            advance=()=>{
                if (!boss || !w || !w.InDepth) return;
                boss.FinishEntrance();
                Play();
            };
            ActionButton(footer,"Fight   ["+(HarborSettings.UsingPad?HarborSettings.ConfirmPad:"Enter")+"]",393,12,230,advance,true);
            Label(footer,(HarborSettings.UsingPad?HarborSettings.CancelPad:"Esc")+"   Retreat",393,-40,224,30,16,Grey);
            Select(0);
            boss.StartEntrance();
        }

        internal void DepthTest(int floor,int site,int index=-1)
        {
            Begin(Page.People,Play);
            var f=Frame(root,0,0,760,site==1?540:398);
            void Complete()
            {
                if(site==1 && floor%4==0 && game.Progress.Promise(floor/4)==0)
                {
                    TrialDecision(floor/4);
                    return;
                }
                Play();
                game.World.DepthSolved(site);
            }
            void Retry(){ Play(); Notify("The seal resets. Try again."); }
            Label(f,HarborDepths.Floors[floor]+(site==1?"    /    Inscription":"    /    Constellation"),0,site==1?207:136,670,48,28,Gold);
            if(site==1)
            {
                int choice=game.Progress.Promise(floor/4);
                string memory=floor%4==1 && choice>0 ? HarborDepths.Replies[floor/4,choice-1] : HarborDepths.Memories[floor];
                Label(f,memory,0,113,646,94,19,Mint);
                Label(f,HarborDepths.Clues[floor],0,0,625,116,21,Cream);
                int side=(floor*7+floor/3)%2==0?-1:1;
                ActionButton(f,HarborDepths.Answers[floor],side*158,-118,298,Complete);
                ActionButton(f,HarborDepths.Other[floor],-side*158,-118,298,Retry);
                Select(side<0?0:1);
            }
            else
            {
                string[] runes={"North Star","Twin Stars","Red Star"};
                int n=3+floor%4;
                var random=new System.Random(579+floor);
                int[] code=new int[n];
                for(int i=0;i<n;i++) code[i]=random.Next(3);
                if(index<0)
                {
                    Label(f,"Read the constellation from west to east",0,67,598,38,19,Cream);
                    var colors=new[]{Mint,Gold,Hex(0xff8678)};
                    for(int i=0;i<n;i++)
                    {
                        float x=(i-(n-1)*.5f)*110;
                        int star=code[i];
                        if(i>0) Panel(f,x-55,17,92,2,Grey);
                        Panel(f,x,17,19,19,colors[star],BossArt.Disc);
                        Panel(f,x,17,38,38,colors[star],BossArt.SoftDisc);
                        Label(f,runes[star],x,-22,108,30,16,colors[star]);
                    }
                    ActionButton(f,"Begin",0,-98,265,()=>DepthTest(floor,site,0),true);
                }
                else
                {
                    Label(f,"Trace the stars    "+(index+1)+" / "+n,0,39,600,66,22,Cream);
                    for(int i=0;i<3;i++)
                    {
                        int item=i;
                        ActionButton(f,runes[i],(i-1)*208,-91,194,()=>{
                            if(item!=code[index]) Retry();
                            else if(index+1==n) Complete();
                            else DepthTest(floor,site,index+1);
                        });
                    }
                }
                Select(0);
            }
            Label(f,HarborSettings.UsingPad?HarborSettings.ConfirmPad+"    Confirm      "+HarborSettings.CancelPad+"    Leave":"Enter    Confirm      Esc    Leave",0,site==1?-207:-154,565,32,16,Grey);
        }
        void DepthChart(Action close)
        {
            Begin(Page.Map,close);
            var w=game.World;
            var m=w.Maze;
            var f=Frame(root,0,0,1070,630);
            Label(f,HarborDepths.Names[w.Floor/4]+"    /    "+HarborDepths.Floors[w.Floor],0,256,945,48,29,Gold);
            float size=Mathf.Min(660f/m.width,419f/m.height);
            Vector2 centre=new Vector2(-134,5);
            Vector2 At(int cell)=>centre+new Vector2(cell%m.width-m.width/2,cell/m.width-m.height/2)*size;
            Panel(f,centre.x,centre.y,m.width*size,m.height*size,Ink);
            for(int i=0;i<m.path.Length;i++)
            {
                if(!m.path[i]) continue;
                var at=At(i);
                int end=i;
                while(m.path[end+1]) end++;
                Panel(f,at.x+(end-i)*size*.5f,at.y,(end-i+1)*size+.6f,size+.6f,Hex(0x48617b));
                i=end;
            }
            string[] names={"Exit","Inscription",w.SoloId==0?"Crew":w.SoloId==1?"Stars":"Patient","Sentry","Coffer",
                w.StairsOpen?"Stairs   /   Open":"Stairs   /   "+w.SealCount+" of 3","You"};
            for(int i=0;i<7;i++)
            {
                var at=centre+(i==6 ? w.ChartPosition : w.ChartSite(i))*size;
                Color color=i==6 ? Mint : i==0?Cream : i==5?(w.StairsOpen?Mint:Hex(0xe493ff)):w.DepthChecked(i)?Grey:Gold;
                Panel(f,at.x,at.y,i==6?10:18,i==6?10:18,color);
                if(i!=6) Label(f,i.ToString(),at.x,at.y,20,20,14,Ink,TextAnchor.MiddleCenter,true);
                Label(f,(i==6?"*":i.ToString())+"   "+names[i]+(w.DepthChecked(i)?"   /   Done":""),355,163-i*51,244,43,19,color,TextAnchor.MiddleLeft,true);
            }
            ActionButton(f,"Back",0,-260,222,close);
            Select(0);
        }
    }
}
