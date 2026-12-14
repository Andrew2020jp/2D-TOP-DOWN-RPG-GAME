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
    static void Main()
    {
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
        Assert(build.Maxed && build.Level==37 && build.HealthBonus==12 && build.StaminaBonus==6 && build.AttackBonus==6);
        Assert(build.MaxMana==90 && build.Regen==6f && build.CooldownScale==.64f && build.GuardPercent==36);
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
        BossBuffs();
        Districts();
        Console.WriteLine("PASS " + checks + " checks across leveling, story, resources, districts, requests and rewards.");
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

            var direct = new HarborProgress();
            Assert(direct.TryOpenChest(i, true, out reward) && reward && direct.Valid);
            Assert(!direct.TryOpenChest(i, false, out reward) && !reward);
            Assert(direct.chests == (1 << i) && direct.brokenChests == direct.chests);
        }
        var old = new HarborProgress { chests = 63 };
        Assert(old.Valid && old.TryOpenChest(2, true, out bool awarded) && !awarded);
        Assert(!new HarborProgress { brokenChests = 1 }.Valid);
        Assert(!new HarborProgress { chests = 64 }.Valid);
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
}
