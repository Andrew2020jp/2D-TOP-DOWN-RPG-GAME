using Cinderport;
using System;
using Stat=Cinderport.HeroGrowth.Stat;
class Checks
{
    static int checks;
    static void Assert(bool result, [System.Runtime.CompilerServices.CallerLineNumber] int line=0)
    {
        checks++;
        if(!result) throw new Exception("failed check "+checks+" at line "+line);
    }
    static void Beginning()
    {
        const int fire=HarborProgress.FireSkill;
        var old = new HarborProgress { journey=true, apprentice=true, basicsStep=3 };
        Assert(old.Valid && !old.InTraining && !old.HasEmber && !old.KnowsSkill(fire));
        var p = new HarborProgress();
        p.BeginLessons();
        Assert(p.Valid && p.InTraining && p.journey && p.apprentice && p.basicsStep==0);
        Assert(p.lesson==OpeningLesson.Walk && p.Skill(0)==fire && p.FindSpellSlot(1)==0);
        Assert(p.Skill(1)==HarborProgress.EmptySkill && p.Skill(2)==HarborProgress.EmptySkill);
        for (int i=0; i<9; i++) Assert(p.KnowsSkill(i)==(i==fire) && !p.LearnedSkill(i));
        for (var step=OpeningLesson.Walk;step<=OpeningLesson.Leave;step++)
        {
            p.lesson=step;
            var save=p.Copy();
            Assert(save.InTraining && save.Valid && save.lesson==step && save.HasEmber);
            Assert(save.TalkToCaptain()==0 && !save.AllInlandCleared);
            save.skillLoadout=0;
            Assert(!save.Valid);
            save=p.Copy();
            save.mended=true;
            Assert(!save.Valid);
        }
        p.lesson=(OpeningLesson)255;
        Assert(!p.Valid);
        p.lesson=OpeningLesson.Finished;
        Assert(p.Valid && !p.InTraining && p.HasEmber && p.NeedsSupplies);
        Assert(p.EquipSkill(1,fire) && p.Skill(0)==HarborProgress.EmptySkill && p.Valid);
        int bakery=HarborProgress.LessonStart+fire-1;
        Assert(p.Track(bakery));
        for(int i=0;i<HarborProgress.TaleLength(bakery);i++)
        {
            Assert(p.HasEmber && !p.LearnedSkill(fire) && !p.TaleDone(bakery));
            Assert(p.AdvanceTale(bakery,i));
        }
        p=p.Copy();
        Assert(p.Valid && p.LearnedSkill(fire) && p.KnowsSkill(fire) && !p.HasEmber && p.Skill(1)==fire);
        Assert(!p.InTraining && p.TalesFinished==1 && !p.KnowsSkill(0));
        Assert(old.Valid && old.basicsStep==3 && old.lesson==OpeningLesson.None);
    }

    static void FirstFieldCounter()
    {
        var old = new HarborProgress { journey=true, apprentice=true };
        Assert(old.Valid && !old.ShowOpeningSlime && !old.LearningBasics && !old.ClaimFirstCounter());
        var p = new HarborProgress();
        p.BeginLessons();
        for (var step=OpeningLesson.Walk; step<OpeningLesson.Leave; step++)
        {
            p.lesson=step;
            Assert(p.LearningBasics && !p.ShowOpeningSlime && !p.ClaimFirstCounter());
            var invalid = p.Copy();
            invalid.firstCounterLanded=true;
            Assert(!invalid.Valid);
            invalid=p.Copy();
            invalid.openingSlimeCleared=true;
            Assert(!invalid.Valid);
        }
        p.lesson=OpeningLesson.Leave;
        Assert(p.ShowOpeningSlime && p.LearningBasics && p.Valid);
        var battle=p.Copy();
        battle.openingSlimeCleared=true;
        Assert(!battle.Copy().ShowOpeningSlime && !battle.firstCounterLanded && battle.Valid);
        Assert(battle.ClaimFirstCounter() && HarborProgress.FirstCounterGold==5);
        Assert(!battle.ClaimFirstCounter() && !battle.Copy().ClaimFirstCounter() && battle.Valid);

        battle.lesson=OpeningLesson.Finished;
        Assert(battle.Valid && !battle.ShowOpeningSlime && !battle.ClaimFirstCounter());
        // Walking out through the gate preserves the bonus for a later enemy.
        p.lesson=OpeningLesson.Finished;
        Assert(p.Valid && !p.ShowOpeningSlime && !p.firstCounterLanded);
        var bag=new SupplyPack { wood=2, herbs=1, ore=2 };
        p.Meet(HarborProgress.Orin,bag);
        Assert(!p.ShowOpeningSlime && p.NeedsLetter && !p.openingSlimeCleared);
        p.Meet(HarborProgress.Linn,bag);
        Assert(p.LearningBasics && p.NeedsChart && p.Valid);
        for (int id=0; id<9; id++) Assert(p.KnowsSkill(id)==(id==HarborProgress.FireSkill));
        p.Meet(HarborProgress.Nessa,bag);
        Assert(!p.LearningBasics && !p.ShowOpeningSlime && !p.firstCounterLanded && p.Valid);
        bag.herbs=2;
        Assert(HarborErrand.For(4).Deliver(p,bag) && p.KnowsSkill(0) && p.HasEmber);
        Assert(p.Skill(0)==HarborProgress.FireSkill && p.Skill(1)==HarborProgress.EmptySkill);
        Assert(p.ClaimFirstCounter() && !p.Copy().ClaimFirstCounter() && p.Valid);
    }

    static void Main()
    {
        Beginning();
        FirstFieldCounter();
        WatchShore();
        var events=new HarborProgress();
        Assert(events.Valid && !events.SupperDue);
        Assert(!events.BriarShortcut);
        var briarRoute = events.Copy();
        briarRoute.briarRouteOpen = true;
        Assert(briarRoute.Valid && briarRoute.Copy().BriarShortcut);
        briarRoute.briarRouteOpen = false;
        Assert(briarRoute.RecordInlandBoss(3) && briarRoute.BriarShortcut);
        Assert(!events.FoundLowglass && events.ShipClues==0 && events.CoastalSecrets==0);
        foreach(int flag in new[]{1,4,HarborProgress.LowglassVisit})
        {
            events.revelFlags=flag;
            Assert(events.Valid && events.Copy().FoundLowglass);
        }
        events.revelFlags=2 | (1<<7) | (1<<12);
        Assert(!events.FoundLowglass);
        events.inlandBosses=11;
        Assert(events.SupperDue);
        events.supperFlags=8;
        Assert(!events.Valid);
        events.supperFlags=15;
        events.oceanFinds=15;
        Assert(events.ShipClues==3 && events.CoastalSecrets==4);
        events.rescueFlags=3;
        events.revelFlags=3;
        events.revelTokens=9999;
        Assert(events.Valid && events.Copy().SupperSolved && events.Copy().revelTokens==9999);
        events.revelTokens=-1;
        Assert(!events.Valid);
        events.revelTokens=10000;
        Assert(!events.Valid);
        Recruitment();
        Depths();
        Trails();
        // Five first gathers give 20 XP plus 8 for the ferry. Waiting for
        // wood or ore to regrow must also unlock the first lesson.
        foreach(int initial in new[]{20,24,28,32,40})
        {
            var student=new HeroGrowth {experience=initial};
            int reward=student.RepairCompass();
            Assert(reward==Math.Max(12,40-initial) && student.Ready && student.Level==1);
            Assert(student.Train(Stat.Stamina) && student.Level==2 && !student.Ready);
        }
        var build=new HeroGrowth();
        Assert(build.Valid && build.Level==1 && !build.Ready && build.Price==40);
        Assert(HeroGrowth.GuardDrain(0)==0 && HeroGrowth.GuardDrain(1)==24);
        Assert(HeroGrowth.GuardDrain(HarborProgress.FieldImpact(1))==32);
        Assert(HeroGrowth.GuardDrain(HarborProgress.BossImpact(2))==48);
        Assert(HeroGrowth.GuardDrain(HarborProgress.BossImpact(3))==64 && HeroGrowth.GuardDrain(999)==64);
        Assert(HarborProgress.FieldImpact(0)==0 && HarborProgress.FieldImpact(1)==2);
        Assert(HarborProgress.FieldImpact(2)==3 && HarborProgress.FieldImpact(3)==4);
        Assert(HarborProgress.BossImpact(0)==0 && HarborProgress.BossImpact(1)==2);
        Assert(HarborProgress.BossImpact(2)==4 && HarborProgress.BossImpact(3)==6);
        int defenseCredit=0;
        Assert(build.Mitigate(HarborProgress.BossImpact(3),ref defenseCredit)==6);
        Assert(build.Mitigate(HarborProgress.BossImpact(2),ref defenseCredit)==4);
        Assert(!build.Train(Stat.Attack) && !build.Train((Stat)99) && !build.Train((Stat)(-1)));
        Assert(build.Earn(-4)==0 && build.experience==0);
        for(int tier=0;tier<HeroGrowth.RankLimit;tier++)
        for(int index=0;index<HeroGrowth.StatCount;index++)
        {
            var stat=(Stat)index;
            int price=build.Price, before=build.Level;
            Assert(build.Earn(price-1)==price-1 && !build.Train(stat));
            Assert(build.Earn(1)==1 && build.Ready);
            var saved=build.Copy();
            Assert(build.Train(stat)&&build.experience==0&&build.Level==before+1&&build.Rank(stat)==tier+1);
            Assert(saved.Rank(stat)==tier && saved.experience==price);
            Assert(build.Valid && !build.Train(stat));
            int total=0, reduced=0,credit=0;
            for(int hit=1;hit<=143;hit++)
            {
                int incoming=(hit*31)%8+1;
                int amount=build.Mitigate(incoming,ref credit);
                Assert(amount>=0 && amount<=incoming && credit>=0 && credit<100);
                total+=incoming;reduced+=incoming-amount;
            }
            Assert(reduced==total*build.GuardPercent/100);
        }
        Assert(build.Maxed && build.Level==37 && build.HealthBonus==12 && build.StaminaBonus==90 && build.AttackBonus==6);
        Assert(build.MaxMana==90 && build.Regen==6f && build.CooldownScale==.64f && build.GuardPercent==36);
        defenseCredit=0;
        int heavyHits=0;
        for (int i=0;i<5;i++) heavyHits+=build.Mitigate(HarborProgress.BossImpact(3),ref defenseCredit);
        Assert(heavyHits==20);
        Assert(build.Earn(200)==0 && !build.Train(Stat.Attack));
        var bad=build.Copy();
        bad.ranks[0]=-1;Assert(!bad.Valid);
        bad.ranks[0]=7;Assert(!bad.Valid);
        bad.ranks=null;Assert(!bad.Valid);
        bad.ranks=new int[5];Assert(!bad.Valid);
        var quest=new HarborProgress();
        Assert(!quest.CanEnter(-1) && !quest.CanEnter(0) && !quest.CanEnter(1));
        Assert(quest.Defeat(0)==0 && quest.TalkToCaptain()==10 && quest.TalkToCaptain()==0 && quest.stage==1);
        Assert(quest.Defeat(1)==0 && quest.Defeat(0)==20 && quest.Defeat(0)==0 && quest.CanEnter(1));
        Assert(quest.Defeat(1)==30 && quest.stage==3 && quest.TalkToCaptain()==30 && quest.stage==4);
        Assert(quest.Defeat(0)==0 && quest.Defeat(1)==0);
        // Extended story: stage 4 -> 5 (Inland charter) -> 5 inland bosses -> 6 (Legend).
        Assert(quest.TalkToCaptain()==15 && quest.stage==HarborProgress.Inland && quest.Valid);
        Assert(quest.TalkToCaptain()==0 && !quest.AllInlandCleared);
        for(int i=0; i<HarborProgress.InlandBossCount; i++)
        {
            Assert(!quest.InlandCleared(i) && quest.RecordInlandBoss(i) && quest.InlandCleared(i) && !quest.RecordInlandBoss(i));
            Assert(quest.InlandCount==i+1 && quest.Valid);
        }
        Assert(quest.AllInlandCleared && quest.TalkToCaptain()==60 && quest.stage==HarborProgress.Legend && quest.Valid);
        Assert(quest.TalkToCaptain()==0 && quest.Defeat(0)==0 && quest.Defeat(1)==0);
        for(int i=1; i<=3;i++){
            Assert(!quest.TryForge(i*10-1,out var cost)&&cost==0);
            Assert(quest.TryForge(i*10,out cost)&&cost==10*i);
        }
        Assert(quest.AttackBonus==6 && !quest.TryForge(999,out var unused));
        for(int npc=0;npc<4;npc++) for(int stage=0;stage<=HarborProgress.Legend;stage++){
            Assert(HarborLore.Objective(stage).Length <55);
            var pages=HarborLore.Talk(npc,stage);
            Assert(pages.Length>=1 && pages.Length<=3);
            foreach(string page in pages) Assert(page.Length<=105 && page.Length>0);
        }
        Journey();
        Supplies();
        ShopAndRelics();
        Chests();
        WishLights();
        BossBuffs();
        Districts();
        Armory();
        Mail();
        Aftermath();
        KnightCombos();
        MoonlightWave();
        SkillLoadout();
        Companions();
        ChapterCaps();
        WalkDirections();
        Console.WriteLine("PASS " + checks + " checks across movement, leveling, story, resources, districts, requests, mail, armory, aftermath, companions, caps and rewards.");
    }

    static void SkillLoadout()
    {
        var novice = new HarborProgress { journey=true, apprentice=true };
        var spells = new HarborProgress();
        Assert(spells.FindSpellSlot(0,true)==-1);
        Assert(spells.EquipSkill(2,7,true) && spells.FindSpellSlot(0,true)==2 && spells.FindSpellSlot(3,true)==2);
        Assert(spells.EquipSkill(0,3,true) && spells.FindSpellSlot(1,true)==2 && spells.FindSpellSlot(3,true)==0);
        Assert(spells.EquipSkill(1,1,true) && spells.FindSpellSlot(1,true)==1);
        Assert(spells.FindSpellSlot(0)==-1);
        spells.legacySkills=1<<1;
        Assert(spells.FindSpellSlot(2)==1 && spells.FindSpellSlot(0)==1);
        Assert(spells.EquipSkill(1,HarborProgress.EmptySkill) && spells.FindSpellSlot(1)==-1);
        foreach(var fresh in new[]{novice, new HarborProgress()})
        {
            for(int slot=0;slot<3;slot++) Assert(fresh.Skill(slot)==HarborProgress.EmptySkill);
            for(int id=0;id<9;id++)
                Assert(!fresh.KnowsSkill(id) && fresh.KnowsSkill(id,true) && !fresh.EquipSkill(2,id));
        }
        Assert(novice.Valid && novice.WeaponReady(0,1));
        for(int id=1;id<5;id++) Assert(!novice.WeaponReady(id,1) && novice.WeaponReady(id,9)==(id!=2));
        Assert(!novice.KnowsSkill(0) && !novice.WeaponReady(2,15));
        var supplies=new SupplyPack { wood=4, herbs=3, ore=3 };
        foreach(var job in HarborErrand.Field)
        {
            Assert(job.Deliver(novice,supplies) && !job.Deliver(novice,supplies));
            Assert(novice.Valid && novice.Copy().KnowsSkill(0));
        }
        Assert(novice.WeaponReady(2,1) && supplies.wood==2 && supplies.herbs==1 && supplies.ore==2);
        novice.stage=HarborProgress.Collect;
        Assert(!novice.KnowsSkill(7) && !novice.KnowsSkill(8));
        for(int id=8;id>=1;id--)
        {
            int tale=HarborProgress.LessonStart+id-1;
            Assert(novice.Track(tale));
            for(int step=0;step<HarborProgress.TaleLength(tale);step++)
            {
                Assert(!novice.KnowsSkill(id) && novice.AdvanceTale(tale,step));
                Assert(!novice.AdvanceTale(tale,step) && novice.Copy().ValidExpeditions);
            }
            Assert(!novice.Track(tale) && novice.Copy().KnowsSkill(id) && novice.skillLoadout==0);
        }
        var p=novice.Copy();
        Assert(p.EquipSkill(0,0) && p.EquipSkill(1,1) && p.EquipSkill(2,7));
        Assert(!p.EquipSkill(0,7) && !p.EquipSkill(2,0) && p.Skill(2)==7);
        Assert(p.EquipSkill(2,8) && p.EquipSkill(0,1) && p.Skill(1)==0);
        Assert(!p.EquipSkill(-1,0) && !p.EquipSkill(1,9));
        for(int i=0;i<3;i++) Assert(p.EquipSkill(i,HarborProgress.EmptySkill));
        Assert(p.skillLoadout==0);
        var partial=new HarborProgress();
        var available=partial.AvailableTales();
        Assert(available.Count==12 && available[0]==0 && available[11]==19 && !available.Contains(1));
        Assert(partial.Track(19) && partial.AdvanceTale(19,0));
        Assert(partial.Track(12) && partial.AdvanceTale(12,0) && partial.Copy().TaleStep(19)==1);
        available=partial.AvailableTales();
        Assert(available.Count==12 && available[0]==12 && available[1]==19 && available[2]==0);
        Assert(new System.Collections.Generic.HashSet<int>(available).Count==available.Count);
        Assert(!partial.AdvanceTale(19,1) && !partial.KnowsSkill(8) && !partial.KnowsSkill(1));
        Assert(partial.Track(19) && partial.AdvanceTale(19,1) && partial.AdvanceTale(19,2));
        for(int i=3;i<8;i++) Assert(partial.AdvanceTale(19,i,i==3));
        Assert(!partial.AvailableTales().Contains(19) && partial.AvailableTales()[0]==12);
        Assert(partial.Copy().SecondChoice(19) && !partial.SecondChoice(12));
        for(int i=0;i<4;i++)
        {
            var old=new HarborProgress{lessonSteps=i<<14,taleSteps=i};
            Assert(old.ImportShortTales() && old.Valid);
            Assert(old.TaleStep(19)==new[]{0,1,3,8}[i] && old.TaleStep(0)==new[]{0,1,3,5}[i]);
            Assert(old.KnowsSkill(8)==(i==3));
        }
        Assert(!new HarborProgress{lessonSteps=65536}.ImportShortTales());
        Assert(!new HarborProgress{taleSteps=6}.ValidExpeditions);
        Assert(partial.KnowsSkill(8) && !partial.KnowsSkill(1) && partial.TaleStep(12)==1);
        var former=new HarborProgress { journey=true, apprentice=true };
        Assert(former.ImportOldSkills(4) && former.Valid && former.Skill(1)==1 && former.KnowsSkill(5));
        Assert(former.Skill(0)==HarborProgress.EmptySkill && !former.KnowsSkill(2));
        Assert(!new HarborProgress{skillLoadout=0x211}.ImportOldSkills(4));
        Assert(!new HarborProgress{lessonSteps=9}.ValidExpeditions);
        var free = new HarborProgress { lessonSteps=0x88888888L, favors=HarborProgress.HealingFavor };
        for (int i=0;i<9;i++)
        for (int j=0;j<3;j++)
        {
            var test = free.Copy();
            bool allowed = i<7 || j==2;
            Assert(test.EquipSkill(j,i)==allowed && test.Valid);
            Assert(!allowed || test.Skill(j)==i);
        }
        foreach (int bad in new[]{-1,0x111,0x901,0x17,0x1234})
            Assert(!new HarborProgress {skillLoadout=bad}.Valid);
    }

    static void CompanionAttacks()
    {
        const CompanionMove none = CompanionMove.None;
        Assert(CompanionTactics.FollowUp(-1) == none && CompanionTactics.FollowUp(HarborCompanions.Count) == none);
        Assert(CompanionTactics.FollowUp(HarborCompanions.Kael) == CompanionMove.ShieldLift);
        Assert(CompanionTactics.FollowUp(HarborCompanions.Luna) == CompanionMove.StarShot);
        Assert(CompanionTactics.FollowUp(HarborCompanions.Aria) == CompanionMove.BellEcho);
        Assert(CompanionTactics.FollowDelay == .25f && CompanionTactics.FollowCooldown == 6f);
        for (int id = 0; id < HarborCompanions.Count; id++)
        {
            var response = CompanionTactics.FollowUp(id);
            Assert(CompanionTactics.Secondary(response) == (id == HarborCompanions.Aria));
            Assert(CompanionTactics.Windup(id, response) < CompanionTactics.FollowDelay);
        }
        for (int streak = 0; streak <= 20; streak++)
            Assert(CompanionTactics.CountGuard(streak) == (streak is 3 or 5 or 8 or 12 or 16 or 20));
        Assert(CompanionTactics.ShotDelay == .12f && CompanionTactics.SidestepCooldown == 1.8f);
        Assert(CompanionTactics.Incoming(3, 0, 10, 0, .45f, 1));
        Assert(!CompanionTactics.Incoming(3.01f, 0, 10, 0, .45f, 1));
        Assert(CompanionTactics.Incoming(0, -1.6f, 0, -5, .45f, 1));
        Assert(!CompanionTactics.Incoming(0, -1.61f, 0, -5, .45f, 1));
        Assert(!CompanionTactics.Incoming(0, -1, 0, 5, .45f, 1));
        Assert(!CompanionTactics.Incoming(.1f, 0, 0, 0, .45f, 1));
        Assert(!CompanionTactics.Incoming(1, 1, 5, 5, .45f, .19f));
        Assert(CompanionTactics.Incoming(1, 1, 5, 5, .45f, .21f));
        Assert(CompanionTactics.Incoming(1, .44f, 5, 0, .45f, .3f));
        Assert(!CompanionTactics.Incoming(1, .46f, 5, 0, .45f, .3f));
        float radius = CompanionTactics.Radius(HarborCompanions.Kael, false);
        var charge = CompanionTactics.Shield(1.4f, radius, true, true, false, false, none);
        Assert(charge == CompanionMove.ShieldDrive);
        Assert(CompanionTactics.Shield(1.4f, radius, true, true, false, false, charge) == CompanionMove.ShieldLift);
        Assert(CompanionTactics.Shield(.6f, radius, true, true, false, false, none) == CompanionMove.ShieldLift);
        Assert(CompanionTactics.Shield(1.4f, radius, true, true, false, true, none) == CompanionMove.ShieldLift);
        Assert(CompanionTactics.Shield(1.4f, radius, true, true, true, false, none) == CompanionMove.GroundSlam);
        Assert(CompanionTactics.Shield(1.4f, radius, true, false, true, false, none) == charge);
        Assert(CompanionTactics.Shield(2.6f, radius, false, true, false, false, none) == none);
        Assert(CompanionTactics.Shield(2.6f, CompanionTactics.Radius(0,true), false, true, false, false, none) == CompanionMove.GroundSlam);
        var shot = CompanionTactics.Staff(5, true, true, false, none);
        Assert(shot == CompanionMove.StarShot);
        Assert(CompanionTactics.Staff(5, true, true, false, shot) == CompanionMove.VaultShot);
        Assert(CompanionTactics.Staff(2, true, true, false, none) == CompanionMove.VaultShot);
        Assert(CompanionTactics.Staff(5, true, true, true, none) == CompanionMove.Moonfrost);
        Assert(CompanionTactics.Staff(5, false, true, false, none) == CompanionMove.Moonfrost);
        Assert(CompanionTactics.Staff(5, true, false, true, none) == shot);
        float bell = CompanionTactics.Radius(HarborCompanions.Aria, false);
        Assert(CompanionTactics.Bell(true, 0, false, true, .5f, bell) == CompanionMove.Mend);
        Assert(CompanionTactics.Bell(true, 0, true, false, float.PositiveInfinity, bell) == CompanionMove.Mend);
        Assert(CompanionTactics.Bell(false, .5f, true, true, .5f, bell) == none);
        Assert(CompanionTactics.Bell(false, .5f, false, true, bell, bell) == CompanionMove.BellSweep);
        Assert(CompanionTactics.Bell(false, 0, false, true, 2.8f, bell) == CompanionMove.BellEcho);
        Assert(CompanionTactics.Bell(false, 0, false, true, 2.8f, CompanionTactics.Radius(2,true)) == CompanionMove.BellSweep);
        Assert(CompanionTactics.Bell(false, 0, false, true, 6.51f, bell) == none);
        Assert(CompanionTactics.Bell(false, 0, false, false, .5f, bell) == none);
        foreach (var move in new[] { CompanionMove.GroundSlam, CompanionMove.Moonfrost, CompanionMove.BellEcho, CompanionMove.BellSweep })
            Assert(CompanionTactics.Secondary(move));
        foreach (var move in new[] { charge, CompanionMove.ShieldLift, shot, CompanionMove.VaultShot, CompanionMove.Mend })
            Assert(!CompanionTactics.Secondary(move));
        Assert(CompanionTactics.Windup(0, CompanionMove.GroundSlam) > CompanionTactics.Windup(0, charge));
        Assert(CompanionTactics.Windup(1, CompanionMove.Moonfrost) > CompanionTactics.Windup(1, shot));
    }

    static void Companions()
    {
        CompanionAttacks();
        // Missing HP defaults to zero for legacy saves. Downed companions can
        // travel and gain XP, but swapping the party must not heal them.
        var team = new HarborProgress { companions = 7, following = 7 };
        Assert(team.Valid && team.CompanionHp(0) == 20 && team.CompanionHp(1) == 14 && team.CompanionHp(2) == 16);
        Assert(team.HurtCompanion(0, 5) == 4 && team.HurtCompanion(1, 5) == 5);
        Assert(team.CompanionHp(2) == 16 && team.HurtCompanion(2, 0) == 0);
        Assert(team.HurtCompanion(0, int.MaxValue) == 16 && team.HurtCompanion(0, 2) == 0);
        Assert(team.Valid && !team.FightingFit(0) && team.PassiveRank(0) == 0);
        team.SetFollowing(0, false);
        team.SetFollowing(0, true);
        Assert(team.CompanionHp(0) == 0);
        var injured = team.Copy();
        team.ShareCombatXp(new HeroGrowth(), 100);
        Assert(team.CompanionLevel(0) == 2 && team.CompanionHp(0) == 0 && team.CompanionHp(1) == 11);
        Assert(team.CompanionDefense(0) == 21 && team.CompanionMaxHp(0) == 22);
        Assert(team.RestParty(false) && team.CompanionHp(0) == 11 && team.FightingFit(0));
        Assert(team.RestParty() && !team.RestParty() && team.CompanionHp(0) == 22 && team.Valid);
        Assert(injured.CompanionHp(0) == 0 && injured.CompanionHp(1) == 9);
        injured.lunaWounds = -1;
        Assert(!injured.Valid);
        injured.lunaWounds = 15;
        Assert(!injured.Valid && !new HarborProgress { ariaWounds = 1 }.Valid);

        for (int mask = 0; mask < 8; mask++)
        {
            var party = new HarborProgress { companions = 7, following = mask };
            var hero = new HeroGrowth();
            int size = party.PartySize;
            Assert(party.BossHealth(100) == 100 + 20 * (size - 1));
            Assert(party.BossHealth(132) == new[] { 132, 158, 185, 211 }[size - 1]);
            foreach(int solo in new[]{76,120})
            {
                int max=party.BossHealth(solo), hp=max;
                for(int phase=1;phase<=3;phase++)
                {
                    int floor=HarborProgress.HarborPhaseFloor(max,phase);
                    Assert(floor==(phase==1?max*66/100:phase==2?max*33/100:0));
                    int limit=HarborProgress.BossHitLimit(max);
                    Assert(limit==(int)Math.Ceiling(max*.12) && hp-floor>2*limit);
                    hp=floor;
                }
            }
            Assert(party.ShareCombatXp(hero, 60) == 60 / size);
            for (int j = 0; j < size; j++) party.ShareCombatXp(hero, 25);
            Assert(hero.experience == 60 / size + 25 && party.Valid);
            for (int id = 0; id < 3; id++)
            {
                Assert(party.CompanionXp(id) == (party.Following(id) ? hero.experience : 0));
                Assert(party.CompanionLevel(id) == (party.Following(id) ? (hero.experience >= 54 ? 3 : 2) : 1));
            }
            party.ShareCombatXp(hero, int.MaxValue);
            Assert(party.Valid && party.Copy().CompanionLevel(0) == (party.Following(0) ? 15 : 1));
        }
        Assert(!new HarborProgress { kaelXp = 1 }.Valid);
        Assert(!new HarborProgress { companions = 7, ariaXp = -1 }.Valid);
        Assert(!new HarborProgress { nextShare = 4 }.Valid);
        var trained = new HarborProgress();
        Assert(!new HarborProgress { skillDust = -1 }.Valid);
        Assert(trained.AddCompanion(0));
        Assert(!trained.Train(0, 0, 1, cost => throw new Exception("charged without dust")));
        trained = new HarborProgress();
        trained.AddDust(126);
        int paid = 0;
        for (int i = 0; i < 3; i++)
        {
            Assert(!trained.Train(i, 0, 1, cost => true));
            Assert(trained.AddCompanion(i));
            for (int j = 0; j < 3; j++)
            {
                Assert(!trained.Train(i, j, 1, cost => false));
                for (int rank = 1; rank <= 2; rank++)
                {
                    Assert(trained.CompanionRank(i, j) == rank);
                    Assert(trained.Train(i, j, rank, cost => { paid += cost; return true; }));
                    Assert(!trained.Train(i, j, rank, cost => { paid += cost; return true; }));
                    Assert(trained.Valid);
                }
                Assert(!trained.Train(i, j, 3, cost => true));
            }
            trained.SetFollowing(i, false);
            Assert(trained.PassiveRank(i) == 0 && trained.CompanionRank(i, 2) == 3);
            trained.SetFollowing(i, true);
            Assert(trained.PassiveRank(i) == 3);
        }
        Assert(trained.skillDust == 0 && paid == 9 * 42 && trained.Copy().companionTraining == trained.companionTraining);
        Assert(!new HarborProgress { companionTraining = 1 }.Valid);
        trained.companionTraining = 3;
        Assert(!trained.Valid);
        trained.companionTraining = 1 << 18;
        Assert(!trained.Valid);
        foreach (bool story in new[] { false, true })
        {
            var progress = new HarborProgress { journey = story };
            Assert(progress.Valid && progress.RecruitedCount == 0 && progress.following == 0);
            foreach (int id in new[] { -1, 3, 32, int.MaxValue })
            {
                Assert(!progress.Recruit(id) && !progress.Recruited(id));
                progress.SetFollowing(id, true);
                Assert(!progress.Following(id) && progress.Valid);
            }
            foreach (int id in new[] { 2, 0, 1 })
            {
                progress.SetFollowing(id, true);
                Assert(!progress.Following(id) && progress.Valid);
                var before = progress.Copy();
                Assert(!progress.Recruit(id));
                Assert(progress.AddCompanion(id) && progress.Following(id) && progress.Valid);
                Assert(progress.RecruitedCount == before.RecruitedCount + 1 && !before.Recruited(id));
                progress.SetFollowing(id, false);
                Assert(!progress.Recruit(id) && progress.Recruited(id) && !progress.Following(id));
                Assert(progress.People == 0 && progress.stage == 0 && progress.Valid);
            }
            Assert(progress.RecruitedCount == 3 && progress.following == 0);
            var copy = progress.Copy();
            copy.SetFollowing(1, true);
            Assert(copy.Following(1) && !progress.Following(1) && copy.Valid);
        }
        for (int owned = -1; owned <= 8; owned++)
            for (int active = -1; active <= 8; active++)
            {
                var p = new HarborProgress { companions = owned, following = active };
                Assert(p.Valid == (owned >= 0 && owned <= 7 && (active & ~owned) == 0));
            }
        Assert(HarborCompanions.All.Length == HarborCompanions.Count);
        for (int i = 0; i < HarborCompanions.Count; i++)
        {
            var c = HarborCompanions.All[i];
            int action = HarborCompanions.ActionBase + i;
            Assert(c.id == i && !string.IsNullOrEmpty(c.key) && !string.IsNullOrEmpty(c.name) &&
                !string.IsNullOrEmpty(c.cgArt) && !string.IsNullOrEmpty(c.cgTitle) &&
                !string.IsNullOrEmpty(c.cgCaption) && c.recruitLines.Length >= 2 && c.chatLines.Length >= 1);
            Assert(HarborCompanions.IsAction(action) && HarborCompanions.FromAction(action) == i);
            Assert(HarborCompanions.HomeInScene(i, c.scene) && !HarborCompanions.HomeInScene(i, "West Kiln"));
        }
        Assert(!HarborCompanions.IsAction(HarborCompanions.ActionBase - 1));
        Assert(!HarborCompanions.IsAction(HarborCompanions.ActionBase + HarborCompanions.Count));

        // Verify 4-beat companion gait across all 4 directions:
        // Row 0 = Side 3/4 (flipX for left), Row 1 = Down, Row 2 = Up,
        // and consecutive non-idle footfalls strictly alternate 1 <-> 2.
        (float dx, float dy, int row, bool flip)[] dirs = {
            (1, 0, 0, false), (-1, 0, 0, true), (0, -1, 1, false), (0, 1, 2, false)
        };
        foreach (var d in dirs)
        {
            var gait = default(CompanionGait);
            int lastFoot = 0;
            int stepChanges = 0;
            for (int step = 1; step <= 40; step++)
            {
                gait.Advance(d.dx * .17f, d.dy * .17f, .17f, step * .04f);
                Assert(gait.Row == d.row && gait.FlipX == d.flip && gait.Walking);
                int col = gait.Column;
                Assert(col >= 0 && col <= 2 && gait.Frame == d.row * 3 + col);
                if (col != 0 && col != lastFoot)
                {
                    if (lastFoot != 0) Assert(col != lastFoot);
                    lastFoot = col;
                    stepChanges++;
                }
                else if (col != 0)
                {
                    // Same foot can stay down for 2 sub-steps while fraction < 1,
                    // wait: step=.17f and stride=.34f means 2 ticks per beat, so check beat transitions below.
                }
            }
            Assert(stepChanges >= 8);
            // Stepping exactly 1 full stride (.44f) per tick must strictly produce 1, 0, 2, 0, 1, 0, 2, 0...
            var crisp = default(CompanionGait);
            int[] expected = { 1, 0, 2, 0, 1, 0, 2, 0, 1, 0, 2, 0 };
            for (int k = 0; k < expected.Length; k++)
            {
                crisp.Advance(d.dx * .44f, d.dy * .44f, .44f, (k + 1) * .04f);
                Assert(crisp.Column == expected[k] && crisp.Row == d.row && crisp.FlipX == d.flip);
            }
            // Stopping resets cleanly to idle column 0.
            crisp.Advance(0, 0, 0, 2.0f);
            Assert(!crisp.Walking && crisp.Column == 0 && crisp.Row == d.row);

            // Simulate 144 FPS rendering where 2 out of 3 frames have zero physics displacement
            // while movement intent stays nonzero: Walking must never flicker off between physics ticks!
            var highFps = default(CompanionGait);
            float t = 0f;
            for (int frame = 0; frame < 60; frame++)
            {
                t += 1f / 144f;
                float dist = (frame % 3 == 0) ? .10f : 0f;
                highFps.Advance(d.dx * 5f, d.dy * 5f, dist, t);
                Assert(highFps.Walking && highFps.Row == d.row && highFps.FlipX == d.flip);
            }
        }

        // An analog stroll stays in one walking cycle through speed noise.
        // A brief contact from the side must not turn the sprite or reset its stride.
        var follower = default(CompanionGait);
        follower.Follow(.31f, 0, .0062f, 0);
        for (int tick = 1; tick <= 100; tick++)
        {
            float speed = tick % 2 == 0 ? .22f : .32f;
            follower.Follow(speed, 0, speed * .02f, tick * .02f);
            Assert(follower.Walking && follower.Row == 0 && !follower.FlipX);
        }
        Assert(follower.StepPhase > 3 && follower.StepPhase < 4);
        for (int tick = 101; tick <= 104; tick++)
        {
            follower.Follow(0, 1, .02f, tick * .02f);
            Assert(follower.Row == 0);
        }
        follower.Follow(1, 0, .02f, 2.10f);
        for (int tick = 106; tick <= 112; tick++)
            follower.Follow(0, 1, .02f, tick * .02f);
        Assert(follower.Row == 2 && follower.Walking && follower.StepPhase > .75f);
        follower.Follow(0, .14f, .0028f, 2.26f);
        Assert(!follower.Walking && follower.Column == 0 && follower.Row == 2);
        follower.Follow(-.2f, 0, .004f, 2.28f);
        Assert(!follower.Walking && follower.Row == 2);

        // A wider lead gap should still keep the third companion in view.
        Assert(CompanionSpacing.TrailDistance(0) >= 1.8f);
        Assert(CompanionSpacing.TrailDistance(2) <= 4.3f);
        for (int i = 1; i < 3; i++)
            Assert(CompanionSpacing.TrailDistance(i) - CompanionSpacing.TrailDistance(i-1) >= CompanionSpacing.MinSeparation);
        float[] fx = new float[3], fy = new float[3];
        for (int count = 1; count <= 3; count++)
        foreach (var d in new (float dx, float dy)[] { (1,0), (-1,0), (0,1), (0,-1), (1,-1), (-2,1), (0,0) })
        {
            CompanionSpacing.IdleFan(d.dx, d.dy, count, fx, fy);
            for (int i = 0; i < count; i++)
            {
                float heroDist = (float)Math.Sqrt(fx[i] * fx[i] + fy[i] * fy[i]);
                Assert(heroDist >= 1.8f && heroDist <= 3f);
                Assert(fx[i] * d.dx + fy[i] * d.dy <= 0f);
                for (int j = i + 1; j < count; j++)
                {
                    float dx = fx[i] - fx[j], dy = fy[i] - fy[j];
                    float pairDist = (float)Math.Sqrt(dx * dx + dy * dy);
                    Assert(pairDist >= CompanionSpacing.MinSeparation);
                }
            }
        }

        // A flank should leave the traveler's lane clear without putting a ready
        // shield bash or starlight bolt out of reach of an enemy in detection range.
        foreach (float distance in new[] { 0f, .6f, 1f, 1.65f, 2.5f, 4.6f, 4.7f, 6f, 7.8f, 12f, 18f })
        {
            for (int id = 0; id < 3; id++)
            {
                CompanionSpacing.BattleOffset(id, distance, out float forward, out float side);
                fx[id] = forward;
                fy[id] = side;
                float gap = MathF.Sqrt(forward * forward + side * side);
                Assert(gap >= (id == HarborCompanions.Kael ? 1.4f : 2.2f) && gap <= 4.2f);
                var spec = HarborCompanions.Combat[id];
                if (id != HarborCompanions.Aria && distance <= spec.detectRange)
                    Assert(MathF.Sqrt((distance-forward)*(distance-forward) + side*side) <= spec.engageRange);
                for (int j = 0; j < id; j++)
                    Assert(MathF.Sqrt((fx[j]-forward)*(fx[j]-forward) + (fy[j]-side)*(fy[j]-side)) >= CompanionSpacing.MinSeparation);
            }
            Assert(fy[HarborCompanions.Luna] * fy[HarborCompanions.Aria] < 0);
        }

        // A charging enemy crossing the hero should not send both casters
        // running to the opposite side, but crowding and lost reach take priority.
        foreach (int id in new[] { HarborCompanions.Luna, HarborCompanions.Aria })
        {
            Assert(CompanionSpacing.HoldPosition(id, 1.2f, 2.5f, 3f, 5f));
            Assert(CompanionSpacing.HoldPosition(id, 3.2f, 2.5f, 4f, .65f));
            Assert(!CompanionSpacing.HoldPosition(id, 1.2f, 1.5f, 2f, .1f));
            Assert(!CompanionSpacing.HoldPosition(id, 1.2f, 4f, 4.5f, 5f));
            Assert(!CompanionSpacing.HoldPosition(id, 6.4f, 2.5f, 8f, 1.2f));
        }
        Assert(CompanionSpacing.HoldPosition(HarborCompanions.Kael, 3.2f, 2.7f, 1.43f, .1f));
        Assert(!CompanionSpacing.HoldPosition(HarborCompanions.Kael, 3.2f, 2.7f, 1.56f, .1f));
        float reach = HarborCompanions.Combat[HarborCompanions.Kael].detectRange;
        CompanionSpacing.BattleOffset(HarborCompanions.Kael, reach, out var approach, out _);
        CompanionSpacing.BattleOffset(HarborCompanions.Kael, reach + .05f, out var withdraw, out _);
        Assert(Math.Abs(approach - withdraw) < .1f);

        // Verify AssignSlots reverses cleanly on 180-degree U-turns with zero path crossing.
        int[] order = new int[3];
        CompanionSpacing.AssignSlots(3,
            new[] { 3f, 2f, 1f }, new[] { 0f, 0f, 0f },
            new[] { 1f, 2f, 3f }, new[] { 0f, 0f, 0f }, order);
        Assert(order[0] == 2 && order[1] == 1 && order[2] == 0);
        CompanionSpacing.AssignSlots(3,
            new[] { 1f, 2f, 3f }, new[] { 0f, 0f, 0f },
            new[] { 1f, 2f, 3f }, new[] { 0f, 0f, 0f }, order);
        Assert(order[0] == 0 && order[1] == 1 && order[2] == 2);

        // At a folded trail, nearly equal assignments keep the current order.
        // Once past the bend, the same pair can still exchange places either way.
        float[] line = { 0, 1, 2 }, flat = { 0, 0, 0 };
        for (int n = 2; n <= 3; n++)
        {
            void Arrange(float a, float b) =>
                CompanionSpacing.AssignSlots(n, new[] { a, b, 2 }, flat, line, flat, order, .12f);
            Arrange(.51f, .49f);
            Assert(order[0] == 0 && order[1] == 1);
            Arrange(.99f, .01f);
            Assert(order[0] == 1 && order[1] == 0);
            Arrange(.49f, .51f);
            Assert(order[0] == 1 && order[1] == 0);
            Arrange(.01f, .99f);
            Assert(order[0] == 0 && order[1] == 1 && order[2] == 2);
        }

        // Verify companion combat templates & level scaling.
        Assert(HarborCompanions.Combat.Length == HarborCompanions.Count);
        for (int i = 0; i < HarborCompanions.Count; i++)
        {
            var spec = HarborCompanions.Combat[i];
            Assert(!string.IsNullOrEmpty(spec.skillName) && !string.IsNullOrEmpty(spec.skillSummary));
            Assert(spec.detectRange >= spec.engageRange && spec.engageRange > 1f);
            Assert(spec.windup > 0 && spec.active > 0 && spec.recover > 0);
            int prevDmg = 0;
            float prevCd = 99f;
            for (int lv = 1; lv <= 15; lv++)
            {
                int dmg = HarborCompanions.AttackDamage(i, lv);
                float cd = HarborCompanions.ActionCooldown(i, lv);
                Assert(dmg >= 1 && dmg <= 3 && dmg >= prevDmg);
                Assert(cd >= 1.5f && cd <= 10f && cd <= prevCd);
                prevDmg = dmg;
                prevCd = cd;
            }
        }
        Assert(HarborCompanions.AriaHealAmount(1) == 1 && HarborCompanions.AriaManaRestore(1) >= 4f &&
            HarborCompanions.AriaManaRestore(10) >= HarborCompanions.AriaManaRestore(1));
    }

    static void Mail()
    {
        Assert(HarborMail.Routes.Length==HarborProgress.InlandBossCount);
        var recipients=new System.Collections.Generic.HashSet<int>();
        var illustrations=new System.Collections.Generic.HashSet<string>();
        foreach(var route in HarborMail.Routes)
        {
            Assert((uint)route.sender < HarborProgress.FolkCount && recipients.Add(route.recipient));
            Assert((uint)route.recipient < HarborProgress.FolkCount && route.recipient != route.sender);
            Assert(route.title.Length<=32 && route.message.Length<=105 && route.reply.Length<=105 && route.after.Length<=105);
            Assert(!string.IsNullOrWhiteSpace(route.art) && illustrations.Add(route.art));
            Assert(!string.IsNullOrWhiteSpace(route.memory) && route.memory.Length<=105 && route.memory!=route.reply);
        }
        var p=new HarborProgress { journey=true, letter=true, chart=true, mended=true,
            sawStorm=true, lens=true, stage=HarborProgress.Complete };
        var bag=new SupplyPack();
        p.RecordInlandBoss(4);
        Assert(HarborMail.Pending(p,HarborProgress.Linn)<0);
        p.Meet(HarborProgress.Linn,bag);
        Assert(p.replies==0);
        p.TalkToCaptain();
        Assert(HarborMail.Pending(p,HarborProgress.Linn)==4);
        Assert(!p.Replied(-1) && !p.Replied(HarborProgress.InlandBossCount));
        Assert(!new HarborProgress{replies=1}.Valid);
        // Every subset of the five relics may have replies in any order.
        for(int mask=0;mask<1<<HarborProgress.InlandBossCount;mask++)
        {
            var visit=p.Copy();
            visit.inlandBosses=mask;
            Assert(visit.Valid);
            var previous=visit.Copy();
            for(int i=0;i<HarborMail.Routes.Length;i++)
            {
                int id=HarborMail.Routes[i].recipient;
                Assert(HarborMail.Pending(visit,id)==(visit.InlandCleared(i)?i:-1));
                visit.Meet(id,bag);
                Assert(visit.Replied(i)==visit.InlandCleared(i) && HarborMail.Pending(visit,id)<0);
                visit.Meet(id,bag);
                Assert(visit.Valid && previous.ReplyCount==0);
            }
            Assert(visit.replies==mask && visit.ReplyCount==visit.InlandCount);
            Assert(visit.WatchOffer==visit.AllInlandCleared);
            Assert(visit.TalkToCaptain()==0 && visit.OnWatch==visit.AllInlandCleared);
            Assert(visit.Valid && visit.TalkToCaptain()==0);
        }
        p.inlandBosses=(1<<HarborProgress.InlandBossCount)-1;
        WatchRescue(p);
        Assert(p.TalkToCaptain()==60 && p.stage==HarborProgress.Legend && p.ReplyCount==0);
        p.Meet(HarborProgress.Linn,bag);
        Assert(p.Replied(4)&&p.Valid);
        Assert(HarborMail.Pending(new HarborProgress{stage=HarborProgress.Legend,inlandBosses=p.inlandBosses},HarborProgress.Linn)<0);
    }

    static void Armory()
    {
        var p=new HarborProgress{journey=true};
        var a=ArmoryData.Create(false);
        Assert(a.Valid && a.UnlockedCount==HarborArmory.LegacyCount && a.SyncProgress(p)==0);
        Assert(a.loadout.Length==2 && !a.EquipToSlot(2,0));
        for(int hand=0;hand<5;hand++)
        for(int reserve=-1;reserve<5;reserve++)
        {
            var old=ArmoryData.Create(true);
            int[] gear={5,9,3,2,4};
            old.loadout=gear;
            int current=hand, previous=reserve;
            Assert(old.ImportFiveSlots(ref current,ref previous) && old.Valid && old.loadout[current]==gear[hand]);
            Assert(previous!=current && old.loadout[previous]==gear[reserve<0||reserve==hand?(hand==0?1:0):reserve]);
            Assert(old.UnlockedCount==11);
        }
        var pack=new SupplyPack{tonics=1,elixirs=1};
        Assert(pack.DrinkItem==HarborMarket.Tonic && pack.NextDrink==HarborMarket.Elixir);
        Assert(pack.quickDrink==0 && pack.tonics==1 && pack.elixirs==1);
        pack.tonics=0;
        Assert(pack.DrinkItem==HarborMarket.Elixir && pack.NextDrink==pack.DrinkItem && pack.quickDrink==0);
        pack.quickDrink=HarborMarket.Tonic;
        Assert(pack.Copy().DrinkItem==HarborMarket.Tonic && pack.Valid);
        Assert(pack.NextDrink==HarborMarket.Elixir);
        pack.quickDrink=pack.NextDrink;
        pack.tonics=1;
        Assert(pack.DrinkItem==HarborMarket.Elixir && pack.NextDrink==HarborMarket.Tonic);
        pack.elixirs=pack.tonics=0;
        Assert(pack.NextDrink==pack.DrinkItem && pack.Copy().Valid);
        pack.quickDrink=HarborMarket.Ward;
        Assert(!pack.Valid);
        // All stock combinations, including an empty pinned item and wraparound.
        for(int mask=0;mask<8;mask++)
        for(int slot=0;slot<3;slot++)
        {
            var pouch=new SupplyPack { quickBuff=slot,whetstones=mask&1,wards=(mask>>1)&1,draughts=(mask>>2)&1 };
            int first=(slot+1)%3, second=(slot+2)%3;
            int expected=(mask & (1<<first))!=0 ? first : (mask & (1<<second))!=0 ? second : slot;
            Assert(pouch.NextBuff==HarborMarket.Whetstone+expected && pouch.quickBuff==slot);
            pouch.quickBuff=pouch.NextBuff-HarborMarket.Whetstone;
            Assert(pouch.Copy().BuffItem==HarborMarket.Whetstone+expected && pouch.Valid);
            Assert(pouch.whetstones+2*pouch.wards+4*pouch.draughts==mask);
        }
        Assert(!a.EquipToSlot(1,HarborArmory.Spear) && !a.EquipToSlot(-1,0) && !a.EquipToSlot(5,0));
        Assert(!a.IsUnlocked(-1) && !a.IsUnlocked(HarborArmory.WeaponCount));
        var all=ArmoryData.Create(true);
        Assert(all.Valid && all.UnlockedCount==11 && !all.IsUnlocked(HarborArmory.Oathblade));
        var ferry = new HarborProgress();
        Assert(!all.TakeOathblade(ferry) && ferry.FreeKnight());
        Assert(all.SyncProgress(ferry)==0 && !all.IsUnlocked(HarborArmory.Oathblade));
        Assert(all.TakeOathblade(ferry) && !all.TakeOathblade(ferry));
        Assert(all.SyncProgress(ferry)==0 && all.Valid && all.UnlockedCount==HarborArmory.WeaponCount);
        Assert(all.Copy().IsUnlocked(HarborArmory.Oathblade) && ferry.skillDust==5);
        for(int id=0;id<HarborArmory.Catalog.Length;id++)
        {
            var info=HarborArmory.Catalog[id];
            var counter=HarborArmory.Riposte(id);
            Assert(counter.damage>0 && counter.radius>0 && counter.name.Length>0);
            Assert(counter.lanes==0 ? counter.reach==0 : counter.reach>0 && counter.width>0);
            if(counter.lanes>1) Assert(counter.spread>0 && counter.Angle(0)==-counter.Angle(counter.lanes-1));
            for(int other=0;other<id;other++) Assert(counter.name!=HarborArmory.Riposte(other).name);
            Assert(HarborArmory.IdByName(info.key)==id && HarborArmory.IdByName(info.title)==id);
            for(int slot=0;slot<HarborArmory.SlotCount;slot++)
            {
                int previous=all.SlotOf(id), replaced=all.loadout[slot];
                Assert(all.EquipToSlot(slot,id) && all.Valid && all.loadout[slot]==id);
                Assert(previous<0 || all.loadout[previous]==replaced);
            }
            var weapon=a.Copy();
            var bag=new SupplyPack{wood=99,herbs=99,ore=99};
            var free=new HarborProgress();
            for(int i=0;i<6;i++) Assert(bag.AddMaterial(i,100)==99);
            int energy=new[]{7,8,12,24,6,15,20,7,30,18,10,14}[id];
            Assert(HarborArmory.HeavyCost(energy)>energy && HarborArmory.HeavyDamage(Math.Max(1,info.baseDamage))>Math.Max(1,info.baseDamage));
            Assert(HarborArmory.Energy(id,0)==energy && HarborArmory.Energy(id,3)<energy);
            Assert(HarborArmory.Mana(id)==(id==1?3:id==10?4:0));
            if(id==HarborArmory.Oathblade)
            {
                Assert(!HarborArmory.CanForge(id,free) && !weapon.TryCraft(id,-1,9999,bag,free,out _));
                Assert(free.FreeKnight() && weapon.TakeOathblade(free));
            }
            for(int rank=weapon.IsUnlocked(id)?0:-1;rank<HarborArmory.ChapterOneMax;rank++)
            {
                var cost=weapon.Cost(id,free);
                Assert(cost.Affordable(cost.gold,bag,free) && !cost.Affordable(cost.gold-1,bag,free));
                var saved=bag.Copy();
                Assert(!weapon.TryCraft(id,rank,cost.gold-1,bag,free,out int spent)&&spent==0);
                Assert(weapon.TryCraft(id,rank,cost.gold,bag,free,out spent)&&spent==cost.gold);
                Assert(!weapon.TryCraft(id,rank,cost.gold,bag,free,out spent)&&spent==0);
                Assert(saved.forgeStock[cost.material]-bag.forgeStock[cost.material]==cost.units);
                Assert(saved.forgeStock[HarborArmory.Shard]-bag.forgeStock[HarborArmory.Shard]==cost.shards);
                Assert(saved.forgeStock[HarborArmory.Core]-bag.forgeStock[HarborArmory.Core]==cost.cores);
                Assert(saved.ore-bag.ore==cost.ore && saved.wood-bag.wood==cost.wood && saved.herbs-bag.herbs==cost.herbs);
                Assert(weapon.Valid && weapon.IsUnlocked(id) && weapon.RefineLevel(id)==rank+1 && a.RefineLevel(id)==0);
            }
            Assert(!weapon.TryCraft(id,HarborArmory.ChapterOneMax,9999,bag,free,out _));
        }
        var reserved=new SupplyPack{wood=2,ore=2,herbs=1};
        Assert(!a.TryCraft(HarborArmory.Spear,-1,100,reserved,p,out _) && reserved.wood==2 && reserved.ore==2);
        var clone=a.Copy(); clone.loadout[1]=clone.loadout[0]; Assert(!clone.Valid&&a.Valid);
        clone=a.Copy();clone.refine[HarborArmory.Spear]=1;Assert(!clone.Valid);
        clone=a.Copy();clone.refine=null;Assert(!clone.Valid);
        clone=a.Copy();clone.unlocked=-1;Assert(!clone.Valid);
        p.stage=HarborProgress.Shrine;
        Assert(a.SyncProgress(p)==1<<HarborArmory.KilnHammer);
        Assert(a.Copy().fresh==(1<<HarborArmory.KilnHammer));
        clone=a.Copy();clone.fresh=1<<HarborArmory.TwinDaggers;Assert(!clone.Valid);
        p.stage=HarborProgress.Collect;
        Assert(a.SyncProgress(p)==1<<HarborArmory.TideBoomerang);
        p.inlandBosses=1<<4;
        Assert(a.SyncProgress(p)==1<<HarborArmory.TwinDaggers);
        p.inlandBosses|=3;
        Assert(a.SyncProgress(p)==1<<HarborArmory.FrostGrimoire);
        p.chests=21;
        Assert(a.SyncProgress(p)==1<<HarborArmory.Scattergun && a.SyncProgress(p)==0);
        Assert(a.Valid && a.UnlockedCount==10 && !a.IsUnlocked(HarborArmory.Spear));
        Assert(a.SyncProgress(new HarborProgress())==1<<HarborArmory.Spear && a.Valid);
    }

    static void WishLights()
    {
        for (int first=0; first<=1; first++)
        {
            var p = new HarborProgress();
            Assert(p.Valid && p.LightsRead==0);
            Assert(p.MissingLight(-1)==-1 && p.MissingLight(HarborProgress.WishLightCount)==-1);
            Assert(!p.TryReadLight(-1,out _) && !p.TryReadLight(HarborProgress.WishLightCount,out _));
            // Read one note in every zone before returning for the other half.
            for (int i=first; i<HarborProgress.WishLightCount; i+=2)
            {
                Assert(p.MissingLight(i&~1)==-1);
                Assert(p.TryReadLight(i,out bool pair) && !pair && p.HasReadLight(i));
                Assert(p.MissingLight(i&~1)==(i^1) && p.MissingLight(i|1)==-1);
                Assert(!p.TryReadLight(i,out pair) && !pair && p.skillDust==0);
            }
            var saved=p.Copy();
            for (int i=first^1; i<HarborProgress.WishLightCount; i+=2)
            {
                Assert(!saved.HasReadLight(i) && saved.HasReadLight(i^1));
                Assert(p.TryReadLight(i,out bool pair) && pair && p.Valid);
                Assert(saved.MissingLight(i&~1)==i && p.MissingLight(i&~1)==-1);
                Assert(!saved.WishComplete(i/2) && p.WishComplete(i/2));
                Assert(!p.TryReadLight(i,out pair) && !pair);
                Assert(p.skillDust==(i/2+1)*HarborProgress.WishDust);
            }
            Assert(p.LightsRead==HarborProgress.WishLightCount && saved.skillDust==0 && saved.Valid);
        }
        var trail = new HarborProgress();
        Assert(!trail.ClaimDiscovery(-1) && !trail.ClaimDiscovery(6) && trail.discoveries==0);
        for (int i=0; i<6; i++)
        {
            Assert(!trail.Discovered(i) && trail.ClaimDiscovery(i) && trail.Valid);
            trail=trail.Copy();
            Assert(trail.Discovered(i) && !trail.ClaimDiscovery(i));
        }
        Assert(trail.discoveries==63 && !trail.Discovered(32) && !trail.Discovered(-1));
        Assert(!new HarborProgress { discoveries=-1 }.Valid && !new HarborProgress { discoveries=64 }.Valid);
        Assert(!new HarborProgress { wishLights=-1 }.Valid);
        Assert(!new HarborProgress { wishLights=1<<HarborProgress.WishLightCount }.Valid);
    }

    static void Chests()
    {
        var p = new HarborProgress();
        Assert(!p.TryOpenChest(-1, true, out _) && !p.TryOpenChest(HarborProgress.ChestCount, false, out _));
        for (int i = 0; i < HarborProgress.ChestCount; i++)
        {
            Assert(!p.ChestOpened(i) && !p.ChestBroken(i));
            Assert(p.TryOpenChest(i, false, out bool reward) && reward);
            Assert(!p.TryOpenChest(i, false, out reward) && !reward);
            var saved = p.Copy();
            Assert(p.TryOpenChest(i, true, out reward) && !reward);
            Assert(p.ChestBroken(i) && !p.TryOpenChest(i, true, out reward) && !reward);
            Assert(saved.ChestOpened(i) && !saved.ChestBroken(i) && saved.Valid && p.Valid);
            Assert(saved.Salvaged == i + 1 && p.Salvaged == saved.Salvaged);

            var direct = new HarborProgress();
            Assert(direct.TryOpenChest(i, true, out reward) && reward && direct.Valid);
            Assert(!direct.TryOpenChest(i, false, out reward) && !reward);
            Assert(direct.chests == (1 << i) && direct.brokenChests == direct.chests);
        }
        var old = new HarborProgress { chests = 63 };
        Assert(old.Valid && old.TryOpenChest(2, true, out bool awarded) && !awarded);
        Assert(!new HarborProgress { brokenChests = 1 }.Valid);
        Assert(!new HarborProgress { chests = 1 << HarborProgress.ChestCount }.Valid);
    }

    static void BossBuffs()
    {
        var p = new HarborProgress();
        Assert(p.Valid && !p.ClaimBossBuff(-1) && !p.ClaimBossBuff(HarborProgress.BossBuffCount));
        for (int i = 0; i < HarborProgress.BossBuffCount; i++)
        {
            Assert(!p.BossBuffClaimed(i));
            Assert(p.ClaimBossBuff(i) && p.BossBuffClaimed(i) && p.Valid);
            Assert(!p.ClaimBossBuff(i));
        }
        Assert(p.bossBuffs == (1 << HarborProgress.BossBuffCount) - 1);
        Assert(!new HarborProgress { bossBuffs = -1 }.Valid);
        Assert(!new HarborProgress { bossBuffs = 1 << HarborProgress.BossBuffCount }.Valid);
    }

    static void WatchShore()
    {
        Assert(WatchPattern.Offshore-WatchPattern.Waterline>3);
        Assert(WatchPattern.Offshore-(WatchPattern.BellY-WatchPattern.HalfDepth)<HarborArmory.Catalog[HarborArmory.Bow].range);
        for(int id=0;id<HarborArmory.WeaponCount;id++)
            Assert(HarborArmory.RangedWeapon(id)==(id==HarborArmory.Bow || id==HarborArmory.Staff ||
                id==HarborArmory.GoldGun || id==HarborArmory.FrostGrimoire ||
                id==HarborArmory.Scattergun || id==HarborArmory.TideBoomerang));
        // Test a half-unit lattice, including the side-switch and clamped
        // corners. Both beats must allow a walk out without using a roll.
        foreach(int phase in new[]{2,3})
        foreach(bool left in new[]{true,false})
        for(float u=-9.5f;u<=9.5f;u+=.5f)
        for(float v=-2.5f;v<=2.5f;v+=.5f)
        {
            var wake=new WatchPattern(Toll.Crosswake,phase,u,v,left);
            var tide=new WatchPattern(Toll.TwinTide,phase,u,v,left);
            var echo=tide.ReturnTide();
            Assert(wake.Hits(u,v) && tide.Hits(u,v) && !echo.Hits(u,v));
            Assert(!tide.returning && echo.returning && echo.x==tide.x);
            Assert(!tide.Hits(tide.x,v) && echo.Hits(tide.x,v) && echo.radius>tide.radius);
            Assert(Math.Abs(u-tide.x)-tide.radius<2 && Math.Abs(tide.x)+tide.radius<=WatchPattern.HalfWidth);
            Assert(!wake.Hits(9.55f,v) && !tide.Hits(u,2.55f) && !echo.Hits(tide.x,-2.55f));
            float safe=u+(u>0 ? -3.4f : 3.4f);
            Assert(!wake.Hits(safe,v) && !echo.Hits(tide.x-3,v) && !echo.Hits(tide.x+3,v));
        }
        foreach(int phase in new[]{1,2,3})
        foreach(bool left in new[]{true,false})
        foreach(float x in new[]{-9.5f,-8,-4.1f,-4,0,4,4.1f,8,9.5f})
        foreach(float y in new[]{-2.5f,0,2.5f})
        {
            var peal=new WatchPattern(Toll.Peal,phase,x,y,left);
            var wall=new WatchPattern(Toll.Breach,phase,x,y,left);
            var jets=new WatchPattern(Toll.Sound,phase,x,y,left);
            var eddy=new WatchPattern(Toll.Undertow,phase,x,y,left);
            Assert(peal.Hits(x,y) && peal.Hits(-x,-y) && !peal.Hits(x,2.6f) && !peal.Hits(9.6f,y));
            Assert(wall.Hits(x,y) && wall.radius>=1.8f && !wall.Hits(wall.x,y) && !wall.Hits(wall.x,-y));
            Assert(eddy.Hits(x,y) && !eddy.Hits(eddy.x,0) && eddy.Hits(eddy.x,eddy.radius+.02f));
            Assert(Math.Abs(wall.x)+wall.radius<=WatchPattern.HalfWidth+.001f &&
                   Math.Abs(eddy.x)+eddy.radius<=WatchPattern.HalfWidth+.001f);
            Assert(Math.Abs(x-wall.x)-wall.radius<1.5f &&
                   Math.Sqrt((x-eddy.x)*(x-eddy.x)+y*y)-eddy.radius<3);
            Assert(jets.Hits(x,y));
            for(int i=0;i<WatchPattern.Spouts;i++)
                Assert(jets.Hits(jets.SpoutX(i),i==0 ? jets.y : 0));
            // Even from either corner there is a walkable exit from a locked spout.
            bool escape=false;
            for(int step=-14;step<=14;step++)
            {
                float along=x+step*.25f;
                if(Math.Abs(along)<9.1f && !jets.Hits(along,y)) escape=true;
            }
            Assert(escape);
        }
    }

    static void WatchRescue(HarborProgress p)
    {
        Assert(p.WatchOffer && p.TalkToCaptain()==0 && p.OnWatch && !p.WatchOffer);
        Assert(!p.RingWatch() && p.CastOff() && !p.CastOff());
        p.oceanFinds |= 7;
        Assert(p.LandAtoll() && p.FindPilot() && !p.RingWatch());
        Assert(p.FreeWinch(0) && !p.RingWatch() && p.FreeWinch(1));
        Assert(p.RingWatch() && !p.RingWatch() && p.FreeBellmaw() && !p.FreeBellmaw());
        Assert(p.Copy().Valid && HarborAftermath.Unlocked(p,HarborAftermath.Bellmaw));
    }

    static void WatchRoutes(HarborProgress source)
    {
        Assert(source.WatchOffer && !source.OnWatch && !source.CastOff());
        Assert(!new HarborProgress {watchCalled=true}.Valid);
        Assert(!new HarborProgress {watchSailed=true}.Valid);
        Assert(!new HarborProgress {atollLanded=true}.Valid);
        Assert(!new HarborProgress {pilotMet=true}.Valid);
        Assert(!new HarborProgress {watchWinches=-1}.Valid);
        Assert(!new HarborProgress {watchFlags=8}.Valid);
        Assert(!new HarborProgress {pennantRaised=true}.Valid);
        Assert(!new HarborProgress {watchAwake=true}.Valid);
        Assert(!new HarborProgress {bellmawFreed=true}.Valid);
        // All subsets of previously found sea clues and all reply counts,
        // including their unrelated high bits. Either tower can be first.
        for(int finds=0;finds<8;finds++)
        for(int mail=0;mail<32;mail++)
        for(int first=0;first<2;first++)
        {
            var p=source.Copy();
            p.oceanFinds=0xf8|finds;
            p.replies=mail;
            Assert(p.Valid && !p.LandAtoll() && !p.FindPilot());
            Assert(p.TalkToCaptain()==0 && p.stage==HarborProgress.Inland && !p.WatchRoute);
            Assert(!p.LandAtoll() && p.CastOff() && p.WatchRoute==(finds==7));
            for(int i=0;i<3;i++)
            {
                if(!p.WatchRoute) Assert(!p.LandAtoll());
                p.oceanFinds |= 1<<i;
                Assert(p.WatchRoute==((p.oceanFinds&7)==7));
            }
            Assert(p.WatchClues==3 && p.LandAtoll() && !p.LandAtoll() && p.Copy().Valid);
            Assert(!p.FreeWinch(0) && !p.CollectFlag(1) && p.FindPilot() && !p.FindPilot());
            Assert(!p.FreeWinch(-1) && !p.FreeWinch(2) && p.FreeWinch(first) && !p.FreeWinch(first));
            Assert(!p.RingWatch() && !p.FreeBellmaw() && p.Copy().Valid && !p.PoolOpen);
            Assert(p.FreeWinch(1-first) && p.PoolOpen && !p.CanFaceWatch && !p.FreeBellmaw());
            Assert(p.TalkToCaptain()==0 && p.stage==HarborProgress.Inland);
            int dust=p.skillDust;
            Assert(!p.CollectFlag(3) && !p.CollectFlag(-1) && !p.RaisePennant());
            if(first==1)
            {
                Assert(p.CollectFlag(2) && p.CollectFlag(1) && !p.CollectFlag(2) && !p.RaisePennant());
                Assert(p.CollectFlag(0) && p.RaisePennant() && !p.RaisePennant());
            }
            Assert(p.RingWatch() && p.CanFaceWatch && p.Copy().Valid && !p.RingWatch());
            Assert(!HarborAftermath.Unlocked(p,16) && p.TalkToCaptain()==0 && p.OnWatch);
            Assert(p.FreeBellmaw() && !p.FreeBellmaw() && !p.CanFaceWatch && !p.OnWatch);
            Assert(p.TalkToCaptain()==60 && p.stage==HarborProgress.Legend && p.TalkToCaptain()==0);
            Assert(p.skillDust==dust+first*4 && p.replies==mail && p.oceanFinds==255);
            if(first==0)
                Assert(p.CollectFlag(0) && p.CollectFlag(1) && p.CollectFlag(2) && p.RaisePennant());
            Assert(p.Copy().Valid && !p.RaisePennant() && p.skillDust==dust+4);
        }
        // A pre-voyage Legend can set sail once without earning a second crest.
        var old=source.Copy();
        old.stage=HarborProgress.Legend;
        Assert(old.Valid && old.WatchOffer && !old.OnWatch);
        WatchRescue(old);
        Assert(old.stage==HarborProgress.Legend && old.TalkToCaptain()==0 && !old.WatchOffer);
        Assert(source.Valid && source.WatchOffer);
    }

    static void Journey()
    {
        var pack=new SupplyPack {wood=1,ore=2,herbs=1};
        var p=new HarborProgress {journey=true};
        p.Meet(HarborProgress.Linn,pack);
        p.Meet(HarborProgress.Nessa,pack);
        p.Meet(HarborProgress.Orin,pack);
        Assert(p.Valid && p.NeedsSupplies && !p.chart && !p.letter && p.TalkToCaptain()==0);
        Assert(pack.wood==1 && pack.ore==2 && pack.herbs==1 && pack.tonics==0);
        pack.Add(0,1);
        foreach(var job in HarborErrand.All) Assert(!job.Deliver(p,pack));
        p.Meet(HarborProgress.Orin,pack);
        Assert(!p.NeedsSupplies && p.NeedsLetter && pack.wood==0 && pack.herbs==0 && pack.tonics==1);
        p.Meet(HarborProgress.Orin,pack);
        p.Meet(HarborProgress.Linn,pack);
        Assert(!p.NeedsLetter && p.NeedsChart && pack.tonics==1);
        p.Meet(HarborProgress.Nessa,pack);
        Assert(p.Valid && p.NeedsPip && pack.ore==0 && p.TalkToCaptain()==0);
        p.sawStorm=true;
        Assert(p.TalkToCaptain()==10 && p.Valid && p.CanEnter(0) && !p.CanEnter(1));
        for (int side=0;side<=1;side++)
        {
            if (side==1)
            {
                Assert(p.NeedsLens && p.Defeat(1)==0 && !p.Light(1,0));
                p.Meet(HarborProgress.Fen,pack);
            }
            Assert(p.CanEnter(side) && !p.Light(side,1));
            for(int relay=0;relay<=1;relay++)
            {
                Assert(p.ClearHerald(side*2+relay) && !p.ClearHerald(side*2+relay));
                Assert(p.Light(side,relay) && !p.Light(side,relay) && p.Valid);
            }
            Assert(p.SignalMask(side)==3 && p.Defeat(side)==20+10*side && p.Valid);
        }
        Assert(p.TalkToCaptain()==30 && p.stage==HarborProgress.Complete && p.Valid);
        Assert(p.TalkToCaptain()==15 && p.stage==HarborProgress.Inland && p.Valid);
        for(int b=0; b<HarborProgress.InlandBossCount; b++) Assert(p.RecordInlandBoss(b));
        WatchRoutes(p);
        WatchRescue(p);
        Assert(p.TalkToCaptain()==60 && p.TalkToCaptain()==0 && p.stage==HarborProgress.Legend && p.Valid);
        for(int side=0;side<=1;side++) Assert(p.CanEnter(side) && p.Defeat(side)==0);
        Assert(!p.Copy().ClearHerald(4));
        var broken=p.Copy();
        broken.letter=false;
        Assert(!broken.Valid && p.Valid);
    }

    static void Supplies()
    {
        var pack=new SupplyPack();
        for(int i=0;i<SupplyPack.Nodes;i++)
        {
            Assert(pack.Ready(i) && pack.FirstGather(i) && !pack.FirstGather(i));
            pack.Deplete(i,40+i);
            Assert(!pack.Ready(i) && pack.Valid);
        }
        var copy=pack.Copy();
        pack.Tick(0); pack.Tick(-1); pack.Tick(float.NaN);
        Assert(pack.Left(0)==40);
        pack.Tick(40);
        Assert(pack.Ready(0) && !pack.Ready(1) && !pack.FirstGather(0));
        pack.Tick(1000);
        Assert(pack.Ready(30) && !copy.Ready(0) && !copy.FirstGather(30));
        Assert(!copy.Ready(31) && !copy.FirstGather(-1));
        for(int k=0;k<SupplyPack.Kinds;k++) Assert(pack.Add(k,120)==99 && pack.Full(k) && pack.Add(k,1)==0 && pack.Take(k,2) && pack.Count(k)==97);
        Assert(pack.Valid && pack.Add(SupplyPack.Kinds,1)==0 && pack.Count(SupplyPack.Kinds)==0 && !pack.Take(SupplyPack.Kinds));
        copy.regrow[0]=float.PositiveInfinity;
        Assert(!copy.Valid && pack.Valid);
    }

    static void ShopAndRelics()
    {
        var p = new HarborProgress();
        for (int i = 0; i < HarborProgress.MaxVitalityRelics; i++)
        {
            int price = p.VitalityPrice;
            Assert(!p.TryBuyVitality(price - 1, out var cost) && cost == 0);
            Assert(p.TryBuyVitality(price, out cost) && cost == price && p.Valid);
        }
        Assert(!p.TryBuyVitality(999, out _));
        for (int i = 0; i < HarborProgress.MaxStaminaRelics; i++)
        {
            int price = p.StaminaPrice;
            Assert(!p.TryBuyStamina(price - 1, out var cost) && cost == 0);
            Assert(p.TryBuyStamina(price, out cost) && cost == price && p.Valid);
        }
        Assert(!p.TryBuyStamina(999, out _));
        Assert(HarborMarket.Items.Length == SupplyPack.Kinds);
        Assert(HarborMarket.InlandBosses.Length == HarborProgress.InlandBossCount);
        for (int i = 0; i < HarborMarket.InlandBosses.Length; i++)
            Assert(HarborMarket.InlandIdForScene(HarborMarket.InlandBosses[i].scene) == i);
        var invalidLegend = new HarborProgress { stage = HarborProgress.Legend };
        Assert(!invalidLegend.Valid);
    }

    static void Districts()
    {
        var p=new HarborProgress();
        var pack=new SupplyPack {wood=3,herbs=2,ore=3};
        Assert(!p.TryStamp() && !p.Discover(-1));
        for(int id=0;id<HarborProgress.DistrictCount;id++)
        {
            Assert(p.Discover(id) && p.Visited(id) && !p.Discover(id) && p.VisitedCount==id+1 && p.Valid);
        }
        Assert(p.TryStamp() && !p.TryStamp() && !p.Discover(11) && p.Valid);
        for(int id=0;id<HarborProgress.FolkCount;id++)
        {
            Assert(!p.Met(id));
            p.Meet(id,pack);
            p.Meet(id,pack);
            Assert(p.Met(id) && p.People==id+1 && p.Valid);
            Assert(HarborProgress.CarriesVerse(id)==(id==7 || id==8 || id==10 || id==18));
        }
        Assert(!p.Met(48) && p.Verses==4 && p.CanReturnSong);
        foreach(var job in HarborErrand.All)
        {
            Assert(job.Deliver(p,pack) && job.Done(p) && !job.Deliver(p,pack) && p.Valid);
        }
        Assert(pack.wood==0 && pack.ore==0 && pack.herbs==0);
        for(int choice=1;choice<=3;choice++)
        {
            var copy=p.Copy();
            Assert(copy.FoldWish(choice) && !copy.FoldWish(1) && copy.wish==choice && copy.Valid);
        }
        Assert(!p.FoldWish(0) && !p.FoldWish(4) && p.wish==0);
    }

    static void Trails()
    {
        for(int zone=0;zone<Frontier.Sites.Length;zone++)
        {
            var map=new Frontier(zone);
            var seen=new bool[map.Width,map.Height];
            var pending=new System.Collections.Generic.Queue<(int x,int y)>();
            void Visit(int x,int y)
            {
                if(seen[x,y] || !Frontier.Open(map.terrain[x,y])) return;
                seen[x,y]=true;
                pending.Enqueue((x,y));
            }
            var sites=Frontier.Sites[zone];
            if(zone==0)
            {
                int patrols=0;
                foreach(var s in sites)
                {
                    if(s.kind!=Frontier.Kind.Patrol) continue;
                    patrols++;
                    Assert((uint)s.id<Frontier.SeaPatrolStart+3);
                    foreach(var safe in sites)
                        if(safe.kind==Frontier.Kind.Port || safe.kind==Frontier.Kind.Camp)
                            Assert((s.x-safe.x)*(s.x-safe.x)+(s.y-safe.y)*(s.y-safe.y)>=25);
                }
                Assert(patrols==20 && sites.Length<40);
            }
            Assert(!map.FishingBank(-map.halfX-1,0,out _) && !map.FishingBank(0,map.halfY+1,out _));
            Visit(sites[0].x+map.halfX,sites[0].y+map.halfY);
            while(pending.Count!=0)
            {
                var (x,y)=pending.Dequeue();
                Visit(x+1,y); Visit(x-1,y); Visit(x,y+1); Visit(x,y-1);
            }
            foreach(var site in sites)
            {
                int x=site.x+map.halfX,y=site.y+map.halfY;
                if(!seen[x,y] || !seen[x,y+1] && !seen[x,y-1]) Console.WriteLine("Blocked "+zone+" "+site.name);
                Assert(seen[x,y]);
                Assert(seen[x,y+1] || seen[x,y-1]);
                if(site.kind==Frontier.Kind.Fish)
                {
                    Assert(map.FishingBank(site,out int side) && Math.Abs(side)==1);
                    Assert(map.terrain[x+side,y]==Frontier.Ground.Water);
                    Assert(map.FishingBank(site.x,site.y,out int bank) && side==bank);
                    Assert(!map.FishingBank(site.x+side,site.y,out _));
                }
                else Assert(!map.FishingBank(site,out _));
            }
        }
        var p=new HarborProgress();
        var cargo=new HarborProgress();
        Assert(cargo.ValidFrontier && !cargo.ReturnBells() && !cargo.SalvageBell(3));
        Assert(cargo.SalvageBell(2) && !cargo.SalvageBell(2) && cargo.SalvageBell(0));
        cargo=cargo.Copy();
        Assert(cargo.FoundBell(2) && !cargo.ReturnBells() && cargo.SalvageBell(1));
        int dust=cargo.skillDust;
        Assert(cargo.ReturnBells() && !cargo.Copy().ReturnBells() && cargo.skillDust==dust+4);
        Assert(cargo.ValidFrontier && !new HarborProgress{reedBells=8}.ValidFrontier);
        bool Goal(int zone,int index)=>Frontier.IsObjective(p,zone,Frontier.Sites[zone][index]);
        Assert(p.ValidFrontier && !p.AdvanceWild(1,0) && !p.WinWild(2));
        Assert(Goal(0,4) && Goal(0,6) && !Goal(0,2));
        Assert(p.HarvestWild(0)==1 && p.chartPieces==1 && p.HarvestWild(0)==0);
        Assert(!Goal(0,4) && !Goal(1,2) && Goal(1,5));
        Assert(p.HarvestWild(7)==3 && p.chartPieces==3 && p.ValidFrontier);
        Assert(Goal(0,2) && Goal(1,0) && !Goal(0,6));
        p.AdvanceHours(1);
        Assert(p.CanHarvestWild(0) && p.CanHarvestWild(7));
        for(int q=0;q<2;q++)
        {
            Assert(Goal(2,q+1));
            Assert(p.WinWild(q) && !p.WinWild(q) && p.AdvanceWild(q,0));
            Assert(!Goal(2,q+1) && Goal(q,q==0?3:1));
            Assert(!p.AdvanceWild(q,1) && !p.AdvanceWild(q,5));
            foreach(int station in Frontier.Order[q])
            {
                for(int i=1;i<=3;i++) Assert(Goal(q+3,i)==(i==station));
                Assert(p.AdvanceWild(q,station) && p.ValidFrontier);
            }
            Assert(Goal(q+3,5) && !Goal(q+3,4) && !p.AdvanceWild(q,4) && p.WinWild(q+2));
            Assert(!Goal(q+3,5) && Goal(q+3,4) && p.AdvanceWild(q,4));
            Assert(Goal(q+3,0) && Goal(2,q+1));
            Assert(p.AdvanceWild(q,5) && !p.AdvanceWild(q,5) && p.ValidFrontier);
        }
        Assert(!Goal(2,1) && !Goal(2,2) && !Goal(0,2) && !Goal(1,0));
        Assert(p.HarvestWild(0)==2 && p.wildElites==15 && p.ValidFrontier);
        Assert(!new HarborProgress{shoalQuest=6}.ValidFrontier);
        Assert(!new HarborProgress{chartPieces=3,ridgeQuest=5}.ValidFrontier);
        Assert(!new HarborProgress{silverFish=-1}.ValidFrontier);
        Assert(!new HarborProgress{wildHarvests=256}.ValidFrontier);
    }

    static void Recruitment()
    {
        void Complete(HarborProgress p, int tale)
        {
            Assert(p.Track(tale));
            for(int step=0;step<HarborProgress.TaleLength(tale);step++)
                Assert(p.AdvanceTale(tale,step));
            Assert(p.TaleDone(tale) && p.Valid);
        }
        Assert(!new HarborProgress{introductions=8}.Valid);
        Assert(!new HarborProgress{trialInvites=1}.Valid);
        Assert(!new HarborProgress{trialInvites=1,introductions=1}.Valid);
        var old=new HarborProgress {companions=7,following=5};
        Assert(old.Valid && old.DepthOpen(4) && !old.MeetCandidate(1) && !old.Recruit(1));
        var early=new HarborProgress();
        foreach(int tale in new[]{0,1,2,12,13,14,15}) Complete(early,tale);
        for(int id=0;id<3;id++) Assert(!early.TrustEarned(id) && !early.Recruit(id));

        var p=new HarborProgress {journey=true, apprentice=true};
        var bag=new SupplyPack{herbs=2};
        for(int id=0;id<3;id++)
        {
            int foe=new[]{3,1,2}[id];
            Assert(!p.BeginGuest(foe) && !p.AcceptTrial(id,bag) && !p.Recruit(id));
            Assert(p.MeetCandidate(id) && !p.MeetCandidate(id));
            Assert(p.NextLead(id)==new[]{3,9,6}[id] && !p.DepthOpen(id*4));
            Assert(p.BeginGuest(foe) && !p.BeginGuest(foe) && p.Guest(id));
            Assert(p.FightingFit(id) && !p.Recruited(id) && p.PartySize==id+1);
            Assert(p.HurtCompanion(id,4)>0 && !p.Train(id,0,1,_=>true));
            Assert(p.Valid && !p.Copy().Guest(id) && p.Copy().Valid && p.PassiveRank(id)==0);
            Assert(p.EndGuest() && !p.EndGuest() && p.CompanionHp(id)==0);
            Assert(!p.Recruit(id) && !p.InvitedToTrial(id));
            while(p.NextLead(id)>=0)
            {
                Assert(!p.AcceptTrial(id,bag));
                Complete(p,p.NextLead(id));
            }
            Assert(p.TalesFinished==3+2*id && p.TrustEarned(id));
            Assert(!p.RoadOpen(id) && !p.AcceptTrial(id,bag));
            p.mended=p.letter=p.chart=p.sawStorm=p.lens=true;
            p.stage=new[]{HarborProgress.Shrine,HarborProgress.Collect,HarborProgress.Inland}[id];
            if(id==2){Assert(!p.RoadOpen(id));p.RecordInlandBoss(0);p.RecordInlandBoss(1);}
            Assert(p.RoadOpen(id));
            if(id==2)
            {
                bag.herbs=1;
                Assert(!p.AcceptTrial(id,bag) && bag.herbs==1);
                bag.herbs++;
            }
            Assert(p.AcceptTrial(id,bag) && !p.AcceptTrial(id,bag));
            Assert(p.trackedFriend==id+1 && p.Copy().trackedFriend==id+1);
            var existing=p.Copy();
            existing.stage=HarborProgress.Commission;
            Assert(existing.RoadOpen(id) && existing.DepthOpen(id*4));
            Assert(p.DepthOpen(id*4) && !p.Recruit(id) && p.TrialLevel(id)==1);
            Assert(p.MakePromise(id,1) && p.Copy().Valid);
            for(int floor=id*4;floor<id*4+4;floor++)
            for(int seal=0;seal<3;seal++)
            {
                Assert(p.ClaimSeal(floor,seal) && !p.Recruit(id));
                p=p.Copy();
                Assert(p.Valid && p.CompanionXp(id)==0);
            }
            Assert(p.TrialLevel(id)>1 && p.FinishDepth(id) && !p.FinishDepth(id));
            Assert(p.Valid && p.CompanionBond(id)==0 && !p.Following(id));
            int level=p.TrialLevel(id);
            Assert(p.ReadyToJoin(id) && p.Recruit(id) && !p.Recruit(id));
            Assert(p.Following(id) && p.CompanionLevel(id)==level && p.CompanionXp(id)==90+45*id && level==4+id);
            Assert(p.CompanionBond(id)==20 && p.AdvanceCompanionStory(id,0) && p.Valid);
            Assert(p.trackedFriend==0 && !p.ReadyToJoin(id));
            for(int slot=0;slot<2;slot++)
            {
                int key=3*id+slot;
                int basis=key==6 ? HarborCompanions.AriaHealAmount(level) :
                    key==1 || key==4 ? 1 : HarborCompanions.AttackDamage(id,level);
                var boosted=p.Copy();
                boosted.campRelics|=1<<id;
                for(int rank=1;rank<=3;rank++)
                {
                    Assert(p.SkillPower(key,rank)==basis+rank);
                    Assert(boosted.SkillPower(key,rank)==basis+rank+1);
                    if(id==2) Assert(boosted.BellMana(key,rank)==HarborCompanions.AriaManaRestore(level)+4+2*slot*rank);
                }
            }
        }
        Assert(bag.herbs==0 && p.RecruitedCount==3);
        var corrupt=p.Copy(); corrupt.trackedFriend=4; Assert(!corrupt.Valid);
        corrupt=p.Copy(); corrupt.unreadLetters=8; Assert(!corrupt.Valid);
        corrupt=p.Copy(); corrupt.seenBossShows=1<<HarborAftermath.Count; Assert(!corrupt.Valid);
        var archive=p.Copy(); archive.kaelXp=390; Assert(archive.Valid && archive.CompanionLevel(0)==9);
        foreach(int id in new[]{1,2})
        {
            var separate=new HarborProgress();
            int start=id==1 ? 9 : 6;
            Complete(separate,start);
            Complete(separate,start+1);
            Assert(separate.MeetCandidate(id) && !separate.TrustEarned(id));
            while(separate.TalesFinished<3+2*id) Complete(separate,separate.NextLead(id));
            Assert(separate.TrustEarned(id) && separate.NextLead(id)<0);
        }
    }

    static void Depths()
    {
        var p=new HarborProgress();
        Assert(p.Valid && !p.DepthOpen(0) && !p.ClaimSeal(0,0) && !p.FinishDepth(0));
        for(int id=0;id<3;id++)
        {
            p.SoloXp(id,20);
            Assert(p.CompanionXp(id)==0);
            p.AddCompanion(id);
            p.SoloXp(id,20);
            Assert(p.CompanionXp(id)==20 && p.Valid);
            Assert(HarborDepths.Gear[id].Length>0);
            Assert(!p.MakePromise(id,0) && !p.MakePromise(id,3));
            int choice=id%2+1;
            Assert(p.MakePromise(id,choice) && p.Promise(id)==choice && !p.MakePromise(id,3-choice));
            Assert(p.Copy().Promise(id)==choice && p.Valid);
            var badPromise=p.Copy();
            badPromise.trialPromises|=3<<(2*id);
            Assert(!badPromise.Valid);
            for(int f=id*4;f<id*4+4;f++)
            {
                Assert(HarborDepths.Memories[f].Length>0);
                var m=new HarborDepths(f);
                var seen=new bool[m.path.Length];
                var q=new System.Collections.Generic.Queue<int>();
                int entry=m.sites[0];q.Enqueue(entry);seen[entry]=true;
                while(q.Count>0)
                {
                    int a=q.Dequeue();
                    Assert(a>=m.width && a<m.path.Length-m.width && a%m.width!=0 && a%m.width!=m.width-1);
                    foreach(int d in new[]{-1,1,m.width,-m.width})
                        if(m.path[a+d] && !seen[a+d]){seen[a+d]=true;q.Enqueue(a+d);}
                }
                foreach(int site in m.sites) { Assert(seen[site]);seen[site]=false; }
                Assert(p.DepthOpen(f) && !p.FinishDepth(id) && p.ClaimDepthCache(f) && !p.ClaimDepthCache(f));
                if(f%4!=3) Assert(!p.ClaimSeal(f+1,0));
                for(int s=0;s<3;s++) Assert(p.ClaimSeal(f,s) && !p.ClaimSeal(f,s) && p.Copy().Valid);
            }
            Assert(p.FinishDepth(id) && !p.FinishDepth(id) && HarborAftermath.Unlocked(p,9+id) && p.Valid);
        }
        Assert(!new HarborProgress{depthSeals=8}.Valid && !new HarborProgress{depthWins=1}.Valid);
        for(int id=0;id<3;id++)
        for(int votes=0;votes<8;votes++)
        {
            var c=new HarborProgress{trackedChronicle=id+1};
            for(int s=0;s<10;s++)
            {
                bool alt=HarborProgress.Decision(s) && (votes&1<<(s/3))!=0;
                Assert(c.ResolveChapter(id,s,alt) && !c.ResolveChapter(id,s,alt) && c.Copy().Valid);
            }
            Assert(c.ChapterStep(id)==10 && c.Copy().chronicleVotes==(votes<<(3*id)) && c.trackedChronicle==0);
        }
        for(int i=0;i<12;i++)
        {
            int n=p.IncidentFor(0);
            Assert(n>=0 && p.ResolveIncident(n,i%2==0) && !p.ResolveIncident(n,false) && p.IncidentFor(0)==-1);
            p.AdvanceHours(2);
            Assert(p.Valid);
        }
        Assert(p.IncidentFor(0)<0 && p.incidentMask==4095);
    }

    static void KnightCombos()
    {
        var combo=new KnightCombo(332);
        Assert(combo.Count==3 && combo[0]==KnightMove.Rush && combo[1]==KnightMove.Rush && combo[2]==KnightMove.Feint);
        for(int phase=0;phase<4;phase++)
        {
            bool red=phase>=1, frenzy=phase>=2, desperate=phase==3;
            int starts=0, feints=0;
            for(int round=0;round<64;round++)
            {
                var previous=combo[0];
                bool opening=round==0 && (phase==1 || desperate);
                combo.Roll(red,frenzy,desperate,opening);
                Assert(combo.Count==(desperate?8:frenzy?6:red?5:3));
                if(opening) Assert(combo[0]==(desperate?KnightMove.Rush:KnightMove.Waves));
                else Assert(combo[0]!=previous);
                starts|=1<<(int)combo[0];
                int waves=0, returns=0, plunges=0, flanks=0, rises=0, cuts=0, rushes=0;
                for(int i=0;i<combo.Count;i++)
                {
                    switch(combo[i])
                    {
                        case KnightMove.Feint: feints++; cuts++; break;
                        case KnightMove.Moonfall: Assert(red); cuts++; break;
                        case KnightMove.Sweep: Assert(!red); cuts++; break;
                        case KnightMove.Rush: rushes++; break;
                        case KnightMove.Waves:
                            Assert(i+2<combo.Count && combo[i+1]==KnightMove.Rush && combo[i+2]==KnightMove.Return);
                            waves++;
                            break;
                        case KnightMove.Return:
                            Assert(i>0 && combo[i-1]==KnightMove.Rush);
                            returns++;
                            break;
                        case KnightMove.Plunge: plunges++; break;
                        case KnightMove.Flank: flanks++; break;
                        case KnightMove.Rise: rises++; break;
                    }
                }
                Assert(waves==(red?1:0) && returns==(desperate?2:red?1:0) && rises==(frenzy?1:0));
                Assert(flanks==(phase==1 && round%2==0?1:0) && plunges+flanks==1);
                Assert(cuts==1 && rushes==(desperate?2:1));
            }
            Assert(HarborArmory.CountBits(starts)>=3 && feints>0 && feints<64);
        }
    }

    static void MoonlightWave()
    {
        var shot=new KnightWave(5,9,false,0);
        Assert(shot.start==2.8f && shot.focus==.90f);
        // At 4 units/s a short sidestep can still be inside the faster crest.
        foreach(float sign in new[]{-1f,1f})
        {
            Assert(shot.Swept(5,sign*1.12f,shot.Travel+.01f,-.4f));
            Assert(!shot.Swept(5,sign*1.44f,shot.Travel+.01f,-.4f));
        }
        foreach(bool left in new[]{false,true})
        foreach(bool down in new[]{false,true})
        foreach(float y in new[]{.6f,-.6f,.8f,-.8f,1f,-1f})
        {
            var angled=new KnightWave(5,9,true,y,left,down);
            float x=(float)Math.Sqrt(1-y*y);
            // Signed distance to the lip changes sign along the actual
            // horizontal blade on the frame where the crescent is born.
            float near=.44f,far=Math.Min(2.8f,KnightWave.HalfSpan/Math.Abs(y));
            float axis=left ? y : -y;
            Assert(near*x+KnightWave.Edge(near*axis,angled.sweep)<angled.start);
            Assert(far*x+KnightWave.Edge(far*axis,angled.sweep)>=angled.start);
            Assert(angled.focus==(down?.70f:.79f) && angled.start>0 && angled.start<shot.start);
            Assert(angled.Swept(5,0,.02f,-.02f));
            float up=left?-1:1;
            Assert((angled.UntilContact(5,up,0)<angled.UntilContact(5,-up,0))==!down);
        }
        // Move past the entire edge in one tick, run along its outside, or
        // slip across the bowed center with both endpoints ahead of the tips.
        Assert(shot.Crossed(5.1f,0,4.3f,0,.02f,-.06f));
        Assert(!shot.Crossed(5.1f,1.3f,4.3f,1.3f,.02f,-.06f));
        Assert(shot.Crossed(4.9f,-1,4.9f,1,.01f,-.01f));
        Assert(!shot.Crossed(5.2f,-1,5.2f,1,.01f,-.01f));
        Assert(!shot.Crossed(4,0,3,0,.02f,-.06f));
        Assert(!shot.Crossed(5.1f,2,4,1.23f,.02f,-.06f));
        Assert(shot.Crossed(1,0,1.3f,0,shot.Travel+.01f,shot.Travel-.01f));
        Assert(!shot.Crossed(1,0,-1,0,shot.Travel+.03f,shot.Travel-.01f));
        Assert(!shot.Crossed(-2,0,-1,0,shot.Travel+.01f,shot.Travel-.01f));
        foreach(bool left in new[]{false,true})
        {
            var giant=new KnightWave(6,12,false,0,left,false,true);
            Assert(giant.Span==2.375f && giant.focus==.94f);
            foreach(float y in new[]{-giant.Span,-1.8f,0,1.8f,giant.Span})
            {
                float expected=KnightWave.Edge(y/1.9f,left?-1:1)*1.9f;
                float contact=giant.Duration-giant.UntilContact(6,y,giant.Duration);
                Assert(Math.Abs(giant.Lip(y)-expected)<.0001f && Math.Abs(contact+expected/KnightWave.Speed)<.0001f);
                Assert(!giant.Swept(6,y,giant.Duration,contact+.001f));
                Assert(giant.Crossed(6.1f,y,6,y,contact+.04f,contact-.01f));
                Assert(!giant.Swept(6,y,contact-.12f,contact-.16f));
            }
            Assert(!giant.Swept(6,giant.Span+.01f,giant.Duration,-.45f));
            Assert(giant.Crossed(5.9f,-2,5.9f,2,.01f,-.01f));
            Assert(!giant.Crossed(6.4f,-2,6.4f,2,.01f,-.01f));
        }
        foreach(bool frenzy in new[]{false,true})
        foreach(bool down in new[]{false,true})
        foreach(float range in new[]{0f,.45f,2.5f,5f,11f})
        {
            var wave=new KnightWave(range,range+1,frenzy,0,false,down);
            Assert(wave.Duration>=.7f && wave.Travel>=0 && wave.end<=range+1+KnightWave.Sag+KnightWave.Slant);
            if(down) Assert(.12f+wave.focus>.8f);
            if(!frenzy) Assert(new KnightWave(range,range+1,true,0,false,down).Duration<wave.Duration);
            Assert(!wave.Swept(0,0,wave.Duration,wave.Travel+.001f));
            Assert(!wave.Swept(-1,0,wave.Duration,-1));
            Assert(!wave.Swept(range,KnightWave.HalfSpan+.01f,wave.Duration,-1));
            Assert(!wave.Swept(wave.end+.01f,0,wave.Duration,-1));
            foreach(int fps in new[]{12,30,60,144})
            foreach(float side in new[]{0f,.7f,-.7f,KnightWave.HalfSpan,-KnightWave.HalfSpan})
            {
                float step=1f/fps;
                float time=wave.Duration;
                while(time>-.6f && !wave.Swept(range,side,time,time-step)) time-=step;
                float due=wave.UntilContact(range,side,time);
                Assert(time>-.6f && due>=-.0001f && due<=step+.0001f);
                Assert(wave.Crossed(range,side,range,side,time,time-step));
                Assert(wave.Crossed(range+.2f,side,range,side,time,time-step));
                Assert(wave.Swept(range,side,wave.Travel+.1f,-.4f));
                Assert(!wave.Swept(range,side,-.3f,-.4f));
            }
        }
    }

    static void Aftermath()
    {
        Assert(HarborAftermath.All.Length == HarborAftermath.Count && HarborAftermath.Count == 17);
        var knight = new HarborProgress();
        Assert(HarborAftermath.Knight == 15 && !HarborAftermath.Unlocked(knight,15));
        Assert(knight.FreeKnight() && !knight.FreeKnight() && knight.Valid && knight.skillDust==5);
        Assert(HarborProgress.KnightHealth==1000 && HarborProgress.KnightCounterDamage(4)==22);
        Assert(HarborProgress.KnightCounterDamage(0)==0 && HarborProgress.KnightCounterDamage(-1)==0);
        Assert(HarborProgress.KnightCounterDamage(int.MaxValue)==27);
        for(int weapon=0;weapon<HarborArmory.WeaponCount;weapon++)
        {
            int damage=HarborProgress.KnightCounterDamage(HarborArmory.Riposte(weapon).damage);
            int counters=(HarborProgress.KnightHealth+damage-1)/damage;
            Assert(counters>=38 && counters<=53 && damage<=HarborProgress.BossHitLimit(HarborProgress.KnightHealth));
        }
        Assert(knight.Copy().knightFreed && HarborAftermath.Unlocked(knight.Copy(),15));
        Assert(HarborAftermath.UnlockedCount(knight)==1 && knight.InlandCount==0 && !knight.CoastWon(0));
        var coast = new HarborProgress();
        Assert(coast.ValidHarborEvents && !coast.WinCoast(-1) && !coast.ClaimCoast(3,0));
        for(int z=0; z<3; z++)
        {
            Assert(!coast.WinCoast(z) && !HarborAftermath.Unlocked(coast,12+z));
            for(int i=0;i<3;i++) Assert(coast.ClaimCoast(z,i) && !coast.ClaimCoast(z,i));
            Assert(coast.WinCoast(z) && !coast.WinCoast(z) && coast.ValidHarborEvents);
            Assert(HarborAftermath.Unlocked(coast.Copy(),12+z));
        }
        Assert(!new HarborProgress{coastWins=1}.ValidHarborEvents && !new HarborProgress{searchWins=8}.ValidHarborEvents);
        Assert(HarborAftermath.ForHarborBoss(0) == HarborAftermath.Kiln);
        Assert(HarborAftermath.ForHarborBoss(1) == HarborAftermath.Tide);
        Assert(HarborAftermath.ForHarborBoss(-1) == -1 && HarborAftermath.ForHarborBoss(2) == -1);
        Assert(HarborAftermath.ForInlandBoss(-1) == -1 && HarborAftermath.ForInlandBoss(HarborProgress.InlandBossCount) == -1);
        var reactions = new System.Collections.Generic.HashSet<string>();
        Assert(HarborAftermath.Reflection(-1,0)==null && HarborAftermath.Reflection(0,3)==null);
        var artNames = new System.Collections.Generic.HashSet<string>();
        var titles = new System.Collections.Generic.HashSet<string>();
        var songs = new System.Collections.Generic.HashSet<HarborSong>();
        Assert(HarborMusic.ForScene(null)==HarborSong.Native && HarborMusic.ForScene("Unknown")==HarborSong.Native);
        Assert(HarborMusic.ForScene("The Beginning")==HarborSong.FirstStep && HarborMusic.ForScene("Lantern Wood")==HarborSong.Leafpost);
        Assert(HarborMusic.ForScene("Cinderport")==HarborSong.Lamplight && HarborMusic.ForScene("The Sounding Sea")==HarborSong.Headway);
        Assert(HarborMusic.ForScene("Last Watch Atoll")==HarborSong.NorthPool);
        Assert(HarborMusic.ForScene("The Lost Archive")!=HarborMusic.ForScene("Moonvault"));
        Assert(HarborMusic.ForScene("Trail Camp")!=HarborMusic.ForScene("The Brass Mug"));
        var drums=HarborMusic.VigilDrums(57515,22050);
        Assert(drums.Length==57515 && Array.TrueForAll(drums,s=>Math.Abs(s)<1));
        Assert(Array.TrueForAll(new[]{0,3,6,9},beat=>
            Array.FindIndex(drums,beat*drums.Length/12,1000,s=>Math.Abs(s)>.35f)>=0));
        Assert(Math.Abs(drums[0]-drums[drums.Length-1])<.05f);
        foreach (HarborSong song in Enum.GetValues(typeof(HarborSong)))
        {
            if (song < 0) continue;
            Assert(song.Title() != HarborSong.Native.Title() && titles.Add(song.Title()));
            Assert(song.Loops() == (song != HarborSong.FreeSong && song != HarborSong.Shanty && song != HarborSong.Victory));
        }
        for (int speaker=0; speaker<HarborCompanions.Count; speaker++)
            Assert(songs.Add(HarborMusic.Companion(speaker)) && HarborMusic.Companion(speaker).Loops());
        for (int i = 0; i < HarborAftermath.Count; i++)
        {
            var e = HarborAftermath.All[i];
            var local = HarborMusic.ForScene(e.place);
            Assert(local>=0 && local.Loops() && local!=e.battle && titles.Contains(local.Title()));
            Assert(e.id == i && !string.IsNullOrEmpty(e.art) && artNames.Add(e.art));
            Assert(e.battle >= 0 && e.battle.Loops() && songs.Add(e.battle) && titles.Contains(e.battle.Title()));
            for (int speaker=0; speaker<3; speaker++)
            {
                string line=HarborAftermath.Reflection(i,speaker);
                Assert(!string.IsNullOrWhiteSpace(line) && line.Length<=72 && reactions.Add(line));
            }
            Assert(!string.IsNullOrEmpty(e.place) && !string.IsNullOrEmpty(e.title) && !string.IsNullOrEmpty(e.caption));
        }
        for (int i = 0; i < HarborProgress.InlandBossCount; i++)
        {
            int id = HarborAftermath.ForInlandBoss(i);
            Assert(id == HarborAftermath.InlandOffset + i);
            Assert(HarborAftermath.All[id].place == HarborMarket.InlandBosses[i].scene);
        }
        Assert(!HarborAftermath.Unlocked(null, 0) && HarborAftermath.UnlockedCount(null) == 0);
        foreach (bool story in new[] { false, true })
        {
            var p = new HarborProgress { journey = story };
            if (story) { p.mended = p.letter = p.chart = p.sawStorm = true; }
            Assert(HarborAftermath.UnlockedCount(p) == 0);
            Assert(!HarborAftermath.Unlocked(p, -1) && !HarborAftermath.Unlocked(p, HarborAftermath.Count));
            Assert(p.TalkToCaptain() == 10 && p.stage == HarborProgress.Kiln && HarborAftermath.UnlockedCount(p) == 0);
            Assert(p.Defeat(0) == 20 && HarborAftermath.Unlocked(p, HarborAftermath.Kiln) && !HarborAftermath.Unlocked(p, HarborAftermath.Tide));
            Assert(HarborAftermath.UnlockedCount(p) == 1);
            if (story) p.lens = true;
            Assert(p.Defeat(1) == 30 && HarborAftermath.Unlocked(p, HarborAftermath.Tide) && HarborAftermath.UnlockedCount(p) == 2);
            Assert(p.TalkToCaptain() == 30 && p.stage == HarborProgress.Complete);
            // Rematches never alter unlocked state or double-unlock.
            Assert(p.Defeat(0) == 0 && p.Defeat(1) == 0 && HarborAftermath.UnlockedCount(p) == 2);
            for (int k = 0; k < HarborProgress.InlandBossCount; k++)
            {
                int id = HarborAftermath.ForInlandBoss(k);
                Assert(!HarborAftermath.Unlocked(p, id));
                Assert(p.RecordInlandBoss(k) && HarborAftermath.Unlocked(p, id));
                Assert(!p.RecordInlandBoss(k) && HarborAftermath.UnlockedCount(p) == 3 + k);
            }
            Assert(p.RebirthActiveCount==7 && !p.RebirthActive(7));
            for(int id=0;id<7;id++) Assert(p.ClaimRebirth(id) && !p.ClaimRebirth(id));
            for(int id=0;id<4;id++) Assert(p.Fell(id) && !p.Fell(id));
            Assert(HarborAftermath.UnlockedCount(p) == HarborAftermath.TrialOffset && p.Valid);
            Assert(!p.Track(1) && !p.CanReadNorth);
            for(int id=0;id<12;id++)
            {
                Assert(p.Track(id));
                for(int step=0;step<HarborProgress.TaleLength(id);step++)
                {
                    Assert(p.AdvanceTale(id,step) && !p.AdvanceTale(id,step));
                    Assert(p.Copy().Valid && p.TaleStep(id)==step+1);
                }
                Assert(!p.Track(id) && p.TalesFinished==id+1);
                Assert(!p.AvailableTales().Contains(id));
                if(id%3!=2) Assert(p.AvailableTales().Contains(id+1));
            }
            for(int id=0;id<10;id++) Assert(p.OpenCache(id) && !p.OpenCache(id));
            Assert(!p.OpenCache(10) && p.CacheCountFound==10 && p.Valid);
            Assert(p.TalkToCaptain()==15);
            if(story) WatchRescue(p);
            Assert(p.TalkToCaptain()==60 && p.CanReadNorth);
            p.northernLetter=true;
            Assert(p.Valid);
            for(int id=HarborProgress.LessonStart;id<HarborProgress.TaleCount;id++)
            {
                Assert(p.Track(id));
                for(int step=0;step<HarborProgress.TaleLength(id);step++)
                    Assert(p.AdvanceTale(id,step) && p.CanReadNorth && p.Copy().Valid);
            }
            Assert(p.TalesFinished==20 && p.taleSteps==0x555555555555L);
        }
        {
            var p=new HarborProgress();
            Assert(p.Day==1 && p.Hour==8 && !p.Raining && p.Valid && !p.FullMoon);
            p.AdvanceHours(4);
            Assert(p.Raining && p.TryHarvestRainHerb(0) && !p.TryHarvestRainHerb(0));
            p.AdvanceHours(80);
            Assert(p.FullMoon && p.Hour==20 && p.Day==4);
            p.AdvanceHours(8);
            Assert(p.Hour==4 && p.FullMoon && p.Valid);
            Assert(p.NightDay==4 && p.Hour==4);
            var lunar=p.Copy();
            Assert(lunar.AddCompanion(1) && HarborCamp.SceneUnlocked(lunar,1) && lunar.MarkCampEvent(1));
            lunar.AdvanceHours(6);
            Assert(!lunar.IsNight && HarborCamp.SceneUnlocked(lunar,1));
            p.AdvanceHours(1);
            Assert(!p.FullMoon && !p.IsNight);
            for(int id=0;id<3;id++)
            {
                Assert(!p.AdvanceCompanionStory(id,0) && p.AddCompanion(id));
                Assert(p.TryCampChat(id,out int first) && first>0 && p.TryCampChat(id,out int repeat) && repeat==0);
                for(int k=0;k<HarborCamp.StoryComplete;k++)
                    Assert(p.AdvanceCompanionStory(id,k) && !p.AdvanceCompanionStory(id,k));
                Assert(p.HasCompanionRelic(id) && p.Valid);
            }
            Assert(!new HarborProgress {campRelics=1}.Valid);
            Assert(!new HarborProgress {wornKeepsake=1}.Valid);
            Assert(!new HarborProgress {hiddenCaches=-1}.Valid);
            Assert(!new HarborProgress {trackedTale=2}.Valid);
            Assert(!new HarborProgress {worldMinutes=-1}.Valid);
            Assert(!new HarborProgress {northernLetter=true}.Valid);
        }
    }

    static void WalkDirections()
    {
        var gait = new TravelerGait();
        // W and S must turn immediately, even when a wall blocks movement.
        gait.Advance(0,1,0,1);
        Assert(gait.Up && gait.Vertical && !gait.Walking);
        gait.Advance(0,1,.34f,1.02f);
        Assert(gait.Up && gait.Walking && gait.Step==1);
        gait.Advance(0,1,0,1.04f);
        Assert(gait.Walking && gait.Step==1);
        gait.Advance(0,1,.68f,1.06f);
        Assert(gait.Step==3);
        gait.Advance(0,1,0,1.14f);
        Assert(gait.Up && !gait.Walking && gait.Step==0);
        gait.Advance(0,-1,0,1.16f);
        Assert(gait.Vertical && !gait.Up && !gait.Left && !gait.Walking);
        // Release, knockback and a teleport cannot turn a stationary hero.
        foreach(float distance in new[]{0f,.14f,20f})
        {
            gait.Advance(0,0,distance,1.2f);
            Assert(gait.Vertical && !gait.Up && !gait.Walking);
        }
        // Exact step boundaries, mixed physics/render rates and pause/resume.
        foreach (bool vertical in new[]{true,false})
        {
            var loop = new TravelerGait();
            int steps = vertical ? 4 : 6;
            float interval = vertical ? .34f : .38f;
            for (int i=0; i<steps*3; i++)
            {
                loop.Advance(vertical?0:1, vertical?1:0, interval, 1+i*.02f);
                Assert(loop.Walking && loop.Step==(i+1)%steps);
            }
            bool inRange = true;
            for (int i=0;i<4096;i++)
            {
                loop.Advance(vertical?0:1, vertical?-1:0, (i%5)*.08f, 2+i*.02f);
                inRange &= loop.Step>=0 && loop.Step<steps;
            }
            Assert(inRange);
        }
        foreach(int side in new[]{1,-1})
        {
            gait.Advance(side,0,.38f,2);
            Assert(!gait.Vertical && gait.Left==(side<0) && gait.Step==1);
            gait.Advance(side,1,.1f,2.02f);
            Assert(gait.Up && !gait.Left);
            gait.Advance(.72f*side,.7f,.08f,2.04f);
            Assert(gait.Up);
            gait.Advance(side,-1,.08f,2.06f);
            Assert(gait.Vertical && !gait.Up);
            gait.Advance(side,.38f,.08f,2.08f);
            Assert(!gait.Vertical && gait.Left==(side<0));
        }
    }

    static void ChapterCaps()
    {
        // Chapter 1 level cap (Lv. 15) and stat rank cap (Rank 3 per stat).
        var p = new HarborProgress { journey = true, mended = true, letter = true, chart = true, sawStorm = true, stage = HarborProgress.Kiln };
        Assert(p.Chapter == 1 && p.LevelCap == 15 && p.StatCap == 3 && p.RefineCap == 2);
        var g = new HeroGrowth { experience = 50000 };
        Assert(g.Train(Stat.Health, p.LevelCap, p.StatCap));
        Assert(g.Train(Stat.Health, p.LevelCap, p.StatCap));
        Assert(g.Train(Stat.Health, p.LevelCap, p.StatCap));
        Assert(!g.Train(Stat.Health, p.LevelCap, p.StatCap) && g.Rank(Stat.Health) == 3);
        int trained = 3;
        for (int s = 1; s < HeroGrowth.StatCount; s++)
            while (g.Train((Stat)s, p.LevelCap, p.StatCap)) trained++;
        Assert(g.Level == p.LevelCap && trained == p.LevelCap - 1 && g.AtCap(p.LevelCap, p.StatCap) && !g.ReadyFor(p.LevelCap, p.StatCap));
        int banked = g.experience;
        Assert(g.Earn(50) == 50 && g.experience == banked + 50 && g.Valid);
        // Existing high-level saves above Chapter 1 cap stay valid.
        var legacyHigh = new HeroGrowth { ranks = new[] { 6, 6, 6, 6, 6, 6 } };
        Assert(legacyHigh.Valid && legacyHigh.Level == 37);

        // Story boss/milestone weapons cannot be forged ahead of their unlock; the smith opens upgrades in stages.
        var a = ArmoryData.Create(false);
        var bag = new SupplyPack { wood = 50, herbs = 50, ore = 50 };
        Assert(HarborArmory.CanForge(HarborArmory.Spear, p) && HarborArmory.CanForge(HarborArmory.Scattergun, p));
        foreach (int locked in new[] { HarborArmory.KilnHammer, HarborArmory.TideBoomerang, HarborArmory.TwinDaggers, HarborArmory.FrostGrimoire })
        {
            Assert(!HarborArmory.CanForge(locked, p));
            Assert(a.Cost(locked, p).gold == 0);
            Assert(!a.TryCraft(locked, -1, 999, bag, p, out _));
        }
        Assert(a.TryCraft(HarborArmory.Sword, 0, 999, bag, p, out _));
        Assert(!a.TryCraft(HarborArmory.Sword, 1, 999, bag, p, out _));
        bag.AddMaterial(HarborArmory.Chitin, 10);
        bag.AddMaterial(HarborArmory.Shard, 6);
        Assert(a.TryCraft(HarborArmory.Sword, 1, 999, bag, p, out _));
        Assert(!a.TryCraft(HarborArmory.Sword, 2, 999, bag, p, out _) && a.RefineLevel(HarborArmory.Sword) == 2);
        p.stage = HarborProgress.Shrine;
        Assert(p.RefineCap == 3 && a.TryCraft(0, 2, 999, bag, p, out _));
        p.stage = HarborProgress.Collect;
        Assert(p.RefineCap == 4 && a.TryCraft(0, 3, 999, bag, p, out _));
        p.inlandBosses = 7;
        Assert(p.RefineCap == 5 && !a.TryCraft(0, 4, 999, bag, p, out _));
        Assert(bag.forgeStock[HarborArmory.Chitin] == 4 && bag.forgeStock[HarborArmory.Shard] == 3);
        bag.AddMaterial(HarborArmory.Core, 1);
        Assert(a.TryCraft(0, 4, 999, bag, p, out _) && a.RefineLevel(0) == 5);
        Assert(!a.TryCraft(0, 5, 999, bag, p, out _) && bag.forgeStock[HarborArmory.Core] == 0);
        p.stage = HarborProgress.Legend;
        p.inlandBosses = (1 << HarborProgress.InlandBossCount) - 1;

        // Potion pouch caps + shop stage unlock + old-save compatibility.
        Assert(SupplyPack.CarryCap(0) == 99 && SupplyPack.CarryCap(1) == 99 && SupplyPack.CarryCap(2) == 99);
        Assert(SupplyPack.CarryCap(HarborMarket.Tonic) == 5 && SupplyPack.CarryCap(HarborMarket.Elixir) == 2);
        Assert(SupplyPack.CarryCap(HarborMarket.Whetstone) == 2 && SupplyPack.CarryCap(HarborMarket.Ward) == 2 && SupplyPack.CarryCap(HarborMarket.Draught) == 2);
        var pouch = new SupplyPack();
        Assert(pouch.AddCapped(HarborMarket.Tonic, 10) == 5 && pouch.FullForCarry(HarborMarket.Tonic));
        Assert(pouch.AddCapped(HarborMarket.Elixir, 10) == 2 && pouch.FullForCarry(HarborMarket.Elixir));
        var legacyPack = new SupplyPack { tonics = 25, elixirs = 12 };
        Assert(legacyPack.Valid && legacyPack.FullForCarry(HarborMarket.Tonic) && legacyPack.AddCapped(HarborMarket.Tonic, 1) == 0);
        var early = new HarborProgress { journey = true, stage = HarborProgress.Kiln };
        Assert(HarborMarket.AvailableInShop(HarborMarket.Tonic, early) && !HarborMarket.AvailableInShop(HarborMarket.Elixir, early));
        var relit = new HarborProgress { journey = true, stage = HarborProgress.Complete };
        Assert(HarborMarket.AvailableInShop(HarborMarket.Elixir, relit));
        Assert(HarborMarket.AvailableInShop(HarborMarket.Elixir, new HarborProgress { journey = false }));
    }
}
