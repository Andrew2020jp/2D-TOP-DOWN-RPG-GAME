using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborWorld
    {
        // Append pairs in save order. The scene owns each lamp's position and artwork.
        internal readonly struct WishPair
        {
            internal readonly string map, wish, reply, firstHint, secondHint;
            internal WishPair(string map, string firstHint, string wish, string secondHint, string reply)
            {
                this.map = map;
                this.firstHint = firstHint;
                this.wish = wish;
                this.secondHint = secondHint;
                this.reply = reply;
            }
            internal string Line(int side) => side == 0 ? wish : reply;
            internal string Hint(int side) => side == 0 ? firstHint : secondHint;
        }

        internal static readonly WishPair[] WishPairs = {
            new WishPair(HarborPlaces.LanternWood,
                "North of Orin", "Please let my duck ride the ferry.",
                "Southeast woods", "She can ride up front. I patched her seat."),
            new WishPair(HarborPlaces.Eastwatch,
                "West road", "I wish I could find Dad in this fog.",
                "South of the post", "Listen for the bees. I left a hive by his gate."),
            new WishPair(HarborPlaces.SunkenGrove,
                "North ridge", "Has anyone seen my mushroom basket?",
                "Southwest bend", "A family of mice is sailing it home."),
            new WishPair(HarborPlaces.BriarHollow,
                "Northwest bend", "I wish the thorns would let my song through.",
                "Southbound trail", "I heard it. I sang the last line with you."),
            new WishPair(HarborPlaces.IvyMaze,
                "Eastern bend", "Kit, leave a thread so I can follow you.",
                "North hedge", "I've run out of thread. Follow the little bows."),
            new WishPair(HarborPlaces.ThornMaze,
                "East fork", "Kit, the thorns tore my best coat.",
                "West fork", "Turn out your left pocket. I put a needle there."),
            new WishPair(HarborPlaces.LanternBridge,
                "South span", "I wish I could hear my sister sing again.",
                "North span", "Stand here when the west wind blows."),
            new WishPair(HarborPlaces.OldCrossing,
                "Northwest turn", "Could someone clear the webs by the ford?",
                "South bend", "Look closer. Each strand holds a drop of dawn."),
            new WishPair(HarborPlaces.BellRuins,
                "Northern gallery", "Yva, save a line for my little boat.",
                "Southeast corner", "I left a whole page. Where did you sail?"),
            new WishPair(HarborPlaces.ChapelYard,
                "West wall", "Niko, wake me before the morning bell.",
                "Northeast yard", "Come up to the tower. You can ring it.")
        };

        const int WishAction = 1100;
        int wishStart;
        (SpriteRenderer lamp, SpriteRenderer glow)[] wishLamps;
        static readonly Color WishTint = new Color(1f,.78f,.29f,.55f);
        static readonly Color ReplyTint = new Color(.36f,.99f,.95f,.55f);

        public static int FirstWishLight(string scene)
        {
            for (int i=0; i<WishPairs.Length; i++)
                if (WishPairs[i].map==scene) return 2*i;
            return -1;
        }

        internal static bool IsWishLight(int id) => (uint)(id-WishAction)<HarborProgress.WishLightCount;
        internal static string WishLightLabel(int id) => (id&1)==0 ? "Read a wish" : "Read a reply";

        internal bool TryWishTarget(out int id, out Vector2 at)
        {
            id=wishLamps==null ? -1 : HarborGame.Instance.Progress.MissingLight(wishStart);
            at=default;
            if (id<0) return false;
            var light=wishLamps[id-wishStart];
            if (!light.lamp || !light.glow) return false;
            at=light.glow.transform.position;
            return true;
        }

        void BuildWishLights()
        {
            if (area>=0) return;
            wishStart=FirstWishLight(field);
            if (wishStart<0) return;
            wishLamps=new (SpriteRenderer, SpriteRenderer)[2];
            for (int i=0; i<2; i++)
            {
                var lamp=SceneArt("Wish light "+(wishStart+i));
                if (!lamp) continue;
                if (HarborGame.Instance.Progress.HasReadLight(wishStart+i))
                {
                    lamp.enabled=false;
                    continue;
                }
                var halo=Glow(lamp.transform.position,1.8f,i==0 ? WishTint : ReplyTint);
                halo.sortingOrder=2;
                wishLamps[i]=(lamp,halo);
            }
            BuildEcho();
        }

        void CheckWishLights(ref float best, ref int nearest)
        {
            if (wishLamps==null) return;
            for (int i=0; i<2; i++)
            {
                var (lamp,glow)=wishLamps[i];
                if (!lamp) continue;
                // Only the picture bobs. The interaction radius stays on the marker.
                float phase=Mathf.Sin(Time.time*2.8f+i);
                Vector2 at=glow.transform.position;
                lamp.transform.position=new Vector3(at.x,at.y+.075f*phase,.58f);
                var tint=glow.color;
                tint.a=.52f+.14f*phase;
                glow.color=tint;
                float d=Vector2.Distance(player.position,at);
                lamp.sortingOrder=d<.76f ? -1 : 3;
                glow.sortingOrder=lamp.sortingOrder-1;
                if (d>=best || d>1.35f || !InlandCombat.LineOfSight(player.position,at,lamp.transform)) continue;
                best=d;
                nearest=WishAction+wishStart+i;
            }
        }

        internal void ReadWishLight(int action)
        {
            int id=action-WishAction, side=id-wishStart;
            if (action!=Nearby || wishLamps==null || (uint)side>=2 || !wishLamps[side].lamp) return;
            var game=HarborGame.Instance;
            var p=game.Progress;
            var bank=EconomyManager.Instance;
            if (!bank) return;
            int dust=p.skillDust;
            if (!p.TryReadLight(id,out bool paired)) return;
            int gold=paired ? Mathf.Min(HarborProgress.WishGold,int.MaxValue-bank.CurrentGold) : 0;
            if (gold>0) bank.AddGold(gold);
            game.Save();

            var (lamp,glow)=wishLamps[side];
            lamp.enabled=glow.enabled=false;
            wishLamps[side]=default;
            lamp.transform.position=glow.transform.position;
            if(paired) BuildEcho();
            BossArt.Burst(transform,lamp.transform.position,WishTint,ReplyTint,10,.4f,1.6f,.04f,.1f,.55f,order:8);
            game.Interface.PlayChime();
            var pair=WishPairs[id/2];
            string hint=paired ? "+"+gold+" gold   +"+(p.skillDust-dust)+" skill dust" :
                (side==0 ? "Reply" : "Wish")+"   /   "+pair.Hint(1-side);
            game.Interface.ShowWish(pair.Line(side),hint,paired);
        }
    }
}
