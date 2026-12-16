using System;

namespace Cinderport
{
    /// <summary>
    /// Original dialogue, NPC identities, and quest objectives for Cinderport.
    /// NPC IDs: 0 = Harbor Master, 1 = Old Blacksmith, 2 = Harbor Herbalist, 3 = Lighthouse Apprentice.
    /// Stages:  0 = Unaccepted, 1 = West Kiln (Kiln Warden), 2 = Tide Shrine (Tide Oracle),
    ///          3 = Claim Reward, 4 = Beacon lit (inland charter offered),
    ///          5 = Act IV, the five inland relics, 6 = Act V, the old roads restored.
    /// Every objective stays under 55 characters and every dialogue page under 106.
    /// </summary>
    public static class HarborLore
    {
        private static readonly string[] NpcNames =
        {
            "Captain Mara",
            "Bram",
            "Sera",
            "Pip"
        };

        private static readonly string[] NpcRoles =
        {
            "Harbor Master",
            "Old Blacksmith",
            "Harbor Herbalist",
            "Lighthouse Apprentice"
        };

        private static readonly string[] StageObjectives =
        {
            "Meet Captain Mara in Bell Square.",
            "Enter West Kiln and defeat Kiln Warden.",
            "Head east to Tide Shrine and defeat Tide Oracle.",
            "Return to Captain Mara for your reward.",
            "Beacon lit! Visit Mara for the inland charter.",
            "Recover all five inland relics for Captain Mara.",
            "Explore the old roads or visit friends in port."
        };

        private static readonly string[][][] Dialogues =
        {
            // 0: Captain Mara - Female Harbor Master (quest giver & reward)
            new[]
            {
                // Stage 0: Before accepting commission
                new[]
                {
                    "Welcome to Cinderport. Our beacon dims while rogue spirits choke both sides of the bay.",
                    "First, ash pours from the West Kiln. Its iron guardian, the Kiln Warden, has gone mad.",
                    "Take 10 gold and 40 XP. Level up by the signpost, then head west to the Kiln Warden."
                },
                // Stage 1: Defeat Kiln Warden
                new[]
                {
                    "The West Kiln lies past the western gate. Bring down the Kiln Warden before ash smothers us.",
                    "Stop by Bram's smithy to temper your gear, or visit Sera to rest for free before the fight."
                },
                // Stage 2: Defeat Tide Oracle
                new[]
                {
                    "Fine work! The western smoke is already thinning, and my crews can breathe on the docks.",
                    "One threat remains: the Tide Oracle in the Tide Shrine is driving black swells ashore.",
                    "Head through the eastern gate and silence the Tide Oracle so Cinderport can sail again."
                },
                // Stage 3: Claim reward
                new[]
                {
                    "Both shores are quiet! Claim 30 gold, 40 XP and +1 lasting damage for restoring the beacon.",
                    "Every sailor on this coast owes you a safe berth. The harbor is yours whenever you return."
                },
                // Stage 4: Beacon lit, inland charter offered
                new[]
                {
                    "Clear skies and calm berths at last. Yet my scouts say the old inland roads are still cursed.",
                    "Five keeps beyond the woods each hoard a relic that once guarded those roads.",
                    "Take my inland charter, and Cinderport will pay well for every relic you bring home."
                },
                // Stage 5: Act IV, recovering the five inland relics
                new[]
                {
                    "Five keeps: Slime King's Hall, Ghost Court, Crystal Keep, Briar Keep and the Spider Den.",
                    "Each keeper guards its relic jealously. Your travel journal tracks every relic you recover.",
                    "Stock up at Sera's Apothecary and Bram's Forge & Provisions before you march on a keep."
                },
                // Stage 6: Act V, the old roads restored
                new[]
                {
                    "Five relics on my desk and every old road open again. Cinderport never had a finer champion.",
                    "The keepers still stir now and then. Visit any of them whenever you want to test that crest."
                }
            },

            // 1: Bram - Old Blacksmith (sells permanent damage upgrades)
            new[]
            {
                // Stage 0
                new[]
                {
                    "Name's Bram. Starting at 10 gold, I can temper your gear up to three times for lasting damage.",
                    "See Captain Mara up at the Harbor Office first. Her charter even pays enough for my first temper."
                },
                // Stage 1
                new[]
                {
                    "Heading into the West Kiln? The Kiln Warden wears slag plate thicker than a hull.",
                    "A cinder-steel temper adds +1 permanent damage. Every extra spark counts against that armor."
                },
                // Stage 2
                new[]
                {
                    "Ha! You cracked the Warden's furnace shell. Now the Tide Shrine wants a turn at you.",
                    "Water wards hate heavy steel. Bring me coin if your gear still has room for another temper."
                },
                // Stage 3
                new[]
                {
                    "Both guardians down? That is the finest test my forge-work has seen in twenty winters.",
                    "Go collect Mara's bounty, then swing back if your gear still has room for another temper."
                },
                // Stage 4
                new[]
                {
                    "My bellows never sleep. Bram's Forge & Provisions has tempers, charms and whetstones for a rematch.",
                    "Mara's been poring over an inland map all week. Whatever she asks next, come see me first."
                },
                // Stage 5
                new[]
                {
                    "Inland keeps, eh? Welcome to Bram's Forge & Provisions. Whetstones add bite, salves blunt blows.",
                    "A Windrunner Charm lends extra stamina for rolling past webs and thorns. Temper while you can."
                },
                // Stage 6
                new[]
                {
                    "Every old road open and my anvil still ringing! Bram's Forge & Provisions is yours, champion."
                }
            },

            // 2: Sera - Harbor Herbalist (rest & healing)
            new[]
            {
                // Stage 0
                new[]
                {
                    "Peace to you, traveler. I brew sea-mint and ash-salve for anyone bruised by the port winds.",
                    "Captain Mara needs your help. Rest here for free to restore HP, MP and stamina and save your progress."
                },
                // Stage 1
                new[]
                {
                    "The West Kiln's embers sear lungs and armor alike. Do not face the Kiln Warden half-mended.",
                    "A cup of tea restores HP, mana and stamina. Rest here for free and I'll save your progress."
                },
                // Stage 2
                new[]
                {
                    "You braved the furnace, yet the Tide Shrine carries a numbing salt-chill all its own.",
                    "Sit awhile whenever the Tide Oracle's surges drain you. Warm tea will bring your vigor back."
                },
                // Stage 3
                new[]
                {
                    "The harbor air smells of clean cedar again. You have lifted a heavy weight from Cinderport.",
                    "Rest here if you are weary, and do not keep Captain Mara waiting with your hard-earned reward."
                },
                // Stage 4
                new[]
                {
                    "My kettle stays warm day and night. Rest at Sera's Apothecary for free before any rematch."
                },
                // Stage 5
                new[]
                {
                    "The inland keeps reek of rot and old magic. Rest at Sera's Apothecary for free between journeys.",
                    "Carry River Tonics and a Sunburst Elixir. A Vitality Charm will strengthen your heart for good."
                },
                // Stage 6
                new[]
                {
                    "The roads smell of pine and rain again, not rot. Sera's Apothecary is always open for you."
                }
            },

            // 3: Pip - Young Lighthouse Apprentice (directions)
            new[]
            {
                // Stage 0
                new[]
                {
                    "Hey! Need bearings? Captain Mara runs the office in Bell Square, and she needs a brave blade.",
                    "Meet Bram in Ember Row and Sera in Mint Gardens. The ferry leaves from South Pier."
                },
                // Stage 1
                new[]
                {
                    "From Bell Square, follow the cobbles west to the gate. Watch out for the Kiln Warden's fire!",
                    "Bram is on the way, over in Ember Row. Sera is across town in Mint Gardens."
                },
                // Stage 2
                new[]
                {
                    "I saw the kiln smoke clear from the lantern deck! Now take the eastern road to the Tide Shrine.",
                    "Go north across the bridge, then east to Tidewatch. Stay light on your feet against her waves!"
                },
                // Stage 3
                new[]
                {
                    "Whoa, you beat both of them! The harbor beacon is shining clear across the whole bay!",
                    "Hurry back to Captain Mara at the Harbor Office. She is holding your harbor bounty for you!"
                },
                // Stage 4
                new[]
                {
                    "West leads to West Kiln, east leads to Tide Shrine. Both gates stay open if you want a rematch!",
                    "Captain Mara has a new charter for you. Something about five old keeps beyond the woods!"
                },
                // Stage 5
                new[]
                {
                    "Slime King's Hall and Ghost Court lie past Bell Ruins. Crystal and Briar Keep lie past Eastwatch.",
                    "The Spider Den is beyond Old Crossing. The South Pier ferry sails straight there now!"
                },
                // Stage 6
                new[]
                {
                    "All five relics home! I drew every old road on my map. Want to race me to Eastwatch someday?"
                }
            }
        };

        public static string Name(int npc)
        {
            int index = ClampIndex(npc, NpcNames.Length);
            return NpcNames[index];
        }

        public static string Role(int npc)
        {
            int index = ClampIndex(npc, NpcRoles.Length);
            return NpcRoles[index];
        }

        public static string[] Talk(int npc, int stage)
        {
            int npcIndex = ClampIndex(npc, Dialogues.Length);
            string[][] stages = Dialogues[npcIndex];
            int stageIndex = ClampIndex(stage, stages.Length);
            string[] source = stages[stageIndex];

            string[] copy = new string[source.Length];
            Array.Copy(source, copy, source.Length);
            return copy;
        }

        public static string Objective(int stage)
        {
            int index = ClampIndex(stage, StageObjectives.Length);
            return StageObjectives[index];
        }

        private static int ClampIndex(int value, int length)
        {
            if (value < 0)
            {
                return 0;
            }

            if (value >= length)
            {
                return length - 1;
            }

            return value;
        }
    }
}
