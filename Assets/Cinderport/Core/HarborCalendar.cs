using System;

namespace Cinderport
{
    // Pure C# Chapter 1 calendar, lunar phase and weather state.
    // All serialized fields default cleanly to 0 for legacy save compatibility:
    // Day 1 starts at 08:00 (clear morning), night spans 20:00..04:59,
    // a full moon rises every 4th night (Day 4, 8, 12... from 20:00 to 04:59),
    // and rain follows a deterministic 4-day (16 x 6h block) coastal weather cycle.
    public sealed partial class HarborProgress
    {
        public const int StartHour = 8;
        public const int MinutesPerHour = 60;
        public const int HoursPerDay = 24;
        public const int MinutesPerDay = HoursPerDay * MinutesPerHour;
        public const int NightStartHour = 20;
        public const int NightEndHour = 5;
        public const int MoonCycleDays = 4;
        public const int WeatherBlockHours = 6;
        public const int WeatherCycleBlocks = 16;
        public const int MaxWorldMinutes = 1000000000;
        public const int MaxRainHerbs = 99;
        public const int RainHerbSpotCount = 12;
        public const int NightCurioCount = 4;

        // 5 rainy 6-hour windows across each 4-day coastal cycle:
        // Day 1 12-17 (2), Day 2 06-11 (5) & 18-23 (7), Day 3 18-23 (11), Day 4 00-05 (12).
        // Day 1 morning (block 1) is clear for the opening; Full Moon evenings (block 15) stay clear.
        const int RainPatternMask = (1 << 2) | (1 << 5) | (1 << 7) | (1 << 11) | (1 << 12);

        public int worldMinutes;
        public int rainHerbs;
        public int rainHerbMask;
        public int rainHerbWindow;
        public int nightHunts;
        public int nightCurios;

        public int TotalMinutes => StartHour * MinutesPerHour + Math.Max(0, worldMinutes);
        public int Day => TotalMinutes / MinutesPerDay + 1;
        public int MinuteOfDay => TotalMinutes % MinutesPerDay;
        public int Hour => MinuteOfDay / MinutesPerHour;
        public int Minute => MinuteOfDay % MinutesPerHour;
        public float DayProgress => MinuteOfDay / (float)MinutesPerDay;
        public int WeatherBlock => TotalMinutes / (WeatherBlockHours * MinutesPerHour);

        // A night belongs to the day on which dusk fell (20:00..04:59).
        public int NightDay => Hour < NightEndHour ? Day - 1 : Day;
        public int MoonDay => ((Day - 1) % MoonCycleDays) + 1;

        public bool IsNight => Hour >= NightStartHour || Hour < NightEndHour;
        public bool FullMoon => IsNight && NightDay >= 1 && (NightDay % MoonCycleDays) == 0;
        public bool Raining => (RainPatternMask & (1 << (WeatherBlock % WeatherCycleBlocks))) != 0;

        public string ClockLabel => Hour.ToString("D2") + ":" + Minute.ToString("D2");
        public string PhaseName => FullMoon ? "Full Moon" : IsNight ? "Night" :
            Hour < 7 ? "Dawn" : Hour < 12 ? "Morning" : Hour < 17 ? "Afternoon" : "Dusk";

        public bool ValidCalendar =>
            worldMinutes >= 0 && worldMinutes <= MaxWorldMinutes &&
            rainHerbs >= 0 && rainHerbs <= MaxRainHerbs &&
            rainHerbWindow >= 0 &&
            (uint)rainHerbMask < (1u << RainHerbSpotCount) &&
            nightHunts >= 0 &&
            (uint)nightCurios < (1u << NightCurioCount);

        public void AdvanceHours(int hours)
        {
            if (hours <= 0) return;
            long delta = (long)hours * MinutesPerHour;
            long next = (long)worldMinutes + delta;
            worldMinutes = next > MaxWorldMinutes ? MaxWorldMinutes : (int)next;
        }

        public void AdvanceMinutes(int minutes)
        {
            if (minutes <= 0) return;
            long next = (long)worldMinutes + minutes;
            worldMinutes = next > MaxWorldMinutes ? MaxWorldMinutes : (int)next;
        }

        public bool CanHarvestRainHerb(int spot)
        {
            if (!Raining || (uint)spot >= RainHerbSpotCount) return false;
            int block = WeatherBlock;
            if (rainHerbWindow != block) return true;
            return (rainHerbMask & (1 << spot)) == 0;
        }

        public bool TryHarvestRainHerb(int spot)
        {
            if (!CanHarvestRainHerb(spot) || rainHerbs >= MaxRainHerbs) return false;
            int block = WeatherBlock;
            if (rainHerbWindow != block)
            {
                rainHerbWindow = block;
                rainHerbMask = 0;
            }
            rainHerbMask |= 1 << spot;
            rainHerbs++;
            return true;
        }

        public bool SpendRainHerbs(int count)
        {
            if (count <= 0 || rainHerbs < count) return false;
            rainHerbs -= count;
            return true;
        }

        public bool AddRainHerbs(int count)
        {
            if (count <= 0 || rainHerbs >= MaxRainHerbs) return false;
            rainHerbs = Math.Min(MaxRainHerbs, rainHerbs + count);
            return true;
        }

        public bool HasNightCurio(int id) => (uint)id < NightCurioCount && (nightCurios & (1 << id)) != 0;

        public bool ClaimNightCurio(int id)
        {
            if ((uint)id >= NightCurioCount || HasNightCurio(id)) return false;
            nightCurios |= 1 << id;
            return true;
        }

        public void RecordNightHunt()
        {
            if (nightHunts < int.MaxValue) nightHunts++;
        }
    }
}
