using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Cinderport
{
    // One coordinator for original scenes and the port. The original Player, HUD,
    // inventory and economy persist across the same scene boundaries as before.
    public sealed partial class HarborGame : MonoBehaviour
    {
        public static HarborGame Instance { get; private set; }
        public static bool Blocked => Time.timeScale == 0 || (Instance && (Instance.busy ||
            Instance.inMenu || Time.frameCount <= Instance.ignoreUntil));
        public static int HarborBonus => Instance
            ? Instance.Progress.AttackBonus + Instance.Growth.AttackBonus + (Instance.AttackBuffActive ? HarborMarket.WhetstoneBonus : 0)
            : 0;
        public static bool GuardBuffActive => Instance && Instance.guardBuffLeft > 0;
        public static bool SpeedBuffActive => Instance && Instance.speedBuffLeft > 0;
        public static float SpeedMoveScale => SpeedBuffActive ? HarborMarket.SpeedBuffMoveMultiplier : 1f;
        public static float SpeedCooldownScale => SpeedBuffActive ? HarborMarket.SpeedBuffCooldownScale : 1f;
        internal bool AttackBuffActive => attackBuffLeft > 0;
        internal float AttackBuffLeft => attackBuffLeft;
        internal float GuardBuffLeft => guardBuffLeft;
        internal float SpeedBuffLeft => speedBuffLeft;
        float attackBuffLeft, guardBuffLeft, speedBuffLeft;

        internal static event System.Action<string, int> OnSceneReady;
        internal IBossEncounter ActiveInlandBoss { get; set; }
        public HeroGrowth Growth { get; private set; } = new HeroGrowth();
        public SupplyPack Bag { get; private set; } = new SupplyPack();
        ArmoryData earnedArmory = new ArmoryData(), trialArmory;
        ArmoryData watchArmory;
        WayfarerEnemy watchOwner;
        int originalHand, originalSpare;
        internal bool UsingWatchKit => watchArmory!=null;
        public ArmoryData Armory => watchArmory ?? trialArmory ?? earnedArmory;
        static bool PreviewPreference => PlayerPrefs.GetInt("Cinderport.AllAccess",0)==1;
        internal bool PreviewLocked => !inMenu && Progress.LearningBasics;
        public bool AllAccess => inMenu || Progress.lesson == OpeningLesson.None ? PreviewPreference : trialArmory != null;
        internal bool OathbladeWaiting => Progress.knightFreed && !earnedArmory.IsUnlocked(HarborArmory.Oathblade);
        public bool CanUseSkill(int id) => Progress.InTraining ? id == HarborProgress.FireSkill : Progress.KnowsSkill(id,AllAccess);
        public bool CanWield(int id) => Progress.InTraining ? id == HarborArmory.Sword :
            Armory.IsUnlocked(id) && (AllAccess || UsingWatchKit && id==HarborArmory.Bow || Progress.WeaponReady(id,Growth.Level));
        public int AvailableWeapons
        {
            get
            {
                int count=0;
                for(int i=0;i<HarborArmory.WeaponCount;i++) if(CanWield(i)) count++;
                return count;
            }
        }

        // Nia lends a bow for the fight, even if the archery errand is still
        // open. All changes to the two weapon slots stay on this temporary copy.
        internal void LendWatchBow(WayfarerEnemy whale)
        {
            var inv=ActiveInventory.Instance;
            if(!inv || !whale || !whale.IsBellmaw) return;
            if(!UsingWatchKit)
            {
                originalHand=Mathf.Max(0,inv.SelectedSlot);
                originalSpare=inv.PreviousSlot;
            }
            watchOwner=whale;
            watchArmory=(trialArmory ?? earnedArmory).Copy();
            watchArmory.unlocked|=1<<HarborArmory.Bow;
            int hand=originalHand, spare=1-hand;
            int bow=watchArmory.SlotOf(HarborArmory.Bow);
            bool Ranged(int slot)=>CanWield(inv.IdAt(slot)) && HarborArmory.RangedWeapon(inv.IdAt(slot));
            bool keep=Ranged(hand);
            if(bow<0 && (!keep || !Ranged(spare)))
            {
                bow=Ranged(spare) ? hand : spare;
                watchArmory.EquipToSlot(bow,HarborArmory.Bow);
            }
            inv.RestoreSlot(keep ? hand : bow);
        }

        internal void ReturnWatchBow(WayfarerEnemy whale)
        {
            if(!UsingWatchKit || watchOwner!=whale) return;
            watchOwner=null;
            watchArmory=null;
            if(ActiveInventory.Instance && !busy) ActiveInventory.Instance.RestoreSlot(originalHand,originalSpare);
        }

        int earnedSkills;
        // A story session starts with its earned loadout, even if the title
        // screen or Free roam last used the equipment preview.
        void ResetTrial(bool storyPreview = false)
        {
            watchArmory=null;
            watchOwner=null;
            earnedSkills = Progress.skillLoadout;
            bool preview = Progress.lesson == OpeningLesson.None ? PreviewPreference : storyPreview;
            trialArmory = preview ? earnedArmory.Copy() : null;
            if (trialArmory != null)
            {
                trialArmory.unlocked = HarborArmory.AllMask;
                if(earnedSkills==0) Progress.skillLoadout=0x210;
            }
        }

        internal void ToggleAccess()
        {
            if (PreviewLocked) return;
            bool enable = !AllAccess;
            if (trialArmory != null) Progress.skillLoadout = earnedSkills;
            if (inMenu || Progress.lesson == OpeningLesson.None)
            {
                PlayerPrefs.SetInt("Cinderport.AllAccess", enable ? 1 : 0);
                PlayerPrefs.Save();
            }
            var whale=watchOwner;
            int hand=originalHand, spare=originalSpare;
            ResetTrial(!inMenu && enable);
            if(whale && whale.isActiveAndEnabled)
            {
                ActiveInventory.Instance.RestoreSlot(hand,spare);
                LendWatchBow(whale);
            }
            else if (!InMenu && ActiveInventory.Instance)
                ActiveInventory.Instance.RestoreSlot(ActiveInventory.Instance.SelectedSlot);
        }
        public float Mana { get; private set; }
        float regenDelay;
        public HarborProgress Progress { get; private set; } = new HarborProgress();
        public HarborWorld World { get; private set; }
        public HarborParty Party { get; private set; }
        internal bool InMenu => inMenu;
        internal int Area => World ? World.area : -1;
        internal bool Busy => busy;
        internal bool InArena => Area == 1 || Area == 2;
        internal int ActiveEncounter
        {
            get
            {
                if (ActiveInlandBoss is InlandBoss inland && inland && !inland.IsDefeated) return inland.EncounterId;
                if (!World) return -1;
                if (World.Boss && !World.Boss.IsDefeated) return HarborAftermath.ForHarborBoss(Area-1);
                var guardian = World.RoomBoss;
                return guardian ? guardian.EncounterId : -1;
            }
        }
        internal bool FightingBoss => ActiveEncounter >= 0;
        // Keep combat music through the death animation without prolonging combat or blocking exits.
        internal bool AwaitingVictoryScene => aftermathRoutine != null ||
            (World && World.Boss && World.Boss.DeathSequencePlaying);
        internal bool InBeginning => World && World.Yard;
        internal string Objective => InBeginning ? World.Yard.Goal : World && World.AtAtoll ? World.CoastGoal : HarborPlaces.Goal(SceneName, Area, Progress, Bag);
        internal HarborScore Score { get; private set; }
        internal string SceneName => Area >= 0 ? HarborWorld.Names[Area] : HarborPlaces.Name(SceneManager.GetActiveScene().name);
        internal HarborSave LastSave { get; private set; }
        internal const string Home = HarborPlaces.LanternWood;
        const string Menu = "Main Menu";
        string saveSlot = HarborSave.Slot;
        HarborSave restore;
        HarborUI ui;
        bool enteredScene, inMenu, busy, returning, landing;
        Vector2? fieldLanding;
        Vector2 trailDirection;
        string departure;
        internal string ArrivedFrom { get; private set; }
        int ignoreUntil;
        int arrival = -1;
        string target;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Bootstrap()
        {
            if (Instance) return;
            new GameObject("Harbor Game").AddComponent<HarborGame>();
        }

        void Awake()
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            HarborSettings.Load();
            Mana = Growth.MaxMana;
            Score = gameObject.AddComponent<HarborScore>();
            ui = gameObject.AddComponent<HarborUI>();
            SceneManager.sceneLoaded += Enter;
        }

        float playedFraction;
        void Update()
        {
            if (Blocked || !PlayerHealth.Instance || PlayerHealth.Instance.isDead) return;
            float dt = Time.deltaTime;
            playedFraction+=Time.unscaledDeltaTime;
            if(playedFraction>=1 && Progress.playedSeconds<int.MaxValue)
            {
                Progress.playedSeconds++;
                playedFraction-=1;
            }
            Bag.Tick(dt);
            if (attackBuffLeft > 0) attackBuffLeft = Mathf.Max(0, attackBuffLeft - dt);
            if (guardBuffLeft > 0) guardBuffLeft = Mathf.Max(0, guardBuffLeft - dt);
            if (speedBuffLeft > 0) speedBuffLeft = Mathf.Max(0, speedBuffLeft - dt);
            if (regenDelay > 0)
            {
                regenDelay -= dt;
                if (regenDelay <= 0 && Mana < Growth.MaxMana) HarborParty.Passive(HarborCompanions.Luna);
            }
            else Mana = Mathf.Min(Growth.MaxMana, Mana + (Growth.Regen + Progress.ExtraManaRegen) * dt);
        }

        internal void RestoreMana(float amount)
        {
            if (amount <= 0) return;
            Mana = Mathf.Min(Growth.MaxMana, Mana + amount);
        }

        public static bool SpendMana(int cost)
        {
            if (!Instance) return true;
            if (Instance.Mana < cost)
            {
                Instance.ui.Notify("Need " + cost + " MP. Mana regenerates over time.");
                return false;
            }
            Instance.Mana -= cost;
            Instance.regenDelay = 1.2f;
            return true;
        }

        internal int FieldMaterial(string enemy)
        {
            if (enemy.Contains("Ghost")) return HarborArmory.Spirit;
            if (SceneName == HarborPlaces.BellRuins || SceneName == HarborPlaces.WaystoneHall) return HarborArmory.Chitin;
            if (SceneName == HarborPlaces.BriarHollow || SceneName == HarborPlaces.BriarKeep) return HarborArmory.Spark;
            return enemy.Contains("Slime") || enemy.Contains("Enemie1") ? HarborArmory.Gel : HarborArmory.Chitin;
        }

        internal (int parts, int cores, int shards, int dust) CollectForgeLoot(int part, bool boss)
        {
            if (busy || inMenu) return default;
            int oldDust = Progress.skillDust;
            Progress.AddDust(boss ? 6 : 1);
            int dust = Progress.skillDust-oldDust;
            int gained = Bag.AddMaterial(part, boss ? 3 : 1);
            int cores = boss ? Bag.AddMaterial(HarborArmory.Core, 1) : 0;
            int shards = boss ? Bag.AddMaterial(HarborArmory.Shard, 3) : 0;
            if (!boss) ui.BattleReward(part:part, count:gained, skillDust:dust);
            return (gained, cores, shards, dust);
        }

        internal static void RewardFirstCounter()
        {
            var game = Instance;
            var bank = EconomyManager.Instance;
            if (!game || !bank || !InlandCombat.PlayerAlive || !game.Progress.ClaimFirstCounter()) return;
            bank.AddGold(HarborProgress.FirstCounterGold);
            game.ui.BattleReward(firstCounter:true);
            CombatJuice.FirstCounter();
            game.Save();
        }

        public static void AwardExperience(int amount)
        {
            if (!Instance || Instance.busy || Instance.inMenu || !PlayerHealth.Instance || PlayerHealth.Instance.isDead) return;
            var p = Instance.Progress;
            if (amount <= 0) return;
            int kael=p.CompanionLevel(0), luna=p.CompanionLevel(1), aria=p.CompanionLevel(2);
            long before=(long)p.kaelXp+p.lunaXp+p.ariaXp;
            int earned=p.ShareCombatXp(Instance.Growth,amount);
            int shared=(int)((long)p.kaelXp+p.lunaXp+p.ariaXp-before);
            int ranked=(p.CompanionLevel(0)>kael ? 1 : 0) | (p.CompanionLevel(1)>luna ? 2 : 0) |
                (p.CompanionLevel(2)>aria ? 4 : 0);
            Instance.ui.BattleReward(earned,shared,ranked);
        }

        public static void OriginalBossDefeated()
        {
            if (Instance) Instance.Save();
        }

        public static bool RestoreStatus(bool notify = true, bool includeParty = true)
        {
            var g = Instance;
            var life = PlayerHealth.Instance;
            if (!g || !life || life.isDead) return false;
            bool changed = !life.IsAtFullHealth || g.Mana < g.Growth.MaxMana - .05f ||
                (Stamina.Instance && Stamina.Instance.CurrentStamina < Stamina.Instance.MaxStamina);
            if (includeParty) changed |= g.Progress.RestParty();
            life.RestoreLife(life.MaxLife, life.MaxLife, life.DefenseMultiplier);
            g.Mana = g.Growth.MaxMana;
            g.regenDelay = 0;
            if (Stamina.Instance)
            {
                Stamina.Instance.ResetStamina();
            }
            if (changed)
            {
                var p = PlayerController.Instance ? (Vector2)PlayerController.Instance.transform.position : Vector2.zero;
                var host = g.World ? g.World.transform : g.transform;
                BossArt.Burst(host, p + Vector2.up * .25f, new Color(.48f, 1f, .84f), Color.white,
                    12, .7f, 2.2f, .04f, .09f, .5f, -.2f, .3f, true, 12);
                if (g.ui) g.ui.PlayChime();
                if (notify) g.Notify("Waylight restored HP, MP & Stamina.");
            }
            return changed;
        }

        Coroutine aftermathRoutine;

        void CancelAftermath()
        {
            if (aftermathRoutine != null) { StopCoroutine(aftermathRoutine); aftermathRoutine = null; }
        }

        IEnumerator PresentInlandAftermath(int aftermathId, string expectedScene, string message, bool first)
        {
            yield return new WaitForSeconds(.55f);
            while (!busy && !inMenu && SceneName == expectedScene && ui && !ui.IsPlaying && PlayerHealth.Instance && !PlayerHealth.Instance.isDead)
                yield return null;
            aftermathRoutine = null;
            if (busy || inMenu || SceneName != expectedScene || !PlayerHealth.Instance || PlayerHealth.Instance.isDead || !ui || !ui.IsPlaying)
            {
                if (ui && ui.IsPlaying) Notify(message);
                yield break;
            }
            void Finish()
            {
                if(Progress.stage==HarborProgress.Inland) ui.RelicTravel(message);
                else { ui.Play(); Notify(message); }
            }
            if (first) ui.VictoryScene(aftermathId, Finish);
            else Finish();
        }

        internal void RecordInlandVictory(int bossId)
        {
            if (bossId < 0 || bossId >= HarborMarket.InlandBosses.Length) return;
            var info = HarborMarket.InlandBosses[bossId];
            bool first = Progress.RecordInlandBoss(bossId);
            int part = bossId == 0 || bossId == 3 ? HarborArmory.Gel :
                bossId == 1 ? HarborArmory.Spirit : HarborArmory.Chitin;
            var loot = CollectForgeLoot(part, true);
            if (first && EconomyManager.Instance) EconomyManager.Instance.AddGold(info.gold);
            int xp = Progress.ShareCombatXp(Growth, first ? info.xp : 25);
            string reward = CollectEquipment();
            Save();
            string core = loot.cores > 0 ? "Boss core" : "Boss cores full";
            string msg = info.title + "  /  " + core + (xp > 0 ? "   +" + xp + " XP" : "");
            if (first)
            {
                msg = info.relic + "  /  " + core + "   +" + info.gold + " G" +
                    (xp > 0 ? "   +" + xp + " XP" : "") +
                    "   (" + Progress.InlandCount + " / " + HarborProgress.InlandBossCount + ")";
                if (Progress.AllInlandCleared && Progress.stage == HarborProgress.Inland)
                    msg += "   /   Return to Captain Mara!";
            }
            if (reward != null) msg += "    /    Unlocked " + reward;
            int aftermath = HarborAftermath.ForInlandBoss(bossId);
            if ((first || Progress.stage == HarborProgress.Inland) && aftermath >= 0 && ui)
            {
                if (first) ui.RememberVictory(aftermath);
                CancelAftermath();
                aftermathRoutine = StartCoroutine(PresentInlandAftermath(aftermath, SceneName, msg, first));
            }
            else Notify(msg);
        }

        public static bool ClaimOriginalBossBuff(string bossId)
        {
            if (!Instance) return true;
            int slot = bossId == "CrystalKnight" ? 0 : bossId == "GrapeBoss" ? 1 : -1;
            return slot < 0 || Instance.Progress.ClaimBossBuff(slot);
        }

        public static void Guarded()
        {
            if (Instance) Instance.ui.Notify("Guarded!");
        }

        internal bool AtLevelCap => Growth.AtCap(Progress.LevelCap, Progress.StatCap);
        internal bool LevelReady => Growth.ReadyFor(Progress.LevelCap, Progress.StatCap);
        internal bool CanLevelHere => !busy && !inMenu && World && PlayerHealth.Instance &&
            !PlayerHealth.Instance.isDead && !Progress.NeedsChart && World.NearestLight(true)!=null;

        internal float DrinkCooldownLeft => Mathf.Max(0f, drinkCooldownUntil - Time.time);
        float drinkCooldownUntil;

        internal bool Train(HeroGrowth.Stat stat)
        {
            // Recheck at confirmation so neither a stale menu nor a shortcut can
            // spend XP after the hero has left a waylight.
            if (!CanLevelHere || !Growth.Train(stat, Progress.LevelCap, Progress.StatCap))
                return false;
            if (stat == HeroGrowth.Stat.Health)
            {
                var life = PlayerHealth.Instance;
                life.RestoreLife(life.MaxLife, life.Life + 2, life.DefenseMultiplier);
            }
            if (stat == HeroGrowth.Stat.Stamina && Stamina.Instance) Stamina.Instance.RefreshStamina(HeroGrowth.StaminaPerRank);
            if (stat == HeroGrowth.Stat.Magic) Mana = Mathf.Min(Growth.MaxMana, Mana + 10);
            Save();
            return true;
        }

        void Start()
        {
            // Play can start in an already open level without a Single sceneLoaded
            // event. Bind that scene once, just as we do when arriving from the menu.
            if (!enteredScene)
                Enter(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= Enter;
            if (Instance == this) Instance = null;
        }

#if UNITY_EDITOR
        int testExplore=-1;
        int testTrial=-1;
        bool testArena;
#endif
        void Enter(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
#if UNITY_EDITOR
            // Testing a level directly should never overwrite a campaign save.
            if (!enteredScene && scene.name != Menu)
            {
                saveSlot = HarborSave.Slot + ".sceneTest";
                Progress.journey = scene.name == Home;
                if (scene.name == HarborPlaces.Beginning)
                {
                    Progress.BeginLessons();
                    ResetTrial();
                }
                // Standalone trial Play uses the normal port services and an isolated save.
                foreach (var root in scene.GetRootGameObjects())
                {
                    if(root.TryGetComponent(out ExplorationStage map))
                    {
                        testExplore=map.id;
                        enteredScene=busy=true;
                        Progress.basicsStep=0;
                        for(int i=0;i<3;i++) Progress.AddCompanion(i);
                        SceneManager.LoadSceneAsync(HarborWorld.Names[0]);
                        return;
                    }
                    if (!root.TryGetComponent(out TrialStage stage)) continue;
                    if (testTrial<0 || stage.floor<testTrial) testTrial=stage.floor;
                    testArena=stage.arena;
                }
                if (testTrial>=0)
                {
                    enteredScene=busy=true;
                    Progress.AddCompanion(testTrial/4);
                    Progress.basicsStep=0;
                    for (int f=testTrial/4*4; f<testTrial+(testArena?1:0); f++)
                        for (int seal=0;seal<3;seal++) Progress.ClaimSeal(f,seal);
                    SceneManager.LoadSceneAsync(HarborWorld.Names[0]);
                    return;
                }
            }
#endif
            if (!enteredScene || scene.name == Menu) LastSave = HarborSave.Read(saveSlot);
            enteredScene = true;
            StopAllCoroutines();
            aftermathRoutine = null;
            drinkCooldownUntil = 0f;
            busy = true;
            Time.timeScale = 1;
            inMenu = scene.name == Menu;
            World = null;
            Party = null;
            ActiveInlandBoss = null;
            var level = HarborPlaces.Name(scene.name);
            if (HarborPlaces.IsArena(level) && UIFade.Instance) UIFade.Instance.ClearImmediate();
            if (level == HarborPlaces.CrystalKeep) ArenaView.Watch();
            Score.FollowScene();
            // Cover the first frame while Ready initializes the player and map.
            if (!ui.ShowingPassage) ui.Clear();
            if (inMenu)
            {
                Cleanup();
#if CINDERPORT_DESKTOP_PREVIEW
                var legacy = GameObject.Find("Canvas");
                if (legacy && !legacy.GetComponent<HarborTitle>()) legacy.SetActive(false);
#endif
                ui.Main();
                busy = false;
                return;
            }
            int zone = HarborWorld.Index(level);
            // Without its own scene in Build Settings, a port area is hosted in the home scene.
            if (zone < 0 && level == Home && HarborWorld.Index(target) >= 0)
            {
                zone = HarborWorld.Index(target);
                Host(scene);
            }
            target = null;
            if (zone >= 0 || !HarborPlaces.IsBoss(level))
            {
                World = FindObjectOfType<HarborWorld>();
                if (!World) World = new GameObject("Harbor World").AddComponent<HarborWorld>();
                World.area = zone;
            }
            if (restore != null && FlagHolder.Instance)
            {
                FlagHolder.Instance.isSpecialEnemyDefeated = restore.openPath;
                FlagHolder.Instance.RestoreTimers(restore.defeated,restore.remaining);
            }
            StartCoroutine(Ready(zone));
        }

        void PrepareInlandView()
        {
            bool arena = HarborPlaces.IsBoss(SceneName);
            // Keep the paving below foot shadows (-2) and north-facing residents (-1).
            foreach (var tiles in FindObjectsOfType<UnityEngine.Tilemaps.TilemapRenderer>())
            {
                if (tiles.name == "Grass") tiles.sortingOrder = -4;
                else if (tiles.name == "ForeGround" || tiles.name == "Cosmetic") tiles.sortingOrder = -3;
            }
            foreach (var light in FindObjectsOfType<UnityEngine.Rendering.Universal.Light2D>())
            {
                if (light.lightType != UnityEngine.Rendering.Universal.Light2D.LightType.Global) continue;
                light.color = new Color(Mathf.Max(light.color.r, arena ? .76f : .88f),
                    Mathf.Max(light.color.g, arena ? .82f : .92f), Mathf.Max(light.color.b, .96f));
                light.intensity = Mathf.Clamp(light.intensity, arena ? .85f : .94f, 1f);
            }
            // Crystal Keep already installed its view in the scene-loaded callback.
            if (arena)
            {
                if (SceneName != HarborPlaces.CrystalKeep) ArenaView.Watch();
                return;
            }
            foreach (var cameraRig in FindObjectsOfType<Cinemachine.CinemachineVirtualCamera>())
            {
                cameraRig.m_Lens.OrthographicSize = 6.5f;
                // The camera prefab can bake its bounds at size 8 before the new
                // entrance is positioned. Frame this gate without panning from the last one.
                cameraRig.PreviousStateIsValid = false;
                var confiner = cameraRig.GetComponent<Cinemachine.CinemachineConfiner2D>();
                if (confiner) confiner.InvalidateCache();
            }
        }

        IEnumerator Ready(int zone)
        {
            // Wait for PlayerHealth, the inventory and the original scene entrances.
            yield return null;
            try
            {
                if (!PlayerController.Instance || !PlayerHealth.Instance)
                    throw new System.InvalidOperationException("Missing player on arrival in " + SceneName);
                FinishArrival(zone);
            }
            catch (System.Exception error)
            {
                Debug.LogException(error);
                busy = false;
                if (UIFade.Instance) UIFade.Instance.ClearImmediate();
                // We have already unloaded the previous level. Do not save a
                // partially initialized world over the last good checkpoint.
                if (HarborPlaces.IsBoss(SceneName)) LeaveInlandArena();
                if (!busy) Travel(Menu);
            }
        }

        void FinishArrival(int zone)
        {
            int retry = retryEncounter;
            retryEncounter = -1;
#if CINDERPORT_DESKTOP_PREVIEW
            SkillCooldownUI.Bootstrap();
#endif
            earnedArmory.SyncProgress(Progress);
            // Normalize legacy night-baked maps before the weather system samples them.
            if (zone < 0 && SceneName != HarborPlaces.Beginning)
            {
                PrepareInlandView();
                HarborCurrent.Inland(SceneName);
            }
            if (World) World.Build(zone);
            if (InBeginning) Position(World.Spawn);
            if (zone >= 0)
            {
                Vector2 entry = World.Spawn;
                if (zone == 0 && arrival >= 0)
                    entry = World.Spots[4+arrival] + new Vector2(arrival == 0 ? 2.6f : -2.6f,0);
                else if (zone == 0 && landing)
                    entry = World.Spots[HarborWorld.Ferry] + Vector2.up * 2.07f;
                Position(entry);
            }
            // The south gate and the north trail are the two ends of the same path.
            if (departure == HarborPlaces.Beginning && SceneName == Home && World) Position(World.NorthTrail);
            else if (fieldLanding.HasValue && zone < 0) Position(fieldLanding.Value);
            else if (returning && zone < 0 && World && World.HasFerry)
            {
                // The original spawn is also the first wood pickup. Land next to
                // the sign so a return trip never requires gathering it first.
                Position(World.FerryArrival);
            }
            ArrivedFrom = restore == null ? departure : null;
            departure = null;
            if (restore != null)
            {
                Apply(restore);
                restore = null;
            }
            else if (trailDirection != Vector2.zero)
            {
                bool longPath = ArrivedFrom == HarborPlaces.Beginning ||
                    SceneName == Home && ArrivedFrom == HarborPeople.Crossing ||
                    SceneName == HarborPeople.Crossing && (ArrivedFrom == Home || ArrivedFrom == HarborPlaces.SunkenGrove);
                PlayerController.Instance.EnterTrail(trailDirection, longPath ? 2.24f : 1.08f);
            }
            // AreaEntrance has run by now. A retry has no incoming gate, so remember
            // the safe arrival point instead of spawning on the killing blow.
            if (HarborPlaces.IsBoss(SceneName)) arenaEntry = PlayerController.Instance.transform.position;
            Party = new GameObject("Harbor Party").AddComponent<HarborParty>();
            Party.Bind(PlayerController.Instance.transform, trailDirection);
            trailDirection = Vector2.zero;
            if (World) World.RefreshCompanions();
            if (tutorialGold > 0 && SceneName == Home && EconomyManager.Instance)
            {
                EconomyManager.Instance.ResetGold();
                EconomyManager.Instance.AddGold(tutorialGold);
            }
            tutorialGold = 0;
            OnSceneReady?.Invoke(SceneName, zone);
            if (InBeginning) World.Yard.Bind(this);
            else if (CameraController.Instance && zone < 0 && FindObjectOfType<Cinemachine.CinemachineVirtualCamera>())
                CameraController.Instance.SetPlayerCameraFollow();
            if (UIFade.Instance)
            {
                if (HarborPlaces.IsArena(SceneName)) UIFade.Instance.ClearImmediate();
                else UIFade.Instance.FadeToClear();
            }
            if (EconomyManager.Instance) EconomyManager.Instance.UpdateGoldUI();
            if (zone < 0 && SceneName == HarborPeople.Crossing && Progress.journey)
                PlayerHealth.Instance.TOWN_TEXT = HarborPeople.Crossing;
            arrival = -1;
            fieldLanding = null;
            landing = false;
            returning = false;
            busy = false;
            SuppressInput();
            ui.Play();
            if (zone == 0 && retry >= HarborAftermath.SecretOffset)
            {
                // The port is only the host for these additive arenas. Don't save
                // the intermediate spawn or display its arrival card.
                World.RetryRoomBoss(retry);
                return;
            }
            if (!InArena && !HarborPlaces.IsBoss(SceneName)) Save();
            ui.Arrived();
            ui.ArenaEntrance();
#if UNITY_EDITOR
            if(testExplore>=0 && zone==0)
            {
                int id=testExplore;
                testExplore=-1;
                World.TestExplore(id);
            }
            if (testTrial>=0 && zone==0)
            {
                int floor=testTrial;
                testTrial=-1;
                World.EnterDepth(floor,testArena);
            }
#endif
        }

        internal void StepInside(Vector2 p, Vector2 direction)
        {
            Position(p);
            PlayerController.Instance.EnterTrail(direction.normalized, .81f);
        }

        internal void Position(Vector2 p)
        {
            var hero = PlayerController.Instance;
            hero.CancelTrail();
            // Doorways and signposts can move us without a scene load.
            if (HeroDefense.Instance) HeroDefense.Instance.Cancel();
            var rb = hero.GetComponent<Rigidbody2D>();
            if (rb) { rb.velocity = Vector2.zero; rb.position = p; }
            hero.transform.position = new Vector3(p.x,p.y,hero.transform.position.z);
            var trail = hero.GetComponentInChildren<TrailRenderer>();
            if (trail) trail.Clear();
            if (Party) Party.SnapToPlayer();
        }

        internal void RefreshCompanions(int newlyRecruitedId = -1)
        {
            if (World) World.RefreshCompanions();
            if (Party) Party.Refresh(newlyRecruitedId);
        }

        internal void SuppressInput() => ignoreUntil = Time.frameCount + 1;

        internal void StartNew(bool port, bool journey = false)
        {
            if (busy) return;
            restore = null;
            Progress = new HarborProgress { journey = journey, apprentice = journey, basicsStep = 1 };
#if !CINDERPORT_DESKTOP_PREVIEW
            if (journey) Progress.BeginLessons();
#endif
            Growth = new HeroGrowth();
            Bag = new SupplyPack();
            earnedArmory = ArmoryData.Create(!journey);
            ResetTrial();
            Mana = Growth.MaxMana;
            regenDelay = 0;
            attackBuffLeft = guardBuffLeft = speedBuffLeft = 0;
            drinkCooldownUntil = 0f;
            Travel(Progress.InTraining ? HarborPlaces.Beginning : port ? HarborWorld.Names[0] : Home);
        }

        int tutorialGold;

        internal void FinishBeginning()
        {
            if (busy || !InBeginning || !World.Yard.CanLeave) return;
            Travel(Home);
            if (!busy) return; // Loading failed. The open gate is still usable.
            tutorialGold = EconomyManager.Instance ? EconomyManager.Instance.CurrentGold : 0;
            Progress.lesson = OpeningLesson.Finished;
            Mana = Growth.MaxMana;
            regenDelay = 0;
            drinkCooldownUntil = 0;
            // Use the forest's authored spawn and fresh combat state. No practice
            // fury, guard windows or practice damage carry into the journey.
            Cleanup();
            departure = HarborPlaces.Beginning;
            trailDirection = Vector2.down;
        }

        internal void Continue(bool port = false)
        {
            if (busy || LastSave == null) return;
            restore = LastSave;
            Growth = restore.growth.Copy();
            Bag = restore.bag.Copy();
            Progress = restore.quest.Copy();
            earnedArmory = restore.armory.Copy();
            ResetTrial();
            attackBuffLeft = guardBuffLeft = speedBuffLeft = 0;
            drinkCooldownUntil = 0f;
            if (Progress.NeedsChart || Progress.InTraining) port = false;
            string scene = port ? HarborWorld.Names[0] : restore.scene;
            if (HarborPlaces.IsBoss(scene)) scene = Checkpoint(restore.checkpoint);
            if (!Progress.InTraining && HarborWorld.Index(scene) < 0 && !HarborPlaces.CanLoad(scene)) scene = Home;
            Travel(scene);
        }

        internal void Travel(string scene)
        {
            if (busy) return;
            if (Progress.InTraining && scene != Menu && scene != HarborPlaces.Beginning &&
                !(scene == Home && InBeginning && World.Yard.CanLeave)) return;
            CancelAftermath();
            int next = HarborWorld.Index(scene);
            arrival = Area > 0 && next == 0 ? (Area-1)%2 : -1;
            landing = next == 0 && Area < 0 && !inMenu && restore == null;
            returning = (Area >= 0 && scene == Home) || scene == HarborPlaces.OldCrossing;
            if (!inMenu && restore == null && scene != Menu)
            {
                departure = SceneName;
                if (next == 0) trailDirection = arrival < 0 ? Vector2.up : arrival == 0 ? Vector2.right : Vector2.left;
                else if (next >= 0) trailDirection = next == 3 ? Vector2.left : Vector2.right;
                else trailDirection = scene == HarborPeople.Crossing ? Vector2.left : Vector2.right;
            }
            busy = true;
            if (SceneManagement.Instance) SceneManagement.Instance.SetTransitionName(string.Empty);
            Time.timeScale = 1;
            target = scene;
            LoadDestination(scene, next >= 0 && !HarborPlaces.CanLoad(scene) ? Home : scene);
        }

        // All routes share the same rollback while the departure scene is still alive.
        bool LoadDestination(string destination, string host = null)
        {
            ui.Loading(retryEncounter==HarborAftermath.Bellmaw ? HarborWorld.AtollName :
                retryEncounter==HarborAftermath.Knight ? ExplorationStage.Title(ExplorationStage.Knight) : destination);
            string scene = host ?? destination;
            try
            {
                if (HarborPlaces.CanLoad(scene) && SceneManager.LoadSceneAsync(HarborPlaces.BuildName(scene)) != null)
                    return true;
            }
            catch (System.Exception error) { Debug.LogException(error); }

            retryEncounter = -1;
            departure = null;
            busy = landing = returning = false;
            trailDirection = Vector2.zero;
            arrival = -1;
            fieldLanding = null;
            target = null;
            restore = null;
            if (SceneManagement.Instance) SceneManagement.Instance.SetTransitionName(string.Empty);
            if (UIFade.Instance) UIFade.Instance.ClearImmediate();
            Time.timeScale = 1;
            if (inMenu) ui.Main();
            else
            {
                ui.Play();
                ui.Notify("Could not load " + destination + ". Please try again.");
            }
            return false;
        }

        static void Host(Scene scene)
        {
            // Keep the camera, HUD, managers, player and event system; hide the home map itself.
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.GetComponentInChildren<Camera>(true) ||
                    root.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>(true) ||
                    root.GetComponentInChildren<Canvas>(true) || root.GetComponentInChildren<PlayerController>(true) ||
                    root.GetComponentInChildren<EconomyManager>(true) || root.GetComponentInChildren<SceneManagement>(true))
                    continue;
                root.SetActive(false);
            }
        }

        internal void QuitToMenu()
        {
            if (busy) return;
            Save();
            Travel(Menu);
        }

        void Cleanup()
        {
            // Root singletons survive a normal LoadScene. Remove them before a fresh run.
            if (PlayerController.Instance) Destroy(PlayerController.Instance.gameObject);
            if (UIFade.Instance) Destroy(UIFade.Instance.transform.root.gameObject);
            if (BaseSingleton.Instance) Destroy(BaseSingleton.Instance.gameObject);
            if (FlagHolder.Instance) Destroy(FlagHolder.Instance.transform.root.gameObject);
            if (MusicManager.Instance) Destroy(MusicManager.Instance.transform.root.gameObject);
            departure = null;
            returning = landing = false;
            trailDirection = Vector2.zero;
            fieldLanding = null;
            restore = null;
            arrival = -1;
        }

        internal void Interact(int id,HarborWorld.Waylight fromLight=null)
        {
            if (id<0) return;
            if (fromLight!=null)
            {
                if(!CanLevelHere || World.LightFor(id)!=fromLight) return;
                ui.Play();
            }
            else if(Blocked) return;
            if (World && World.Nearby==id && HarborWorld.IsHarborEvent(id))
                ui.EnterHarborEvent(id-HarborWorld.EventBase,ui.Play);
            else if (HarborWorld.WorkshopGuest(id) && SceneName==HarborPlaces.ClockHouse) ui.Talk(id);
            else if (World && HarborCampWorld.IsSite(id) && World.Nearby==id) HarborCampWorld.Visit(id);
            else if (World && HarborWorld.IsBriarStop(id)) World.VisitBriarStop(id);
            else if (World && HarborWorld.IsWishLight(id)) World.ReadWishLight(id);
            else if (World && id==HarborWorld.InspectEcho) World.InspectWish();
            else if (World && id==HarborWorld.RoadAction) World.VisitRoadEvent();
            else if (World && id==HarborWorld.TakeBlade && World.Nearby==id && World.NearBlade)
            {
                if (!earnedArmory.TakeOathblade(Progress)) return;
                World.LiftBlade();
                var inventory=ActiveInventory.Instance;
                // Assign saves the hand and reserve together. Keep the unlock
                // even if no active slot is available in the current scene.
                if (inventory && inventory.Assign(inventory.SelectedSlot,HarborArmory.Oathblade))
                    Notify("Oathblade    /    " + HarborSettings.MoonHint + "    Twin moon waves");
                else { Save(); Notify("Oathblade acquired    /    Equip it in the Armory."); }
            }
            else if (World && id==HarborWorld.CandleBoat && World.Nearby==id && SceneName==HarborPlaces.OldCrossing)
            {
                if(Progress.knightFreed && !OathbladeWaiting) { Notify("Two sets of footprints lead up the hill."); return; }
                Save();
                retryEncounter=HarborAftermath.Knight;
                Travel(HarborWorld.Names[0]);
            }
            else if (World && HarborWorld.HiddenAction(id)) World.VisitHiddenRoom(id);
            else if (World && World.IsRebirth(id)) World.RebirthAction(id);
            else if (World && World.IsCrossingAction(id)) World.CrossingAction(id);
            else if (World && id==HarborWorld.CampfireId && World.Nearby==id) ui.Camp(ui.Play);
            else if (World && HarborWorld.IsCoastAction(id)) World.CoastInteract(id);
            else if (World && HarborWorld.IsFrontier(id)) World.FrontierAction(id);
            else if (World && HarborWorld.IsDepth(id)) World.DepthAction(id);
            else if (World && World.IsSeasonAction(id)) World.SeasonAction(id);
            else if (World && HarborWorld.IsExpedition(id)) World.ExpeditionAction(id);
            else if (id >= 100 && World) World.Gather(id);
            else if (id == HarborWorld.Outpost)
            {
                RestoreStatus(false);
                ui.OpenShop(HarborMarket.ShopOutfitter, ui.Play, 0, "HP, MP & Stamina restored at the Watch Outpost.");
            }
            else if (id == HarborWorld.CrossingPortal) Sail(HarborPlaces.OldCrossing);
            else if (id == HarborWorld.ThreadBell && World) World.RingThreadBell();
            else if (HarborCompanions.IsAction(id)) ui.Talk(id);
            else if (Area == 0 && id >= 60) World.TownAction(id);
            else if (HarborPeople.Local(id)) ui.Talk(id);
            else if (id == HarborWorld.Treasure && World) World.Claim();
            else if (id == HarborWorld.Practice && World) ui.StartDrill();
            else if (id == HarborWorld.Ferry) Ferry();
            else if (Area >= 3) UseRoute(id);
            else if (Area == 0 && id < 4) ui.Talk(id);
            else if (Area == 0 && Progress.CanEnter(id-4))
            {
                Save();
                int shore = id-4;
                if (Progress.SignalMask(shore) == 3) ui.Passage(shore);
                else Travel(HarborWorld.Names[shore+3]);
            }
            else ui.Notify(Objective);
        }

        internal string Service(int npc)
        {
            var bank = EconomyManager.Instance;
            if (HarborPeople.Local(npc)) return Meet(npc - HarborPeople.First);
            if (npc == 3 && Progress.NeedsPip)
            {
                Progress.sawStorm = true;
                Save();
                return Objective;
            }
            if (npc == 0)
            {
                int beforeStage = Progress.stage;
                bool takeWatch=Progress.WatchOffer;
                int bonus = Progress.TalkToCaptain();
                if(takeWatch) { Save(); return Progress.WatchGoal; }
                if (bonus == 0) return Objective;
                bank.AddGold(bonus);
                int xp = Growth.Earn(beforeStage == HarborProgress.Inland ? 100 : beforeStage == HarborProgress.Complete ? 25 : 40);
                if (beforeStage == HarborProgress.Inland && PlayerHealth.Instance)
                    PlayerHealth.Instance.BuffMaxHealth(2);
                Save();
                string reward = "+" + bonus + " gold" + (xp > 0 ? " and +" + xp + " XP" : "");
                if (beforeStage == HarborProgress.Complete)
                    return "Five roads to open   /   " + reward + "   /   Journal for routes";
                if (beforeStage == HarborProgress.Inland)
                    return "The old roads are free!  " + reward + ", +2 Attack & +2 Max HP!";
                return Progress.stage == HarborProgress.Complete
                    ? "Beacon restored!  " + reward + ", +1 permanent damage"
                    : reward + (LevelReady ? ". Level up at a waylight." : ".");
            }
            if (npc == 1)
            {
                if (Progress.forgeRank >= HarborProgress.MaxRank) return "Your equipment is fully tempered.";
                if (!Progress.TryForge(bank.CurrentGold, out int cost)) return "You need " + Progress.Price + " gold.";
                bank.SpendGold(cost);
                Save();
                return "Tempered!  +1 permanent damage";
            }
            if (npc == 2)
            {
                var life = PlayerHealth.Instance;
                Progress.RestParty();
                life.RestoreLife(life.MaxLife,life.MaxLife,life.DefenseMultiplier);
                Mana = Growth.MaxMana;
                if (Stamina.Instance) Stamina.Instance.ResetStamina();
                Save();
                return "HP, MP and stamina restored.  Progress saved.";
            }
            return Objective;
        }

        internal void Victory(int boss)
        {
            if (busy || !InArena || Area != boss+1 || !Progress.CanEnter(boss) || !PlayerHealth.Instance || PlayerHealth.Instance.isDead) return;
            int gold = Progress.Defeat(boss);
            var loot = CollectForgeLoot(boss == 0 ? HarborArmory.Spark : HarborArmory.Spirit, true);
            if (gold > 0) EconomyManager.Instance.AddGold(gold);
            int xp = Progress.ShareCombatXp(Growth, gold == 0 ? 40 : boss == 0 ? 90 : 120);
            string reward = CollectEquipment();
            Save();
            int aftermath = HarborAftermath.ForHarborBoss(boss);
            void Results() => ui.Won(boss, gold, xp, reward, loot);
            if (gold > 0 && aftermath >= 0)
            {
                ui.RememberVictory(aftermath);
                ui.VictoryScene(aftermath, Results);
            }
            else Results();
        }

        static string Checkpoint(string name) =>
            name == HarborPlaces.Eastwatch && HarborPlaces.CanLoad(name) ? name : Home;

        internal string RespawnScene => Area >= 0 || Progress.NeedsLens ? HarborWorld.Names[0] :
            Checkpoint(PlayerHealth.Instance.TOWN_TEXT);

        // Session-only. A save must always resume outside a live encounter.
        int retryEncounter = -1;
        Vector2 arenaEntry;
        internal enum Recovery { Checkpoint, LoadSave, Leave, Retry }

        internal void Recover(Recovery choice)
        {
            var hero = PlayerHealth.Instance;
            var solo = HarborWorld.Solo;
            if (busy || inMenu || !hero || !(hero.isDead || (solo && solo.SoloLife == 0))) return;
            int retry = choice == Recovery.Retry ? ActiveEncounter : -1;
            if (choice == Recovery.Retry && (uint)retry >= HarborAftermath.Count)
            {
                ui.Defeat();
                return;
            }
            if (choice == Recovery.Leave)
            {
                // Never overwrite a healthy save with a failed run.
                Travel(Menu);
            }
            else if (choice == Recovery.LoadSave)
            {
                if (LastSave == null) return;
                Continue();
            }
            else if (solo && !hero.isDead && retry < 0)
            {
                solo.CancelTrial();
                ui.Play();
                Notify("Your seals are safe. Retry at the glowing stone.");
                return;
            }
            else
            {
                var data = Capture();
                // Retry uses the live bag, XP and loot flags. A solo fall only
                // resets the trial fighter, never the resting party's vitals.
                if (hero.isDead)
                {
                    data.life = data.maxLife;
                    data.energy = data.stamina;
                    data.mana = Growth.MaxMana;
                }
                data.scene = retry >= 0 ? SceneName : RespawnScene;
                data.useSpawn = true;
                if (retry >= 0 && HarborPlaces.IsBoss(SceneName)) fieldLanding = arenaEntry;
                restore = data;
                Travel(data.scene);
                if (busy)
                {
                    retryEncounter = retry;
                    Progress.EndGuest();
                    if (hero.isDead) Progress.RestParty();
                }
            }
            // A dead persistent player would replace the destination's fresh player.
            if (busy) Destroy(hero.gameObject);
            else ui.Defeat();
        }

        HarborSave Capture()
        {
            var life = PlayerHealth.Instance;
            var stats = PlayerStatManager.Instance;
            bool originalBoss = HarborPlaces.IsBoss(SceneName);
            bool ferry = World && World.AtLastFerry;
            var save = new HarborSave {
                growth = Growth.Copy(), mana = Mathf.Clamp(Mana, 0, Growth.MaxMana),
                energy = Stamina.Instance ? Stamina.Instance.CurrentStamina : HeroGrowth.StartStamina + Growth.StaminaBonus,
                quest = Progress.Copy(), bag = Bag.Copy(), armory = earnedArmory.Copy(),
                // A boss encounter always resumes in town, never inside an active attack.
                scene = ferry ? HarborPlaces.OldCrossing : InArena ? HarborWorld.Names[0] : originalBoss ? Checkpoint(life.TOWN_TEXT) : SceneName,
                useSpawn = ferry || InArena || originalBoss,
                checkpoint = Checkpoint(life.TOWN_TEXT),
                position = Area==0 ? World.TownPosition : (Vector2)life.transform.position,
                gold = EconomyManager.Instance ? EconomyManager.Instance.CurrentGold : 0,
                life = life.Life, maxLife = life.MaxLife, defense = life.DefenseMultiplier,
                stamina = Stamina.Instance ? Stamina.Instance.MaxStamina : HeroGrowth.StartStamina + Growth.StaminaBonus,
                attack = stats ? stats.attackBuffFlat : 0, cooldown = stats ? stats.cooldownReduction : 0,
                slot = UsingWatchKit ? originalHand : ActiveInventory.Instance ? Mathf.Max(0, ActiveInventory.Instance.SelectedSlot) : 0,
                previousSlot = UsingWatchKit ? originalSpare : ActiveInventory.Instance ? ActiveInventory.Instance.PreviousSlot : -1
            };
            if (trialArmory != null) save.quest.skillLoadout = earnedSkills;
            if (FlagHolder.Instance)
            {
                save.openPath = FlagHolder.Instance.isSpecialEnemyDefeated;
                FlagHolder.Instance.CaptureTimers(out save.defeated, out save.remaining);
            }
            return save;
        }

        // Chest and boss rewards are resolved before saving so a quit on the
        // reward screen can never lose the unlock or grant a second copy.
        internal string CollectEquipment()
        {
            int gained = earnedArmory.SyncProgress(Progress);
            for (int i = HarborArmory.LegacyCount; i < HarborArmory.WeaponCount; i++)
                if ((gained & (1 << i)) != 0) return HarborArmory.Catalog[i].title;
            return null;
        }

        internal bool CraftEquipment(int id, int expectedRank)
        {
            var bank = EconomyManager.Instance;
            if (busy || inMenu || Area != 0 || !bank || !PlayerHealth.Instance || PlayerHealth.Instance.isDead ||
                AllAccess || !Progress.WeaponReady(id,Growth.Level) || !earnedArmory.TryCraft(id, expectedRank, bank.CurrentGold, Bag, Progress, out int cost)) return false;
            bank.SpendGold(cost);
            Save();
            return true;
        }

        internal HarborUI Interface => ui;
        internal void Notify(string text) => ui.Notify(text);

        internal void Save()
        {
            if (busy || inMenu || !PlayerHealth.Instance || PlayerHealth.Instance.isDead) return;
            if (HarborWorld.Solo && HarborWorld.Solo.SoloLife == 0) return;
            LastSave = Capture();
            LastSave.Write(saveSlot);
        }

        // Old saves can be inside a bench or a stack of supplies moved since the save.
        // Keep the exact position (including normal wall contact) whenever it still fits.
        static Vector2 ResumePoint(Vector2 saved)
        {
            var body = PlayerController.Instance.GetComponent<CapsuleCollider2D>();
            if (!body || !body.enabled) return saved;
            Physics2D.SyncTransforms();
            Vector2 offset = body.bounds.center - body.transform.position;
            Vector2 size = body.bounds.size;
            int mask = Physics2D.GetLayerCollisionMask(body.gameObject.layer);
            var hits = new Collider2D[24];
            bool Fits(Vector2 point, Vector2 dimensions)
            {
                int count = Physics2D.OverlapCapsuleNonAlloc(point + offset, dimensions, body.direction, 0, hits, mask);
                for (int i = 0; i < count; i++)
                {
                    var hit = hits[i];
                    if (InlandCombat.IsWall(hit, body.transform)) return false;
                    if (!hit.isTrigger) continue;
                    if (hit.TryGetComponent<AreaExit>(out var exit) && exit.Open && !exit.AtWaylight) return false;
                    if (hit.TryGetComponent<ToRandomScene>(out var maze) && maze.isActiveAndEnabled) return false;
                }
                return count < hits.Length;
            }
            if (Fits(saved, size - Vector2.one * .02f)) return saved;
            for (int ring = 1; ring <= 24; ring++)
            {
                int samples = 8 * ring;
                for (int i = 0; i < samples; i++)
                {
                    float angle = 2 * Mathf.PI * i / samples;
                    var point = saved + new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * (.12f * ring);
                    if (Fits(point, size)) return point;
                }
            }
            return body.transform.position;
        }

        void Apply(HarborSave data)
        {
            var life = PlayerHealth.Instance;
            life.RestoreLife(data.maxLife,data.life,data.defense);
            life.TOWN_TEXT = Checkpoint(data.checkpoint);
            if (!data.useSpawn && SceneName == data.scene) Position(ResumePoint(data.position));
            var stats = PlayerStatManager.Instance;
            if (stats) { stats.attackBuffFlat = data.attack; stats.cooldownReduction = data.cooldown; }
            if (EconomyManager.Instance)
            {
                EconomyManager.Instance.ResetGold();
                EconomyManager.Instance.AddGold(data.gold);
            }
            Mana = data.mana;
            regenDelay = 0;
            if (Stamina.Instance) Stamina.Instance.Restore(data.stamina, data.energy);
            if (ActiveInventory.Instance) ActiveInventory.Instance.RestoreSlot(data.slot, data.previousSlot);
        }

        void OnApplicationQuit()
        {
            if (!InArena) Save();
            HarborSettings.Save();
        }
    }
}
