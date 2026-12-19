using System;

namespace Cinderport
{
    internal enum Toll { Peal, Breach, Sound, Undertow, Crosswake, TwinTide }

    // Coordinates relative to the bell in the middle of the quay. The map,
    // warning art, companion routing and damage use the same footprint.
    public readonly struct WatchPattern
    {
        internal const int NorthRow=5, HalfTiles=9;
        public const float HalfWidth=HalfTiles+.5f, HalfDepth=2.5f;
        public const float Waterline=NorthRow+.5f, BellY=Waterline-HalfDepth;
        public const float Offshore=Waterline+3.12f;
        internal const int Spouts=3;
        const float Spacing=HalfWidth*2/Spouts;
        internal readonly Toll note;
        internal readonly float x, y, radius, slope;
        internal readonly bool returning;
        internal const float WakeInterval=HalfWidth;

        internal WatchPattern(Toll note,int phase,float playerX,float playerY,bool left)
        {
            this.note=note;
            x=y=radius=slope=0;
            returning=false;
            if(note==Toll.Peal) return;
            if(note==Toll.Sound)
            {
                radius=2.1f+.12f*(phase-1);
                x=Math.Max(-8.45f,Math.Min(8.45f,playerX));
                y=Math.Max(-1.5f,Math.Min(1.5f,playerY));
                return;
            }
            if(note==Toll.Crosswake)
            {
                // Anchor a diagonal crest to the player's feet. The two strips
                // repeat across the quay so neither corner is a permanent refuge.
                slope=left ? -.91f : .91f;
                x=playerX;
                y=playerY;
                radius=phase==2 ? 2.45f : 2.72f;
                return;
            }
            // Always offer a reachable way out, even when the hero hugs an end.
            float side=Math.Abs(playerX)>4 ? -Math.Sign(playerX) : left ? -1 : 1;
            if(note==Toll.TwinTide)
            {
                radius=1.94f;
                if(Math.Abs(playerX)>2.86f) side=-Math.Sign(playerX);
                x=Math.Max(-5.8f,Math.Min(5.8f,playerX+side*2.86f));
                return;
            }
            radius=(note==Toll.Breach ? 2.25f : 2.05f)-.18f*(phase-1);
            x=playerX+side*(note==Toll.Breach ? 3.2f : 3.65f);
            x=Math.Min(HalfWidth-radius,Math.Max(-HalfWidth+radius,x));
        }

        // The second tide strikes the old passage, even if the player
        // moved away or a companion entered the lane between the two bells.
        WatchPattern(float passage)
        {
            note=Toll.TwinTide;
            x=passage;
            y=slope=0;
            radius=2.24f;
            returning=true;
        }

        internal WatchPattern ReturnTide()=>new WatchPattern(x);

        internal float WakeDistance(float u,float v)
        {
            float d=Math.Abs(u-x-slope*(v-y))%WakeInterval;
            return Math.Min(d,WakeInterval-d);
        }

        internal float SpoutX(int index)
        {
            float at=x+index*Spacing;
            return at>HalfWidth ? at-HalfWidth*2 : at;
        }

        internal bool Hits(float u,float v)
        {
            if(Math.Abs(u)>HalfWidth || Math.Abs(v)>HalfDepth) return false;
            if(note==Toll.Peal) return true;
            if(note==Toll.Crosswake) return WakeDistance(u,v)<=radius;
            if(note==Toll.TwinTide) return returning ? Math.Abs(u-x)<=radius : Math.Abs(u-x)>radius;
            if(note==Toll.Breach) return Math.Abs(u-x)>radius;
            if(note==Toll.Undertow) return (u-x)*(u-x)+v*v>radius*radius;
            for(int i=0;i<Spouts;i++)
            {
                float dx=u-SpoutX(i), dy=i==0 ? v-y : v;
                if(dx*dx+dy*dy<=radius*radius) return true;
            }
            return false;
        }
    }
}
