using System.Collections.Generic;

namespace Cinderport
{
    public static class HarborPlaces
    {
        public const string LanternWood = "Lantern Wood";
        public const string Eastwatch = "Eastwatch";
        public const string SunkenGrove = "Sunken Grove";
        public const string BriarHollow = "Briar Hollow";
        public const string BellRuins = "Bell Ruins";
        public const string WaystoneHall = "Waystone Hall";
        public const string ClockHouse = "Clock House";
        public const string ChapelYard = "Chapel Yard";
        public const string LanternBridge = "Lantern Bridge";
        public const string IvyMaze = "Ivy Maze";
        public const string ThornMaze = "Thorn Maze";
        public const string CrystalKeep = "Crystal Keep";
        public const string BriarKeep = "Briar Keep";
        public const string GhostCourt = "Ghost Court";
        public const string SlimeKingsHall = "Slime King's Hall";
        public const string SpiderDen = "Spider Den";
        public const string OldCrossing = "Old Crossing";

        // Old saves and the archived desktop player still contain pre-rename keys.
        static readonly Dictionary<string, string> LegacyNames = new Dictionary<string, string>
        {
            { "Scene1", LanternWood },
            { "Scene2", Eastwatch },
            { "Scene3", SunkenGrove },
            { "Scene4", BriarHollow },
            { "Scene kk", BellRuins },
            { "Scene tp", WaystoneHall },
            { "Scene House", ClockHouse },
            { "Scene Basement", ChapelYard },
            { "Scene Before Boss", LanternBridge },
            { "Scene Maze 1", IvyMaze },
            { "Scene Maze 2", ThornMaze },
            { "Scene Boss", CrystalKeep },
            { "Scene Boss 2", BriarKeep },
            { "Scene Boss-Andrew", GhostCourt },
            { "SlimeKingArea", SlimeKingsHall },
            { "Adam Scene", SpiderDen },
            { "Adam Scene small boss", OldCrossing },
        };

        internal static string Name(string scene) =>
            scene != null && LegacyNames.TryGetValue(scene, out var name) ? name : scene;

        internal static string BuildName(string scene)
        {
#if CINDERPORT_DESKTOP_PREVIEW
            foreach (var pair in LegacyNames)
                if (pair.Value == scene) return pair.Key;
#endif
            return scene;
        }

        internal static bool CanLoad(string scene) =>
            UnityEngine.Application.CanStreamedLevelBeLoaded(BuildName(scene));

        internal static bool IsArena(string scene) =>
            IsBoss(scene) || scene == "West Kiln" || scene == "Tide Shrine";

        internal static bool IsBoss(string scene) =>
            scene == CrystalKeep || scene == BriarKeep || scene == SlimeKingsHall ||
            scene == SpiderDen || scene == GhostCourt;

        internal static string Goal(string scene, int area, HarborProgress p, SupplyPack bag)
        {
            if (area == 1) return "Defeat the Kiln Warden.";
            if (area == 2) return "Defeat the Tide Oracle.";
            if (area >= 3)
            {
                int shore = area - 3;
                int mask = p.SignalMask(shore);
                if (mask == 3) return shore == 0 ? "Enter the West Kiln." : "Enter the Tide Shrine.";
                if (!p.HeraldCleared(shore * 2 + (mask == 0 ? 0 : 1)))
                    return mask == 0 ? "Defeat the spirit guarding Seal I." : "Defeat the spirit guarding Seal II.";
                return mask == 0 ? "Light the northern seal." : "Light the southern seal.";
            }
            if (scene == HarborPlaces.WaystoneHall)
            {
                if (p.stage == HarborProgress.Inland && !p.InlandCleared(4))
                    return "Use the Old Crossing waylight to reach Spider Den.";
                return p.NeedsLens ? "Take the waystone to Bell Ruins." : "Take the waystone to Lantern Wood.";
            }
            if (scene == HarborPlaces.OldCrossing)
                return p.InlandCleared(4) ? "Use the ferry or waystone to return." : "Cross east to Spider Den and defeat Brood Weaver.";
            if (p.stage >= HarborProgress.Legend)
            {
                int recipient=HarborPeople.MailHere(scene,p);
                return recipient>=0 ? "Optional mail   /   Visit "+HarborPeople.Name(recipient)+"." : HarborLore.Objective(p.stage);
            }
            if (p.stage == HarborProgress.Inland)
            {
                if (p.AllInlandCleared) return area == 0 ? "Return to Captain Mara with all five relics." : "Sail back to Cinderport and report to Mara.";
                string tally="Relics "+p.InlandCount+" / 5   /   ";
                if (area == 0) return tally+"Pick a route at South Pier.";
                if (scene==BellRuins && !p.InlandCleared(0)) return tally+"Visit Slime King's Hall.";
                if ((scene==BellRuins || scene==ChapelYard) && !p.InlandCleared(1))
                    return tally+(scene==BellRuins ? "Go west to Chapel Yard." : "Visit Ghost Court.");
                if (!p.InlandCleared(2))
                {
                    if (scene==Eastwatch) return tally+"Enter the hedge maze.";
                    if (scene==IvyMaze || scene==ThornMaze) return tally+"Find Lantern Bridge.";
                    if (scene==LanternBridge) return tally+"Visit Crystal Keep.";
                }
                if (!p.InlandCleared(3))
                {
                    if (scene==Eastwatch) return tally+"Find Sunken Grove.";
                    if (scene==SunkenGrove) return tally+"Head to Briar Hollow.";
                    if (scene==BriarHollow) return tally+"Visit Briar Keep.";
                }
                return tally+"Check the roads in your journal.";
            }
            if (p.NeedsSupplies)
            {
                if (scene != HarborGame.Home) return "Return to Lantern Wood for Orin.";
                if (bag.wood < 2) return bag.wood == 0 ? "Gather wood for the ferry.   0 / 2" : "Gather wood for the ferry.   1 / 2";
                if (bag.herbs == 0) return "Pick herbs for Orin.   0 / 1";
                return "Mend the boat with Orin by the pond.";
            }
            if (p.NeedsLetter) return scene == HarborGame.Home ? "Find Linn by the forest path." : "Return to Linn in Lantern Wood.";
            if (p.NeedsChart)
            {
                if (scene == HarborGame.Home) return "Take the east road to Eastwatch.";
                if (scene != HarborPeople.Crossing) return "Return to Nessa in Eastwatch.";
                if (bag.ore < 2) return bag.ore == 0 ? "Find ore for the compass.   0 / 2" : "Find ore for the compass.   1 / 2";
                return "Fix the compass with Nessa.";
            }
            if (p.NeedsPip && area == 0) return "Meet Pip by the lighthouse on Beacon Isle.";
            if (p.NeedsPip && scene == HarborPeople.Crossing) return "Sail from the northeast ferry sign.";
            if (p.NeedsLens)
            {
                switch (scene)
                {
                    case "Cinderport": return "Take the south ferry to Bell Ruins.";
                    case HarborPeople.Ruins: return "Enter Chapel Yard through the west arch.";
                    case HarborPeople.Yard: return "Enter the northeast house from below.";
                    case HarborPeople.House: return "Ask Fen for the spare lens.";
                    default: return "Sail to Bell Ruins from the ferry.";
                }
            }
            if (area < 0)
            {
                if (scene == HarborGame.Home || scene == HarborPeople.Crossing || scene == HarborPeople.Ruins ||
                    scene == HarborPeople.House) return "Use the ferry sign to reach Cinderport.";
                if (scene == HarborPeople.Yard) return "Take the house ferry to Cinderport.";
                return "Return to the ferry in Eastwatch.";
            }
            return HarborLore.Objective(p.stage);
        }
    }
}
