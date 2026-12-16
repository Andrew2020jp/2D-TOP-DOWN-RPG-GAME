using System;
using UnityEngine;
using UnityEngine.UI;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        static string SkillKey(int slot) => !HarborSettings.UsingPad ? HarborSettings.KeyName(slot + 5) :
            HarborSettings.CycleSpells ? "Slot "+(slot+1) : HarborSettings.PadSkill(slot);
        static string SpellControls => HarborSettings.NextSpellHint+"  Next    "+HarborSettings.CastHint+"  Cast";
        readonly TMPro.TMP_Text[] bookKeys = new TMPro.TMP_Text[6];
        TMPro.TMP_Text bookControls;
        int bookDevice;

        void RefreshBookHints()
        {
            if(bookDevice==HarborSettings.HintDevice) return;
            bookDevice=HarborSettings.HintDevice;
            bookControls.text=HarborSettings.UsingPad && HarborSettings.CycleSpells ? SpellControls : "";
            for(int i=0;i<bookKeys.Length;i++)
                if(bookKeys[i]) bookKeys[i].text=SkillKey(i%3);
        }

        void ChooseSkill(Action close,int id)
        {
            if(!game.CanUseSkill(id)) { SkillBook(close,id,id); return; }
            var p=game.Progress;
            int slot=id>=7?2:0;
            for(int i=slot;i<3;i++)
            {
                if(p.Skill(i)==id) { slot=i; break; }
                if(p.Skill(i)==HarborProgress.EmptySkill && p.Skill(slot)!=HarborProgress.EmptySkill) slot=i;
            }
            string hint=p.Skill(slot)==id?"Equipped here. Confirm to clear, or choose another slot.":
                id>=7?"Ultimate skills use slot 3. Confirm to equip.":"Choose a slot and confirm to equip.";
            SkillBook(close,id,HarborSkills.All.Length+slot,hint);
        }

        void SkillBook(Action close, int preview = -1, int selected = -1, string note = null)
        {
            Begin(Page.Skills, close);
            var p = game.Progress;
            int learned=0, first=0;
            for(int i=0;i<HarborSkills.All.Length;i++)
                if(game.CanUseSkill(i))
                {
                    if(learned==0) first=i;
                    learned++;
                }
            if (preview < 0) preview = p.Skill(0)==HarborProgress.EmptySkill ? first : p.Skill(0);
            var player = PlayerController.Instance;
            var frame = Frame(root, 0, 0, 1010, 626);
            Label(frame,"Skill book",-270,254,380,54,36,Gold,TextAnchor.MiddleLeft,true);
            Array.Clear(bookKeys,0,bookKeys.Length);
            bookControls=Label(frame,"",14,256,296,32,17,Cream,TextAnchor.MiddleCenter,true);
            Label(frame,"FURY    " + player.Fury + " / 100",310,256,296,32,18,Mint,TextAnchor.MiddleRight,true);
            Panel(frame,0,211,920,2,Edge);
            for (int i=0;i<HarborSkills.All.Length;i++)
            {
                int id=i;
                bool known=game.CanUseSkill(id);
                float x=-380+i%3*162, y=129-i/3*131;
                var card=ActionButton(frame,"",x,y,150,()=>ChooseSkill(close,id),preview==i,120).transform;
                Panel(card,0,0,142,112,preview==i?Hex(0x324362):Blue);
                if(!known)
                {
                    Label(card,"?",0,11,80,66,38,Grey,TextAnchor.MiddleCenter,true);
                    Label(card,"Unlearned",0,-34,138,26,15,Grey);
                    continue;
                }
                Panel(card,0,13,70,70,Color.white,HarborArt.SkillIcon(i));
                Label(card,HarborSkills.All[i].name,0,-37,138,26,17,Cream,TextAnchor.MiddleCenter,true);
                for(int s=0;s<3;s++)
                    if(p.Skill(s)==i) bookKeys[s]=Label(card,"",-41,38,62,22,13,Mint,TextAnchor.MiddleCenter,true);
            }
            var panel=Panel(frame,252,-2,414,382,Blue).rectTransform;
            var skill=HarborSkills.All[preview];
            bool open=game.CanUseSkill(preview);
            if(open)
            {
                Panel(panel,-130,126,90,90,Color.white,HarborArt.SkillIcon(preview));
                Label(panel,preview>=7?"ULTIMATE":"ACTIVE SKILL",54,151,232,20,15,Gold,TextAnchor.MiddleLeft,true);
                Label(panel,skill.name,54,119,232,42,29,Cream,TextAnchor.MiddleLeft,true);
                Label(panel,skill.Cost+"    /    "+player.SkillDuration(preview).ToString("0.##")+" s cooldown",54,87,232,26,16,Mint,TextAnchor.MiddleLeft,true);
                Panel(panel,0,56,356,2,Edge);
                Label(panel,skill.description,0,17,354,62,19,Cream,TextAnchor.MiddleLeft);
                Label(panel,"EQUIP TO SLOT",0,-46,354,24,15,Gold,TextAnchor.MiddleLeft,true);
                for(int i=0;i<3;i++)
                {
                    int slot=i;
                    int current=p.Skill(slot);
                    bool allowed=p.CanEquipSkill(slot,current==preview ? HarborProgress.EmptySkill : preview,game.AllAccess);
                    var cell=ActionButton(panel,"",(i-1)*122,-120,110,()=>{
                        if(!p.EquipSkill(slot,current==preview ? HarborProgress.EmptySkill : preview,game.AllAccess)) return;
                        game.Save();
                        PlayChime();
                        SkillBook(close,preview,HarborSkills.All.Length+slot,current==preview ? "Slot cleared." : skill.name+" equipped in slot "+(slot+1)+".");
                    },current==preview,100);
                    cell.interactable=allowed;
                    Panel(cell.transform,0,0,102,92,Ink);
                    if(current!=HarborProgress.EmptySkill) Panel(cell.transform,0,11,52,52,allowed?Color.white:Grey*.55f,HarborArt.SkillIcon(current));
                    bookKeys[3+i]=Label(cell.transform,"",0,-28,95,22,16,allowed?Mint:Grey,TextAnchor.MiddleCenter,true);
                }
            }
            else
            {
                Label(panel,learned+" / "+HarborSkills.All.Length+" learned",0,138,360,48,26,Gold);
                Label(panel,"Help people on your travels. Some will teach you a skill in return.",0,68,348,80,19,Cream);
                for(int i=0;i<3;i++)
                {
                    int current=p.Skill(i);
                    var slot=Panel(panel,(i-1)*122,-27,110,92,Ink).transform;
                    if(current!=HarborProgress.EmptySkill) Panel(slot,0,11,50,50,Color.white,HarborArt.SkillIcon(current));
                    bookKeys[3+i]=Label(slot,"",0,-28,95,22,16,Mint,TextAnchor.MiddleCenter,true);
                }
                int stories=buttons.Count;
                ActionButton(panel,"Browse side stories",0,-122,327,()=>OpenTales(4,()=>SkillBook(close,preview,stories)));
            }
            Label(frame,note??(!open?"After learning a skill, choose its icon and a slot to equip it.":preview>=7?"Use slot 3. Hits, perfect guards and perfect rolls build Fury.":"Choose a slot to equip or swap. Select the same slot to clear it."),
                -117,-249,680,54,17,note==null?Grey:Mint,TextAnchor.MiddleLeft);
            ActionButton(frame,"Back",354,-249,208,close,false,46);
            bookDevice=-1;
            RefreshBookHints();
            Select(selected<0?preview:selected);
        }
    }
}
