namespace Cinderport
{
    // The watch runs inside Inland so a completed save never loses its crest,
    // ending, northern letter, or access to the old roads.
    public sealed partial class HarborProgress
    {
        public const int WatchHealth = 720;
        public bool watchCalled, watchSailed, atollLanded, pilotMet, watchAwake, bellmawFreed;
        public int watchWinches, watchFlags;
        public bool pennantRaised;

        public bool WatchOffer => journey && stage>=Inland && AllInlandCleared && !watchCalled;
        public bool OnWatch => watchCalled && !bellmawFreed;
        public int WatchClues => Count(oceanFinds & 7);
        public bool WatchRoute => watchSailed && (oceanFinds & 7)==7;
        public bool WinchFree(int i) => (uint)i<2 && (watchWinches & 1<<i)!=0;
        public bool FlagFound(int i) => (uint)i<3 && (watchFlags & 1<<i)!=0;
        public int FlagsFound => Count(watchFlags);
        public bool PoolOpen => watchWinches==3 && !bellmawFreed;
        public bool CanFaceWatch => PoolOpen && watchAwake;

        public bool ValidWatch =>
            (!watchCalled || journey && stage>=Inland && AllInlandCleared) &&
            (!watchSailed || watchCalled) && (!atollLanded || WatchRoute) &&
            (!pilotMet || atollLanded) && (uint)watchWinches<=3 && (uint)watchFlags<=7 &&
            (pilotMet || (watchWinches|watchFlags)==0) && (!pennantRaised || watchFlags==7) &&
            (!watchAwake || watchWinches==3) && (!bellmawFreed || watchAwake);

        public bool CastOff()
        {
            if(!watchCalled || watchSailed) return false;
            return watchSailed=true;
        }
        public bool LandAtoll()
        {
            if(!WatchRoute || atollLanded) return false;
            return atollLanded=true;
        }
        public bool FindPilot()
        {
            if(!atollLanded || pilotMet) return false;
            return pilotMet=true;
        }
        public bool FreeWinch(int i)
        {
            if(!pilotMet || (uint)i>=2 || WinchFree(i)) return false;
            watchWinches|=1<<i;
            return true;
        }
        public bool RingWatch()
        {
            if(!PoolOpen || watchAwake) return false;
            return watchAwake=true;
        }
        public bool FreeBellmaw()
        {
            if(!CanFaceWatch) return false;
            return bellmawFreed=true;
        }
        public bool CollectFlag(int i)
        {
            if(!pilotMet || (uint)i>=3 || FlagFound(i)) return false;
            watchFlags|=1<<i;
            return true;
        }
        public bool RaisePennant()
        {
            if(watchFlags!=7 || pennantRaised) return false;
            AddDust(4);
            return pennantRaised=true;
        }

        public string WatchGoal => !OnWatch ? "Meet Mara in Bell Square." :
            WatchClues<3 ? "Shipyard > Sounding Sea   /   Clues "+WatchClues+" of 3" :
            "Shipyard > Sounding Sea > Last Watch Atoll";
        public string AtollGoal => bellmawFreed ? "Board the boat at the south jetty." :
            !pilotMet ? "Find the pilot by the red sail." :
            watchAwake ? "North pool   /   Answer Bellmaw's call." :
            PoolOpen ? "Ring the bell at the north pool." :
            WinchFree(0) ? "East tower   /   Answer the two bells." :
            WinchFree(1) ? "West tower   /   Clear the winch guard." :
            "Release the west and east winches.";
    }
}
