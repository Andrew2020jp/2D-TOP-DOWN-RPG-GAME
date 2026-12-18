using System;

namespace Cinderport
{
    // The names of playable tracks are also the case-sensitive StreamingAssets filenames.
    public enum HarborSong
    {
        Auto = -2, Native = -1,
        Beacon, Lamplight, Cinder, Saltglass, Ironheart, Undertow, Homecoming, Shanty,
        Rainwatch, Hearth, Moonvault, Oars, Starfall, Silverleaf, Shattertide, Victory,
        CrownBounce, VeilWaltz, BriarReel, SilkSnare, CopperPulse, Eclipse, Undertoll,
        EventHorizon, ThornDance, Breakers, Airmail, Starwake, Vigil, Soundings,
        Leafpost, Eastwind, Ropeline, Weft, Vespers, Wallflower, Caltrop,
        PaperSky, Facet, Parasol, Dovecote, Clockwork, Floodroot, Wildfruit,
        Greenhouse, CompassRose, Lace, Emberfall, Tidepool, OldOath, Perihelion,
        Camellia, Marginalia, Skyroom, Dewdrop, Palimpsest, CutStone, Drifter,
        Foundry, Anneal, ReedBeds, Ridgeline, Curtains, Unison, Spillway,
        Bedroll, Headway, Supper, RollCall, NoReply, BlueRoots, Sparklers,
        Sanddollar, Ravel, Signal, Sunfleck, Ballast, Starboard, Ford,
        FarVoices, Shiplist, StarAnvil, Germinate, Oathlight, FirstStep, NorthPool,
        ChainTide, StormTide, FreeSong
    }

    public static class HarborMusic
    {
        // The Last Vigil loops after 32 bars of 6/8. Two bars of low drums
        // and an answering roll can enter on any beat without restarting it.
        internal static float[] VigilDrums(int samples,int rate)
        {
            float[] mix=new float[samples];
            var noise=new Random(16);
            void Drum(double beat,double hz,double gain)
            {
                int start=(int)(beat*samples/12);
                double phase=0;
                for(int i=0;i<rate*.45;i++)
                {
                    double t=(double)i/rate;
                    phase+=2*Math.PI*hz*(1+.93*Math.Exp(-34*t))/rate;
                    double head=(noise.NextDouble()*2-1)*.42*Math.Exp(-67*t);
                    double body=(Math.Sin(phase)+.32*Math.Sin(phase*1.51))*Math.Exp(-12*t);
                    mix[(start+i)%samples]+=(float)((head+body)*gain*Math.Min(1,t*560)*Math.Min(1,(.45-t)*100));
                }
            }
            for(int bar=0;bar<12;bar+=6)
            {
                Drum(bar,64,.63);
                Drum(bar+2,122,.25);
                Drum(bar+3,78,.54);
                Drum(bar+4.5,103,.24);
                Drum(bar+5,122,.32);
            }
            Drum(10,158,.20);
            Drum(11.5,89,.37);
            // Preserve the accents when the roll overlaps the next downbeat.
            float peak=0;
            foreach(float sample in mix) peak=Math.Max(peak,Math.Abs(sample));
            if(peak>.92f)
                for(int i=0;i<mix.Length;i++) mix[i]*=.92f/peak;
            return mix;
        }

        // A room, shore or activity is a scene in its own right even while its host is loaded.
        // Keys are scene names so changing the build order cannot reassign a theme.
        static readonly (string scene, HarborSong song, string title)[] locations =
        {
            ("Main Menu", HarborSong.Beacon, "One Light Offshore"),
            ("Lantern Wood", HarborSong.Leafpost, "Letters in the Leaves"),
            ("Eastwatch", HarborSong.Eastwind, "A Kite over Eastwatch"),
            ("Old Crossing", HarborSong.Ropeline, "Two Tugs in the Fog"),
            ("Spider Den", HarborSong.Weft, "A Thread of Light"),
            ("Bell Ruins", HarborSong.Vespers, "Where the Bell Was"),
            ("Ivy Maze", HarborSong.Wallflower, "The Hedge Turns Left"),
            ("Thorn Maze", HarborSong.Caltrop, "Seven Thorns"),
            ("Lantern Bridge", HarborSong.PaperSky, "Lanterns on the Wind"),
            ("Crystal Keep", HarborSong.Facet, "Light through the Keep"),
            ("Slime King's Hall", HarborSong.Parasol, "The Crown Slips"),
            ("Chapel Yard", HarborSong.Dovecote, "The Doves Return"),
            ("Clock House", HarborSong.Clockwork, "Dust on the Pendulum"),
            ("Sunken Grove", HarborSong.Floodroot, "Roots in Blue Water"),
            ("Briar Hollow", HarborSong.Wildfruit, "Inkberry Waltz"),
            ("Briar Keep", HarborSong.Greenhouse, "The Vines Let Go"),
            ("Waystone Hall", HarborSong.CompassRose, "Find True North"),
            ("Ghost Court", HarborSong.Lace, "No One at Court"),
            ("Cinderport", HarborSong.Lamplight, "Lanterns on the Quay"),
            ("West Kiln", HarborSong.Emberfall, "After the Hammer"),
            ("Tide Shrine", HarborSong.Tidepool, "Steps beneath the Water"),
            ("Ashen Causeway", HarborSong.Cinder, "Ash and Iron"),
            ("Saltwind Reach", HarborSong.Saltglass, "The Saltglass Road"),
            ("Keelgrave", Companion(HarborCompanions.Kael), "Oars at Dawn"),
            ("Drowned Captain", HarborSong.OldOath, "A Boat without an Oar"),
            ("Starfall Vault", Companion(HarborCompanions.Luna), "Where Stars Fell"),
            ("Star Eater", HarborSong.Perihelion, "The Last Star in Orbit"),
            ("Thornheart", Companion(HarborCompanions.Aria), "Silverleaf"),
            ("Thorn Matron", HarborSong.Camellia, "Under the Fallen Blossoms"),
            ("The Brass Mug", HarborSong.Hearth, "A Seat by the Fire"),
            ("Chart Library", HarborSong.Marginalia, "Sparrows in the Margins"),
            ("Star House", HarborSong.Skyroom, "A Window Left Open"),
            ("Glass Garden", HarborSong.Dewdrop, "Dew on the Glass"),
            ("The Lost Archive", HarborSong.Palimpsest, "Beneath the Erasures"),
            ("Prism Mine", HarborSong.CutStone, "A Seam of Copper"),
            ("Driftglass Isle", HarborSong.Drifter, "Paper Sails"),
            ("Moonvault", HarborSong.Moonvault, "The Moon Below"),
            ("Bronze Works", HarborSong.Foundry, "All Hands to the Bellows"),
            ("Glassworks", HarborSong.Anneal, "Blue Flame, Clear Glass"),
            ("Reedwater Coast", HarborSong.ReedBeds, "Herons on the Sand"),
            ("Copperpine Ridge", HarborSong.Ridgeline, "High above the Sawmill"),
            ("Hushwick", HarborSong.Curtains, "Behind Closed Shutters"),
            ("The Drowned Choir", HarborSong.Unison, "The Choir Below"),
            ("Cinder Aqueduct", HarborSong.Spillway, "Water on Hot Stone"),
            ("Trail Camp", HarborSong.Bedroll, "Tea for Four"),
            ("The Sounding Sea", HarborSong.Headway, "Beyond the Buoys"),
            ("The Fourth Place", HarborSong.Supper, "A Place Still Set"),
            ("The Bell at Low Tide", HarborSong.RollCall, "One More on the Quay"),
            ("Where the Lantern Fell", HarborSong.NoReply, "The Unlit Path"),
            ("Lowglass", HarborSong.BlueRoots, "Five Lamps underground"),
            ("Lantern Revel", HarborSong.Sparklers, "Two Bells Together"),
            ("Saltglass Cay", HarborSong.Sanddollar, "Follow the Crab"),
            ("The Riven Gull", HarborSong.Ravel, "A Frayed Rope"),
            ("Beacon Reef", HarborSong.Signal, "Three Golden Arcs"),
            ("Amber Shoals", HarborSong.Sunfleck, "Tangerine Shallows"),
            ("The Sunken Hold", HarborSong.Ballast, "Down to the Keel"),
            ("Starlit Breakwater", HarborSong.Starboard, "Constellations in the Surf"),
            ("Lantern Ford", HarborSong.Ford, "The Water Carries Footsteps"),
            ("Echo Pines", HarborSong.FarVoices, "An Answer in the Pines"),
            ("The Keel Archive", HarborSong.Shiplist, "Names in the Timber"),
            ("The Star Forge", HarborSong.StarAnvil, "A Hammer Full of Stars"),
            ("The Seed Vault", HarborSong.Germinate, "Sleep until Spring"),
            ("The Last Ferry", HarborSong.Oathlight, "The Empty Landing"),
            ("The Beginning", HarborSong.FirstStep, "Before the First Bell"),
            ("Last Watch Atoll", HarborSong.NorthPool, "The Bell across the Water"),
        };

        public static int LocationCount => locations.Length;

        public static HarborSong ForScene(string name)
        {
            foreach (var entry in locations)
                if (entry.scene == name) return entry.song;
            return HarborSong.Native;
        }

        public static string Title(this HarborSong song)
        {
            foreach (var entry in locations)
                if (entry.song == song) return entry.title;
            return song switch
            {
                HarborSong.Ironheart => "Heart of the Kiln",
                HarborSong.Undertow => "Undertow",
                HarborSong.Homecoming => "All Home",
                HarborSong.Shanty => "The Sailing Song",
                HarborSong.Rainwatch => "Waiting in the Rain",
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
                HarborSong.ChainTide => "The Chain Strains",
                HarborSong.StormTide => "The Sea Answers",
                HarborSong.FreeSong => "An Unbroken Voice",
                HarborSong.Soundings => "Soundings in the Deep",
                _ => "Forest score"
            };
        }

        public static HarborSong Companion(int id) => id switch
        {
            HarborCompanions.Kael => HarborSong.Oars,
            HarborCompanions.Luna => HarborSong.Starfall,
            HarborCompanions.Aria => HarborSong.Silverleaf,
            _ => HarborSong.Hearth
        };

        public static bool Loops(this HarborSong song) => song != HarborSong.FreeSong && song != HarborSong.Victory && song != HarborSong.Shanty;
    }
}
