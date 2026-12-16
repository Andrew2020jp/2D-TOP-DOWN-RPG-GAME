using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Stat = Cinderport.HeroGrowth.Stat;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        static readonly string[] StatNames = { "HP", "Stamina", "Magic", "Attack", "Defense", "Focus" };
        static readonly string[] Benefits = {
            "Raise maximum HP and heal 2 HP.",
            "Raise maximum stamina by 15.",
            "More MP and faster mana recovery.",
            "Increase weapon and lightning damage.",
            "Reduce damage over successive hits.",
            "Shorten skill cooldowns."
        };

        string StatValue(Stat stat, HeroGrowth build)
        {
            var current = game.Growth;
            switch (stat)
            {
                case Stat.Health:
                    return PlayerHealth.Instance ? (PlayerHealth.Instance.MaxLife - current.HealthBonus + build.HealthBonus).ToString() : "--";
                case Stat.Stamina:
                    return Stamina.Instance ? (Stamina.Instance.MaxStamina - current.StaminaBonus + build.StaminaBonus).ToString() : "--";
                case Stat.Magic: return build.MaxMana + " MP";
                case Stat.Attack:
                    var stats = PlayerStatManager.Instance;
                    float buffs = stats ? stats.attackBuffFlat : 0f;
                    return "+" + (buffs + game.Progress.AttackBonus + build.AttackBonus).ToString("0.#");
                case Stat.Defense: return build.GuardPercent + "%";
                default: return build.HastePercent + "%";
            }
        }

        string LevelHint(HarborWorld.Waylight light)
        {
            if(game.Progress.NeedsChart) return "Repair the compass with Nessa to light the ferry waylights.";
            if(!game.World || game.InArena) return "You can spend XP at a waylight outside the arena.";
            if(game.World.Inside) return "Step outside and visit a signpost to level up.";
            if(light==null) return "Spend XP at a waylight by a ferry, gate or signpost.";
            var delta=light.point-(Vector2)PlayerController.Instance.transform.position;
            return "Level up at the nearest waylight     /     "+light.title+"    "+Bearings[BearingIndex(delta)]+"   "+
                Mathf.CeilToInt(delta.magnitude)+" m";
        }

        void TrackLight(HarborWorld.Waylight light)
        {
            if (game.Area==0)
            {
                ValidateMapPin();
                mapPinLandmark=light.district;
                mapPinSpot=light.district>=0 ? -1 : light.action;
            }
            else
            {
                EnsureFieldCache();
                fieldPinKey=LightKey(light);
                fieldPinLabel="Waylight";
            }
            Play();
            Notify(light.title+" waylight marked on the map.");
        }

        void LevelUp(Action close, int selected = 0, string message = null)
        {
            Begin(Page.Level,close);
            var build = game.Growth;
            var p = game.Progress;
            int levelCap = p.LevelCap, statCap = p.StatCap;
            bool atLevelCap = game.AtLevelCap;
            bool ready = game.LevelReady;
            var frame = Frame(root,0,0,884,620);
            bool here=game.CanLevelHere;
            var light=game.World ? game.World.NearestLight(here) : null;
            Label(frame,here && !atLevelCap ? "Level up" : "Character", -247,250,282,58,37,Gold,TextAnchor.MiddleLeft,true);
            string level = "Lv. " + build.Level + (build.Level > levelCap ? "" : " / " + levelCap);
            if (!atLevelCap) level += "   >   " + (build.Level + 1);
            Label(frame,level,1,249,254,50,24,Cream,TextAnchor.MiddleCenter,true);
            string points = build.Maxed ? "Max level" : atLevelCap ? "Ch. " + p.Chapter + " cap (" + build.experience + " XP)" : build.experience + " / " + build.Price + " XP";
            Label(frame,points,264,249,260,50,22,ready ? Mint : Cream,TextAnchor.MiddleRight,true);
            Panel(frame,0,209,778,8,Edge);
            float width = atLevelCap ? 778 : 778 * Mathf.Clamp01((float)build.experience / build.Price);
            Panel(frame,(width-778)/2,209,width,8,ready ? Gold : Mint);

            Label(frame,"STAT",-309,176,156,28,15,Grey,TextAnchor.MiddleCenter,true);
            Label(frame,"RANK",-187,176,80,28,15,Grey,TextAnchor.MiddleCenter,true);
            Label(frame,"NOW    /    NEXT",-52,176,168,28,15,Grey,TextAnchor.MiddleCenter,true);
            Label(frame,"EFFECT",221,176,325,28,15,Grey,TextAnchor.MiddleLeft,true);
            string instruction=build.Maxed ? "All stats are at maximum rank." :
                atLevelCap ? "Chapter " + p.Chapter + " level cap reached (Lv. " + levelCap + "). Extra XP is banked." :
                !here ? LevelHint(light) :
                light.title+" waylight     /     "+(ready ? "Choose one attribute to raise." :
                "Earn "+(build.Price-build.experience)+" more XP to level up.");
            var feedback=Label(frame,message ?? instruction,
                0,-183,764,42,18,message!=null ? Mint : ready ? Gold : Grey);
            for(int i=0; i<HeroGrowth.StatCount; i++)
            {
                int id=i;
                Stat stat=(Stat)i;
                float y=131-i*53;
                int rank=build.Rank(stat);
                bool capped=rank>=statCap || atLevelCap;
                var preview=build.Copy();
                if(!capped) preview.ranks[id]++;
                string before=StatValue(stat,build);
                string after=capped ? (rank >= HeroGrowth.RankLimit ? "MAX" : "CAP") : StatValue(stat,preview);
                if(i%2==0) Panel(frame,0,y,790,50,Hex(0x1c2b48));
                if (!here || atLevelCap)
                {
                    Label(frame,StatNames[i],-309,y,156,40,20,Cream,TextAnchor.MiddleCenter,true);
                }
                else ActionButton(frame,StatNames[i],-309,y,156,()=> {
                    if(capped || !ready)
                    {
                        feedback.text=rank >= statCap ? StatNames[id] + " reached Chapter " + p.Chapter + " rank cap (" + statCap + ")." :
                            "Earn " + (build.Price-build.experience) + " more XP to reach level " + (build.Level+1) + ".";
                        feedback.color=Gold;
                        return;
                    }
                    Action cancel=()=>LevelUp(close,id);
                    string effect = stat == Stat.Magic
                        ? "Recovery   " + build.Regen.ToString("0.#") + "  >  " + preview.Regen.ToString("0.#") + " MP per second."
                        : Benefits[id];
                    Confirm("Raise " + StatNames[id] + "?", before + "  >  " + after +
                        "     /     Level " + (build.Level+1) + "\n" + effect,
                        "Spend " + build.Price + " XP",()=> {
                            bool success=game.Train(stat);
                            if(success) sound.PlayOneShot(BossArt.Synth("chime"),.55f);
                            LevelUp(close,id,success ? "Level " + build.Level + "     /     " + StatNames[id] +
                                " increased. Progress saved." : "Could not level up.");
                        },cancel);
                },!capped && ready,40);
                Label(frame,rank > statCap ? rank.ToString() : rank+" / "+statCap,-187,y,81,40,17,Grey);
                Label(frame,before,-103,y,77,38,18,Cream);
                Label(frame,">",-53,y,19,38,16,Grey);
                Label(frame,after,-4,y,82,38,18,capped ? Grey : Mint,TextAnchor.MiddleCenter,true);
                Label(frame,Benefits[i],220,y,325,44,17,Cream,TextAnchor.MiddleLeft);
            }
            bool track=!here && light!=null && game.Area<=0 && !atLevelCap;
            if(track) ActionButton(frame,"Track waylight",-124,-246,229,()=>TrackLight(light),true,43);
            ActionButton(frame,"Back",track ? 124 : 0,-246,210,close,false,43);
            Select(selected);
        }

        sealed class Gauge
        {
            public RectTransform fill;
            public TMP_Text value;
            public Transform rollTicks;
            int last=-1, limit=-1;

            public void Show(int amount, int maximum)
            {
                if (amount == last && maximum == limit) return;
                if (rollTicks)
                {
                    if (maximum != limit)
                    {
                        // Each complete segment buys one roll, even after leveling up.
                        int count=(maximum-1)/Stamina.RollCost;
                        for (int i=0;i<Mathf.Max(count,rollTicks.childCount);i++)
                        {
                            var tick=i<rollTicks.childCount ? (RectTransform)rollTicks.GetChild(i)
                                : Panel(rollTicks,0,0,2,12,Ink).rectTransform;
                            tick.gameObject.SetActive(i<count);
                            if(i<count) tick.anchoredPosition=new Vector2(-68f+136f*(i+1)*Stamina.RollCost/maximum,0);
                        }
                    }
                    var shade=amount<Stamina.RollCost ? Gold : Hex(0x81deb3);
                    fill.GetComponent<Image>().color=shade;
                    value.color=amount<Stamina.RollCost ? Gold : Cream;
                }
                last = amount;
                limit = maximum;
                fill.sizeDelta = new Vector2(136 * Mathf.Clamp01((float)amount / Mathf.Max(1, maximum)), 10);
                value.text = amount + " / " + maximum;
            }
        }

        Gauge hp, mp, stamina;
        TMP_Text levelLabel, goldLabel, experienceLabel, buffLabel;
        GameObject buffStrip;
        int shownGold, shownLevel, shownExperience;
        string shownBuffs;
        bool shownLight, shownLevelKey, shownLevelCap;
        HeroGrowth notifiedGrowth;
        int notifiedReadyLevel;
        float nextLevelNoticeCheck;

        Gauge Meter(Transform parent, string name, float y, Color color)
        {
            Label(parent,name,-109,y,44,23,14,Cream,TextAnchor.MiddleLeft,true);
            Panel(parent,-23,y,140,14,Edge);
            Panel(parent,-23,y,138,12,Ink);
            var bar=Panel(parent,-91,y,136,10,color).rectTransform;
            bar.pivot = new Vector2(0,.5f);
            return new Gauge { fill=bar, value=Label(parent,"",91,y,80,22,15,Cream,TextAnchor.MiddleRight,true) };
        }

        readonly TMP_Text[] soloLabels = new TMP_Text[3];

        void BuildVitals()
        {
            // Older scene copies can still have these panels enabled, with or
            // without a CanvasGroup. The live gauges read the player directly.
            if (UIFade.Instance)
            {
                foreach(string name in new[]{ "Heart Container", "Stamina Container", "Gold Coin Container" })
                {
                    var item = UIFade.Instance.transform.Find(name);
                    if (item && item.gameObject.activeSelf) item.gameObject.SetActive(false);
                }
            }
            shownLevel=shownGold=shownExperience=-1;
            var panel=Panel(root,0,0,294,119,Hex(0x0b1126,.93f)).rectTransform;
            panel.anchorMin=panel.anchorMax=new Vector2(0,1);
            panel.anchoredPosition=new Vector2(167,-78);
            Panel(panel,-145,0,4,119,Gold);
            levelLabel=Label(panel,"", -84,39,95,25,17,Gold,TextAnchor.MiddleLeft,true);
            goldLabel=Label(panel,"", 70,39,122,25,16,Gold,TextAnchor.MiddleRight,true);
            experienceLabel=Label(panel,"", -1,39,132,27,15,Mint,TextAnchor.MiddleCenter,true);
            Panel(panel,0,23,262,1,Edge);
            hp=Meter(panel,"HP",9,Hex(0xf35c65));
            if (HarborWorld.Solo)
            {
                var stripSolo=Panel(root,0,-295,708,70,Ink).rectTransform;
                for(int i=0;i<3;i++)
                {
                    int x=(i-1)*232;
                    Panel(stripSolo,x-88,0,46,46,Color.white,HarborArt.CompanionSkillIcon(HarborWorld.Solo.SoloId*3+i));
                    soloLabels[i]=Label(stripSolo,"",x+26,0,172,62,16,Cream);
                }
            }
            mp=Meter(panel,HarborWorld.Solo?"CD":"MP",-15,Hex(0x64baff));
            stamina=Meter(panel,"STA",-39,Hex(0x81deb3));
            stamina.rollTicks=Box(panel,"Roll costs",-23,-39,136,12);
            var strip=Panel(root,0,0,294,28,Hex(0x0b1126,.88f)).rectTransform;
            strip.anchorMin=strip.anchorMax=new Vector2(0,1);
            strip.anchoredPosition=new Vector2(167,-156);
            Panel(strip,-145,0,4,28,Mint);
            buffLabel=Label(strip,"",2,0,276,24,13,Mint,TextAnchor.MiddleLeft,true);
            buffStrip=strip.gameObject;
            buffStrip.SetActive(false);
            shownBuffs=null;
        }

        void UpdateVitals()
        {
            var life=PlayerHealth.Instance;
            if (!life || hp==null) return;
            var solo=HarborWorld.Solo;
            if (solo && soloLabels[0])
            {
                int id=solo.SoloId;
                levelLabel.text=HarborCompanions.All[id].name;
                experienceLabel.rectTransform.anchoredPosition=new Vector2(-33,39);
                experienceLabel.text="Lv. "+game.Progress.TrialLevel(id);
                goldLabel.text=HarborSettings.UsingPad ? HarborSettings.AttackHint+" / "+HarborSettings.HeavyHint+" ATK" :
                    HarborSettings.AttackHint+"  Attack";
                hp.Show(solo.SoloLife,solo.SoloMax);
                stamina.Show(Stamina.Instance.CurrentStamina,Stamina.Instance.MaxStamina);
                int readyCount=0;
                for (int i=0;i<3;i++)
                {
                    float left=i==2 ? 0 : solo.SoloReady[i]-Time.time;
                    if (i<2 && left<=0) readyCount++;
                    string key=i==2 ? "Passive" : HarborSettings.UsingPad ? HarborSettings.PadSkill(i) : HarborSettings.KeyName(i+5);
                    soloLabels[i].text=HarborCompanions.SkillNames[id*3+i]+"\n"+key+(left>0?"   "+left.ToString("0.0")+"s":"");
                    soloLabels[i].color=left>0?Grey:i==2?Gold:Mint;
                }
                mp.Show(readyCount,2);
                return;
            }
            var build=game.Growth;
            hp.Show(life.Life,life.MaxLife);
            mp.Show(Mathf.FloorToInt(game.Mana),build.MaxMana);
            if (Stamina.Instance) stamina.Show(Stamina.Instance.CurrentStamina,Stamina.Instance.MaxStamina);
            int cash=EconomyManager.Instance ? EconomyManager.Instance.CurrentGold : 0;
            if (cash!=shownGold)
            {
                goldLabel.text = cash + " G";
                shownGold = cash;
            }
            bool ready=game.LevelReady;
            bool near=ready && game.CanLevelHere;
            bool shortcut=HarborSettings.CanShortcut && !HarborSettings.UsingPad;
            bool capped=game.AtLevelCap;
            if (shownLevel != build.Level || shownExperience != build.experience || shownLight!=near ||
                shownLevelKey!=shortcut || shownLevelCap!=capped)
            {
                // Rebuild the nearby prompt even if we leveled up without moving.
                if (shownLight!=near || shownLevelCap!=capped) shownNearby=-1;
                shownLevelCap=capped;
                shownLight=near;
                shownLevelKey=shortcut;
                levelLabel.text = "Lv. " + build.Level;
                experienceLabel.text = build.Maxed ? "MAX" : capped ? "Ch. " + game.Progress.Chapter + " cap" :
                    !ready ? build.experience + " / " + build.Price + " XP" :
                    near && shortcut ? "[ C ] Level up" : "Level up ready";
                experienceLabel.color = ready ? Gold : Mint;
                shownLevel = build.Level;
                shownExperience = build.experience;
            }
            if (buffStrip && buffLabel)
            {
                int a = Mathf.CeilToInt(game.AttackBuffLeft);
                int g = Mathf.CeilToInt(game.GuardBuffLeft);
                int s = Mathf.CeilToInt(game.SpeedBuffLeft);
                string line = "";
                if (a > 0) line += "ATK+3 " + a + "s";
                if (g > 0) line += (line.Length > 0 ? "  " : "") + "WARD " + g + "s";
                if (s > 0) line += (line.Length > 0 ? "  " : "") + "HASTE " + s + "s";
                bool show = line.Length > 0;
                if (buffStrip.activeSelf != show) buffStrip.SetActive(show);
                if (show && line != shownBuffs)
                {
                    shownBuffs = line;
                    buffLabel.text = line;
                }
            }
        }

        void ShowLevelReady()
        {
            if (!game.LevelReady || game.InArena || BasicsActive || drill!=0 ||
                !HarborSettings.ShowHints || Time.unscaledTime<toastEnd ||
                !game.World || game.World.Inside || game.Progress.NeedsChart ||
                !PlayerController.Instance) return;
            var build=game.Growth;
            if (notifiedGrowth==build && notifiedReadyLevel==build.Level ||
                Time.time<nextLevelNoticeCheck) return;
            nextLevelNoticeCheck=Time.time+.24f;
            var light=game.World.NearestLight(false);
            if (light==null || HarborEncounterSafety.InCombat(PlayerController.Instance.transform.position)) return;
            Notify(game.CanLevelHere
                ? "Level up ready. Press [ "+HarborSettings.UseHint+" ] at the waylight."
                : "Level up ready. Visit the "+light.title+" waylight to spend XP.");
            notifiedGrowth=build;
            notifiedReadyLevel=build.Level;
        }
    }
}
