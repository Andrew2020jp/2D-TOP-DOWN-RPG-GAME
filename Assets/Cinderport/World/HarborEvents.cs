using UnityEngine;
namespace Cinderport
{
    public sealed partial class HarborWorld
    {
        internal const int EventBase=970;
        internal static readonly string[] EventNames={"The Sounding Sea","The Fourth Place","The Bell at Low Tide","Where the Lantern Fell","Lowglass","Lantern Revel"};
        internal static readonly Vector2[] EventSites={new Vector2(-30.5f,-31),new Vector2(0,-29),new Vector2(49,-4),new Vector2(0,20),new Vector2(-32.75f,24.8f),new Vector2(-4,-3)};
        internal static bool IsHarborEvent(int id)=>(uint)(id-EventBase)<EventNames.Length;
        internal bool MistAtPier {get;private set;}
        SpriteRenderer phantom;
        readonly SpriteRenderer[] fogBanks=new SpriteRenderer[10];
        void BuildHarborEvents()
        {
            var p=HarborGame.Instance.Progress;
            Sprite[] icons={HarborRebirthArt.SeaBuoy,HarborRebirthArt.ShipWake,HarborRebirthArt.SilkBanner,HarborArt.Prop(6),HarborArt.Trail(5),HarborArt.Prop(6)};
            for(int i=0;i<EventSites.Length;i++)
            {
                if(i==1 && !p.SupperDue || i==2 && p.journey && p.stage<HarborProgress.Shrine) continue;
                var at=EventSites[i];
                if(i==4)
                {
                    // Keep the hollow stone on the open verge above the orchard canopy.
                    var foot=at-Vector2.up*.23f;
                    Shadow(foot,1.02f,.26f);
                    Solidify(HarborArt.Place(transform,EventNames[i],icons[i],foot,1.23f,-11));
                    Glow(foot+Vector2.up*.88f,1.32f,new Color(.34f,.83f,1,.46f));
                    continue;
                }
                var icon=HarborArt.Place(transform,EventNames[i],icons[i],at-Vector2.up*.28f,i==1?.38f:1.25f,-4);
                // The buoy and the wake float at the pier's edge, where the water
                // already stops the hero. The banner and lamp posts stand on land.
                if(i>=2) Solidify(icon);
                Glow(at+Vector2.up*.5f,2.3f,new Color(.34f,.95f,1,.48f));
            }
            if(!p.SupperDue)return;
            phantom=HarborArt.Place(transform,"The Fourth Place",HarborArt.Market(11),new Vector2(-5,-34),5.4f,-10);
            phantom.color=new Color(.51f,1,1,.84f);
            for(int i=0;i<fogBanks.Length;i++)
                fogBanks[i]=Glow(Vector2.zero,8,Color.clear);
        }
        void CheckHarborEvents(ref float best,ref int nearest)
        {
            var g=HarborGame.Instance;
            var p=g.Progress;
            bool mist=!Inside && phantom && !p.SupperSolved && Vector2.Distance(TownPosition,EventSites[1])<10;
            if(mist && !MistAtPier)g.Interface.PlayChime();
            MistAtPier=mist;
            if(phantom)
            {
                phantom.transform.position=new Vector2(-5,-34+.16f*Mathf.Sin(Time.time));
                for(int i=0;i<fogBanks.Length;i++)
                {
                    var bank=fogBanks[i];
                    bank.enabled=mist;
                    if(!mist) continue;
                    bank.transform.position=new Vector2(-9+Mathf.Repeat(i*7+Time.time*.57f,18),-33+i*.98f);
                    bank.transform.localScale=new Vector3(15,3,1);
                    bank.sortingOrder=6;
                    bank.color=new Color(.62f,.88f,.92f,.32f);
                }
            }
            if(Inside)return;
            for(int i=0;i<EventSites.Length;i++)
            {
                if(i==1 && !p.SupperDue || i==2 && p.journey && p.stage<HarborProgress.Shrine) continue;
                float d=Vector2.Distance(TownPosition,EventSites[i]);
                if(d<best && d<1.48f){best=d;nearest=EventBase+i;}
            }
        }
    }
}
