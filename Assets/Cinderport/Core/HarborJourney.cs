using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Cinderport
{
    public sealed partial class HarborGame
    {
        // Reserve the transition for the entire original exit fade. In the old
        // Windows player some of the newer original exits have no destination.
        internal bool Cross(string destination, string entrance, AreaExit portal = null)
        {
            destination = HarborPlaces.Name(destination);
            if (portal)
            {
                // The waylight menu pauses time, so the normal walk-on trigger
                // cannot be used here. Verify the actual gate before leaving.
                if (busy || inMenu || !World || World.NearestLight(true)?.portal != portal) return false;
            }
            else if (Blocked) return false;
            if (!PlayerHealth.Instance || PlayerHealth.Instance.isDead) return false;
            if (string.IsNullOrEmpty(destination) || !HarborPlaces.CanLoad(destination))
            {
                ui.Notify("This passage is closed in this build. Take another route.");
                return false;
            }
            busy = true;
            if (portal)
            {
                ui.Clear();
                Time.timeScale=1;
            }
            // Place the hero next to the visible waylight. The forest entrance
            // is under the canopy and the legacy ruins spawn sits behind the HUD.
            if (destination==Home && entrance=="E1Entry")
                fieldLanding=HarborWorld.ForestPortal+Vector2.right*.68f;
            else if (destination==HarborPeople.Ruins && entrance=="ruinsEntry")
                fieldLanding=new Vector2(-15.12f,-8.84f);
            if (SceneManagement.Instance) SceneManagement.Instance.SetTransitionName(entrance);
            if (UIFade.Instance) UIFade.Instance.FadeToBlack();
            StartCoroutine(CrossAfterFade(destination));
            return true;
        }

        IEnumerator CrossAfterFade(string destination)
        {
            yield return new WaitForSeconds(.65f);
            ui.Loading(destination);
            SceneManager.LoadSceneAsync(HarborPlaces.BuildName(destination));
        }

        internal void Sail(string scene)
        {
            if (busy) return;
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
                if (Progress.journey) ui.Sailing();
                else Sail(Home);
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
            p.Meet(id, Bag);
            if (wood && p.mended)
            {
                int xp = Growth.Earn(8);
                Save();
                return "Ferry mended   /   +1 tonic" + (xp > 0 ? "   +" + xp + " XP" : "") + "   /   Visit Linn";
            }
            if (chart && p.chart)
            {
                // Regrown resources give no more XP. Everyone should be able
                // to try one upgrade when the first waylight comes on.
                int xp = Growth.RepairCompass();
                Save();
                return "Compass repaired" + (xp > 0 ? "   /   +" + xp + " XP" : "") +
                    (Growth.Ready ? "   /   Level up at the ferry light" : "   /   Sail northeast");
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
            if (letter && p.letter) return "Pip's letter received. Follow the east road.";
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
            if (Area!=0 || busy || !job.Deliver(Progress,Bag)) return "No supplies traded.";
            int xp=Growth.Earn(15);
            EconomyManager.Instance.AddGold(5);
            Save();
            return job.title+"   /   +5 gold"+(xp>0?"   +"+xp+" XP":"");
        }

        internal string UseSupplies(int recipe)
        {
            var life=PlayerHealth.Instance;
            if (!life || life.isDead || busy || inMenu) return "Cannot use supplies now.";
            string result;
            switch(recipe)
            {
                case 0:
                    if (Bag.tonics < 1) return "Brew a tonic with two herbs first.";
                    if (life.IsAtFullHealth && Mana >= Growth.MaxMana) return "Your HP and MP are already full.";
                    Bag.tonics--;
                    life.RestoreLife(life.MaxLife,life.Life + 4,life.DefenseMultiplier);
                    Mana=Mathf.Min(Growth.MaxMana,Mana+12);
                    result = "Tonic used. You feel the warmth of the wood.";
                    break;
                case 1:
                    if (Spare(1)<2) return "You need two spare herbs.";
                    if (Bag.Add(3,1)==0) return "Your tonic pouch is full.";
                    Bag.herbs-=2;
                    result = "You brewed a tonic.";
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

        internal void Dispel(int id)
        {
            if (busy || Area < 3 || !PlayerHealth.Instance || PlayerHealth.Instance.isDead ||
                !Progress.ClearHerald(id)) return;
            int xp = Growth.Earn(12);
            Save();
            ui.Notify((xp > 0 ? "+" + xp + " XP   /   " : "") + Objective);
        }
    }
}
