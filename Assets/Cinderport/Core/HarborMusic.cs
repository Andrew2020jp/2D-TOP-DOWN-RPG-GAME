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
        EventHorizon, ThornDance, Breakers, Airmail, Starwake, Vigil, Soundings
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
            HarborSong.Soundings => "Soundings in the Deep",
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
