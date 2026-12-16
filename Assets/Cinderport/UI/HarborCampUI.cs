using System;
using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        const int CampTabFire = 0, CampTabCook = 1, CampTabStories = 2, CampTabScenes = 3;

        internal void Camp(Action close)
        {
            if (!HarborCampWorld.CanMakeCamp(out string reason))
            {
                CampBlocked(close, reason);
                return;
            }
            OpenClearing();
        }

        void CampBlocked(Action close, string reason)
        {
            Begin(Page.People, close);
            var frame = Frame(root, 0, 0, 620, 290);
            Label(frame, "Cannot make camp", 0, 82, 540, 48, 30, Gold, TextAnchor.MiddleCenter, true);
            Label(frame, reason ?? "Move to a safe outdoor clearing before pitching camp.", 0, 8, 520, 74, 20, Cream);
            ActionButton(frame, "Back", 0, -86, 220, close, true);
            Select(0);
        }

        void CampPage(Action close, int tab, int selected, string message)
        {
            Begin(Page.People, close);
            var p = game.Progress;
            var bag = game.Bag;
            var frame = Frame(root, 0, 0, 1060, 640);

            Label(frame, "Camp", -310, 272, 340, 46, 32, Gold, TextAnchor.MiddleLeft, true);
            Label(frame, game.World && game.World.InFrontier ? Frontier.Names[game.World.Wild.zone] : HarborPlaces.Name(game.SceneName),
                -20, 274, 420, 32, 18, Mint, TextAnchor.MiddleCenter, true);
            Label(frame, VitalsLine(), 315, 282, 360, 26, 16, Cream, TextAnchor.MiddleRight, true);
            string mealStatus = p.HasActiveMeal
                ? "Meal: " + HarborCamp.Recipes[p.campMealKind - 1].name + " (" + FormatMealTime(p.campMealLeft) + ")"
                : "No camp meal active";
            Label(frame, mealStatus, 315, 256, 360, 24, 15, p.HasActiveMeal ? Gold : Grey, TextAnchor.MiddleRight);
            Panel(frame, 0, 236, 976, 2, Edge);

            int cookable = 0;
            for (int i = 0; i < HarborCamp.RecipeCount; i++)
                if (p.CanCookMeal(i, bag)) cookable++;
            int seenScenes = 0;
            bool storyReady = false;
            for (int i = 0; i < HarborCamp.SceneCount; i++)
                if (p.CampEventSeen(i)) seenScenes++;
            for (int i = 0; i < HarborCompanions.Count; i++)
                if (p.Recruited(i) && (p.CompanionStory(i) == 0 || p.CompanionStory(i) == 4)) storyReady = true;

            ActionButton(frame, "Campfire & Rest", -366, 200, 232, () => CampPage(close, CampTabFire, 0, null), tab == CampTabFire, 42);
            ActionButton(frame, "Cook  (" + cookable + ")", -122, 200, 232, () => CampPage(close, CampTabCook, 1, null), tab == CampTabCook, 42);
            ActionButton(frame, storyReady ? "Stories  *" : "Stories", 122, 200, 232, () => CampPage(close, CampTabStories, 2, null), tab == CampTabStories, 42);
            ActionButton(frame, "Scenes  " + seenScenes + "/" + HarborCamp.SceneCount, 366, 200, 232, () => CampPage(close, CampTabScenes, 3, null), tab == CampTabScenes, 42);

            if (tab == CampTabFire) DrawCampFireTab(frame, close);
            else if (tab == CampTabCook) DrawCampCookTab(frame, close);
            else if (tab == CampTabStories) DrawCampStoriesTab(frame, close);
            else DrawCampScenesTab(frame, close);

            Panel(frame, 0, -214, 976, 2, Edge);
            string foot = message ?? "Rest to refresh camp chats. Meals and relics help in battle.";
            Label(frame, foot, -110, -254, 740, 44, 17, message != null ? Mint : Cream, TextAnchor.MiddleLeft, message != null);
            ActionButton(frame, "Back", 386, -254, 200, close, false, 46);
            Select(Mathf.Clamp(selected, 0, buttons.Count - 1));
        }

        void DrawCampFireTab(RectTransform frame, Action close)
        {
            var p = game.Progress;
            bool night = p.IsNight;

            for (int i = 0; i < HarborCompanions.Count; i++)
            {
                int id = i;
                var profile = HarborCompanions.All[id];
                bool met = p.Recruited(id);
                int bond = p.CompanionBond(id);
                int tier = p.CompanionBondTier(id);
                bool hasRelic = p.HasCompanionRelic(id);
                float x = (id - 1) * 326f;

                var card = Panel(frame, x, 38, 312, 256, Blue).transform;
                var portrait = Panel(card, -98, 66, 86, 94, met ? Color.white : Hex(0x090e24), HarborArt.CompanionPortrait(id));
                portrait.preserveAspect = true;

                Label(card, profile.name, 46, 94, 184, 30, 22, met ? Gold : Grey, TextAnchor.MiddleLeft, true);
                Label(card, met ? (p.Following(id) ? "Following" : "At home") + "  /  Lv." + p.CompanionLevel(id) : "Not recruited",
                    46, 68, 184, 22, 14, met ? Mint : Grey, TextAnchor.MiddleLeft);
                Label(card, met ? HarborCamp.BondTierNames[tier] + " (" + bond + "/100)" : "Bond locked",
                    46, 44, 184, 22, 14, met ? Cream : Grey, TextAnchor.MiddleLeft, true);

                Panel(card, 46, 24, 178, 8, Ink);
                if (met && bond > 0)
                {
                    float w = 176f * bond / HarborCamp.MaxBond;
                    Panel(card, -42f + w * .5f, 24, w, 6, hasRelic ? Gold : Mint);
                }

                string badge = !met ? profile.location
                    : hasRelic ? "Relic: " + HarborCamp.Relics[id].name
                    : HarborCamp.StoryTitles[id] + " (" + p.CompanionStory(id) + "/5)";
                Label(card, badge, 0, -14, 286, 28, 15, hasRelic ? Gold : met ? Mint : Grey, TextAnchor.MiddleCenter, true);
                Label(card, HarborCamp.StoryObjective(p, id), 0, -52, 286, 46, 14, met ? Cream : Grey);

                if (met)
                {
                    int btnIdx = buttons.Count;
                    string talkLabel = p.CampChatted(id) ? "Chat again" : "Chat  (+Bond)";
                    ActionButton(card, talkLabel, 0, -98, 260, () =>
                    {
                        p.TryCampChat(id, out int gain);
                        if (gain > 0) game.Save();
                        string line = HarborCamp.CampChatLine(id, p.CompanionBondTier(id), night, hasRelic, p.campVisits);
                        ShowCampChat(id, line, gain, () => CampPage(close, CampTabFire, btnIdx,
                            gain > 0 ? profile.name + " enjoyed the chat!  (+" + gain + " Bond)" : "Shared a quiet moment with " + profile.name + "."));
                    }, !p.CampChatted(id), 38);
                }
                else
                {
                    Label(card, "Recruit to unlock camp", 0, -98, 260, 34, 15, Grey);
                }
            }

            var restBar = Panel(frame, 0, -150, 976, 98, Blue).transform;
            Label(restBar, "Campfire Rest   /   Restore your party",
                0, 28, 920, 26, 17, Gold, TextAnchor.MiddleCenter, true);

            int shortIdx = buttons.Count;
            ActionButton(restBar, "Short rest  /  50%", -312, -16, 290, () =>
            {
                PerformCampRest(false, 3, out string msg);
                CampPage(close, CampTabFire, shortIdx, msg);
            }, false, 42);

            int dawnHours = HarborCamp.HoursUntil(p.Hour, 7);
            int dawnIdx = buttons.Count;
            ActionButton(restBar, "Rest until morning", 0, -16, 298, () =>
            {
                PerformCampRest(true, dawnHours, out string msg);
                CampPage(close, CampTabFire, dawnIdx, msg);
            }, true, 42);

            int nightHours = HarborCamp.HoursUntil(p.Hour, 20);
            int nightIdx = buttons.Count;
            ActionButton(restBar, "Rest until night", 312, -16, 290, () =>
            {
                PerformCampRest(true, nightHours, out string msg);
                CampPage(close, CampTabFire, nightIdx, msg);
            }, false, 42);
        }

        void DrawCampCookTab(RectTransform frame, Action close)
        {
            var p = game.Progress;
            var bag = game.Bag;
            int gel = bag.forgeStock != null && bag.forgeStock.Length > HarborArmory.Gel ? bag.forgeStock[HarborArmory.Gel] : 0;
            int chitin = bag.forgeStock != null && bag.forgeStock.Length > HarborArmory.Chitin ? bag.forgeStock[HarborArmory.Chitin] : 0;

            var pantry = Panel(frame, 0, 148, 976, 38, Ink).transform;
            Label(pantry,
                "Spare Pantry:   Wood x" + game.Spare(0) + "     Herbs x" + game.Spare(1) +
                "     Ore x" + game.Spare(2) + "     Slime gel x" + gel + "     Chitin x" + chitin,
                0, 0, 940, 30, 16, Cream, TextAnchor.MiddleCenter, true);

            for (int i = 0; i < HarborCamp.RecipeCount; i++)
            {
                int idx = i;
                var r = HarborCamp.Recipes[idx];
                bool can = p.CanCookMeal(idx, bag);
                bool activeMeal = p.campMealKind == idx + 1 && p.campMealLeft > 0f;
                float x = (idx % 2 == 0) ? -245f : 245f;
                float y = 66f - (idx / 2) * 112f;

                var card = Panel(frame, x, y, 478, 102, Blue).transform;
                var icon = Panel(card, -200, 0, 56, 56, can ? Color.white : Hex(0x6884a6, .55f), HarborArt.Supply(r.icon));
                icon.preserveAspect = true;

                Label(card, r.name + (activeMeal ? "  [ACTIVE]" : ""), -30, 30, 260, 26, 18, activeMeal ? Mint : Gold, TextAnchor.MiddleLeft, true);
                Label(card, r.costText + "   /   " + r.favoriteText, -30, 4, 260, 22, 14, Mint, TextAnchor.MiddleLeft);
                Label(card, r.effectText, -30, -26, 260, 34, 13, Cream, TextAnchor.MiddleLeft);

                int btnIdx = buttons.Count;
                ActionButton(card, can ? "Cook" : "Need items", 164, 0, 126, () =>
                {
                    if (!p.TryCookMeal(idx, bag, out int bondGain, out string favNote))
                    {
                        CampPage(close, CampTabCook, btnIdx, "Need " + r.costText + " (quest supplies stay reserved).");
                        return;
                    }
                    ApplyMealImmediate(r);
                    game.Save();
                    PlayChime();
                    string note = "Cooked " + r.name + "!";
                    if (bondGain > 0) note += "  +" + bondGain + " Bond";
                    if (!string.IsNullOrEmpty(favNote)) note += "  /  " + favNote;
                    CampPage(close, CampTabCook, btnIdx, note);
                }, can, 44);
            }
        }

        void DrawCampStoriesTab(RectTransform frame, Action close)
        {
            var p = game.Progress;
            for (int i = 0; i < HarborCompanions.Count; i++)
            {
                int id = i;
                var profile = HarborCompanions.All[id];
                var relic = HarborCamp.Relics[id];
                bool met = p.Recruited(id);
                int stage = p.CompanionStory(id);
                bool done = p.HasCompanionRelic(id);
                float y = 96f - id * 124f;

                var row = Panel(frame, 0, y, 976, 114, Blue).transform;
                var portrait = Panel(row, -424, 0, 88, 96, met ? Color.white : Hex(0x090e24), HarborArt.CompanionPortrait(id));
                portrait.preserveAspect = true;

                string stageTag = !met ? "Locked" : done ? "Complete" : "Stage " + stage + " / " + HarborCamp.StoryComplete;
                Label(row, profile.name + "   /   " + HarborCamp.StoryTitles[id], -120, 36, 480, 28, 20, met ? Gold : Grey, TextAnchor.MiddleLeft, true);
                Label(row, stageTag, 215, 36, 170, 26, 16, done ? Gold : met ? Mint : Grey, TextAnchor.MiddleRight, true);

                Label(row, HarborCamp.StoryObjective(p, id), -105, 4, 520, 28, 16, met ? Cream : Grey, TextAnchor.MiddleLeft);
                string relicLine = (done ? "[EQUIPPED] " : "[REWARD] ") + relic.name + " (" + relic.kind + "): " +
                    relic.activeBoost + " | " + relic.passiveBoost;
                Label(row, relicLine, -105, -30, 560, 38, 13, done ? Mint : Grey, TextAnchor.MiddleLeft);

                if (!met)
                {
                    Label(row, "Recruit first", 374, 0, 170, 36, 16, Grey);
                    continue;
                }

                int btnIdx = buttons.Count;
                if (stage == 0)
                {
                    ActionButton(row, "Begin Story", 374, 0, 184, () =>
                        ShowCampStoryScene(id, 0, () =>
                        {
                            HarborCampWorld.RefreshCurrentMarkers();
                            CampPage(close, CampTabStories, btnIdx,
                                HarborCamp.StoryTitles[id] + " begun! " + HarborCamp.StoryObjective(p, id));
                        }), true, 46);
                }
                else if (stage == 4)
                {
                    ActionButton(row, "Camp Finale", 374, 0, 184, () =>
                        ShowCampStoryScene(id, 4, () =>
                            CampPage(close, CampTabStories, btnIdx,
                                "Unlocked " + relic.name + "! " + profile.name + "'s skills & passive are empowered.")), true, 46);
                }
                else if (stage >= HarborCamp.StoryComplete)
                {
                    ActionButton(row, "Replay Finale", 374, 0, 184, () =>
                        ShowCampStoryReplay(id, 4, () => CampPage(close, CampTabStories, btnIdx, null)), false, 44);
                }
                else
                {
                    ActionButton(row, "Clue Notes", 374, 0, 184, () =>
                        ShowCampStoryReplay(id, stage - 1, () => CampPage(close, CampTabStories, btnIdx,
                            "Next: " + HarborCamp.StoryObjective(p, id))), false, 44);
                }
            }
        }

        void DrawCampScenesTab(RectTransform frame, Action close)
        {
            var p = game.Progress;

            for (int i = 0; i < HarborCamp.SceneCount; i++)
            {
                int idx = i;
                var scene = HarborCamp.Scenes[idx];
                bool unlocked = HarborCamp.SceneUnlocked(p, idx);
                bool seen = p.CampEventSeen(idx);
                float x = (idx % 2 == 0) ? -245f : 245f;
                float y = 96f - (idx / 2) * 124f;

                var card = Panel(frame, x, y, 478, 112, Blue).transform;
                var portrait = Panel(card, -196, 0, 68, 76, unlocked ? Color.white : Hex(0x090e24),
                    HarborArt.CompanionPortrait(scene.leadCompanion));
                portrait.preserveAspect = true;

                Label(card, scene.title, -14, 32, 276, 28, 18, unlocked ? Gold : Grey, TextAnchor.MiddleLeft, true);
                Label(card, scene.subtitle, -14, 4, 276, 22, 14, unlocked ? Mint : Grey, TextAnchor.MiddleLeft);
                Label(card, unlocked ? (seen ? "Watched   /   Replay anytime" : "New scene   /   +" + scene.bondReward + " Bond") : "Unlock: " + scene.requirement,
                    -14, -26, 276, 30, 14, unlocked ? (seen ? Cream : Gold) : Grey, TextAnchor.MiddleLeft);

                if (unlocked)
                {
                    int btnIdx = buttons.Count;
                    ActionButton(card, seen ? "Replay" : "Watch", 168, 0, 116, () =>
                        ShowSpecialCampScene(idx, 0, () =>
                        {
                            string msg = null;
                            if (p.MarkCampEvent(idx))
                            {
                                int gained = 0;
                                for (int c = 0; c < HarborCompanions.Count; c++)
                                    if ((scene.requiredCompMask & (1 << c)) != 0 && p.Recruited(c))
                                        gained += p.AddCompanionBond(c, scene.bondReward);
                                game.Save();
                                msg = scene.title + " watched!" + (gained > 0 ? "  +" + gained + " Bond" : "");
                            }
                            CampPage(close, CampTabScenes, btnIdx, msg);
                        }), !seen, 44);
                }
                else
                {
                    Label(card, "Locked", 168, 0, 110, 32, 16, Grey);
                }
            }
        }

        void ShowCampChat(int compId, string line, int bondGain, Action done)
        {
            Begin(Page.People, done);
            var profile = HarborCompanions.All[compId];
            var frame = Frame(root, 0, -40, 860, 320);
            var portrait = Panel(frame, -315, 16, 134, 168, Color.white, HarborArt.CompanionPortrait(compId));
            portrait.preserveAspect = true;
            Label(frame, profile.name + "   /   Campfire Chat", -10, 102, 420, 38, 26, Gold, TextAnchor.MiddleLeft, true);
            Label(frame, HarborCamp.BondTierName(game.Progress.CompanionBond(compId)) + "  (" + game.Progress.CompanionBond(compId) + "/100)",
                250, 102, 240, 30, 16, Mint, TextAnchor.MiddleRight, true);
            Label(frame, line, 72, 12, 570, 118, 20, Cream, TextAnchor.MiddleLeft);
            if (bondGain > 0)
                Label(frame, "+" + bondGain + " Bond with " + profile.name, -60, -92, 340, 32, 17, Mint, TextAnchor.MiddleLeft, true);
            ActionButton(frame, "Continue", 230, -94, 240, done, true, 46);
            Select(0);
        }

        void ShowSpecialCampScene(int sceneId, int lineIdx, Action finish)
        {
            var scene = HarborCamp.Scenes[sceneId];
            DrawIllustratedScene(scene.art, scene.leadCompanion,
                scene.title.ToUpperInvariant() + "   /   " + scene.subtitle.ToUpperInvariant(),
                scene.lines, lineIdx, finish);
        }

        internal void ShowCampStoryStep(int compId, int stage, Action onComplete)
        {
            ShowCampStoryScene(compId, stage, () =>
            {
                onComplete?.Invoke();
                Play();
                var p = game.Progress;
                string next = HarborCamp.StoryObjective(p, compId);
                Notify(HarborCompanions.All[compId].name + "   /   " + next);
            });
        }

        string[] CampMemory(int id,int stage)
        {
            var lines=HarborCamp.Stories[id][stage].lines;
            int vow=game.Progress.Promise(0);
            if(id!=0 || stage!=0 || vow==0) return lines;
            var copy=(string[])lines.Clone();
            copy[0]=(vow==1 ? "Kael cups the ferry bell. \"We counted everyone aboard that night." :
                "Kael taps his shield. \"He knew that sound, even under the keel.")+
                " But his brother Halvor, the man who taught me to row? I've never found him.\"";
            return copy;
        }

        void ShowCampStoryScene(int compId, int stage, Action afterAdvance)
        {
            var step = HarborCamp.Stories[compId][stage];
            string title = HarborCompanions.All[compId].name + "   /   " + HarborCamp.StoryTitles[compId] +
                (stage == 4 ? "   /   FINALE" : "");
            DrawIllustratedScene(step.art, compId, title.ToUpperInvariant(), CampMemory(compId,stage), 0, () =>
            {
                var p = game.Progress;
                if (p.AdvanceCompanionStory(compId, stage))
                {
                    int extra = p.Following(compId) ? 2 : 0;
                    if (stage < 4) p.AddCompanionBond(compId, step.bondReward + extra);
                    p.ShareCombatXp(game.Growth, step.xpReward);
                    game.Save();
                    PlayChime();
                }
                afterAdvance?.Invoke();
            });
        }

        void ShowCampStoryReplay(int compId, int stage, Action done)
        {
            var step = HarborCamp.Stories[compId][stage];
            string title = HarborCompanions.All[compId].name + "   /   " + HarborCamp.StoryTitles[compId];
            DrawIllustratedScene(step.art, compId, title.ToUpperInvariant(), CampMemory(compId,stage), 0, done);
        }

        void DrawIllustratedScene(string art, int compId, string header, string[] textLines, int index, Action finish)
        {
            Begin(Page.Dialog, Play);
            Backdrop(art);
            if (index == 0 && sound) sound.PlayOneShot(BossArt.Synth("chime"), .34f);

            bool last = index + 1 >= textLines.Length;
            Action next = last ? finish : () => DrawIllustratedScene(art, compId, header, textLines, index + 1, finish);

            var card = Panel(root, -40, -242, 920, 168, Hex(0x08112b, .92f)).rectTransform;
            Panel(card, -458, 0, 4, 168, Gold);
            var portrait = Panel(card, -390, 0, 108, 132, Color.white, HarborArt.CompanionPortrait(compId));
            portrait.preserveAspect = true;

            Label(card, header, 52, 54, 710, 28, 15, Gold, TextAnchor.MiddleLeft, true);
            Label(card, textLines[index], 52, -8, 710, 88, 20, Cream, TextAnchor.MiddleLeft);

            for (int i = 0; i < textLines.Length; i++)
                Panel(card, -296 + i * 32, -66, 24, 3, i <= index ? Gold : Edge);

            advance=next;
            ActionButton(root, (last ? "Continue" : "Next   (" + (index + 1) + "/" + textLines.Length + ")")+"  ["+HarborSettings.UseHint+"]",
                492, -288, 224, next, true, 50);
            Select(0);
        }

        void PerformCampRest(bool fullRest, int hours, out string message)
        {
            var p = game.Progress;
            var life = PlayerHealth.Instance;
            p.AdvanceMinutes(hours * 60 - (fullRest ? p.Minute : 0));
            if (fullRest)
            {
                HarborGame.RestoreStatus(false);
            }
            else if (life && !life.isDead)
            {
                p.RestParty(false);
                int heal = Mathf.Max(1, life.MaxLife / 2);
                life.RestoreLife(life.MaxLife, Mathf.Min(life.MaxLife, life.Life + heal), life.DefenseMultiplier);
                game.RestoreMana(game.Growth.MaxMana * .5f);
                if (Stamina.Instance) Stamina.Instance.RefreshStamina(Stamina.Instance.MaxStamina / 2);
            }
            int bond = p.OnCampRest(fullRest);
            game.Save();
            PlayChime();
            message = (fullRest ? "Full rest" : "Short rest") +
                (fullRest ? "  /  Full HP, MP & Stamina" : "  /  50% restored") +
                (bond > 0 ? "  /  +" + bond + " party Bond" : "");
        }

        void ApplyMealImmediate(HarborCamp.Recipe r)
        {
            var life = PlayerHealth.Instance;
            if (!life || life.isDead) return;
            if (r.fullRestore)
            {
                HarborGame.RestoreStatus(false);
                return;
            }
            if (r.healHp > 0)
                life.RestoreLife(life.MaxLife, Mathf.Min(life.MaxLife, life.Life + r.healHp), life.DefenseMultiplier);
            if (r.restoreMp > 0) game.RestoreMana(r.restoreMp);
            if (r.restoreStamina > 0 && Stamina.Instance) Stamina.Instance.RefreshStamina(r.restoreStamina);
        }

        static string FormatMealTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.CeilToInt(seconds));
            int mins = total / 60;
            int secs = total % 60;
            return mins > 0 ? mins + "m " + secs.ToString("00") + "s" : secs + "s";
        }
    }
}
