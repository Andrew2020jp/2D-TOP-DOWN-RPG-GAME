using System;
using System.Collections.Generic;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        static readonly Shot[] WatchCall = {
            new Shot("StoryWatchCall","CHAPTER 1.6   /   THE MISSING PILOT",
                "A cart rattles past. Pip lifts a finger. Beneath the wheels and the gulls, the watch buoy rings. Just once.",Signal.Chime)
        };
        static readonly Shot CastOff = new Shot("StoryCastOff","CHAPTER 1.6   /   BEYOND THE PIER",
            "Mara lets go of the line. Pip puts his bell in my pocket. 'You might need to answer her.'",Signal.Chime);
        static readonly Shot[] WatchClueShots = {
            new Shot("StoryCay","CHAPTER 1.6   /   SALTGLASS CAY",
                "A red sail on the lid. Nia's compass points straight down. Cold water wells up through the sand."),
            new Shot("StoryLog","CHAPTER 1.6   /   THE RIVEN GULL",
                "The log ends mid-line. 'At the turn of the tide, follow the two watch lights north. Do not tow the chain.'"),
            new Shot("StoryReef","CHAPTER 1.6   /   BEACON REEF",
                "Noon, dawn, dusk. A blue light answers under the reef. I hear it long after the lamps go out.",Signal.OneBeat)
        };
        static readonly Shot[] ShoreLeave = {
            new Shot("StoryAtoll","CHAPTER 1.7   /   LAST WATCH ATOLL",
                "A red sail, high and dry. Someone has lashed the tiller fast with a strip of their coat.")
        };
        static readonly Shot[] Pilot = {
            new Shot("StoryPilot","CHAPTER 1.7   /   THE PILOT'S HAND",
                "Nia holds my palm to the chain. A heartbeat. 'Loose both winches. Then ring your bell at the north pool.'",Signal.OneBeat)
        };
        static readonly Shot[] SlackWater = {
            new Shot("StoryChains","CHAPTER 1.7   /   SLACK WATER",
                "The last brake slips. The chain races through the tower. Something out in the pool takes a breath.")
        };
        static readonly Shot[] FirstToll = {
            new Shot("StoryToll","CHAPTER 1.8   /   THE VOICE BELOW",
                "My little bell answers a great one. A whale rises with the watch bell on her back. The chain is cutting in.",Signal.Chime)
        };
        static readonly Shot[] HomeTide = {
            new Shot("StoryReturn","CHAPTER 1.9   /   THE HOME TIDE",
                "The red sail clears the reef. Nia waves with both hands. For a moment I wonder who's steering.",Signal.OneBeat)
        };
        static readonly Shot[] FlagScene = {
            new Shot("StoryPennant","THE THREE COLOURS   /   LAST WATCH ATOLL",
                "Three little flags catch the wind. From now on even a boat with a broken bell can ask for help.",Signal.Chime)
        };

        static Shot[] FirstSailing(HarborProgress p)
        {
            var shots=new List<Shot>{CastOff};
            // An older chart may already carry any subset of the three discoveries.
            for(int i=0;i<WatchClueShots.Length;i++) if((p.oceanFinds & 1<<i)!=0) shots.Add(WatchClueShots[i]);
            return shots.ToArray();
        }

        static string WatchDiary(HarborProgress p)
        {
            if(p.watchAwake) return "She was trying to ring for help. Hold your ground as the brass flashes, then counter to shake the chain loose. If we lose the tide, the north pool will still be there.";
            if(p.PoolOpen) return "Both winches are free. The last links run north, under a circle of drowned stones. Nia says the bell in my pocket will be enough.";
            if(p.pilotMet) return "The two towers share a chain. Clear the western guards and release the brake. To the east, answer both bell strokes. The little flags are for passing boats. We can put them up later.";
            if(p.atollLanded) return "The pilot's skiff ran aground just inland from the south jetty. Find Nia beside the red sail.";
            if(p.WatchRoute) return "On the Sounding Sea, sail through both gold rings in order. The current turns north toward Last Watch Atoll. I hope Nia can hear Pip's bell.";
            return "Nia stayed behind to guide the Gull. Take the boat from the southwest Shipyard."+
                ((p.oceanFinds&1)==0 ? " Dig for her compass on Saltglass Cay." : "")+
                ((p.oceanFinds&2)==0 ? " Haul up the log at the Riven Gull." : "")+
                ((p.oceanFinds&4)==0 ? " Light the lamps on Beacon Reef." : "");
        }

        internal void AtollArrival() => Show(ShoreLeave,Play);
        internal void AtollPilot() => Show(Pilot,Play);
        internal void WinchesOpen() => Show(SlackWater,Play);
        internal void AnswerWatch(Action answer) => Show(FirstToll,answer);
        internal void RaiseFlags(string reward) => Show(FlagScene,()=>{ Play(); Notify(reward); });
    }
}
