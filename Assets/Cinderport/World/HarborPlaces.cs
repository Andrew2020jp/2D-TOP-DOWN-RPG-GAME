using System.Collections.Generic;

namespace Cinderport
{
    public static class HarborPlaces
    {
        public const string Beginning = "The Beginning";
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

        // Boss exits stay under their arena's control, including the return to the hall.
        public static bool IsWaylightRoute(string scene, string destination) =>
            !IsArena(scene) && (scene == WaystoneHall || destination == WaystoneHall ||
                                scene == BellRuins || destination == BellRuins);

        // Full scenes, additive rooms and trials all pass their destination title.
        internal static string LoadingArt(string destination)
        {
            switch (destination)
            {
                case HarborWorld.AtollName: return "LoadingAtoll";
                case LanternWood: case IvyMaze: case LanternBridge:
                case "Copperpine Ridge": case "Echo Pines": case "Where the Lantern Fell":
                    return "LoadingWood";
                case Beginning: case Eastwatch: case "Saltwind Reach":
                case "Driftglass Isle": case "The Sounding Sea": case "Amber Shoals":
                case "Saltglass Cay": case "Beacon Reef":
                    return "LoadingCoast";
                case SunkenGrove: case OldCrossing: case "The Last Ferry": case "Lantern Ford":
                case "Cinder Aqueduct": case "The Sunken Hold":
                    return "LoadingGrove";
                case BriarHollow: case ThornMaze: case "Glass Garden":
                case "Thornheart": case "Thorn Matron":
                    return "LoadingBriar";
                case BellRuins: case ChapelYard: case "The Drowned Choir":
                case "The Bell at Low Tide": case "Keelgrave": case "Drowned Captain":
                    return "LoadingRuins";
                case "Ashen Causeway": case "Bronze Works": case "Glassworks": case "Prism Mine":
                    return "LoadingForge";
                case WaystoneHall: case ClockHouse: case "Chart Library": case "Star House":
                case "The Lost Archive": case "Moonvault": case "Starfall Vault":
                case "Star Eater": case "Starlit Breakwater": case "Lowglass":
                    return "LoadingStars";
                case "The Brass Mug": case "The Fourth Place": case "Hushwick":
                    return "LoadingInn";
                case "Reedwater Coast":
                    return "LoadingReeds";
                case "Trail Camp":
                    return "LoadingTrail";
                default:
                    return "LoadingHarbor";
            }
        }

        internal static string NextLanding(HarborProgress p)
        {
            if(!p.InlandCleared(0) || !p.InlandCleared(1)) return BellRuins;
            if(!p.InlandCleared(2) || !p.InlandCleared(3)) return Eastwatch;
            return !p.InlandCleared(4) ? OldCrossing : HarborWorld.Names[0];
        }

        internal static string NextKeep(HarborProgress p) =>
            !p.InlandCleared(0) ? SlimeKingsHall : !p.InlandCleared(1) ? GhostCourt :
            !p.InlandCleared(2) ? CrystalKeep : !p.InlandCleared(3) ? BriarKeep : SpiderDen;

        // Follow unfinished local branches first. Empty means use the local ferry.
        internal static string RelicExit(string scene,HarborProgress p)
        {
            switch(scene)
            {
                case BellRuins:
                    if(!p.InlandCleared(0)) return SlimeKingsHall;
                    if(!p.InlandCleared(1)) return ChapelYard;
                    if(!p.InlandCleared(2) || !p.InlandCleared(3)) return LanternWood;
                    return !p.InlandCleared(4) ? WaystoneHall : null;
                case ChapelYard: return !p.InlandCleared(1) ? GhostCourt : BellRuins;
                case ClockHouse: return !p.InlandCleared(1) ? ChapelYard : null;
                case LanternWood: return !p.AllInlandCleared ? Eastwatch : null;
                case Eastwatch:
                    if(!p.InlandCleared(2)) return IvyMaze;
                    if(!p.InlandCleared(3)) return SunkenGrove;
                    return !p.AllInlandCleared ? WaystoneHall : null;
                case IvyMaze: case ThornMaze: return !p.InlandCleared(2) ? LanternBridge : Eastwatch;
                case LanternBridge: return !p.InlandCleared(2) ? CrystalKeep : Eastwatch;
                case SunkenGrove: return !p.InlandCleared(3) ? BriarHollow : Eastwatch;
                case BriarHollow: return !p.InlandCleared(3) ? BriarKeep : SunkenGrove;
                case WaystoneHall:
                    if(!p.InlandCleared(4)) return OldCrossing;
                    return !p.InlandCleared(0) || !p.InlandCleared(1) ? BellRuins : LanternWood;
                case OldCrossing: return !p.InlandCleared(4) ? SpiderDen : null;
                default: return null;
            }
        }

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
            if(area==0 && (p.OnWatch || p.WatchOffer || p.bellmawFreed && p.stage==HarborProgress.Inland))
                return p.WatchGoal;
            if (p.stage==HarborProgress.Inland)
            {
                string tally="Roads "+p.InlandCount+" / 5   /   ";
                if(area==0) return p.AllInlandCleared ? "Five roads open. Meet Mara in Bell Square." :
                    tally+"South Pier > "+NextLanding(p)+" > "+NextKeep(p);
                if(IsBoss(scene)) return tally+"Leave the arena after the battle.";
                string next=RelicExit(scene,p);
                if(next==null) return tally+"Take the ferry to Cinderport.";
                if(next==IvyMaze) return tally+"Northeast maze > Lantern Bridge";
                if(next==LanternBridge) return tally+"Northwest exit > Lantern Bridge";
                if(next==SunkenGrove && scene==BriarHollow) return tally+"West trail > Sunken Grove";
                if(next==SunkenGrove) return tally+"South > Sunken Grove > Briar Hollow";
                if(next==BriarHollow) return tally+"Southeast > Briar Hollow > Briar Keep";
                if(next==OldCrossing) return tally+"South gate > Old Crossing > Spider Den";
                if(scene==WaystoneHall) return tally+(next==BellRuins ? "Stairs north > Bell Ruins" : "Southwest > Lantern Wood");
                return tally+"Go to "+next+".";
            }
            if (scene == HarborPlaces.WaystoneHall)
            {
                return p.NeedsLens ? "Climb the central stairs north to Bell Ruins." : "Use the southwest waylight to Lantern Wood.";
            }
            if (scene == HarborPlaces.OldCrossing)
                return p.InlandCleared(4) ? "Use the ferry or waystone to return." : "Cross east to Spider Den and defeat Brood Weaver.";
            if (p.stage >= HarborProgress.Legend)
            {
                int recipient=HarborPeople.MailHere(scene,p);
                return recipient>=0 ? "Optional mail   /   Visit "+HarborPeople.Name(recipient)+"." : HarborLore.Objective(p.stage);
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
