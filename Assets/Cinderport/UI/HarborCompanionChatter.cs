using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        float nextChat, nextChatSafety;
        int nextSpeaker;
        string companionLine;
        readonly int[] companionLines = new int[HarborCompanions.Count];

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

        void RoadConversation()
        {
            if (companionLine != null && (!toast || toast.text != companionLine || Time.unscaledTime >= toastEnd))
                companionLine = null;

            var hero = PlayerController.Instance;
            var world = game.World;
            if (HarborWorld.Solo) return;
            if (!hero || !world || !toast || !HarborSettings.ShowHints || HarborGame.Blocked ||
                game.Progress.following == 0 || game.Progress.basicsStep != 0 || drill != 0)
                return;

            Vector2 at = hero.transform.position;
            if (companionLine != null)
            {
                if (Time.time < nextChatSafety) return;
                nextChatSafety = Time.time + .22f;
                if (!HarborEncounterSafety.InCombat(at)) return;
                companionLine = null;
                toastEnd = 0;
            }

            bool inTavern = world.Inside && !world.InDepth && !world.InFrontier && world.RoomIndex == 0;
            if (Time.time < nextChat || Time.unscaledTime < toastEnd || game.InArena ||
                world.Inside && !inTavern || world.Nearby >= 0 || world.area < 0 && hero.MoveIntent.sqrMagnitude < .01f)
                return;

            if (HarborEncounterSafety.InCombat(at))
            {
                nextChat = Time.time + 4f;
                return;
            }

            for (int i = 0; i < HarborCompanions.Count; i++)
            {
                int speaker = (nextSpeaker + i) % HarborCompanions.Count;
                if (!game.Progress.Following(speaker)) continue;
                nextSpeaker = (speaker + 1) % HarborCompanions.Count;

                var lines = world.area == 0 ? TownTalk : TrailTalk;
                int index = companionLines[speaker]++;
                string line = inTavern ? TavernTalk[speaker] : lines[speaker,index % lines.GetLength(1)];
                companionLine = HarborCompanions.All[speaker].name + "   /   " + line;
                Notify(companionLine);
                nextChat = Time.time + 47f;
                nextChatSafety = Time.time + .22f;
                break;
            }
        }
    }
}
