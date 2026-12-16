using System;

namespace Cinderport
{
    // Distances are measured along the locked shot. The same bowed edge is used
    // for the pixels, the guard cue and the swept contact test.
    internal readonly struct KnightWave
    {
        internal const float HalfSpan=1.25f, Sag=.72f, Slant=.38f, Speed=8.6f;
        internal readonly float range, start, end, focus, scale;
        internal float Span => HalfSpan*scale;
        internal readonly int sweep;
        internal float Travel => (range-start)/Speed;
        internal float Duration => focus+Travel;

        internal KnightWave(float targetDistance,float wallDistance,bool frenzy,float verticalAim,
            bool left=false,bool descending=false,bool eclipse=false)
        {
            scale=eclipse ? 1.9f : 1;
            range=targetDistance;
            // The local cross-axis points down when firing to the left.
            sweep=left==descending ? 1 : -1;
            // On the release frame the blade is horizontal. A steep shot
            // peels off nearer the hilt so the arc still touches the steel.
            const float tip=2.8f, span=1.1f;
            float slope=Math.Min(1,Math.Abs(verticalAim));
            float blade=slope>span/tip ? span/slope : tip;
            float side=blade*verticalAim*(left?1:-1);
            float reach=blade*(float)Math.Sqrt(1-slope*slope)+Edge(side/scale,sweep)*scale;
            start=Math.Min(Math.Min(tip,reach),range*.62f);
            end=Math.Min(wallDistance+(Sag+Slant)*scale,range+4.2f*scale);
            focus=eclipse ? .94f : descending ? (frenzy?.70f:.72f) : (frenzy?.79f:.90f);
        }

        static float Curve(float side) => Sag*side*side/(HalfSpan*HalfSpan);
        internal static float Edge(float side,int direction) => Curve(side)-direction*Slant*side/HalfSpan;
        internal static float Thickness(float side) => .06f+.26f*(1-Curve(side)/Sag);
        // Contact and the visible silver edge share the same scale and bow.
        internal float Lip(float side) => Edge(side/scale,sweep)*scale;
        float Depth(float side) => Thickness(side/scale)*scale;
        internal float Front(float remaining) => range-remaining*Speed;
        internal float UntilContact(float along,float side,float remaining) =>
            Math.Max(remaining-Travel,(along+Lip(side)-Front(remaining))/Speed);

        internal bool Swept(float along,float side,float previous,float current)
        {
            if(current>Travel || along<-.01f || Math.Abs(side)>Span) return false;
            float arrival=along+Lip(side);
            float from=previous>Travel ? 0 : Front(previous);
            return arrival>=from-Depth(side) && arrival<=Math.Min(end,Front(current))+.0001f;
        }

        // Both the player and the edge move between frames. Clip their shared
        // time interval before testing the arc, including at low frame rates.
        internal bool Crossed(float oldAlong,float oldSide,float along,float side,float previous,float current)
        {
            if(current>Travel) return false;
            if((oldAlong==along && oldSide==side) || previous<=current)
                return Swept(along,side,previous,current);
            float dt=previous-current, dx=along-oldAlong, dy=side-oldSide;
            float release=(previous-Travel)/dt;
            float enter=Math.Max(0,release), leave=Math.Min(1,(end-Front(previous))/(dt*Speed));
            if(dx>0) enter=Math.Max(enter,(-.01f-oldAlong)/dx);
            else if(dx<0) leave=Math.Min(leave,(-.01f-oldAlong)/dx);
            else if(along<-.01f) return false;
            if(dy!=0)
            {
                float a=(-Span-oldSide)/dy, b=(Span-oldSide)/dy;
                enter=Math.Max(enter,Math.Min(a,b));
                leave=Math.Min(leave,Math.Max(a,b));
            }
            else if(Math.Abs(side)>Span) return false;
            if(enter>leave) return false;

            float y0=oldSide+dy*enter, y1=oldSide+dy*leave;
            float g0=oldAlong+dx*enter+Lip(y0)-Front(previous-dt*enter);
            float g1=oldAlong+dx*leave+Lip(y1)-Front(previous-dt*leave);
            // At release, the swing also covers the distance to the tip.
            if(previous>Travel && enter==release && g0<=0) return true;
            // Distance from either edge is convex. The rear can only catch
            // the player at its maximum gap, the front at its minimum.
            if(g0 < -Depth(y0) && g1 < -Depth(y1)) return false;
            if(Math.Min(g0,g1)<=.0001f) return true;
            float bow=Curve((y1-y0)/scale)*scale;
            if(Math.Abs(g1-g0)>=bow) return false;
            float t=.5f+(g0-g1)/(2*bow);
            return g0+(g1-g0)*t-bow*t*(1-t)<=.0001f;
        }
    }
}
