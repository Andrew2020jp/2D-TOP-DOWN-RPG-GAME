using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Cinderport
{
    // Persistent visible world changes unlocked by defeating each of the 7 bosses.
    // Wired by coordinator via BuildRebirth(), UpdateRebirth(ref best, ref nearest),
    // IsRebirth(id), RebirthLabel(id), and RebirthAction(id). Uses action IDs 500-549.
    public sealed partial class HarborWorld
    {
        public const int RebirthBase = 500;
        public const int RebirthEnd = 549;

        // 1. Slime King (Inland 0): Friendly little slimes
        const int RbSlimeRuins = 500;
        const int RbSlimePond = 501;
        const int RbSlimePort = 502;

        // 2. Brood Weaver / Spider Boss (Inland 4): Cleared road & caravan merchant
        const int RbCaravanCrossing = 506;
        const int RbCaravanDrover = 507;
        const int RbCaravanPort = 508;

        // 3. Dread Magistrate / Ghost Boss (Inland 1): Morning light & returning residents
        const int RbMorningKeeper = 512;
        const int RbMorningParish = 513;
        const int RbMorningClock = 514;
        const int RbMorningLantern = 515;

        // 4. Crystal Warden (Inland 2): Mine route signage & harvestable crystal/ore veins
        const int RbMineSignPort = 518;
        const int RbMineSurveyor = 519;
        const int RbCrystalPortA = 520;
        const int RbCrystalPortB = 521;
        const int RbMineSignBridge = 522;
        const int RbCrystalBridge = 523;
        const int RbCrystalEastwatch = 524;

        // 5. Briar Sovereign (Inland 3): Blooming gardens & dew blossoms
        const int RbBloomKeeper = 526;
        const int RbBloomPort = 527;
        const int RbBloomHollow = 528;
        const int RbBloomGrove = 529;

        // 6. Kiln Warden (stage >= Shrine): Forging scene & Masterwork Forge
        const int RbKilnAnvil = 532;
        const int RbKilnApprentice = 533;
        const int RbKilnBrazier = 534;

        // 7. Tide Oracle (stage >= Collect): New sea route ships & shipping lane changes
        const int RbSeaPilot = 538;
        const int RbSeaChart = 539;
        const int RbSeaBuoy = 540;

        const float RebirthReach = 1.85f;
        const float VeinRegrowSeconds = 75f;

        // Session cooldowns for harvestable rebirth crystal veins and dew bowers.
        static readonly Dictionary<int, float> rebirthCooldowns = new Dictionary<int, float>();

        sealed class RebirthSpot
        {
            internal int id, kind; // 0 = talk/service, 1 = slime, 2 = crystal vein, 3 = dew bower
            internal Vector2 point;
            internal SpriteRenderer body, glow;
            internal HarborNpcAnimator animator;
            internal bool outdoorPort, harvested;
        }

        sealed class FriendlySlime
        {
            internal SpriteRenderer body;
            internal Transform shadow;
            internal Vector2 home;
            internal bool crowned;
            internal float phase, speed, hopAmp, boost;
        }

        sealed class TradeShip
        {
            internal Transform root;
            internal SpriteRenderer hull, wake, lantern;
            internal Vector2 start, end;
            internal float phase, speed, bob;
        }

        sealed class DriftMote
        {
            internal SpriteRenderer sr;
            internal Vector2 origin;
            internal float phase, speed, sway, range;
            internal bool butterfly;
        }

        sealed class BobProp
        {
            internal Transform tr;
            internal Vector2 basePos;
            internal float phase, amp, speed;
            internal SpriteRenderer glow;
            internal float baseAlpha;
        }

        readonly List<RebirthSpot> rebirthSpots = new List<RebirthSpot>();
        readonly List<FriendlySlime> rebirthSlimes = new List<FriendlySlime>();
        readonly List<TradeShip> rebirthShips = new List<TradeShip>();
        readonly List<DriftMote> rebirthMotes = new List<DriftMote>();
        readonly List<BobProp> rebirthBobs = new List<BobProp>();
        Transform rebirthRoot;
        Vector2 kilnSparkOrigin;
        bool hasKilnSpark;
        float nextKilnSpark;

        public bool IsRebirth(int id) => id >= RebirthBase && id <= RebirthEnd;

        void BuildRebirth()
        {
            rebirthSpots.Clear();
            rebirthSlimes.Clear();
            rebirthShips.Clear();
            rebirthMotes.Clear();
            rebirthBobs.Clear();
            hasKilnSpark = false;

            if (area == 1 || area == 2 || !HarborGame.Instance) return;
            var p = HarborGame.Instance.Progress;
            if (p == null) return;

            string scene = area < 0 ? field : (area < Names.Length ? Names[area] : null);
            if (string.IsNullOrEmpty(scene)) return;

            rebirthRoot = new GameObject("Harbor Rebirth").transform;
            rebirthRoot.SetParent(transform, false);

            if (p.RebirthActive(HarborProgress.RebirthSlime)) BuildSlimeRebirth(scene);
            if (p.RebirthActive(HarborProgress.RebirthSpider)) BuildSpiderRebirth(scene);
            if (p.RebirthActive(HarborProgress.RebirthGhost)) BuildGhostRebirth(scene);
            if (p.RebirthActive(HarborProgress.RebirthCrystal)) BuildCrystalRebirth(scene);
            if (p.RebirthActive(HarborProgress.RebirthBriar)) BuildBriarRebirth(scene);
            if (p.RebirthActive(HarborProgress.RebirthKiln)) BuildKilnRebirth(scene);
            if (p.RebirthActive(HarborProgress.RebirthTide)) BuildTideRebirth(scene);
        }

        // ---------- shared placement helpers (never block entrances/exits) ----------

        int PropOrder => area < 0 ? 1 : -11;
        int ActorOrder => area < 0 ? 2 : -5;
        int ShadowOrder => area < 0 ? 0 : -25;

        SpriteRenderer PlaceRebirthSprite(string label, Sprite sprite, Vector2 pos, float scale, int order, Color? tint = null)
        {
            var sr = HarborArt.Place(rebirthRoot, label, sprite, pos, scale, order);
            if (tint.HasValue) sr.color = tint.Value;
            return sr;
        }

        SpriteRenderer PlaceRebirthShadow(Vector2 pos, float w, float h)
        {
            var sr = HarborArt.Place(rebirthRoot, "Rebirth Shadow", BossArt.Ellipse, pos, 1f, ShadowOrder);
            sr.color = new Color(.07f, .04f, .16f, .46f);
            sr.transform.localScale = new Vector3(w, h, 1f);
            return sr;
        }

        SpriteRenderer PlaceRebirthGlow(Vector2 pos, float size, Color color, int order = -9)
        {
            var sr = HarborArt.Place(rebirthRoot, "Rebirth Glow", BossArt.SoftDisc, pos, size, area < 0 ? 1 : order);
            sr.color = color;
            return sr;
        }

        void PlaceFootBlock(Vector2 pos, float w, float h, float lift = .24f)
        {
            if (area == 0 && pos.x < 100f)
                TownBlock(pos.x, pos.y + lift, w, h);
            else
                Block(pos.x, pos.y + lift, w, h);
        }

        RebirthSpot SpawnRebirthNpc(int actionId, string label, int artId, Vector2 pos, bool solid = true)
        {
            var sr = PlaceRebirthSprite(label, HarborArt.Resident(artId), pos, 1f, ActorOrder);
            var shadow = PlaceRebirthShadow(pos, .86f, .24f);
            if (solid) PlaceFootBlock(pos, .52f, .42f, .24f);
            HarborGaze.Wear(sr, artId);
            var anim = sr.gameObject.AddComponent<HarborNpcAnimator>();
            anim.Bind(artId, sr, shadow.transform, null);
            var spot = new RebirthSpot
            {
                id = actionId,
                kind = 0,
                point = pos,
                body = sr,
                animator = anim,
                outdoorPort = area == 0
            };
            rebirthSpots.Add(spot);
            return spot;
        }

        void SpawnFriendlySlime(Vector2 pos, bool crowned, Color tint, int actionId = -1)
        {
            // The sprite hops in place. Keep its footprint fixed on the paving
            // so a bounce never pushes the player or opens a gap in the path.
            if (area == 0)
                PlaceFootBlock(pos, crowned ? .76f : .60f, crowned ? .46f : .38f, crowned ? .23f : .19f);
            var shadow = PlaceRebirthShadow(pos, crowned ? .76f : .58f, .2f);
            var sr = PlaceRebirthSprite(crowned ? "Pebble-Crowned Slime" : "Friendly Slime",
                crowned ? HarborRebirthArt.CrownSlimeIdle : HarborRebirthArt.SlimeIdle,
                pos, crowned ? 1.05f : .82f, ActorOrder, tint);
            rebirthSlimes.Add(new FriendlySlime
            {
                body = sr,
                shadow = shadow.transform,
                home = pos,
                crowned = crowned,
                phase = Mathf.Repeat(pos.x * 1.37f + pos.y * 2.11f, 6.28f),
                speed = crowned ? 2.4f : 2.8f + Mathf.Repeat(Mathf.Abs(pos.x), .8f),
                hopAmp = crowned ? .22f : .16f
            });
            if (actionId >= RebirthBase)
            {
                rebirthSpots.Add(new RebirthSpot
                {
                    id = actionId,
                    kind = 1,
                    point = pos,
                    body = sr,
                    outdoorPort = area == 0
                });
            }
        }

        static Sprite HarvestArt(int kind, bool ready) => kind == 2
            ? (ready ? HarborArt.Supply(2) : HarborRebirthArt.CrystalVeinSpent)
            : (ready ? HarborRebirthArt.BloomBowerFull : HarborRebirthArt.BloomBowerPicked);

        void SpawnHarvestNode(int actionId, int kind, string label, Vector2 pos, Color glowColor)
        {
            bool ready = RebirthNodeReady(actionId);
            Sprite sprite = HarvestArt(kind, ready);
            PlaceRebirthShadow(pos, 1.1f, .3f);
            var glow = PlaceRebirthGlow(pos + Vector2.up * .45f, 1.9f, glowColor);
            glow.enabled = ready;
            var body = PlaceRebirthSprite(label, sprite, pos, 1f, PropOrder);
            Solidify(body);
            rebirthSpots.Add(new RebirthSpot
            {
                id = actionId,
                harvested = !ready,
                kind = kind,
                point = pos,
                body = body,
                glow = glow,
                outdoorPort = area == 0
            });
        }

        // ---------- 1. Slime King -> Friendly Little Slimes ----------

        void BuildSlimeRebirth(string scene)
        {
            var mint = new Color(.92f, 1f, .96f);
            var aqua = new Color(.78f, .96f, 1f);
            var peach = new Color(1f, .94f, .82f);

            if (scene == HarborPlaces.BellRuins)
            {
                SpawnFriendlySlime(new Vector2(10.8f, 2.8f), true, Color.white, RbSlimeRuins);
                SpawnFriendlySlime(new Vector2(8.6f, 2.2f), false, aqua);
                SpawnFriendlySlime(new Vector2(12.2f, 1.9f), false, mint);
                SpawnFriendlySlime(new Vector2(9.6f, 4.0f), false, peach);
                PlaceRebirthGlow(new Vector2(10.8f, 3.1f), 1.8f, new Color(.45f, 1f, .86f, .24f));
            }
            else if (scene == HarborPlaces.LanternWood)
            {
                SpawnFriendlySlime(new Vector2(-4.5f, .8f), true, Color.white, RbSlimePond);
                SpawnFriendlySlime(new Vector2(-5.5f, .1f), false, aqua);
                SpawnFriendlySlime(new Vector2(-3.6f, 1.4f), false, mint);
            }
            else if (area == 0)
            {
                SpawnFriendlySlime(new Vector2(-2.4f, -3.4f), true, Color.white, RbSlimePort);
                SpawnFriendlySlime(new Vector2(2.3f, -3.4f), false, aqua);
                SpawnFriendlySlime(new Vector2(1.8f, -24.5f), false, mint);
            }
        }

        // ---------- 2. Spider Boss -> Cleared Road & Caravan New Merchant ----------

        void BuildSpiderRebirth(string scene)
        {
            if (scene == HarborPlaces.OldCrossing)
            {
                // Cleared trade road lanterns leading east from the ferry toward Spider Den.
                Vector2[] roadLanterns = {
                    new Vector2(-3.2f, -3.2f),
                    new Vector2(1.4f, -1.6f),
                    new Vector2(8.8f, -1.1f),
                    new Vector2(13.8f, -.4f)
                };
                for (int i = 0; i < roadLanterns.Length; i++)
                {
                    var lp = roadLanterns[i];
                    Solidify(PlaceRebirthSprite("Road Lantern " + i, HarborArt.Market(10), lp, 1.35f, PropOrder));
                    var g = PlaceRebirthGlow(lp + Vector2.up * .95f, 2.4f, new Color(1f, .78f, .38f, .42f));
                    rebirthBobs.Add(new BobProp { tr = g.transform, basePos = g.transform.position, phase = i * 1.4f, amp = .03f, speed = 2.6f, glow = g, baseAlpha = .42f });
                }

                // Caravan camp north of the road center so passage stays wide open.
                var cartPos = new Vector2(4.2f, -.55f);
                PlaceRebirthShadow(cartPos, 2.7f, .52f);
                Solidify(PlaceRebirthSprite("Silk Caravan Cart", HarborRebirthArt.CaravanCart, cartPos, 1f, PropOrder));

                var bannerPos = new Vector2(2.3f, -.8f);
                Solidify(PlaceRebirthSprite("Caravan Silk Banner", HarborRebirthArt.SilkBanner, bannerPos, 1f, PropOrder));

                var cratesPos = new Vector2(6.5f, -.65f);
                PlaceRebirthShadow(cratesPos, 1.2f, .35f);
                Solidify(PlaceRebirthSprite("Caravan Cargo", HarborArt.Prop(7), cratesPos, 1.05f, PropOrder));

                SpawnRebirthNpc(RbCaravanCrossing, "Milo", 27, new Vector2(4.2f, -2.1f));
                SpawnRebirthNpc(RbCaravanDrover, "Toby", 29, new Vector2(6.6f, -2.2f));
            }
            else if (area == 0)
            {
                // Milo's Cinderport caravan depot in western Bell Square plaza.
                var cartPos = new Vector2(-7.8f, -2.1f);
                PlaceRebirthShadow(cartPos, 2.6f, .5f);
                Solidify(PlaceRebirthSprite("Harbor Caravan Cart", HarborRebirthArt.CaravanCart, cartPos, 1f, PropOrder));

                Solidify(PlaceRebirthSprite("Caravan Banner", HarborRebirthArt.SilkBanner, new Vector2(-9.6f, -2.3f), 1f, PropOrder));
                PlaceRebirthGlow(new Vector2(-7.8f, -.6f), 2.5f, new Color(1f, .76f, .38f, .35f));

                SpawnRebirthNpc(RbCaravanPort, "Milo", 27, new Vector2(-6.2f, -2.6f));
            }
        }

        // ---------- 3. Ghost Boss -> Morning Light & Returning Residents ----------

        void BuildGhostRebirth(string scene)
        {
            if (scene == HarborPlaces.ChapelYard)
            {
                // Warm the courtyard global light gently into golden morning daylight.
                foreach (var light in FindObjectsOfType<Light2D>())
                {
                    if (!light || light.lightType != Light2D.LightType.Global) continue;
                    light.color = Color.Lerp(light.color, new Color(1f, .94f, .80f), .68f);
                    light.intensity = Mathf.Max(light.intensity, .92f);
                }

                // Soft sunlit shafts and golden morning motes across the yard.
                Vector2[] beams = {
                    new Vector2(-4.2f, 2.4f),
                    new Vector2(2.4f, 1.2f),
                    new Vector2(9.2f, -.5f)
                };
                for (int i = 0; i < beams.Length; i++)
                {
                    var b = PlaceRebirthSprite("Morning Sunbeam " + i, HarborRebirthArt.Sunbeam, beams[i], 1.45f, 8);
                    b.color = new Color(1f, .95f, .72f, .42f);
                    rebirthBobs.Add(new BobProp { tr = b.transform, basePos = beams[i], phase = i * 1.9f, amp = .06f, speed = 1.2f, glow = b, baseAlpha = .42f });
                }
                for (int i = 0; i < 8; i++)
                {
                    var mp = new Vector2(-5f + i * 2.3f, -1.8f + (i % 3) * 2.1f);
                    var mote = PlaceRebirthSprite("Sun Mote " + i, BossArt.SoftDisc, mp, .24f, 9, new Color(1f, .92f, .62f, .65f));
                    rebirthMotes.Add(new DriftMote { sr = mote, origin = mp, phase = i * 1.1f, speed = .7f + (i % 3) * .2f, sway = .35f, range = .55f });
                }

                // Returning flowers & dawn memorial lantern facing Ghost Court.
                PlaceRebirthSprite("Dawn Flowers A", HarborArt.Prop(5), new Vector2(-.6f, 2.5f), .92f, 0);
                PlaceRebirthSprite("Dawn Flowers B", HarborArt.Prop(5), new Vector2(6.4f, .2f), .92f, 0);

                var pedestalPos = new Vector2(-1.8f, 3.6f);
                PlaceRebirthShadow(pedestalPos, .9f, .28f);
                var pedestal = PlaceRebirthSprite("Dawn Memorial Lantern", HarborRebirthArt.DawnPedestal, pedestalPos, 1f, PropOrder);
                Solidify(pedestal);
                var pedGlow = PlaceRebirthGlow(pedestalPos + Vector2.up * 1.1f, 3.0f, new Color(1f, .88f, .52f, .55f));
                rebirthBobs.Add(new BobProp { tr = pedGlow.transform, basePos = pedGlow.transform.position, phase = .6f, amp = .04f, speed = 2.1f, glow = pedGlow, baseAlpha = .55f });
                rebirthSpots.Add(new RebirthSpot { id = RbMorningLantern, kind = 0, point = pedestalPos, body = pedestal, glow = pedGlow });

                // Returning peaceful parishioners.
                SpawnRebirthNpc(RbMorningKeeper, "Maren", 16, new Vector2(1.8f, 1.8f));
                SpawnRebirthNpc(RbMorningParish, "Hollis", 31, new Vector2(8.8f, -1.2f));
            }
            else if (scene == HarborPlaces.ClockHouse)
            {
                // Strictly peaceful sunlit workshop visit (zero enemies in Clock House).
                var beamA = PlaceRebirthSprite("Workshop Sunbeam A", HarborRebirthArt.Sunbeam, new Vector2(-2.2f, -1.6f), 1.35f, 8);
                beamA.color = new Color(1f, .94f, .74f, .34f);
                var beamB = PlaceRebirthSprite("Workshop Sunbeam B", HarborRebirthArt.Sunbeam, new Vector2(9.2f, -2.2f), 1.35f, 8);
                beamB.color = new Color(1f, .94f, .74f, .34f);
                SpawnRebirthNpc(RbMorningClock, "Clara", 45, new Vector2(-.8f, -2.1f));
            }
            else if (scene == HarborPlaces.BellRuins)
            {
                // Soft golden morning light spilling through the west Chapel Yard arch.
                var spill = PlaceRebirthGlow(new Vector2(-13.8f, -1.8f), 4.8f, new Color(1f, .9f, .6f, .36f));
                rebirthBobs.Add(new BobProp { tr = spill.transform, basePos = spill.transform.position, phase = 0f, amp = .05f, speed = 1.4f, glow = spill, baseAlpha = .36f });
            }
        }

        // ---------- 4. Crystal Warden -> Mine Route Signage & Crystal/Ore Veins ----------

        void BuildCrystalRebirth(string scene)
        {
            var prismGlow = new Color(.42f, .86f, 1f, .44f);
            if (area == 0)
            {
                // Directional mine route signpost & surveyor in Copper Orchard leading toward the Prism Mine,
                // plus exposed harvestable crystal veins in Copper Orchard and West Bastion.
                var signPos = new Vector2(-28.8f, 20.6f);
                PlaceRebirthShadow(signPos, 1.0f, .28f);
                var sign = PlaceRebirthSprite("Crystal Mine Signpost", HarborRebirthArt.MineSign, signPos, 1.05f, PropOrder);
                var signGlow = PlaceRebirthGlow(signPos + Vector2.up * 1.15f, 2.2f, prismGlow);
                Solidify(sign);
                rebirthSpots.Add(new RebirthSpot { id = RbMineSignPort, kind = 0, point = signPos, body = sign, glow = signGlow, outdoorPort = true });

                SpawnRebirthNpc(RbMineSurveyor, "Garrick", 20, new Vector2(-30.5f, 20.6f));

                SpawnHarvestNode(RbCrystalPortA, 2, "Rich Crystal Vein", new Vector2(-47.2f, -3.4f), prismGlow);
                SpawnHarvestNode(RbCrystalPortB, 2, "Shimmering Ore Vein", new Vector2(-34.94f, 18.12f), prismGlow);
            }
            else if (scene == HarborPlaces.LanternBridge)
            {
                var signPos = new Vector2(2.5f, 3.8f);
                PlaceRebirthShadow(signPos, 1.0f, .28f);
                var sign = PlaceRebirthSprite("Crystal Waymarker", HarborRebirthArt.MineSign, signPos, 1.0f, PropOrder);
                Solidify(sign);
                var signGlow = PlaceRebirthGlow(signPos + Vector2.up * 1.1f, 2.1f, prismGlow);
                rebirthSpots.Add(new RebirthSpot { id = RbMineSignBridge, kind = 0, point = signPos, body = sign, glow = signGlow });

                SpawnHarvestNode(RbCrystalBridge, 2, "Prism Ore Seam", new Vector2(-2.6f, 3.6f), prismGlow);
            }
            else if (scene == HarborPlaces.Eastwatch)
            {
                SpawnHarvestNode(RbCrystalEastwatch, 2, "Exposed Crystal Seam", new Vector2(3.4f, 8.2f), prismGlow);
            }
        }

        // ---------- 5. Briar Sovereign -> Blooming Gardens ----------

        void BuildBriarRebirth(string scene)
        {
            var roseGlow = new Color(1f, .64f, .8f, .34f);
            Color[] bloomTints = {
                new Color(1f, .86f, .92f),
                new Color(1f, .95f, .78f),
                new Color(.93f, .86f, 1f)
            };

            void ScatterBlooms(Vector2[] beds, Vector2[] flies)
            {
                for (int i = 0; i < beds.Length; i++)
                    PlaceRebirthSprite("Briar Blossom " + i, HarborArt.Prop(5), beds[i], .95f + (i % 2) * .18f, area < 0 ? 0 : -22, bloomTints[i % bloomTints.Length]);
                for (int i = 0; i < flies.Length; i++)
                {
                    var bf = PlaceRebirthSprite("Garden Butterfly " + i, HarborRebirthArt.ButterflyOpen, flies[i], .95f, area < 0 ? 7 : 6);
                    rebirthMotes.Add(new DriftMote { sr = bf, origin = flies[i], phase = i * 1.7f, speed = 1.6f + (i % 2) * .4f, sway = .75f, range = .45f, butterfly = true });
                }
            }

            if (area == 0)
            {
                ScatterBlooms(
                    new[] {
                        new Vector2(24.2f, -1.2f), new Vector2(27.8f, -2.8f), new Vector2(31.8f, -1.6f),
                        new Vector2(26.6f, 2.2f), new Vector2(25.4f, 19.6f), new Vector2(30.6f, 19.8f)
                    },
                    new[] {
                        new Vector2(25.8f, -.6f), new Vector2(30.5f, -2.2f), new Vector2(28.2f, 20.6f)
                    });
                SpawnRebirthNpc(RbBloomKeeper, "Rowan", 10, new Vector2(26.2f, -2.0f));
                SpawnHarvestNode(RbBloomPort, 3, "Dew-Bloom Bower", new Vector2(28.5f, 19.6f), roseGlow);
            }
            else if (scene == HarborPlaces.BriarHollow)
            {
                ScatterBlooms(
                    new[] {
                        new Vector2(8.8f, -1.6f), new Vector2(12.0f, -1.8f), new Vector2(9.4f, .9f),
                        new Vector2(12.2f, 1.2f), new Vector2(5.2f, -.8f)
                    },
                    new[] {
                        new Vector2(10.5f, .2f), new Vector2(7.6f, -.4f)
                    });
                SpawnHarvestNode(RbBloomHollow, 3, "Briar-Bloom Bower", new Vector2(10.5f, -.8f), roseGlow);
            }
            else if (scene == HarborPlaces.SunkenGrove)
            {
                ScatterBlooms(
                    new[] {
                        new Vector2(.6f, 2.2f), new Vector2(3.8f, 2.2f), new Vector2(2.2f, 4.4f)
                    },
                    new[] {
                        new Vector2(2.2f, 3.6f)
                    });
                SpawnHarvestNode(RbBloomGrove, 3, "Sunlit Grove Blossoms", new Vector2(2.2f, 2.8f), roseGlow);
            }
        }

        // ---------- 6. Kiln Warden -> Forging Scene & Masterwork Forge ----------

        void BuildKilnRebirth(string scene)
        {
            if (area == 0)
            {
                // Outdoor Master Kiln Forging Scene in Ember Row courtyard directly south of Bram.
                var hearthPos = new Vector2(-29.0f, -2.35f);
                PlaceRebirthShadow(hearthPos, 2.2f, .52f);
                Solidify(PlaceRebirthSprite("Master Kiln Hearth", HarborRebirthArt.KilnHearth, hearthPos, 1.05f, PropOrder));
                var hearthGlow = PlaceRebirthGlow(hearthPos + Vector2.up * .7f, 3.8f, new Color(1f, .54f, .16f, .58f));
                rebirthBobs.Add(new BobProp { tr = hearthGlow.transform, basePos = hearthGlow.transform.position, phase = 0f, amp = .03f, speed = 5.2f, glow = hearthGlow, baseAlpha = .58f });

                var anvilPos = new Vector2(-29.0f, -3.75f);
                PlaceRebirthShadow(anvilPos, 1.45f, .36f);
                var anvil = PlaceRebirthSprite("Master Kiln Anvil", HarborRebirthArt.MasterAnvil, anvilPos, 1f, PropOrder);
                Solidify(anvil);
                var anvilGlow = PlaceRebirthGlow(anvilPos + Vector2.up * .85f, 1.9f, new Color(1f, .72f, .28f, .42f));
                rebirthSpots.Add(new RebirthSpot { id = RbKilnAnvil, kind = 0, point = anvilPos, body = anvil, glow = anvilGlow, outdoorPort = true });

                var troughPos = new Vector2(-30.9f, -3.55f);
                PlaceRebirthShadow(troughPos, 1.25f, .32f);
                Solidify(PlaceRebirthSprite("Quench Trough", HarborRebirthArt.QuenchTrough, troughPos, 1f, PropOrder));

                SpawnRebirthNpc(RbKilnApprentice, "Tamsin", 21, new Vector2(-27.3f, -3.6f));
                kilnSparkOrigin = anvilPos + Vector2.up * .95f;
                hasKilnSpark = true;
                nextKilnSpark = Time.time + 1.2f;
            }
            else if (scene == HarborWorld.Names[3]) // Ashen Causeway
            {
                var brazierPos = new Vector2(-9.5f, -3.0f);
                PlaceRebirthShadow(brazierPos, 1.4f, .36f);
                var brazier = PlaceRebirthSprite("Cooling Kiln Brazier", HarborRebirthArt.KilnHearth, brazierPos, .82f, PropOrder);
                Solidify(brazier);
                var bGlow = PlaceRebirthGlow(brazierPos + Vector2.up * .65f, 3.2f, new Color(1f, .62f, .22f, .52f));
                rebirthBobs.Add(new BobProp { tr = bGlow.transform, basePos = bGlow.transform.position, phase = 1.2f, amp = .03f, speed = 4.4f, glow = bGlow, baseAlpha = .52f });
                rebirthSpots.Add(new RebirthSpot { id = RbKilnBrazier, kind = 0, point = brazierPos, body = brazier, glow = bGlow });
            }
        }

        // ---------- 7. Tide Oracle -> New Sea Route Ships & Shipping Lanes ----------

        void BuildTideRebirth(string scene)
        {
            if (area == 0)
            {
                // Sea-Lane Pilot overlooking Tidewatch's eastern harbor & outer sea route.
                SpawnRebirthNpc(RbSeaPilot, "Corvus", 19, new Vector2(51.2f, -3.8f));

                // Shipping-Lane Chart Board on South Pier.
                var chartPos = new Vector2(6.4f, -25.8f);
                PlaceRebirthShadow(chartPos, 1.0f, .28f);
                var chart = PlaceRebirthSprite("Shipping-Lane Chart", HarborArt.Market(9), chartPos, 1.45f, PropOrder);
                var chartGlow = PlaceRebirthGlow(chartPos + Vector2.up * 1.15f, 2.1f, new Color(.35f, .92f, 1f, .38f));
                Solidify(chart);
                rebirthSpots.Add(new RebirthSpot { id = RbSeaChart, kind = 0, point = chartPos, body = chart, glow = chartGlow, outdoorPort = true });

                // Floating sea-lane lantern buoys in open water marking the restored & eastern routes.
                Vector2[] buoys = {
                    new Vector2(12.5f, -31.5f),
                    new Vector2(44.5f, -15.5f),
                    new Vector2(56.5f, -18.5f),
                    new Vector2(-14.5f, -31.5f)
                };
                for (int i = 0; i < buoys.Length; i++)
                {
                    var bp = buoys[i];
                    var sr = PlaceRebirthSprite("Sea-Lane Buoy " + i, HarborRebirthArt.SeaBuoy, bp, 1.05f, -22);
                    var g = PlaceRebirthGlow(bp + Vector2.up * .85f, 2.2f, new Color(.36f, .94f, 1f, .46f), -21);
                    rebirthBobs.Add(new BobProp { tr = sr.transform, basePos = bp, phase = i * 1.3f, amp = .08f, speed = 2.0f, glow = g, baseAlpha = .46f });
                }

                // Animated sailing trade cutters cruising in open harbor water (tile == 0).
                SpawnTradeShip(new Vector2(-17f, -34.5f), new Vector2(18f, -34.5f), 2.8f, .35f, 0f);
                SpawnTradeShip(new Vector2(16f, -16.2f), new Vector2(42f, -16.2f), 2.5f, .32f, .4f);
                SpawnTradeShip(new Vector2(-42f, -16.2f), new Vector2(-16f, -16.2f), 2.5f, .30f, .7f);
                SpawnTradeShip(new Vector2(43f, -26f), new Vector2(58f, -14f), 2.9f, .28f, .2f);
            }
            else if (scene == HarborWorld.Names[4]) // Saltwind Reach
            {
                var buoyPos = new Vector2(9.2f, -3.2f);
                var sr = PlaceRebirthSprite("Tide-Lane Signal Buoy", HarborRebirthArt.SeaBuoy, buoyPos, 1.1f, PropOrder);
                var g = PlaceRebirthGlow(buoyPos + Vector2.up * .9f, 2.6f, new Color(.34f, .96f, 1f, .52f));
                rebirthBobs.Add(new BobProp { tr = sr.transform, basePos = buoyPos, phase = .4f, amp = .07f, speed = 2.1f, glow = g, baseAlpha = .52f });
                rebirthSpots.Add(new RebirthSpot { id = RbSeaBuoy, kind = 0, point = buoyPos, body = sr, glow = g });

                // Distant trade cutter gliding calmly along the southern sea edge.
                SpawnTradeShip(new Vector2(-14f, -8.8f), new Vector2(14f, -8.8f), 2.2f, .26f, .15f);
            }
        }

        void SpawnTradeShip(Vector2 start, Vector2 end, float scale, float speed, float startPhase)
        {
            var host = new GameObject("Trade Ship").transform;
            host.SetParent(rebirthRoot, false);
            host.position = Vector2.Lerp(start, end, startPhase);
            var wake = HarborArt.Place(host, "Wake", HarborRebirthArt.ShipWake, new Vector2(-.65f, -.12f), 1.15f, -24);
            var hull = HarborArt.Place(host, "Sail", HarborArt.Market(11), Vector2.zero, scale, -22);
            var lamp = HarborArt.Place(host, "Prow Glow", BossArt.SoftDisc, new Vector2(.4f, .85f), 1.6f, -21);
            lamp.color = new Color(1f, .86f, .44f, .42f);
            rebirthShips.Add(new TradeShip
            {
                root = host,
                hull = hull,
                wake = wake,
                lantern = lamp,
                start = start,
                end = end,
                phase = startPhase,
                speed = speed,
                bob = startPhase * 6.28f
            });
        }

        // ---------- runtime tick (called from UpdateLocals) ----------

        void UpdateRebirth(ref float best, ref int nearest)
        {
            float dt = Time.deltaTime;
            if (dt > 0f && rebirthCooldowns.Count > 0)
            {
                var keys = new List<int>(rebirthCooldowns.Keys);
                for (int i = 0; i < keys.Count; i++)
                {
                    int k = keys[i];
                    float left = rebirthCooldowns[k] - dt;
                    if (left <= 0f) rebirthCooldowns.Remove(k);
                    else rebirthCooldowns[k] = left;
                }
            }

            if (!rebirthRoot) return;
            float now = Time.time;

            // Animate friendly little slimes.
            for (int i = 0; i < rebirthSlimes.Count; i++)
            {
                var s = rebirthSlimes[i];
                if (!s.body) continue;
                s.boost = Mathf.Max(0f, s.boost - dt * 2.5f);
                float cycle = Mathf.Repeat(now * s.speed + s.phase, 6.283f);
                float hop = Mathf.Max(0f, Mathf.Sin(cycle));
                float lift = (hop * hop) * (s.hopAmp + s.boost * .22f);
                s.body.sprite = lift > .08f
                    ? (s.crowned ? HarborRebirthArt.CrownSlimeHop : HarborRebirthArt.SlimeHop)
                    : (s.crowned ? HarborRebirthArt.CrownSlimeIdle : HarborRebirthArt.SlimeIdle);
                s.body.transform.position = new Vector3(s.home.x, s.home.y + lift, s.body.transform.position.z);
                if (s.shadow) s.shadow.localScale = new Vector3((s.crowned ? .76f : .58f) * (1f - lift * .7f), .2f * (1f - lift * .5f), 1f);
                if (player) s.body.flipX = player.position.x < s.home.x;
            }

            // Animate bobbing props & pulsing glows.
            for (int i = 0; i < rebirthBobs.Count; i++)
            {
                var b = rebirthBobs[i];
                if (!b.tr) continue;
                float wave = Mathf.Sin(now * b.speed + b.phase);
                b.tr.position = new Vector3(b.basePos.x, b.basePos.y + wave * b.amp, b.tr.position.z);
                if (b.glow)
                {
                    var c = b.glow.color;
                    c.a = Mathf.Clamp01(b.baseAlpha * (.82f + .18f * wave));
                    b.glow.color = c;
                }
            }

            // Animate sun motes & garden butterflies.
            for (int i = 0; i < rebirthMotes.Count; i++)
            {
                var m = rebirthMotes[i];
                if (!m.sr) continue;
                float t = now * m.speed + m.phase;
                float dx = Mathf.Sin(t) * m.sway;
                float dy = Mathf.Cos(t * .73f) * m.range;
                m.sr.transform.position = new Vector3(m.origin.x + dx, m.origin.y + dy, m.sr.transform.position.z);
                if (m.butterfly)
                {
                    m.sr.sprite = ((int)(now * 9f + m.phase * 4f) & 1) == 0
                        ? HarborRebirthArt.ButterflyOpen : HarborRebirthArt.ButterflyClosed;
                    m.sr.flipX = Mathf.Cos(t) < 0f;
                }
            }

            // Animate sailing trade ships along charted sea lanes.
            for (int i = 0; i < rebirthShips.Count; i++)
            {
                var ship = rebirthShips[i];
                if (!ship.root) continue;
                float legLen = Mathf.Max(1f, Vector2.Distance(ship.start, ship.end));
                ship.phase = Mathf.Repeat(ship.phase + (ship.speed * dt) / legLen, 2f);
                bool forward = ship.phase < 1f;
                float u = forward ? ship.phase : 2f - ship.phase;
                float smooth = Mathf.SmoothStep(0f, 1f, u);
                Vector2 pos = Vector2.Lerp(ship.start, ship.end, smooth);
                float bob = Mathf.Sin(now * 2.1f + ship.bob) * .08f;
                ship.root.position = new Vector3(pos.x, pos.y + bob, 0f);
                bool movingLeft = (forward ? ship.end.x - ship.start.x : ship.start.x - ship.end.x) < 0f;
                if (ship.hull) ship.hull.flipX = movingLeft;
                if (ship.wake)
                {
                    ship.wake.flipX = movingLeft;
                    ship.wake.transform.localPosition = new Vector3(movingLeft ? .65f : -.65f, -.12f, 0f);
                }
                if (ship.lantern)
                {
                    ship.lantern.transform.localPosition = new Vector3(movingLeft ? -.4f : .4f, .85f, 0f);
                    var c = ship.lantern.color;
                    c.a = .32f + .14f * Mathf.Sin(now * 3.1f + ship.bob);
                    ship.lantern.color = c;
                }
            }

            // Periodic anvil hammer sparks in Ember Row forging scene.
            if (hasKilnSpark && !Inside && now >= nextKilnSpark)
            {
                nextKilnSpark = now + 2.4f + Mathf.Repeat(now * 1.37f, 1.4f);
                if (player && Vector2.Distance(player.position, kilnSparkOrigin) < 15f)
                    BossArt.Burst(rebirthRoot, kilnSparkOrigin, new Color(1f, .86f, .34f), new Color(1f, .44f, .12f),
                        6, .6f, 2.0f, .03f, .07f, .45f, .35f);
            }

            if (!player) return;

            // Update interactive spots & find closest rebirth action.
            for (int i = 0; i < rebirthSpots.Count; i++)
            {
                var spot = rebirthSpots[i];
                if (spot.outdoorPort && Inside) continue;

                // Keep harvestable crystal veins / dew bowers visually synced with regrow state.
                if (spot.kind == 2 || spot.kind == 3)
                {
                    bool ready = RebirthNodeReady(spot.id);
                    if (spot.harvested == ready)
                    {
                        spot.harvested = !ready;
                        if (spot.body)
                        {
                            spot.body.sprite = HarvestArt(spot.kind, ready);
                            // A picked bower or spent vein blocks only where it is still drawn.
                            SpriteContour.Solid(spot.body);
                        }
                        if (spot.glow) spot.glow.enabled = ready;
                    }
                }

                float d = Vector2.Distance(player.position, spot.point + Vector2.up * .22f);
                if (spot.animator)
                {
                    spot.animator.Pose(spot.point, player.position.x < spot.point.x, d <= RebirthReach);
                    if (area < 0 && spot.body) spot.body.sortingOrder = player.position.y < spot.point.y + .38f ? -1 : 2;
                }
                if (d < best && d <= RebirthReach)
                {
                    best = d;
                    nearest = spot.id;
                }
            }
        }

        // ---------- labels & actions (500-549) ----------

        static bool RebirthNodeReady(int id) => !rebirthCooldowns.TryGetValue(id, out float left) || left <= 0f;
        static int RebirthNodeWait(int id) => rebirthCooldowns.TryGetValue(id, out float left) ? Mathf.CeilToInt(Mathf.Max(0f, left)) : 0;

        public string RebirthLabel(int id)
        {
            switch (id)
            {
                case RbSlimeRuins:
                case RbSlimePond:
                case RbSlimePort:
                    return "Greet pebble-crowned slime";
                case RbCaravanCrossing:
                case RbCaravanPort:
                    return "Trade with Milo   /   Caravan Market";
                case RbCaravanDrover:
                    return "Talk to Toby   /   Caravan Drover";
                case RbMorningKeeper:
                    return "Talk to Maren   /   Morning Blessing";
                case RbMorningParish:
                    return "Talk to Hollis";
                case RbMorningClock:
                    return "Talk to Clara";
                case RbMorningLantern:
                    return "Inspect Dawn Memorial Lantern";
                case RbMineSignPort:
                    return "Read Crystal Mine signpost";
                case RbMineSurveyor:
                    return "Talk to Garrick   /   Crystal Surveyor";
                case RbMineSignBridge:
                    return "Read Crystal waymarker";
                case RbCrystalPortA:
                case RbCrystalPortB:
                case RbCrystalBridge:
                case RbCrystalEastwatch:
                    return RebirthNodeReady(id) ? "Mine crystal vein" : "Crystal seam reforming (" + RebirthNodeWait(id) + "s)";
                case RbBloomKeeper:
                    return "Talk to Rowan   /   Briar Botanist";
                case RbBloomPort:
                case RbBloomHollow:
                case RbBloomGrove:
                    return RebirthNodeReady(id) ? "Gather Briar dew blossoms" : "Blossoms blooming (" + RebirthNodeWait(id) + "s)";
                case RbKilnAnvil:
                    return "Use Master Kiln Hearth   /   Masterwork Forge";
                case RbKilnApprentice:
                    return "Talk to Tamsin   /   Kiln Apprentice";
                case RbKilnBrazier:
                    return "Warm hands at Kiln Brazier";
                case RbSeaPilot:
                    return "Talk to Corvus   /   Sea-Lane Pilot";
                case RbSeaChart:
                    return "Read Shipping-Lane Ledger";
                case RbSeaBuoy:
                    return "Ring Tide-Lane Signal Buoy";
                default:
                    return "";
            }
        }

        public void RebirthAction(int id)
        {
            var g = HarborGame.Instance;
            if (!g || !g.Interface || !IsRebirth(id)) return;
            var ui = g.Interface;
            var p = g.Progress;

            switch (id)
            {
                // 1. Friendly Slimes
                case RbSlimeRuins:
                case RbSlimePond:
                case RbSlimePort:
                    GreetSlime(g, id);
                    return;

                // 2. Caravan Merchant & Drover
                case RbCaravanCrossing:
                case RbCaravanPort:
                    ui.OpenCaravanShop();
                    return;
                case RbCaravanDrover:
                    ui.ShowRebirthDialog("Toby", "Caravan Drover", HarborArt.Resident(29), 29, new[] {
                        "Not a single web across the axle since you drove out the Brood Weaver! We rolled straight through from the valley before noon.",
                        "Milo's cart carries rare forge gel, chitin, sparks and cinder shards—both here at Old Crossing and back in Bell Square."
                    });
                    return;

                // 3. Morning Watch Residents & Lantern
                case RbMorningKeeper:
                    ui.ShowRebirthDialog("Maren", "Morning Watch Keeper", HarborArt.Resident(16), 16, new[] {
                        "Look at the sunlight on these stones. Since the Dread Magistrate fell, the mist lifts before the first chapel bell.",
                        "Take a breath under the morning watch. Let the dawn mend your stride before you head back down the road."
                    }, "Accept blessing", () =>
                    {
                        HarborGame.RestoreStatus(false);
                        string note = "Morning Blessing restored HP, MP & Stamina!";
                        if (p.ClaimRebirth(HarborProgress.RebirthGhost))
                        {
                            int elixirs = g.Bag.AddCapped(HarborMarket.Elixir, 1);
                            if (elixirs == 0 && EconomyManager.Instance) EconomyManager.Instance.AddGold(20);
                            int xp = g.Growth.Earn(20);
                            note = elixirs > 0
                                ? "Morning Blessing!   +1 Sunburst Elixir" + (xp > 0 ? "   +" + xp + " XP" : "")
                                : "Morning Blessing!   +20 G" + (xp > 0 ? "   +" + xp + " XP" : "");
                            g.Save();
                        }
                        if (player)
                            BossArt.Burst(rebirthRoot ? rebirthRoot : transform, (Vector2)player.position + Vector2.up * .4f,
                                new Color(1f, .92f, .52f), Color.white, 14, .8f, 2.3f, .04f, .09f, .55f);
                        ui.PlayChime();
                        ui.Play();
                        g.Notify(note);
                    });
                    return;
                case RbMorningParish:
                    ui.ShowRebirthDialog("Hollis", "Returned Parishioner", HarborArt.Resident(31), 31, new[] {
                        "I hadn't walked through Chapel Yard in daylight since I was a boy. Even the moss looks golden today.",
                        "Niko's bell sounds twice as bright when you don't have to sprint past the old gate!"
                    });
                    return;
                case RbMorningClock:
                    ui.ShowRebirthDialog("Clara", "Dawn Visitor", HarborArt.Resident(45), 45, new[] {
                        "With the yard peaceful again, morning sun pours straight across Fen's clock faces. Every brass wheel glints at once.",
                        "No shadows pacing outside the door—just tea, ticking springs, and quiet company."
                    });
                    return;
                case RbMorningLantern:
                    if (PlayerHealth.Instance && !PlayerHealth.Instance.isDead)
                        PlayerHealth.Instance.RestoreLife(PlayerHealth.Instance.MaxLife, PlayerHealth.Instance.Life + 3, PlayerHealth.Instance.DefenseMultiplier);
                    g.RestoreMana(15f);
                    ui.PlayChime();
                    if (player)
                        BossArt.Burst(rebirthRoot ? rebirthRoot : transform, (Vector2)player.position + Vector2.up * .35f,
                            new Color(1f, .9f, .55f), Color.white, 10, .6f, 1.8f, .04f, .08f, .48f);
                    g.Notify("Dawn Memorial Lantern: 'Morning watch, at last.'   /   +3 HP, +15 MP");
                    return;

                // 4. Crystal Mine Signage, Surveyor & Veins
                case RbMineSignPort:
                    ui.ShowRebirthDialog("Mine Route Signpost", "Copper Orchard", HarborRebirthArt.MineSign, -1, new[] {
                        "COPPER ORCHARD SURVEY  —  The fall of the Crystal Warden shattered the deep ward beneath Cinderport's northern cliffs.",
                        "Fresh prism-ore seams now point north toward the Prism Mine trail, with crystal outcrops along Copper Orchard, West Bastion, and Lantern Bridge."
                    });
                    return;
                case RbMineSignBridge:
                    ui.ShowRebirthDialog("Crystal Waymarker", "Lantern Bridge", HarborRebirthArt.MineSign, -1, new[] {
                        "Following the shattered resonance from Crystal Keep, the main mineral vein runs straight beneath Cinderport's northern orchard.",
                        "Surveyor Garrick has posted crystal lanterns in Copper Orchard to mark the mine trail."
                    });
                    return;
                case RbMineSurveyor:
                    ui.ShowRebirthDialog("Garrick", "Crystal Surveyor", HarborArt.Resident(20), 20, new[] {
                        "When you toppled the Crystal Warden, every prism seam under the coast sang like a tuning fork!",
                        "I've staked the trail right here in Copper Orchard toward the deep mine. Feel free to chip any exposed crystal veins you spot."
                    }, p.RebirthClaimed(HarborProgress.RebirthCrystal) ? "Goodbye" : "Take ore sample", () =>
                    {
                        string note = null;
                        if (p.ClaimRebirth(HarborProgress.RebirthCrystal))
                        {
                            g.Bag.Add(2, 3);
                            g.Bag.AddMaterial(HarborArmory.Shard, 2);
                            int xp = g.Growth.Earn(15);
                            g.Save();
                            note = "Surveyor's Sample:   +3 Iron Ore, +2 Cinder Shards" + (xp > 0 ? "   +" + xp + " XP" : "");
                            ui.PlayChime();
                        }
                        ui.Play();
                        if (note != null) g.Notify(note);
                    });
                    return;
                case RbCrystalPortA:
                case RbCrystalPortB:
                case RbCrystalBridge:
                case RbCrystalEastwatch:
                    HarvestRebirthNode(g, id, true);
                    return;

                // 5. Blooming Gardens & Dew Bowers
                case RbBloomKeeper:
                    ui.ShowRebirthDialog("Rowan", "Briar Botanist", HarborArt.Resident(10), 10, new[] {
                        "One dewdrop fell from the old briar vines, and by sunrise the whole garden burst into rose and marigold!",
                        "Even Briar Hollow and Sunken Grove are bright with petals now. Stop by any dew-bloom bower to gather fresh herbs."
                    }, p.RebirthClaimed(HarborProgress.RebirthBriar) ? "Goodbye" : "Accept bouquet", () =>
                    {
                        string note = null;
                        if (p.ClaimRebirth(HarborProgress.RebirthBriar))
                        {
                            g.Bag.Add(1, 3);
                            int wards = g.Bag.AddCapped(HarborMarket.Ward, 1);
                            if (wards == 0 && EconomyManager.Instance) EconomyManager.Instance.AddGold(15);
                            int xp = g.Growth.Earn(15);
                            g.Save();
                            note = wards > 0
                                ? "Briar Bouquet:   +3 River Herbs, +1 Aegis Salve" + (xp > 0 ? "   +" + xp + " XP" : "")
                                : "Briar Bouquet:   +3 River Herbs, +15 G" + (xp > 0 ? "   +" + xp + " XP" : "");
                            ui.PlayChime();
                        }
                        ui.Play();
                        if (note != null) g.Notify(note);
                    });
                    return;
                case RbBloomPort:
                case RbBloomHollow:
                case RbBloomGrove:
                    HarvestRebirthNode(g, id, false);
                    return;

                // 6. Kiln Forging Scene & Masterwork Forge
                case RbKilnAnvil:
                    ui.OpenKilnForge();
                    return;
                case RbKilnApprentice:
                    ui.ShowRebirthDialog("Tamsin", "Kiln-Flame Apprentice", HarborArt.Resident(21), 21, new[] {
                        "Bram and I banked a living coal straight from West Kiln! It burns steady and golden instead of choking the quay.",
                        "Step up to the Master Kiln Hearth whenever you're ready—we can fold permanent ember-edge, plate, or balance masterworks into your gear."
                    }, "Open Masterwork Forge", () => ui.OpenKilnForge());
                    return;
                case RbKilnBrazier:
                    HarborGame.RestoreStatus(false);
                    ui.PlayChime();
                    if (player)
                        BossArt.Burst(rebirthRoot ? rebirthRoot : transform, (Vector2)player.position + Vector2.up * .4f,
                            new Color(1f, .72f, .24f), Color.white, 12, .7f, 2.2f, .04f, .09f, .52f);
                    g.Notify("The tamed kiln brazier warms the causeway.   /   Full HP, MP & Stamina");
                    return;

                // 7. Tide Sea-Lane Pilot, Ledger & Signal Buoy
                case RbSeaPilot:
                    ui.ShowRebirthDialog("Corvus", "Sea-Lane Pilot", HarborArt.Resident(19), 19, new[] {
                        "Ever since the Tide Oracle yielded, the black swells flattened to glass. Trade cutters are already running the harbor channels again!",
                        "We've lit lantern buoys off Tidewatch for the new Eastern Outer Sea Route. Check the ledger at South Pier to track every restored lane."
                    }, p.RebirthClaimed(HarborProgress.RebirthTide) ? "View Shipping Ledger" : "Claim Navigator's Cache", () =>
                    {
                        if (p.ClaimRebirth(HarborProgress.RebirthTide))
                        {
                            if (EconomyManager.Instance) EconomyManager.Instance.AddGold(20);
                            int draughts = g.Bag.AddCapped(HarborMarket.Draught, 1);
                            if (draughts == 0 && EconomyManager.Instance) EconomyManager.Instance.AddGold(12);
                            int xp = g.Growth.Earn(20);
                            g.Save();
                            ui.PlayChime();
                            ui.Play();
                            g.Notify(draughts > 0
                                ? "Navigator's Cache:   +20 G, +1 Gale Draught" + (xp > 0 ? "   +" + xp + " XP" : "")
                                : "Navigator's Cache:   +32 G" + (xp > 0 ? "   +" + xp + " XP" : ""));
                            return;
                        }
                        ui.ShowShippingLedger();
                    });
                    return;
                case RbSeaChart:
                    ui.ShowShippingLedger();
                    return;
                case RbSeaBuoy:
                    HarborGame.RestoreStatus(false);
                    ui.PlayChime();
                    if (player)
                        BossArt.Burst(rebirthRoot ? rebirthRoot : transform, (Vector2)player.position + Vector2.up * .4f,
                            new Color(.38f, .96f, 1f), Color.white, 12, .7f, 2.1f, .04f, .09f, .52f);
                    g.Notify("The tide bell answers cleanly across the calm lane.   /   Full HP, MP & Stamina");
                    return;
            }
        }

        void GreetSlime(HarborGame g, int id)
        {
            Vector2 fxAt = player ? (Vector2)player.position : Vector2.zero;
            for (int i = 0; i < rebirthSlimes.Count; i++)
            {
                rebirthSlimes[i].boost = 1f;
                if (rebirthSlimes[i].crowned) fxAt = rebirthSlimes[i].home;
            }
            BossArt.Burst(rebirthRoot ? rebirthRoot : transform, fxAt + Vector2.up * .45f,
                new Color(.48f, 1f, .86f), Color.white, 12, .7f, 2.1f, .04f, .09f, .5f);
            g.Interface.PlayChime();

            if (g.Progress.ClaimRebirth(HarborProgress.RebirthSlime))
            {
                g.Bag.AddMaterial(HarborArmory.Gel, 2);
                if (EconomyManager.Instance) EconomyManager.Instance.AddGold(10);
                int xp = g.Growth.Earn(15);
                g.Save();
                g.Interface.ShowRebirthDialog("Pebble-Crowned Slime", "Friendly Fellow", HarborRebirthArt.CrownSlimeHop, -1, new[] {
                    "*Bloop!* The tiny crowned slime hops proudly and sets a shiny river pebble and two drops of clear gel beside your boots.",
                    "Received +2 Slime Gel, +10 G" + (xp > 0 ? " and +" + xp + " XP!" : "!")
                });
                return;
            }

            if (PlayerHealth.Instance && !PlayerHealth.Instance.isDead)
                PlayerHealth.Instance.RestoreLife(PlayerHealth.Instance.MaxLife, PlayerHealth.Instance.Life + 2, PlayerHealth.Instance.DefenseMultiplier);
            g.RestoreMana(10f);
            g.Notify("*Bloop!* The friendly slime bounces happily beside you.   /   +2 HP, +10 MP");
        }

        void HarvestRebirthNode(HarborGame g, int id, bool crystal)
        {
            if (!RebirthNodeReady(id))
            {
                g.Notify((crystal ? "Crystal seam reforms in " : "Dew blossoms return in ") + RebirthNodeWait(id) + "s.");
                return;
            }
            rebirthCooldowns[id] = VeinRegrowSeconds;
            Vector2 at = player ? (Vector2)player.position : Vector2.zero;
            for (int i = 0; i < rebirthSpots.Count; i++)
                if (rebirthSpots[i].id == id) { at = rebirthSpots[i].point; break; }

            if (crystal)
            {
                int ore = g.Bag.Add(2, 2);
                int shard = g.Bag.AddMaterial(HarborArmory.Shard, 1);
                g.Progress.AddDust(2);
                g.Save();
                BossArt.Burst(rebirthRoot ? rebirthRoot : transform, at + Vector2.up * .45f,
                    new Color(.42f, .88f, 1f), Color.white, 14, .8f, 2.4f, .04f, .09f, .52f);
                g.Interface.PlayChime();
                g.Notify("Mined crystal vein:   +" + ore + " Iron Ore" +
                    (shard > 0 ? ", +1 Cinder Shard" : "") + ", +2 Skill Dust");
            }
            else
            {
                int herbs = g.Bag.Add(1, 2);
                if (PlayerHealth.Instance && !PlayerHealth.Instance.isDead)
                    PlayerHealth.Instance.RestoreLife(PlayerHealth.Instance.MaxLife, PlayerHealth.Instance.Life + 3, PlayerHealth.Instance.DefenseMultiplier);
                g.RestoreMana(12f);
                g.Save();
                BossArt.Burst(rebirthRoot ? rebirthRoot : transform, at + Vector2.up * .45f,
                    new Color(1f, .64f, .82f), new Color(1f, .92f, .65f), 14, .6f, 2.0f, .04f, .09f, .55f);
                g.Interface.PlayChime();
                g.Notify("Gathered Briar Dew:   +" + herbs + " River Herbs   /   +3 HP, +12 MP");
            }
        }
    }
}
