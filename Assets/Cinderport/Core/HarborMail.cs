namespace Cinderport
{
    // Post follows the same stable route IDs as the relics. Deliveries are
    // optional and independent of the order in which the keeps are visited.
    internal static class HarborMail
    {
        internal readonly struct Letter
        {
            internal readonly int sender, recipient;
            internal readonly string title, message, reply, after, art, memory;

            internal Letter(int from, int to, string title, string message, string reply, string after,
                string art, string memory)
            {
                sender = from;
                recipient = to;
                this.title = title;
                this.message = message;
                this.reply = reply;
                this.after = after;
                this.art = art;
                this.memory = memory;
            }
        }

        internal static readonly Letter[] Routes = {
            new Letter(14, HarborProgress.Orin, "Five little loaves",
                "Orin, I baked five rolls for the school ferry. Please keep them out of reach of that duck.",
                "Bea, the duck is innocent this time. Five little slimes came aboard. Each paid with a pebble.",
                "I keep the five pebbles in the fare box. The duck still rides for free.",
                "StoryReplyOrin", "The duck watches Orin count the fares. 'You still ride for free,' he tells her."),
            new Letter(34, HarborProgress.Niko, "One beat late",
                "Niko, I found your father's little bell under his old chair. Do you still ring the big one at dusk?",
                "Mo, ring his from the inn. I'll wait a beat before I answer, the way he always did.",
                "There. Hear it across the water? I count to one before I pull. Any sooner and it sounds wrong.",
                "StoryReplyNiko", "A small bell sounds across the water. Niko listens. For one whole beat, the big bell waits."),
            new Letter(12, 8, "A patch of sun",
                "Iona, hold this chip of lighthouse glass over the bridge at noon. Tell me where the colors fall.",
                "Vela, the red reaches the grove. A girl ran the whole way beside it, laughing.",
                "We painted a red line where the light fell. Even on wet days the children can find the way.",
                "StoryReplyIona", "Iona turns the chip of glass. 'Race you!' the girl shouts, and takes off after the red."),
            new Letter(41, 10, "A very small harvest",
                "Morel, if the grapes start falling again, please save me a handful. I've promised Pip a jar of jam.",
                "Pella, I caught one in my hat. Send the smallest jar you have. And a clean hat.",
                "Pip shared his jam with me. Half a spoon each. I can still smell the grapes when it rains.",
                "StoryReplyMorel", "One grape. Morel holds the hat very still. 'Do you think Pella has a jar that small?'"),
            new Letter(HarborProgress.Nessa, HarborProgress.Linn, "The road in the margin",
                "Linn, my chart ends at the broken bridge. How did you get Pip's letter across in the fog?",
                "Nessa, I followed a silk line. Someone on the far bank tugged twice. I never saw their face.",
                "I left a bell on that thread at Old Crossing. Yesterday someone tied a second one beside it.",
                "StoryReplyLinn", "Linn follows a strand of silk into the fog. Two tugs from the far bank. Someone is there.")
        };

        internal static int Pending(HarborProgress p, int person)
        {
            if (!p.journey || p.stage < HarborProgress.Inland) return -1;
            for (int i = 0; i < Routes.Length; i++)
                if (Routes[i].recipient == person && p.InlandCleared(i) && !p.Replied(i)) return i;
            return -1;
        }
    }
}
