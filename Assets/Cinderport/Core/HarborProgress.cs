using System;

namespace Cinderport
{
    // Zero is deliberately inactive on older saves and in Free roam. Append only.
    public enum OpeningLesson { None, Walk, Strike, Ember, Roll, Guard, Drink, GuidedCounter, Counter, Leave, Finished }

    // Stable, explicit quest stages keep dialogue, gate access and rewards in sync.
    [Serializable]
    public sealed partial class HarborProgress
    {
        // An independent optional encounter. Old saves have no flag and can play it.
        // Companions cannot parry for the hero, so the duel has a fixed health pool.
        public const int KnightHealth=1000;
        public static int KnightCounterDamage(int damage) => damage<=0 ? 0 : 18+Math.Min(9,damage);
        public bool knightFreed;
        public bool FreeKnight()
        {
            if (knightFreed) return false;
            knightFreed = true;
            AddDust(5);
            return true;
        }

        public const int Commission = 0, Kiln = 1, Shrine = 2, Collect = 3, Complete = 4, Inland = 5, Legend = 6;
        public const int MaxRank = 3;
        public const int MaxVitalityRelics = 3, MaxStaminaRelics = 2;
        public const int InlandBossCount = 5;
        // Chapter 1 progression caps leave room for Chapters 2-8 without breaking older high-level saves.
        public const int Chapter1LevelCap = 15, Chapter1StatCap = 3, Chapter1RefineCap = HarborArmory.ChapterOneMax;
        public int Chapter => 1;
        public int LevelCap => Chapter1LevelCap;
        public int StatCap => Chapter1StatCap;
        public int RefineCap => !journey || stage >= Legend ? Chapter1RefineCap :
            stage < Shrine ? 2 : stage < Collect ? 3 : InlandCount < 3 ? 4 : Chapter1RefineCap;
        // Only new campaigns start as apprentices. Existing saves keep their collection.
        public bool apprentice;
        // Zero keeps completed tutorials and older saves quiet.
        public int basicsStep;
        public OpeningLesson lesson;
        public bool openingSlimeCleared, firstCounterLanded;
        public bool ShowOpeningSlime => lesson == OpeningLesson.Leave && !openingSlimeCleared;
        bool CanEarnCounter => lesson == OpeningLesson.Leave || lesson == OpeningLesson.Finished;
        public bool LearningBasics => lesson != OpeningLesson.None && NeedsChart;

        // The optional slime may fall to a normal hit or be walked past. Keep
        // the reward available for a later enemy, independently of that fight.
        public const int FirstCounterGold = 5;
        public bool ClaimFirstCounter()
        {
            if (!CanEarnCounter || firstCounterLanded) return false;
            firstCounterLanded = true;
            return true;
        }

        // Ember uses Fireball's icon and slot. Nell's lesson upgrades the spell
        // in place without marking her story complete or changing old loadouts.
        public const int FireSkill = 3;
        public void BeginLessons()
        {
            lesson = OpeningLesson.Walk;
            basicsStep = 0;
            journey = apprentice = true;
            EquipSkill(0,FireSkill);
        }
        public bool InTraining => lesson >= OpeningLesson.Walk && lesson <= OpeningLesson.Leave;
        bool ValidLesson => (CanEarnCounter || !openingSlimeCleared && !firstCounterLanded) &&
            (lesson == OpeningLesson.None || journey && apprentice &&
            (lesson == OpeningLesson.Finished || InTraining && stage == Commission && !mended && basicsStep == 0 &&
             Skill(0) == FireSkill && Skill(1) == EmptySkill && Skill(2) == EmptySkill && HasEmber));
        static readonly int[] LegacySkillLevels = { 0, 4, 5, 6, 8, 3, 10, 7, 11 };
        public static readonly int[] WeaponLevels = { 1, 5, 0, 7, 9 };
        public const int HealingFavor = 1 << 4, ArcheryFavor = 1 << 5;
        public bool WeaponReady(int id, int level) => (uint)id < HarborArmory.WeaponCount &&
            (!apprentice || id >= WeaponLevels.Length || (id == 2 ? (favors & ArcheryFavor) != 0 : level >= WeaponLevels[id]));
        // Zero is a new, empty bar. Mixed bars use F for each unoccupied slot.
        public const int EmptySkill = 15;
        public int skillLoadout, legacySkills;
        public int Skill(int slot) => skillLoadout == 0 || (uint)slot>=3 ? EmptySkill : (skillLoadout >> (slot * 4)) & 15;
        public bool HasEmber => lesson != OpeningLesson.None && !LearnedSkill(FireSkill);
        public bool LearnedSkill(int id) => (uint)id < 9 &&
            ((legacySkills & 1<<id)!=0 || (id==0 ? (favors & HealingFavor)!=0 : TaleDone(LessonStart+id-1)));
        public bool KnowsSkill(int id, bool all=false) => (uint)id < 9 &&
            (all || id == FireSkill && lesson != OpeningLesson.None || LearnedSkill(id));

        // The selection stays on a cooling spell. Only unlearned or empty slots are skipped.
        public int FindSpellSlot(int start, bool all=false)
        {
            for (int i=0; i<3; i++)
            {
                int slot=(start+i)%3;
                if (KnowsSkill(Skill(slot),all)) return slot;
            }
            return -1;
        }

        // Capture only the skills the previous rules actually allowed at import.
        // Level and story gates are never evaluated again after migration.
        public bool ImportOldSkills(int level)
        {
            int old=skillLoadout==0 ? 0x210 : skillLoadout;
            if((uint)old>=4096) return false;
            int mask=0, slots=0xfff, seen=0;
            for(int id=0;id<9;id++)
                if((!apprentice || (id==0 ? (favors & HealingFavor)!=0 : level>=LegacySkillLevels[id])) &&
                   (!journey || id<7 || stage>=(id==7?Shrine:Collect))) mask|=1<<id;
            for(int i=0;i<3;i++)
            {
                int shift=i*4, id=(old>>shift)&15;
                if(id>8 || (id>=7 && i!=2) || (seen & 1<<id)!=0) return false;
                seen|=1<<id;
                if((mask & 1<<id)!=0) slots=(slots & ~(15<<shift)) | id<<shift;
            }
            legacySkills=mask;
            skillLoadout=slots==0xfff ? 0 : slots;
            return true;
        }

        public bool CanEquipSkill(int slot, int id, bool all=false)
        {
            if ((uint)slot>=3) return false;
            if (id==EmptySkill) return true;
            if (!KnowsSkill(id,all) || id>=7 && slot!=2) return false;
            // Don't swap a displaced ultimate into one of the two regular slots.
            return slot!=2 || Skill(2)==EmptySkill || Skill(2)<7 || (Skill(0)!=id && Skill(1)!=id);
        }

        public bool EquipSkill(int slot, int id, bool all=false)
        {
            if (!CanEquipSkill(slot,id,all)) return false;
            int old=Skill(slot), packed=0;
            for(int i=0;i<3;i++)
            {
                int next=i==slot ? id : id!=EmptySkill && Skill(i)==id ? old : Skill(i);
                if(next!=EmptySkill && next>=7 && i!=2) return false;
                packed|=next<<(4*i);
            }
            skillLoadout=packed==0xfff ? 0 : packed;
            return true;
        }

        bool ValidSkills
        {
            get
            {
                if((uint)skillLoadout>=4096 || (uint)legacySkills>=512) return false;
                int seen=0;
                for(int i=0;i<3;i++)
                {
                    int id=Skill(i);
                    if(id==EmptySkill) continue;
                    if(!KnowsSkill(id) || (id>=7 && i!=2) || (seen & 1<<id)!=0) return false;
                    seen|=1<<id;
                }
                return true;
            }
        }

        public int stage;
        public int forgeRank;
        // Extended story: five revitalized inland bosses & permanent shop relics.
        // Bit order: 0 Slime King, 1 Dread Magistrate (Ghost Court),
        // 2 Crystal Warden (Crystal Keep), 3 Briar Sovereign (Briar Keep), 4 Brood Weaver (Spider Den).
        public int inlandBosses;
        public int replies;
        public bool Replied(int id) => (uint)id < InlandBossCount && (replies & (1 << id)) != 0;
        public int ReplyCount => Count(replies);
        public int vitalityRelics, staminaRelics;

        // Existing saves and free exploration start outside the story prologue.
        // A bit belongs to a particular signal, resident or herald, never to an array index in a scene.
        public bool journey, mended, letter, chart, sawStorm, lens, trained, songReturned;
        public int signals, met, metTown, heralds, chests, districts, wish, favors;
        // Stable bits are independent of the 48-entry guest book. Both default
        // to zero when loading a save made before the companions arrived.
        public const int CompanionCount = 3;
        public int companions, following;

        // Lifetime XP keeps level and progress in sync across chapter cap changes.
        public int kaelXp, lunaXp, ariaXp, nextShare;
        public int PartySize => 1 + Count(following);
        // Sample once on arena entry. Resting companions don't affect the fight.
        public int BossHealth(int solo) => solo + (solo * (PartySize - 1) + 2) / 5;
        // Use the same single-hit ceiling for health-based encounters, rounded up to whole HP.
        public static int BossHitLimit(int maximum) => (maximum * 12 + 99) / 100;
        // Scale a hit once, before guard and armor. Zero-damage warnings stay harmless.
        public static int FieldImpact(int damage) => damage <= 0 ? damage : damage + 1;
        public static int BossImpact(int damage) => damage <= 0 ? damage : damage + Math.Min(3,damage);
        public static int HarborPhaseFloor(int maximum,int phase) =>
            phase==1 ? maximum*66/100 : phase==2 ? maximum*33/100 : 0;
        public int CompanionXp(int id) => id == 0 ? kaelXp : id == 1 ? lunaXp : id == 2 ? ariaXp : 0;
        public static int XpAtLevel(int level) => (level - 1) * (24 + 3 * (level - 2));

        public int CompanionLevel(int id)
        {
            if (Guest(id)) return 1;
            return Recruited(id) ? LevelFromXp(CompanionXp(id)) : 0;
        }

        int LevelFromXp(int xp)
        {
            int level = 1;
            while (level < LevelCap && xp >= XpAtLevel(level + 1)) level++;
            return level;
        }

        // Missing HP keeps old saves at full health, including newly recruited allies.
        public int kaelWounds, lunaWounds, ariaWounds;
        int Wounds(int id) => Guest(id) ? guestWounds : id == 0 ? kaelWounds : id == 1 ? lunaWounds : ariaWounds;
        public int CompanionMaxHp(int id) => !Recruited(id) && !Guest(id) ? 0 :
            (id == 0 ? 18 : id == 1 ? 12 : 14) + 2 * CompanionLevel(id);
        public int CompanionHp(int id) => Recruited(id) || Guest(id) ? CompanionMaxHp(id) - Wounds(id) : 0;
        public int CompanionDefense(int id) => !Recruited(id) && !Guest(id) ? 0 :
            (id == 0 ? 20 : id == 1 ? 5 : 10) + CompanionLevel(id) - 1;
        public bool FightingFit(int id) => (Following(id) || Guest(id)) && CompanionHp(id) > 0;

        void SetWounds(int id, int value)
        {
            if (Guest(id)) guestWounds = value;
            else if (id == 0) kaelWounds = value;
            else if (id == 1) lunaWounds = value;
            else ariaWounds = value;
        }

        public int HurtCompanion(int id, int raw)
        {
            if (raw <= 0 || !FightingFit(id)) return 0;
            int lost = Math.Min(CompanionHp(id), Math.Max(1, (int)(((long)raw * (100 - CompanionDefense(id)) + 50) / 100)));
            SetWounds(id, Wounds(id) + lost);
            return lost;
        }

        public int HealCompanion(int id, int amount)
        {
            if ((!Recruited(id) && !Guest(id)) || amount <= 0) return 0;
            int restored = Math.Min(amount, Wounds(id));
            SetWounds(id, Wounds(id) - restored);
            return restored;
        }

        public bool RestParty(bool full = true)
        {
            int healed = 0;
            for (int i = 0; i < CompanionCount; i++)
                healed += HealCompanion(i, CompanionMaxHp(i) / (full ? 1 : 2));
            return healed > 0;
        }

        bool ValidPartyXp()
        {
            if ((uint)nextShare > CompanionCount) return false;
            for (int id = 0; id < CompanionCount; id++)
                if ((uint)Wounds(id) > CompanionMaxHp(id) || CompanionXp(id) < 0 || (!Recruited(id) && CompanionXp(id) != 0)) return false;
            return true;
        }

        // Rotate indivisible points among the current party, including the hero.
        public int ShareCombatXp(HeroGrowth hero, int amount)
        {
            if (amount <= 0) return 0;
            if(wornKeepsake==4) amount+=Math.Min(amount/5,int.MaxValue-amount);
            int size = PartySize, share = amount / size, remainder = amount % size;
            int start = nextShare % size, index = 0;
            int Portion(int slot) => share + ((slot + size - start) % size < remainder ? 1 : 0);
            if (remainder > 0) nextShare = (start + remainder) % size;
            int earned = hero.Earn(Portion(0));
            for (int id = 0; id < CompanionCount; id++)
            {
                if (!Following(id)) continue;
                bool down = CompanionHp(id) == 0;
                int xp = CompanionXp(id);
                xp += Math.Min(int.MaxValue - xp, Portion(++index));
                if (id == 0) kaelXp = xp;
                else if (id == 1) lunaXp = xp;
                else ariaXp = xp;
                if (down) SetWounds(id, CompanionMaxHp(id));
            }
            return earned;
        }

        // Two bits per fixed skill, in roster order. Old saves start at rank one.
        public int companionTraining;
        public int CompanionRank(int id, int skill) => (Recruited(id) || Guest(id)) && (uint)skill < 3
            ? 1 + ((companionTraining >> (2 * (id * 3 + skill))) & 3) : 0;
        internal int SkillPower(int key, int rank)
        {
            int id=key/3, level=CompanionLevel(id);
            int bonus=(WonDepth(id)?1:0)+(HasCompanionRelic(id)?1:0);
            if(key==6) return HarborCompanions.AriaHealAmount(level)+rank-1+bonus;
            int basis=key==1 || key==4 ? 1 : HarborCompanions.AttackDamage(id,level);
            return basis+rank-1+bonus+CampMealAttackBonus;
        }
        internal float BellMana(int key,int rank) => HarborCompanions.AriaManaRestore(CompanionLevel(2))
            + (HasCompanionRelic(2)?4:0) + (key==7 ? 2*(rank-1+(WonDepth(2)?1:0)) : 0);

        public int PassiveRank(int id) => !Guest(id) && FightingFit(id) ? CompanionRank(id, 2) : 0;
        public bool ActiveRelic(int id) => FightingFit(id) && HasCompanionRelic(id);
        public float ExtraManaRegen => .5f * PassiveRank(HarborCompanions.Luna) + CampMealManaRegen +
            (ActiveRelic(HarborCompanions.Luna) ? .8f : 0) + (wornKeepsake==2 ? 2 : 0);
        public float ExtraEnergyRegen => 2 * PassiveRank(HarborCompanions.Kael) + CampMealStaminaRegen +
            (ActiveRelic(HarborCompanions.Kael) ? 3 : 0) + (wornKeepsake==3 ? 8 : 0);

        bool ValidTraining()
        {
            if ((uint)companionTraining >= 1 << 18) return false;
            for (int i = 0; i < CompanionCount; i++)
            {
                if (!Recruited(i) && ((companionTraining >> (6 * i)) & 63) != 0) return false;
                for (int j = 0; j < 3; j++)
                    if (CompanionRank(i, j) > 3) return false;
            }
            return true;
        }

        public int skillDust;
        public void AddDust(int amount)
        {
            if (amount > 0) skillDust += Math.Min(amount, int.MaxValue - skillDust);
        }
        public static int DustCost(int rank) => rank == 1 ? 4 : rank == 2 ? 10 : 0;
        public static int TrainingCost(int rank) => rank == 1 ? 12 : rank == 2 ? 30 : 0;

        public bool Train(int id, int skill, int expectedRank, Func<int, bool> spend)
        {
            int cost = TrainingCost(expectedRank);
            int dust = DustCost(expectedRank);
            if (!Recruited(id) || cost == 0 || skillDust < dust || CompanionRank(id, skill) != expectedRank || !spend(cost)) return false;
            skillDust -= dust;
            companionTraining += 1 << (2 * (id * 3 + skill));
            return true;
        }

        public int RecruitedCount => Count(companions);
        public bool Recruited(int id) => (uint)id < CompanionCount && (companions & (1 << id)) != 0;
        public bool Following(int id) => Recruited(id) && (following & (1 << id)) != 0;
        internal bool AddCompanion(int id)
        {
            if ((uint)id >= CompanionCount || Recruited(id)) return false;
            companions |= 1 << id;
            following |= 1 << id;
            return true;
        }
        public void SetFollowing(int id, bool active)
        {
            if (!Recruited(id)) return;
            if (active) following |= 1 << id;
            else following &= ~(1 << id);
        }

        // Older saves already mark looted chests. Keep their empty boxes until
        // someone breaks them, without ever paying the contents a second time.
        public int brokenChests;
        // Original keep bosses respawn on a timer, so their permanent stat buffs
        // are claimed once per save rather than stacking without limit.
        public int bossBuffs;
        public const int BossBuffCount = 2;
        public bool BossBuffClaimed(int id) => (uint)id < BossBuffCount && (bossBuffs & (1 << id)) != 0;
        public bool ClaimBossBuff(int id)
        {
            if ((uint)id >= BossBuffCount || BossBuffClaimed(id)) return false;
            bossBuffs |= 1 << id;
            return true;
        }
        // Each map owns two adjacent bits, in the order of the scene markers.
        public const int WishLightCount = 20, WishDust = 2, WishGold = 5;
        public int wishLights;
        public int LightsRead => Count(wishLights);
        public bool HasReadLight(int id) => (uint)id < WishLightCount && (wishLights & (1 << id)) != 0;
        public bool WishComplete(int pair) => (uint)pair<WishLightCount/2 && (wishLights >> (pair*2) & 3)==3;
        // Three roadside encounters and three hidden rooms. Existing saves start with no claims.
        public int discoveries;
        public bool Discovered(int id) => (uint)id<6 && (discoveries & 1<<id)!=0;
        public bool ClaimDiscovery(int id)
        {
            if((uint)id>=6 || Discovered(id)) return false;
            discoveries |= 1<<id;
            return true;
        }
        // The first discovery earns a map clue. Either half can be found first.
        public int MissingLight(int first)
        {
            if ((uint)first>=WishLightCount || (first&1)!=0) return -1;
            bool wish=HasReadLight(first), reply=HasReadLight(first+1);
            return wish==reply ? -1 : wish ? first+1 : first;
        }
        public bool TryReadLight(int id, out bool paired)
        {
            paired = false;
            if ((uint)id >= WishLightCount || HasReadLight(id)) return false;
            wishLights |= 1 << id;
            paired = HasReadLight(id ^ 1);
            if (paired) AddDust(WishDust);
            return true;
        }

        public const int ChestCount = 8;
        public int Salvaged => Count(chests);
        public bool ChestOpened(int id) => (uint)id < ChestCount && (chests & (1 << id)) != 0;
        public bool ChestBroken(int id) => (uint)id < ChestCount && (brokenChests & (1 << id)) != 0;

        public bool TryOpenChest(int id, bool smash, out bool reward)
        {
            reward = false;
            if ((uint)id >= ChestCount || ChestBroken(id)) return false;
            reward = !ChestOpened(id);
            if (!reward && !smash) return false;
            chests |= 1 << id;
            if (smash) brokenChests |= 1 << id;
            return true;
        }

        public bool passportReward;
        public const int DistrictCount = 11;
        public bool Visited(int id) => (uint)id < DistrictCount && (districts & (1<<id)) != 0;
        public int VisitedCount => Count(districts);
        public bool Discover(int id)
        {
            if ((uint)id>=DistrictCount || Visited(id)) return false;
            districts |= 1<<id;
            return true;
        }
        public const int Linn = 0, Orin = 1, Nessa = 2, Niko = 9, Fen = 11, Grete = 16;
        public const int Finch = 17, Doran = 44;
        public const int FolkCount = 48;
        public bool CanStamp => !passportReward && VisitedCount==DistrictCount;
        public bool TryStamp()
        {
            if(!CanStamp) return false;
            passportReward=true;
            return true;
        }
        public bool FoldWish(int choice)
        {
            if (wish!=0 || choice<1 || choice>3) return false;
            wish=choice;
            return true;
        }
        public int Spare(SupplyPack bag,int kind)
        {
            int reserve=kind==2 ? (NeedsChart ? 2 : 0) :
                NeedsSupplies ? (kind==0 ? 2 : kind==1 ? 1 : 0) : 0;
            return Math.Max(0,bag.Count(kind)-reserve);
        }
        const int OldRoster=24;
        const int Choir = (1 << 7) | (1 << 8) | (1 << 10) | (1 << 18);

        public HarborProgress Copy()
        {
            var copy = (HarborProgress)MemberwiseClone();
            copy.EndGuest();
            return copy;
        }
        public bool NeedsSupplies => journey && !mended;
        public bool NeedsLetter => journey && !letter;
        public bool NeedsChart => journey && !chart;
        public bool NeedsPip => journey && chart && !sawStorm;
        public bool NeedsLens => journey && stage == Shrine && !lens;
        public bool Met(int id) => (uint)id < FolkCount && ((id < OldRoster ? met : metTown) & (1 << (id%OldRoster))) != 0;
        public int People => Count(met)+Count(metTown);
        public int Verses => Count(met & Choir);
        public bool CanReturnSong => Verses == 4 && !songReturned;
        public static bool CarriesVerse(int id) => (uint)id < OldRoster && (Choir & (1 << id)) != 0;

        static int Count(int bits)
        {
            int n = 0;
            while (bits > 0) { bits &= bits - 1; n++; }
            return n;
        }

        // Material costs are paid only when the final dialogue choice is confirmed.
        public void Meet(int id, SupplyPack bag)
        {
            if ((uint)id >= FolkCount) return;
            int mail = HarborMail.Pending(this, id);
            if (mail >= 0) replies |= 1 << mail;
            if (id < OldRoster) met |= 1 << id;
            else metTown |= 1 << (id-OldRoster);
            if (id == Orin && NeedsSupplies && bag.wood >= 2 && bag.herbs >= 1)
            {
                bag.wood -= 2;
                bag.herbs--;
                bag.Add(3, 1);
                mended = true;
            }
            if (id == Linn && !NeedsSupplies) letter = true;
            if (id == Nessa && NeedsChart && letter && bag.ore >= 2)
            {
                bag.ore -= 2;
                chart = true;
            }
            if (id == Fen && stage >= Shrine) lens = true;
        }

        public int SignalMask(int shore) => (signals >> (shore * 2)) & 3;
        public bool Light(int shore, int relay)
        {
            if (!CanEnter(shore) || (uint)relay >= 2 || SignalMask(shore) != ((1 << relay) - 1))
                return false;
            signals |= 1 << (shore * 2 + relay);
            return true;
        }

        public bool HeraldCleared(int id) => (uint)id < 4 && (heralds & (1 << id)) != 0;
        public bool ClearHerald(int id)
        {
            if ((uint)id >= 4 || HeraldCleared(id)) return false;
            heralds |= 1 << id;
            return true;
        }

        public bool InlandCleared(int id) => (uint)id < InlandBossCount && (inlandBosses & (1 << id)) != 0;
        public int InlandCount => Count(inlandBosses);
        public bool AllInlandCleared => InlandCount >= InlandBossCount;
        public bool RecordInlandBoss(int id)
        {
            if ((uint)id >= InlandBossCount || InlandCleared(id)) return false;
            int before=LetterReadyMask;
            inlandBosses |= 1 << id;
            unreadLetters |= LetterReadyMask & ~before;
            return true;
        }
        public int VitalityPrice => 35 + vitalityRelics * 15;
        public int StaminaPrice => 40 + staminaRelics * 20;
        public bool TryBuyVitality(int gold, out int cost)
        {
            cost = 0;
            if (vitalityRelics >= MaxVitalityRelics || gold < VitalityPrice) return false;
            cost = VitalityPrice;
            vitalityRelics++;
            return true;
        }
        public bool TryBuyStamina(int gold, out int cost)
        {
            cost = 0;
            if (staminaRelics >= MaxStaminaRelics || gold < StaminaPrice) return false;
            cost = StaminaPrice;
            staminaRelics++;
            return true;
        }

        public int Price => 10 + forgeRank * 10;
        public int AttackBonus => (wornKeepsake==1 ? 2 : 0) + forgeRank + (stage >= Complete ? 1 : 0) + (stage >= Legend ? 2 : 0);
        public bool CanEnter(int index) =>
            (index == 0 || index == 1) && (stage == index + Kiln || stage >= Complete) &&
            !(index == 1 && NeedsLens);

        // Optional harbor encounters. Missing fields in earlier chapter saves start at zero.
        public int coastSites, coastWins, searchWins;
        public int SeaVictories => Count(coastWins);
        public int SearchVictories => Count(searchWins);
        public bool CoastWon(int zone) => (uint)zone<3 && (coastWins & 1<<zone)!=0;
        public int CoastCount(int zone) => (uint)zone<3 ? Count((coastSites>>(zone*3))&7) : 0;
        public bool CoastSite(int zone,int site) => (uint)zone<3 && (uint)site<3 && (coastSites & 1<<(3*zone+site))!=0;
        public bool ClaimCoast(int zone,int site)
        {
            if((uint)zone>=3 || (uint)site>=3 || CoastSite(zone,site)) return false;
            coastSites|=1<<(3*zone+site);
            return true;
        }
        public bool WinCoast(int zone)
        {
            if(CoastCount(zone)!=3 || CoastWon(zone)) return false;
            coastWins|=1<<zone;
            return true;
        }
        public int oceanFinds, rescueFlags, revelFlags, revelTokens, supperFlags;
        public bool briarRouteOpen;
        public bool BriarShortcut => briarRouteOpen || InlandCleared(3);
        public bool SupperDue => InlandCount>=3;
        // Older saves only recorded the puzzle and its toggled lights.
        public const int LowglassVisit = 1 << 13;
        public bool FoundLowglass => (revelFlags & (LowglassVisit | 1 | (31 << 2))) != 0;
        public int ShipClues => Count(supperFlags & 7);
        public int CoastalSecrets => Count(oceanFinds & 15);
        public bool SupperSolved => (supperFlags&8)!=0;
        public bool ValidHarborEvents => (uint)searchWins<8 && (uint)coastSites<512 && (uint)coastWins<8 &&
            (!CoastWon(0)||CoastCount(0)==3) && (!CoastWon(1)||CoastCount(1)==3) && (!CoastWon(2)||CoastCount(2)==3) && (uint)oceanFinds<256 && (uint)rescueFlags<256 &&
            (uint)revelFlags<65536 && (uint)revelTokens<=9999 && (uint)supperFlags<16 &&
            (!SupperSolved || (supperFlags&7)==7);

        public bool Valid => ValidLesson && ValidWatch && ValidHarborEvents && ValidFrontier && ValidCrossroads && ValidDepths && ValidInvitations && ValidExpeditions && RebirthValid && ValidCalendar && ValidCamp && (uint)basicsStep <= 4 && skillDust >= 0 && ValidSkills && ValidTraining() && ValidPartyXp() && stage >= Commission && stage <= Legend &&
                             forgeRank >= 0 && forgeRank <= MaxRank &&
                             vitalityRelics >= 0 && vitalityRelics <= MaxVitalityRelics &&
                             staminaRelics >= 0 && staminaRelics <= MaxStaminaRelics &&
                             (uint)inlandBosses < (1 << InlandBossCount) &&
                             (replies & ~inlandBosses) == 0 && (replies == 0 || journey && stage >= Inland) &&
                             (stage < Legend || AllInlandCleared) &&
                             (uint)signals <= 15 &&
                             SignalMask(0) != 2 && SignalMask(1) != 2 && (uint)heralds <= 15 &&
                             (uint)wishLights < (1 << WishLightCount) &&
                             (uint)discoveries < 64 &&
                             (uint)chests < (1 << ChestCount) && (brokenChests & ~chests) == 0 &&
                             (uint)bossBuffs < (1 << BossBuffCount) &&
                             (uint)companions < (1 << CompanionCount) && (following & ~companions) == 0 &&
                             (uint)met < (1 << OldRoster) && (uint)metTown < (1 << OldRoster) &&
                             (uint)districts < (1<<DistrictCount) && (uint)wish <= 3 && (uint)favors < 64 &&
                             (!passportReward || VisitedCount == DistrictCount) &&
                             (!journey || (!letter || mended) &&
                             (!chart || letter) && (!sawStorm || chart) && (stage == Commission || sawStorm) && (stage < Collect || lens));

        public int TalkToCaptain()
        {
            if (stage == Commission && !NeedsChart && !NeedsPip) { stage = Kiln; return 10; }
            if (stage == Collect) { stage = Complete; return 30; }
            if (stage == Complete) { int before=LetterReadyMask; stage = Inland; unreadLetters |= LetterReadyMask & ~before; return 15; }
            if (WatchOffer) { watchCalled=true; return 0; }
            if (stage == Inland && AllInlandCleared && (!journey || bellmawFreed)) { stage = Legend; return 60; }
            return 0;
        }

        public int Defeat(int index)
        {
            if (!CanEnter(index) || stage >= Complete) return 0;
            int before=LetterReadyMask;
            stage++;
            unreadLetters |= LetterReadyMask & ~before;
            return index == 0 ? 20 : 30;
        }

        public bool TryForge(int gold, out int cost)
        {
            cost = 0;
            if (forgeRank >= MaxRank || gold < Price) return false;
            cost = Price;
            forgeRank++;
            return true;
        }
    }
}
