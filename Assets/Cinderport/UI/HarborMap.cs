using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        const int MapTexW = 224, MapTexH = 128;
        const int MaxCachedDist = 200;
        const float FullChartW = 672f, FullChartH = 384f;
        const float MiniChartW = 196f, MiniChartH = 112f;

        static readonly string[] Bearings = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        static readonly string[] ZoneStripNames = { "West Kiln", "Causeway", "Cinderport", "Reach", "Tide Shrine" };
        static readonly int[] ZoneStripAreas = { 1, 3, 0, 4, 2 };
        static readonly string[] TownShortNames = {
            "Captain Mara", "Bram", "Sera", "Pip", "West Gate", "East Gate", "South Ferry"
        };
        static readonly string[] TownPinNames = {
            "Pin: Mara", "Pin: Bram", "Pin: Sera", "Pin: Pip", "Pin: West Gate", "Pin: East Gate", "Pin: Ferry"
        };
        static readonly string[] TownPlaceNames = {
            "Captain Mara", "Bram's Smithy", "Sera's Apothecary", "Pip (Lighthouse)",
            "West Kiln Gate", "Tide Shrine Gate", "South Pier"
        };
        static readonly string[] TownRoles = {
            "Harbor Master / Office", "Old Blacksmith / Forge", "Harbor Herbalist / Rest",
            "Lighthouse Apprentice", "West Passage -> Causeway", "East Passage -> Reach",
            "Ferry to the mainland"
        };
        static readonly string[] TownChartTags = {
            "Mara", "Smithy", "Herbs", "Pip", "West Gate", "East Gate", "Ferry"
        };
        static string[] distTextCache;
        static string[] bearingDistCache;

        // Cached procedural sprites (created once, DontSave, zero per-frame allocations).
        static Sprite chartTown, chartWestRoute, chartEastRoute, chartKiln, chartShrine, chartRegion;
        static Sprite icoPlayer, icoArrow, icoPin, icoStar, icoRing, icoGate, icoBoat, icoSeal, icoNpc, icoBoss, icoRose, icoDash;

        // Persistent destination pin for Cinderport town; cleared on scene change or new game.
        int mapPinSpot = -1;
        HarborWorld mapPinWorld;
        HarborProgress mapPinProgress;
        int mapPinArea = int.MinValue;

        // HUD mini-chart / compass state (rebuilt in BuildCompass, zero alloc in UpdateCompass).
        GameObject compassRoot;
        RectTransform compassBox;
        CanvasGroup compassGroup;
        Image compassChart;
        RectTransform compassNeedle, compassPlayer, compassTargetRing, compassLine;
        Image compassNeedleImg, compassTargetRingImg, compassLineImg;
        readonly Image[] compassMarks = new Image[7];
        TMP_Text compassZoneText, compassKeyText, compassTargetText, compassBearingText;
        bool compassCompact;
        string cachedMapKeyBadge = "[ M ] Map";
        int shownCompassArea = int.MinValue;
        int shownCompassDist = int.MinValue;
        int shownCompassDir = int.MinValue;
        int shownCompassTarget = int.MinValue;
        int shownCompassPin = int.MinValue;
        int shownCompassMask = int.MinValue;
        int shownCompassStage = int.MinValue;
        int shownCompassPad = -1;

        // Full-screen map live widget references (destroyed automatically by Clear).
        struct MapEntry
        {
            public int id;
            public bool isLandmark;
            public string title;
            public string role;
            public string status;
            public Color statusColor;
            public string detail;
            public string chartTag;
            public Vector2 worldPos;
            public Vector2 chartPos;
            public bool hasWorldPos;
            public bool pinnable;
            public Sprite icon;
            public Color iconColor;
        }

        readonly List<MapEntry> mapEntries = new List<MapEntry>(8);
        readonly List<Image> mapRowPips = new List<Image>(8);
        readonly List<TMP_Text> mapRowBadges = new List<TMP_Text>(8);
        readonly List<Image> mapChartIcons = new List<Image>(8);
        RectTransform mapSelectRing, mapPinRing, mapQuestRing, mapPlayerDot, mapCourseLine;
        TMP_Text mapInspectTitle, mapInspectStatus, mapInspectRole, mapInspectDist, mapInspectBody, mapInspectHint;
        Image mapInspectStatusBg;
        Button mapClearPinBtn;
        TMP_Text mapClearPinLabel;
        int mapSelectedIndex;
        int mapLastFocus = -1;
        int mapActiveArea;

        static void EnsureDistCache()
        {
            if (distTextCache != null) return;
            distTextCache = new string[MaxCachedDist + 1];
            distTextCache[0] = "Here";
            for (int i = 1; i < MaxCachedDist; i++) distTextCache[i] = i + " m";
            distTextCache[MaxCachedDist] = (MaxCachedDist - 1) + "+ m";
            bearingDistCache = new string[8 * (MaxCachedDist + 1)];
        }

        static string CachedDistance(float worldDist)
        {
            EnsureDistCache();
            if (worldDist < 1.8f) return distTextCache[0];
            int d = Mathf.Clamp(Mathf.RoundToInt(worldDist), 1, MaxCachedDist);
            return distTextCache[d];
        }

        static string CachedBearingDist(int dirKey, int distKey)
        {
            EnsureDistCache();
            if (distKey <= 0) return distTextCache[0];
            int clamped = Mathf.Clamp(distKey, 1, MaxCachedDist);
            int slot = (dirKey & 7) * (MaxCachedDist + 1) + clamped;
            string s = bearingDistCache[slot];
            if (s == null)
            {
                s = Bearings[dirKey & 7] + " " + distTextCache[clamped];
                bearingDistCache[slot] = s;
            }
            return s;
        }

        static int BearingIndex(Vector2 delta)
        {
            float deg = Mathf.Atan2(delta.x, delta.y) * Mathf.Rad2Deg;
            if (deg < 0f) deg += 360f;
            return Mathf.RoundToInt(deg / 45f) & 7;
        }

        static float NeedleAngle(Vector2 delta)
        {
            return Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg - 90f;
        }

        static string AreaTitle(int area, HarborGame g)
        {
            switch (area)
            {
                case 0: return "Cinderport";
                case 1: return "West Kiln";
                case 2: return "Tide Shrine";
                case 3: return "Ashen Causeway";
                case 4: return "Saltwind Reach";
                default: return g && !string.IsNullOrEmpty(g.SceneName) ? g.SceneName : "Forest Coast";
            }
        }

        void ValidateMapPin()
        {
            var w = game ? game.World : null;
            var p = game ? game.Progress : null;
            int area = game ? game.Area : -1;
            if (area != 0 || !w || w != mapPinWorld || p != mapPinProgress || mapPinArea != area)
            {
                customPin=null;
                mapPinSpot = -1;
                mapPinLandmark = -1;
                townTab = 0;
                townLandmarkPage = 0;
                mapPinWorld = w;
                mapPinProgress = p;
                mapPinArea = area;
            }
            else if (mapPinLandmark >= TownLandmarkCount())
            {
                mapPinLandmark = -1;
            }
        }

        static Vector2 PlayerWorldPos(HarborWorld w)
        {
            if (w && w.area == 0) return w.TownPosition;
            var hero = PlayerController.Instance;
            if (hero) return hero.transform.position;
            return w ? w.Spawn : Vector2.zero;
        }

        static Vector2 SpotPos(HarborWorld w, int area, int index)
        {
            if (w && w.Spots != null && index >= 0 && index < w.Spots.Length)
            {
                Vector2 p = w.Spots[index];
                if (area == 3 || area == 4)
                {
                    if (w.Spots[0] != Vector2.zero || w.Spots[3] != Vector2.zero) return p;
                }
                else
                {
                    return p;
                }
            }
            if (area == 3 || area == 4)
            {
                float s = area == 3 ? -1f : 1f;
                switch (index)
                {
                    case 0: return new Vector2(-15f * s, 0f);
                    case 1: return new Vector2(-6f * s, 3.4f);
                    case 2: return new Vector2(6f * s, -3.4f);
                    default: return new Vector2(15f * s, 0f);
                }
            }
            if (area == 0)
            {
                switch (index)
                {
                    case 0: return new Vector2(0f, 1.39f);
                    case 1: return new Vector2(-29f, 1.27f);
                    case 2: return new Vector2(29f, 1.27f);
                    case 3: return new Vector2(36f, -23f);
                    case 4: return new Vector2(-54f, -0.33f);
                    case 5: return new Vector2(54f, -0.33f);
                    default: return new Vector2(0f, -32f);
                }
            }
            return Vector2.zero;
        }

        static void AreaBounds(int area, out float minX, out float maxX, out float minY, out float maxY)
        {
            if (area == 0)
            {
                minX = TownMinX; maxX = TownMaxX; minY = TownMinY; maxY = TownMaxY;
            }
            else if (area == 3 || area == 4)
            {
                minX = -19.2f; maxX = 19.2f; minY = -10.97f; maxY = 10.97f;
            }
            else
            {
                minX = -12.25f; maxX = 12.25f; minY = -7f; maxY = 7f;
            }
        }

        static Vector2 WorldToChart(Vector2 worldPos, int area, float chartW, float chartH)
        {
            AreaBounds(area, out float minX, out float maxX, out float minY, out float maxY);
            float u = Mathf.Clamp01((worldPos.x - minX) / (maxX - minX));
            float v = Mathf.Clamp01((worldPos.y - minY) / (maxY - minY));
            return new Vector2((u - 0.5f) * chartW, (v - 0.5f) * chartH);
        }

        static void PlaceSegment(RectTransform seg, Vector2 a, Vector2 b,float minimum=6f)
        {
            if (!seg) return;
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < minimum)
            {
                if (seg.gameObject.activeSelf) seg.gameObject.SetActive(false);
                return;
            }
            if (!seg.gameObject.activeSelf) seg.gameObject.SetActive(true);
            seg.anchoredPosition = (a + b) * 0.5f;
            seg.sizeDelta = new Vector2(len, seg.sizeDelta.y);
            seg.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }

        int TownQuestSpot()
        {
            if (!game || game.Progress == null || game.Progress.trackedChronicle!=0 || HarborTales.Current(game.Progress)!=null) return -1;
            int stage = game.Progress.stage;
            if (game.Progress.OnWatch) return -1;
            if (game.Progress.WatchOffer) return 0;
            if (game.Progress.NeedsPip) return 3;
            if (stage == HarborProgress.Commission || stage == HarborProgress.Collect) return 0;
            if (stage == HarborProgress.Complete) return 0;
            if (stage == HarborProgress.Inland) return game.Progress.AllInlandCleared ? 0 : HarborWorld.Ferry;
            if (stage == HarborProgress.Kiln) return 4;
            if (stage == HarborProgress.Shrine) return game.Progress.NeedsLens ? HarborWorld.Ferry : 5;
            return -1;
        }

        static int RouteNextSpot(int mask)
        {
            if ((mask & 1) == 0) return 1;
            if ((mask & 2) == 0) return 2;
            return 3;
        }

        bool ShouldShowCompass()
        {
            if (!game || !HarborSettings.ShowHints) return false;
            if (!PlayerHealth.Instance || PlayerHealth.Instance.isDead) return false;
            int area = game.Area;
            if (area == 1 || area == 2) return false;
            if (area < 0) return game.World != null;
            if (game.World && game.World.Boss) return false;
            if (area == 0 && game.World && game.World.Inside) return false;
            return area == 0 || area == 3 || area == 4;
        }

        // =====================================================================
        // HUD COMPASS & MINI-CHART
        // =====================================================================

        void BuildCompass()
        {
            ValidateMapPin();
            EnsureMapSprites();
            EnsureTownSprites();
            EnsureDistCache();

            compassRoot = null;
            compassBox = null;
            compassGroup = null;
            compassChart = null;
            compassNeedle = compassPlayer = compassTargetRing = compassLine = null;
            compassNeedleImg = compassTargetRingImg = compassLineImg = null;
            compassLine2 = compassWaypointDot = null;
            compassLine2Img = compassWaypointDotImg = compassLandmarkPin = null;
            compassZoneText = compassKeyText = compassTargetText = compassBearingText = null;
            for (int i = 0; i < compassMarks.Length; i++) compassMarks[i] = null;

            shownCompassArea = shownCompassDist = shownCompassDir = shownCompassTarget = int.MinValue;
            shownCompassPin = shownCompassMask = shownCompassStage = int.MinValue;
            shownCompassQuest = shownCompassLandmark = int.MinValue;
            shownCompassDistrict = null;
            shownCompassPad = -1;
            cachedMapKeyBadge = "[ " + HarborSettings.KeyName(12) + " ] Map";

            int area = game ? game.Area : -1;
            if (area == 1 || area == 2) return;
            if (area < 0 && (!game || !game.World)) return;

            compassCompact = area < 0;
            float w = 224f;
            float h = compassCompact ? 68f : 178f;

            var outer = Panel(root, 0f, 0f, w + 4f, h + 4f, Hex(0x090e20, 0.85f)).rectTransform;
            outer.name = "Harbor Compass";
            outer.anchorMin = outer.anchorMax = new Vector2(1f, 1f);
            outer.anchoredPosition = new Vector2(-128f, compassCompact ? -52f : -107f);
            compassRoot = outer.gameObject;
            compassBox = outer;
            compassGroup = outer.gameObject.AddComponent<CanvasGroup>();
            compassGroup.blocksRaycasts = false;
            compassGroup.interactable = false;

            Panel(outer, 0f, 0f, w, h, Hex(0x977654));
            var body = Panel(outer, 0f, 0f, w - 4f, h - 4f, Hex(0x0b1126, 0.93f)).rectTransform;
            Panel(body, w * 0.5f - 4f, 0f, 4f, h - 4f, Gold);

            float topY = compassCompact ? 17f : 72f;
            compassZoneText = Label(body, "", -32f, topY, 134f, 20f, 13, Gold, TextAnchor.MiddleLeft, true);
            compassZoneText.enableWordWrapping = false;
            compassZoneText.overflowMode = TextOverflowModes.Ellipsis;
            compassZoneText.fontSizeMin = 9f;

            var keyBg = Panel(body, 66f, topY, 64f, 18f, Ink);
            Panel(keyBg.transform, 0f, -8.5f, 64f, 1f, Edge);
            compassKeyText = Label(keyBg.transform, "", 0f, 0f, 60f, 17f, 11, Cream, TextAnchor.MiddleCenter, true);
            compassKeyText.enableWordWrapping = false;
            compassKeyText.fontSizeMin = 9f;

            if (!compassCompact)
            {
                Panel(body, -2f, 58f, w - 18f, 1f, Edge);
                var frame = Panel(body, -2f, 0f, MiniChartW + 4f, MiniChartH + 4f, Hex(0x6e5942)).rectTransform;
                Panel(frame, 0f, 0f, MiniChartW + 2f, MiniChartH + 2f, Ink);
                compassChart = Panel(frame, 0f, 0f, MiniChartW, MiniChartH, Color.white, ChartSpriteFor(area));
                var chartRt = compassChart.rectTransform;

                var nTag = Label(chartRt, "N", 0f, MiniChartH * 0.5f - 8f, 18f, 14f, 10, Gold, TextAnchor.MiddleCenter, true);
                nTag.enableWordWrapping = false;

                compassLine2Img = Panel(chartRt, 0f, 0f, 10f, 2f, Hex(0xffce72, 0.48f), icoDash);
                compassLine2 = compassLine2Img.rectTransform;
                compassLine2.gameObject.SetActive(false);

                compassLineImg = Panel(chartRt, 0f, 0f, 10f, 2f, Hex(0xffce72, 0.78f), icoDash);
                compassLine = compassLineImg.rectTransform;
                compassLine.gameObject.SetActive(false);

                for (int i = 0; i < compassMarks.Length; i++)
                {
                    var m = Panel(chartRt, 0f, 0f, 7f, 7f, Cream, icoNpc);
                    m.gameObject.SetActive(false);
                    compassMarks[i] = m;
                }

                compassLandmarkPin = Panel(chartRt, 0f, 0f, 11f, 11f, Gold, icoPin);
                compassLandmarkPin.gameObject.SetActive(false);

                compassWaypointDotImg = Panel(chartRt, 0f, 0f, 9f, 7f, Gold, icoBridge);
                compassWaypointDot = compassWaypointDotImg.rectTransform;
                compassWaypointDot.gameObject.SetActive(false);

                compassTargetRingImg = Panel(chartRt, 0f, 0f, 15f, 15f, Gold, icoRing);
                compassTargetRing = compassTargetRingImg.rectTransform;
                compassTargetRing.gameObject.SetActive(false);

                var pImg = Panel(chartRt, 0f, 0f, 11f, 11f, Color.white, icoPlayer);
                compassPlayer = pImg.rectTransform;
            }

            float botY = compassCompact ? -15f : -71f;
            Panel(body, -2f, botY + 15f, w - 18f, 1f, Edge);

            var dial = Panel(body, -91f, botY, 22f, 22f, Blue, icoRing);
            dial.color = Edge;
            compassNeedleImg = Panel(dial.transform, 0f, 0f, 16f, 16f, Gold, icoArrow);
            compassNeedle = compassNeedleImg.rectTransform;

            compassTargetText = Label(body, "", -19f, botY, 114f, 22f, 12, Cream, TextAnchor.MiddleLeft, true);
            compassTargetText.enableWordWrapping = false;
            compassTargetText.overflowMode = TextOverflowModes.Ellipsis;
            compassTargetText.fontSizeMin = 9f;

            compassBearingText = Label(body, "", 67f, botY, 64f, 22f, 12, Mint, TextAnchor.MiddleRight, true);
            compassBearingText.enableWordWrapping = false;
            compassBearingText.fontSizeMin = 9f;

            compassRoot.SetActive(ShouldShowCompass());
        }

        void UpdateCompass()
        {
            if (!compassRoot) return;
            ValidateMapPin();

            bool show = !PracticingCombat && ShouldShowCompass();
            if (compassRoot.activeSelf != show) compassRoot.SetActive(show);
            if (!show) return;

            var world = game.World;
            int area = game.Area;
            int stage = game.Progress.stage;
            int mask = (area == 3 || area == 4) && world ? world.RouteMask : 0;
            int padFlag = HarborSettings.UsingPad ? 1 : 0;

            if (shownCompassPad != padFlag)
            {
                shownCompassPad = padFlag;
                compassKeyText.text = HarborSettings.UsingPad ? "[ View ] Map" : cachedMapKeyBadge;
            }

            Vector2 heroPos = PlayerWorldPos(world);

            if (shownCompassArea != area)
            {
                shownCompassArea = area;
                shownCompassDistrict = null;
                if (area != 0)
                {
                    compassZoneText.text = area == 3 ? "Ashen Causeway" :
                        area == 4 ? "Saltwind Reach" : "Forest Coast";
                }
                if (compassChart) compassChart.sprite = ChartSpriteFor(area);
                if (compassLandmarkPin && area != 0) compassLandmarkPin.gameObject.SetActive(false);
                if (compassLine2 && area != 0) compassLine2.gameObject.SetActive(false);
                if (compassWaypointDot && area != 0) compassWaypointDot.gameObject.SetActive(false);
            }

            Vector2 targetPos = heroPos;
            bool hasTarget = false;
            int targetCode = -1;
            bool isPinnedTarget = false;
            string townHudLabel = null;

            if (area == 0)
            {
                string district = TownDistrictName(heroPos);
                if (!string.Equals(shownCompassDistrict, district, StringComparison.Ordinal))
                {
                    shownCompassDistrict = district;
                    compassZoneText.text = district;
                }

                int questSpot = TownQuestSpot();
                hasTarget = ResolveTownTarget(world, out targetPos, out townHudLabel, out isPinnedTarget, out targetCode);

                if (shownCompassStage != stage || shownCompassPin != mapPinSpot ||
                    shownCompassQuest != questSpot || shownCompassLandmark != mapPinLandmark ||
                    (targetCode==ShipyardCourse)!=(shownCompassTarget==ShipyardCourse))
                {
                    shownCompassStage = stage;
                    shownCompassPin = mapPinSpot;
                    shownCompassQuest = questSpot;
                    shownCompassLandmark = mapPinLandmark;
                    for (int i = 0; i < 7; i++)
                    {
                        var mk = compassMarks[i];
                        if (!mk) continue;
                        mk.gameObject.SetActive(true);
                        mk.rectTransform.anchoredPosition = WorldToChart(SpotPos(world, 0, i), 0, MiniChartW, MiniChartH);
                        bool pinned = i == mapPinSpot;
                        bool quest = i == questSpot;
                        if (pinned)
                        {
                            mk.sprite = icoPin;
                            mk.color = Gold;
                            mk.rectTransform.sizeDelta = new Vector2(11f, 11f);
                        }
                        else if (quest)
                        {
                            mk.sprite = icoStar;
                            mk.color = Gold;
                            mk.rectTransform.sizeDelta = new Vector2(10f, 10f);
                        }
                        else if (i == 4 || i == 5)
                        {
                            bool open = game.Progress.CanEnter(i - 4);
                            bool done = (i == 4 && stage >= 2) || (i == 5 && stage >= 3);
                            mk.sprite = icoGate;
                            mk.color = open ? (i == 4 ? Hex(0xfd854a) : Mint) : done ? Hex(0x5da89c) : Hex(0x6c7a96);
                            mk.rectTransform.sizeDelta = new Vector2(9f, 9f);
                        }
                        else if (i == HarborWorld.Ferry)
                        {
                            mk.sprite = icoBoat;
                            mk.color = Hex(0x8cd7ff);
                            mk.rectTransform.sizeDelta = new Vector2(9f, 9f);
                        }
                        else
                        {
                            mk.sprite = icoNpc;
                            mk.color = Cream;
                            mk.rectTransform.sizeDelta = new Vector2(6f, 6f);
                        }
                    }

                    if (compassLandmarkPin)
                    {
                        bool shipyard=targetCode==ShipyardCourse;
                        bool showLm = shipyard || mapPinLandmark >= 0 && mapPinLandmark < TownLandmarkCount();
                        compassLandmarkPin.gameObject.SetActive(showLm);
                        if (showLm)
                            compassLandmarkPin.rectTransform.anchoredPosition = WorldToChart(shipyard ? targetPos :
                                HarborWorld.ActivePost(mapPinLandmark), 0, MiniChartW, MiniChartH);
                    }
                }
            }
            else if (area == 3 || area == 4)
            {
                int nextSpot = RouteNextSpot(mask);
                targetPos = SpotPos(world, area, nextSpot);
                hasTarget = true;
                targetCode = 200 + area * 10 + nextSpot;

                if (shownCompassMask != mask || shownCompassStage != stage)
                {
                    shownCompassMask = mask;
                    shownCompassStage = stage;
                    for (int i = 0; i < 7; i++)
                    {
                        var mk = compassMarks[i];
                        if (!mk) continue;
                        bool active = i < 4;
                        mk.gameObject.SetActive(active);
                        if (!active) continue;
                        mk.rectTransform.anchoredPosition = WorldToChart(SpotPos(world, area, i), area, MiniChartW, MiniChartH);
                        if (i == 0)
                        {
                            mk.sprite = icoGate;
                            mk.color = Hex(0x8cd7ff);
                            mk.rectTransform.sizeDelta = new Vector2(8f, 8f);
                        }
                        else if (i == 1 || i == 2)
                        {
                            bool lit = (mask & (1 << (i - 1))) != 0;
                            bool next = i == nextSpot;
                            mk.sprite = icoSeal;
                            mk.color = lit ? Mint : next ? Gold : Hex(0x6c7a96);
                            mk.rectTransform.sizeDelta = next ? new Vector2(10f, 10f) : new Vector2(8f, 8f);
                        }
                        else
                        {
                            bool ready = (mask & 3) == 3;
                            mk.sprite = icoGate;
                            mk.color = ready ? (area == 3 ? Hex(0xfd854a) : Mint) : Hex(0x6c7a96);
                            mk.rectTransform.sizeDelta = ready ? new Vector2(11f, 11f) : new Vector2(9f, 9f);
                        }
                    }
                }
            }
            else if (area < 0 && world)
            {
                targetPos = world.Spots[HarborWorld.Ferry];
                hasTarget = true;
                targetCode = 300;
            }

            if (shownCompassTarget != targetCode)
            {
                shownCompassTarget = targetCode;
                if (area == 0)
                {
                    compassTargetText.text = townHudLabel ?? "Beacon lit";
                    compassTargetText.color = isPinnedTarget ? Gold : hasTarget ? Cream : Mint;
                }
                else if (area == 3 || area == 4)
                {
                    int nextSpot = RouteNextSpot(mask);
                    compassTargetText.text = nextSpot == 1 ? "Seal I (1/2)" :
                        nextSpot == 2 ? "Seal II (2/2)" :
                        area == 3 ? "West Kiln" : "Tide Shrine";
                    compassTargetText.color = nextSpot == 3 ? (area == 3 ? Hex(0xfd854a) : Mint) : Gold;
                }
                else
                {
                    compassTargetText.text = "Port Ferry";
                    compassTargetText.color = Cream;
                }
            }

            Vector2 navPos = targetPos;
            bool viaBridge = false;
            if (area == 0 && hasTarget)
            {
                Vector2 wp = SafeWaypoint(heroPos, targetPos);
                if (IsBridgeWaypoint(heroPos, targetPos, wp))
                {
                    navPos = wp;
                    viaBridge = true;
                }
            }

            if (!compassCompact && compassPlayer)
            {
                Vector2 pChart = WorldToChart(heroPos, area, MiniChartW, MiniChartH);
                compassPlayer.anchoredPosition = pChart;
                if (hasTarget)
                {
                    Vector2 tChart = WorldToChart(targetPos, area, MiniChartW, MiniChartH);
                    if (!compassTargetRing.gameObject.activeSelf) compassTargetRing.gameObject.SetActive(true);
                    compassTargetRing.anchoredPosition = tChart;
                    float pulse = 1f + 0.14f * Mathf.Sin(Time.unscaledTime * 4.5f);
                    compassTargetRing.localScale = new Vector3(pulse, pulse, 1f);
                    compassTargetRingImg.color = isPinnedTarget ? Gold : (area == 4 && (mask & 3) == 3 ? Mint : Gold);
                    compassLineImg.color = isPinnedTarget ? Hex(0xffce72, 0.85f) : Hex(0x79e5cf, 0.65f);

                    if (viaBridge)
                    {
                        Vector2 wpChart = WorldToChart(navPos, area, MiniChartW, MiniChartH);
                        PlaceSegment(compassLine, pChart, wpChart);
                        if (compassLine2)
                        {
                            compassLine2Img.color = isPinnedTarget ? Hex(0xffce72, 0.45f) : Hex(0x79e5cf, 0.42f);
                            PlaceSegment(compassLine2, wpChart, tChart);
                        }
                        if (compassWaypointDot)
                        {
                            if (!compassWaypointDot.gameObject.activeSelf) compassWaypointDot.gameObject.SetActive(true);
                            compassWaypointDot.anchoredPosition = wpChart;
                            compassWaypointDotImg.color = isPinnedTarget ? Gold : Mint;
                        }
                    }
                    else
                    {
                        PlaceSegment(compassLine, pChart, tChart);
                        if (compassLine2 && compassLine2.gameObject.activeSelf) compassLine2.gameObject.SetActive(false);
                        if (compassWaypointDot && compassWaypointDot.gameObject.activeSelf) compassWaypointDot.gameObject.SetActive(false);
                    }
                }
                else
                {
                    if (compassTargetRing.gameObject.activeSelf) compassTargetRing.gameObject.SetActive(false);
                    if (compassLine.gameObject.activeSelf) compassLine.gameObject.SetActive(false);
                    if (compassLine2 && compassLine2.gameObject.activeSelf) compassLine2.gameObject.SetActive(false);
                    if (compassWaypointDot && compassWaypointDot.gameObject.activeSelf) compassWaypointDot.gameObject.SetActive(false);
                }
            }

            if (hasTarget)
            {
                Vector2 goalDelta = targetPos - heroPos;
                float dist = goalDelta.magnitude;
                bool arrived = dist < 1.8f;
                Vector2 steerDelta = viaBridge ? (navPos - heroPos) : goalDelta;
                if (steerDelta.sqrMagnitude < 0.25f) steerDelta = goalDelta;
                int distKey = arrived ? 0 : Mathf.Clamp(Mathf.RoundToInt(dist), 1, MaxCachedDist);
                int dirKey = arrived ? -1 : BearingIndex(steerDelta);

                if (arrived)
                {
                    compassNeedle.localEulerAngles = Vector3.zero;
                    compassNeedleImg.color = Mint;
                }
                else
                {
                    compassNeedle.localEulerAngles = new Vector3(0f, 0f, NeedleAngle(steerDelta));
                    compassNeedleImg.color = isPinnedTarget ? Gold : Mint;
                }

                if (shownCompassDist != distKey || shownCompassDir != dirKey)
                {
                    shownCompassDist = distKey;
                    shownCompassDir = dirKey;
                    if (arrived)
                    {
                        compassBearingText.text = CachedDistance(0f);
                        compassBearingText.color = Mint;
                    }
                    else
                    {
                        compassBearingText.text = CachedBearingDist(dirKey, distKey);
                        compassBearingText.color = isPinnedTarget ? Gold : Mint;
                    }
                }
            }
            else
            {
                compassNeedle.localEulerAngles = Vector3.zero;
                compassNeedleImg.color = Mint;
                if (shownCompassDist != -2)
                {
                    shownCompassDist = -2;
                    shownCompassDir = -2;
                    compassBearingText.text = "Done";
                    compassBearingText.color = Mint;
                }
            }

            // Fade gently if the player walks directly behind the top-right minimap.
            if (compassGroup && compassBox)
            {
                var cam = Camera.main;
                bool under = cam && RectTransformUtility.RectangleContainsScreenPoint(
                    compassBox, cam.WorldToScreenPoint(heroPos));
                compassGroup.alpha = Mathf.MoveTowards(compassGroup.alpha, under ? 0.36f : 1f, Time.deltaTime * 5f);
            }
        }

        // =====================================================================
        // FULL-SCREEN INTERACTIVE HARBOR CHART
        // =====================================================================

        void Map(Action close)
        {
            ValidateMapPin();
            mapCloseAction = close;
            if (game && game.Area == 0)
            {
                if (mapPinLandmark >= 0 && mapPinLandmark < TownLandmarkCount())
                {
                    townTab = 1;
                    townLandmarkPage = mapPinLandmark / TownLandmarksPerPage;
                }
                else
                {
                    townTab = 0;
                    townLandmarkPage = 0;
                }
            }
            BuildMapScreen(close, false);
        }

        void BuildMapScreen(Action close, bool preserveTownView)
        {
            ValidateMapPin();
            EnsureMapSprites();
            EnsureTownSprites();
            EnsureDistCache();
            Begin(Page.Map, close);
            mapCloseAction = close;

            mapEntries.Clear();
            mapRowPips.Clear();
            mapRowBadges.Clear();
            mapChartIcons.Clear();
            townCourseSegs.Clear();
            mapSelectRing = mapPinRing = mapQuestRing = mapPlayerDot = mapCourseLine = null;
            townBridgeCallout = null;
            townBridgeCalloutText = null;
            townExternalPinIcon = null;
            mapInspectTitle = mapInspectStatus = mapInspectRole = mapInspectDist = mapInspectBody = mapInspectHint = null;
            mapInspectStatusBg = null;
            mapClearPinBtn = null;
            mapClearPinLabel = null;
            mapRowBtnCount = 0;

            int area = game ? game.Area : -1;
            mapActiveArea = area;
            var world = game ? game.World : null;
            var progress = game ? game.Progress : new HarborProgress();
            int mask = (area == 3 || area == 4) && world ? world.RouteMask : 0;
            bool townInside = area == 0 && world && world.Inside;
            Vector2 heroWorld = PlayerWorldPos(world);

            var frame = Frame(root, 0f, 0f, 1140f, 646f);

            // Header bar: Title + West-to-East regional progress strip + Close hint.
            Label(frame, AreaTitle(area, game), -405f, 278f, 278f, 40f, 28, Gold, TextAnchor.MiddleLeft, true);

            for (int i = 0; i < ZoneStripNames.Length; i++)
            {
                int zArea = ZoneStripAreas[i];
                float px = -196f + i * 124f;
                if (i > 0) Panel(frame, px - 62f, 278f, 14f, 2f, Edge);
                bool current = area == zArea;
                bool cleared = (zArea == 1 && progress.stage >= 2) || (zArea == 2 && progress.stage >= 3) ||
                    (zArea == 0 && progress.stage >= 4);
                bool unlocked = zArea == 0 ||
                    ((zArea == 1 || zArea == 3) && (progress.CanEnter(0) || progress.stage >= 2)) ||
                    ((zArea == 2 || zArea == 4) && (progress.CanEnter(1) || progress.stage >= 3));
                Color border = current ? Gold : cleared ? Hex(0x52a696) : unlocked ? Edge : Hex(0x2d3a56);
                Color fill = current ? Hex(0x2d4466) : Hex(0x16223c);
                Color txt = current ? Gold : cleared ? Mint : unlocked ? Cream : Hex(0x70809c);
                var pill = Panel(frame, px, 278f, 110f, 26f, border);
                Panel(pill.transform, 0f, 0f, 106f, 22f, fill);
                var lbl = Label(pill.transform, ZoneStripNames[i], 0f, 0f, 102f, 20f, 12, txt, TextAnchor.MiddleCenter, current || cleared);
                lbl.enableWordWrapping = false;
            }

            string closeHint = HarborSettings.UsingPad ? "[ "+HarborSettings.CancelPad+" ] Back" : "[ " + HarborSettings.KeyName(12) + " / Esc ] Close";
            var closeLbl = Label(frame, closeHint, 458f, 278f, 168f, 28f, 14, Grey, TextAnchor.MiddleRight, true);
            closeLbl.enableWordWrapping = false;
            Panel(frame, 0f, 248f, 1086f, 2f, Edge);

            // Build area-specific landmark list.
            BuildMapEntries(area, world, progress, mask);

            // Left Pane: Subtitle, Pixel Sea Chart, Legend, Objective Footer.
            string subtitle = area == 0
                ? (townInside ? "HARBOR CHART   /   INDOORS (AT DOORWAY)" : "HARBOR CHART   /   " + TownDistrictName(heroWorld))
                : area == 3 ? "WEST APPROACH   /   LIGHT SEALS IN ORDER" :
                area == 4 ? "EAST APPROACH   /   LIGHT SEALS IN ORDER" :
                area == 1 || area == 2 ? "GUARDIAN ARENA   /   LIVE POSITIONS" :
                "REGIONAL VOYAGE CHART   /   SCHEMATIC ONLY";
            var subLbl = Label(frame, subtitle, -425f, 225f, 222f, 24f, 13, townInside ? Gold : Grey, TextAnchor.MiddleLeft, true);
            subLbl.enableWordWrapping = false;
            subLbl.overflowMode = TextOverflowModes.Ellipsis;
            subLbl.fontSizeMin = 10f;

            string rightNote = area == 0 ? "Forge " + progress.forgeRank + "/" + HarborProgress.MaxRank + "   |   Relics " + progress.InlandCount + "/" + HarborProgress.InlandBossCount :
                area == 3 || area == 4 ? "Seals lit: " + (((mask & 1) != 0 ? 1 : 0) + ((mask & 2) != 0 ? 1 : 0)) + " / 2" :
                area == 1 || area == 2 ? (world && world.Boss ? (world.Boss.IsDefeated ? "Guardian defeated" : "Phase " + world.Boss.Phase + "  /  " + world.Boss.Health + " HP") : "Arena") :
                "Ferry links Forest Coast and Cinderport";
            Label(frame, rightNote, 12f, 225f, 284f, 24f, 13, Mint, TextAnchor.MiddleRight, true).enableWordWrapping = false;

            var chartOuter = Panel(frame, -188f, 8f, FullChartW + 12f, FullChartH + 12f, Hex(0x977654)).rectTransform;
            Panel(chartOuter, 0f, 0f, FullChartW + 6f, FullChartH + 6f, Ink);
            var chartImg = Panel(chartOuter, 0f, 0f, FullChartW, FullChartH, Color.white, ChartSpriteFor(area));
            var chartRt = chartImg.rectTransform;

            // Corner compass rose on open water.
            Vector2 rosePos = area < 0 ? new Vector2(-286f, 146f) : new Vector2(-286f, -146f);
            Panel(chartRt, rosePos.x, rosePos.y, 48f, 48f, Hex(0xffefd0, 0.85f), icoRose);

            Vector2 heroChart = area >= 0 ? WorldToChart(heroWorld, area, FullChartW, FullChartH) : Vector2.zero;

            // Route progression connectors for Ashen Causeway / Saltwind Reach.
            if ((area == 3 || area == 4) && mapEntries.Count >= 4)
            {
                for (int i = 0; i < 3; i++)
                {
                    bool done = (i == 0 && (mask & 1) != 0) || (i == 1 && (mask & 2) != 0) || (i == 2 && (mask & 3) == 3);
                    var seg = Panel(chartRt, 0f, 0f, 10f, 3f, done ? Hex(0x79e5cf, 0.72f) : Hex(0xb3c2da, 0.35f), icoDash);
                    PlaceSegment(seg.rectTransform, mapEntries[i].chartPos, mapEntries[i + 1].chartPos);
                }
            }

            if (area == 0)
            {
                AddTownChartBackdropOverlays(chartRt, world, heroChart);
                AddTownCourseWidgets(chartRt);
            }
            else
            {
                // Dynamic dashed course line for route areas.
                var courseImg = Panel(chartRt, 0f, 0f, 10f, 2.5f, Hex(0xffce72, 0.8f), icoDash);
                mapCourseLine = courseImg.rectTransform;
                mapCourseLine.gameObject.SetActive(false);
            }

            // Quest halo, pin beacon, and selection highlight rings.
            var qRing = Panel(chartRt, 0f, 0f, 30f, 30f, Hex(0xffce72, 0.9f), icoRing);
            mapQuestRing = qRing.rectTransform;
            mapQuestRing.gameObject.SetActive(false);

            var pRing = Panel(chartRt, 0f, 0f, 32f, 32f, Hex(0x79e5cf, 0.95f), icoRing);
            mapPinRing = pRing.rectTransform;
            mapPinRing.gameObject.SetActive(false);

            var sRing = Panel(chartRt, 0f, 0f, 36f, 36f, Cream, icoRing);
            mapSelectRing = sRing.rectTransform;
            mapSelectRing.gameObject.SetActive(false);

            // Place interactive chart markers.
            float[] townTagOffsets = { -18f, 19f, -29f, 30f };
            for (int i = 0; i < mapEntries.Count; i++)
            {
                int idx = i;
                var e = mapEntries[i];
                var hit = Box(chartRt, "Pin " + i, e.chartPos.x, e.chartPos.y, 34f, 34f);
                var hitImg = hit.gameObject.AddComponent<Image>();
                hitImg.color = Color.clear;
                hitImg.raycastTarget = true;
                var btn = hit.gameObject.AddComponent<Button>();
                btn.navigation = new Navigation { mode = Navigation.Mode.None };
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => OnChartPinClicked(idx));
                var hover = hit.gameObject.AddComponent<MapHoverRelay>();
                hover.onEnter = () => ShowMapInspector(idx);

                var iconImg = Panel(hit, 0f, 0f, 20f, 20f, e.iconColor, e.icon);
                mapChartIcons.Add(iconImg);

                // Tiny legible tag under or above marker (collision-checked & clamped inside town chart).
                float tagW = Mathf.Clamp(e.chartTag.Length * 7.2f + 12f, 44f, 114f);
                if (area == 0)
                {
                    Vector2 tagAbs = FindFreeChartLabel(e.chartPos, tagW, 17f, townTagOffsets, townLabelRects, true);
                    Vector2 rel = tagAbs - e.chartPos;
                    var tagBg = Panel(hit, rel.x, rel.y, tagW, 17f, Hex(0x0b1126, 0.86f));
                    var tagTxt = Label(tagBg.transform, e.chartTag, 0f, 0f, tagW - 6f, 16f, 11, Cream, TextAnchor.MiddleCenter, true);
                    tagTxt.enableWordWrapping = false;
                    tagTxt.overflowMode = TextOverflowModes.Ellipsis;
                    tagTxt.fontSizeMin = 9f;
                }
                else
                {
                    float tagY = e.chartPos.y < -145f ? 19f : -18f;
                    var tagBg = Panel(hit, 0f, tagY, tagW, 17f, Hex(0x0b1126, 0.86f));
                    var tagTxt = Label(tagBg.transform, e.chartTag, 0f, 0f, tagW - 6f, 16f, 11, Cream, TextAnchor.MiddleCenter, true);
                    tagTxt.enableWordWrapping = false;
                }
            }

            if (area == 0) AddTownDistrictWatermarks(chartRt);

            // Player exact position marker (never fabricated on original Area < 0 map).
            if (area >= 0)
            {
                var pHolder = Box(chartRt, "Player Marker", heroChart.x, heroChart.y, 26f, 26f);
                Panel(pHolder, 0f, 0f, 24f, 24f, Hex(0x79e5cf, 0.45f), icoRing);
                Panel(pHolder, 0f, 0f, 18f, 18f, Color.white, icoPlayer);
                float youY = heroChart.y > 152f ? -18f : 18f;
                string youLabel = townInside ? "DOOR" : "YOU";
                var youBg = Panel(pHolder, 0f, youY, townInside ? 42f : 36f, 15f, Gold);
                var youTxt = Label(youBg.transform, youLabel, 0f, 0f, townInside ? 40f : 34f, 14f, 10, Ink, TextAnchor.MiddleCenter, true);
                youTxt.enableWordWrapping = false;
                mapPlayerDot = pHolder;
            }
            else
            {
                // Honest "You are in this region" badge on Forest Coast (schematic).
                var hereBg = Panel(chartRt, -216f, -66f, 94f, 20f, Gold);
                var hereTxt = Label(hereBg.transform, "YOU ARE HERE", 0f, 0f, 90f, 18f, 10, Ink, TextAnchor.MiddleCenter, true);
                hereTxt.enableWordWrapping = false;
            }

            // Legend bar beneath chart.
            var legend = Panel(frame, -188f, -214f, FullChartW + 12f, 34f, Hex(0x0c1328, 0.94f)).rectTransform;
            Panel(legend, 0f, 16.5f, FullChartW + 12f, 1f, Edge);
            if (area == 0)
            {
                LegendItem(legend, -280f, icoPlayer, Color.white, townInside ? "Door" : "You");
                LegendItem(legend, -175f, icoStar, Gold, "Quest");
                LegendItem(legend, -62f, icoPin, Mint, "HUD Pin");
                LegendItem(legend, 64f, icoBridge, Gold, "Bridge");
                LegendItem(legend, 174f, icoGate, Hex(0xfd854a), "Gate");
                LegendItem(legend, 272f, icoBoat, Hex(0x8cd7ff), "Ferry");
            }
            else if (area == 3 || area == 4)
            {
                LegendItem(legend, -270f, icoPlayer, Color.white, "You");
                LegendItem(legend, -142f, icoSeal, Gold, "Next Seal");
                LegendItem(legend, 4f, icoSeal, Mint, "Lit Seal");
                LegendItem(legend, 134f, icoGate, area == 3 ? Hex(0xfd854a) : Mint, "Boss Gate");
                LegendItem(legend, 268f, icoGate, Hex(0x8cd7ff), "Town");
            }
            else if (area == 1 || area == 2)
            {
                LegendItem(legend, -200f, icoPlayer, Color.white, "You");
                LegendItem(legend, -20f, icoBoss, area == 1 ? Hex(0xfd854a) : Mint, "Guardian");
                LegendItem(legend, 180f, icoGate, Hex(0x8cd7ff), "Retreat via Pause");
            }
            else
            {
                LegendItem(legend, -230f, icoBoat, Hex(0x8cd7ff), "Ferry Route");
                LegendItem(legend, -60f, icoStar, Gold, "Cinderport");
                LegendItem(legend, 110f, icoGate, Hex(0xfd854a), "West Kiln");
                LegendItem(legend, 250f, icoGate, Mint, "Tide Shrine");
            }

            // Objective footer bar.
            var foot = Panel(frame, -188f, -264f, FullChartW + 12f, 44f, Hex(0x0c122a, 0.95f)).rectTransform;
            Panel(foot, -(FullChartW + 12f) * 0.5f + 2f, 0f, 4f, 44f, Gold);
            string footText = game.Objective;
            if(mapActiveArea==0 && game.World && game.World.FriendTarget(out _,out string friend)) footText=friend;
            if(mapActiveArea==0 && game.World && game.World.ChronicleTarget(out _,out string chronicle)) footText=chronicle;
            if(mapActiveArea==0 && HarborTales.Current(game.Progress) is HarborTales.Beat lead)
                footText=BeatHint(lead);
            Label(foot, "Objective:   " + footText, 10f, 0f, FullChartW - 24f, 38f, 16, Cream, TextAnchor.MiddleLeft, true);

            // Right Pane: Inspector Card (slightly compact in town to fit tab switcher & pager cleanly).
            if (area == 0)
            {
                var inspOuter = Panel(frame, 368f, 158f, 368f, 146f, Hex(0x977654)).rectTransform;
                var insp = Panel(inspOuter, 0f, 0f, 364f, 142f, Hex(0x101933)).rectTransform;
                mapInspectTitle = Label(insp, "", -54f, 48f, 232f, 26f, 18, Gold, TextAnchor.MiddleLeft, true);
                mapInspectTitle.enableWordWrapping = false;
                mapInspectTitle.overflowMode = TextOverflowModes.Ellipsis;
                mapInspectTitle.fontSizeMin = 12f;
                mapInspectStatusBg = Panel(insp, 118f, 48f, 102f, 22f, Blue);
                mapInspectStatus = Label(mapInspectStatusBg.transform, "", 0f, 0f, 96f, 20f, 12, Cream, TextAnchor.MiddleCenter, true);
                mapInspectStatus.enableWordWrapping = false;
                mapInspectRole = Label(insp, "", -54f, 23f, 232f, 20f, 12, Mint, TextAnchor.MiddleLeft);
                mapInspectRole.enableWordWrapping = false;
                mapInspectRole.overflowMode = TextOverflowModes.Ellipsis;
                mapInspectRole.fontSizeMin = 10f;
                mapInspectDist = Label(insp, "", 118f, 23f, 102f, 20f, 13, Cream, TextAnchor.MiddleRight, true);
                mapInspectDist.enableWordWrapping = false;
                Panel(insp, 0f, 10f, 336f, 1f, Edge);
                mapInspectBody = Label(insp, "", 0f, -22f, 336f, 52f, 13, Cream, TextAnchor.MiddleLeft);
                mapInspectHint = Label(insp, "", 0f, -57f, 336f, 18f, 11, Grey, TextAnchor.MiddleLeft, true);
                mapInspectHint.enableWordWrapping = false;
                mapInspectHint.overflowMode = TextOverflowModes.Ellipsis;
                mapInspectHint.fontSizeMin = 9f;

                freeCursor=Panel(chartRt,heroChart.x,heroChart.y,19,19,Gold,icoRing).rectTransform;
                markHelp=Label(frame,"",-185,225,244,24,13,Cream);
                int totalLandmarks = TownLandmarkCount();
                string dirTitle = townTab == 0 ? "TOWN DESTINATIONS" : "HARBOR DISTRICTS";
                Label(frame, dirTitle, 282f, 36f, 192f, 18f, 12, Grey, TextAnchor.MiddleLeft, true).enableWordWrapping = false;
                string rightTip = HarborSettings.UsingPad ?
                    HarborSettings.PadTabs+"  Tab    "+HarborSettings.ConfirmPad+"  Pin" : "Q/E: Tab  Click: Pin";
                Label(frame, rightTip, 464f, 36f, 172f, 18f, 11, Mint, TextAnchor.MiddleRight, true).enableWordWrapping = false;

                // Directory rows first in buttons so opening/switching immediately focuses the list.
                for (int i = 0; i < mapEntries.Count; i++)
                {
                    int idx = i;
                    var e = mapEntries[i];
                    float y = 11f - i * 38f;
                    AddMapRowButton(frame, 368f, y, 364f, 34f, e, () => OnDirectoryRowClicked(idx), () => ShowMapInspector(idx));
                }
                mapRowBtnCount = mapEntries.Count;

                // Tab bar & optional Landmarks pager.
                BuildTownTabAndPager(frame, totalLandmarks);
            }
            else
            {
                var inspOuter = Panel(frame, 368f, 148f, 368f, 166f, Hex(0x977654)).rectTransform;
                var insp = Panel(inspOuter, 0f, 0f, 364f, 162f, Hex(0x101933)).rectTransform;
                mapInspectTitle = Label(insp, "", -54f, 56f, 232f, 28f, 19, Gold, TextAnchor.MiddleLeft, true);
                mapInspectTitle.enableWordWrapping = false;
                mapInspectStatusBg = Panel(insp, 118f, 56f, 102f, 22f, Blue);
                mapInspectStatus = Label(mapInspectStatusBg.transform, "", 0f, 0f, 96f, 20f, 12, Cream, TextAnchor.MiddleCenter, true);
                mapInspectStatus.enableWordWrapping = false;
                mapInspectRole = Label(insp, "", -54f, 28f, 232f, 22f, 13, Mint, TextAnchor.MiddleLeft);
                mapInspectRole.enableWordWrapping = false;
                mapInspectDist = Label(insp, "", 118f, 28f, 102f, 22f, 14, Cream, TextAnchor.MiddleRight, true);
                mapInspectDist.enableWordWrapping = false;
                Panel(insp, 0f, 12f, 336f, 1f, Edge);
                mapInspectBody = Label(insp, "", 0f, -24f, 336f, 60f, 15, Cream, TextAnchor.MiddleLeft);
                mapInspectHint = Label(insp, "", 0f, -64f, 336f, 22f, 12, Grey, TextAnchor.MiddleLeft, true);
                mapInspectHint.enableWordWrapping = false;

                string dirTitle = area == 3 || area == 4 ? "ROUTE WAYPOINTS" :
                    area == 1 || area == 2 ? "ARENA LANDMARKS" : "REGIONAL GUIDE";
                Label(frame, dirTitle, 282f, 50f, 192f, 22f, 13, Grey, TextAnchor.MiddleLeft, true).enableWordWrapping = false;

                for (int i = 0; i < mapEntries.Count; i++)
                {
                    int idx = i;
                    var e = mapEntries[i];
                    float y = 18f - i * 39f;
                    AddMapRowButton(frame, 368f, y, 364f, 35f, e, () => OnDirectoryRowClicked(idx), () => ShowMapInspector(idx));
                }
                mapRowBtnCount = mapEntries.Count;
            }

            // Bottom action buttons.
            if (area == 0)
            {
                mapClearPinBtn = ActionButton(frame, "Clear pin", 274f, -268f, 176f, ClearMapPin, false, 40f);
                mapClearPinLabel = mapClearPinBtn.GetComponentInChildren<TMP_Text>();
                ActionButton(frame, "Back", 462f, -268f, 176f, close, false, 40f);
            }
            else
            {
                ActionButton(frame, "Back", 368f, -268f, 220f, close, true, 40f);
            }

            // Choose sensible initial focus: pinned spot/landmark -> active quest/route spot -> 0.
            int initial = 0;
            if (area == 0)
            {
                if (townTab == 0)
                {
                    if (mapPinSpot >= 0 && mapPinSpot < mapEntries.Count) initial = mapPinSpot;
                    else
                    {
                        int q = TownQuestSpot();
                        if (q >= 0 && q < mapEntries.Count) initial = q;
                    }
                }
                else if (mapPinLandmark >= 0)
                {
                    for (int i = 0; i < mapEntries.Count; i++)
                    {
                        if (mapEntries[i].isLandmark && mapEntries[i].id == mapPinLandmark) { initial = i; break; }
                    }
                }
            }
            else if (area == 3 || area == 4)
            {
                initial = Mathf.Clamp(RouteNextSpot(mask), 0, mapEntries.Count - 1);
            }

            mapSelectedIndex = mapEntries.Count > 0 ? Mathf.Clamp(initial, 0, mapEntries.Count - 1) : 0;
            Select(mapRowBtnCount > 0 ? mapSelectedIndex : buttons.Count - 1);
            mapLastFocus = focus;
            RefreshMapVisuals();

            var watcher = frame.gameObject.AddComponent<MapWatcher>();
            watcher.owner = this;
        }

        void BuildMapEntries(int area, HarborWorld world, HarborProgress progress, int mask)
        {
            int stage = progress.stage;
            if (area == 0)
            {
                if (townTab == 1)
                {
                    BuildTownLandmarkEntries();
                    return;
                }
                int questSpot = TownQuestSpot();
                for (int i = 0; i < 7; i++)
                {
                    Vector2 wp = SpotPos(world, 0, i);
                    string status;
                    Color statusCol;
                    string detail;
                    Sprite icon;
                    Color iconCol;

                    if (i == 0)
                    {
                        icon = questSpot == 0 ? icoStar : icoNpc;
                        iconCol = questSpot == 0 ? Gold : Cream;
                        if (progress.NeedsPip)
                        {
                            status = "OFFICE"; statusCol = Grey;
                            detail = "The captain is making room at the pier for the fleet. Pip is waiting by the lighthouse.";
                        }
                        else if (stage == 0)
                        {
                            status = "QUEST"; statusCol = Gold;
                            detail = "Accept the harbor charter (+10 G, +40 XP) to open the West Kiln gate.";
                        }
                        else if (stage == 3)
                        {
                            status = "REWARD"; statusCol = Gold;
                            detail = "Both guardians fell! Collect +30 G, +40 XP and +1 lasting damage.";
                        }
                        else if (stage == HarborProgress.Complete)
                        {
                            status = "CHARTER"; statusCol = Gold;
                            detail = "Pip and Mum are home. Meet Mara for news from the inland roads.";
                        }
                        else if (progress.OnWatch || progress.WatchOffer)
                        {
                            status = progress.OnWatch ? "SAILING" : "WATCH";
                            statusCol = Gold;
                            detail = progress.WatchGoal;
                        }
                        else if (stage == HarborProgress.Inland)
                        {
                            status = progress.AllInlandCleared ? "RETURN" : "INLAND";
                            statusCol = Gold;
                            detail = progress.AllInlandCleared ? "Five roads open. Meet Mara in Bell Square." :
                                "Sail from South Pier. Your journal lists the roads to all five keeps.";
                        }
                        else if (stage >= HarborProgress.Legend)
                        {
                            status = "OPEN"; statusCol = Mint;
                            detail = "The morning ferry is running. Both gates are open for rematches.";
                        }
                        else
                        {
                            status = "ACTIVE"; statusCol = Cream;
                            detail = "Harbor Office in Bell Square. Ask Mara about the rescue.";
                        }
                    }
                    else if (i == 1)
                    {
                        icon = icoNpc; iconCol = Hex(0xffb46e);
                        bool maxed = progress.forgeRank >= HarborProgress.MaxRank;
                        status = maxed ? "MAX 3/3" : "FORGE " + progress.forgeRank + "/3";
                        statusCol = maxed ? Mint : Cream;
                        detail = maxed
                            ? "Equipment fully tempered (+3 permanent damage)."
                            : "Temper weapons for +1 permanent damage. Next upgrade costs " + progress.Price + " gold.";
                    }
                    else if (i == 2)
                    {
                        icon = icoNpc; iconCol = Mint;
                        status = "FREE REST"; statusCol = Mint;
                        detail = "Rest for free to restore full HP, MP and stamina, and save your progress.";
                    }
                    else if (i == 3)
                    {
                        icon = questSpot == 3 ? icoStar : icoNpc;
                        iconCol = questSpot == 3 ? Gold : Hex(0xffe49e);
                        status = questSpot == 3 ? "QUEST" : "GUIDE"; statusCol = questSpot == 3 ? Gold : Grey;
                        detail = questSpot == 3 ? "Watch the ships arrive with Pip. Bring the little bell from his letter." :
                            "Stands near the southeast lighthouse and gives directions across Cinderport.";
                    }
                    else if (i == 4)
                    {
                        bool open = progress.CanEnter(0);
                        bool cleared = stage >= 2;
                        icon = questSpot == 4 ? icoStar : icoGate;
                        iconCol = open ? Hex(0xfd854a) : cleared ? Mint : Hex(0x7c8aa6);
                        if (stage == 1 && open)
                        {
                            status = "OPEN / QUEST"; statusCol = Gold;
                            detail = "Western gate to Ashen Causeway and West Kiln (Kiln Warden).";
                        }
                        else if (cleared && open)
                        {
                            status = "DONE / OPEN"; statusCol = Mint;
                            detail = "Kiln Warden defeated. Gate remains open for a rematch via Ashen Causeway.";
                        }
                        else if (cleared)
                        {
                            status = "CLEARED"; statusCol = Mint;
                            detail = "Kiln Warden defeated. Reopens for rematches after claiming Mara's bounty.";
                        }
                        else
                        {
                            status = "SEALED"; statusCol = Grey;
                            detail = "Sealed until you speak with Captain Mara at the Harbor Office.";
                        }
                    }
                    else if (i == 5)
                    {
                        bool open = progress.CanEnter(1);
                        bool cleared = stage >= 3;
                        icon = questSpot == 5 ? icoStar : icoGate;
                        iconCol = open ? Mint : cleared ? Mint : Hex(0x7c8aa6);
                        if (stage == 2 && open)
                        {
                            status = "OPEN / QUEST"; statusCol = Gold;
                            detail = "Eastern gate to Saltwind Reach and Tide Shrine (Tide Oracle).";
                        }
                        else if (cleared && open)
                        {
                            status = "DONE / OPEN"; statusCol = Mint;
                            detail = "Tide Oracle defeated. Gate remains open for a rematch via Saltwind Reach.";
                        }
                        else if (cleared)
                        {
                            status = "CLEARED"; statusCol = Mint;
                            detail = "Tide Oracle defeated. Return to Captain Mara to claim your reward.";
                        }
                        else
                        {
                            status = "SEALED"; statusCol = Grey;
                            detail = progress.NeedsLens ? "Find Fen in Clock House for a fresh lens. Sail to Bell Ruins from the south pier." : "Sealed until the Kiln Warden in West Kiln is defeated.";
                        }
                    }
                    else
                    {
                        icon = icoBoat; iconCol = Hex(0x8cd7ff);
                        status = "FERRY"; statusCol = Hex(0x8cd7ff);
                        detail = progress.journey ? "Boats leave here for Lantern Wood, Eastwatch and Bell Ruins." : "Take the ferry back to Lantern Wood.";
                        if (progress.NeedsLens) { icon=icoStar; status="QUEST"; iconCol=statusCol=Gold; }
                    }

                    mapEntries.Add(new MapEntry
                    {
                        id = i,
                        title = TownPlaceNames[i],
                        role = TownRoles[i],
                        status = status,
                        statusColor = statusCol,
                        detail = detail,
                        chartTag = TownChartTags[i],
                        worldPos = wp,
                        chartPos = WorldToChart(wp, 0, FullChartW, FullChartH),
                        hasWorldPos = true,
                        pinnable = true,
                        icon = icon,
                        iconColor = iconCol
                    });
                }
                return;
            }

            if (area == 3 || area == 4)
            {
                bool east = area == 4;
                string bossZone = east ? "Tide Shrine" : "West Kiln";
                string sealName = east ? "Tide Seal" : "Ash Seal";
                bool s1 = (mask & 1) != 0;
                bool s2 = (mask & 2) != 0;
                bool ready = (mask & 3) == 3;
                Color theme = east ? Mint : Hex(0xfd854a);

                Vector2 p0 = SpotPos(world, area, 0);
                Vector2 p1 = SpotPos(world, area, 1);
                Vector2 p2 = SpotPos(world, area, 2);
                Vector2 p3 = SpotPos(world, area, 3);

                mapEntries.Add(new MapEntry
                {
                    id = 0,
                    title = "Cinderport Entrance",
                    role = east ? "West Return Gate" : "East Return Gate",
                    status = "RETURN",
                    statusColor = Hex(0x8cd7ff),
                    detail = game.AtLevelCap ? "Rest here or travel back to Cinderport." :
                        "Level up at this waylight or travel back to Cinderport.",
                    chartTag = "To Port",
                    worldPos = p0,
                    chartPos = WorldToChart(p0, area, FullChartW, FullChartH),
                    hasWorldPos = true,
                    icon = icoGate,
                    iconColor = Hex(0x8cd7ff)
                });
                mapEntries.Add(new MapEntry
                {
                    id = 1,
                    title = sealName + " I",
                    role = "First Mechanism (Step 1 of 2)",
                    status = s1 ? "LIT" : "NEXT",
                    statusColor = s1 ? Mint : Gold,
                    detail = s1
                        ? "Mechanism I is active. Proceed to " + sealName + " II."
                        : progress.HeraldCleared((area-3)*2) ? "Touch this seal to light it. Then head south." : "Defeat the spirit here, then light this seal.",
                    chartTag = "Seal I",
                    worldPos = p1,
                    chartPos = WorldToChart(p1, area, FullChartW, FullChartH),
                    hasWorldPos = true,
                    icon = icoSeal,
                    iconColor = s1 ? Mint : Gold
                });
                mapEntries.Add(new MapEntry
                {
                    id = 2,
                    title = sealName + " II",
                    role = "Second Mechanism (Step 2 of 2)",
                    status = s2 ? "LIT" : s1 ? "NEXT" : "LOCKED",
                    statusColor = s2 ? Mint : s1 ? Gold : Grey,
                    detail = s2
                        ? "Mechanism II is active. The " + bossZone + " entrance is unsealed."
                        : s1
                            ? (progress.HeraldCleared((area-3)*2+1) ? "Light it to open the " + bossZone + " gate." : "Defeat the southern spirit first, then light this seal.")
                            : "Locked until " + sealName + " I is lit first.",
                    chartTag = "Seal II",
                    worldPos = p2,
                    chartPos = WorldToChart(p2, area, FullChartW, FullChartH),
                    hasWorldPos = true,
                    icon = icoSeal,
                    iconColor = s2 ? Mint : s1 ? Gold : Hex(0x7c8aa6)
                });
                mapEntries.Add(new MapEntry
                {
                    id = 3,
                    title = bossZone + " Gate",
                    role = east ? "East Boss Entrance" : "West Boss Entrance",
                    status = ready ? "OPEN" : "SEALED",
                    statusColor = ready ? theme : Grey,
                    detail = ready
                        ? (game.AtLevelCap ? "Rest here" : "Level up here") + " or challenge the " + (east ? "Tide Oracle." : "Kiln Warden.")
                        : "Sealed until both " + sealName + " I and II are lit in sequence (" + ((s1 ? 1 : 0) + (s2 ? 1 : 0)) + "/2).",
                    chartTag = bossZone,
                    worldPos = p3,
                    chartPos = WorldToChart(p3, area, FullChartW, FullChartH),
                    hasWorldPos = true,
                    icon = icoGate,
                    iconColor = ready ? theme : Hex(0x7c8aa6)
                });
                return;
            }

            if (area == 1 || area == 2)
            {
                bool tide = area == 2;
                var boss = world ? world.Boss : null;
                Vector2 bossPos = boss ? (Vector2)boss.transform.position : new Vector2(4.42f, 1.07f);
                bool defeated = boss && boss.IsDefeated;
                mapEntries.Add(new MapEntry
                {
                    id = 0,
                    title = tide ? "Tide Oracle" : "Kiln Warden",
                    role = tide ? "Tide Shrine Guardian" : "West Kiln Guardian",
                    status = defeated ? "DEFEATED" : boss ? "PHASE " + boss.Phase : "ACTIVE",
                    statusColor = defeated ? Mint : tide ? Mint : Hex(0xfd854a),
                    detail = defeated
                        ? "Guardian defeated. Return to Cinderport to continue your charter."
                        : boss
                            ? boss.Health + " / " + boss.MaxHealth + " HP remaining. Watch floor telegraphs and manage stamina."
                            : "Arena guardian awaits across the floor.",
                    chartTag = tide ? "Oracle" : "Warden",
                    worldPos = bossPos,
                    chartPos = WorldToChart(bossPos, area, FullChartW, FullChartH),
                    hasWorldPos = true,
                    icon = icoBoss,
                    iconColor = defeated ? Mint : tide ? Mint : Hex(0xfd854a)
                });
                Vector2 entry = world ? world.Spawn : new Vector2(-5f, -1.2f);
                mapEntries.Add(new MapEntry
                {
                    id = 1,
                    title = "Arena Arrival",
                    role = "Retreat Info",
                    status = "PAUSE",
                    statusColor = Grey,
                    detail = "No fast travel from the map. Open the Pause menu to retreat safely to Cinderport.",
                    chartTag = "Arrival",
                    worldPos = entry,
                    chartPos = WorldToChart(entry, area, FullChartW, FullChartH),
                    hasWorldPos = true,
                    icon = icoGate,
                    iconColor = Hex(0x8cd7ff)
                });
                return;
            }

            // Area < 0: Original map schematic (honest regional overview, never fabricated positions).
            bool onStartPath = world != null;
            Vector2 ferryWorld = onStartPath ? world.Spots[HarborWorld.Ferry] : Vector2.zero;
            mapEntries.Add(new MapEntry
            {
                id = 0,
                title = "Cinderport Ferry",
                role = "Forest Coast Landing",
                status = onStartPath ? "NEARBY" : "LANTERN WOOD",
                statusColor = Hex(0x8cd7ff),
                detail = onStartPath
                    ? "Follow the compass bearing to the ferry sign beside the starting path to sail to Cinderport."
                    : "You are deeper in the original region. Return to Lantern Wood to board the Cinderport ferry.",
                chartTag = "Ferry Pier",
                worldPos = ferryWorld,
                chartPos = new Vector2(-178f, -106f),
                hasWorldPos = onStartPath,
                icon = icoBoat,
                iconColor = Hex(0x8cd7ff)
            });
            mapEntries.Add(new MapEntry
            {
                id = 1,
                title = "Cinderport Harbor",
                role = "Harbor Town / Hub",
                status = stage >= 4 ? "SAVED" : "STAGE " + stage + "/4",
                statusColor = stage >= 4 ? Mint : Gold,
                detail = HarborLore.Objective(stage),
                chartTag = "Cinderport",
                chartPos = new Vector2(40f, 32f),
                hasWorldPos = false,
                icon = icoStar,
                iconColor = Gold
            });
            bool kilnDone = stage >= 2;
            bool kilnOpen = progress.CanEnter(0);
            mapEntries.Add(new MapEntry
            {
                id = 2,
                title = "West Kiln",
                role = "Via Ashen Causeway (West)",
                status = kilnDone ? "CLEARED" : kilnOpen ? "OPEN" : "SEALED",
                statusColor = kilnDone ? Mint : kilnOpen ? Hex(0xfd854a) : Grey,
                detail = kilnDone
                    ? "Kiln Warden defeated."
                    : kilnOpen
                        ? "Unlocked! Sail to Cinderport and take the western gate."
                        : "Speak with Captain Mara in Cinderport to open this route.",
                chartTag = "West Kiln",
                chartPos = new Vector2(-148f, 96f),
                hasWorldPos = false,
                icon = icoGate,
                iconColor = kilnDone ? Mint : kilnOpen ? Hex(0xfd854a) : Hex(0x7c8aa6)
            });
            bool shrineDone = stage >= 3;
            bool shrineOpen = progress.CanEnter(1);
            mapEntries.Add(new MapEntry
            {
                id = 3,
                title = "Tide Shrine",
                role = "Via Saltwind Reach (East)",
                status = shrineDone ? "CLEARED" : shrineOpen ? "OPEN" : "SEALED",
                statusColor = shrineDone ? Mint : shrineOpen ? Mint : Grey,
                detail = shrineDone
                    ? "Tide Oracle defeated."
                    : shrineOpen
                        ? "Unlocked! Sail to Cinderport and take the eastern gate."
                        : "Unlocks after defeating the Kiln Warden in West Kiln.",
                chartTag = "Tide Shrine",
                chartPos = new Vector2(220f, 96f),
                hasWorldPos = false,
                icon = icoGate,
                iconColor = shrineDone ? Mint : shrineOpen ? Mint : Hex(0x7c8aa6)
            });
        }

        void AddMapRowButton(Transform parent, float x, float y, float w, float h, MapEntry entry, Action onClick, Action onHover)
        {
            var border = Panel(parent, x, y, w, h, Hex(0x546b8b));
            var fill = Panel(border.transform, 0f, 0f, w - 4f, h - 4f, Color.white);
            fill.raycastTarget = true;
            var b = border.gameObject.AddComponent<Button>();
            b.targetGraphic = fill;
            var colors = b.colors;
            colors.normalColor = Hex(0x1b2b49);
            colors.highlightedColor = Hex(0x2e5879);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = Hex(0x14223c);
            colors.fadeDuration = 0.05f;
            b.colors = colors;
            b.navigation = new Navigation { mode = Navigation.Mode.None };

            var pip = Panel(border.transform, -w * 0.5f + 10f, 0f, 6f, h - 12f, entry.iconColor);
            mapRowPips.Add(pip);

            var title = Label(border.transform, entry.title, -32f, 0f, 212f, h - 6f, 15, Cream, TextAnchor.MiddleLeft, true);
            title.enableWordWrapping = false;
            title.overflowMode = TextOverflowModes.Ellipsis;
            title.fontSizeMin = 10f;

            var badge = Label(border.transform, entry.status, 118f, 0f, 108f, h - 6f, 12, entry.statusColor, TextAnchor.MiddleRight, true);
            badge.enableWordWrapping = false;
            mapRowBadges.Add(badge);

            buttons.Add(b);
            b.onClick.AddListener(() =>
            {
                if (!b.isActiveAndEnabled || game.Busy) return;
                if (tap) sound.PlayOneShot(tap, 0.22f);
                onClick();
            });
            var relay = border.gameObject.AddComponent<MapHoverRelay>();
            relay.onEnter = onHover;
        }

        void LegendItem(Transform parent, float x, Sprite sprite, Color col, string text)
        {
            Panel(parent, x - 34f, 0f, 14f, 14f, col, sprite);
            var lbl = Label(parent, text, x + 16f, 0f, 82f, 24f, 12, Cream, TextAnchor.MiddleLeft, true);
            lbl.enableWordWrapping = false;
        }

        void FocusMapEntry(int idx)
        {
            if (idx < 0 || idx >= mapEntries.Count) return;
            mapSelectedIndex = idx;
            if (idx < buttons.Count)
            {
                Select(idx);
                mapLastFocus = focus;
            }
            ShowMapInspector(idx);
        }

        void OnChartPinClicked(int idx)
        {
            if (idx < 0 || idx >= mapEntries.Count) return;
            if (tap) sound.PlayOneShot(tap, 0.22f);
            FocusMapEntry(idx);
            if (mapEntries[idx].pinnable) TogglePin(mapEntries[idx].id, mapEntries[idx].isLandmark);
        }

        void OnDirectoryRowClicked(int idx)
        {
            if (idx < 0 || idx >= mapEntries.Count) return;
            mapSelectedIndex = idx;
            if (mapEntries[idx].pinnable) TogglePin(mapEntries[idx].id, mapEntries[idx].isLandmark);
            else ShowMapInspector(idx);
        }

        void TogglePin(int id, bool isLandmark)
        {
            if (mapActiveArea != 0) return;
            customPin=null;
            if (isLandmark)
            {
                mapPinLandmark = mapPinLandmark == id ? -1 : id;
                if (mapPinLandmark >= 0) mapPinSpot = -1;
            }
            else
            {
                mapPinSpot = mapPinSpot == id ? -1 : id;
                if (mapPinSpot >= 0) mapPinLandmark = -1;
            }
            mapPinWorld = game ? game.World : null;
            mapPinProgress = game ? game.Progress : null;
            mapPinArea = mapActiveArea;
            RefreshMapVisuals();
        }

        void ClearMapPin()
        {
            if (!HasTownPin) return;
            customPin=null;
            mapPinSpot = -1;
            mapPinLandmark = -1;
            if(page==Page.Map) RefreshMapVisuals();
        }

        bool IsEntryPinned(MapEntry e)
        {
            if (mapActiveArea != 0 || !e.pinnable) return false;
            return e.isLandmark ? e.id == mapPinLandmark : e.id == mapPinSpot;
        }

        void RefreshMapVisuals()
        {
            int questIdx = mapActiveArea == 0 ? TownQuestSpot() :
                (mapActiveArea == 3 || mapActiveArea == 4) && game && game.World ? RouteNextSpot(game.World.RouteMask) : -1;

            for (int i = 0; i < mapEntries.Count; i++)
            {
                var e = mapEntries[i];
                bool pinned = IsEntryPinned(e);
                if (i < mapRowBadges.Count && mapRowBadges[i])
                {
                    mapRowBadges[i].text = pinned ? "PINNED" : e.status;
                    mapRowBadges[i].color = pinned ? Gold : e.statusColor;
                }
                if (i < mapRowPips.Count && mapRowPips[i])
                {
                    mapRowPips[i].color = pinned ? Gold : e.iconColor;
                }
                if (i < mapChartIcons.Count && mapChartIcons[i])
                {
                    mapChartIcons[i].sprite = pinned ? icoPin : e.icon;
                    mapChartIcons[i].color = pinned ? Gold : e.iconColor;
                }
            }

            if (mapActiveArea == 0)
            {
                PlaceTownCourseAndPins(game ? game.World : null);
            }
            else
            {
                if (mapQuestRing)
                {
                    bool showQuest = questIdx >= 0 && questIdx < mapEntries.Count;
                    mapQuestRing.gameObject.SetActive(showQuest);
                    if (showQuest) mapQuestRing.anchoredPosition = mapEntries[questIdx].chartPos;
                }

                if (mapPinRing) mapPinRing.gameObject.SetActive(false);

                if (mapCourseLine)
                {
                    if ((mapActiveArea == 3 || mapActiveArea == 4) && questIdx >= 0 && questIdx < mapEntries.Count && mapPlayerDot)
                    {
                        PlaceSegment(mapCourseLine, mapPlayerDot.anchoredPosition, mapEntries[questIdx].chartPos);
                    }
                    else
                    {
                        mapCourseLine.gameObject.SetActive(false);
                    }
                }
            }

            if (mapClearPinLabel)
            {
                mapClearPinLabel.text = HasTownPin ? "Clear pin" : "No pin";
                mapClearPinLabel.color = HasTownPin ? Cream : Grey;
            }

            if (mapEntries.Count > 0) ShowMapInspector(Mathf.Clamp(mapSelectedIndex, 0, mapEntries.Count - 1));
        }

        void ShowMapInspector(int idx)
        {
            if (idx < 0 || idx >= mapEntries.Count) return;
            mapSelectedIndex = idx;
            var e = mapEntries[idx];
            bool pinned = IsEntryPinned(e);

            if (mapSelectRing)
            {
                mapSelectRing.gameObject.SetActive(true);
                mapSelectRing.anchoredPosition = e.chartPos;
            }

            if (mapInspectTitle) mapInspectTitle.text = e.title;
            if (mapInspectRole) mapInspectRole.text = e.role;
            if (mapInspectStatus)
            {
                mapInspectStatus.text = pinned ? "PINNED" : e.status;
                mapInspectStatus.color = pinned ? Ink : e.statusColor;
            }
            if (mapInspectStatusBg)
            {
                mapInspectStatusBg.color = pinned ? Gold : Blue;
            }
            Vector2 heroPos = PlayerWorldPos(game ? game.World : null);
            if (mapInspectDist)
            {
                if (e.hasWorldPos)
                {
                    Vector2 delta = e.worldPos - heroPos;
                    float dist = delta.magnitude;
                    mapInspectDist.text = dist < 1.8f ? "Here" : Bearings[BearingIndex(delta)] + "  " + CachedDistance(dist);
                    mapInspectDist.color = dist < 1.8f ? Mint : Cream;
                }
                else
                {
                    mapInspectDist.text = "Regional";
                    mapInspectDist.color = Grey;
                }
            }
            if (mapInspectBody)
            {
                string bodyText = e.detail;
                if (mapActiveArea == 0 && e.hasWorldPos)
                {
                    Vector2 wp = SafeWaypoint(heroPos, e.worldPos);
                    if (IsBridgeWaypoint(heroPos, e.worldPos, wp))
                    {
                        Vector2 bd = wp - heroPos;
                        bodyText += "\nRoute: head " + Bearings[BearingIndex(bd)] + " (" + CachedDistance(bd.magnitude) + ") to the next turn.";
                    }
                }
                mapInspectBody.text = bodyText;
            }
            if (mapInspectHint)
            {
                if (e.pinnable)
                {
                    mapInspectHint.text = pinned
                        ? (HarborSettings.UsingPad ? "Press "+HarborSettings.ConfirmPad+" to remove HUD pin." : "Click or Enter to remove HUD pin.")
                        : (HarborSettings.UsingPad ? "Press "+HarborSettings.ConfirmPad+" to pin destination on HUD." : "Enter or click to pin. Travel at signposts.");
                    mapInspectHint.color = pinned ? Gold : Mint;
                }
                else
                {
                    mapInspectHint.text = "Use arrows, stick or mouse to inspect. No fast travel.";
                    mapInspectHint.color = Grey;
                }
            }
        }

        Vector2? customPin;
        RectTransform freeCursor;
        TMP_Text markHelp;
        float pinErrorUntil;

        void FreePinInput()
        {
            if(!freeCursor || mapActiveArea!=0 || !PlayerController.Instance) return;
            var chart=(RectTransform)freeCursor.parent;
            var pad=UnityEngine.InputSystem.Gamepad.current;
            bool stick=pad!=null && HarborSettings.UsingPad;
            freeCursor.gameObject.SetActive(stick);
            Vector2 at;
            if(stick)
            {
                at=freeCursor.anchoredPosition+pad.rightStick.ReadValue()*Time.unscaledDeltaTime*295;
                at.x=Mathf.Clamp(at.x,-FullChartW/2,FullChartW/2);
                at.y=Mathf.Clamp(at.y,-FullChartH/2,FullChartH/2);
                freeCursor.anchoredPosition=at;
            }
            else if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(chart,Input.mousePosition,null,out at)) return;
            markHelp.text=Time.unscaledTime<pinErrorUntil ? "Choose reachable ground" :
                stick ? "Right stick   /   Press to mark" : "Right-click to mark";
            if(!chart.rect.Contains(at) || !(stick ? pad.rightStickButton.wasPressedThisFrame : Input.GetMouseButtonDown(1))) return;
            AreaBounds(0,out float x0,out float x1,out float y0,out float y1);
            var point=new Vector2(Mathf.Lerp(x0,x1,.5f+at.x/FullChartW),Mathf.Lerp(y0,y1,.5f+at.y/FullChartH));
            if(!PortPlan.TryPin(PlayerWorldPos(game.World),point,out var snapped))
            {
                pinErrorUntil=Time.unscaledTime+1.3f;
                return;
            }
            pinErrorUntil=0;
            customPin=snapped;
            mapPinSpot=mapPinLandmark=-1;
            RefreshMapVisuals();
            PlayChime();
        }

        void TickMapScreen()
        {
            if (page != Page.Map) return;
            FreePinInput();
            TickTownMapShortcuts();
            if (Time.frameCount > changedAt && buttons.Count > 0)
            {
                bool up = Input.GetKeyDown(KeyCode.W);
                bool down = Input.GetKeyDown(KeyCode.S);
                if (up != down) Select(focus + (down ? 1 : -1));
            }
            if (focus != mapLastFocus)
            {
                mapLastFocus = focus;
                if (focus >= 0 && focus < mapRowBtnCount && focus < mapEntries.Count) ShowMapInspector(focus);
            }
            float t = Time.unscaledTime;
            float s1 = 1f + 0.1f * Mathf.Sin(t * 4.5f);
            float s2 = 1f + 0.12f * Mathf.Sin(t * 5.2f + 1.2f);
            if (mapSelectRing && mapSelectRing.gameObject.activeSelf)
                mapSelectRing.localScale = new Vector3(s1, s1, 1f);
            if (mapQuestRing && mapQuestRing.gameObject.activeSelf)
                mapQuestRing.localScale = new Vector3(s2, s2, 1f);
            if (mapPinRing && mapPinRing.gameObject.activeSelf)
                mapPinRing.localScale = new Vector3(s2, s2, 1f);
            if (townBridgeCallout && townBridgeCallout.gameObject.activeSelf)
                townBridgeCallout.localScale = new Vector3(s1, s1, 1f);
        }

        sealed class MapWatcher : MonoBehaviour
        {
            internal HarborUI owner;
            void Update() { if (owner) owner.TickMapScreen(); }
        }

        sealed class MapHoverRelay : MonoBehaviour, IPointerEnterHandler
        {
            internal Action onEnter;
            public void OnPointerEnter(PointerEventData eventData) { onEnter?.Invoke(); }
        }

        // =====================================================================
        // PROCEDURAL PIXEL NAUTICAL CHARTS & ICON SPRITES
        // =====================================================================

        static Sprite ChartSpriteFor(int area)
        {
            switch (area)
            {
                case 0: return chartTown ? chartTown : (chartTown = BuildTownChart());
                case 3: return chartWestRoute ? chartWestRoute : (chartWestRoute = BuildRouteChart(false));
                case 4: return chartEastRoute ? chartEastRoute : (chartEastRoute = BuildRouteChart(true));
                case 1: return chartKiln ? chartKiln : (chartKiln = BuildArenaChart(false));
                case 2: return chartShrine ? chartShrine : (chartShrine = BuildArenaChart(true));
                default: return chartRegion ? chartRegion : (chartRegion = BuildRegionalChart());
            }
        }

        static Color32 Rgb32(int hex, byte a = 255) =>
            new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, a);

        static Sprite MakePixelSprite(string name, int w, int h, Color32[] pixels)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "HarborMap " + name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            var sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
            sp.name = tex.name;
            sp.hideFlags = HideFlags.DontSave;
            return sp;
        }

        static Sprite MakeGlyphSprite(string name, string[] rows, string paletteChars, int[] paletteHex)
        {
            int h = rows.Length;
            int w = rows[0].Length;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                string row = rows[y];
                for (int x = 0; x < w; x++)
                {
                    int idx = paletteChars.IndexOf(row[x]);
                    if (idx < 0) continue;
                    px[(h - 1 - y) * w + x] = Rgb32(paletteHex[idx]);
                }
            }
            return MakePixelSprite(name, w, h, px);
        }

        static void EnsureMapSprites()
        {
            if (icoPlayer) return;

            icoPlayer = MakeGlyphSprite("player", new[] {
                ".....xxx.....",
                "....xwwwx....",
                "...xwwwwwx...",
                "..xwwgggwwx..",
                ".xwwgggggwwx.",
                "xwwggwwwggwwx",
                "xwwgwwwwwgwwx",
                "xwwggwwwggwwx",
                ".xwwgggggwwx.",
                "..xwwgggwwx..",
                "...xwwwwwx...",
                "....xwwwx....",
                ".....xxx....."
            }, "xwg", new[] { 0x10152d, 0xffffff, 0x79e5cf });

            icoArrow = MakeGlyphSprite("arrow", new[] {
                "......xxx......",
                ".....xwwwx.....",
                "....xwwwwwx....",
                "...xwwwwwwwx...",
                "..xwwwwwwwwwx..",
                ".xwwwwwwwwwwwx.",
                ".xxxxwwwwwxxxx.",
                "....xwwwwwx....",
                "....xwwwwwx....",
                "....xwwwwwx....",
                "....xwwwwwx....",
                "....xwwwwwx....",
                "....xwwwwwx....",
                ".....xxxxx.....",
                "..............."
            }, "xw", new[] { 0x10152d, 0xffffff });

            icoPin = MakeGlyphSprite("pin", new[] {
                ".....xxxxx.....",
                "...xxwwwwwxx...",
                "..xwwwwwwwwwx..",
                ".xwwwxxxxxwwwx.",
                ".xwwxxwwwxxwwx.",
                ".xwwxwwwwwxwwx.",
                ".xwwxxwwwxxwwx.",
                "..xwwwxxxwwwx..",
                "...xwwwwwwwx...",
                "....xwwwwwx....",
                ".....xwwwx.....",
                "......xwx......",
                ".......x......."
            }, "xw", new[] { 0x10152d, 0xffffff });

            icoStar = MakeGlyphSprite("star", new[] {
                "......xxx......",
                "......xwx......",
                ".....xwwwx.....",
                "....xwwwwwx....",
                "xxxxxwwwwwxxxxx",
                "xwwwwwwwwwwwwwx",
                ".xwwwwwwwwwwwx.",
                "..xwwwwwwwwwx..",
                "...xwwwwwwwx...",
                "..xwwwwwwwwwx..",
                "..xwwwwxwwwwx..",
                ".xwwwxx.xxwwwx.",
                ".xxxx.....xxxx."
            }, "xw", new[] { 0x10152d, 0xffffff });

            icoGate = MakeGlyphSprite("gate", new[] {
                "....xxxxxxx....",
                "..xxwwwwwwwxx..",
                ".xwwwwwwwwwwwx.",
                ".xwwwxxxxxwwwx.",
                "xwwwx.....xwwwx",
                "xwwwx.....xwwwx",
                "xwwwx.....xwwwx",
                "xwwwx.....xwwwx",
                "xwwwx.....xwwwx",
                "xwwwx.....xwwwx",
                "xwwwx.....xwwwx",
                "xxxxx.....xxxxx"
            }, "xw", new[] { 0x10152d, 0xffffff });

            icoBoat = MakeGlyphSprite("boat", new[] {
                "......xx.......",
                "......xwx......",
                ".....xwwwx.....",
                "....xwwwwwx....",
                "...xwwwwwwwx...",
                "..xwwwwwwwwwx..",
                "......xx.......",
                "xxxxxxxxxxxxxxx",
                ".xwwwwwwwwwwwx.",
                "..xwwwwwwwwwx..",
                "...xxxxxxxxx..."
            }, "xw", new[] { 0x10152d, 0xffffff });

            icoSeal = MakeGlyphSprite("seal", new[] {
                ".....xxx.....",
                "....xwwwx....",
                "...xwwwwwx...",
                "..xwwwxwwwx..",
                ".xwwwxwxwwwx.",
                "xwwwxwwwxwwwx",
                "xwwwxwwwxwwwx",
                ".xwwwxwxwwwx.",
                "..xwwwxwwwx..",
                "...xwwwwwx...",
                "....xwwwx....",
                ".....xxx....."
            }, "xw", new[] { 0x10152d, 0xffffff });

            icoNpc = MakeGlyphSprite("npc", new[] {
                "...xxxxx...",
                "..xwwwwwx..",
                ".xwwwwwwwx.",
                "xwwwwwwwwwx",
                "xwwwwwwwwwx",
                "xwwwwwwwwwx",
                "xwwwwwwwwwx",
                "xwwwwwwwwwx",
                ".xwwwwwwwx.",
                "..xwwwwwx..",
                "...xxxxx..."
            }, "xw", new[] { 0x10152d, 0xffffff });

            icoBoss = MakeGlyphSprite("boss", new[] {
                ".xx...xxx...xx.",
                "xwwx.xwwwx.xwwx",
                "xwwwxwwwwwxwwwx",
                ".xwwwwwwwwwwwx.",
                ".xwwwwwwwwwwwx.",
                ".xwwxxwwwxxwwx.",
                ".xwwxxwwwxxwwx.",
                ".xwwwwwwwwwwwx.",
                "..xwwwxxxwwwx..",
                "..xwwxwwwxwwx..",
                "...xxxxxxxxx..."
            }, "xw", new[] { 0x10152d, 0xffffff });

            // Crisp 24x24 pixel ring.
            const int rn = 24;
            var rpx = new Color32[rn * rn];
            for (int y = 0; y < rn; y++)
            for (int x = 0; x < rn; x++)
            {
                float dx = (x + 0.5f) / rn * 2f - 1f;
                float dy = (y + 0.5f) / rn * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d <= 0.98f && d >= 0.72f)
                    rpx[y * rn + x] = d >= 0.9f || d <= 0.78f ? Rgb32(0x10152d, 220) : Rgb32(0xffffff, 255);
            }
            icoRing = MakePixelSprite("ring", rn, rn, rpx);

            // Subtle dashed line texture (8x2).
            var dpx = new Color32[8 * 2];
            for (int y = 0; y < 2; y++)
            for (int x = 0; x < 8; x++)
                dpx[y * 8 + x] = x < 5 ? Rgb32(0xffffff, 235) : Rgb32(0xffffff, 70);
            icoDash = MakePixelSprite("dash", 8, 2, dpx);

            // 33x33 pixel nautical compass rose.
            const int cn = 33, c = 16;
            var cpx = new Color32[cn * cn];
            for (int y = 0; y < cn; y++)
            for (int x = 0; x < cn; x++)
            {
                int dx = x - c, dy = y - c;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                int ax = Mathf.Abs(dx), ay = Mathf.Abs(dy);
                if (r >= 10.5f && r <= 12.2f)
                    cpx[y * cn + x] = Rgb32(0x977654, 190);
                // Diagonal minor points.
                if (Mathf.Abs(ax - ay) <= 1 && ax <= 9 && ax >= 2)
                    cpx[y * cn + x] = Rgb32(0x7c8aa6, 200);
                // Cardinal major points.
                if ((ax <= 2 && ay <= 15 && ax * 5 + ay <= 16) || (ay <= 2 && ax <= 15 && ay * 5 + ax <= 16))
                {
                    bool north = dy > 0 && ax <= 2;
                    cpx[y * cn + x] = north ? Rgb32(0xffce72) : (dx >= 0 && dy >= 0) || (dx <= 0 && dy <= 0) ? Rgb32(0xffefd0) : Rgb32(0xb3c2da);
                }
                if (ax <= 1 && ay <= 1) cpx[y * cn + x] = Rgb32(0x10152d);
            }
            icoRose = MakePixelSprite("rose", cn, cn, cpx);
        }

        static void Plot(Color32[] px, int x, int y, int hex, byte a = 255)
        {
            if ((uint)x < MapTexW && (uint)y < MapTexH) px[y * MapTexW + x] = Rgb32(hex, a);
        }

        static void FillRect(Color32[] px, int x0, int y0, int w, int h, int hex)
        {
            for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
                Plot(px, x0 + i, y0 + j, hex);
        }

        static void PaintSeaGrid(Color32[] px, int x, int y)
        {
            if (x % 28 == 0 || y % 28 == 0)
            {
                Color32 cur = px[y * MapTexW + x];
                px[y * MapTexW + x] = new Color32(
                    (byte)Mathf.Min(255, cur.r + 12),
                    (byte)Mathf.Min(255, cur.g + 16),
                    (byte)Mathf.Min(255, cur.b + 20), 255);
            }
        }

        // BuildTownChart is implemented in HarborMapTown.cs using PortPlan.

        static Sprite BuildRouteChart(bool east)
        {
            var px = new Color32[MapTexW * MapTexH];
            AreaBounds(east ? 4 : 3, out float minX, out float maxX, out float minY, out float maxY);

            int[] outerBg = east
                ? new[] { 0x102442, 0x143054, 0x194169, 0x21577d }
                : new[] { 0x1a1426, 0x261a2d, 0x38202c, 0x522929 };
            int landDark = east ? 0x395869 : 0x3b3344;
            int landMid = east ? 0x527585 : 0x524554;
            int landHi = east ? 0x7aa0a8 : 0x6f5a64;
            int roadCol = east ? 0x9eb8b6 : 0x8d7269;
            int accentEdge = east ? 0x6dd5d4 : 0xd96134;

            float s = east ? 1f : -1f;
            Vector2 p0 = new Vector2(-15f * s, 0f);
            Vector2 p1 = new Vector2(-6f * s, 3.4f);
            Vector2 p2 = new Vector2(6f * s, -3.4f);
            Vector2 p3 = new Vector2(15f * s, 0f);

            for (int y = 0; y < MapTexH; y++)
            for (int x = 0; x < MapTexW; x++)
            {
                float wx = minX + (x + 0.5f) / MapTexW * (maxX - minX);
                float wy = minY + (y + 0.5f) / MapTexH * (maxY - minY);
                float n = Mathf.PerlinNoise((wx + 40f) * 0.25f, (wy + 40f) * 0.35f);
                float edgeJitter = (n - 0.5f) * 1.1f;

                bool inside = Mathf.Abs(wx) <= 17.1f + edgeJitter * 0.5f && Mathf.Abs(wy) <= 6.5f + edgeJitter;
                if (!inside)
                {
                    float d = Mathf.Max(Mathf.Abs(wx) - 17.1f, Mathf.Abs(wy) - 6.5f);
                    int idx = Mathf.Clamp((int)(3.4f - d * 0.45f + (n - 0.5f) * 1.2f), 0, outerBg.Length - 1);
                    px[y * MapTexW + x] = Rgb32(outerBg[idx]);
                    if (d > 0f && d < 0.65f && ((x + y) & 1) == 0) px[y * MapTexW + x] = Rgb32(accentEdge);
                    PaintSeaGrid(px, x, y);
                    continue;
                }

                bool cliff = Mathf.Abs(wx) > 16.4f || Mathf.Abs(wy) > 5.8f + edgeJitter * 0.6f;
                float dPath = Mathf.Min(
                    SegDist(new Vector2(wx, wy), p0, p1),
                    Mathf.Min(SegDist(new Vector2(wx, wy), p1, p2), SegDist(new Vector2(wx, wy), p2, p3)));

                if (cliff)
                {
                    px[y * MapTexW + x] = Rgb32(landDark);
                }
                else if (dPath < 1.35f)
                {
                    px[y * MapTexW + x] = Rgb32(((x + y) & 1) == 0 ? roadCol : landHi);
                }
                else
                {
                    px[y * MapTexW + x] = Rgb32(n > 0.58f ? landHi : n > 0.35f ? landMid : landDark);
                }

                // Subtle glowing fissures or tide pools near boss end.
                if (!east && wx < -11f && n > 0.66f) px[y * MapTexW + x] = Rgb32(0xe86b35);
                if (east && wx > 11f && n > 0.66f) px[y * MapTexW + x] = Rgb32(0x52c4d4);
            }

            return MakePixelSprite(east ? "east_route" : "west_route", MapTexW, MapTexH, px);
        }

        static Sprite BuildArenaChart(bool tide)
        {
            var px = new Color32[MapTexW * MapTexH];
            AreaBounds(tide ? 2 : 1, out float minX, out float maxX, out float minY, out float maxY);
            float halfW = tide ? 8.13f : 8.78f;
            float minFy = tide ? -4.21f : -3.94f;
            float maxFy = tide ? 3.79f : 3.91f;

            for (int y = 0; y < MapTexH; y++)
            for (int x = 0; x < MapTexW; x++)
            {
                float wx = minX + (x + 0.5f) / MapTexW * (maxX - minX);
                float wy = minY + (y + 0.5f) / MapTexH * (maxY - minY);
                float n = Mathf.PerlinNoise((wx + 30f) * 0.4f, (wy + 30f) * 0.4f);

                bool floor = Mathf.Abs(wx) <= halfW && wy >= minFy && wy <= maxFy;
                if (!floor)
                {
                    float d = Mathf.Max(Mathf.Abs(wx) - halfW, Mathf.Max(minFy - wy, wy - maxFy));
                    int col = tide
                        ? (d < 0.7f ? 0x52c4d4 : n > 0.5f ? 0x1a4b6e : 0x122d4c)
                        : (d < 0.7f ? 0xfd854a : n > 0.5f ? 0x9e3521 : 0x451a1d);
                    px[y * MapTexW + x] = Rgb32(col);
                    PaintSeaGrid(px, x, y);
                    continue;
                }

                bool rim = Mathf.Abs(wx) > halfW - 0.45f || wy < minFy + 0.45f || wy > maxFy - 0.45f;
                float r = Mathf.Sqrt(wx * wx + wy * wy);
                bool ring = Mathf.Abs(r - 2.6f) < 0.2f || Mathf.Abs(r - 5.0f) < 0.16f;
                int fcol = tide
                    ? (rim ? 0x3b6078 : ring ? 0x7cc8d6 : n > 0.5f ? 0x50768a : 0x43667a)
                    : (rim ? 0x6e423d : ring ? 0xc26e48 : n > 0.5f ? 0x57454d : 0x463842);
                px[y * MapTexW + x] = Rgb32(fcol);
            }

            return MakePixelSprite(tide ? "shrine_arena" : "kiln_arena", MapTexW, MapTexH, px);
        }

        static Sprite BuildRegionalChart()
        {
            var px = new Color32[MapTexW * MapTexH];
            for (int y = 0; y < MapTexH; y++)
            for (int x = 0; x < MapTexW; x++)
            {
                float n = Mathf.PerlinNoise(x * 0.06f + 5f, y * 0.09f + 2f);
                int sea = n > 0.62f ? 0x1e4a73 : n > 0.38f ? 0x183a61 : 0x132c4d;
                px[y * MapTexW + x] = Rgb32(sea);

                // Forest Coast landmass (bottom-left schematic peninsula).
                float df = Mathf.Sqrt((x - 42f) * (x - 42f) * 0.45f + (y - 24f) * (y - 24f) * 1.15f) + (n - 0.5f) * 8f;
                if (df < 36f)
                {
                    px[y * MapTexW + x] = Rgb32(df > 32f ? 0x6ec7c4 : df > 28f ? 0xc9ab80 : n > 0.52f ? 0x467e57 : 0x32614b);
                }

                // Cinderport central harbor peninsula (upper center).
                float dc = Mathf.Sqrt((x - 125f) * (x - 125f) * 0.65f + (y - 76f) * (y - 76f) * 1.1f) + (n - 0.5f) * 5f;
                if (dc < 24f)
                {
                    px[y * MapTexW + x] = Rgb32(dc > 21f ? 0x6ec7c4 : dc > 18f ? 0xb5957b : 0x4c805e);
                }

                // West Kiln headland (upper left).
                float dw = Mathf.Sqrt((x - 63f) * (x - 63f) * 0.8f + (y - 96f) * (y - 96f) * 1.1f) + (n - 0.5f) * 4f;
                if (dw < 18f)
                {
                    px[y * MapTexW + x] = Rgb32(dw > 15f ? 0xd96134 : dw > 10f ? 0x52404e : 0x7a4842);
                }

                // Tide Shrine shoal (upper right).
                float de = Mathf.Sqrt((x - 185f) * (x - 185f) * 0.8f + (y - 96f) * (y - 96f) * 1.1f) + (n - 0.5f) * 4f;
                if (de < 18f)
                {
                    px[y * MapTexW + x] = Rgb32(de > 15f ? 0x6dd5d4 : de > 10f ? 0x456e80 : 0x689da8);
                }

                PaintSeaGrid(px, x, y);
            }

            // Dotted nautical ferry route from Forest Coast (54, 30) to Cinderport (125, 74).
            for (int i = 0; i <= 24; i++)
            {
                if ((i & 1) != 0) continue;
                float u = i / 24f;
                int fx = Mathf.RoundToInt(Mathf.Lerp(54f, 125f, u));
                int fy = Mathf.RoundToInt(Mathf.Lerp(30f, 74f, u) - Mathf.Sin(u * Mathf.PI) * 9f);
                FillRect(px, fx - 1, fy - 1, 2, 2, 0xffce72);
            }
            // Causeway & Reach coastal links.
            for (int i = 0; i <= 14; i++)
            {
                if ((i & 1) != 0) continue;
                float u = i / 14f;
                Plot(px, Mathf.RoundToInt(Mathf.Lerp(104f, 76f, u)), Mathf.RoundToInt(Mathf.Lerp(82f, 94f, u)), 0xfd854a);
                Plot(px, Mathf.RoundToInt(Mathf.Lerp(146f, 172f, u)), Mathf.RoundToInt(Mathf.Lerp(82f, 94f, u)), 0x79e5cf);
            }

            return MakePixelSprite("regional_chart", MapTexW, MapTexH, px);
        }

        static float SegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
            return Vector2.Distance(p, a + ab * t);
        }
    }
}
