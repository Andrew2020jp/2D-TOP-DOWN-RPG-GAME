using System.Collections.Generic;
using UnityEngine;

namespace Cinderport
{
    internal static class WharfDetails
    {
        static Sprite creel, bobber, ripple, wake, launch;
        static readonly Color32[] Palette={
            new Color32(37,25,45,255),new Color32(113,62,44,255),new Color32(193,119,58,255),
            new Color32(255,202,105,255),new Color32(255,248,206,255),new Color32(232,76,56,255),
            new Color32(50,127,153,255),new Color32(104,217,208,255),new Color32(200,255,244,255)
        };
        // The gear sits on land. Mirror the rod toward the water on either bank.
        internal static Sprite Creel => creel ? creel : creel=SeasonArt.Paint("Creel",new[]{
            "..............oooo..",
            "............oo3oo.o.",
            "...........o33o...o.",
            "..........o32o....o.",
            ".........o32o.....o.",
            "........o32o......o.",
            ".......o32o.......o.",
            "....oooo2o.......o5o",
            "...o3223o........o4o",
            "..o3o..o3o........o.",
            ".ooooooooooo........",
            "o33333333333o.......",
            "o21212121212o.......",
            "o13223223221o.......",
            ".o212212212o........",
            ".o132232231o........",
            "..o1211211o.........",
            "...ooooooo.........."
        },"o12345678",Palette,0,21);
        internal static Sprite Bobber => bobber ? bobber : bobber=SeasonArt.Paint("Float",new[]{
            "..o..","..3..",".o5o.","o455o","o555o","o444o",".ooo."
        },"o12345678",Palette,0,14);
        internal static Sprite Ripple => ripple ? ripple : ripple=SeasonArt.Paint("Ripple",new[]{
            "......777...77.....","...78..........77..",".77..............7.",
            "7.................8",".87.............77.","...7887.....8777...",".......77777......."
        },"o12345678",Palette,.5f,19);
        internal static Sprite Wake => wake ? wake : wake=SeasonArt.Paint("Wake",new[]{
            "........77.77........",".......78...87.......",".....78.......77.....",
            "....87.........78....","..77.............78..",".8.................7.",
            "7...................7"
        },"o12345678",Palette,.5f,21);
        internal static Sprite Launch => launch ? launch : launch=SeasonArt.Paint("Island ferry",new[]{
            "........oo.......",".......o43o......","..ooooooooooooo..",
            ".o3333333333333o.",".o2666664666662o.",".o2666644666662o.",
            ".o2666444664662o.",".o2664444664462o.",".o2666664666662o.",
            ".o2633333333362o.",".o2663222223662o.",".o2777777777772o.",
            ".o2111111111112o.","..ooooooooooooo..",".......o21o......",
            ".......o21o......",".......o21o......",".......o11o......"
        },"o12345678",Palette,0,16);
    }

    public sealed partial class HarborWorld
    {
        struct FishingPool
        {
            public int id;
            public Vector2 at;
            public SpriteRenderer bobber, ripple, glow;
        }
        readonly List<FishingPool> fishingPools=new List<FishingPool>();

        void MarkPool(Frontier.Site site, SpriteRenderer gear, SpriteRenderer glow)
        {
            // The stage is translated when loaded. Keep both effects in its local space.
            Vector2 bank=wildRoot.transform.InverseTransformPoint(gear.transform.parent.position);
            int x=Mathf.RoundToInt(bank.x*.5f), y=Mathf.RoundToInt(bank.y*.5f);
            if(!Wild.FishingBank(x,y,out int side)) return;
            gear.flipX=side<0;
            var at=new Vector2(2*(x+side),bank.y);
            var ring=WildPlace("Pool ripple",WharfDetails.Ripple,at,1,-8);
            var bobber=WildPlace("Silverfin float",WharfDetails.Bobber,at,1,-7);
            fishingPools.Add(new FishingPool{id=site.id,at=at,bobber=bobber,ripple=ring,glow=glow});
        }

        void UpdatePools(HarborProgress progress)
        {
            foreach(var pool in fishingPools)
            {
                bool active=progress.CanHarvestWild(pool.id);
                pool.ripple.enabled=pool.bobber.enabled=pool.glow.enabled=active;
                if(!active) continue;
                float t=Time.time+pool.id*1.74f;
                float phase=Mathf.Repeat(t*.51f,1);
                float dip=Mathf.Max(0,1-Mathf.Abs(phase-.08f)*10);
                pool.bobber.transform.localPosition=pool.at+Vector2.up*(Mathf.Sin(t*3)*.042f-.14f*dip);
                pool.ripple.transform.localScale=Vector3.one*(.42f+phase*1.25f);
                pool.ripple.color=new Color(1,1,1,Mathf.Sin(phase*Mathf.PI)*.93f);
            }
        }
    }
}
