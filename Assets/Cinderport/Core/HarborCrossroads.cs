using System;

namespace Cinderport
{
    public sealed partial class HarborProgress
    {
        public int trackedChronicle,chronicleSteps,chronicleVotes,incidentMask,incidentChoices,incidentHour,incidentSeed,epilogueGifts;
        public int ChapterStep(int id)=>(uint)id<3 ? (chronicleSteps>>(4*id))&15 : 0;
        public static bool Decision(int step)=>step==1 || step==4 || step==7;
        public bool Vote(int id,int round)=>(chronicleVotes&(1<<(id*3+round)))!=0;
        public int Outcome(int id)
        {
            int count=Count((chronicleVotes>>(3*id))&7);
            return count==0 ? 0 : count==3 ? 2 : 1;
        }
        public bool ResolveChapter(int id,int step,bool alternative)
        {
            if((uint)id>=3 || trackedChronicle!=id+1 || step>=10 || ChapterStep(id)!=step || (alternative && !Decision(step))) return false;
            if(alternative) chronicleVotes|=1<<(3*id+step/3);
            chronicleSteps+=1<<(4*id);
            if(step==9) trackedChronicle=0;
            return true;
        }
        public int IncidentFor(int region)
        {
            int hour=TotalMinutes/60;
            if(region<0 || hour<incidentHour || incidentMask==4095) return -1;
            var random=new Random(unchecked(incidentSeed+region*719+hour/6*7919));
            int best=-1,score=-1;
            for(int i=0;i<12;i++)
            {
                if((incidentMask&1<<i)!=0) continue;
                int weight=random.Next(100)+(i%3==region%3?16:0)+(Raining && i%4==0?35:0)+(IsNight && i%4==1?35:0);
                if(weight>score){score=weight;best=i;}
            }
            return best;
        }
        public bool ResolveIncident(int id,bool alternative)
        {
            if((uint)id>=12 || TotalMinutes/60<incidentHour || (incidentMask&1<<id)!=0) return false;
            incidentMask|=1<<id;
            if(alternative) incidentChoices|=1<<id;
            incidentHour=TotalMinutes/60+2;
            return true;
        }
        public bool ValidCrossroads
        {
            get
            {
                if((uint)trackedChronicle>3 || (uint)chronicleSteps>=4096 || (uint)chronicleVotes>=512 ||
                    (uint)incidentMask>=4096 || (incidentChoices&~incidentMask)!=0 || (uint)epilogueGifts>=8 || incidentHour<0) return false;
                for(int i=0;i<3;i++)
                {
                    int step=ChapterStep(i);
                    if(step>10 || (step==10 && trackedChronicle==i+1) || (step<10 && (epilogueGifts&1<<i)!=0)) return false;
                    for(int j=0;j<3;j++) if(Vote(i,j) && step<=1+3*j) return false;
                }
                return true;
            }
        }
    }
}
