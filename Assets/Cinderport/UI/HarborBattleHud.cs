using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        const float BossWidth=460;
        const float BossCueY=242;
        RectTransform bossMeter, recentDamage, counterTimer;
        readonly UnityEngine.UI.Image[] guardPips = new UnityEngine.UI.Image[BossGuard.Capacity];
        float bossTrailStart;
        int displayedHealth;
        string displayedBoss;

        static RectTransform MeterStrip(Transform parent, float y, float width, float height, Color color)
        {
            var bar=Panel(parent,0,y,width,height,color).rectTransform;
            bar.pivot=new Vector2(0,.5f);
            bar.anchoredPosition=new Vector2(-width/2,y);
            return bar;
        }

        void ResetBattleHud()
        {
            displayedBoss=null;
            rewardPanel=null;
            rewardDirty=true;
        }

        void BuildBossHud()
        {
            var plate=Panel(root,0,306,510,78,Hex(0x0c0f24,.93f)).rectTransform;
            bossName=Label(plate,"",0,15,480,36,22,Cream,TextAnchor.MiddleCenter,true);
            Panel(plate,0,-15,466,16,Edge);
            Panel(plate,0,-15,462,12,Ink);
            recentDamage=MeterStrip(plate,-15,BossWidth,10,Hex(0xffefdb));
            bossMeter=MeterStrip(plate,-15,BossWidth,10,game.Area==1?Hex(0xfd854a):game.Area==2?Mint:Gold);
            for(int i=0;i<guardPips.Length;i++)
                guardPips[i]=Panel(plate,(i-2.5f)*77,-30,73,4,Edge);
            hint=HudText(0,BossCueY,505,36,17,Cream);
            var room=game.World ? game.World.RoomBoss : null;
            if(room && room.IsBellmaw)
            {
                // The whale swims in the upper half of the screen. Keep
                // both cues in one row below the meter, even on tall displays.
                PinToTop(plate,54);
                PinToTop((RectTransform)hint.transform.parent,118);
                PinToTop((RectTransform)counterPrompt.transform.parent,118);
            }
        }

        static void PinToTop(RectTransform plate,float inset)
        {
            plate.anchorMin=plate.anchorMax=new Vector2(.5f,1);
            plate.anchoredPosition=Vector2.down*inset;
        }

        void UpdateBossHud(HarborWorld world, bool counter)
        {
            var port=world ? world.Boss : null;
            var room=world ? world.RoomBoss : null;
            var inland=game.ActiveInlandBoss;
            BossGuard guard=port ? port.Guard : room ? room.Guard : (inland as InlandBoss)?.Guard;
            if(port && !port.IsDefeated)
                BossReadout(port.Title,port.Health,port.MaxHealth,port.Phase,counter ? null : LastStand.Cue(port,port.Hint));
            else if(room)
            {
                string cue=room.CounterOnly || room.IsBellmaw ? room.AttackCue : room.OpenToCounter ? "[ "+HarborSettings.AttackHint+" ]   Strike now!" :
                    room.AttackCue==null ? null : "[ "+HarborSettings.MoveHint+" ]   "+room.AttackCue;
                BossReadout(room.EncounterName,room.TrialHealth,room.MaxHealth,room.EncounterPhase,
                    counter ? null : LastStand.Cue(room,cue));
            }
            else if(inland!=null && !inland.IsDefeated)
                BossReadout(inland.Title,inland.Health,inland.MaxHealth,0,counter ? null : LastStand.Cue(inland as Component,inland.Hint),inland.Status);
            else if(displayedBoss!=null)
            {
                displayedBoss=null;
                bossName.transform.parent.gameObject.SetActive(false);
                hint.transform.parent.gameObject.SetActive(false);
            }
            if (displayedBoss==null || !bossName) return;
            for (int i=0; i<guardPips.Length; i++)
            {
                var pip=guardPips[i];
                pip.enabled=guard!=null;
                if (guard!=null) pip.color=guard.Open ? (i < guard.Remaining*BossGuard.Capacity ? Mint : Edge)
                    : i < guard.Pressure ? Gold : Edge;
            }
            if (guard!=null && guard.Open && !(room && (room.CounterOnly || room.IsBellmaw)) && HarborSettings.ShowHints && !counter)
            {
                hint.transform.parent.gameObject.SetActive(true);
                hint.text="[ "+HarborSettings.AttackHint+" ]   Guard broken!   Finish now";
            }
        }

        void BossReadout(string title,int hp,int max,int phase,string cue,string status=null)
        {
            if(!bossName) BuildBossHud();
            // Inland encounters use HP or volleys, without a numeric phase readout.
            PhaseChange(phase>0 ? phase : hp*2<=max ? 2 : 1,hp);
            float width=BossWidth*Mathf.Clamp01((float)hp/Mathf.Max(1,max));
            if(displayedBoss!=title || hp>displayedHealth)
            {
                bossName.transform.parent.gameObject.SetActive(true);
                recentDamage.sizeDelta=new Vector2(width,10);
            }
            else if(hp<displayedHealth) bossTrailStart=Time.time+.16f;
            if(Time.time>=bossTrailStart)
                recentDamage.sizeDelta=new Vector2(Mathf.MoveTowards(recentDamage.sizeDelta.x,width,Time.deltaTime*BossWidth),10);
            displayedBoss=title;
            displayedHealth=hp;
            bossMeter.sizeDelta=new Vector2(width,10);
            bossName.text=title+"    /    "+(status ?? "Phase "+phase+"    /    "+hp+" / "+max+" HP");
            bool show=HarborSettings.ShowHints && !string.IsNullOrEmpty(cue);
            hint.transform.parent.gameObject.SetActive(show);
            if(show) hint.text=cue;
        }

        // Accumulate actual credits for a short burst of kills. The receipt is
        // separate from instructions, dialogue and the interaction prompt.
        readonly int[] materials=new int[HarborArmory.Materials.Length];
        readonly StringBuilder rewardText=new StringBuilder();
        int earnedXp, teamXp, dust, ranked;
        float rewardsUntil;
        HarborProgress rewardOwner;
        int rewardScene, rewardRoom;
        bool rewardDirty, counterReward;
        CanvasGroup rewardPanel;
        TMP_Text rewardLabel;

        internal void BattleReward(int xp=0,int shared=0,int levels=0,int part=-1,int count=0,int skillDust=0,bool firstCounter=false)
        {
            if(!IsPlaying || (!firstCounter && xp==0 && shared==0 && levels==0 && count==0 && skillDust==0)) return;
            if(!CurrentRewards())
            {
                Array.Clear(materials,0,materials.Length);
                earnedXp=teamXp=dust=ranked=0;
                counterReward=false;
                rewardOwner=game.Progress;
                rewardScene=SceneManager.GetActiveScene().handle;
                rewardRoom=game.World ? game.World.RoomIndex : -1;
            }
            counterReward|=firstCounter;
            earnedXp+=xp;
            teamXp+=shared;
            ranked|=levels;
            if((uint)part<materials.Length) materials[part]+=count;
            dust+=skillDust;
            rewardsUntil=Time.time+3.4f;
            rewardDirty=true;
        }

        bool CurrentRewards() => Time.time<rewardsUntil && rewardOwner==game.Progress &&
            rewardScene==SceneManager.GetActiveScene().handle &&
            rewardRoom==(game.World ? game.World.RoomIndex : -1);

        void UpdateBattleRewards()
        {
            if(!CurrentRewards())
            {
                rewardsUntil=0;
                if(rewardPanel) rewardPanel.gameObject.SetActive(false);
                return;
            }
            if(!rewardPanel)
            {
                var rect=Panel(root,0,0,294,0,Hex(0x0b1126,.91f)).rectTransform;
                rect.name="Battle rewards";
                rect.anchorMin=rect.anchorMax=Vector2.up;
                rect.pivot=Vector2.up;
                rect.anchoredPosition=new Vector2(20,-178);
                rewardPanel=rect.gameObject.AddComponent<CanvasGroup>();
                var trim=Panel(rect,2,0,4,0,Mint).rectTransform;
                trim.anchorMin=Vector2.zero;
                trim.anchorMax=Vector2.up;
                rewardLabel=Label(rect,"",3,0,268,0,16,Cream,TextAnchor.MiddleLeft,true);
            }
            if(rewardDirty)
            {
                rewardText.Clear();
                int lines=0;
                void Row(string text)
                {
                    if(lines++>0) rewardText.Append('\n');
                    rewardText.Append(text);
                }
                if(counterReward) Row("First counter    +"+HarborProgress.FirstCounterGold+" G");
                if(earnedXp>0 || teamXp>0)
                    Row("+"+earnedXp+" XP"+(teamXp>0 ? "    Allies  +"+teamXp+" XP" : ""));
                for(int i=0;i<materials.Length;i++)
                    if(materials[i]>0) Row("+"+materials[i]+"  "+HarborArmory.Materials[i]);
                if(dust>0) Row("+"+dust+"  Skill dust");
                for(int id=0;id<HarborCompanions.Count;id++)
                    if((ranked & (1<<id))!=0) Row(HarborCompanions.All[id].name+" reached Lv. "+game.Progress.CompanionLevel(id));
                rewardLabel.text=rewardText.ToString();
                rewardLabel.rectTransform.sizeDelta=new Vector2(268,lines*21);
                ((RectTransform)rewardPanel.transform).sizeDelta=new Vector2(294,lines*21+14);
                rewardPanel.gameObject.SetActive(true);
                rewardDirty=false;
            }
            rewardPanel.alpha=Mathf.Clamp01((rewardsUntil-Time.time)*3);
        }
    }
}
