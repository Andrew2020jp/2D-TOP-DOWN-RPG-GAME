using System;
using UnityEngine;
using UnityEngine.UI;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        static string SkillKey(int slot) => HarborSettings.UsingPad ?
            (slot == 0 ? "Y" : slot == 1 ? "RB" : "LB") : HarborSettings.KeyName(slot + 5);

        void SkillBook(Action close, int preview = -1, int selected = -1, string note = null)
        {
            Begin(Page.Skills, close);
            var p = game.Progress;
            if (preview < 0) preview = p.Skill(0);
            var player = PlayerController.Instance;
            var frame = Frame(root, 0, 0, 1010, 626);
            Label(frame,"Skill book",-270,254,380,54,36,Gold,TextAnchor.MiddleLeft,true);
            Label(frame,"FURY    " + player.Fury + " / 100",310,256,296,32,18,Mint,TextAnchor.MiddleRight,true);
            Panel(frame,0,211,920,2,Edge);
            for (int i=0;i<HarborSkills.All.Length;i++)
            {
                int id=i;
                bool known=p.KnowsSkill(id);
                float x=-380+i%3*162, y=129-i/3*131;
                var card=ActionButton(frame,"",x,y,150,()=>SkillBook(close,id,id),preview==i,120).transform;
                Panel(card,0,0,142,112,preview==i?Hex(0x324362):Blue);
                Panel(card,0,13,70,70,known?Color.white:Hex(0x66738c),HarborArt.SkillIcon(i));
                Label(card,HarborSkills.All[i].name,0,-37,138,26,17,known?Cream:Grey,TextAnchor.MiddleCenter,true);
                for(int s=0;s<3;s++)
                    if(p.Skill(s)==i) Label(card,SkillKey(s),-49,38,38,22,14,Mint,TextAnchor.MiddleCenter,true);
                if(!known) Label(card,"LOCKED",0,10,120,27,16,Gold,TextAnchor.MiddleCenter,true);
            }
            var panel=Panel(frame,252,-2,414,382,Blue).rectTransform;
            var skill=HarborSkills.All[preview];
            bool open=p.KnowsSkill(preview);
            Panel(panel,-130,126,90,90,Color.white,HarborArt.SkillIcon(preview));
            Label(panel,preview>=7?"ULTIMATE":"ACTIVE SKILL",54,151,232,20,15,Gold,TextAnchor.MiddleLeft,true);
            Label(panel,skill.name,54,119,232,42,29,Cream,TextAnchor.MiddleLeft,true);
            Label(panel,skill.Cost+"    /    "+player.SkillDuration(preview).ToString("0.##")+" s cooldown",54,87,232,26,16,Mint,TextAnchor.MiddleLeft,true);
            Panel(panel,0,56,356,2,Edge);
            Label(panel,skill.description,0,17,354,62,19,Cream,TextAnchor.MiddleLeft);
            Label(panel,open ? "EQUIP TO SLOT" : "LOCKED",0,-46,354,24,15,Gold,TextAnchor.MiddleLeft,true);
            if(open)
            {
                for(int i=0;i<3;i++)
                {
                    int slot=i;
                    int current=p.Skill(slot);
                    bool allowed=(preview<7 || slot==2) && !(slot==2 && current>=7 && (p.Skill(0)==preview || p.Skill(1)==preview));
                    var cell=ActionButton(panel,"",(i-1)*122,-120,110,()=>{
                        if(!p.EquipSkill(slot,preview)) return;
                        game.Save();
                        PlayChime();
                        SkillBook(close,preview,9+slot,skill.name+" equipped in slot "+(slot+1)+".");
                    },current==preview,100);
                    cell.interactable=allowed;
                    Panel(cell.transform,0,0,102,92,Ink);
                    Panel(cell.transform,0,11,52,52,allowed?Color.white:Grey*.55f,HarborArt.SkillIcon(current));
                    Label(cell.transform,SkillKey(slot),0,-28,95,22,16,allowed?Mint:Grey,TextAnchor.MiddleCenter,true);
                }
            }
            else Label(panel,preview==7?"Defeat the Kiln Warden.":"Defeat the Tide Oracle.",0,-112,350,65,19,Cream);
            Label(frame,note??(preview>=7?"Use slot 3. Hits and perfect guards build Fury.":"Choose a skill, then select a slot. Equipped skills swap places."),
                -117,-249,680,54,17,note==null?Grey:Mint,TextAnchor.MiddleLeft);
            ActionButton(frame,"Back",354,-249,208,close,false,46);
            Select(selected<0?preview:selected);
        }
    }
}
