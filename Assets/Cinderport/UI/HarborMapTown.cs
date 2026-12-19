using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        const int TownTexW = 336, TownTexH = 192;
        const int TownLandmarksPerPage = 6;
        const float TownMinX = -63f, TownMaxX = 63f, TownMinY = -36f, TownMaxY = 36f;

        struct TownBridge
        {
            public Vector2 worldPos;
            public bool horizontal;
        }

        static Sprite icoBridge;
        static string[] landmarkPinNames;
        static string[] landmarkShortTags;
        static readonly List<TownBridge> townBridges = new List<TownBridge>(16);

        // Shared town pin state: mapPinSpot (0..6) and mapPinLandmark (0..N-1) are mutually exclusive.
        int mapPinLandmark = -1;
        int townTab;
        int townLandmarkPage;
        Action mapCloseAction;
        int mapRowBtnCount;

        // HUD mini-chart town extensions (zero alloc in UpdateCompass).
        string shownCompassDistrict;
        int shownCompassQuest = int.MinValue;
        int shownCompassLandmark = int.MinValue;
        RectTransform compassLine2, compassWaypointDot;
        Image compassLine2Img, compassWaypointDotImg, compassLandmarkPin;

        // Full-screen town chart overlays (destroyed automatically by Clear).
        readonly List<RectTransform> townCourseSegs = new List<RectTransform>(8);
        readonly List<Vector2> townRouteScratch = new List<Vector2>(10);
        readonly List<Rect> townLabelRects = new List<Rect>(32);
        RectTransform townBridgeCallout, townBridgePill;
        TMP_Text townBridgeCalloutText;
        Image townExternalPinIcon;

        bool HasTownPin => customPin.HasValue || mapPinSpot >= 0 || mapPinLandmark >= 0;

        static int TownLandmarkCount()
        {
            return PortPlan.Anchors != null && PortPlan.Titles != null
                ? Mathf.Min(PortPlan.Anchors.Length, PortPlan.Titles.Length)
                : 0;
        }

        static string TownDistrictName(Vector2 p)
        {
            string d = PortPlan.District(p);
            return string.IsNullOrEmpty(d) ? "Cinderport" : d;
        }

        static Vector2 SafeWaypoint(Vector2 from, Vector2 goal)
        {
            Vector2 wp = PortPlan.Waypoint(from, goal);
            if (float.IsNaN(wp.x) || float.IsNaN(wp.y) || float.IsInfinity(wp.x) || float.IsInfinity(wp.y))
                return goal;
            return wp;
        }

        static bool IsBridgeWaypoint(Vector2 from, Vector2 goal, Vector2 wp)
        {
            return (wp - goal).sqrMagnitude > 2.25f && (wp - from).sqrMagnitude > 0.25f;
        }

        static string ShortTownTag(string title, int maxLen)
        {
            if (string.IsNullOrEmpty(title)) return "District";
            if (title.Length <= maxLen) return title;
            int cut = title.LastIndexOf(' ', maxLen);
            if (cut >= 4) return title.Substring(0, cut);
            return title.Substring(0, maxLen - 2) + "..";
        }

        static void EnsureTownSprites()
        {
            if (!icoBridge)
            {
                icoBridge = MakeGlyphSprite("bridge", new[] {
                    ".............",
                    "xxxxxxxxxxxxx",
                    "xwwwwwwwwwwwx",
                    "xwwwwwwwwwwwx",
                    "xxxwwwwwwwxxx",
                    "xwx..xxx..xwx",
                    "xwx.......xwx",
                    "xwx.......xwx",
                    "xxx.......xxx",
                    "............."
                }, "xw", new[] { 0x10152d, 0xffffff });
            }

            int n = TownLandmarkCount();
            if (n > 0 && (landmarkPinNames == null || landmarkPinNames.Length != n))
            {
                landmarkPinNames = new string[n];
                landmarkShortTags = new string[n];
                for (int i = 0; i < n; i++)
                {
                    string t = string.IsNullOrEmpty(PortPlan.Titles[i]) ? "District " + (i + 1) : PortPlan.Titles[i];
                    landmarkShortTags[i] = ShortTownTag(t, 14);
                    landmarkPinNames[i] = "Pin: " + ShortTownTag(t, 13);
                }
            }
        }

        static string TownLandmarkTitle(int index)
        {
            int n = TownLandmarkCount();
            if (index < 0 || index >= n) return "District";
            string t = PortPlan.Titles[index];
            return string.IsNullOrEmpty(t) ? "District " + (index + 1) : t;
        }

        static string TownLandmarkTag(int index)
        {
            EnsureTownSprites();
            if (landmarkShortTags != null && index >= 0 && index < landmarkShortTags.Length)
                return landmarkShortTags[index];
            return ShortTownTag(TownLandmarkTitle(index), 14);
        }

        static string TownLandmarkPinName(int index)
        {
            EnsureTownSprites();
            if (landmarkPinNames != null && index >= 0 && index < landmarkPinNames.Length)
                return landmarkPinNames[index];
            return "Pin: District";
        }

        void TraceTownRoute(Vector2 from, Vector2 goal, List<Vector2> outPts)
        {
            outPts.Clear();
            outPts.Add(from);
            Vector2 cur = from;
            for (int step = 0; step < 15; step++)
            {
                Vector2 next = SafeWaypoint(cur, goal);
                if ((next - goal).sqrMagnitude <= 2.25f) break;
                if ((next - cur).sqrMagnitude < 1f) break;
                bool seen = false;
                for (int j = 0; j < outPts.Count; j++)
                {
                    if ((outPts[j] - next).sqrMagnitude < 2.25f) { seen = true; break; }
                }
                if (seen) break;
                outPts.Add(next);
                cur = next;
            }
            outPts.Add(goal);
        }

        static bool FindFirstBridgeOnRoute(List<Vector2> pts, out Vector2 bridgeWorld)
        {
            bridgeWorld = Vector2.zero;
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1];
                int steps = Mathf.Clamp(Mathf.CeilToInt((b - a).magnitude * 1.5f), 2, 40);
                for (int s = 1; s <= steps; s++)
                {
                    Vector2 p = Vector2.Lerp(a, b, (float)s / steps);
                    if (PortPlan.Deck(p.x, p.y))
                    {
                        bridgeWorld = p;
                        return true;
                    }
                }
            }
            return false;
        }

        internal bool PinnedTownPoint(HarborWorld world, out Vector2 goal, out string label)
        {
            goal=default; label=null;
            if (world!=mapPinWorld || !HasTownPin) return false;
            return ResolveTownTarget(world,out goal,out label,out _,out _);
        }

        const int ShipyardCourse=701;

        bool ResolveTownTarget(HarborWorld world, out Vector2 targetPos, out string hudLabel, out bool isPin, out int targetCode)
        {
            if(customPin.HasValue)
            {
                targetPos=customPin.Value;
                hudLabel="My mark";
                isPin=true;
                targetCode=700;
                return true;
            }
            if (mapPinSpot >= 0 && mapPinSpot < 7)
            {
                targetPos = SpotPos(world, 0, mapPinSpot);
                hudLabel = TownPinNames[mapPinSpot];
                isPin = true;
                targetCode = 100 + mapPinSpot;
                return true;
            }
            int lCount = TownLandmarkCount();
            if (mapPinLandmark >= 0 && mapPinLandmark < lCount)
            {
                targetPos = HarborWorld.ActivePost(mapPinLandmark);
                hudLabel = TownLandmarkPinName(mapPinLandmark);
                isPin = true;
                targetCode = 400 + mapPinLandmark;
                return true;
            }
            isPin = false;
            return ResolveTownQuest(world,out targetPos,out hudLabel,out targetCode);
        }

        bool ResolveTownQuest(HarborWorld world,out Vector2 targetPos,out string hudLabel,out int targetCode)
        {
            if(world.FriendTarget(out targetPos,out hudLabel))
            {
                targetCode=3000+game.Progress.trackedFriend;
                return true;
            }
            if(world.ChronicleTarget(out targetPos,out hudLabel))
            {
                targetCode=2000+game.Progress.trackedChronicle*20+game.Progress.ChapterStep(game.Progress.trackedChronicle-1);
                return true;
            }
            var lead=HarborTales.Current(game.Progress);
            if(lead!=null)
            {
                targetPos=world.TaleDestination(lead);
                hudLabel=lead.room<0 ? lead.label : HarborWorld.RoomNames[lead.room==HarborWorld.ArchiveRoom?1:lead.room];
                targetCode=1000+game.Progress.trackedTale*10+game.Progress.TaleStep(game.Progress.trackedTale-1);
                return true;
            }
            if(game.Progress.OnWatch)
            {
                targetPos=HarborWorld.EventSites[0];
                hudLabel="Shipyard";
                targetCode=ShipyardCourse;
                return true;
            }
            int questSpot=TownQuestSpot();
            if (questSpot >= 0 && questSpot < 7)
            {
                targetPos = SpotPos(world, 0, questSpot);
                hudLabel = TownShortNames[questSpot];
                targetCode = questSpot;
                return true;
            }
            targetPos = PlayerWorldPos(world);
            hudLabel = "Explore";
            targetCode = 999;
            return false;
        }

        static readonly string[] DistrictTips = {
            "The Brass Mug is west of Mara. The Chart Library is east. Look for red doormats.",
            "Visit Bram to temper your equipment. Practice at the post southeast of the forge.",
            "Sera offers free rest. The Glass Garden welcomes visitors east of the apothecary.",
            "Rusk makes the signal lamps. Beyond the west gate lies the Ashen Causeway.",
            "Look for ore on the south bank. The gate to Saltwind Reach stands to the east.",
            "Visit Elin in the Star House beneath the blue dome. Ore lies on the hill behind it.",
            "Mia and Pella tend the orchard. Look beneath the apple trees for fallen wood.",
            "Meet Oat outside the mill. Find wood up the hill and mint along the south bank.",
            "Fold a wish with Finch at the west end of the market. Ferries leave from the south.",
            "Tarn works between the cranes. Gather fallen wood along the western quay.",
            "Find Pip beside the tower. Vela knows how to mend a lighthouse lens."
        };

        void BuildTownLandmarkEntries()
        {
            EnsureTownSprites();
            int total = TownLandmarkCount();
            int pages = Mathf.Max(1, (total + TownLandmarksPerPage - 1) / TownLandmarksPerPage);
            townLandmarkPage = Mathf.Clamp(townLandmarkPage, 0, pages - 1);
            int start = townLandmarkPage * TownLandmarksPerPage;
            int end = Mathf.Min(total, start + TownLandmarksPerPage);

            for (int i = start; i < end; i++)
            {
                Vector2 wp = HarborWorld.ActivePost(i);
                string title = TownLandmarkTitle(i);
                bool known = game.Progress.Visited(i);
                mapEntries.Add(new MapEntry
                {
                    id = i,
                    isLandmark = true,
                    title = title,
                    role = !known ? "Discover on foot" : game.AtLevelCap ? "Waylight / Rest" : "Waylight / Level up",
                    status = known ? "VISITED" : "UNVISITED",
                    statusColor = known ? Mint : Grey,
                    detail = DistrictTips[i],
                    chartTag = TownLandmarkTag(i),
                    worldPos = wp,
                    chartPos = WorldToChart(wp, 0, FullChartW, FullChartH),
                    hasWorldPos = true,
                    pinnable = true,
                    icon = HarborWorld.Lantern,
                    iconColor = known ? Color.white : Grey
                });
            }
        }

        static bool OverlapsAny(Rect r, List<Rect> list)
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i].Overlaps(r)) return true;
            return false;
        }

        static Vector2 FindFreeChartLabel(Vector2 anchor, float w, float h, float[] yOffsets, List<Rect> occupied, bool forceFallback)
        {
            float halfW = FullChartW * 0.5f - 4f;
            float halfH = FullChartH * 0.5f - 4f;
            float cx = Mathf.Clamp(anchor.x, -halfW + w * 0.5f, halfW - w * 0.5f);
            for (int i = 0; i < yOffsets.Length; i++)
            {
                float cy = Mathf.Clamp(anchor.y + yOffsets[i], -halfH + h * 0.5f, halfH - h * 0.5f);
                var r = new Rect(cx - w * 0.5f - 2f, cy - h * 0.5f - 1f, w + 4f, h + 2f);
                if (!OverlapsAny(r, occupied))
                {
                    occupied.Add(r);
                    return new Vector2(cx, cy);
                }
            }
            if (!forceFallback) return new Vector2(float.NaN, float.NaN);
            float fy = Mathf.Clamp(anchor.y + (anchor.y < -145f ? 19f : -18f), -halfH + h * 0.5f, halfH - h * 0.5f);
            occupied.Add(new Rect(cx - w * 0.5f - 2f, fy - h * 0.5f - 1f, w + 4f, h + 2f));
            return new Vector2(cx, fy);
        }

        void AddTownChartBackdropOverlays(RectTransform chartRt, HarborWorld world, Vector2 heroChart)
        {
            EnsureTownSprites();
            townLabelRects.Clear();

            // Reserve compass rose corner and player marker area so labels never cover them.
            townLabelRects.Add(new Rect(-314f, -174f, 58f, 58f));
            float youTagY = heroChart.y > 152f ? -18f : 18f;
            townLabelRects.Add(new Rect(heroChart.x - 16f, heroChart.y - 14f, 32f, 28f));
            townLabelRects.Add(new Rect(heroChart.x - 22f, heroChart.y + youTagY - 9f, 44f, 18f));

            // Reserve space for active tab's interactive marker icons first.
            for (int i = 0; i < mapEntries.Count; i++)
            {
                Vector2 cp = mapEntries[i].chartPos;
                townLabelRects.Add(new Rect(cp.x - 12f, cp.y - 12f, 24f, 24f));
            }

            // Crisp miniature bridge indicators at auto-detected canal spans.
            for (int i = 0; i < townBridges.Count; i++)
            {
                Vector2 bp = WorldToChart(townBridges[i].worldPos, 0, FullChartW, FullChartH);
                Panel(chartRt, bp.x, bp.y, 11f, 9f, Hex(0xffe1a0, 0.85f), icoBridge);
            }

            if (townTab == 1)
            {
                // On Landmarks tab: show the 7 Key Spots quietly in the background for orientation.
                int questSpot = TownQuestSpot();
                for (int i = 0; i < 7; i++)
                {
                    Vector2 sp = WorldToChart(SpotPos(world, 0, i), 0, FullChartW, FullChartH);
                    bool quest = i == questSpot;
                    Sprite ic = quest ? icoStar : i == 4 || i == 5 ? icoGate : i == HarborWorld.Ferry ? icoBoat : icoNpc;
                    Color col = quest ? Gold : i == HarborWorld.Ferry ? Hex(0x8cd7ff, 0.72f) : Hex(0xffefd0, 0.55f);
                    float sz = quest ? 14f : 10f;
                    Panel(chartRt, sp.x, sp.y, sz, sz, col, ic);
                }

                // Also show off-page landmarks as clickable compact dots (click jumps to that page and pins).
                int total = TownLandmarkCount();
                int start = townLandmarkPage * TownLandmarksPerPage;
                int end = Mathf.Min(total, start + TownLandmarksPerPage);
                for (int i = 0; i < total; i++)
                {
                    if (i >= start && i < end) continue;
                    int landmarkIdx = i;
                    Vector2 lp = WorldToChart(HarborWorld.ActivePost(i), 0, FullChartW, FullChartH);
                    var hit = Box(chartRt, "LandmarkOther " + i, lp.x, lp.y, 24f, 24f);
                    var hitImg = hit.gameObject.AddComponent<Image>();
                    hitImg.color = Color.clear;
                    hitImg.raycastTarget = true;
                    var btn = hit.gameObject.AddComponent<Button>();
                    btn.navigation = new Navigation { mode = Navigation.Mode.None };
                    btn.transition = Selectable.Transition.None;
                    btn.onClick.AddListener(() => OnOffPageLandmarkClicked(landmarkIdx));
                    var hover = hit.gameObject.AddComponent<MapHoverRelay>();
                    hover.onEnter = () => ShowTownLandmarkPreview(landmarkIdx);
                    bool pinned = mapPinLandmark == i;
                    Panel(hit, 0f, 0f, pinned ? 16f : 11f, pinned ? 16f : 11f,
                        pinned ? Gold : Hex(0x88a8c4, 0.78f), pinned ? icoPin : icoSeal);
                }
            }
        }

        void AddTownDistrictWatermarks(RectTransform chartRt)
        {
            if (townTab != 0) return;
            int n = TownLandmarkCount();
            float[] offsets = { 0f, 14f, -14f, 26f, -26f, 36f, -36f };
            for (int i = 0; i < n; i++)
            {
                Vector2 ap = WorldToChart(PortPlan.Anchors[i], 0, FullChartW, FullChartH);
                string tag = TownLandmarkTag(i);
                float tw = Mathf.Clamp(tag.Length * 6.0f + 10f, 44f, 98f);
                Vector2 pos = FindFreeChartLabel(ap, tw, 14f, offsets, townLabelRects, false);
                if (float.IsNaN(pos.x)) continue;
                var bg = Panel(chartRt, pos.x, pos.y, tw, 14f, Hex(0x0b1126, 0.56f));
                var lbl = Label(bg.transform, tag, 0f, 0f, tw - 4f, 13f, 9, Hex(0xebd8b0, 0.88f), TextAnchor.MiddleCenter, false);
                lbl.enableWordWrapping = false;
                lbl.overflowMode = TextOverflowModes.Ellipsis;
                lbl.fontSizeMin = 8f;
            }
        }

        void AddTownCourseWidgets(RectTransform chartRt)
        {
            townCourseSegs.Clear();
            for (int i = 0; i < 16; i++)
            {
                var seg = Panel(chartRt, 0f, 0f, 10f, 2.5f, Hex(0xffce72, 0.85f), icoDash).rectTransform;
                seg.gameObject.SetActive(false);
                townCourseSegs.Add(seg);
            }

            var callout = Box(chartRt, "Bridge Callout", 0f, 0f, 20f, 20f);
            Panel(callout, 0f, 0f, 16f, 16f, Gold, icoRing);
            Panel(callout, 0f, 0f, 12f, 10f, Cream, icoBridge);
            var pill = Panel(callout, 0f, 16f, 66f, 14f, Hex(0x10152d, 0.92f));
            Panel(pill.transform, 0f, -6.5f, 66f, 1f, Gold);
            townBridgeCalloutText = Label(pill.transform, "BRIDGE", 0f, 0f, 62f, 13f, 9, Gold, TextAnchor.MiddleCenter, true);
            townBridgeCalloutText.enableWordWrapping = false;
            townBridgePill = pill.rectTransform;
            townBridgeCallout = callout;
            townBridgeCallout.gameObject.SetActive(false);

            townExternalPinIcon = Panel(chartRt, 0f, 0f, 20f, 20f, Gold, icoPin);
            townExternalPinIcon.gameObject.SetActive(false);
        }

        void PlaceTownCourseAndPins(HarborWorld world)
        {
            for (int i = 0; i < townCourseSegs.Count; i++)
                if (townCourseSegs[i]) townCourseSegs[i].gameObject.SetActive(false);
            if (townBridgeCallout) townBridgeCallout.gameObject.SetActive(false);
            if (townExternalPinIcon) townExternalPinIcon.gameObject.SetActive(false);

            Vector2 heroPos = PlayerWorldPos(world);

            // Quest ring stays visible on both Key Spots and Landmarks tabs.
            if (mapQuestRing)
            {
                bool showQ=ResolveTownQuest(world,out var destination,out _,out _);
                mapQuestRing.gameObject.SetActive(showQ);
                if (showQ) mapQuestRing.anchoredPosition = WorldToChart(destination,0,FullChartW,FullChartH);
            }

            // Pin ring and optional cross-tab pin icon.
            bool hasPin = customPin.HasValue;
            Vector2 pinWorld = customPin ?? Vector2.zero;
            bool pinOnCurrentList = false;
            if (mapPinSpot >= 0 && mapPinSpot < 7)
            {
                hasPin = true;
                pinWorld = SpotPos(world, 0, mapPinSpot);
                pinOnCurrentList = townTab == 0;
            }
            else if (mapPinLandmark >= 0 && mapPinLandmark < TownLandmarkCount())
            {
                hasPin = true;
                pinWorld = HarborWorld.ActivePost(mapPinLandmark);
                int start = townLandmarkPage * TownLandmarksPerPage;
                pinOnCurrentList = townTab == 1 && mapPinLandmark >= start && mapPinLandmark < start + TownLandmarksPerPage;
            }

            if (mapPinRing)
            {
                mapPinRing.gameObject.SetActive(hasPin);
                if (hasPin) mapPinRing.anchoredPosition = WorldToChart(pinWorld, 0, FullChartW, FullChartH);
            }
            if (townExternalPinIcon)
            {
                bool showExt = hasPin && !pinOnCurrentList;
                townExternalPinIcon.gameObject.SetActive(showExt);
                if (showExt) townExternalPinIcon.rectTransform.anchoredPosition = WorldToChart(pinWorld, 0, FullChartW, FullChartH);
            }

            // Routed course line (active pin, else active quest target).
            bool hasCourse = ResolveTownTarget(world, out Vector2 goalWorld, out _, out bool isPin, out _);
            if (!hasCourse) return;

            TraceTownRoute(heroPos, goalWorld, townRouteScratch);
            int segCount = Mathf.Min(townRouteScratch.Count - 1, townCourseSegs.Count);
            Color leg1Col = isPin ? Hex(0xffce72, 0.92f) : Hex(0x79e5cf, 0.85f);
            Color leg2Col = isPin ? Hex(0xffce72, 0.56f) : Hex(0x79e5cf, 0.52f);
            for (int i = 0; i < segCount; i++)
            {
                var seg = townCourseSegs[i];
                if (!seg) continue;
                var img = seg.GetComponent<Image>();
                if (img) img.color = i == 0 ? leg1Col : leg2Col;
                Vector2 a = WorldToChart(townRouteScratch[i], 0, FullChartW, FullChartH);
                Vector2 b = WorldToChart(townRouteScratch[i + 1], 0, FullChartW, FullChartH);
                PlaceSegment(seg, a, b);
            }

            if (townBridgeCallout)
            {
                Vector2 calloutWorld = Vector2.zero;
                bool showCallout = false;
                bool isBridgeCrossing = false;
                if (!PortPlan.Deck(heroPos.x, heroPos.y) && FindFirstBridgeOnRoute(townRouteScratch, out Vector2 bridgePt) &&
                    (bridgePt - heroPos).sqrMagnitude > 4f && (bridgePt - goalWorld).sqrMagnitude > 4f)
                {
                    calloutWorld = bridgePt;
                    showCallout = true;
                    isBridgeCrossing = true;
                }
                else if (townRouteScratch.Count >= 3)
                {
                    calloutWorld = townRouteScratch[1];
                    showCallout = true;
                    isBridgeCrossing = PortPlan.Deck(calloutWorld.x, calloutWorld.y);
                }

                if (showCallout)
                {
                    Vector2 wpChart = WorldToChart(calloutWorld, 0, FullChartW, FullChartH);
                    // The route line remains visible when the next turn is under
                    // YOU or a sign. Never move the bridge marker off its bridge.
                    if (OverlapsAny(new Rect(wpChart.x - 8f, wpChart.y - 8f, 16f, 16f), townLabelRects)) return;
                    townBridgeCallout.gameObject.SetActive(true);
                    townBridgeCallout.anchoredPosition = wpChart;
                    townBridgePill.gameObject.SetActive(false);
                    float px = Mathf.Clamp(wpChart.x, -FullChartW * .5f + 37f, FullChartW * .5f - 37f);
                    for (int side = 1; side >= -1; side -= 2)
                    {
                        float py = wpChart.y + side * 17f;
                        if (Mathf.Abs(py) > FullChartH * .5f - 11f ||
                            OverlapsAny(new Rect(px - 35f, py - 8f, 70f, 16f), townLabelRects)) continue;
                        townBridgePill.anchoredPosition = new Vector2(px - wpChart.x, py - wpChart.y);
                        townBridgePill.gameObject.SetActive(true);
                        break;
                    }
                    if (townBridgeCalloutText)
                        townBridgeCalloutText.text = (isBridgeCrossing ? "BRIDGE " : "TURN ") + Bearings[BearingIndex(calloutWorld - heroPos)];
                }
            }
        }

        void BuildTownTabAndPager(Transform frame, int totalLandmarks)
        {
            // Two tab buttons right below the Inspector Card.
            string spotsLabel = "Key Spots (7)";
            string marksLabel = "Districts (" + game.Progress.VisitedCount + "/" + totalLandmarks + ")";
            AddTownSmallButton(frame, spotsLabel, 276f, 62f, 178f, 28f, townTab == 0, () => SwitchTownTab(0));
            AddTownSmallButton(frame, marksLabel, 460f, 62f, 178f, 28f, townTab == 1, () => SwitchTownTab(1));

            if (townTab == 1)
            {
                int pages = Mathf.Max(1, (totalLandmarks + TownLandmarksPerPage - 1) / TownLandmarksPerPage);
                if (pages > 1)
                {
                    AddTownSmallButton(frame, "< Prev", 248f, -220f, 122f, 28f, false, () => StepTownLandmarkPage(-1));
                    var pLbl = Label(frame, "Page " + (townLandmarkPage + 1) + " / " + pages, 368f, -220f, 108f, 24f, 13, Gold, TextAnchor.MiddleCenter, true);
                    pLbl.enableWordWrapping = false;
                    AddTownSmallButton(frame, "Next >", 488f, -220f, 122f, 28f, false, () => StepTownLandmarkPage(1));
                }
            }
        }

        Button AddTownSmallButton(Transform parent, string title, float x, float y, float w, float h, bool active, Action onClick)
        {
            var border = Panel(parent, x, y, w, h, active ? Gold : Hex(0x546b8b));
            var fill = Panel(border.transform, 0f, 0f, w - 4f, h - 4f, Color.white);
            fill.raycastTarget = true;
            var b = border.gameObject.AddComponent<Button>();
            b.targetGraphic = fill;
            var colors = b.colors;
            colors.normalColor = active ? Hex(0x2d4466) : Hex(0x182642);
            colors.highlightedColor = active ? Hex(0x3a5b82) : Hex(0x2b4f70);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = Hex(0x132038);
            colors.fadeDuration = 0.05f;
            b.colors = colors;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            var lbl = Label(border.transform, title, 0f, 0f, w - 10f, h - 4f, 13, active ? Gold : Cream, TextAnchor.MiddleCenter, true);
            lbl.enableWordWrapping = false;
            lbl.fontSizeMin = 10f;
            buttons.Add(b);
            b.onClick.AddListener(() =>
            {
                if (!b.isActiveAndEnabled || game.Busy) return;
                if (tap) sound.PlayOneShot(tap, 0.22f);
                onClick();
            });
            return b;
        }

        void SwitchTownTab(int nextTab)
        {
            nextTab = nextTab == 1 ? 1 : 0;
            if (townTab == nextTab) return;
            townTab = nextTab;
            if (townTab == 1 && mapPinLandmark >= 0)
                townLandmarkPage = mapPinLandmark / TownLandmarksPerPage;
            BuildMapScreen(mapCloseAction, true);
        }

        void StepTownLandmarkPage(int delta)
        {
            int total = TownLandmarkCount();
            int pages = Mathf.Max(1, (total + TownLandmarksPerPage - 1) / TownLandmarksPerPage);
            if (pages <= 1) return;
            townLandmarkPage = (townLandmarkPage + delta + pages) % pages;
            BuildMapScreen(mapCloseAction, true);
        }

        void OnOffPageLandmarkClicked(int landmarkIdx)
        {
            if (landmarkIdx < 0 || landmarkIdx >= TownLandmarkCount()) return;
            if (tap) sound.PlayOneShot(tap, 0.22f);
            TogglePin(landmarkIdx, true);
            townTab = 1;
            townLandmarkPage = landmarkIdx / TownLandmarksPerPage;
            BuildMapScreen(mapCloseAction, true);
        }

        void ShowTownLandmarkPreview(int landmarkIdx)
        {
            if (landmarkIdx < 0 || landmarkIdx >= TownLandmarkCount()) return;
            Vector2 wp = HarborWorld.ActivePost(landmarkIdx);
            Vector2 cp = WorldToChart(wp, 0, FullChartW, FullChartH);
            bool pinned = mapPinLandmark == landmarkIdx;
            if (mapSelectRing)
            {
                mapSelectRing.gameObject.SetActive(true);
                mapSelectRing.anchoredPosition = cp;
            }
            if (mapInspectTitle) mapInspectTitle.text = TownLandmarkTitle(landmarkIdx);
            if (mapInspectRole) mapInspectRole.text = "District (Page " + (landmarkIdx / TownLandmarksPerPage + 1) + ")";
            if (mapInspectStatus)
            {
                mapInspectStatus.text = pinned ? "PINNED" : game.Progress.Visited(landmarkIdx) ? "VISITED" : "UNVISITED";
                mapInspectStatus.color = pinned ? Ink : Mint;
            }
            if (mapInspectStatusBg) mapInspectStatusBg.color = pinned ? Gold : Blue;
            Vector2 heroPos = PlayerWorldPos(game ? game.World : null);
            Vector2 delta = wp - heroPos;
            float dist = delta.magnitude;
            if (mapInspectDist)
            {
                mapInspectDist.text = dist < 1.8f ? "Here" : Bearings[BearingIndex(delta)] + "  " + CachedDistance(dist);
                mapInspectDist.color = dist < 1.8f ? Mint : Cream;
            }
            if (mapInspectBody)
            {
                Vector2 nextWp = SafeWaypoint(heroPos, wp);
                string routeNote = IsBridgeWaypoint(heroPos, wp, nextWp)
                    ? "\nRoute: head " + Bearings[BearingIndex(nextWp - heroPos)] + " (" + CachedDistance((nextWp - heroPos).magnitude) + ") to the next turn."
                    : "";
                mapInspectBody.text = DistrictTips[landmarkIdx] + routeNote;
            }
            if (mapInspectHint)
            {
                mapInspectHint.text = pinned ? "Click to remove HUD pin." : "Click to pin this district on HUD.";
                mapInspectHint.color = pinned ? Gold : Mint;
            }
        }

        void TickTownMapShortcuts()
        {
            if (mapActiveArea != 0 || Time.frameCount <= changedAt) return;
            var pad = Gamepad.current;
            bool tabLeft = Input.GetKeyDown(KeyCode.Q) || (pad != null && pad.leftShoulder.wasPressedThisFrame);
            bool tabRight = Input.GetKeyDown(KeyCode.E) || (pad != null && pad.rightShoulder.wasPressedThisFrame);
            if (tabLeft && !tabRight)
            {
                if (tap) sound.PlayOneShot(tap, 0.22f);
                SwitchTownTab(0);
                return;
            }
            if (tabRight && !tabLeft)
            {
                if (tap) sound.PlayOneShot(tap, 0.22f);
                SwitchTownTab(1);
                return;
            }
            if (townTab == 1)
            {
                bool prevPage = Input.GetKeyDown(KeyCode.PageUp) || Input.GetKeyDown(KeyCode.LeftBracket);
                bool nextPage = Input.GetKeyDown(KeyCode.PageDown) || Input.GetKeyDown(KeyCode.RightBracket);
                if (prevPage != nextPage)
                {
                    if (tap) sound.PlayOneShot(tap, 0.22f);
                    StepTownLandmarkPage(nextPage ? 1 : -1);
                }
            }
        }

        // =====================================================================
        // PROCEDURAL MULTI-ISLAND TOWN CHART (BAKED FROM PortPlan)
        // =====================================================================

        static Sprite BuildTownChart()
        {
            const int w = TownTexW, h = TownTexH;
            int total = w * h;
            var px = new Color32[total];
            var land = new bool[total];
            var deck = new bool[total];
            var road = new bool[total];
            var isBridge = new bool[total];
            var waterDist = new int[total];
            townBridges.Clear();

            AreaBounds(0, out float minX, out float maxX, out float minY, out float maxY);
            float spanX = maxX - minX;
            float spanY = maxY - minY;

            // 1. Sample PortPlan geometry across [-63, 63] x [-36, 36].
            for (int y = 0; y < h; y++)
            {
                float wy = minY + (y + 0.5f) / h * spanY;
                int row = y * w;
                for (int x = 0; x < w; x++)
                {
                    float wx = minX + (x + 0.5f) / w * spanX;
                    int idx = row + x;
                    bool l = PortPlan.Land(wx, wy);
                    bool d = PortPlan.Deck(wx, wy);
                    land[idx] = l;
                    deck[idx] = d;
                    road[idx] = l && PortPlan.Road(wx, wy);
                    waterDist[idx] = (l || d) ? 0 : 999;
                }
            }

            // 2. Two-pass Manhattan distance transform for coastal bathymetry & shoreline foam.
            for (int y = 0; y < h; y++)
            {
                int row = y * w;
                for (int x = 0; x < w; x++)
                {
                    int idx = row + x;
                    int d = waterDist[idx];
                    if (d == 0) continue;
                    if (x > 0 && waterDist[idx - 1] + 1 < d) d = waterDist[idx - 1] + 1;
                    if (y > 0 && waterDist[idx - w] + 1 < d) d = waterDist[idx - w] + 1;
                    waterDist[idx] = d;
                }
            }
            for (int y = h - 1; y >= 0; y--)
            {
                int row = y * w;
                for (int x = w - 1; x >= 0; x--)
                {
                    int idx = row + x;
                    int d = waterDist[idx];
                    if (d == 0) continue;
                    if (x + 1 < w && waterDist[idx + 1] + 1 < d) d = waterDist[idx + 1] + 1;
                    if (y + 1 < h && waterDist[idx + w] + 1 < d) d = waterDist[idx + w] + 1;
                    waterDist[idx] = d;
                }
            }

            // 3. Detect bridge spans vs single-shore piers from connected components of over-water deck.
            var visited = new bool[total];
            var queue = new List<int>(128);
            var touch = new List<int>(64);
            for (int i = 0; i < total; i++)
            {
                if (visited[i] || !deck[i] || land[i]) continue;
                queue.Clear();
                touch.Clear();
                queue.Add(i);
                visited[i] = true;
                int minPx = w, maxPx = 0, minPy = h, maxPy = 0;
                float sumX = 0f, sumY = 0f;

                for (int qi = 0; qi < queue.Count; qi++)
                {
                    int cur = queue[qi];
                    int cx = cur % w, cy = cur / w;
                    if (cx < minPx) minPx = cx;
                    if (cx > maxPx) maxPx = cx;
                    if (cy < minPy) minPy = cy;
                    if (cy > maxPy) maxPy = cy;
                    sumX += cx;
                    sumY += cy;

                    bool touchesLand = false;
                    if (cx > 0)
                    {
                        int n = cur - 1;
                        if (land[n]) touchesLand = true;
                        else if (deck[n] && !visited[n]) { visited[n] = true; queue.Add(n); }
                    }
                    if (cx + 1 < w)
                    {
                        int n = cur + 1;
                        if (land[n]) touchesLand = true;
                        else if (deck[n] && !visited[n]) { visited[n] = true; queue.Add(n); }
                    }
                    if (cy > 0)
                    {
                        int n = cur - w;
                        if (land[n]) touchesLand = true;
                        else if (deck[n] && !visited[n]) { visited[n] = true; queue.Add(n); }
                    }
                    if (cy + 1 < h)
                    {
                        int n = cur + w;
                        if (land[n]) touchesLand = true;
                        else if (deck[n] && !visited[n]) { visited[n] = true; queue.Add(n); }
                    }
                    if (touchesLand) touch.Add(cur);
                }

                if (queue.Count < 4 || touch.Count < 2) continue;

                // Cluster shore-touching pixels within Chebyshev distance 2; >= 2 clusters means a bridge across water.
                var tVis = new bool[touch.Count];
                var tQueue = new List<int>(touch.Count) { 0 };
                tVis[0] = true;
                for (int qi = 0; qi < tQueue.Count; qi++)
                {
                    int a = touch[tQueue[qi]];
                    int ax = a % w, ay = a / w;
                    for (int j = 0; j < touch.Count; j++)
                    {
                        if (tVis[j]) continue;
                        int b = touch[j];
                        if (Mathf.Abs((b % w) - ax) <= 2 && Mathf.Abs((b / w) - ay) <= 2)
                        {
                            tVis[j] = true;
                            tQueue.Add(j);
                        }
                    }
                }

                if (tQueue.Count < touch.Count)
                {
                    for (int qi = 0; qi < queue.Count; qi++) isBridge[queue[qi]] = true;
                    float avgX = sumX / queue.Count;
                    float avgY = sumY / queue.Count;
                    townBridges.Add(new TownBridge
                    {
                        worldPos = new Vector2(minX + (avgX + 0.5f) / w * spanX, minY + (avgY + 0.5f) / h * spanY),
                        horizontal = (maxPx - minPx) >= (maxPy - minPy)
                    });
                }
            }

            // 4. Paint sea, shoreline foam, islands, seawalls, cobbled roads, timber bridges and piers.
            int[] sea = { 0x102240, 0x142d52, 0x183a64, 0x1e4c76, 0x246188 };
            for (int y = 0; y < h; y++)
            {
                float wy = minY + (y + 0.5f) / h * spanY;
                int row = y * w;
                for (int x = 0; x < w; x++)
                {
                    float wx = minX + (x + 0.5f) / w * spanX;
                    int idx = row + x;
                    bool l = land[idx];
                    bool d = deck[idx];

                    if (!l && !d)
                    {
                        int wd = waterDist[idx];
                        float wave = Mathf.PerlinNoise((wx + 70f) * 0.14f, (wy + 45f) * 0.30f);
                        int sIdx = Mathf.Clamp((int)(4.3f - wd * 0.28f + (wave - 0.5f) * 1.3f), 0, sea.Length - 1);
                        int hex = sea[sIdx];
                        bool northDeck = y + 1 < h && deck[idx + w];
                        bool northLand = y + 1 < h && land[idx + w];
                        if (northDeck) hex = 0x0c1b35;
                        else if (northLand) hex = 0x122645;
                        else if (wd == 1 && ((x + y) % 3 != 0)) hex = 0x62c4c2;
                        else if (wd == 2 && ((x + y) & 1) == 0) hex = 0x35829d;

                        Color32 c = Rgb32(hex);
                        if (x % 28 == 0 || y % 28 == 0)
                        {
                            c = new Color32(
                                (byte)Mathf.Min(255, c.r + 10),
                                (byte)Mathf.Min(255, c.g + 14),
                                (byte)Mathf.Min(255, c.b + 18), 255);
                        }
                        px[idx] = c;
                        continue;
                    }

                    if (d && !l)
                    {
                        bool waterEdge = (x > 0 && !land[idx - 1] && !deck[idx - 1]) ||
                            (x + 1 < w && !land[idx + 1] && !deck[idx + 1]) ||
                            (y > 0 && !land[idx - w] && !deck[idx - w]) ||
                            (y + 1 < h && !land[idx + w] && !deck[idx + w]);
                        bool landEdge = (x > 0 && land[idx - 1]) || (x + 1 < w && land[idx + 1]) ||
                            (y > 0 && land[idx - w]) || (y + 1 < h && land[idx + w]);
                        if (isBridge[idx])
                        {
                            if (waterEdge && landEdge) px[idx] = Rgb32(0xffdf96);
                            else if (waterEdge) px[idx] = Rgb32(0x2b1d2e);
                            else
                            {
                                bool plank = ((x + y) & 1) == 0;
                                px[idx] = Rgb32(plank ? 0xde9f64 : 0xc07e4a);
                            }
                        }
                        else
                        {
                            bool plank = (y & 1) == 0;
                            px[idx] = Rgb32(waterEdge ? 0x3e2736 : plank ? 0x9e614b : 0xb87855);
                        }
                        continue;
                    }

                    if (d && l)
                    {
                        bool rim = (x > 0 && !deck[idx - 1]) || (x + 1 < w && !deck[idx + 1]) ||
                            (y > 0 && !deck[idx - w]) || (y + 1 < h && !deck[idx + w]);
                        px[idx] = Rgb32(rim ? 0x5c3e42 : ((x + y) & 1) == 0 ? 0xb57a54 : 0x9e6546);
                        continue;
                    }

                    // Land pixel: check seawall edge first, then cobbled roads, then park/turf.
                    bool southWater = y > 0 && !land[idx - w] && !deck[idx - w];
                    bool southWall = y > 1 && land[idx - w] && !deck[idx - w] && !land[idx - 2 * w] && !deck[idx - 2 * w];
                    bool anyWater = southWater ||
                        (x > 0 && !land[idx - 1] && !deck[idx - 1]) ||
                        (x + 1 < w && !land[idx + 1] && !deck[idx + 1]) ||
                        (y + 1 < h && !land[idx + w] && !deck[idx + w]);

                    if (southWater)
                    {
                        px[idx] = Rgb32(0x4a4f69);
                    }
                    else if (southWall)
                    {
                        px[idx] = Rgb32(0xc7aa8b);
                    }
                    else if (anyWater)
                    {
                        px[idx] = Rgb32(0x6d6374);
                    }
                    else if (road[idx])
                    {
                        bool curb = (x > 0 && land[idx - 1] && !road[idx - 1] && !deck[idx - 1]) ||
                            (x + 1 < w && land[idx + 1] && !road[idx + 1] && !deck[idx + 1]) ||
                            (y > 0 && land[idx - w] && !road[idx - w] && !deck[idx - w]) ||
                            (y + 1 < h && land[idx + w] && !road[idx + w] && !deck[idx + w]);
                        px[idx] = Rgb32(curb ? 0x7c6d75 : ((x + y) & 1) == 0 ? 0xb89a80 : 0xa78b75);
                    }
                    else
                    {
                        float g = Mathf.PerlinNoise((wx + 80f) * 0.18f, (wy + 50f) * 0.18f);
                        px[idx] = Rgb32(g > 0.58f ? 0x4b895c : g > 0.35f ? 0x3b7459 : 0x305e52);
                    }
                }
            }

            // Subtle wave ticks on open water.
            var rng = new System.Random(2049);
            for (int i = 0; i < 220; i++)
            {
                int rx = rng.Next(4, w - 6);
                int ry = rng.Next(4, h - 4);
                int idx = ry * w + rx;
                if (waterDist[idx] >= 5 && waterDist[idx + 1] >= 5)
                {
                    px[idx] = Rgb32(0x3a7c9b);
                    px[idx + 1] = Rgb32(0x3a7c9b);
                }
            }

            // 5. Paint building roofs accurately from PortPlan.Structures.
            int[][] roofPalettes =
            {
                new[] { 0x8e4c44, 0xa85e52, 0xcf8c60, 0x5b3438 },
                new[] { 0x475c74, 0x5b7490, 0x87a8c2, 0x2f3e54 },
                new[] { 0x7d5d47, 0x967258, 0xc79e72, 0x4f3a34 },
                new[] { 0x3c6f6d, 0x4d8782, 0x7bb8ab, 0x284b50 }
            };
            var structures = PortPlan.Structures;
            if (structures != null)
            {
                for (int s = 0; s < structures.Length; s++)
                {
                    Rect r = structures[s];
                    float rx0 = Mathf.Min(r.xMin, r.xMax);
                    float rx1 = Mathf.Max(r.xMin, r.xMax);
                    float ry0 = Mathf.Min(r.yMin, r.yMax);
                    float ry1 = Mathf.Max(r.yMin, r.yMax);
                    int x0 = Mathf.Clamp(Mathf.RoundToInt((rx0 - minX) / spanX * w), 1, w - 2);
                    int x1 = Mathf.Clamp(Mathf.RoundToInt((rx1 - minX) / spanX * w) - 1, x0, w - 2);
                    int y0 = Mathf.Clamp(Mathf.RoundToInt((ry0 - minY) / spanY * h), 1, h - 2);
                    int y1 = Mathf.Clamp(Mathf.RoundToInt((ry1 - minY) / spanY * h) - 1, y0, h - 2);
                    if (x1 - x0 < 2) { x0 = Mathf.Max(1, x0 - 1); x1 = Mathf.Min(w - 2, x1 + 1); }
                    if (y1 - y0 < 2) { y0 = Mathf.Max(1, y0 - 1); y1 = Mathf.Min(h - 2, y1 + 1); }

                    Vector2 center = new Vector2((rx0 + rx1) * 0.5f, (ry0 + ry1) * 0.5f);
                    int roof, roofHi, ridge, trim;
                    if ((center - new Vector2(0f, 3.6f)).sqrMagnitude < 49f)
                    {
                        roof = 0x944842; roofHi = 0xb05b50; ridge = 0xdca066; trim = 0x5e343c;
                    }
                    else if ((center - new Vector2(-29f, 3.5f)).sqrMagnitude < 49f)
                    {
                        roof = 0x5e454e; roofHi = 0x75555e; ridge = 0xf08c4a; trim = 0x3a2b37;
                    }
                    else if ((center - new Vector2(29f, 3.5f)).sqrMagnitude < 49f)
                    {
                        roof = 0x387878; roofHi = 0x48918e; ridge = 0x79e5cf; trim = 0x264c56;
                    }
                    else if ((center - new Vector2(36f, -23f)).sqrMagnitude < 64f)
                    {
                        roof = 0xc5b8a4; roofHi = 0xd9ccb8; ridge = 0xffce72; trim = 0x7a6c68;
                    }
                    else
                    {
                        int hash = Mathf.Abs(Mathf.RoundToInt(center.x * 3f) * 31 + Mathf.RoundToInt(center.y * 5f) * 17);
                        int[] pal = roofPalettes[hash % roofPalettes.Length];
                        roof = pal[0]; roofHi = pal[1]; ridge = pal[2]; trim = pal[3];
                    }

                    // Subtle south/east drop shadow.
                    for (int sx = x0; sx <= x1 + 1 && sx < w; sx++)
                    {
                        int sy = y0 - 1;
                        if (sy >= 0) DarkenTownPixel(px, sy * w + sx);
                    }
                    for (int sy = y0; sy <= y1 && sy < h; sy++)
                    {
                        int sx = x1 + 1;
                        if (sx < w) DarkenTownPixel(px, sy * w + sx);
                    }

                    bool wide = (x1 - x0) >= (y1 - y0);
                    int midX = (x0 + x1) / 2;
                    int midY = (y0 + y1) / 2;
                    for (int py = y0; py <= y1; py++)
                    for (int px0 = x0; px0 <= x1; px0++)
                    {
                        bool outline = px0 == x0 || px0 == x1 || py == y0 || py == y1;
                        int col;
                        if (outline) col = 0x171b2e;
                        else if (wide)
                            col = py == midY ? ridge : py == y0 + 1 ? trim : py > midY ? roofHi : roof;
                        else
                            col = px0 == midX ? ridge : py == y0 + 1 ? trim : px0 < midX ? roofHi : roof;
                        px[py * w + px0] = Rgb32(col);
                    }
                }
            }

            // 6. Moored ferry boat south of South Pier when open water.
            if (!PortPlan.Land(0f, -34.2f) && !PortPlan.Deck(0f, -34.2f))
            {
                int fx0 = Mathf.Clamp(Mathf.RoundToInt((-1.6f - minX) / spanX * w), 2, w - 3);
                int fx1 = Mathf.Clamp(Mathf.RoundToInt((1.6f - minX) / spanX * w), fx0 + 2, w - 3);
                int fy0 = Mathf.Clamp(Mathf.RoundToInt((-34.8f - minY) / spanY * h), 2, h - 3);
                int fy1 = Mathf.Clamp(Mathf.RoundToInt((-33.6f - minY) / spanY * h), fy0 + 2, h - 3);
                int fMid = (fy0 + fy1) / 2;
                for (int py = fy0; py <= fy1; py++)
                for (int px0 = fx0; px0 <= fx1; px0++)
                {
                    bool edge = px0 == fx0 || px0 == fx1 || py == fy0 || py == fy1;
                    px[py * w + px0] = Rgb32(edge ? 0x181c30 : py == fMid ? 0xffefd0 : 0x8a513e);
                }
            }

            return MakePixelSprite("town_chart", w, h, px);
        }

        static void DarkenTownPixel(Color32[] px, int idx)
        {
            Color32 c = px[idx];
            px[idx] = new Color32((byte)(c.r * 2 / 3), (byte)(c.g * 2 / 3), (byte)(c.b * 3 / 4), 255);
        }
    }
}
