namespace Cinderport
{
    // The names of playable tracks are also the case-sensitive StreamingAssets filenames.
    public enum HarborSong
    {
        Auto = -2, Native = -1,
        Beacon, Lamplight, Cinder, Saltglass, Ironheart, Undertow, Homecoming, Shanty,
        Rainwatch, Hearth, Moonvault, Oars, Starfall, Silverleaf, Shattertide, Victory,
        CrownBounce, VeilWaltz, BriarReel, SilkSnare, CopperPulse, Eclipse, Undertoll,
        EventHorizon, ThornDance, Breakers, Airmail, Starwake, Vigil
    }

    public static class HarborMusic
    {
        public static string Title(this HarborSong song) => song switch
        {
            HarborSong.Beacon => "One Light Offshore",
            HarborSong.Lamplight => "Lanterns on the Quay",
            HarborSong.Cinder => "Ash and Iron",
            HarborSong.Saltglass => "The Saltglass Road",
            HarborSong.Ironheart => "Heart of the Kiln",
            HarborSong.Undertow => "Undertow",
            HarborSong.Homecoming => "All Home",
            HarborSong.Shanty => "The Sailing Song",
            HarborSong.Rainwatch => "Waiting in the Rain",
            HarborSong.Hearth => "A Seat by the Fire",
            HarborSong.Moonvault => "The Moon Below",
            HarborSong.Oars => "Oars at Dawn",
            HarborSong.Starfall => "Where Stars Fell",
            HarborSong.Silverleaf => "Silverleaf",
            HarborSong.Shattertide => "Shattertide",
            HarborSong.Victory => "Raise the Beacon",
            HarborSong.CrownBounce => "Bounce of the Crown",
            HarborSong.VeilWaltz => "Waltz of the Veil",
            HarborSong.BriarReel => "The Briar Reel",
            HarborSong.SilkSnare => "The Silken Snare",
            HarborSong.CopperPulse => "The Copper Pulse",
            HarborSong.Eclipse => "Eclipse Rite",
            HarborSong.Undertoll => "The Ferryman's Toll",
            HarborSong.EventHorizon => "Event Horizon",
            HarborSong.ThornDance => "Dance of Thorns",
            HarborSong.Breakers => "Shell and Storm",
            HarborSong.Airmail => "Airmail in a Gale",
            HarborSong.Starwake => "Starlit Wake",
            HarborSong.Vigil => "The Last Vigil",
            _ => "Forest score"
        };

        public static HarborSong Companion(int id) => id switch
        {
            HarborCompanions.Kael => HarborSong.Oars,
            HarborCompanions.Luna => HarborSong.Starfall,
            HarborCompanions.Aria => HarborSong.Silverleaf,
            _ => HarborSong.Hearth
        };

        public static bool Loops(this HarborSong song) => song != HarborSong.Victory && song != HarborSong.Shanty;
    }
}
