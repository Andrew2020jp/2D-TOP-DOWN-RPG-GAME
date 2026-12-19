using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        const int LoadoutSize = HarborArmory.SlotCount;
        int armorySlot;
        readonly TMPro.TMP_Text[] slotHints = new TMPro.TMP_Text[PotionSlot+1];
        TMPro.TMP_Text armoryControls, armoryFieldKeys;
        int armoryDevice;

        void RefreshArmoryHints()
        {
            int device = HarborSettings.HintDevice;
            if (armoryDevice == device) return;
            armoryDevice = device;
            for (int i=0; i<=PotionSlot; i++)
                slotHints[i].text = i<FirstSpell ? (device==0 ? (i+1).ToString() : HarborSettings.SwapHint) :
                    i==PotionSlot ? HarborSettings.DrinkHint : SkillKey(i-FirstSpell);
            armoryFieldKeys.text = device!=0 && HarborSettings.CycleSpells ?
                HarborSettings.SwapHint+"  Swap    "+SpellControls :
                "LOADOUT     /     "+HarborSettings.SwapHint+"   Swap";
            armoryControls.text = device==0 ? "Enter   Select     Esc   Back" :
                HarborSettings.PadTabs+"   Slot      "+HarborSettings.ConfirmPad+"   Select      "+HarborSettings.CancelPad+"   Back";
        }

        // The loadout, weapon cards and preview form a grid, unlike the other menus.
        // Navigate by screen position, including the shorter last row.
        bool ArmoryNavigation(Gamepad pad)
        {
            RefreshArmoryHints();
            int shortcut = HarborSettings.LoadoutShortcut();
            if (shortcut >= 0)
            {
                buttons[FirstSpell+shortcut].onClick.Invoke();
                return true;
            }
            var keys = Keyboard.current;
            if (keys != null)
                for (int i = 0; i < LoadoutSize; i++)
                    if (keys[Key.Digit1 + i].wasPressedThisFrame || keys[Key.Numpad1 + i].wasPressedThisFrame)
                    {
                        buttons[i].onClick.Invoke();
                        return true;
                    }
            if (pad != null && (pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame))
            {
                int step = pad.leftShoulder.wasPressedThisFrame ? -1 : 1;
                buttons[(armorySlot + step + PotionSlot + 1) % (PotionSlot + 1)].onClick.Invoke();
                return true;
            }
            Vector2 dir=MenuStep(pad,keys);
            if(dir==Vector2.zero) return false;
            int next = focus;
            float best = float.MaxValue;
            for (int i = 0; i < buttons.Count; i++)
            {
                if(!buttons[i].IsInteractable()) continue;
                Vector2 delta = buttons[i].transform.position - buttons[focus].transform.position;
                float forward = Vector2.Dot(delta, dir);
                if (forward <= 1) continue;
                float offset = Mathf.Abs(Vector2.Dot(delta, Vector2.Perpendicular(dir)));
                float score = forward + offset * 2.5f;
                if (score < best) { best = score; next = i; }
            }
            Select(next);
            return true;
        }

        RectTransform ArmoryTile(Transform parent, string name, float x, float y, float w, float h, bool marked, Action action)
        {
            var rim = Panel(parent, x, y, w, h, marked ? Mint : Edge).rectTransform;
            rim.name = name;
            var face = Panel(rim, 0, 0, w - 4, h - 4, Color.white);
            face.raycastTarget = true;
            var button = rim.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            Register(button, action, false);
            var colors = button.colors;
            colors.normalColor = marked ? Hex(0x204751) : Blue;
            colors.highlightedColor = colors.selectedColor = marked ? Hex(0x24666a) : Hex(0x35517c);
            button.colors = colors;
            return rim;
        }

        string PriceLine(HarborArmory.Recipe price)
        {
            string text = price.gold + " G";
            if (price.wood > 0) text += "   " + price.wood + " wood";
            if (price.herbs > 0) text += "   " + price.herbs + " herbs";
            if (price.ore > 0) text += "   " + price.ore + " ore";
            void Part(int id, int need)
            {
                if (need > 0) text += "   " + HarborArmory.Materials[id] + " " + game.Bag.forgeStock[id] + "/" + need;
            }
            Part(price.material, price.units);
            Part(HarborArmory.Shard, price.shards);
            Part(HarborArmory.Core, price.cores);
            return text;
        }

        const int FirstSpell = LoadoutSize, PotionSlot = FirstSpell + 3;

        void LoadoutRail(Transform panel, Action close, bool smith, int target, int preview)
        {
            var inventory = ActiveInventory.Instance;
            var p = game.Progress;
            for (int i=0; i<=PotionSlot; i++)
            {
                int slot=i;
                bool weapon=i<FirstSpell, potion=i==PotionSlot;
                int spell=p.Skill(i-FirstSpell);
                int id=weapon ? inventory.IdAt(i) : -1;
                bool worn=weapon && game.CanWield(id) && inventory.Info(i);
                var tile=ArmoryTile(panel,"Target slot "+(i+1),-400,147-i*63,285,56,target==i,()=>{
                    // Keep the preview when moving the same item to a different destination.
                    bool sameGroup = slot<FirstSpell && target<FirstSpell ||
                        slot>=FirstSpell && slot<PotionSlot && target>=FirstSpell && target<PotionSlot;
                    Equipment(close,smith,slot,sameGroup?preview:-1,null,slot);
                });
                Panel(tile,-112,0,54,30,Ink);
                slotHints[i]=Label(tile,"",-112,0,52,26,16,target==i?Mint:Cream,TextAnchor.MiddleCenter,true);
                var drink=HarborMarket.Items[game.QuickDrink];
                Sprite icon = weapon ? (worn ? inventory.Icon(i) : null) : potion ? HarborArt.ItemIcon(drink.kind) :
                    spell==HarborProgress.EmptySkill ? null : HarborArt.SkillIcon(spell);
                Panel(tile,-62,0,43,43,Ink);
                if(icon) Panel(tile,-62,0,39,39,Color.white,icon).preserveAspect=true;
                string category = weapon ? (worn && i==inventory.SelectedSlot ? "IN HAND" : "WEAPON "+(i+1)) :
                    potion ? (game.Bag.quickDrink==0 ? "POTION    /    AUTO" : "POTION") : "SPELL "+(i-FirstSpell+1);
                string name=weapon ? (worn ? inventory.Info(i).Title : "") :
                    potion ? drink.name+"  x"+game.Bag.Count(drink.kind) :
                    spell==HarborProgress.EmptySkill ? "" : HarborSkills.Get(spell).name;
                Label(tile,category,50,name==""?0:11,166,20,13,target==i?Mint:Grey,TextAnchor.MiddleLeft,true);
                // A quick potion the pack has run out of would fail silently mid-fight; flag it everywhere the rail shows.
                bool dry=potion && game.Bag.Count(drink.kind)==0;
                if(name!="") Label(tile,name,50,-10,166,22,16,dry?Gold:Cream,TextAnchor.MiddleLeft,true);
            }
            armoryDevice = -1;
            RefreshArmoryHints();
        }

        void SpellLoadout(Transform panel, Action close, bool smith, int target, int preview, string message, int selected)
        {
            int slot=target-FirstSpell;
            var p=game.Progress;
            int current=p.Skill(slot);
            if(preview<0)
            {
                preview=current;
                if(current==HarborProgress.EmptySkill)
                {
                    preview=0;
                    for(int i=0;i<HarborSkills.All.Length;i++)
                        if(game.CanUseSkill(i) && (slot==2 || i<7)) { preview=i; break; }
                }
            }
            LoadoutRail(panel,close,smith,target,preview);
            Label(panel,"SPELLS",-42,197,386,28,16,Grey,TextAnchor.MiddleLeft,true);
            Label(panel,"SPELL DETAILS",357,197,364,28,16,Grey,TextAnchor.MiddleLeft,true);
            for(int i=0;i<HarborSkills.All.Length;i++)
            {
                int id=i;
                bool known=game.CanUseSkill(i);
                var card=ArmoryTile(panel,"Spell "+i,-174+132*(i%3),116-127*(i/3),123,117,
                    i==preview,()=>Equipment(close,smith,target,id));
                if(!known) { Label(card,"?",0,0,66,58,32,Grey); continue; }
                Panel(card,0,16,58,58,Color.white,HarborArt.SkillIcon(id));
                Label(card,HarborSkills.Get(i).name,0,-33,115,40,15,Cream,TextAnchor.MiddleCenter,true);
                for(int s=0;s<3;s++)
                    if(p.Skill(s)==id) Label(card,(s+1).ToString(),-47,43,21,22,14,Mint);
            }
            var details=Panel(panel,358,-14,366,374,Blue).rectTransform;
            bool knownSkill=game.CanUseSkill(preview);
            Panel(details,0,183,366,4,knownSkill?Mint:Edge);
            if(knownSkill)
            {
                var skill=HarborSkills.Get(preview);
                Panel(details,0,124,80,80,Color.white,HarborArt.SkillIcon(preview));
                Label(details,skill.name,0,64,326,38,24,Cream,TextAnchor.MiddleCenter,true);
                Label(details,(preview>=7?"Ultimate":"Spell")+"    /    "+skill.Cost,0,29,324,27,17,Gold);
                Label(details,skill.description,0,-30,326,81,18,Cream);
                bool clear=current==preview;
                bool allowed=p.CanEquipSkill(slot,clear?HarborProgress.EmptySkill:preview,game.AllAccess);
                if(allowed)
                    ActionButton(details,clear?"Clear slot "+(slot+1):"Equip in slot "+(slot+1),0,-140,306,()=>{
                        if(!p.EquipSkill(slot,clear?HarborProgress.EmptySkill:preview,game.AllAccess)) return;
                        game.Save();
                        PlayChime();
                        Equipment(close,smith,target,preview,clear?"Slot cleared.":skill.name+" equipped.",target);
                    },true,47);
                else Label(details,preview>=7?"Ultimates use slot 3.":"Clear the ultimate before swapping.",0,-134,312,60,17,Gold);
            }
            else
            {
                Label(details,"Unlearned",0,41,312,47,24,Cream);
                Label(details,SkillLead(preview),0,-34,326,92,17,Grey);
            }
            FinishLoadout(panel,close,message??"Choose a spell, then confirm on the right. Select it again to clear its slot.",
                selected<0?PotionSlot+1+preview:selected,message!=null?Mint:Grey);
        }

        void PotionLoadout(Transform panel, Action close, bool smith, string message, int selected)
        {
            LoadoutRail(panel,close,smith,PotionSlot,-1);
            int carried=game.Bag.tonics+game.Bag.elixirs;
            Label(panel,"QUICK POTION",150,197,770,28,16,Grey,TextAnchor.MiddleLeft,true);
            for(int i=0;i<3;i++)
            {
                int kind=i==0 ? 0 : i==1 ? HarborMarket.Tonic : HarborMarket.Elixir;
                int index=buttons.Count;
                bool active=game.Bag.quickDrink==kind;
                var item=HarborMarket.Items[kind==0 ? game.Bag.AutoDrink : kind];
                string title=kind==0 ? "Automatic" : item.name;
                var card=ArmoryTile(panel,"Potion "+kind,153,118-i*127,778,111,active,()=>{
                    game.Bag.quickDrink=kind;
                    game.Save();
                    PlayChime();
                    Equipment(close,smith,PotionSlot,-1,title+" selected."+
                        (game.Bag.Count(game.QuickDrink)==0?"   None in pack.":""),index);
                });
                Panel(card,-326,0,70,70,Color.white,HarborArt.ItemIcon(item.kind)).preserveAspect=true;
                Label(card,title,-22,19,498,34,23,Cream,TextAnchor.MiddleLeft,true);
                Label(card,kind==0?"Use a tonic first, then an elixir.":item.effect,-22,-17,498,32,17,Grey,TextAnchor.MiddleLeft);
                if(kind!=0) Label(card,"x"+game.Bag.Count(kind),216,15,78,32,20,Gold);
                bool empty=kind==0?carried==0:game.Bag.Count(kind)==0;
                Label(card,!active?"Choose":empty?"Empty":"Selected",310,0,142,34,18,!active?Cream:empty?Gold:Mint,TextAnchor.MiddleCenter,true);
            }
            bool dry=game.Bag.Count(game.QuickDrink)==0;
            string idle=!dry && HarborSettings.UsingPad?"In the field, D-pad Left selects the other potion. D-pad Up drinks it.":
                !dry?"A fixed selection never uses your other potion. Both share a cooldown.":
                carried>0?"Out of "+HarborMarket.Items[game.QuickDrink].name+". Choose Automatic or a potion you carry.":
                "No tonics or elixirs in pack. Visit a shop or brew with 2 herbs.";
            FinishLoadout(panel,close,message??idle,selected<0?PotionSlot:selected,dry?Gold:message!=null?Mint:Grey);
        }

        void FinishLoadout(Transform panel, Action close, string hint, int selected, Color tone)
        {
            Panel(panel,0,-219,1082,2,Edge);
            Label(panel,hint,-130,-264,820,52,18,tone,TextAnchor.MiddleLeft);
            ActionButton(panel,"Back",423,-264,235,close,false,47);
            Select(selected);
        }

        void Equipment(Action close, bool smith = false, int target = -1, int preview = -1,
            string message = null, int selected = -1, bool failed = false)
        {
            var inventory = ActiveInventory.Instance;
            if (!inventory || inventory.Count == 0) return;
            Begin(Page.Equipment, close);
            var data = game.Armory;
            if (target < 0) target = Mathf.Max(0, inventory.SelectedSlot);
            armorySlot = target;
            var panel = Frame(root, 0, 0, 1160, 648);
            Label(panel, smith ? "Bram's smithy" : "Armory", -365, 266, 352, 54, 36, Gold, TextAnchor.MiddleLeft, true);
            string totals = smith ? GoldNow + " G     " + game.Spare(0) + " wood     " + game.Spare(1) +
                " herbs     " + game.Spare(2) + " ore" : game.UsingWatchKit ? "Weapons for this fight only" :
                game.AvailableWeapons + " / " + HarborArmory.WeaponCount + " collected";
            armoryControls = Label(panel,"",-12,268,348,38,17,Cream,TextAnchor.MiddleCenter,true);
            Label(panel, totals, 348, 268, 386, 38, 21, Mint, TextAnchor.MiddleRight, true);
            Panel(panel, 0, 226, 1082, 2, Edge);
            armoryFieldKeys = Label(panel,"",-400,197,285,28,16,Grey,TextAnchor.MiddleLeft,true);
            if(target==PotionSlot) { PotionLoadout(panel,close,smith,message,selected); return; }
            if(target>=FirstSpell) { SpellLoadout(panel,close,smith,target,preview,message,selected); return; }
            if (preview < 0) preview = smith ? HarborArmory.Spear : inventory.IdAt(target);
            bool owned = game.CanWield(preview);
            var info = inventory.CatalogInfo(preview);
            var entry = HarborArmory.Catalog[preview];
            int existing = data.SlotOf(preview);
            int rank = data.RefineLevel(preview);
            var price = game.AllAccess || !game.Progress.WeaponReady(preview,game.Growth.Level) ? default : data.Cost(preview, game.Progress);
            Label(panel, "COLLECTION", -42, 197, 386, 28, 16, Grey, TextAnchor.MiddleLeft, true);
            Label(panel, owned ? "WEAPON DETAILS" : "HOW TO UNLOCK", 357, 197, 364, 28, 16, Grey, TextAnchor.MiddleLeft, true);

            LoadoutRail(panel,close,smith,target,preview);

            for (int i = 0; i < HarborArmory.WeaponCount; i++)
            {
                int id = i, slot = data.SlotOf(id);
                bool open = game.CanWield(id);
                float x = -174 + 132 * (i % 3), y = 129 - 95 * (i / 3);
                var card = ArmoryTile(panel, "Preview " + HarborArmory.Catalog[id].key, x, y, 123, 87,
                    id == preview, () => {
                        if(open && !game.AllAccess && (data.fresh & 1<<id)!=0) { data.fresh &= ~(1<<id); game.Save(); }
                        Equipment(close, smith, target, id);
                    });
                var icon = inventory.CatalogIcon(id);
                if (icon) Panel(card, 0, 13, 48, 48, open ? Color.white : Hex(0x8999b2), icon).preserveAspect = true;
                if (open && slot >= 0) Label(card, (slot + 1).ToString(), -45, 27, 22, 20, 15, Mint, TextAnchor.MiddleCenter, true);
                if (!open)
                {
                    Panel(card, 43, 26, 15, 12, Gold);
                    Panel(card, 43, 33, 11, 8, Gold);
                    Panel(card, 43, 32, 6, 4, Ink);
                    Panel(card, 43, 26, 3, 5, Ink);
                }
                else if (!game.AllAccess && (data.fresh & 1<<id)!=0) Label(card,"NEW",39,28,42,20,13,Gold,TextAnchor.MiddleCenter,true);
                else if (data.RefineLevel(id) > 0) Label(card, "+" + data.RefineLevel(id), 42, 26, 30, 20, 15, Gold);
                Label(card, HarborArmory.Catalog[i].title, 0, -25, 115, 30, 15, open ? Cream : Grey, TextAnchor.MiddleCenter, true);
            }

            var details = Panel(panel, 358, -14, 366, 374, Blue).rectTransform;
            Panel(details, 0, 183, 366, 4, owned ? Mint : Gold);
            var art = inventory.CatalogIcon(preview);
            if (art) Panel(details, -128, 129, 83, 83, Color.white, art).preserveAspect = true;
            Label(details, entry.style + (owned ? "    /    +" + rank : "    /    LOCKED"), 39, 145, 236, 24, 15,
                owned ? Mint : Gold, TextAnchor.MiddleLeft, true);
            Label(details, entry.title, 43, 113, 244, 40, 24, Cream, TextAnchor.MiddleLeft, true);
            Panel(details, 0, 79, 322, 2, Edge);
            void Stat(float x, string key, string value)
            {
                Label(details, key, x, 54, 110, 23, 14, Grey, TextAnchor.MiddleCenter, true);
                Label(details, value, x, 24, 109, 33, 22, Cream, TextAnchor.MiddleCenter, true);
            }
            int hits = preview == HarborArmory.Scattergun ? 5 : preview == HarborArmory.FrostGrimoire ? 2 : 1;
            Stat(-110, "DAMAGE", info ? info.Damage + (hits == 1 ? "" : " x " + hits) : "-");
            Stat(0, "COOLDOWN", info ? info.Cooldown.ToString("0.##") + " s" : "-");
            Stat(110, preview==HarborArmory.Oathblade ? "WAVE RANGE" : "RANGE", (info && info.Reach > 0 ? info.Reach : entry.range).ToString("0.#") + " m");
            string spend = HarborArmory.Energy(preview, rank) + " STA" +
                (HarborArmory.Mana(preview) > 0 ? " + " + HarborArmory.Mana(preview) + " MP" : "");
            Label(details, spend + (rank >= 5 ? "   /   AWAKENED" : ""), 0, -6, 326, 22, 16, Gold, TextAnchor.MiddleCenter, true);
            Label(details, rank >= 5 ? HarborArmory.Milestone(preview, rank) : entry.trait, 0, -36, 326, 40, 16, Cream);
            string hint = !owned ? (preview == HarborArmory.Oathblade ? entry.unlockHint : "Locked") : existing < 0 ? "In collection. Choose a slot on the left." :
                existing == target ? "Already in slot " + (target+1) + "." :
                "Swap slots " + (existing+1) + " and " + (target+1) + ".";
            if (smith && owned && price.gold > 0)
            {
                if (game.Bag.forgeStock[price.material] < price.units)
                    hint = HarborArmory.Sources[price.material];
                else if (game.Bag.forgeStock[HarborArmory.Shard] < price.shards)
                    hint = HarborArmory.Sources[HarborArmory.Shard];
                else if (game.Bag.forgeStock[HarborArmory.Core] < price.cores)
                    hint = HarborArmory.Sources[HarborArmory.Core];
                else hint = HarborArmory.Milestone(preview, rank+1);
            }
            if (owned)
            {
                string extra = preview == HarborArmory.Oathblade && info ?
                    HarborSettings.MoonHint+"   Waves "+info.Damage+" x 2   /   "+HarborArmory.HeavyCost(info.Energy)+" STA" :
                    HarborSettings.UsingPad && info ?
                    HarborSettings.HeavyHint+" heavy   "+HarborArmory.HeavyDamage(info.Damage)+(hits>1?" x "+hits:"")+" DMG   /   "+HarborArmory.HeavyCost(info.Energy)+" STA" :
                    "Counter  /  " + HarborArmory.Riposte(preview).name;
                Label(details,extra,0,-68,326,22,16,Gold,TextAnchor.MiddleCenter,true);
            }
            Label(details, hint, 0, owned ? -98 : -77, 328, owned ? 38 : 52, 16, owned ? Mint : Gold);
            if (owned && info)
            {
                string verb = existing < 0 ? "Equip in slot " : existing == target ? "Wield slot " : "Swap into slot ";
                ActionButton(details, verb + (target+1), 0, -150, 306, () =>
                {
                    if (inventory.Assign(target, preview))
                    {
                        PlayChime();
                        Equipment(close, smith, target, preview, entry.title + " equipped in slot " + (target+1) + ".");
                    }
                    else Equipment(close, smith, target, preview, "Can't change weapons right now. Try again in a moment.", failed: true);
                }, true, 47);
            }
            else Label(details, price.gold > 0 ? "Forge for  " + PriceLine(price) : "Unavailable", 0, -141, 332, 62, 18, Grey, TextAnchor.MiddleCenter, true);

            Panel(panel, 0, -219, 1082, 2, Edge);
            if (smith && price.gold > 0)
            {
                string verb = owned ? "Refine to +" + (rank+1) : "Forge";
                string cost = PriceLine(price);
                bool enough = price.Affordable(GoldNow, game.Bag, game.Progress);
                Label(panel, message ?? (enough ? cost : "Need   " + cost), -277, -264, 526, 54, 18,
                    failed ? Gold : enough || message != null ? Mint : Gold, TextAnchor.MiddleLeft, true);
                ActionButton(panel, verb, 151, -264, 274, () =>
                {
                    void Again(string note) => Equipment(close, true, target, preview, note);
                    if (!enough) { Again("Short on supplies. Recipe   /   " + cost); return; }
                    string comparison=owned && info ? $"DMG   {info.Damage} > {info.DamageAt(rank+1)}     STA   {info.Energy} > {HarborArmory.Energy(preview,rank+1)}\n" : "";
                    Confirm(verb + "   /   " + entry.title, comparison + cost + (owned ? "\n" + HarborArmory.Milestone(preview, rank+1) : ""),
                        verb, () => {
                            bool done = game.CraftEquipment(preview, owned ? rank : -1);
                            if (done) PlayChime();
                            Again(done ? entry.title + (owned ? " refined to +" + (rank+1) : " added to your collection.") : "No supplies spent.");
                        }, () => Again(null));
                }, enough, 47);
            }
            else
            {
                string help = smith ? (!owned ? "Locked" :
                    rank >= HarborArmory.ChapterOneMax ? "Awakened   /   Chapter 1 maximum reached." :
                    game.Progress.RefineCap == 2 ? "Defeat the Kiln Warden to unlock +3 and lower stamina costs." :
                    game.Progress.RefineCap == 3 ? "Defeat the Tide Oracle to unlock +4." :
                    "Recover 3 inland relics to unlock +5 awakening.") :
                    "Choose a slot on the left, then select a weapon and confirm on the right.";
                Label(panel, message ?? help, -130, -264, 820, 52, 18, failed ? Gold : message != null ? Mint : Grey, TextAnchor.MiddleLeft);
            }
            ActionButton(panel, smith ? "Back to shop" : "Back", 423, -264, 235, close, false, 47);
            Select(selected < 0 ? PotionSlot + 1 + preview : selected);
        }
    }
}
