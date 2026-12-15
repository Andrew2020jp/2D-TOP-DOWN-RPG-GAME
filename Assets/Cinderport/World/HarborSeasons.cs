using System.Collections.Generic;
using UnityEngine;

namespace Cinderport
{
    // Chapter 1 Day/Night & Weather world layer:
    // - Advances the calendar clock in UpdateSeasons (called from UpdateLocals across all maps)
    // - Drives visible outdoor lighting, sky veil, full-moon glow and rain (suppressed indoors)
    // - Populates Cinderport daytime residents/stall (original important shops never close)
    //   and Vesper's Night Market (20:00..04:59, with Full Moon specials)
    // - Blooms rare Rainbloom herbs outdoors during rain across Chapter 1 maps
    // - Spawns special Nightshade Stalkers & Full Moon Phantoms in wilderness maps only
    public sealed partial class HarborWorld
    {
        public const int SeasonActionMin = 550;
        public const int SeasonActionMax = 579;

        const int DayStallAction = 550;
        const int DayFolkBase = 551; // 551..553
        const int NightMarketAction = 554;
        const int RainHerbBase = 560; // 560..571

        const float SecondsPerGameMinute = 0.45f; // ~27s per in-game hour, ~10.8m per full day
        const float SeasonReach = 1.92f;
        const float RainHerbReach = 1.68f;

        internal bool IsSheltered =>
            Inside || (area < 0 && (field == HarborPlaces.ClockHouse || field == HarborPlaces.WaystoneHall));

        readonly struct RainSpot
        {
            internal readonly int id;
            internal readonly string scene;
            internal readonly Vector2 point;
            internal RainSpot(int id, string scene, float x, float y)
            {
                this.id = id;
                this.scene = scene;
                point = new Vector2(x, y);
            }
        }

        static readonly RainSpot[] RainSpots =
        {
            new RainSpot(0,  HarborPlaces.LanternWood,    3.8f,  -2.1f),
            new RainSpot(1,  HarborPlaces.Eastwatch,     -5.2f,   3.6f),
            new RainSpot(2,  HarborPlaces.BellRuins,     -2.8f,  -1.6f),
            new RainSpot(3,  HarborPlaces.ChapelYard,     5.8f,  -2.8f),
            new RainSpot(4,  HarborPlaces.SunkenGrove,   -1.2f,   3.4f),
            new RainSpot(5,  HarborPlaces.BriarHollow,   -6.5f,  -1.2f),
            new RainSpot(6,  HarborPlaces.LanternBridge, -2.2f,   2.4f),
            new RainSpot(7,  HarborPlaces.OldCrossing,   -3.4f,  -2.2f),
            new RainSpot(8,  "Cinderport",               27.5f,  -6.2f),
            new RainSpot(9,  "Cinderport",              -30.2f,  21.0f),
            new RainSpot(10, "Ashen Causeway",           -4.2f,  -2.6f),
            new RainSpot(11, "Saltwind Reach",            4.2f,   2.4f)
        };

        readonly struct SeasonCitizen
        {
            internal readonly int action, artId;
            internal readonly string name, role;
            internal readonly Vector2 point;
            internal SeasonCitizen(int action, int artId, string name, string role, float x, float y)
            {
                this.action = action;
                this.artId = artId;
                this.name = name;
                this.role = role;
                point = new Vector2(x, y);
            }
        }

        static readonly SeasonCitizen[] DayTownsfolk =
        {
            new SeasonCitizen(DayFolkBase + 0, 41, "Maren", "Daytime fishwife",   6.2f, -25.2f),
            new SeasonCitizen(DayFolkBase + 1, 28, "Toby",  "Bell Square sweeper", 0.0f,  -8.8f),
            new SeasonCitizen(DayFolkBase + 2, 46, "Sora",  "Coastal botanist",   25.2f,  -1.6f)
        };

        static readonly Vector2 DayStallPoint = new Vector2(-6.4f, -1.8f);
        static readonly Vector2 NightMarketPoint = new Vector2(6.4f, -1.8f);

        sealed class RainNode
        {
            internal int id;
            internal Vector2 point;
            internal SpriteRenderer body, glow, shade;
            internal bool blooming;
            internal float glowLevel;
        }

        sealed class TownSeasonActor
        {
            internal int action, artId;
            internal Vector2 point;
            internal GameObject root;
            internal SpriteRenderer body;
        }

        sealed class TownStall
        {
            internal Vector2 point;
            internal GameObject openRoot, closedRoot;
            internal SpriteRenderer keeper, lanternGlow;
            internal bool open;
        }

        readonly List<RainNode> rainNodes = new List<RainNode>();
        readonly List<TownSeasonActor> dayActors = new List<TownSeasonActor>();
        readonly List<HarborNightMonster> nightMonsters = new List<HarborNightMonster>();
        TownStall dayStall, nightStall;
        HarborSeasonAtmosphere atmosphere;
        AudioSource seasonAudio;
        float minuteCarry;
        bool seasonsReady;
        bool trackedNight, trackedFullMoon, trackedRaining;
        bool spawnedNightWave;
        int spawnedNightBlock = -1;

        string SeasonScene => area < 0 ? field : (area < Names.Length ? Names[area] : null);

        internal void BuildSeasons()
        {
            rainNodes.Clear();
            dayActors.Clear();
            nightMonsters.Clear();
            dayStall = null;
            nightStall = null;
            minuteCarry = 0f;
            spawnedNightWave = false;
            spawnedNightBlock = -1;

            var g = HarborGame.Instance;
            var p = g ? g.Progress : null;
            if (p != null)
            {
                trackedNight = p.IsNight;
                trackedFullMoon = p.FullMoon;
                trackedRaining = p.Raining;
            }

            if (!seasonAudio)
            {
                seasonAudio = gameObject.AddComponent<AudioSource>();
                seasonAudio.playOnAwake = false;
            }

            var atmoObj = new GameObject("Harbor Seasons Atmosphere");
            atmoObj.transform.SetParent(transform, false);
            atmosphere = atmoObj.AddComponent<HarborSeasonAtmosphere>();
            atmosphere.Begin(this);

            if (area == 1 || area == 2)
            {
                seasonsReady = true;
                return;
            }

            if (area == 0) BuildTownSeasons();
            BuildRainHerbs();
            if (p != null) SyncTownSchedule(p);
            if (p != null && p.IsNight && IsNightHuntZone(p)) SpawnNightMonsters(p);
            seasonsReady = true;
        }

        void BuildTownSeasons()
        {
            // Clara's Daytime Herb & Provisions Stall (open 05:00..19:59, shuttered at night).
            dayStall = CreateStall("Daytime Stall", DayStallPoint, SeasonArt.DayAwning, 38,
                new Color(1f, .86f, .48f, .36f), false);

            // Vesper's Night Market Stall (open 20:00..04:59, closed sign by day).
            nightStall = CreateStall("Night Market", NightMarketPoint, SeasonArt.NightAwning, 36,
                new Color(1f, .72f, .30f, .62f), true);

            // Daytime-only townsfolk who head indoors once night falls.
            for (int i = 0; i < DayTownsfolk.Length; i++)
            {
                var info = DayTownsfolk[i];
                var go = new GameObject("Day Resident " + info.name);
                go.transform.SetParent(transform, false);
                go.transform.position = info.point;

                var shade = HarborArt.Place(go.transform, "Shadow", BossArt.Ellipse, Vector2.zero, 1f, -25);
                shade.color = new Color(.07f, .04f, .16f, .50f);
                shade.transform.localScale = new Vector3(.86f, .24f, 1f);

                var sr = HarborArt.Place(go.transform, info.name, HarborArt.Resident(info.artId), Vector2.zero, 1f, -4);
                var box = go.AddComponent<BoxCollider2D>();
                box.offset = new Vector2(0f, .24f);
                box.size = new Vector2(.52f, .44f);

                dayActors.Add(new TownSeasonActor
                {
                    action = info.action,
                    artId = info.artId,
                    point = info.point,
                    root = go,
                    body = sr
                });
            }
        }

        TownStall CreateStall(string label, Vector2 at, Sprite awningSprite, int keeperArtId, Color glowColor, bool nightMarket)
        {
            var stall = new TownStall { point = at };

            var openObj = new GameObject(label + " Open");
            openObj.transform.SetParent(transform, false);
            openObj.transform.position = at;

            var stallShade = HarborArt.Place(openObj.transform, "Stall Shadow", BossArt.Ellipse, new Vector2(0f, .28f), 1f, -25);
            stallShade.color = new Color(.06f, .03f, .14f, .52f);
            stallShade.transform.localScale = new Vector3(2.15f, .58f, 1f);

            HarborArt.Place(openObj.transform, "Awning", awningSprite, new Vector2(0f, .22f), 1.08f, -11);

            var keeperOffset = new Vector2(nightMarket ? -.95f : .95f, -.12f);
            var keeperShade = HarborArt.Place(openObj.transform, "Keeper Shadow", BossArt.Ellipse, keeperOffset, 1f, -25);
            keeperShade.color = new Color(.07f, .04f, .16f, .50f);
            keeperShade.transform.localScale = new Vector3(.88f, .25f, 1f);

            stall.keeper = HarborArt.Place(openObj.transform, label + " Keeper", HarborArt.Resident(keeperArtId), keeperOffset, 1f, -4);
            stall.lanternGlow = HarborArt.Place(openObj.transform, "Stall Glow", BossArt.SoftDisc, new Vector2(0f, 1.05f), nightMarket ? 3.8f : 2.6f, -9);
            stall.lanternGlow.color = glowColor;

            // Leave the counter in place at closing. The navigation grid and
            // collider stay in sync, including when the player waits beside it.
            TownBlock(at.x, at.y + .62f, 1.75f, .78f);

            var closedObj = new GameObject(label + " Closed");
            closedObj.transform.SetParent(transform, false);
            closedObj.transform.position = at;
            var signShade = HarborArt.Place(closedObj.transform, "Sign Shadow", BossArt.Ellipse, Vector2.zero, 1f, -25);
            signShade.color = new Color(.07f, .04f, .16f, .44f);
            signShade.transform.localScale = new Vector3(.82f, .24f, 1f);
            HarborArt.Place(closedObj.transform, "Packed goods", HarborArt.Market(5), Vector2.up*.2f, 1.24f, -9);
            HarborArt.Place(closedObj.transform, "Closed Sign", SeasonArt.ClosedSign, Vector2.zero, 1.05f, -7);

            stall.openRoot = openObj;
            stall.closedRoot = closedObj;
            return stall;
        }

        void BuildRainHerbs()
        {
            string scene = SeasonScene;
            if (string.IsNullOrEmpty(scene) || IsSheltered) return;
            bool fieldMap = area < 0;
            for (int i = 0; i < RainSpots.Length; i++)
            {
                var spot = RainSpots[i];
                if (spot.scene != scene) continue;
                Vector2 at = FindOpenSeasonSpot(spot.point, .42f, fieldMap);
                var node = new RainNode { id = spot.id, point = at };
                node.shade = HarborArt.Place(transform, "Rainbloom Shadow", BossArt.Ellipse, at, 1f, fieldMap ? 0 : -25);
                node.shade.transform.localScale = new Vector3(.66f, .20f, 1f);
                node.shade.color = new Color(.07f, .04f, .16f, .32f);

                node.glow = HarborArt.Place(transform, "Rainbloom Glow", BossArt.SoftDisc, at + Vector2.up * .25f, 1.35f, fieldMap ? 1 : -9);
                node.glow.color = Color.clear;

                node.body = HarborArt.Place(transform, "Rainbloom " + spot.id, SeasonArt.Rainbud, at, 1f, fieldMap ? 2 : -5);
                if (fieldMap)
                {
                    node.shade.transform.localPosition = new Vector3(at.x, at.y, .70f);
                    node.glow.transform.localPosition = new Vector3(at.x, at.y + .25f, .64f);
                    node.body.transform.localPosition = new Vector3(at.x, at.y, .58f);
                }
                rainNodes.Add(node);
            }
        }

        internal void UpdateSeasons(ref float best, ref int nearest)
        {
            if (!seasonsReady) return;
            var g = HarborGame.Instance;
            if (!g) return;
            var p = g.Progress;

            // Advance calendar time continuously during active gameplay.
            if (!HarborGame.Blocked && Time.timeScale > 0f && PlayerHealth.Instance && !PlayerHealth.Instance.isDead)
            {
                minuteCarry += Mathf.Min(Time.deltaTime, .1f);
                if (minuteCarry >= SecondsPerGameMinute)
                {
                    int add = Mathf.FloorToInt(minuteCarry / SecondsPerGameMinute);
                    minuteCarry -= add * SecondsPerGameMinute;
                    p.AdvanceMinutes(add);
                }
            }

            // Detect phase/weather transitions (including external AdvanceHours from camp rest).
            bool isNight = p.IsNight;
            bool isFullMoon = p.FullMoon;
            bool isRaining = p.Raining;
            if (isNight != trackedNight || isFullMoon != trackedFullMoon || isRaining != trackedRaining)
            {
                bool nightChanged = isNight != trackedNight;
                bool rainChanged = isRaining != trackedRaining;
                bool moonRose = isFullMoon && !trackedFullMoon;
                trackedNight = isNight;
                trackedFullMoon = isFullMoon;
                trackedRaining = isRaining;

                if (area == 0) SyncTownSchedule(p);
                if (nightChanged)
                {
                    if (isNight)
                    {
                        spawnedNightWave = false;
                        if (moonRose)
                            g.Notify("A Full Moon rises!   /   Night Market & wild phantoms awaken.");
                        else
                            g.Notify(area == 0
                                ? "Night falls   /   Vesper's Night Market is now open in Bell Square."
                                : "Night falls   /   Special monsters prowl the wild roads.");
                    }
                    else
                    {
                        DespawnNightMonsters();
                        spawnedNightWave = false;
                        g.Notify(area == 0
                            ? "Dawn breaks   /   Daytime stalls and townsfolk are out."
                            : "Dawn breaks   /   The night monsters fade with the mist.");
                    }
                }
                else if (rainChanged && !IsSheltered)
                {
                    g.Notify(isRaining
                        ? "Rain begins   /   Rare Rainbloom herbs open outdoors!"
                        : "The rain clears.");
                }
            }

            if (area == 0) UpdateTownSeasons(p, ref best, ref nearest);
            UpdateRainHerbs(p, ref best, ref nearest);
            UpdateNightMonsters(p);
        }

        void SyncTownSchedule(HarborProgress p)
        {
            if (area != 0) return;
            bool night = p.IsNight;
            if (dayStall != null)
            {
                dayStall.open = !night;
                if (dayStall.openRoot) dayStall.openRoot.SetActive(!night);
                if (dayStall.closedRoot) dayStall.closedRoot.SetActive(night);
            }
            if (nightStall != null)
            {
                nightStall.open = night;
                if (nightStall.openRoot) nightStall.openRoot.SetActive(night);
                if (nightStall.closedRoot) nightStall.closedRoot.SetActive(!night);
            }
            for (int i = 0; i < dayActors.Count; i++)
            {
                if (dayActors[i].root) dayActors[i].root.SetActive(!night);
            }
        }

        void UpdateTownSeasons(HarborProgress p, ref float best, ref int nearest)
        {
            if (Inside || !player) return;
            Vector2 hero = player.position;
            float t = Time.time;

            if (dayStall != null)
            {
                if (dayStall.open && dayStall.keeper)
                {
                    dayStall.keeper.flipX = hero.x < dayStall.keeper.transform.position.x;
                    float bob = .025f * Mathf.Sin(t * 2.4f);
                    dayStall.keeper.transform.localPosition = new Vector3(.95f, -.12f + bob, 0f);
                }
                float d = Vector2.Distance(hero, dayStall.point);
                if (d < best && d < SeasonReach) { best = d; nearest = DayStallAction; }
            }

            if (nightStall != null)
            {
                if (nightStall.open && nightStall.keeper)
                {
                    nightStall.keeper.flipX = hero.x < nightStall.keeper.transform.position.x;
                    float bob = .028f * Mathf.Sin(t * 2.1f + 1f);
                    nightStall.keeper.transform.localPosition = new Vector3(-.95f, -.12f + bob, 0f);
                    if (nightStall.lanternGlow)
                    {
                        float pulse = .85f + .15f * Mathf.Sin(t * 3.5f);
                        nightStall.lanternGlow.color = p.FullMoon
                            ? new Color(.65f, .92f, 1f, .62f * pulse)
                            : new Color(1f, .72f, .30f, .58f * pulse);
                    }
                }
                float d = Vector2.Distance(hero, nightStall.point);
                if (d < best && d < SeasonReach) { best = d; nearest = NightMarketAction; }
            }

            if (!p.IsNight)
            {
                for (int i = 0; i < dayActors.Count; i++)
                {
                    var actor = dayActors[i];
                    if (!actor.root || !actor.root.activeSelf) continue;
                    actor.body.flipX = hero.x < actor.point.x;
                    actor.body.transform.localPosition = new Vector3(0f, .025f * Mathf.Sin(t * 2.2f + i * 1.7f), 0f);
                    float d = Vector2.Distance(hero, actor.point + Vector2.up * .22f);
                    if (d < best && d < SeasonReach) { best = d; nearest = actor.action; }
                }
            }
        }

        void UpdateRainHerbs(HarborProgress p, ref float best, ref int nearest)
        {
            if (rainNodes.Count == 0 || !player) return;
            bool sheltered = IsSheltered;
            Vector2 hero = player.position;
            float dt = Time.deltaTime;
            float now = Time.time;

            for (int i = 0; i < rainNodes.Count; i++)
            {
                var node = rainNodes[i];
                bool canPick = !sheltered && p.CanHarvestRainHerb(node.id);
                if (canPick != node.blooming)
                {
                    node.blooming = canPick;
                    node.body.sprite = canPick ? SeasonArt.Rainbloom : SeasonArt.Rainbud;
                    if (canPick)
                        BossArt.Burst(transform, node.point + Vector2.up * .3f,
                            new Color(.35f, .92f, 1f), Color.white, 7, .4f, 1.4f, .03f, .07f, .45f);
                }

                if (area < 0)
                {
                    bool front = hero.y < node.point.y + .22f;
                    node.body.sortingOrder = front ? 0 : 2;
                    node.glow.sortingOrder = front ? 0 : 1;
                }

                if (!canPick)
                {
                    node.body.transform.localScale = Vector3.one * .85f;
                    node.body.transform.localRotation = Quaternion.identity;
                    node.body.color = new Color(.78f, .86f, .90f, .85f);
                    node.glow.color = Color.clear;
                    continue;
                }

                bool focus = Nearby == RainHerbBase + node.id;
                float dist = Vector2.Distance(hero, node.point + Vector2.up * .26f);
                float target = focus ? 1f : dist < 2.8f ? .45f : .15f;
                node.glowLevel = Mathf.MoveTowards(node.glowLevel, target, dt * 4f);
                float pulse = .5f + .5f * Mathf.Sin(now * 4.4f + node.id);

                node.body.transform.localScale = new Vector3(1f, 1f + .06f * pulse, 1f);
                node.body.transform.localRotation = Quaternion.Euler(0f, 0f, 3.8f * Mathf.Sin(now * 2.2f + node.id));
                node.body.color = Color.white;
                node.glow.color = new Color(.38f, .95f, 1f, .18f + .44f * node.glowLevel * (.75f + .25f * pulse));

                if (dist < RainHerbReach && dist < best)
                {
                    best = dist;
                    nearest = RainHerbBase + node.id;
                }
            }
        }

        bool IsNightHuntZone(HarborProgress p)
        {
            if (p == null || IsSheltered || area == 0 || area == 1 || area == 2) return false;
            if (area >= 3) return p.CanEnter(area - 3);
            if (string.IsNullOrEmpty(field) || HarborPlaces.IsBoss(field)) return false;
            // Never spawn night monsters in the initial tutorial scene or early pre-compass Eastwatch.
            if (field == HarborGame.Home) return false;
            if (field == HarborPeople.Crossing && p.NeedsChart) return false;
            return true;
        }

        void UpdateNightMonsters(HarborProgress p)
        {
            for (int i = nightMonsters.Count - 1; i >= 0; i--)
                if (!nightMonsters[i]) nightMonsters.RemoveAt(i);

            if (!p.IsNight)
            {
                if (nightMonsters.Count > 0) DespawnNightMonsters();
                return;
            }

            if (!IsNightHuntZone(p)) return;
            int block = p.NightDay;
            if (!spawnedNightWave || spawnedNightBlock != block)
            {
                if (nightMonsters.Count > 0) DespawnNightMonsters();
                SpawnNightMonsters(p);
            }
        }

        void SpawnNightMonsters(HarborProgress p)
        {
            spawnedNightWave = true;
            spawnedNightBlock = p.NightDay;
            if (!player) return;

            Vector2[] candidates = NightSpawnCandidates();
            int want = p.FullMoon ? 2 : (candidates.Length >= 2 ? 2 : 1);
            int tier = area >= 3 ? 1 : InlandCombat.Tier(field);
            int made = 0;

            for (int i = 0; i < candidates.Length && made < want; i++)
            {
                Vector2 spot = FindOpenSeasonSpot(candidates[i], .65f, area < 0);
                if (Vector2.Distance(spot, player.position) < 4.5f) continue;

                bool lunar = p.FullMoon && made == 0;
                var go = new GameObject(lunar ? "Moonlit Phantom" : "Nightshade Stalker");
                go.transform.SetParent(transform, false);
                var monster = go.AddComponent<HarborNightMonster>();
                monster.Begin(lunar, spot, player, tier, area < 0);
                nightMonsters.Add(monster);
                made++;
            }
        }

        void DespawnNightMonsters()
        {
            for (int i = 0; i < nightMonsters.Count; i++)
                if (nightMonsters[i]) nightMonsters[i].DissolveAtDawn();
            nightMonsters.Clear();
        }

        Vector2[] NightSpawnCandidates()
        {
            if (area == 3) return new[] { new Vector2(-1.5f, 2.2f), new Vector2(8.5f, -2.5f) };
            if (area == 4) return new[] { new Vector2(1.5f, -2.2f), new Vector2(-8.5f, 2.5f) };
            switch (field)
            {
                case HarborPlaces.Eastwatch:     return new[] { new Vector2(-10.5f, -3.2f), new Vector2(1.2f, 3.8f) };
                case HarborPlaces.BellRuins:     return new[] { new Vector2(-6.2f, -3.4f), new Vector2(8.4f, 3.2f) };
                case HarborPlaces.ChapelYard:    return new[] { new Vector2(-5.4f, -3.6f), new Vector2(9.2f, 1.4f) };
                case HarborPlaces.SunkenGrove:   return new[] { new Vector2(-4.5f, 2.5f), new Vector2(5.2f, -3.2f) };
                case HarborPlaces.BriarHollow:   return new[] { new Vector2(-8.2f, -2.8f), new Vector2(3.4f, 2.8f) };
                case HarborPlaces.LanternBridge: return new[] { new Vector2(-4.5f, -1.8f), new Vector2(4.2f, 1.8f) };
                case HarborPlaces.IvyMaze:
                case HarborPlaces.ThornMaze:     return new[] { new Vector2(4.5f, -4.5f), new Vector2(-5.5f, 4.5f) };
                case HarborPlaces.OldCrossing:   return new[] { new Vector2(-1.8f, 2.8f), new Vector2(4.6f, -2.6f) };
                default:                         return new[] { new Vector2(5.5f, 0f), new Vector2(-5.5f, 0f) };
            }
        }

        Vector2 FindOpenSeasonSpot(Vector2 preferred, float radius, bool fieldMap)
        {
            if (IsSeasonSpotClear(preferred, radius, fieldMap)) return preferred;
            for (int ring = 1; ring <= 4; ring++)
            {
                float r = ring * .75f;
                for (int i = 0; i < 8; i++)
                {
                    float ang = i * 45f * Mathf.Deg2Rad;
                    Vector2 candidate = preferred + new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r);
                    if (IsSeasonSpotClear(candidate, radius, fieldMap)) return candidate;
                }
            }
            return preferred;
        }

        bool IsSeasonSpotClear(Vector2 at, float radius, bool fieldMap)
        {
            if (area == 0 && !PortPlan.Land(at.x, at.y)) return false;
            foreach (var hit in Physics2D.OverlapCircleAll(at, radius))
            {
                if (!hit || hit.isTrigger) continue;
                if (player && hit.transform.root == player.root) continue;
                if (hit.GetComponentInParent<HarborCompanionBody>()) continue;
                if (hit.name.Contains("Confiner") || hit.GetComponentInParent<Camera>()) continue;
                if (fieldMap && hit.gameObject.layer == 3) continue;
                return false;
            }
            return true;
        }

        // ---------- Public interaction hooks wired by HarborWorld / HarborGame / HarborUI ----------

        public bool IsSeasonAction(int id) => id >= SeasonActionMin && id <= SeasonActionMax;

        public string SeasonLabel(int id)
        {
            var g = HarborGame.Instance;
            var p = g ? g.Progress : null;
            if (p == null || !IsSeasonAction(id)) return "";

            if (id == DayStallAction)
                return p.IsNight ? "Sunlit Herb Stall   /   Closed until 05:00" : "Clara's Sunlit Herb Stall   /   Daytime shop";

            if (id == NightMarketAction)
                return p.IsNight
                    ? (p.FullMoon ? "Vesper's Night Market   /   Full Moon wares" : "Vesper's Night Market   /   Curios & herbs")
                    : "Night Market   /   Opens at 20:00";

            if (id >= DayFolkBase && id < DayFolkBase + DayTownsfolk.Length)
            {
                var folkInfo = DayTownsfolk[id - DayFolkBase];
                return "Talk to " + folkInfo.name + "   /   " + folkInfo.role;
            }

            if (id >= RainHerbBase && id < RainHerbBase + HarborProgress.RainHerbSpotCount)
                return "Gather Rainbloom   /   Rare rain herb";

            return "";
        }

        public void SeasonAction(int id)
        {
            var g = HarborGame.Instance;
            if (!g || !IsSeasonAction(id)) return;
            var p = g.Progress;

            if (id == DayStallAction)
            {
                if (p.IsNight)
                {
                    g.Notify("Clara's Sunlit Stall is closed for the night (open 05:00 - 19:59). Bram & Sera stay open.");
                    return;
                }
                g.Interface.OpenDayStall();
                return;
            }

            if (id == NightMarketAction)
            {
                if (!p.IsNight)
                {
                    g.Notify("Vesper's Night Market sets up in Bell Square after dusk (20:00 - 04:59).");
                    return;
                }
                g.Interface.OpenNightMarket();
                return;
            }

            if (id >= DayFolkBase && id < DayFolkBase + DayTownsfolk.Length)
            {
                if (p.IsNight) return;
                int idx = id - DayFolkBase;
                var info = DayTownsfolk[idx];
                g.Interface.SeasonChat(info.name, info.role, HarborArt.Resident(info.artId), DayFolkLines(idx, p));
                return;
            }

            if (id >= RainHerbBase && id < RainHerbBase + HarborProgress.RainHerbSpotCount)
            {
                HarvestRainHerb(id - RainHerbBase);
            }
        }

        string[] DayFolkLines(int index, HarborProgress p)
        {
            switch (index)
            {
                case 0: // Maren
                    if (p.Raining)
                        return new[]
                        {
                            "Rain on the pier brings the best catch — and opens the blue Rainblooms along the coast!",
                            "Pick them before the shower passes. Clara brews them by day, and Vesper pays top coin at night."
                        };
                    return new[]
                    {
                        "Bram's forge and Sera's apothecary never close, bless them. The rest of us pack up before twenty bells.",
                        "If you stay up past 20:00, look east of Bell Square fountain — Vesper hangs the Night Market lanterns."
                    };
                case 1: // Toby
                    if (p.Raining)
                        return new[]
                        {
                            "At least the rain washes the flagstones for me! Step inside any shop or house if you want dry boots.",
                            "Keep an eye out in Mint Gardens and Copper Orchard — Rainblooms only open while it rains."
                        };
                    return new[]
                    {
                        "Clear morning in Bell Square! Clara's sunlit stall is open just west of the fountain until dusk.",
                        "Every fourth night brings a Full Moon. Vesper brings out rare charms then — and strange phantoms roam the wilds."
                    };
                default: // Sora
                    if (p.Raining)
                        return new[]
                        {
                            "Look at the dew on the leaves! Rainblooms are in full flower across Lantern Wood, Eastwatch, the ruins and Cinderport.",
                            "Steep one with Clara for a protective tea, or trade two with Vesper at night for skill dust and cinder shards."
                        };
                    return new[]
                    {
                        "Rainbloom buds stay tightly shut in dry weather. Wait for a coastal shower and they glow bright cyan.",
                        "You have " + p.rainHerbs + " Rainbloom" + (p.rainHerbs == 1 ? "" : "s") + " in your satchel right now."
                    };
            }
        }

        void HarvestRainHerb(int spot)
        {
            var g = HarborGame.Instance;
            if (!g || IsSheltered) return;
            var p = g.Progress;

            RainNode found = null;
            for (int i = 0; i < rainNodes.Count; i++)
                if (rainNodes[i].id == spot) { found = rainNodes[i]; break; }
            if (found == null || !found.blooming) return;

            if (p.rainHerbs >= HarborProgress.MaxRainHerbs)
            {
                g.Notify("Your satchel can't hold more Rainblooms (" + HarborProgress.MaxRainHerbs + " max).");
                return;
            }
            if (!p.TryHarvestRainHerb(spot))
            {
                g.Notify("This Rainbloom has already been gathered during this shower.");
                return;
            }

            found.blooming = false;
            found.body.sprite = SeasonArt.Rainbud;
            found.glow.color = Color.clear;

            int xp = g.Growth.Earn(10);
            var life = PlayerHealth.Instance;
            if (life && !life.isDead)
            {
                if (!life.IsAtFullHealth)
                    life.RestoreLife(life.MaxLife, Mathf.Min(life.MaxLife, life.Life + 2), life.DefenseMultiplier);
                g.RestoreMana(6f);
            }

            BossArt.Burst(transform, found.point + Vector2.up * .35f,
                new Color(.35f, .95f, 1f), Color.white, 14, .8f, 2.4f, .04f, .09f, .55f);
            if (seasonAudio) seasonAudio.PlayOneShot(BossArt.Synth("chime"), .42f);

            g.Save();
            g.Notify("+1 Rainbloom (" + p.rainHerbs + " in satchel)" +
                (xp > 0 ? "   /   +" + xp + " XP" : "") +
                "   /   Trade at Day Stall or Night Market");
        }
    }
}
