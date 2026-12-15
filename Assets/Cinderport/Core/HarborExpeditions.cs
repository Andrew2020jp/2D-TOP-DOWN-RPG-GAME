namespace Cinderport
{
    // Save only milestones. Current positions, markers and encounter actors are rebuilt on entry.
    public sealed partial class HarborProgress
    {
        public const int LessonStart=12, TaleCount=LessonStart+8, CacheCount=10;
        public int trackedTale, taleSteps, lessonSteps, hiddenCaches, sentinels, keepsakes, wornKeepsake;
        public bool northernLetter;
        public int TaleStep(int id) => (uint)id<TaleCount ? id<LessonStart ? (taleSteps>>(id*2))&3 : (lessonSteps>>((id-LessonStart)*2))&3 : 0;
        public int TalesFinished
        {
            get { int n=0; for(int i=0;i<TaleCount;i++) if(TaleStep(i)==3) n++; return n; }
        }
        public bool CanTrack(int id) => (uint)id<TaleCount && TaleStep(id)<3 && (id>=LessonStart || id%3==0 || TaleStep(id-1)==3);
        public bool Track(int id)
        {
            if(!CanTrack(id)) return false;
            trackedTale=id+1;
            return true;
        }
        public bool AdvanceTale(int id,int expected)
        {
            if(trackedTale!=id+1 || !CanTrack(id) || TaleStep(id)!=expected) return false;
            if(id<LessonStart) taleSteps+=1<<(id*2);
            else lessonSteps+=1<<((id-LessonStart)*2);
            if(expected==2) trackedTale=0;
            return true;
        }
        public int CacheCountFound => Count(hiddenCaches);
        public bool OpenCache(int id)
        {
            if((uint)id>=CacheCount || (hiddenCaches & 1<<id)!=0) return false;
            hiddenCaches |= 1<<id;
            return true;
        }
        public bool Fallen(int id) => (uint)id<4 && (sentinels & 1<<id)!=0;
        public bool Fell(int id)
        {
            if((uint)id>=4 || Fallen(id)) return false;
            sentinels |= 1<<id;
            if(id<2) keepsakes |= 1<<id;
            return true;
        }
        public bool HasKeepsake(int id) => (uint)id<4 && (keepsakes & 1<<id)!=0;
        public bool CanReadNorth => taleSteps==0xffffff && Fallen(0) && Fallen(1) && stage==Legend;
        public bool ValidExpeditions
        {
            get
            {
                if((uint)lessonSteps>=1<<16 || (uint)taleSteps>=1<<24 || (trackedTale!=0 && !CanTrack(trackedTale-1)) ||
                   (uint)hiddenCaches>=1<<CacheCount || (uint)sentinels>=16 || (uint)keepsakes>=16 ||
                   (sentinels&3)!=(keepsakes&3) || (wornKeepsake!=0 && !HasKeepsake(wornKeepsake-1)) ||
                   (northernLetter && !CanReadNorth)) return false;
                for(int i=0;i<LessonStart;i++)
                    if(i%3!=0 && TaleStep(i)>0 && TaleStep(i-1)!=3) return false;
                return true;
            }
        }
    }
}
