using System.Collections.Generic;
using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        float nextChat, nextChatSafety;
        int nextSpeaker, talkingCompanion;
        bool afterFightLine;
        string companionLine;
        readonly int[] companionLines = new int[HarborCompanions.Count];

        readonly int[] afterFightLines = new int[HarborCompanions.Count];
        readonly HashSet<string> heardObservations = new HashSet<string>();

        static readonly string[,] SkyTalk =
        {
            { "Hear that drumming? The rain found my shield.", "My shield keeps catching the moon. I'll tilt it down.", "Stay on my left. I can see you better there." },
            { "My star chart! Here, tuck it under your coat.", "Look at our shadows. It's almost like walking in daylight.", "There's my crooked little row of stars. Hello again." },
            { "I'm leaving my cup out. Saves us drawing water.", "I could thread a needle by this moon.", "Listen. Even our footsteps sound different after dark." }
        };

        static readonly string[,] TrailTalk =
        {
            { "Some bridges tell you which plank is loose. Listen for the creak.", "My shield used to be a ferry hatch. I can still smell the river in it.", "If we find a dry camp, leave me first watch." },
            { "The sky looks empty until your eyes have time to settle.", "See that little light in the moss? The stars have competition.", "I've tried drawing this road three times. The trees always win." },
            { "That mint will make good tea once we find a kettle.", "There are two songs in this wood. One stops when we walk.", "I packed an extra cup. Someone always forgets theirs." }
        };

        static readonly string[,] TownTalk =
        {
            { "That dockhand shifts the load before every turn. That's how you save your back.", "Someone patched that sail with a red curtain. It must be easy to find from shore." },
            { "The port looks like a constellation from up on the hill.", "I tried to count the lanterns once. People kept lighting more." },
            { "The harbor smells like warm bread today.", "The tea seller knows which houses leave a cup outside." }
        };

        static readonly string[] TavernTalk =
        {
            "Listen to the table by the fireplace. That's a story worth sitting down for.",
            "The owner keeps the lamp lit for travelers, even after the last table leaves.",
            "If no one's claimed that kettle yet, I'll put on another pot."
        };

        string LocalObservation(int speaker)
        {
            switch (game.SceneName)
            {
                case HarborPlaces.OldCrossing:
                    if (speaker == HarborCompanions.Kael) return "My hands still remember the knot for that ferry rope.";
                    break;
                case HarborPlaces.LanternWood:
                    if (speaker == HarborCompanions.Aria) return "Brush a pine needle between your fingers. Smell that?";
                    break;
                case HarborPlaces.ClockHouse:
                    if (speaker == HarborCompanions.Luna) return "I keep counting the ticks. Lost my place when you stepped.";
                    break;
            }
            return null;
        }

        // Observations belong to a place or moment. Each gets one delivery per session.
        string TravelLine(HarborWorld world, int speaker, bool inTavern)
        {
            if (inTavern) return heardObservations.Add(TavernTalk[speaker]) ? TavernTalk[speaker] : null;
            string local = LocalObservation(speaker);
            if (local != null && heardObservations.Add(local)) return local;
            if (world.IsSheltered) return null;
            var p = game.Progress;
            int sky = p.Raining ? 0 : p.FullMoon ? 1 : p.IsNight ? 2 : -1;
            if (sky >= 0 && heardObservations.Add(SkyTalk[speaker,sky])) return SkyTalk[speaker,sky];
            var lines = world.area == 0 ? TownTalk : TrailTalk;
            return lines[speaker,companionLines[speaker]++ % lines.GetLength(1)];
        }

        int lastVictory = -1, witnesses;

        internal void RememberVictory(int id)
        {
            if(game.Party) game.Party.Celebrate();
            witnesses = game.Progress.following;
            lastVictory = witnesses == 0 ? -1 : id;
            if (lastVictory >= 0) nextChat = Time.time + 5f;
        }

        static readonly string[,] AfterFightTalk =
        {
            { "All clear. Anyone need a hand?", "That's a new dent in the rim." },
            { "Give me a breath. I lost count.", "I can hear the birds again." },
            { "Hold still. Let me check that cut.", "Everyone here? Good." }
        };

        internal bool AfterFight(int id)
        {
            if (!IsPlaying || HarborGame.Blocked || !game.Party || !game.Party.isActiveAndEnabled || !game.Progress.FightingFit(id) ||
                arrivalCard || !toast || !HarborSettings.ShowHints || Time.unscaledTime < toastEnd ||
                game.Progress.basicsStep != 0 || lastVictory >= 0 || drill != 0 || !game.World ||
                game.World.Nearby >= 0 || game.InArena || HarborWorld.Solo) return false;
            talkingCompanion = id;
            companionLine = HarborCompanions.All[id].name+"   /   "+AfterFightTalk[id,afterFightLines[id]++%2];
            afterFightLine = true;
            Notify(companionLine);
            nextChat = Time.time + 35;
            nextChatSafety = Time.time + .25f;
            return true;
        }

        void RoadConversation()
        {
            if (companionLine != null && (!toast || toast.text != companionLine || Time.unscaledTime >= toastEnd))
                companionLine = null;

            var hero = PlayerController.Instance;
            var world = game.World;
            bool partyPresent = game.Party && game.Party.isActiveAndEnabled && game.Party.ActiveCount > 0 && !HarborWorld.Solo;
            if (companionLine != null && (!partyPresent || !game.Progress.FightingFit(talkingCompanion)))
            {
                companionLine = null;
                toastEnd = 0;
            }
            if (!partyPresent) return;
            if ((witnesses & game.Progress.following) == 0) lastVictory = -1;
            if (!hero || !world || !toast || !HarborSettings.ShowHints || HarborGame.Blocked ||
                game.Progress.basicsStep != 0 || drill != 0)
                return;

            Vector2 at = hero.transform.position;
            if (companionLine != null)
            {
                if (Time.time < nextChatSafety) return;
                nextChatSafety = Time.time + .22f;
                // The previous clash can still be inside the attack/damage grace period.
                if (afterFightLine)
                {
                    if (!game.FightingBoss && !HarborEncounterSafety.EnemiesNearby(at,6f)) return;
                }
                else if (!HarborEncounterSafety.InCombat(at)) return;
                companionLine = null;
                toastEnd = 0;
            }

            bool inTavern = world.Inside && !world.InDepth && !world.InFrontier && world.RoomIndex == 0;
            if (Time.time < nextChat || arrivalCard || Time.unscaledTime < toastEnd || game.InArena ||
                world.Inside && !inTavern || world.Nearby >= 0 || lastVictory < 0 && world.area < 0 && hero.MoveIntent.sqrMagnitude < .01f)
                return;

            if (HarborEncounterSafety.InCombat(at))
            {
                nextChat = Time.time + 4f;
                return;
            }

            // Give a companion the first word on their own trial.
            int first = lastVictory >= HarborAftermath.TrialOffset && lastVictory < HarborAftermath.CoastOffset ? lastVictory - HarborAftermath.TrialOffset : nextSpeaker;
            for (int i = 0; i < HarborCompanions.Count; i++)
            {
                int speaker = (first + i) % HarborCompanions.Count;
                if (!game.Progress.FightingFit(speaker) || lastVictory >= 0 && (witnesses & (1 << speaker)) == 0) continue;
                string line = HarborAftermath.Reflection(lastVictory, speaker) ?? TravelLine(world, speaker, inTavern);
                if (line == null) continue;
                nextSpeaker = (speaker + 1) % HarborCompanions.Count;
                talkingCompanion = speaker;
                lastVictory = -1;
                companionLine = HarborCompanions.All[speaker].name + "   /   " + line;
                afterFightLine = false;
                Notify(companionLine);
                nextChat = Time.time + 47f;
                nextChatSafety = Time.time + .22f;
                return;
            }
            nextChat = Time.time + 4f;
        }
    }
}
