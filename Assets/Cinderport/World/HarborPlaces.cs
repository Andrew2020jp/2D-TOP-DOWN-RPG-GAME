namespace Cinderport
{
    // Save and scene transitions always use the original Unity scene names.
    internal static class HarborPlaces
    {
        internal static string Name(string scene)
        {
            switch (scene)
            {
                case "Scene1": return "Lantern Wood";
                case "Scene2": return "Eastwatch";
                case "Scene3": return "Sunken Grove";
                case "Scene4": return "Briar Hollow";
                case "Scene kk": return "Bell Ruins";
                case "Scene tp": return "Waystone Hall";
                case "Scene House": return "Clock House";
                case "Scene Basement": return "Chapel Yard";
                case "Scene Before Boss": return "Lantern Bridge";
                case "Scene Maze 1": return "Ivy Maze";
                case "Scene Maze 2": return "Thorn Maze";
                case "Scene Boss": return "Crystal Keep";
                case "Scene Boss 2": return "Briar Keep";
                case "Scene Boss-Andrew": return "Ghost Court";
                case "SlimeKingArea": return "Slime King's Hall";
                case "Adam Scene": return "Old Crossing";
                case "Adam Scene small boss": return "Spider Den";
                default: return scene;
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
            if (scene == "Scene tp")
                return p.NeedsLens ? "Take the waystone to Bell Ruins." : "Take the waystone to Lantern Wood.";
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
