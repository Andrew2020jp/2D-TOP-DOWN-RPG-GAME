using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborWorld
    {
        public const int Outpost = 9;
        public const int CrossingPortal = 69;
        internal const int ThreadBell = 68;
        CrossingBells crossingBells;
        internal void RingThreadBell()
        {
            if (Nearby==ThreadBell && crossingBells && crossingBells.isActiveAndEnabled)
                crossingBells.Ring();
        }

        Vector2 outpostPoint;
        bool hasOutpost;
        Vector2 crossingPortalPoint;
        bool hasCrossingPortal;

        // Repurpose legacy Soldier_0 checkpoint NPCs into Cinderport Watch Outposts
        // (full status restore, field shop, checkpoint & waylight leveling) and add
        // waylights to revitalized old maps (Waystone Hall, Sunken Grove, Lantern Bridge).
        void BuildInland()
        {
            hasOutpost = false;
            hasCrossingPortal = false;
            if (area >= 0) return;

            if (field==HarborPlaces.OldCrossing)
            {
                PlacePaperBoat();
                crossingBells=GetComponentInChildren<CrossingBells>();
                if (crossingBells && crossingBells.isActiveAndEnabled)
                    crossingBells.SetReply(HarborGame.Instance.Progress.Replied(4));
            }

            foreach (var cp in FindObjectsOfType<CheckPoint>())
            {
                if (!cp || !cp.gameObject.activeInHierarchy) continue;
                Vector2 pos = cp.transform.position;
                // A legacy prefab can carry a second checkpoint on the same post.
                if (hasOutpost && pos == outpostPoint) continue;
                if (cp.TryGetComponent(out Animator anim)) anim.enabled = false;
                if (cp.TryGetComponent(out SpriteRenderer sr))
                {
                    sr.sprite = HarborArt.Market(9);
                    sr.color = Color.white;
                    sr.sortingOrder = 1;
                    cp.transform.localScale = new Vector3(1.38f, 1.38f, 1f);
                    // The soldier's old body box no longer matches the signpost.
                    foreach (var body in cp.GetComponents<Collider2D>())
                        if (!body.isTrigger) body.enabled = false;
                    Solidify(sr);
                }
                Shadow(pos, 1.05f, .30f);
                if (!hasOutpost)
                {
                    outpostPoint = pos;
                    hasOutpost = true;
                }
                PutLight(Outpost, pos, field + " Outpost", new Vector2(.32f, 1.48f));
            }

            if (!hasOutpost && (field == HarborPlaces.SunkenGrove || field == HarborPlaces.LanternBridge))
            {
                // The northern arrival is on the bridge centreline. Keep its width clear.
                // Leave a walking lane south of the sign all the way to Morel.
                Vector2 pos = field == HarborPlaces.SunkenGrove ? new Vector2(3.55f, 7.28f) : new Vector2(1.65f, 6.1f);
                Solidify(HarborArt.Place(transform, "Watch Outpost", HarborArt.Market(9), pos, 1.35f, 1));
                Shadow(pos, 1.02f, .28f);
                outpostPoint = pos;
                hasOutpost = true;
                PutLight(Outpost, pos, field + " Outpost", new Vector2(.32f, 1.48f));
            }

            if (field == HarborPlaces.WaystoneHall && HarborPlaces.CanLoad(HarborPlaces.OldCrossing))
            {
                crossingPortalPoint = new Vector2(-5.5f, -21.2f);
                hasCrossingPortal = true;
                var sign = HarborArt.Place(transform, "Old Crossing Stone", HarborArt.Market(9), crossingPortalPoint, 1.32f, 1);
                sign.color = new Color(.84f, .96f, 1f);
                Shadow(crossingPortalPoint, 1.0f, .28f);
                Solidify(sign);
                PutLight(CrossingPortal, crossingPortalPoint, "Old Crossing Gate", new Vector2(.32f, 1.45f));
            }
            if (hasOutpost || hasCrossingPortal) UpdateLights();
        }

        void UpdateInland(ref float best, ref int nearest)
        {
            if (area >= 0 || !player) return;
            if (paperBoat)
            {
                float d=Vector2.Distance(player.position,paperBoat.transform.position);
                if(d<best && d<1.52f) { best=d; nearest=CandleBoat; }
            }
            if (hasOutpost)
            {
                float d = Vector2.Distance(player.position, outpostPoint);
                if (d < best) { best = d; nearest = Outpost; }
            }
            if (crossingBells && crossingBells.isActiveAndEnabled)
            {
                float d=Vector2.Distance(player.position,crossingBells.Reach);
                if (d<best && d<1.55f) { best=d; nearest=ThreadBell; }
            }
            if (hasCrossingPortal)
            {
                float d = Vector2.Distance(player.position, crossingPortalPoint);
                if (d < best) { best = d; nearest = CrossingPortal; }
            }
        }
    }
}
