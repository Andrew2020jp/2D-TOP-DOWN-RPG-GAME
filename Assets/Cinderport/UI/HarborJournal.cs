using System;
using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        static string Chapter(HarborProgress p)
        {
            if (p.NeedsSupplies) return "1.1   The old ferry";
            if (p.NeedsLetter) return "1.1   A letter that rings";
            if (p.NeedsChart) return "1.1   A needle for Nessa";
            if (p.NeedsPip) return "1.2   Lantern Night";
            if (p.stage==0) return "1.2   One flash offshore";
            if (p.stage==1) return "1.2   A living coal";
            if (p.NeedsLens) return "1.3   The clockmaker's glass";
            if (p.stage==2) return "1.3   Through salt water";
            if (p.stage==3) return "1.4   A light for the Gull";
            if (p.OnWatch) return p.watchAwake ? "1.8   The voice below" : p.atollLanded ? "1.7   Last Watch Atoll" : "1.6   The missing pilot";
            if (p.bellmawFreed && p.stage==HarborProgress.Inland) return "1.9   On the home tide";
            if (p.stage==HarborProgress.Inland) return p.AllInlandCleared ? "1.5   The morning post" :
                p.journey ? "1.5   Five letters" : "1.5   The inland charter";
            if (p.stage>=HarborProgress.Legend) return p.journey ? "1.9   Two bells together" : "1.6   The old roads restored";
            return p.journey ? "1.4   The long way home" : "1.4   The beacon relit";
        }

        static string Diary(HarborProgress p)
        {
            if (p.NeedsSupplies) return "Orin asked me for two lengths of fallen wood to patch his ferry. The white flowers by the path are river mint. He says a single sprig makes the cold mornings easier.";
            if (p.NeedsLetter) return "The duck watched us the whole time. On the far side of the pond I heard a bell. Orin laughed and said the mail must be here.";
            if (p.NeedsChart) return "Pip sent me a bell and a place at his table for Lantern Night. Nessa needs two pieces of ore to fix the ferry compass. The east road curves around the hedges.";
            if (p.NeedsPip) return "We found our way through the fog. There's warm bread at the market and a whole fleet of paper boats. I promised Pip I'd meet him by the lighthouse at dusk.";
            if (p.stage==0) return p.journey ?
                "Once means help. Twice means home. We waited in the rain and counted, but the second flash never came. Captain Mara is organizing a rescue up on the square." :
                "The lamps on the quay are lit, but there's no beam from the tower. Captain Mara has a job for anyone willing to make the crossing.";
            if (p.stage==1) return "There's a coal in the Warden's chest that burns even in the rain. Beyond the west gate, the spirits guard two seals. Light the north one first, then the south.";
            if (p.NeedsLens) return "Pip kept the coal alive in the palm of a borrowed glove. Our lens cracked in the storm. Take the ferry to Bell Ruins, through the west arch, then up to Fen's house.";
            if (p.stage==2) return p.journey ?
                "Fen wrapped the glass in an old tide table. Only the Oracle's water can wash away the salt inside it. The east gate leads to the seals of Saltwind Reach." :
                "The western smoke is lifting. The Tide Oracle still drives waves against the pier. Take the east gate and follow the seals across Saltwind Reach.";
            if (p.stage==3) return "The water in the glass is perfectly still. Captain Mara is waiting at the harbor office. I can hear a little bell in my pocket.";
            if(p.OnWatch) return WatchDiary(p);
            if(p.bellmawFreed && p.stage==HarborProgress.Inland)
                return "The tide has carried Nia's red sail safely through. I can still feel the bell in my ribs. Mara has my crest in Bell Square, and I owe Pip two rings.";
            if (p.stage==HarborProgress.Inland)
            {
                string found = "So far I have recovered "+p.InlandCount+" of 5.";
                if (p.AllInlandCleared) return "All five relics are in my pack. Mara is waiting in Bell Square. " +
                    (p.ReplyCount==HarborProgress.InlandBossCount ? "And look at that. A reply in every pocket." :
                    p.journey ? "I can carry the rest of the post another day." : "I can hear the market from here.");
                if (p.journey) return "The Gull took the reef because the post carts couldn't get through. Each relic I recover lights one road. "+p.InlandCount+" of 5 are open. "+RoadMail(p);
                return "Mara's charter names five keeps along the old inland roads. Each keeper hoards a relic that once kept the roads safe. "+found;
            }
            if (p.journey && p.stage>=HarborProgress.Legend)
            {
                if (p.Replied(4)) return "Two tugs on a thread, the very same signal Pip uses at sea. Who was on the other bank that night? I'll keep Linn's reply tucked inside my chart.";
                return "I have a season ticket on the morning ferry. Nobody asks where I'm going. There is still a letter for Linn, the courier who brought me Pip's little bell.";
            }
            if (p.stage>=HarborProgress.Legend) return "Five relics rest in the harbor office. The waystones glow, carts roll inland, and Pip rings the bell twice for every traveler who comes home.";
            if (!p.journey) return "The beacon burns again and both shores are calm. Captain Mara has been studying an old inland map, and she has asked for me by name.";
            return "The Gull is safe. The mail had to come by sea because five roads are shut. Captain Mara has the postbag in Bell Square.";
        }

        static string RoadMail(HarborProgress p)
        {
            if (!p.journey || p.stage!=HarborProgress.Inland || p.AllInlandCleared) return "";
            int id=HarborMarket.InlandIdForScene(HarborPlaces.NextKeep(p));
            if (id<0) return "";
            var letter=HarborMail.Routes[id];
            return HarborPeople.Name(letter.recipient)+" is waiting for a letter from "+HarborPeople.Name(letter.sender)+".";
        }

        void Journal()
        {
            journalSelection=0;
            Book(page==Page.Pause?(Action)Pause:Play);
        }
        void Book(Action close)
        {
            Begin(Page.Journal,close);
            var p=game.Progress;
            var frame=Frame(root,0,0,1030,600);
            Label(frame,"Travel journal   /   Chapter 1",-216,238,484,60,33,Gold,TextAnchor.MiddleLeft,true);
            Label(frame,HarborPlaces.Name(game.SceneName),238,238,433,53,21,Cream,TextAnchor.MiddleRight,true);
            Panel(frame,0,194,924,2,Edge);
            Panel(frame,54,15,2,320,Edge);
            Label(frame,Chapter(p),-211,146,488,54,28,Mint,TextAnchor.MiddleLeft,true);
            Label(frame,Diary(p),-211,33,488,151,21,Cream,TextAnchor.MiddleLeft);
            var goal=Panel(frame,-210,-100,488,68,Blue);
            Panel(goal.transform,-242,0,4,68,Gold);
            Label(goal.transform,game.Objective,4,0,451,62,19,Gold,TextAnchor.MiddleLeft,true);
            Label(frame,"The sailing song",282,146,369,50,25,Mint,TextAnchor.MiddleLeft,true);
            int[] singers={7,8,10,18};
            for(int i=0;i<singers.Length;i++)
            {
                int id=singers[i];
                bool met=p.Met(id);
                float y=91-i*46;
                Panel(frame,104,y,11,11,met?Gold:Edge).transform.localRotation=Quaternion.Euler(0,0,45);
                Label(frame,HarborPeople.Name(id),180,y,109,36,19,met?Gold:Cream,TextAnchor.MiddleLeft,true);
                Label(frame,HarborPeople.Location(id),349,y,211,37,17,met?Mint:Grey,TextAnchor.MiddleRight);
            }
            Label(frame,p.songReturned?"Grete knows all four verses.":p.CanReturnSong?"Find Grete in Cinderport.":
                p.Verses+" / 4 verses for Grete in Cinderport",280,-108,367,42,17,p.CanReturnSong?Gold:Grey,TextAnchor.MiddleLeft,true);
            Panel(frame,0,-165,924,2,Edge);
            Action resume=()=>Book(close);
            ActionButton(frame,"Back",-433,-226,90,close,true);
            ActionButton(frame,"Companions "+p.RecruitedCount+"/"+HarborCompanions.Count,-295,-226,166,()=>CompanionsPage(resume));
            ActionButton(frame,"Guests "+p.People+"/"+HarborProgress.FolkCount,-127,-226,150,()=>Guests(resume,0));
            ActionButton(frame,"Map",-5,-226,74,()=>OpenAtlas(resume));
            ActionButton(frame,"Errands",92,-226,100,()=>Errands(resume));
            ActionButton(frame,(p.journey && p.stage>=HarborProgress.Inland ? "Mail " : "Relics ")+p.InlandCount+"/"+HarborProgress.InlandBossCount,226,-226,148,
                ()=>InlandRelics(resume),p.stage==HarborProgress.Inland && p.AllInlandCleared);
            if(p.journey)
                ActionButton(frame,"Memories",392,-226,164,()=>Memories(resume));
            else ActionButton(frame,"Backpack",392,-226,164,()=>Pack(resume));
            Select(journalSelection);
        }

        void LetterBadge(Transform parent,float x)
        {
            var envelope=Panel(parent,x,0,26,17,Gold).transform;
            for(int side=-1;side<=1;side+=2)
                Panel(envelope,side*6,3,15,2,Blue).rectTransform.localRotation=Quaternion.Euler(0,0,side*34);
        }

        internal void CompanionsPage(Action close, int selected=0)
        {
            Begin(Page.People,close);
            var p=game.Progress;
            var frame=Frame(root,0,0,960,600);
            Label(frame,"Companions",-220,242,400,54,32,Gold,TextAnchor.MiddleLeft,true);
            Label(frame,p.RecruitedCount+" / "+HarborCompanions.Count+" recruited",220,242,360,44,20,Mint,TextAnchor.MiddleRight,true);
            Panel(frame,0,200,860,2,Edge);
            for(int i=0;i<HarborCompanions.Count;i++)
            {
                var profile=HarborCompanions.All[i];
                bool met=p.Recruited(i);
                bool following=p.Following(i);
                var row=Panel(frame,0,122-i*134,860,120,Blue).transform;
                var portrait=Panel(row,-368,0,98,104,met?Color.white:p.Introduced(i)?Hex(0xbfcdeb):Hex(0x090e24),HarborArt.CompanionPortrait(i));
                portrait.preserveAspect=true;
                Label(row,profile.name+(met?"   Lv. "+p.CompanionLevel(i)+"    HP "+p.CompanionHp(i)+"/"+p.CompanionMaxHp(i)+"    DEF "+p.CompanionDefense(i)+"%":"   /   "+profile.role),-95,36,420,32,21,met?Gold:Grey,TextAnchor.MiddleLeft,true);
                if (!met) Label(row,profile.location,-95,8,420,25,15,Mint,TextAnchor.MiddleLeft);
                else for (int j=0;j<3;j++)
                {
                    float x=-290+j*125;
                    Panel(row,x,5,30,30,Color.white,HarborArt.CompanionSkillIcon(i*3+j));
                    Label(row,"Lv. "+p.CompanionRank(i,j),x+54,5,68,26,16,j==2?Gold:Mint,TextAnchor.MiddleLeft,true);
                }
                Label(row,!met ? CandidateHint(i) : p.CompanionHp(i)==0 ? "Rest at camp or a Waylight. Active allies also recover after 8 seconds out of danger." :
                    p.CompanionStory(i)>0 ? HarborCamp.StoryObjective(p,i) : profile.bio,-103,-28,404,46,16,met?Cream:Grey,TextAnchor.MiddleLeft);
                if (met)
                {
                    int id=i, toggleIndex=buttons.Count;
                    ActionButton(row,following?(p.CompanionHp(id)>0?"Following":"Down"):"At home",200,-24,152,()=>{
                        p.SetFollowing(id,!p.Following(id));
                        game.Save();
                        game.RefreshCompanions();
                        CompanionsPage(close,toggleIndex);
                    },following,41).name="CompanionToggle "+i;
                    int cgIndex=buttons.Count;
                    ActionButton(row,"View CG",346,-24,122,()=>ShowCompanionCG(id,()=>CompanionsPage(close,cgIndex)),false,41).name="CompanionCG "+i;
                    int skillsIndex=buttons.Count;
                    ActionButton(row,"Skills",266,25,282,()=>CompanionSkills(id,()=>CompanionsPage(close,skillsIndex)),false,41).name="CompanionSkills "+i;
                }
                else
                {
                    if (p.Introduced(i))
                    {
                        int id=i, noteIndex=buttons.Count;
                        if((p.unreadLetters & 1<<id)!=0)
                        {
                            LetterBadge(row,122);
                        }
                        ActionButton(row,(p.unreadLetters & 1<<id)!=0?"New letter":"Read letter",261,0,216,()=>CandidateLetter(id,()=>CompanionsPage(close,noteIndex)),p.ReadyToJoin(i),43);
                    }
                    else Label(row,"Not yet met",280,0,220,36,18,Grey,TextAnchor.MiddleCenter);
                }
            }
            Label(frame,"Combat XP split among "+p.PartySize+"   /   Includes hero",-125,-246,580,40,17,Mint,TextAnchor.MiddleLeft);
            ActionButton(frame,"Back",310,-246,200,close,true);
            Select(Mathf.Clamp(selected,0,buttons.Count-1));
        }

        string CompanionEffect(int key, int rank)
        {
            var p=game.Progress;
            int power=p.SkillPower(key,rank);
            bool relic=p.HasCompanionRelic(key/3);
            return key switch
            {
                0 => $"Bash for {power} damage and push enemies back.",
                1 => $"Stun nearby enemies for {power} damage.",
                2 => $"+{rank*2+(relic?3:0)} stamina per second during recovery.",
                3 => relic ? $"Twin stars deal {power} and {power-1} damage." : $"Homing star deals {power} damage.",
                4 => $"Slow enemies for {power} damage.",
                5 => $"+{rank*.5f+(relic?.8f:0):0.0} MP per second during recovery.",
                6 => $"Heal {power} HP. Hero gains {p.BellMana(key,rank)} MP"+(relic?" and 15 stamina.":"."),
                7 => $"+{p.BellMana(key,rank)} MP. Repel nearby or hit one foe for {power} damage.",
                _ => $"Hero's Heal restores {rank+(relic?1:0)} extra HP."
            };
        }

        System.Collections.IEnumerator CelebrateSkill(RectTransform icon, int key, int rank)
        {
            var color = CompanionSkillFx.Tint(key);
            var ring = Panel(icon,0,0,1,1,color,BossArt.Ring);
            var sparks = new UnityEngine.UI.Image[rank * 2];
            for (int i=0; i<sparks.Length; i++)
                sparks[i] = Panel(icon,0,0,16,16,color,CompanionSkillFx.Mark(key));
            PlayChime();
            // This menu stops the simulation. Let the reward finish on UI time.
            for (float t=0; t<1 && icon; t+=Time.unscaledDeltaTime/.8f)
            {
                float k = 1 - (1-t)*(1-t);
                float shine = HarborSettings.Flashes ? 1 : .4f;
                icon.localScale = Vector3.one * (1 + .14f * Mathf.Sin(Mathf.PI * Mathf.Min(1,t*2)));
                ring.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(56,108,k);
                ring.color = InlandCombat.A(color, (1-k) * shine);
                for (int i=0; i<sparks.Length; i++)
                {
                    float angle = Mathf.PI*2*i/sparks.Length + k*.7f;
                    sparks[i].rectTransform.anchoredPosition = new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)) * (26 + k*25);
                    sparks[i].color = InlandCombat.A(Color.Lerp(color,Color.white,shine*.5f), 1-t*t);
                }
                yield return null;
            }
            if (!icon) yield break;
            icon.localScale = Vector3.one;
            Destroy(ring.gameObject);
            foreach (var spark in sparks) Destroy(spark.gameObject);
        }

        void CompanionSkills(int id, Action back, int selected=0, int upgraded=-1)
        {
            Begin(Page.People,back);
            var p=game.Progress;
            var frame=Frame(root,0,0,970,620);
            Panel(frame,-400,246,78,86,Color.white,HarborArt.CompanionPortrait(id)).preserveAspect=true;
            int lv=p.CompanionLevel(id), floor=HarborProgress.XpAtLevel(lv);
            int xp=p.CompanionXp(id)-floor, goal=HarborProgress.XpAtLevel(lv+1)-floor;
            string progress=lv==p.LevelCap?"Chapter cap":xp+" / "+goal+" XP";
            Label(frame,HarborCompanions.All[id].name+"    Lv. "+lv,-190,265,310,40,28,Gold,TextAnchor.MiddleLeft,true);
            Label(frame,progress,98,265,248,32,19,Mint,TextAnchor.MiddleRight,true);
            Panel(frame,98,242,248,5,Blue);
            float width=lv==p.LevelCap?248:248f*xp/goal;
            if(width>0) Panel(frame,-26+width/2,242,width,5,Mint);
            string stats=(p.WonDepth(id)?"Trial +1   ":"")+(p.HasCompanionRelic(id)?"Relic   ":"")+
                (p.CampMealAttackBonus>0 ? $"Meal +{p.CampMealAttackBonus}" : "");
            Label(frame,$"HP {p.CompanionHp(id)}/{p.CompanionMaxHp(id)}     DEF {p.CompanionDefense(id)}%     "+stats,
                -62,218,566,30,17,Mint,TextAnchor.MiddleLeft);
            Label(frame,GoldNow+" G",330,266,200,38,22,Gold,TextAnchor.MiddleRight,true);
            Label(frame,p.skillDust+" Skill dust",330,225,200,32,18,Mint,TextAnchor.MiddleRight,true);
            Panel(frame,0,195,874,2,Edge);
            for(int j=0;j<3;j++)
            {
                int slot=j, key=id*3+slot, rank=p.CompanionRank(id,slot);
                string title=HarborCompanions.SkillNames[key];
                int cost=HarborProgress.TrainingCost(rank);
                var row=Panel(frame,0,121-j*133,876,120,Blue).transform;
                Color tone = CompanionSkillFx.Tint(key);
                if (rank > 1) Panel(row,-374,4,121,110,InlandCombat.A(tone, rank == 3 ? .57f : .32f),BossArt.SoftDisc);
                var icon = Panel(row,-374,5,82,82,Color.white,HarborArt.CompanionSkillIcon(key));
                for (int pip=0; pip<3; pip++)
                    Panel(row,-390+16*pip,-44,8,8,pip<rank ? tone : Edge).rectTransform.localRotation = Quaternion.Euler(0,0,45);
                if (upgraded == slot) StartCoroutine(CelebrateSkill(icon.rectTransform,key,rank));
                Label(row,title+"    Lv. "+rank+" / 3",-65,31,500,35,23,Cream,TextAnchor.MiddleLeft,true);
                Label(row,CompanionEffect(key,rank),-65,-3,500,30,18,Cream,TextAnchor.MiddleLeft);
                float cooldown=slot==0?HarborCompanions.ActionCooldown(id,lv):HarborCompanions.SecondaryCooldown;
                Label(row,slot==2?"PASSIVE":$"AUTO  {slot+1}     /     {cooldown:0.##}s cooldown",-65,-36,500,26,16,slot==2?Gold:Mint,TextAnchor.MiddleLeft,true);
                int dust=HarborProgress.DustCost(rank);
                string price=cost+" G + "+dust+" dust";
                if(cost==0 || cost>GoldNow || dust>p.skillDust)
                {
                    Label(row,cost==0?"Max level":"Need "+price,317,0,218,42,17,cost==0?Gold:Grey);
                    continue;
                }
                int focusIndex=buttons.Count;
                Action refresh=()=>CompanionSkills(id,back,focusIndex);
                ActionButton(row,price,317,0,202,()=>{
                    Confirm(title+"   Lv. "+(rank+1),"Now   "+CompanionEffect(key,rank)+"\nNext   "+CompanionEffect(key,rank+1)+"\n"+price,"Upgrade",()=>{
                        var bank=EconomyManager.Instance;
                        if (bank && p==game.Progress && p.Train(id,slot,rank,bank.SpendGold))
                        {
                            game.Save();
                            CompanionSkills(id,back,focusIndex,slot);
                        }
                        else refresh();
                    },refresh);
                },true).name="Train "+slot;
            }
            Label(frame,!p.Following(id)?"At home   /   Skills inactive":p.FightingFit(id)?HarborCompanions.All[id].role+"   /   Skills active":"Down   /   Hold "+HarborSettings.UseHint+" nearby to help",-270,-253,320,34,17,Grey,TextAnchor.MiddleLeft);
            int movesIndex=buttons.Count;
            ActionButton(frame,"Moves",-24,-253,140,()=>CompanionMoves(id,()=>CompanionSkills(id,back,movesIndex)));
            int guideIndex=buttons.Count;
            ActionButton(frame,"Monster drops",160,-253,200,()=>DropGuide(()=>CompanionSkills(id,back,guideIndex)));
            ActionButton(frame,"Back",353,-253,158,back);
            Select(Mathf.Min(selected,buttons.Count-1));
        }

        void DropGuide(Action back)
        {
            Begin(Page.People,back);
            var frame=Frame(root,0,0,960,610);
            Label(frame,"Monster drops",-210,247,430,50,32,Gold,TextAnchor.MiddleLeft,true);
            Label(frame,game.Progress.skillDust+" Skill dust",260,247,320,38,21,Mint,TextAnchor.MiddleRight,true);
            string[] rows={
                "Ghosts / wandering spirits|Ectoplasm",
                "Bell Ruins / Waystone Hall|Chitin",
                "Briar Hollow / Briar Keep|Spark",
                "Other slimes / grape creatures|Slime gel",
                "Other field enemies|Chitin",
                "Causeway / Reach scouts|Chitin / Ectoplasm",
                "Seal keepers|Route material + Cinder shard",
                "Kiln / Tide / Magistrate|Spark / Ectoplasm / Ectoplasm",
                "Slime King / Briar Sovereign|Slime gel",
                "Crystal Warden / Brood Weaver|Chitin"
            };
            for(int i=0;i<rows.Length;i++)
            {
                var parts=rows[i].Split('|');
                var row=Panel(frame,0,191-37*i,862,34,i%2==0?Blue:Ink).transform;
                Label(row,parts[0],-230,0,370,32,17,Cream,TextAnchor.MiddleLeft);
                Label(row,parts[1],106,0,316,32,17,Mint,TextAnchor.MiddleLeft);
                Label(row,"+"+(i<6?1:i==6?3:6)+" dust",351,0,122,32,17,Gold,TextAnchor.MiddleRight);
            }
            Label(frame,"Ghosts always drop ectoplasm. Bosses give 3 materials, 3 Cinder shards and 1 Boss core.",0,-190,865,36,17,Cream);
            ActionButton(frame,"Back",0,-250,200,back,true);
            Select(0);
        }

        void Errands(Action close)
        {
            Begin(Page.People,close);
            var p=game.Progress;
            var frame=Frame(root,0,0,948,600);
            Label(frame,"Around the harbor",-221,238,395,56,29,Gold,TextAnchor.MiddleLeft,true);
            Label(frame,"Salvage   "+p.Salvaged+" / "+HarborProgress.ChestCount,74,237,182,42,18,p.Salvaged==HarborProgress.ChestCount?Gold:Mint);
            Label(frame,"Districts   "+p.VisitedCount+" / "+HarborProgress.DistrictCount,303,237,226,44,18,Mint,TextAnchor.MiddleRight,true);
            Panel(frame,0,196,840,2,Edge);
            for (int i=0;i<HarborErrand.All.Length;i++)
            {
                var job=HarborErrand.All[i];
                int id=job.citizen;
                bool done=job.Done(p), ready=job.Ready(p,game.Bag);
                var row=Panel(frame,0,143-i*85,842,77,Blue).transform;
                var portrait=Panel(row,-374,0,68,69,Color.white,HarborArt.Resident(id));
                portrait.preserveAspect=true;
                HarborGaze.Portrait(portrait,id);
                Label(row,job.title,-185,15,283,39,20,Gold,TextAnchor.MiddleLeft,true);
                Label(row,HarborPeople.Name(id)+"   /   "+HarborPeople.Location(id),-165,-16,323,33,18,Cream,TextAnchor.MiddleLeft);
                Label(row,done ? "Delivered" : job.cost,65,0,177,50,18,done ? Mint:Cream);
                Label(row,done?"Complete":ready?"Ready to deliver":"Gather supplies",278,0,232,45,19,done || ready ? Mint:Grey,TextAnchor.MiddleRight,true);
            }
            Label(frame,p.passportReward ? "Doran signed your travel book in Bell Square." :
                "Visit every district, then meet Doran in Bell Square.",-124,-200,598,38,18,Mint,TextAnchor.MiddleLeft);
            Label(frame,p.wish!=0 ? "On my paper boat    /    "+HarborPeople.Wishes[p.wish] :
                "Finch folds paper boats at South Pier.",-124,-239,598,38,18,Cream,TextAnchor.MiddleLeft);
            ActionButton(frame,"Back",322,-245,210,close,true,40);
            ActionButton(frame,"Wish lights "+p.LightsRead+"/"+HarborProgress.WishLightCount,322,-197,210,
                ()=>WishBook(()=>Errands(close),Mathf.Max(0,HarborWorld.FirstWishLight(game.SceneName))/10),false,40);
            Select(0);
        }

        void WishBook(Action close,int sheet)
        {
            Begin(Page.People,close);
            var p=game.Progress;
            var frame=Frame(root,0,0,960,604);
            Label(frame,"Wish lights    "+p.LightsRead+" / "+HarborProgress.WishLightCount,-239,241,378,54,29,Gold,TextAnchor.MiddleLeft,true);
            Label(frame,"Find both notes in any order.    +"+HarborProgress.WishGold+" gold    +"+HarborProgress.WishDust+" skill dust",
                189,241,478,48,18,Mint,TextAnchor.MiddleRight);
            Panel(frame,0,202,854,2,Edge);
            for (int i=0; i<5; i++)
            {
                int index=sheet*5+i;
                var pair=HarborWorld.WishPairs[index];
                var row=Panel(frame,0,156-i*78,854,70,Blue).transform;
                bool complete=p.HasReadLight(index*2) && p.HasReadLight(index*2+1);
                Label(row,pair.map,-317,0,186,42,20,complete ? Gold : Cream,TextAnchor.MiddleLeft,true);
                for (int side=0; side<2; side++)
                {
                    bool read=p.HasReadLight(index*2+side);
                    int y=side==0 ? 15 : -15;
                    Label(row,side==0 ? "Wish" : "Reply",-182,y,70,30,17,side==0 ? Gold : Mint,TextAnchor.MiddleLeft,true);
                    Label(row,read ? pair.Line(side) : pair.Hint(side),132,y,554,30,18,read ? Cream : Grey,TextAnchor.MiddleLeft);
                }
            }
            ActionButton(frame,"Back",-326,-238,202,close,true);
            if (game.World && game.World.TryWishTarget(out int note,out _) && note/10==sheet)
                ActionButton(frame,(note&1)==0 ? "Show wish on map" : "Show reply on map",0,-238,300,()=>MapWish(note));
            else Label(frame,(sheet+1)+"   /   2",0,-238,118,42,19,Cream);
            ActionButton(frame,sheet==0 ? "Next" : "Previous",326,-238,202,()=>WishBook(close,1-sheet));
            Select(0);
        }

        // The five keeps of Chapter 1.5: keeper, relic, road and status.
        void InlandRelics(Action close, int selected=0)
        {
            Begin(Page.People,close);
            var p=game.Progress;
            var frame=Frame(root,0,0,948,600);
            bool post = p.journey && p.stage>=HarborProgress.Inland;
            Label(frame,post ? "Inland mail   /   "+p.ReplyCount+(p.ReplyCount==1?" reply":" replies") : "The inland relics",-177,238,481,56,30,Gold,TextAnchor.MiddleLeft,true);
            Label(frame,"Roads open   "+p.InlandCount+" / "+HarborProgress.InlandBossCount,274,237,285,44,20,Mint,TextAnchor.MiddleRight,true);
            Panel(frame,0,200,840,2,Edge);
            bool chartered=p.stage>=HarborProgress.Inland;
            for (int i=0;i<HarborMarket.InlandBosses.Length;i++)
            {
                var boss=HarborMarket.InlandBosses[i];
                bool done=p.InlandCleared(boss.id);
                var row=Panel(frame,0,150-i*80,842,72,Blue).transform;
                Panel(row,-395,0,15,15,done?Gold:Edge).transform.localRotation=Quaternion.Euler(0,0,45);
                Label(row,boss.title,-215,14,300,32,20,done?Gold:Cream,TextAnchor.MiddleLeft,true);
                Label(row,"Relic   /   "+boss.relic,-215,-15,300,28,17,done?Mint:Grey,TextAnchor.MiddleLeft);
                if (post && done)
                {
                    int key = boss.id, index = buttons.Count;
                    var letter = HarborMail.Routes[key];
                    Label(row,letter.title,104,14,312,30,19,Cream,TextAnchor.MiddleLeft,true);
                    Label(row,"To "+HarborPeople.Name(letter.recipient)+"   /   "+HarborPeople.Location(letter.recipient),
                        104,-14,312,28,16,Mint,TextAnchor.MiddleLeft);
                    ActionButton(row,p.Replied(key) ? "Reply" : "Letter",337,0,129,
                        ()=>ReadLetter(key,()=>InlandRelics(close,index)),!p.Replied(key),46).name="Post "+key;
                }
                else
                {
                    Label(row,boss.route.Replace(" -> ","  >  "),108,0,320,60,16,Cream,TextAnchor.MiddleLeft);
                    Label(row,post ? "For "+HarborPeople.Name(HarborMail.Routes[boss.id].recipient) :
                        done?"Recovered":chartered?"Active":"Sealed",342,0,127,40,18,
                        done?Mint:chartered?Gold:Grey,TextAnchor.MiddleRight,true);
                }
            }
            string note=!chartered ? "Light the beacon, then take Captain Mara's inland charter." :
                p.stage>=HarborProgress.Legend && post ? (p.ReplyCount==HarborProgress.InlandBossCount ?
                    "A full postbag. Pip wants to hear them all again." : "Deliver letters at your own pace. The ferry runs all day.") :
                p.stage>=HarborProgress.Legend ? "Every relic is home. The old roads are restored." :
                p.OnWatch ? p.WatchGoal : p.AllInlandCleared ? "All five roads open! Return to Captain Mara." :
                post ? "Light a road to read its letter. Delivering mail is optional." :
                "Recover each relic, then return to Captain Mara.";
            Label(frame,note,-198,-246,450,40,18,p.AllInlandCleared?Gold:Mint,TextAnchor.MiddleLeft,true);
            ActionButton(frame,"Gallery   "+HarborAftermath.UnlockedCount(p)+" / "+HarborAftermath.Count,135,-246,178,
                ()=>VictoryGallery(()=>InlandRelics(close,selected)));
            ActionButton(frame,"Back",330,-246,178,close,true);
            Select(selected);
        }

        void ReadLetter(int route, Action back, bool focusScene=false)
        {
            Begin(Page.People,back);
            var mail=HarborMail.Routes[route];
            var keeper=HarborMarket.InlandBosses[route];
            bool replied=game.Progress.Replied(route);
            var frame=Frame(root,0,0,904,556);
            Label(frame,"THE GULL    /    INLAND MAIL",-206,222,382,36,17,Mint,TextAnchor.MiddleLeft,true);
            Label(frame,keeper.relic+"   /   "+keeper.scene,184,222,429,36,17,Gold,TextAnchor.MiddleRight,true);
            var paper=Panel(frame,0,13,794,346,Hex(0xf5e3be)).transform;
            Panel(paper,-384,0,4,344,Hex(0xd4a681));
            Label(paper,mail.title,-12,129,685,55,29,Ink,TextAnchor.MiddleLeft,true);
            Panel(paper,0,95,714,2,Hex(0xd6bc95));
            void Note(int person, string text, float y)
            {
                var portrait=Panel(paper,-295,y,102,105,Color.white,HarborArt.Resident(person));
                portrait.preserveAspect=true;
                HarborGaze.Portrait(portrait,person);
                Label(paper,HarborPeople.Name(person)+"    /    "+HarborPeople.Location(person),
                    58,y+36,557,25,16,Hex(0x914630),TextAnchor.MiddleLeft,true);
                Label(paper,text,58,y-11,557,79,20,Ink,TextAnchor.MiddleLeft);
            }
            Note(mail.sender,mail.message,32);
            Panel(paper,0,-33,714,2,Hex(0xd6bc95));
            int recipient=mail.recipient;
            if (replied) Note(recipient,mail.reply,-98);
            else
            {
                Label(paper,"To "+HarborPeople.Name(recipient)+"    /    "+HarborPeople.Location(recipient),
                    0,-80,672,36,21,Ink,TextAnchor.MiddleLeft,true);
                Label(paper,"Talk to "+HarborPeople.Name(recipient)+" and choose Take reply.",
                    0,-117,672,37,19,Hex(0x774433),TextAnchor.MiddleLeft);
            }
            Label(frame,replied && recipient==HarborProgress.Linn ? "A thread hangs north of the Old Crossing ferry." :
                replied ? "Reply filed in the harbor office." : "Folded into the pocket where Pip's bell used to be.",
                -195,-210,404,48,18,replied?Mint:Cream,TextAnchor.MiddleLeft);
            ActionButton(frame,"Back",310,-210,174,back,true);
            if(replied)
                ActionButton(frame,"View scene",118,-210,178,
                    ()=>Show(ReplyPicture(route),()=>ReadLetter(route,back,true),"Back to letter"));
            Select(replied && focusScene ? 1 : 0);
        }

        void Memories(Action close) => MemoryGallery(close,0);

        void MemoryGallery(Action close,int selected)
        {
            Begin(Page.People,close);
            var p=game.Progress;
            var frame=Frame(root,0,0,1180,630);
            Label(frame,"Chapter 1   /   Memories",0,257,820,56,32,Gold,TextAnchor.MiddleCenter,true);
            Label(frame,"The crossing",-377,199,350,36,20,Mint,TextAnchor.MiddleCenter,true);
            Label(frame,"The light and the roads",0,199,350,36,20,Mint,TextAnchor.MiddleCenter,true);
            Label(frame,"Replies   "+p.ReplyCount+" / "+HarborMail.Routes.Length,377,199,350,36,20,Mint,TextAnchor.MiddleCenter,true);
            // Only earned memories take a row. Keep one illustrated hint in the space left over.
            int[] rows=new int[3];
            void Bookmark(int column,int item,string hint)
            {
                int left=6-rows[column];
                if(left==0) return;
                float height=left*58-9;
                var card=Panel(frame,(column-1)*377,-144+(left-1)*29,354,height,Blue).transform;
                if(left==1)
                {
                    Label(card,hint,0,0,334,41,17,Grey);
                    return;
                }
                float size=Mathf.Min(104,height-61);
                Panel(card,0,22,size,size,Color.white,HarborArt.Supply(item)).preserveAspect=true;
                Label(card,hint,0,-size*.5f-6,324,47,17,Cream);
            }
            void SceneButton(int column,string label,bool known,Shot[] sequence,int recipient=-1)
            {
                if(!known) return;
                float x=(column-1)*377,y=146-rows[column]++*58;
                int index=buttons.Count;
                var button=ActionButton(frame,label,x,y,354,
                    ()=>Show(sequence,()=>MemoryGallery(close,index),"Back to memories"));
                if(recipient<0) return;
                var title=button.GetComponentInChildren<TMPro.TMP_Text>().rectTransform;
                title.anchoredPosition=new Vector2(21,1);
                title.sizeDelta=new Vector2(285,44);
                var face=Panel(button.transform,-148,0,41,42,Color.white,HarborArt.Resident(recipient));
                face.preserveAspect=true;
                HarborGaze.Portrait(face,recipient);
            }
            SceneButton(0,"1.1   A forest morning",true,Morning);
            SceneButton(0,"1.1   The first passenger",p.mended,FerryPatch);
            SceneButton(0,"1.1   Pip's letter",p.letter,Dispatch);
            SceneButton(0,"1.1   A needle for Nessa",p.chart,FixedCompass);
            SceneButton(0,"1.2   Lantern Night",p.sawStorm,Opening);
            SceneButton(0,"1.2   West Kiln",p.stage>=HarborProgress.Kiln,KilnOrders);
            SceneButton(1,"1.3   A borrowed glove",p.stage>=HarborProgress.Shrine,SavedCoal);
            SceneButton(1,"1.3   The clockmaker's glass",p.lens,SpareGlass);
            SceneButton(1,"1.3   Through salt water",p.stage>=HarborProgress.Collect,ClearGlass);
            SceneButton(1,"1.4   Homecoming",p.stage>=HarborProgress.Complete,BeaconRelit);
            SceneButton(1,"1.5   Five letters",p.stage>=HarborProgress.Inland,InlandCharter);
            SceneButton(1,"1.9   Two bells together",p.stage>=HarborProgress.Legend,LanternNight());
            for(int i=0;i<HarborMail.Routes.Length;i++)
            {
                if(!p.Replied(i)) continue;
                var mail=HarborMail.Routes[i];
                SceneButton(2,mail.title,true,ReplyPicture(i),mail.recipient);
            }
            Bookmark(0,4,"Each stop adds a memory.");
            Bookmark(1,8,p.stage<HarborProgress.Kiln ? "The journey continues across the bay." :
                "Follow the main quest to see more.");
            Bookmark(2,5,p.ReplyCount==HarborMail.Routes.Length ? "Every letter has an answer." :
                "Collect a reply to see its story.");
            Panel(frame,0,-193,1112,2,Edge);
            Label(frame,"Story scenes   "+(rows[0]+rows[1])+" / 12",431,257,263,42,18,Mint,TextAnchor.MiddleRight,true);
            int gallery=buttons.Count;
            ActionButton(frame,"Victory gallery   "+HarborAftermath.UnlockedCount(p)+" / "+HarborAftermath.Count,-377,-247,354,
                ()=>VictoryGallery(()=>MemoryGallery(close,gallery)));
            int extra=buttons.Count;
            ActionButton(frame,"Voyage and side stories",0,-247,354,
                ()=>SideMemories(()=>MemoryGallery(close,extra)));
            ActionButton(frame,"Back",377,-247,354,close,true);
            Select(selected);
        }

        void VictoryGallery(Action close,int selected=0,int pageIndex=0)
        {
            Begin(Page.People,close);
            var p=game.Progress;
            int unlocked=HarborAftermath.UnlockedCount(p);
            var frame=Frame(root,0,0,1260,656);
            Label(frame,"Chapter 1    /    Boss gallery",-191,272,592,54,32,Gold,TextAnchor.MiddleLeft,true);
            Label(frame,unlocked+" / "+HarborAftermath.Count+" defeated",340,272,280,44,21,Mint,TextAnchor.MiddleRight,true);
            const int perPage=9;
            int last=(HarborAftermath.Count-1)/perPage;
            int first=pageIndex*perPage;
            for(int i=first;i<Mathf.Min(first+perPage,HarborAftermath.Count);i++)
            {
                int slot=i-first;
                var entry=HarborAftermath.All[i];
                bool won=HarborAftermath.Unlocked(p,i);
                bool secret=i>=HarborAftermath.SecretOffset && i<HarborAftermath.TrialOffset;
                float x=(slot%3-1)*390, y=161-(slot/3)*155;
                string name=BossTitle(i);
                var card=Panel(frame,x,y,375,145,Ink).rectTransform;
                if(won)
                {
                    Panel(card,-101,25,145,82,Color.white,HarborArt.Full(entry.art)).preserveAspect=true;
                    Label(card,name,76,40,202,36,18,Gold,TextAnchor.MiddleCenter,true);
                    Label(card,entry.place,76,10,202,25,16,Cream);
                    int id=i, focusIndex=buttons.Count;
                    ActionButton(card,"Replay   /   "+entry.title,0,-44,357,
                        ()=>ShowAftermath(id,()=>VictoryGallery(close,focusIndex,pageIndex)),false,42).name="Aftermath "+i;
                }
                else
                {
                    bool concealed=i==HarborAftermath.Bellmaw && !p.watchAwake;
                    if(secret)
                        Panel(card,0,20,81,73,Hex(0x414663),HarborArt.Full(i==7?"CopperHeart":"MoonEater")).preserveAspect=true;
                    else Label(card,concealed ? "An unanswered call" : i==HarborAftermath.Knight ? "A candle on the water" : name,
                        0,17,340,46,19,Cream,TextAnchor.MiddleCenter,true);
                    string place=secret ? "Hidden guardian" : i==HarborAftermath.Knight ? "Old Crossing   /   West of the ferry" :
                        concealed && !p.atollLanded ? "Beyond the fog" : entry.place;
                    Label(card,place,0,-35,346,38,16,Grey);
                }
            }
            Label(frame,(pageIndex+1)+" / "+(last+1),-245,-269,104,44,20,Gold);
            if(pageIndex>0) ActionButton(frame,"Previous page",-442,-269,234,()=>VictoryGallery(close,0,pageIndex-1),false,44);
            ActionButton(frame,"Back",0,-269,232,close,true,44);
            if(pageIndex<last) ActionButton(frame,"Next page",442,-269,234,()=>VictoryGallery(close,0,pageIndex+1),false,44);
            Select(Mathf.Clamp(selected,0,buttons.Count-1));
        }

        void Guests(Action close,int spread)
        {
            Begin(Page.People,close);
            var frame=Frame(root,0,0,1084,630);
            var p=game.Progress;
            Label(frame,"Guest book",-260,254,440,59,34,Gold,TextAnchor.MiddleLeft,true);
            Label(frame,p.People+" of "+HarborProgress.FolkCount+" travelers met",252,252,456,48,21,Cream,TextAnchor.MiddleRight,true);
            for(int i=0;i<6;i++)
            {
                int id=spread*6+i;
                bool known=p.Met(id);
                var person=HarborPeople.All[id];
                var card=Panel(frame,i%2==0?-248:248,140-i/2*135,478,124,Blue);
                var portrait=Panel(card.transform,-183,0,94,105,known?Color.white:Hex(0x090e24),HarborArt.Resident(id));
                portrait.preserveAspect=true;
                if(known) HarborGaze.Portrait(portrait,id);
                Label(card.transform,known?person.name:"?",-53,38,148,32,21,known?Gold:Grey,TextAnchor.MiddleLeft,true);
                Label(card.transform,HarborPeople.Location(id),117,38,201,34,16,Mint,TextAnchor.MiddleRight);
                string quote=known ? (p.stage>=HarborProgress.Complete ? person.after:person.before) : "Look for the "+person.role.ToLowerInvariant()+".";
                Label(card.transform,quote,44,-15,345,66,16,known?Cream:Grey,TextAnchor.MiddleLeft);
            }
            const int spreads=HarborProgress.FolkCount/6;
            ActionButton(frame,"<   Previous",-384,-237,208,()=>Guests(close,(spread+spreads-1)%spreads));
            Label(frame,(spread+1)+"   /   "+spreads,-149,-237,167,52,21,Cream);
            ActionButton(frame,"Next   >",79,-237,208,()=>Guests(close,(spread+1)%spreads));
            ActionButton(frame,"Back",370,-237,223,close,true);
            Select(1);
        }
    }
}
