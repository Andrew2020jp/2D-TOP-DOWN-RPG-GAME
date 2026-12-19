using UnityEngine;

namespace Cinderport
{
    // IDs match the four 4x3 portrait sheets and the persistent guest book.
    internal static class HarborPeople
    {
        internal const int First = 10;
        internal const string Ruins = HarborPlaces.BellRuins, Yard = HarborPlaces.ChapelYard, House = HarborPlaces.ClockHouse, Crossing = HarborPlaces.Eastwatch;
        internal static bool MarketFolk(int id) => id==14 || id==47 || id==3 || id==4 || id==6 || id==9;

        internal static int MailHere(string scene, HarborProgress p)
        {
            if (!p.journey || p.stage<HarborProgress.Inland) return -1;
            foreach (var letter in HarborMail.Routes)
                if (All[letter.recipient].scene==scene && HarborMail.Pending(p,letter.recipient)>=0)
                    return letter.recipient;
            return -1;
        }

        internal static bool Local(int action) => (uint)(action - First) < HarborProgress.FolkCount;

        internal readonly struct Resident
        {
            internal readonly string name, role, scene, before, after;
            internal readonly Vector2 point;
            internal Resident(string name, string role, string scene, float x, float y, string before, string after)
            {
                this.name=name; this.role=role; this.scene=scene; point=new Vector2(x,y);
                this.before=before; this.after=after;
            }
        }

        internal static readonly Resident[] All = {
            new Resident("Linn", "Forest courier", HarborPlaces.LanternWood, 1.62f, .65f,
                "There's salt in the folds of this letter. I ran all the way from the coast with it.",
                "Mara sent a reply. Two words on a scrap of sailcloth. 'All home.'"),
            new Resident("Orin", "Pond ferryman", HarborPlaces.LanternWood, -6.05f, 1.8f,
                "Follow the shore lights. My brother rows the long crossing from the eastern woods.",
                "I lent the Gull my spare oar. She brought it back wrapped in a brand new sail."),
            new Resident("Nessa", "Cartographer", Crossing, -4.3f, -.92f,
                "The reef keeps moving on my chart. I have to redraw it after every wave.",
                "The reef is staying put again. For the first time in weeks, the ink has time to dry."),
            new Resident("Moss", "Woodcutter", HarborPlaces.LanternWood, 10.4f, 3.64f,
                "Heading east? Take the high path round those two hedges, then turn south for the gap.",
                "The first order off that ship was a new mast. I'll need a taller tree."),
            new Resident("Ada", "Honey keeper", Crossing, -10f, 5.4f,
                "A spoonful for the road? I keep four hives. Each hums a different note before a storm.",
                "The bees went quiet at dawn. They've been stealing jam from the sailors ever since."),
            new Resident("Bryn", "Watch captain", Crossing, 3.95f, -3.92f,
                "Hold guard to soften a blow. Catch it just as it lands, then attack to send it back.",
                "Pip showed up for watch practice this morning. Brought a frying pan for a shield."),
            new Resident("Yva", "Ruin archivist", Ruins, -7.9f, .65f,
                "Fen keeps a spare lens in his workshop. Take the west arch to the yard, then look east.",
                "A hundred years of ship names fill this book. I saved the last line for the Gull."),
            new Resident("Kit", "Hedge scout", HarborPlaces.IvyMaze, 13.5f, -8.83f,
                "I tied this verse to my ears so I wouldn't lose it. 'Through leaf and briar, carry the fire.'",
                "I know the way out by heart. 'Through leaf and briar, carry the fire.'"),
            new Resident("Iona", "Bridge pilgrim", HarborPlaces.LanternBridge, -.87f, -3.24f,
                "This is the verse the wind sings here. 'Across the foam, call them home.'",
                "Hear the bridge sing it? 'Across the foam, call them home.'"),
            new Resident("Niko", "Bell ringer", Yard, 4.3f, 1.5f,
                "Follow the lamps up to the house on the right. Fen is in there, still winding his clocks.",
                "I rang the dawn bell for so long that the rope gave out. Worth it."),
            new Resident("Morel", "Mushroom picker", HarborPlaces.SunkenGrove, 5.1f, 7.03f,
                "Here's the verse I sing to find my basket. 'Below the pine, let starlight shine.'",
                "My basket came back on the tide. 'Below the pine, let starlight shine.'"),
            new Resident("Fen", "Clockmaker", House, -3.12f, 1.38f,
                "The light turns on a clockwork wheel. Even the tiniest shard can jam the whole thing.",
                "Pip sends me a bell at dawn so I can set my clocks. Always a little early."),
            new Resident("Vela", "Lens engineer", "Cinderport", 32.99f, -24.48f,
                "The beacon needs a flame from the west and a clear lens to focus it on the reef.",
                "We kept the cracked lens. At sunrise it paints little rainbows all over the floor."),
            new Resident("Hake", "Net maker", "Cinderport", -29.06f, -24.99f,
                "I found this silver fish in an empty net. It has ash under its scales.",
                "Pip asked me to make a hammock big enough for two. The Gull is staying for a while."),
            new Resident("Bea", "Quay baker", "Cinderport", -1.93f, -21.87f,
                "A loaf for each sailor, warm when they get home. I'll start the oven when I see the light.",
                "I baked two dozen loaves. The crew ate every one before I got down to the dock."),
            new Resident("Uma", "Pearl dealer", "Cinderport", 10.07f, -24.09f,
                "Pearls used to be my trade. Lately the sea sends me nothing but chips of dark glass.",
                "Look at this one. A whole sunrise caught in a pearl."),
            new Resident("Grete", "Song collector", "Cinderport", 3.42f, -3.49f,
                "The sailing song is missing four verses. Find Kit, Iona, Morel and Coral in the old woods.",
                "If we keep singing their verses, even the last boat will know the way home."),
            new Resident("Finch", "Paper shipwright", "Cinderport", -4.64f, -25.24f,
                "My paper boats all have names. That yellow one's called Pip. It always sails out first.",
                "I made a fleet for the Gull. Twenty paper boats chased her all the way to the pier."),
            new Resident("Coral", "Deep diver", HarborPlaces.BriarHollow, -15.5f, -5.5f,
                "An old verse was carved into my diving bell. 'When stars grow dim, follow the hymn.'",
                "You can hear it in the bell. 'When stars grow dim, follow the hymn.'"),
            new Resident("Reef", "Stranded sailor", Ruins, 4.45f, 1.1f,
                "A bottle washed up in the ruins. There's a signal flag inside. It belongs to the Gull.",
                "Next time I sail, that bottle is staying right here on dry land."),
            new Resident("Flint", "Tunnel guide", "Ashen Causeway", 11.5f, -2.8f,
                "Ash spirits guard two seals. Clear the first, touch it, then look southwest for the next.",
                "The iron in the walls has stopped groaning. Can you hear the sea from here?"),
            new Resident("Ruby", "Glassblower", "Ashen Causeway", -11f, 2.9f,
                "The Warden keeps a living coal in its chest. You'll need that spark for the lighthouse.",
                "I made a glass bird out of the last of the slag. It's yours to look at, mind."),
            new Resident("Opal", "Shell keeper", "Saltwind Reach", -11.5f, -2.8f,
                "Light the northern seal before the southern one. Watch the circles below your feet.",
                "The sea has gone quiet enough to hear the little crabs arguing in their shells."),
            new Resident("Teo", "Tide musician", "Saltwind Reach", 11f, 2.95f,
                "The Oracle answers each note with a wave. Look for the gap in the water when it rises.",
                "Tonight's a good night for a song. Come sit by the water when the work is done."),
            new Resident("Edda", "Ferry pilot", "Cinderport", -2.2f, -26.25f,
                "Our gull knows all three ferry stops. She's still learning which end of the boat is hers.",
                "We made four trips before breakfast. Nobody wanted to miss the Gull tying up."),
            new Resident("Miro", "Fishmonger", "Cinderport", -9.13f, -23.08f,
                "You smell like river mint. Did you come from Orin's pond? Here, smell what the sea grows.",
                "See these silver bellies? They followed the beam all the way through the reef."),
            new Resident("Cleo", "Greengrocer", "Cinderport", -4.96f, -22.88f,
                "Take the bruised ones to Bea. The worse an orange looks, the better the marmalade.",
                "The crew brought me a lemon as big as a cabbage. Bea came running with a spoon."),
            new Resident("Sen", "Lantern seller", "Cinderport", 6.84f, -22.96f,
                "I charge for the paper. The flame is free. My father kept the same little wick for years.",
                "Pip came in at first light and blew out every lantern, one by one. Time for bed."),
            new Resident("Iris", "Spark mechanic", "Cinderport", -23.08f, -2.37f,
                "Bram gave me the key to his shed. I keep trying to make a lamp that likes getting wet.",
                "At dawn the lamp finally lit up. I'm almost sure it wasn't the sunrise."),
            new Resident("Tarn", "Dockhand", "Cinderport", -35.97f, -23.91f,
                "I promised to fix that crane before the next ship. The hook fell right through a plank.",
                "They asked me to lift the Gull's cargo. All she had left on board was a very cross cat."),
            new Resident("Alma", "Signal captain", "Cinderport", 39.04f, -25.29f,
                "Pip's mum taught me to read the lights. She can say 'get your coat on' with one lantern.",
                "There she is. We promised to grow old swapping tall tales, and I mean to collect."),
            new Resident("Lute", "Street singer", "Cinderport", -6.81f, 22.93f,
                "Hear that long note after the bell? There's a bridge down there that sings in the wind.",
                "I played the morning in. Halfway through a gull joined in, a little sharp but very loud."),
            new Resident("Nell", "Sailmaker", "Cinderport", -23.75f, -23.63f,
                "I sew a scrap of red into every sail. Someone waiting at home will know what to look for.",
                "I know every patch on the Gull. She's come back with a new one. A little red mitten."),
            new Resident("Skip", "Model shipwright", "Cinderport", 24.15f, -24.97f,
                "My first boat went round the island twice. The second one was eaten by a duck.",
                "See the little sail under the bridge? Third try. Finch did the tricky fold for me."),
            new Resident("Mo", "Innkeeper", "Cinderport", 130.4f, 1.18f,
                "I keep a lamp in the window and a kettle on the coals. When the fog comes in, people follow the smell.",
                "Every chair in here had someone in it. We sat on the floor and passed the kettle around."),
            new Resident("Idris", "Chart librarian", "Cinderport", 179.6f, 0.9f,
                "This coast used to be one island. Count the bridges on the chart. Every one was once a street.",
                "Nessa left a little ink dot by the reef. It's the spot where the crew saw the first flash."),
            new Resident("Elin", "Astronomer", "Cinderport", 238f, 1.05f,
                "Close one eye. See that row of stars? People call it a crown. Pip calls it the handle of a cup.",
                "While we watched the stars, the whole sky turned pink. I missed the moment the lamp went out."),
            new Resident("Sol", "Star watcher", "Cinderport", 4.61f, 23.3f,
                "The Star House is open. Step onto the red mat under the dome and knock. Elin never sleeps.",
                "I caught Elin asleep at her desk. I put a coat over her. This can be our secret."),
            new Resident("Fern", "Gardener", "Cinderport", 29.97f, -4.26f,
                "A salt wind got into the beds last night. If the roots live, the whole garden can grow back.",
                "The bees are back. They arrived before the first boat, like they always do."),
            new Resident("Zuri", "Butterfly keeper", "Cinderport", 287.7f, 1.15f,
                "Tiny green wings in a glass jar. When the rain stops, I'll open the lid and see who comes to visit.",
                "The jar is empty. I'm still finding little green visitors in the folds of my apron."),
            new Resident("Oat", "Miller", "Cinderport", 29.02f, 23.73f,
                "Listen to that wheel. It should go tick, tock. It's been going tick, bang since yesterday.",
                "Bea's flour has gone down the hill. There's just enough left for my own little loaf."),
            new Resident("Pella", "Orchard keeper", "Cinderport", -36.47f, 23.98f,
                "My last apple tree leans out over the channel. Every autumn the fish come for dessert.",
                "I found a paper boat in the branches this morning. Someone wished for pie."),
            new Resident("Rusk", "Glassworker", "Cinderport", -51.97f, 0.57f,
                "I make the red glass for the channel lamps. It takes a handful of good ore to get that color.",
                "One red light at either end of the bridge. That's how our sailors know they're nearly home."),
            new Resident("Tess", "Stone carver", "Cinderport", 51.97f, 1.05f,
                "Put your ear to this shell. All you can hear is my chisel, three streets away.",
                "I carved their names on the quay this morning. The youngest wanted a fish after his name."),
            new Resident("Doran", "Walking porter", "Cinderport", 4.15f, 0.17f,
                "I keep a stamp for every district. Walk to all eleven, then bring your travel book back to Bell Square.",
                "People keep asking me how to get to the dock. I just point to the longest queue."),
            new Resident("Mia", "Ribbon finder", "Cinderport", -23.15f, 23.05f,
                "I lost the end of my ribbon near the bridge. Now all the apple trees are wearing little bows.",
                "We tied a bow on the mast for Pip. He says it's the first thing you see from his window."),
            new Resident("Toma", "Tide keeper", "Cinderport", 47.21f, -4.97f,
                "Count the seconds between waves. When they get close together, leave the low road to the crabs.",
                "I heard the bell across the water and forgot which number came next. A fine way to lose count."),
            new Resident("Anya", "Tea merchant", "Cinderport", 23.53f, 23.62f,
                "Mint from the garden, hot water from the mill. I set up between the two and call it a business.",
                "The last of the night watch came over to thaw their hands. I let the kettle boil twice.")
        };

        public static string Name(int id) => All[id].name;
        public static string Role(int id) => All[id].role;
        internal static string Location(int id)
        {
            if (id == 7) return "Either hedge maze";
            if (All[id].scene != "Cinderport") return HarborPlaces.Name(All[id].scene);
            int room = id == 34 ? 0 : id == 35 ? 1 : id == 36 ? 2 : id == 39 ? 3 : -1;
            return room >= 0 ? HarborWorld.RoomNames[room] : PortPlan.District(All[id].point);
        }

        internal static readonly string[] Wishes={ "", "Let everyone get home.", "Give me another road.", "Save me a seat." };
        internal static string WishAnswer(int wish)
        {
            if (wish==1) return "The crew found your paper boat in the Gull's wake. Every last sailor signed the sail.";
            if (wish==2) return "Nessa found your boat at the pond. Inside, in blue ink, she drew a road past the edge of her chart.";
            if (wish==3) return "Mo set your paper boat on a chair by the fire. There's a cup beside it, still warm.";
            return "";
        }

        internal static string[] Lines(int id, HarborProgress p, SupplyPack bag)
        {
            int mail = HarborMail.Pending(p, id);
            if (mail >= 0)
            {
                var letter = HarborMail.Routes[mail];
                string from = "A letter from " + Name(letter.sender) + "! Could you write back for me?";
                // Hearing a singer's verse and taking a letter can share a visit.
                return HarborProgress.CarriesVerse(id) && !p.Met(id)
                    ? new[] { All[id].after, from, letter.reply }
                    : new[] { from, letter.reply };
            }
            if (p.journey && p.stage >= HarborProgress.Inland)
                for (int i = 0; i < HarborMail.Routes.Length; i++)
                {
                    var route = HarborMail.Routes[i];
                    if (route.recipient == id && p.Replied(i)) return new[] { route.after };
                    if (route.sender == id && p.InlandCleared(i))
                        return p.Replied(i) ? new[] { "A reply from " + Name(route.recipient) + "! Read it to me again.", route.reply } :
                            new[] { "My letter got through the keep. Would you take it to " + Name(route.recipient) +
                                " in " + Location(route.recipient) + "?", route.message };
                }
            if (id == HarborProgress.Orin && p.NeedsSupplies)
            {
                if (bag.wood < 2 || bag.herbs < 1) return new[] {
                    "Forty Lantern Nights afloat, then a duck steps through the floor! Bring two pieces of wood and one herb." };
                return new[] {
                    "A duck put her foot through that plank. Hold it steady while I hammer. There! Dry as her back.",
                    p.lesson==OpeningLesson.Finished ?
                    "Linn gave you her last tonic? Let me refill that bottle. Two herbs next time. She's just east of here." :
                    "Take this mint tonic. Two herbs will refill it. Hear that bell to the east? Linn's waiting for you." };
            }
            if (id == HarborProgress.Orin && p.NeedsLetter)
                return new[] { "Hear that little bell? That's Linn over on the path. Tell her the old boat still floats." };
            if (id == HarborProgress.Orin && p.WishComplete(0))
                return new[] { "She wanted the front seat. I gave her two planks this time." };
            if (id == HarborProgress.Linn && p.NeedsSupplies)
                return new[] { p.lesson==OpeningLesson.Finished ?
                    "There you are! I have a letter for you. Help Orin patch the ferry first. He's west, by the pond." :
                    "I'm looking for a traveler with muddy boots. Help Orin patch the ferry first. I'll wait here." };
            if (id == HarborProgress.Linn && p.NeedsLetter) return new[] {
                p.lesson==OpeningLesson.Finished ?
                "Two rings. I knew you'd make it. Pip tied this bell to your letter. Show Nessa in Eastwatch." :
                "Pip tied his bell to your letter. It rang all the way uphill! Take it east to Nessa in Eastwatch." };
            if (id == HarborProgress.Nessa && p.NeedsLetter)
                return new[] { "An invitation to Lantern Night? Linn took one up to the pond in Lantern Wood." };
            if (id == HarborProgress.Nessa && p.NeedsChart)
            {
                if (bag.ore < 2) return new[] {
                    "Our compass needle snapped. Bring two chunks of ore from the west road before the fog rolls in." };
                return new[] {
                    "See the needle tremble? That's the iron in the cliffs. She'll get us through the fog.",
                    "The ferry's northeast. In Cinderport, cross the east bridge to Pip on Beacon Isle. Save me a bun!" };
            }
            if (p.NeedsPip && id == HarborProgress.Nessa)
                return new[] { "Your compass points to the northeast ferry. Save me a bun from the quay!" };
            if (p.NeedsPip && id == 14)
                return new[] { "Every year I burn the first batch. It's how Pip knows to run down and ask for the crumbs." };
            if (p.NeedsPip && id == 13)
                return new[] { "See the paper boats? Each one has a wish inside. Mine's for a whole week of quiet seas." };
            if (id == HarborProgress.Fen && p.NeedsLens) return new[] {
                "The frame on the beacon is mine. I cut a spare lens years ago, the night Pip was born.",
                "Here. Take it to the Tide Shrine. Once the Oracle falls, the water will clear this glass." };
            if (id == HarborProgress.Grete && p.CanReturnSong) return new[] {
                "Those are the four missing verses! From the hedges all the way to the deep water.",
                "Stay for the last refrain. I'll make sure the crew knows who brought it home." };
            if (id == HarborProgress.Grete && p.songReturned)
                return new[] { "The whole quay knows the sailing song now. Want to hear it again?" };
            if (id == HarborProgress.Doran)
            {
                if (p.CanStamp) return new[] { "From the orchard to the last pier. You've worn out a good pair of boots!",
                    "Here's your last stamp. Bring this book to the next town and they'll know you can find your way." };
                if (!p.passportReward) return new[] { All[id].before, "You have " + p.VisitedCount +
                    " stamps. Each time you visit a new district, its signpost opens a free route back." };
            }
            if (id == HarborProgress.Finch)
            {
                if (p.wish == 0) return new[] { All[id].before, "Here. Press the edges flat. Now, what shall we tuck inside your boat?" };
                return new[] { p.stage >= HarborProgress.Complete ? WishAnswer(p.wish) :
                    "You wrote, '" + Wishes[p.wish] + "' I'll watch it sail until I can't see it anymore." };
            }
            var favor=HarborErrand.For(id);
            if (favor!=null)
            {
                if (favor.Done(p)) return new[]{favor.thanks};
                return new[]{All[id].before,favor.request};
            }
            var person = All[id];
            bool changed = p.stage >= HarborProgress.Complete || id == 20 && p.stage >= 2 ||
                id == 21 && p.stage >= 2 || (id == 22 || id == 23) && p.stage >= 3;
            // Keep quest hand-ins and mail above local victory reactions.
            string thanks=person.name switch
            {
                "Yva" when p.InlandCleared(0) => "A tiny slime brought me my missing seal this morning. Thank you for giving the ruins back to us.",
                "Niko" when p.InlandCleared(1) => "I rang the dawn bell and the whole yard sang back. You should have heard them.",
                "Iona" when p.InlandCleared(2) => "The bridge is open. My sister walked across with the morning bread. Thank you.",
                "Morel" when p.InlandCleared(3) => "Look at the buds under those thorns. I thought we'd lost a whole spring.",
                "Bryn" when p.InlandCleared(4) => "The silk wagons rolled in before breakfast. First time in months I could send the night watch home.",
                "Ruby" when p.stage>=HarborProgress.Shrine => "My kiln's warm again. I kept the first piece of glass for you.",
                "Teo" when p.stage>=HarborProgress.Collect => "I can hear the boats answering my song again. You gave the channel its voice back.",
                _ => null
            };
            return new[] { thanks ?? (changed ? person.after : person.before) };
        }
    }
}
