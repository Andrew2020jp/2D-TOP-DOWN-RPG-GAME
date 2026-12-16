namespace Cinderport
{
    // Save only milestones. Current positions, markers and encounter actors are rebuilt on entry.
    public sealed partial class HarborProgress
    {
        public const int LessonStart=12, TaleCount=LessonStart+8, CacheCount=10;
        public int trackedTale, taleChoices, hiddenCaches, sentinels, keepsakes, wornKeepsake;
        public bool northernLetter;
        // One nibble per story. The two groups keep their original save field names.
        public long taleSteps, lessonSteps;
        public static int TaleLength(int id) => id<LessonStart ? 5 : 8;
        public int TaleStep(int id)
        {
            if((uint)id>=TaleCount) return 0;
            long steps=id<LessonStart ? taleSteps : lessonSteps;
            int index=id<LessonStart ? id : id-LessonStart;
            return (int)((steps>>(index*4))&15);
        }
        public bool TaleDone(int id) => TaleStep(id)==TaleLength(id);
        public bool SecondChoice(int id) => (taleChoices & (1<<id))!=0;

        public bool ImportShortTales()
        {
            if((ulong)taleSteps>=1<<24 || (ulong)lessonSteps>=1<<16) return false;
            long letters=taleSteps, lessons=lessonSteps;
            taleSteps=lessonSteps=0;
            for(int id=0;id<TaleCount;id++)
            {
                int index=id<LessonStart ? id : id-LessonStart;
                int old=(int)(((id<LessonStart ? letters : lessons)>>(index*2))&3);
                // Old scenes one and two now occupy positions one and three.
                long progress=old==3 ? TaleLength(id) : old==2 ? 3 : old;
                if(id<LessonStart) taleSteps|=progress<<(index*4);
                else lessonSteps|=progress<<(index*4);
            }
            return true;
        }
        public int TalesFinished
        {
            get { int n=0; for(int i=0;i<TaleCount;i++) if(TaleDone(i)) n++; return n; }
        }
        public bool CanTrack(int id) => (uint)id<TaleCount && !TaleDone(id) && (id>=LessonStart || id%3==0 || TaleDone(id-1));
        internal System.Collections.Generic.List<int> AvailableTales()
        {
            // Keep the tracked lead visible on the first page, then list
            // unfinished trails before new ones in their original order.
            var ids=new System.Collections.Generic.List<int>(TaleCount);
            if(CanTrack(trackedTale-1)) ids.Add(trackedTale-1);
            for(int pass=0;pass<2;pass++)
                for(int id=0;id<TaleCount;id++)
                    if(id+1!=trackedTale && CanTrack(id) && (TaleStep(id)>0)==(pass==0))
                        ids.Add(id);
            return ids;
        }

        public bool Track(int id)
        {
            if(!CanTrack(id)) return false;
            trackedFriend=0;
            trackedTale=id+1;
            return true;
        }
        public bool AdvanceTale(int id,int expected,bool second=false)
        {
            if(trackedTale!=id+1 || !CanTrack(id) || TaleStep(id)!=expected) return false;
            if(second) taleChoices|=1<<id;
            if(id<LessonStart) taleSteps+=1L<<(id*4);
            else lessonSteps+=1L<<((id-LessonStart)*4);
            if(TaleDone(id)) trackedTale=0;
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
        public bool CanReadNorth => taleSteps==0x555555555555L && Fallen(0) && Fallen(1) && stage==Legend;
        public bool ValidExpeditions
        {
            get
            {
                if((ulong)lessonSteps>=1L<<32 || (ulong)taleSteps>=1L<<48 || (uint)taleChoices>=1<<TaleCount || (trackedTale!=0 && !CanTrack(trackedTale-1)) ||
                   (uint)hiddenCaches>=1<<CacheCount || (uint)sentinels>=16 || (uint)keepsakes>=16 ||
                   (sentinels&3)!=(keepsakes&3) || (wornKeepsake!=0 && !HasKeepsake(wornKeepsake-1)) ||
                   (northernLetter && !CanReadNorth)) return false;
                for(int i=0;i<TaleCount;i++)
                {
                    if(TaleStep(i)>TaleLength(i) || (SecondChoice(i) && TaleStep(i)==0)) return false;
                    if(i<LessonStart && i%3!=0 && TaleStep(i)>0 && !TaleDone(i-1)) return false;
                }
                return true;
            }
        }
    }
}
