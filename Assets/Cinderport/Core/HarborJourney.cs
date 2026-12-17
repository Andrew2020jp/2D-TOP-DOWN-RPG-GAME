using System.Collections;
using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborGame
    {
        // Reserve the transition for the entire original exit fade. In the old
        // Windows player some of the newer original exits have no destination.
        internal bool Cross(string destination, string entrance, AreaExit portal = null)
        {
            if (FightingBoss) { Notify("Defeat the boss to open the exit."); return false; }
            return CrossGate(destination, entrance, portal, false);
        }

        internal void LeaveInlandArena()
        {
            if (busy || inMenu) return;
            // Retreat to the approach map, even when the fight seals its normal exit.
            switch (SceneName)
            {
                case HarborPlaces.SlimeKingsHall: CrossGate(HarborPlaces.BellRuins, "tpRuins", null, true); break;
                case HarborPlaces.GhostCourt: CrossGate(HarborPlaces.ChapelYard, "Basement before boss entry", null, true); break;
                case HarborPlaces.CrystalKeep: CrossGate(HarborPlaces.LanternBridge, "BossBefore", null, true); break;
                case HarborPlaces.BriarKeep: CrossGate(HarborPlaces.BriarHollow, "BossBefore2", null, true); break;
                case HarborPlaces.SpiderDen: CrossGate(HarborPlaces.OldCrossing, "EEntry", null, true); break;
            }
        }

        bool CrossGate(string destination, string entrance, AreaExit portal, bool retreat)
        {
            destination = HarborPlaces.Name(destination);
            if (portal)
            {
                // The waylight menu pauses time, so the normal walk-on trigger
                // cannot be used here. Verify the actual gate before leaving.
                if (busy || inMenu || !World || World.NearestLight(true)?.portal != portal) return false;
            }
            else if (!retreat && Blocked) return false;
            if (!PlayerHealth.Instance || PlayerHealth.Instance.isDead) return false;
            if (string.IsNullOrEmpty(destination) || !HarborPlaces.CanLoad(destination))
            {
                ui.Notify("This passage is closed in this build. Take another route.");
                return false;
            }
            if (retreat)
            {
                ui.Clear();
                Time.timeScale = 1;
            }
            busy = true;
            if (portal)
            {
                HarborGame.RestoreStatus(false);
                ui.Clear();
                Time.timeScale=1;
            }
            // Place the hero next to the visible waylight. The forest entrance
            // is under the canopy and the legacy ruins spawn sits behind the HUD.
            if (destination==Home && entrance=="E1Entry")
                fieldLanding=HarborWorld.ForestPortal+Vector2.right*.68f;
            else if (destination==HarborPeople.Ruins && entrance=="ruinsEntry")
                fieldLanding=new Vector2(-15.12f,-8.84f);
            trailDirection = GateDirection(entrance);
            departure = SceneName;
            if (SceneManagement.Instance) SceneManagement.Instance.SetTransitionName(entrance);
            // Boss entrances keep the departure scene visible until the arena is ready.
            if (HarborPlaces.IsArena(destination))
            {
                return LoadDestination(destination);
            }
            if (UIFade.Instance) UIFade.Instance.FadeToBlack();
            ui.Loading(destination);
            StartCoroutine(CrossAfterFade(destination));
            return true;
        }

        // Direction at the far end. Several roads turn, and the hall is a portal hub.
        static Vector2 GateDirection(string entrance)
        {
            switch (entrance)
            {
                case "WEntry": case "3To4": case "BossEntry2": case "ABossEntry":
                case "Basement Entry": case "WaystoneToRuins": case "tpTpStatue":
                case "E1Entry": return Vector2.right;
                case "EEntry": case "BossBefore2": case "A1Entry":
                case "tpSlimeKingArea": case "2Exit1": return Vector2.left;
                case "GroveEast": return Vector2.up;
                case "3Entry-1": case "2Entry": case "BossBefore": case "tpRuins":
                case "Basement before boss entry": return Vector2.down;
                default: return Vector2.up;
            }
        }

        IEnumerator CrossAfterFade(string destination)
        {
            yield return new WaitForSecondsRealtime(.65f);
            LoadDestination(destination);
        }

        internal void Sail(string scene)
        {
            if (busy || FightingBoss) return;
            HarborGame.RestoreStatus(false);
            if (scene == HarborPeople.Ruins) fieldLanding = new Vector2(4.6f, -.6f);
            if (scene == HarborPeople.Crossing) fieldLanding = new Vector2(7.35f, 4.8f);
            Save();
            Travel(scene);
        }

        void Ferry()
        {
            if (Progress.NeedsChart) { ui.Notify("Ferry closed. Repair the compass with Nessa."); return; }
            if (Area == 0)
            {
                ui.Sailing();
            }
            else if (World && World.HasFerry)
            {
                if (Progress.NeedsLens && SceneName != HarborPeople.Ruins)
                    Sail(HarborPeople.Ruins);
                else Sail(HarborWorld.Names[0]);
            }
        }

        string Meet(int id)
        {
            var p = Progress;
            bool first = !p.Met(id);
            bool letter = p.NeedsLetter, chart = p.NeedsChart, lens = p.NeedsLens;
            bool wood = p.NeedsSupplies;
            int mail = HarborMail.Pending(p, id);
            p.Meet(id, Bag);
            if (wood && p.mended)
            {
                int xp = Growth.Earn(8);
                Save();
                return "Ferry mended   /   +1 tonic" + (xp > 0 ? "   +" + xp + " XP" : "");
            }
            if (chart && p.chart)
            {
                // Regrown resources give no more XP. Everyone should be able
                // to try one upgrade when the first waylight comes on.
                int xp = Growth.RepairCompass();
                Save();
                return "Compass repaired" + (xp > 0 ? "   /   +" + xp + " XP" : "") +
                    (LevelReady ? "   /   Level up at the ferry light" : "");
            }
            if (id == HarborProgress.Doran && p.TryStamp())
            {
                int xp = Growth.Earn(40);
                EconomyManager.Instance.AddGold(12);
                Save();
                return "Travel book complete!   +12 gold" + (xp > 0 ? "   +" + xp + " XP" : "");
            }
            if (id == HarborProgress.Grete && p.CanReturnSong)
            {
                p.songReturned = true;
                int xp = Growth.Earn(90);
                EconomyManager.Instance.AddGold(20);
                Save();
                return "The sailing song   /   +20 gold" + (xp > 0 ? "   +" + xp + " XP" : "");
            }
            Save();
            if (mail >= 0) return "Reply from " + HarborPeople.Name(id) + "   /   Journal   /   Inland mail";
            if (letter && p.letter) return Objective;
            if (lens && p.lens) return "Spare lens received. Use the ferry by the door.";
            if (first && HarborProgress.CarriesVerse(id))
                return p.CanReturnSong ? "Song complete. Bring all four verses to Grete." :
                    "Sailing song   /   " + p.Verses + " of 4 verses found";
            if (first) return "Guest book   /   " + HarborPeople.Name(id) + "   (" + p.People + " / " + HarborProgress.FolkCount + ")";
            return Objective;
        }

        // Keep each delivery possible even when the player crafts before meeting its owner.
        internal int Spare(int kind) => Progress.Spare(Bag,kind);

        internal string Deliver(HarborErrand job)
        {
            if ((job.IsField ? SceneName!=HarborPlaces.Eastwatch : Area!=0) || busy || !job.Deliver(Progress,Bag)) return "No supplies traded.";
            int xp=Growth.Earn(15);
            EconomyManager.Instance.AddGold(5);
            Save();
            return (job.IsField && Progress.apprentice ? job.Reward : job.title)+"   /   +5 gold"+(xp>0?"   +"+xp+" XP":"");
        }

        internal string UseSupplies(int recipe)
        {
            var life=PlayerHealth.Instance;
            if (!life || life.isDead || busy || inMenu) return "Cannot use supplies now.";
            string result;
            switch(recipe)
            {
                case 0:
                    return UseConsumable(HarborMarket.Tonic);
                case 1:
                    if (Spare(1)<2) return "You need two spare herbs.";
                    if (Bag.AddCapped(3,1)==0) return "Your tonic pouch is full (" + SupplyPack.TonicCap + " max).";
                    Bag.herbs-=2;
                    result = "You brewed a River Tonic.";
                    break;
                case 2:
                    if (Area!=0) return "Trade at the market in Cinderport.";
                    if (Spare(0)<1 || Spare(2)<1) return "You need one spare wood and one spare ore.";
                    Bag.wood--; Bag.ore--;
                    EconomyManager.Instance.AddGold(5);
                    result = "The boatyard took your supplies.   +5 gold";
                    break;
                default: return "";
            }
            Save();
            return result;
        }

        internal string UseConsumable(int kind, bool finishingDrink=false,bool animate=false)
        {
            var life = PlayerHealth.Instance;
            if (!life || life.isDead || busy || inMenu) return "Cannot use items now.";
            if (HeroDefense.Instance && HeroDefense.Instance.Staggered) return "Recover your footing first.";
            if (Bag.Count(kind) < 1) return "You do not have any " + HarborMarket.Items[kind].name + ".";
            if (kind == HarborMarket.Tonic || kind == HarborMarket.Elixir)
            {
                if (HarborWorld.Solo) return "Potions are unavailable in a solo trial.";
                if (DrinkCooldownLeft > 0f) return "Wait " + Mathf.CeilToInt(DrinkCooldownLeft) + "s before drinking again.";
                if (life.IsAtFullHealth && Mana >= Growth.MaxMana)
                {
                    if (kind == HarborMarket.Tonic) return "Your HP and MP are already full.";
                    if (!Stamina.Instance || Stamina.Instance.CurrentStamina >= Stamina.Instance.MaxStamina)
                        return "HP, MP and Stamina are already full.";
                }
                if (!finishingDrink && (FightingBoss || InBeginning || animate))
                {
                    var defense = HeroDefense.Instance;
                    if (!defense || !defense.BeginDrink(kind)) return "Finish your action before drinking.";
                    return "Drinking...   /   Roll or guard to cancel.";
                }
            }
            string msg;
            switch (kind)
            {
                case HarborMarket.Tonic:
                    Bag.Take(kind);
                    life.RestoreLife(life.MaxLife, life.Life + 5, life.DefenseMultiplier);
                    Mana = Mathf.Min(Growth.MaxMana, Mana + 18);
                    drinkCooldownUntil = Time.time + HarborMarket.DrinkCooldown;
                    msg = "Drank River Tonic   /   +5 HP, +18 MP";
                    break;
                case HarborMarket.Elixir:
                    Bag.Take(kind);
                    RestoreStatus(false, includeParty: false);
                    drinkCooldownUntil = Time.time + HarborMarket.DrinkCooldown;
                    msg = "Drank Sunburst Elixir   /   Full HP, MP & Stamina!";
                    break;
                case HarborMarket.Whetstone:
                    Bag.Take(kind);
                    attackBuffLeft = HarborMarket.AttackBuffDuration;
                    msg = "Cinder Whetstone applied   /   +3 Attack for 60s";
                    break;
                case HarborMarket.Ward:
                    Bag.Take(kind);
                    guardBuffLeft = HarborMarket.GuardBuffDuration;
                    msg = "Aegis Salve applied   /   -35% damage taken for 60s";
                    break;
                case HarborMarket.Draught:
                    Bag.Take(kind);
                    speedBuffLeft = HarborMarket.SpeedBuffDuration;
                    msg = "Gale Draught drunk   /   +28% speed & haste for 45s";
                    break;
                default:
                    return "";
            }
            if (finishingDrink && (kind == HarborMarket.Tonic || kind == HarborMarket.Elixir) &&
                life.TryGetComponent<TravelerSkin>(out var traveler))
                traveler.FinishDrink(kind);
            else if (ui) ui.PlayChime();
            if (InBeginning && finishingDrink && kind == HarborMarket.Tonic) World.Yard.Drank();
            Save();
            return msg;
        }

        internal int QuickDrink => Bag.DrinkItem;
        internal int QuickBuff => Bag.BuffItem;

        // Changing a shortcut is not a use or a checkpoint. The next regular
        // save captures it, and an in-flight drink keeps its own DrinkKind.
        internal void CycleSupply(bool potion)
        {
            if (HarborWorld.Solo || !InlandCombat.CanAct) return;
            int current = potion ? QuickDrink : QuickBuff;
            int next = potion ? Bag.NextDrink : Bag.NextBuff;
            if (next == current)
            {
                if (Bag.Count(current) == 0)
                    Notify(potion ? "No potions in your pack." : "No buffs in your pack.");
                else
                    Notify(HarborMarket.Items[current].name + (potion ? " is your only potion." : " is your only buff."));
                return;
            }
            if (potion) Bag.quickDrink = next;
            else Bag.quickBuff = next - HarborMarket.Whetstone;
            Notify((potion ? "Potion" : "Buff") + "   /   " + HarborMarket.Items[next].name + "   x" + Bag.Count(next));
        }

        internal void UseQuickBuff()
        {
            if (HarborWorld.Solo) return;
            if (Blocked) return;
            if (QuickBuff == HarborMarket.Whetstone ? AttackBuffActive :
                QuickBuff == HarborMarket.Ward ? GuardBuffActive : SpeedBuffActive)
                Notify("Already active. Choose another buff.");
            else Notify(UseConsumable(QuickBuff));
        }

        internal bool TryQuickDrink()
        {
            if (HarborWorld.Solo) return false;
            var life = PlayerHealth.Instance;
            if (!life || life.isDead || Blocked) return false;
            int pick = QuickDrink;
            if (Bag.Count(pick) == 0)
            {
                Notify(Bag.tonics + Bag.elixirs > 0 ? "Out of " + HarborMarket.Items[pick].name +
                    (HarborSettings.UsingPad ? ". Press D-pad Left to switch." : ". Change potion in Armory.") :
                    "No tonics or elixirs in pack. Visit a shop or brew with 2 herbs.");
                return false;
            }
            string msg = UseConsumable(pick,animate:true);
            if (!HeroDefense.Instance || !HeroDefense.Instance.Drinking) Notify(msg);
            return true;
        }

        internal string BuyItem(int kind)
        {
            if ((uint)kind >= HarborMarket.Items.Length || !EconomyManager.Instance) return "Item unavailable.";
            var info = HarborMarket.Items[kind];
            if (!HarborMarket.AvailableInShop(kind, Progress))
                return info.name + " unlocks after relighting the beacon.";
            if (Bag.FullForCarry(kind))
                return "Pouch full (" + SupplyPack.CarryCap(kind) + " max) for " + info.name + ".";
            if (EconomyManager.Instance.CurrentGold < info.buyPrice)
                return "Need " + info.buyPrice + " G to buy " + info.name + ".";
            EconomyManager.Instance.SpendGold(info.buyPrice);
            Bag.AddCapped(kind, 1);
            Save();
            int cap = SupplyPack.CarryCap(kind);
            return "Bought " + info.name + "   /   " + Bag.Count(kind) + (cap < SupplyPack.Limit ? " / " + cap : " in pack");
        }

        internal string SellSupply(int kind)
        {
            if ((uint)kind > 2 || !EconomyManager.Instance) return "Cannot sell that item.";
            if (Spare(kind) < 1) return "No spare " + HarborMarket.Items[kind].name + " to sell.";
            var info = HarborMarket.Items[kind];
            Bag.Take(kind, 1);
            EconomyManager.Instance.AddGold(info.sellPrice);
            Save();
            return "Sold 1 " + info.name + "   /   +" + info.sellPrice + " G";
        }

        internal string BuyRelic(int relic)
        {
            if (!EconomyManager.Instance || !PlayerHealth.Instance) return "Unavailable.";
            int gold = EconomyManager.Instance.CurrentGold;
            if (relic == 0)
            {
                if (Progress.vitalityRelics >= HarborProgress.MaxVitalityRelics) return "Vitality Charm is at maximum.";
                if (!Progress.TryBuyVitality(gold, out int cost)) return "Need " + Progress.VitalityPrice + " G.";
                EconomyManager.Instance.SpendGold(cost);
                PlayerHealth.Instance.BuffMaxHealth(2);
                Save();
                return "Vitality Charm!   +2 Permanent Max HP";
            }
            if (relic == 1)
            {
                if (Progress.staminaRelics >= HarborProgress.MaxStaminaRelics) return "Windrunner Charm is at maximum.";
                if (!Progress.TryBuyStamina(gold, out int cost)) return "Need " + Progress.StaminaPrice + " G.";
                EconomyManager.Instance.SpendGold(cost);
                if (Stamina.Instance) Stamina.Instance.IncreaseMaxStamina(1);
                Save();
                return "Windrunner Charm!   +15 Permanent Max Stamina";
            }
            return "";
        }

        void UseRoute(int spot)
        {
            int shore = Area - 3;
            if (spot == 0) { Save(); Travel(HarborWorld.Names[0]); return; }
            if (spot == 3 && World.RouteMask == 3 && Progress.CanEnter(shore))
            {
                Save();
                Travel(HarborWorld.Names[shore+1]);
                return;
            }
            if (spot < 1 || spot > 2 || !Progress.HeraldCleared(shore * 2 + spot - 1) ||
                !Progress.Light(shore, spot - 1)) { ui.Notify(Objective); return; }
            World.Ignite(spot);
            Save();
            ui.Notify(spot == 1 ? "Seal I lit. Follow the trail to Seal II." :
                "Both seals lit! The passage is open.");
        }

        internal void Dispel(int id, bool scout)
        {
            if (busy || Area < 3 || !PlayerHealth.Instance || PlayerHealth.Instance.isDead ||
                (!scout && !Progress.ClearHerald(id))) return;
            int oldDust = Progress.skillDust;
            Progress.AddDust(scout ? 1 : 3);
            AwardExperience(12);
            int part = Area == 3 ? HarborArmory.Chitin : HarborArmory.Spirit;
            ui.BattleReward(part:part, count:Bag.AddMaterial(part,1), skillDust:Progress.skillDust-oldDust);
            if (!scout) ui.BattleReward(part:HarborArmory.Shard, count:Bag.AddMaterial(HarborArmory.Shard,1));
            Save();
            if (!scout) ui.Notify(Objective);
        }
    }
}
