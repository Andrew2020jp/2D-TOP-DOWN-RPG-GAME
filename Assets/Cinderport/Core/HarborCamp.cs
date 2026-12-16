using System;

namespace Cinderport
{
    // Pure C# camp state, cooking recipes, companion bond tiers, unique relics,
    // multi-stage companion story quests, and campfire scenarios.
    public sealed partial class HarborProgress
    {
        public int kaelBond, lunaBond, ariaBond;
        public int kaelStory, lunaStory, ariaStory;
        public int campRelics;
        public int campMealKind;
        public float campMealLeft;
        public int campEvents;
        public int campChatted;
        public int campFed;
        public int campVisits;

        public int CompanionBond(int id) =>
            id == 0 ? kaelBond : id == 1 ? lunaBond : id == 2 ? ariaBond : 0;

        public int CompanionBondTier(int id) => HarborCamp.BondTier(CompanionBond(id));

        public int CompanionStory(int id) =>
            id == 0 ? kaelStory : id == 1 ? lunaStory : id == 2 ? ariaStory : 0;

        public bool HasCompanionRelic(int id) =>
            (uint)id < CompanionCount && (campRelics & (1 << id)) != 0;

        public bool CampEventSeen(int eventId) =>
            (uint)eventId < HarborCamp.SceneCount && (campEvents & (1 << eventId)) != 0;

        public bool CampChatted(int id) =>
            (uint)id < CompanionCount && (campChatted & (1 << id)) != 0;

        public bool CampFed(int id) =>
            (uint)id < CompanionCount && (campFed & (1 << id)) != 0;

        public bool HasActiveMeal => campMealKind > 0 && campMealKind <= HarborCamp.RecipeCount && campMealLeft > 0f;

        public int CampMealAttackBonus =>
            HasActiveMeal ? HarborCamp.Recipes[campMealKind - 1].companionAttackBonus : 0;

        public float CampMealKnockbackBonus =>
            HasActiveMeal ? HarborCamp.Recipes[campMealKind - 1].knockbackBonus : 0f;

        public float CampMealStaminaRegen =>
            HasActiveMeal ? HarborCamp.Recipes[campMealKind - 1].staminaRegen : 0f;

        public float CampMealManaRegen =>
            HasActiveMeal ? HarborCamp.Recipes[campMealKind - 1].manaRegen : 0f;

        public bool CampMealGentleMend =>
            HasActiveMeal && HarborCamp.Recipes[campMealKind - 1].gentleMend;

        public int AddCompanionBond(int id, int amount)
        {
            if (!Recruited(id) || amount <= 0) return 0;
            int before = CompanionBond(id);
            int after = Math.Min(HarborCamp.MaxBond, before + amount);
            if (id == 0) kaelBond = after;
            else if (id == 1) lunaBond = after;
            else ariaBond = after;
            return after - before;
        }

        public bool AdvanceCompanionStory(int id, int expectedStage)
        {
            if (!Recruited(id) || expectedStage < 0 || expectedStage >= HarborCamp.StoryComplete) return false;
            if (CompanionStory(id) != expectedStage) return false;
            int next = expectedStage + 1;
            if (id == 0) kaelStory = next;
            else if (id == 1) lunaStory = next;
            else ariaStory = next;
            if (next >= HarborCamp.StoryComplete)
            {
                campRelics |= 1 << id;
                AddCompanionBond(id, 15);
            }
            return true;
        }

        public bool MarkCampEvent(int eventId)
        {
            if ((uint)eventId >= HarborCamp.SceneCount || CampEventSeen(eventId)) return false;
            campEvents |= 1 << eventId;
            return true;
        }

        public bool TryCampChat(int id, out int bondGain)
        {
            bondGain = 0;
            if (!Recruited(id)) return false;
            if (CampChatted(id)) return true;
            campChatted |= 1 << id;
            bondGain = AddCompanionBond(id, Following(id) ? 6 : 4);
            return true;
        }

        public bool CanCookMeal(int recipeIndex, SupplyPack bag)
        {
            if ((uint)recipeIndex >= HarborCamp.RecipeCount || bag == null) return false;
            var r = HarborCamp.Recipes[recipeIndex];
            if (Spare(bag, 0) < r.wood || Spare(bag, 1) < r.herbs || Spare(bag, 2) < r.ore) return false;
            if (r.matKind >= 0)
            {
                if (bag.forgeStock == null || (uint)r.matKind >= bag.forgeStock.Length) return false;
                if (bag.forgeStock[r.matKind] < r.matCount) return false;
            }
            return true;
        }

        public bool TryCookMeal(int recipeIndex, SupplyPack bag, out int totalBondGain, out string favoriteNote)
        {
            totalBondGain = 0;
            favoriteNote = "";
            if (!CanCookMeal(recipeIndex, bag)) return false;
            var r = HarborCamp.Recipes[recipeIndex];
            bag.wood -= r.wood;
            bag.herbs -= r.herbs;
            bag.ore -= r.ore;
            if (r.matKind >= 0) bag.forgeStock[r.matKind] -= r.matCount;
            campMealKind = recipeIndex + 1;
            campMealLeft = r.duration;

            string favName = null;
            for (int id = 0; id < CompanionCount; id++)
            {
                if (!Recruited(id) || CampFed(id)) continue;
                bool fav = (r.favoriteMask & (1 << id)) != 0;
                if (!Following(id) && !fav) continue;
                int bonus = fav ? (r.favoriteMask == 7 ? 8 : 7) : 3;
                int gained = AddCompanionBond(id, bonus);
                if (gained > 0)
                {
                    campFed |= 1 << id;
                    totalBondGain += gained;
                    if (fav && favName == null) favName = HarborCompanions.All[id].name;
                }
            }
            if (r.favoriteMask == 7 && totalBondGain > 0) favoriteNote = "Everyone loved the feast!";
            else if (favName != null) favoriteNote = favName + " loved it!";
            return true;
        }

        public int OnCampRest(bool fullRest)
        {
            if (campVisits < int.MaxValue) campVisits++;
            campChatted = 0;
            campFed = 0;
            int totalBond = 0;
            if (fullRest)
            {
                for (int id = 0; id < CompanionCount; id++)
                    if (Following(id)) totalBond += AddCompanionBond(id, 3);
            }
            return totalBond;
        }

        public void TickCampMeal(float deltaSeconds)
        {
            if (campMealKind == 0 || !(deltaSeconds > 0f) || float.IsInfinity(deltaSeconds)) return;
            campMealLeft -= deltaSeconds;
            if (campMealLeft <= 0f)
            {
                campMealLeft = 0f;
                campMealKind = 0;
            }
        }

        public bool ValidCamp
        {
            get
            {
                if (campVisits < 0) return false;
                if ((uint)campRelics >= (1 << CompanionCount)) return false;
                if ((uint)campEvents >= (1 << HarborCamp.SceneCount)) return false;
                if ((uint)campChatted >= (1 << CompanionCount) || (campChatted & ~companions) != 0) return false;
                if ((uint)campFed >= (1 << CompanionCount) || (campFed & ~companions) != 0) return false;
                if ((uint)campMealKind > HarborCamp.RecipeCount) return false;
                if (float.IsNaN(campMealLeft) || float.IsInfinity(campMealLeft) ||
                    campMealLeft < 0f || campMealLeft > HarborCamp.MaxMealDuration) return false;
                if ((campMealKind == 0) != (campMealLeft <= 0f)) return false;

                for (int id = 0; id < CompanionCount; id++)
                {
                    int bond = CompanionBond(id);
                    int story = CompanionStory(id);
                    bool relic = HasCompanionRelic(id);
                    if ((uint)bond > HarborCamp.MaxBond || (uint)story > HarborCamp.StoryComplete) return false;
                    if (!Recruited(id) && (bond != 0 || story != 0 || relic)) return false;
                    if (relic != (story >= HarborCamp.StoryComplete)) return false;
                }
                return true;
            }
        }
    }

    // Pure C# Chapter 1 camp catalog: recipes, bond tiers, companion relics,
    // world-advancing companion story steps, camp chats, and special campfire scenes.
    public static class HarborCamp
    {
        public const int MaxBond = 100;
        public const int StoryComplete = 5;
        public const int RecipeCount = 6;
        public const int SceneCount = 6;
        public const float MaxMealDuration = 300f;

        public static readonly int[] BondThresholds = { 0, 20, 45, 75, 100 };
        public static readonly string[] BondTierNames = { "Acquaintance", "Roadfellow", "Confidant", "Steadfast", "Kindred" };

        public static int BondTier(int bond)
        {
            for (int i = BondThresholds.Length - 1; i >= 0; i--)
                if (bond >= BondThresholds[i]) return i;
            return 0;
        }

        public static string BondTierName(int bond) => BondTierNames[BondTier(bond)];

        public static int HoursUntil(int currentHour, int targetHour)
        {
            int cur = ((currentHour % 24) + 24) % 24;
            int dst = ((targetHour % 24) + 24) % 24;
            int delta = (dst - cur + 24) % 24;
            return delta == 0 ? 24 : delta;
        }

        public readonly struct Recipe
        {
            public readonly string name, costText, effectText, favoriteText;
            public readonly int wood, herbs, ore, matKind, matCount, icon;
            public readonly int healHp, restoreMp, restoreStamina, favoriteMask;
            public readonly bool fullRestore, gentleMend;
            public readonly int companionAttackBonus;
            public readonly float knockbackBonus, staminaRegen, manaRegen, duration;

            public Recipe(
                string name, string costText, string effectText, string favoriteText,
                int wood, int herbs, int ore, int matKind, int matCount, int icon,
                int healHp, int restoreMp, int restoreStamina, bool fullRestore,
                int companionAttackBonus, float knockbackBonus, float staminaRegen, float manaRegen,
                bool gentleMend, float duration, int favoriteMask)
            {
                this.name = name;
                this.costText = costText;
                this.effectText = effectText;
                this.favoriteText = favoriteText;
                this.wood = wood;
                this.herbs = herbs;
                this.ore = ore;
                this.matKind = matKind;
                this.matCount = matCount;
                this.icon = icon;
                this.healHp = healHp;
                this.restoreMp = restoreMp;
                this.restoreStamina = restoreStamina;
                this.fullRestore = fullRestore;
                this.companionAttackBonus = companionAttackBonus;
                this.knockbackBonus = knockbackBonus;
                this.staminaRegen = staminaRegen;
                this.manaRegen = manaRegen;
                this.gentleMend = gentleMend;
                this.duration = duration;
                this.favoriteMask = favoriteMask;
            }
        }

        public static readonly Recipe[] Recipes = {
            new Recipe(
                "River Mint Broth", "1 Wood + 1 Herb",
                "+6 HP, +25 MP  /  +5 Stamina/s (3m)", "Favorite: Aria",
                1, 1, 0, -1, 0, 3,
                6, 25, 25, false, 0, 0f, 5f, 0f, false, 180f, 1 << HarborCompanions.Aria),
            new Recipe(
                "Ember Skewers", "1 Wood + 1 Slime gel",
                "+8 HP  /  +1 Companion Attack (3m)", "Favorite: Kael",
                1, 0, 0, HarborArmory.Gel, 1, 4,
                8, 0, 15, false, 1, 0f, 0f, 0f, false, 180f, 1 << HarborCompanions.Kael),
            new Recipe(
                "Starlight Herb Tea", "1 Herb + 1 Ore",
                "+35 MP  /  +1.2 MP/s Regen (3m)", "Favorite: Luna",
                0, 1, 1, -1, 0, 6,
                2, 35, 0, false, 0, 0f, 0f, 1.2f, false, 180f, 1 << HarborCompanions.Luna),
            new Recipe(
                "Driftwood Chowder", "2 Wood + 1 Herb",
                "Full HP & Stamina  /  +2.5 Knockback & Mend (3m)", "Favorites: Kael & Aria",
                2, 1, 0, -1, 0, 7,
                99, 10, 99, false, 0, 2.5f, 0f, 0f, true, 180f, (1 << HarborCompanions.Kael) | (1 << HarborCompanions.Aria)),
            new Recipe(
                "Spiced Shell Roast", "1 Wood + 1 Chitin",
                "+6 HP  /  +1 Companion Attack & +4 Stamina/s (3.5m)", "Favorites: Kael & Luna",
                1, 0, 0, HarborArmory.Chitin, 1, 5,
                6, 15, 30, false, 1, 0f, 4f, 0f, false, 210f, (1 << HarborCompanions.Kael) | (1 << HarborCompanions.Luna)),
            new Recipe(
                "Lantern Feast Stew", "2 Wood + 2 Herbs + 1 Ore",
                "Full Restore  /  +1 Companion ATK, +4 Sta/s, +0.8 MP/s (4m)", "Favorite: Whole Party",
                2, 2, 1, -1, 0, 6,
                99, 99, 99, true, 1, 1.5f, 4f, 0.8f, false, 240f, 7)
        };

        public readonly struct RelicInfo
        {
            public readonly string name, kind, activeBoost, passiveBoost, lore;
            public RelicInfo(string name, string kind, string activeBoost, string passiveBoost, string lore)
            {
                this.name = name;
                this.kind = kind;
                this.activeBoost = activeBoost;
                this.passiveBoost = passiveBoost;
                this.lore = lore;
            }
        }

        public static readonly RelicInfo[] Relics = {
            new RelicInfo(
                "Tidebreaker Buckler", "Round Shield",
                "Shield Bash & Ground Slam +1 DMG, wider impact & +2.5 knockback",
                "Trail Pace gains +3 extra Stamina/s regen",
                "Captain Halvor's bronze-rimmed oak buckler, tempered for storm crossings."),
            new RelicInfo(
                "Astrolabe Starstaff", "Star Staff",
                "Starlight Bolt fires twin homing sparks & Moonfrost +1 DMG, wider nova",
                "Clear Mind gains +0.8 extra MP/s regen",
                "Luna's brass star-prism mounted to her cedar staff, locking onto the Lantern-Bearer."),
            new RelicInfo(
                "Silverleaf Handbell", "Clinic Handbell",
                "Mending Chime +1 HP, +4 MP, +15 Stamina; Resonance +1 DMG & wider ward",
                "Tender Care adds +1 extra HP to your Heal skill",
                "An heirloom apothecary bell whose bright overtone steadies fever and breath alike.")
        };

        public readonly struct StoryStep
        {
            public readonly string scene, markerName, promptLabel, objective, art;
            public readonly float x, y;
            public readonly int bondReward, xpReward;
            public readonly string[] lines;

            public StoryStep(
                string scene, float x, float y, string markerName, string promptLabel,
                string objective, string art, int bondReward, int xpReward, string[] lines)
            {
                this.scene = scene;
                this.x = x;
                this.y = y;
                this.markerName = markerName;
                this.promptLabel = promptLabel;
                this.objective = objective;
                this.art = art;
                this.bondReward = bondReward;
                this.xpReward = xpReward;
                this.lines = lines;
            }
        }

        public static readonly string[] StoryTitles = {
            "The Missing Ferry Captain",
            "The Vanished Constellation",
            "The Silverleaf Cure"
        };

        // Five steps per companion:
        // [0] Camp opening (0 -> 1)
        // [1] World Site A (1 -> 2)
        // [2] World Site B (2 -> 3)
        // [3] World Site C (3 -> 4)
        // [4] Camp Finale + Unique Relic (4 -> 5)
        public static readonly StoryStep[][] Stories = {
            // Kael: Missing Ferry Captain -> Tidebreaker Buckler
            new[] {
                new StoryStep(
                    null, 0f, 0f, null, null,
                    "Talk to Kael at camp to begin his personal story.", "RecruitKael", 6, 10,
                    new[] {
                        "Kael turns a frayed leather oar-strap over in his palms beside the fire. \"The captain in Keelgrave taught me to count. His brother Halvor took the next watch at Eastwatch. Taught me how to row—and how to hold a round shield.\"",
                        "\"Years later, the night the lighthouse failed, Halvor pushed off with two travelers and never made port. Only this strap washed back up by the Eastwatch planks.\"",
                        "\"If we stop by Eastwatch Ferry, I want to check his old mooring post. Halvor always carved his bearings into the timber before a rough run.\""
                    }),
                new StoryStep(
                    "Eastwatch", 4.6f, 3.6f, "Halvor's Oar-Post", "Inspect Halvor's Oar-Post",
                    "Inspect Halvor's Oar-Post near the Eastwatch Ferry landing.", "Woodland", 10, 15,
                    new[] {
                        "Salt crust flakes off the notched oak bollard. Wedged beneath the iron ring is a stamped brass ferry tag: HALVOR — BELL RUINS RUN.",
                        "Kael lets out a breath he's been holding for weeks. \"Look at the knot—double reef hitch. He wasn't capsized here; he intentionally angled south toward Bell Ruins to dodge the squall.\"",
                        "\"Let's search the eastern stones of Bell Ruins. If he beached his skiff there, he'd stash his logbook somewhere dry.\""
                    }),
                new StoryStep(
                    "Bell Ruins", 8.2f, 1.4f, "Weathered Ferry Satchel", "Inspect Weathered Satchel",
                    "Search the eastern stones of Bell Ruins for Halvor's satchel.", "Sundown", 12, 20,
                    new[] {
                        "Tucked inside a moss-lined niche rests an oilskin ferry satchel. Inside, Halvor's chalk-dusted logbook holds one steady entry dated the night of the gale.",
                        "\"Passengers safe at Cinderport south quay. Hull cracked on the outer bar—stowed my buckler in Drydock Locker 4 at the Shipyard before walking inland for cedar ribs.\"",
                        "Kael grins from ear to ear. \"He made it! The stubborn old oak walked off to cut his own planks! Come on—let's check the Shipyard in southwest Cinderport.\""
                    }),
                new StoryStep(
                    "Cinderport", -34.2f, -24.5f, "Halvor's Drydock Locker", "Open Halvor's Locker",
                    "Check Halvor's Drydock Locker in Cinderport's Shipyard.", "Harbor", 15, 25,
                    new[] {
                        "Behind a stack of tarred rope sits Locker 4. Inside lies a broad oak-and-bronze round shield wrapped in clean sailcloth, pinned with a note in thick sailor's ink:",
                        "\"To Kael—my knees are too salt-stiff for slime roads. Carry the Tidebreaker Buckler across every shore until I row back with fresh cedar. —Capt. Halvor.\"",
                        "Kael lifts the round shield, testing its balance. \"Let's make camp when we have a quiet minute. I want to fit the arm-straps properly by the fire.\""
                    }),
                new StoryStep(
                    null, 0f, 0f, null, null,
                    "Make camp and hold Kael's finale to claim the Tidebreaker Buckler.", "RecruitKael", 15, 35,
                    new[] {
                        "Firelight flashes across the bronze rim of the Tidebreaker Buckler as Kael tightens the last buckle and taps it twice—the ferryman's signal for all clear.",
                        "\"Halvor's alive, his passengers are home, and this shield finally has a road worthy of it. Stay behind my shoulder, friend—nothing's breaking our line.\"",
                        "Unique Relic Unlocked: Tidebreaker Buckler! Kael's Shield Bash, Ground Slam, and Trail Pace are permanently empowered."
                    })
            },
            // Luna: Vanished Constellation -> Astrolabe Starstaff
            new[] {
                new StoryStep(
                    null, 0f, 0f, null, null,
                    "Talk to Luna at camp to begin her personal story.", "RecruitLuna", 6, 10,
                    new[] {
                        "Luna spreads a salt-creased star chart across her knees, frowning at a blank arc above the harbor reef. \"Three stars of the Lantern-Bearer constellation vanished from my sightlines after the storm.\"",
                        "\"Stars don't simply pack up and leave. Without that bearing, night boats crossing the bay have to guess where the outer sandbar ends.\"",
                        "\"I want to take a fresh sextant reading from High Lanterns hill in northern Cinderport. From up there, we'll see whether the sky changed—or the air did.\""
                    }),
                new StoryStep(
                    "Cinderport", -4.8f, 23.8f, "High Lanterns Sightline", "Take Star Reading",
                    "Take a sextant sightline on High Lanterns in northern Cinderport.", "Sundown", 10, 15,
                    new[] {
                        "Luna sights through her brass sextant along the northern ridge. Thin wisps of sea-glare shimmer strangely across the glass.",
                        "\"Wait... the starlight isn't missing—it's bent! Two degrees east, right along the old stone meridian. The builders who laid Cinderport's lighthouse set a matching star-dial in Chapel Yard.\"",
                        "\"If we check the Sunken Star-Dial in Chapel Yard, I can calculate what knocked the sea-lane sightline out of true.\""
                    }),
                new StoryStep(
                    "Chapel Yard", -2.2f, 2.6f, "Sunken Star-Dial", "Examine Star-Dial",
                    "Examine the Sunken Star-Dial in Chapel Yard.", "Daybreak", 12, 20,
                    new[] {
                        "Scraping ivy from a bronze ring set into the flagstones reveals three engraved star-tracks pointing straight toward Beacon Isle.",
                        "Luna's eyes light up. \"Of course! The storm shook loose the crystal survey prism down on Beacon Isle! Its stray glare has been drowning out the Lantern-Bearer's faintest star every evening.\"",
                        "\"Let's head to Beacon Isle in southeast Cinderport and reset that prism stone—and bring the constellation home.\""
                    }),
                new StoryStep(
                    "Cinderport", 37.5f, -25.6f, "Beacon Isle Star-Prism", "Align Star-Prism",
                    "Re-align the Star-Prism on Beacon Isle in southeast Cinderport.", "Harbor", 15, 25,
                    new[] {
                        "With a crisp click, the salt-crusted survey prism rotates back into its brass cradle. A clear blue beam threads cleanly out to sea, and the missing third star shines sharp above the harbor.",
                        "A smaller spare prism-lens rests inside the base plate—perfectly sized to crown a cartographer's staff. Luna cradles it like a fallen meteor.",
                        "\"The Lantern-Bearer is whole again! Meet me by the campfire when we rest—I want to set this star-prism into my staff properly.\""
                    }),
                new StoryStep(
                    null, 0f, 0f, null, null,
                    "Make camp and hold Luna's finale to claim the Astrolabe Starstaff.", "RecruitLuna", 15, 35,
                    new[] {
                        "Luna secures the brass rings and star-prism onto her staff; a ring of faint blue starlight orbits the finial in time with the crackling embers.",
                        "\"Every ship crossing Cinderport Bay has its north star back tonight. And with this focus, my bolts won't just strike—they'll split like falling stars.\"",
                        "Unique Relic Unlocked: Astrolabe Starstaff! Luna's Starlight Bolt, Moonfrost, and Clear Mind are permanently empowered."
                    })
            },
            // Aria: Herbal Healing -> Silverleaf Handbell
            new[] {
                new StoryStep(
                    null, 0f, 0f, null, null,
                    "Talk to Aria at camp to begin her personal story.", "RecruitAria", 6, 10,
                    new[] {
                        "Aria counts dried mint sprigs into folded paper packets beside the campfire, her brow knit. \"Half the dockhands caught salt-lung fever after hauling soaked timber through the gale.\"",
                        "\"Ordinary river mint eases the chill, but it fades by morning. The old clinic recipe calls for Moon-Dew Moss and Deep-Root Sage steeped together on a slow flame.\"",
                        "\"Moon-Dew Moss only grows along the quiet shaded pond in Lantern Wood. Will you walk with me while we gather what the quay needs?\""
                    }),
                new StoryStep(
                    "Lantern Wood", -4.6f, 0.2f, "Moon-Dew Moss", "Harvest Moon-Dew Moss",
                    "Harvest Moon-Dew Moss beside the pond in Lantern Wood.", "Woodland", 10, 15,
                    new[] {
                        "Cool silver droplets cling to velvet moss beside the pond bank. Aria snips only the top fronds, leaving the roots untouched so the patch thrives.",
                        "\"That's half the cure—sweet, cool, and clean. Next we need Deep-Root Sage to draw the chill out of a sailor's chest.\"",
                        "\"Morel told me the richest sage grows in the clearing of Sunken Grove, just past Eastwatch. Let's head there next.\""
                    }),
                new StoryStep(
                    "Sunken Grove", 4.2f, 4.8f, "Deep-Root Sage", "Gather Deep-Root Sage",
                    "Gather Deep-Root Sage in the clearing of Sunken Grove.", "Daybreak", 12, 20,
                    new[] {
                        "A warm pine-and-pepper scent rises as you lift the pale sage roots from the soft earth. Aria rings her little brass bell once, smiling softly.",
                        "\"My mentor taught me to time each steep by bell-chimes instead of clocks—three chimes to boil, six to settle. We have everything we need now.\"",
                        "\"Let's carry these straight to the Clinic Steep-Kettle in Cinderport's Mint Gardens before the dew dries.\""
                    }),
                new StoryStep(
                    "Cinderport", 26.2f, -2.8f, "Clinic Steep-Kettle", "Brew Silverleaf Cure",
                    "Brew the Silverleaf Cure at the Mint Gardens kettle in Cinderport.", "Harbor", 15, 25,
                    new[] {
                        "Fragrant emerald steam curls across Mint Gardens as the Moon-Dew Moss and Deep-Root Sage simmer into clear golden tonic. Dockworkers line up with tin mugs, their coughs quieting before the kettle even empties.",
                        "Sera steps out from the apothecary holding a velvet-wrapped silver handbell engraved with mint leaves. \"You earned this, Aria. The clinic's Silverleaf Handbell belongs in hands that walk the roads.\"",
                        "Aria holds the silver bell close. \"Thank you for walking every mile with me. Let's share a quiet cup by the campfire when we rest.\""
                    }),
                new StoryStep(
                    null, 0f, 0f, null, null,
                    "Make camp and hold Aria's finale to claim the Silverleaf Handbell.", "RecruitAria", 15, 35,
                    new[] {
                        "Aria tests the Silverleaf Handbell beside the glowing embers. One clear harmonic rolls across the clearing, easing every ache in your shoulders.",
                        "\"The quay is breathing easy tonight, and our party won't falter on any road ahead. Whenever you stumble, listen for this chime.\"",
                        "Unique Relic Unlocked: Silverleaf Handbell! Aria's Mending Chime, Resonance, and Tender Care are permanently empowered."
                    })
            }
        };

        public static bool HasWorldStep(HarborProgress p, int compId, out StoryStep step)
        {
            step = default;
            if (p == null || !p.Recruited(compId)) return false;
            int stage = p.CompanionStory(compId);
            if (stage < 1 || stage > 3) return false;
            step = Stories[compId][stage];
            return !string.IsNullOrEmpty(step.scene);
        }

        public static string StoryObjective(HarborProgress p, int compId)
        {
            if (p == null || (uint)compId >= HarborCompanions.Count) return "";
            if (!p.Recruited(compId)) return HarborCompanions.All[compId].hint;
            int stage = p.CompanionStory(compId);
            if (stage >= StoryComplete) return "Complete   /   " + Relics[compId].name + " equipped.";
            return Stories[compId][stage].objective;
        }

        public static string CampChatLine(int compId, int bondTier, bool night, bool hasRelic, int visitIndex)
        {
            if (hasRelic)
            {
                if (compId == HarborCompanions.Kael)
                    return night
                        ? "\"Listen to the tide—even through the dark, the Tidebreaker Buckler feels steady as a moored skiff. Glad you're on watch with me.\""
                        : "\"Halvor's shield takes a dent like it's nothing. Point us down any inland road—I've got the front!\"";
                if (compId == HarborCompanions.Luna)
                    return night
                        ? "\"Look straight up—the Lantern-Bearer is bright enough to read a chart by. My starstaff hums every time the wind shifts.\""
                        : "\"Even in daylight, the prism keeps a tiny spark of starlight inside. Ready to map the next stretch of road?\"";
                return night
                    ? "\"The Silverleaf Bell rings twice as clear at night. Rest your eyes a moment—I'll keep the kettle warm.\""
                    : "\"Everyone on the quay was smiling this morning. Having you along made all the difference.\"";
            }

            if (compId == HarborCompanions.Kael)
            {
                if (night) return bondTier >= 2
                    ? "\"Campfire beats a damp dock plank any night. Toss another log on—I'll keep first watch while you catch your breath.\""
                    : "\"Quiet night out here. Makes me think of all the ferries that used to cross before the storm.\"";
                return (visitIndex & 1) == 0
                    ? "\"Boots dry, shield oiled, stomach rumbling. Got anything good for the skillet?\""
                    : "\"You fight sharper every mile we travel. Just give a shout when you want me to bash through a line.\"";
            }
            if (compId == HarborCompanions.Luna)
            {
                if (night) return bondTier >= 2
                    ? "\"There's no roof blocking the zenith out here. Thank you for bringing me beyond the loft walls.\""
                    : "\"The constellations drift slower out in the open air. Give me a minute to ink these bearings.\"";
                return (visitIndex & 1) == 0
                    ? "\"A pinch of river herbs in hot water clears the mind faster than any ink-stained textbook.\""
                    : "\"Walking the actual roads beats guessing from a brass globe—even when the slimes get underfoot.\"";
            }
            if (night) return bondTier >= 2
                ? "\"Here—wrap your hands around a warm mug. You look after everyone else all day; let me look after you tonight.\""
                : "\"The firelight reminds me of the clinic hearth after a long rain. We're safe here for a while.\"";
            return (visitIndex & 1) == 0
                ? "\"I sorted our bandages and pressed fresh river mint into the satchels. Say the word if a scrape stings.\""
                : "\"Walking with friends makes even the mossy ruins feel gentler. Shall we brew something warm?\"";
        }

        public readonly struct CampScene
        {
            public readonly string title, subtitle, art, requirement;
            public readonly int requiredCompMask, minBond, bondReward, leadCompanion;
            public readonly bool nightHint;
            public readonly string[] lines;

            public CampScene(
                string title, string subtitle, string art, string requirement,
                int requiredCompMask, int minBond, int bondReward, int leadCompanion,
                bool nightHint, string[] lines)
            {
                this.title = title;
                this.subtitle = subtitle;
                this.art = art;
                this.requirement = requirement;
                this.requiredCompMask = requiredCompMask;
                this.minBond = minBond;
                this.bondReward = bondReward;
                this.leadCompanion = leadCompanion;
                this.nightHint = nightHint;
                this.lines = lines;
            }
        }

        public static readonly CampScene[] Scenes = {
            new CampScene(
                "Night Watch by the Fire", "Kael   /   Fireside Story", "RecruitKael",
                "Recruit Kael", 1 << HarborCompanions.Kael, 0, 8, HarborCompanions.Kael, true,
                new[] {
                    "Sparks spiral upward as Kael balances an iron skewer over the embers, humming an Eastwatch rowing chant.",
                    "\"You know why ferrymen always carry an extra lantern? Not for the rocks—so folks on the far shore know somebody's coming.\"",
                    "He grins and passes you the warmest skewer. \"Stick with me, partner. Whatever's waiting past the next bend, we'll meet it shoulder to shoulder.\""
                }),
            new CampScene(
                "Charting by Emberlight", "Luna   /   Starlight Sketch", "RecruitLuna",
                "Recruit Luna (Bond 20+ or Night)", 1 << HarborCompanions.Luna, 20, 8, HarborCompanions.Luna, true,
                new[] {
                    "Luna draws a constellation right into the white ash beside the fire using a charred birch twig, marking Cinderport's lighthouse with a pebble.",
                    "\"In Star House, every island is just ink on parchment. Out here, you can smell the salt and hear the grass.\"",
                    "She glances up with a quiet smile. \"I added a new star to the margin of my notebook tonight—right where we pitched this camp.\""
                }),
            new CampScene(
                "Steeping Mint After Rain", "Aria   /   Clinic Tea", "RecruitAria",
                "Recruit Aria (Bond 20+)", 1 << HarborCompanions.Aria, 20, 8, HarborCompanions.Aria, false,
                new[] {
                    "Aria sets a small tin kettle among the glowing coals and drops in crushed river mint. A cool, sweet fragrance drifts across camp.",
                    "\"People think healing is only bandages and spells. Half of it is just remembering to stop, breathe, and share something warm.\"",
                    "She rings her brass bell softly against the rim of her cup. \"Here's to clean roads and unbroken boots.\""
                }),
            new CampScene(
                "Oar and Astrolabe", "Kael & Luna   /   Camp Banter", "Sundown",
                "Recruit both Kael & Luna", (1 << HarborCompanions.Kael) | (1 << HarborCompanions.Luna), 0, 8, HarborCompanions.Kael, true,
                new[] {
                    "Kael points toward the dark horizon. \"I'm telling you, Luna—you feel a reef in the pull of the rudder ten minutes before any chart spots it!\"",
                    "Luna flips open her ledger without missing a beat. \"And yet my chart didn't scrape half the paint off Pier Two last Tuesday, did it?\"",
                    "Both of them burst out laughing as sparks crackle between them. \"Alright, truce—you read the sky, I'll steer the oars!\""
                }),
            new CampScene(
                "Shield Before Knuckles", "Kael & Aria   /   Camp Banter", "Woodland",
                "Recruit both Kael & Aria", (1 << HarborCompanions.Kael) | (1 << HarborCompanions.Aria), 0, 8, HarborCompanions.Aria, false,
                new[] {
                    "Aria catches Kael rubbing beeswax onto his round shield while a fresh scratch still crosses his thumb. She gently confiscates the rag.",
                    "\"Honestly, Kael—you polish cedar planks before wrapping your own hand! Hold still for thirty seconds.\"",
                    "Kael sheepishly holds out his palm while Aria ties a neat linen wrap. \"Fine, fine... best healer on the coast, I'll admit it.\""
                }),
            new CampScene(
                "Three Lanterns, One Road", "Full Party   /   Campfire Toast", "Campfire",
                "Recruit Kael, Luna & Aria", 7, 30, 10, HarborCompanions.Luna, false,
                new[] {
                    "Firelight touches the treetops as Kael sets out toasted bread, Luna folds her star-maps, and Aria pours four steaming mugs of mint tea.",
                    "Kael raises his tin cup: \"To the traveler who hauled us off the piers and out onto the road!\"",
                    "Luna taps her cup against Aria's silver rim. \"Four lanterns burn brighter than one. Wherever the road leads next, we walk it together.\""
                })
        };

        public static bool SceneUnlocked(HarborProgress p, int sceneId)
        {
            if (p == null || (uint)sceneId >= SceneCount) return false;
            var s = Scenes[sceneId];
            if (p.CampEventSeen(sceneId)) return true;
            if ((p.companions & s.requiredCompMask) != s.requiredCompMask) return false;
            if (s.minBond <= 0) return true;
            if (sceneId == 1 && p.IsNight) return true;
            if (s.requiredCompMask == 7)
            {
                int avg = (p.kaelBond + p.lunaBond + p.ariaBond) / 3;
                return avg >= s.minBond || p.campRelics != 0;
            }
            return p.CompanionBond(s.leadCompanion) >= s.minBond;
        }
    }
}
