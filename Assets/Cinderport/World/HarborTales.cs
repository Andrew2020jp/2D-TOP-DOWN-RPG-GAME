using UnityEngine;

namespace Cinderport
{
    // Four trails and eight independent lessons. Each chapter ends in a conversation, with evidence
    // retained if the player switches trails, takes the ferry or saves halfway.
    internal static class HarborTales
    {
        internal sealed class Beat
        {
            internal readonly int room, person, foe;
            internal readonly bool choice;
            internal readonly Vector2 point;
            internal readonly string label, line, answer, decoy;
            internal Beat(int room,float x,float y,string label,string line,int person=-1,
                          string answer=null,string decoy=null,int foe=-1,bool choice=false)
            {
                this.room=room; this.choice=choice;
                point=new Vector2(x,y)+(room<0 ? Vector2.zero : HarborWorld.RoomCentre(room));
                this.label=label; this.line=line; this.person=person;
                this.answer=answer; this.decoy=decoy; this.foe=foe;
            }

            internal string Text(bool second)
            {
                int start=line.IndexOf('{');
                if(start<0) return line;
                int split=line.IndexOf('|',start), end=line.IndexOf('}',start);
                string part=second ? line.Substring(split+1,end-split-1) : line.Substring(start+1,split-start-1);
                return line.Substring(0,start)+part+line.Substring(end+1);
            }
        }
        internal sealed class Tale
        {
            internal readonly string title, hook;
            internal readonly Beat[] beats;
            internal Tale(string title,string hook,params Beat[] beats)
            { this.title=title; this.hook=hook; this.beats=beats; }
        }
        internal static readonly Tale[] All={
            new Tale("The empty stool","A bowl of soup goes cold every night at the Brass Mug.",
                new Beat(0,-5,-1,"Nila","My brother Finn missed supper. He went to mend the mine bell. Look for his blue thread by the orchard.",12),
                new Beat(0,3,-2,"Supper bill","Finn paid for two bowls and left a spool in the till. The blue thread is wound around a copper apple."),
                new Beat(-1,-31,21,"Blue thread","A strand leads under a copper rail. Three faint knocks come from the mine."),
                new Beat(5,-3,1,"Tunnel fork","A fresh thread runs east. To the west, an old one lies under a layer of dust. Which way did Finn go?",-1,"East","West"),
                new Beat(5,4,-1,"Finn","Nila sent you? My lantern went out. Someone cut the bell rope from above.",20)),
            new Tale("A knot of light","Lead Finn through the dark and get him home for supper.",
                new Beat(5,4,-1,"Finn","Stay close. My eyes haven't got used to daylight yet. Can we stop at the orchard on the way?",20),
                new Beat(5,-3,1,"Spare lamp","Finn flinches at the dark shaft. His hand finds the wick by touch. A tiny light steadies him."),
                new Beat(-1,-31,21,"Orchard bench","Finn catches his breath. He unties his scarf and marks the safe road for the next miner."),
                new Beat(-1,-6,-24,"Pier rail","Finn stops short. The harbor bell is ringing three times. 'That was the sound we heard underground. Don't tell Nila yet.'"),
                new Beat(0,-5,-1,"Nila","You brought him back! Sit down, both of you. I'll put another log on.",12)),
            new Tale("The third knock","Why did the miners cut their own alarm?",
                new Beat(8,-3,-1,"Bell mould","A note inside the mould reads: one knock for ore, two for fire, three for a ship in the fog."),
                new Beat(8,3,-1,"Tuning fork","Struck once, the fork gives a long note. Three short echoes answer it from the mine. Someone filed the fork to match the bell."),
                new Beat(5,-3,1,"Cut rope","Finn heard three knocks. Which alarm was silenced?",-1,"A ship in fog","A mine fire"),
                new Beat(-1,-31,21,"Log of wrecks","Each time the fog bell rang, the next wreck lay closer to the reef. The last entry reads 'Let the bell go quiet.'"),
                new Beat(8,-3,-1,"Foundry ledger","Finn's crew rang the bell until the sound began drawing ships onto the reef. The sea was answering.")),
            new Tale("Unclaimed freight","The last mail boat returned with a dry sail and a flooded hold.",
                new Beat(-1,-6,-24,"Ivo","My sister's boat is missing. The gulls keep dropping bits of her sail here. Try Driftglass Isle.",22),
                new Beat(6,-4,1,"Waterline","The hull sits high. An empty barrel has wedged itself beneath the deck. Its lid bears the seal of a mountain spring."),
                new Beat(6,4,1,"Torn sail","The cloth is bone dry. White crystals melt in your hand. Snow, in summer."),
                new Beat(9,-3,-1,"Test dish","Seawater leaves a white crust when boiled. The water from the hold leaves clean glass. What filled the boat?",-1,"Fresh water","Sea spray"),
                new Beat(9,3,-1,"Salt chart","There is no salt in the hold water. A river has opened under the sea.")),
            new Tale("The wrong tide","Reconstruct the mail boat's final crossing.",
                new Beat(1,-4,-1,"Pilot's log","At noon the shadow of our mast fell north. At dusk it pointed straight at the rising moon."),
                new Beat(1,4,1,"Sun table","In the margin Mina has drawn a full moon rising over the eastern cliffs. A line runs from the mast to the moon."),
                new Beat(6,-4,1,"Compass","East is scratched into the rim beneath a small moon. Which way did the shadow point at dusk?",-1,"East","West"),
                new Beat(6,4,1,"Bottle post","A glass tube is lashed to a piling on the east beach. Inside is a sketch of two people standing beneath the lighthouse."),
                new Beat(-1,-6,-24,"Ivo","East! Then she made for the lighthouse. I kept searching the western shoals.",22)),
            new Tale("A coat of gulls","A stranded pilot has one more passenger to deliver.",
                new Beat(-1,30,-26,"Mina","I swam ashore. My last passenger is nesting on the island. Please bring him back.",25),
                new Beat(-1,-6,-24,"Ivo","Take my old mail whistle. Our gull always came to the sound. Three short notes, like the fog bell.",22),
                new Beat(6,-4,-2,"Saltwing","A great bird shields a nest of paper boats. Its feathers settle. A tiny gull steps into your pocket.",foe:3),
                new Beat(6,4,1,"Paper manifest","The little gull will not leave the boat marked HOME. Inside it, a child's handwriting gives the address of the south pier."),
                new Beat(-1,-6,-24,"Ivo","She sent our gull! Look at his leg. There's a letter addressed to the keeper of the eighth light.",22)),
            new Tale("The herb thief","Someone has been stealing only the roots of the feverfew.",
                new Beat(3,4,-1,"Rue","Find who's digging up my plants. They leave the flowers in perfect little rows.",33),
                new Beat(3,-4,1,"Seed tray","Each flower has been tucked into a wet cloth to keep it alive. Whatever took the roots knows something about gardening."),
                new Beat(-1,32,-4,"Paw prints","Two muddy paws. A trail of roots leads to the glassworks."),
                new Beat(9,-3,-1,"Root cuttings","Three roots lie curled around a sliver of ice. Only the roots touching ice are still green. What should you keep them near?",-1,"The ice","The furnace"),
                new Beat(9,3,-1,"Warm nest","A fox has lined a crate with the roots. Three silver cubs sleep against a block of ice.")),
            new Tale("Fever glass","The glassmaker needs a cold flame to save the cubs.",
                new Beat(9,-3,-1,"Glass recipe","A cold flame lives in the heart of a prism. The little sentry hoards every shard."),
                new Beat(5,-3,1,"Prism seam","One seam glows blue but casts no warmth. Tiny tooth marks ring the hole where the last prism used to be."),
                new Beat(5,3,-2,"Shardling","The crystal cracks open. A blue flame curls into your empty bottle.",foe:2),
                new Beat(9,-3,-1,"Glassblower's bench","The blue flame turns clear glass milky. A note reads 'Keep away from heat.' How should you carry it?",-1,"In a cold flask","On a hot shovel"),
                new Beat(9,3,-1,"Warm nest","The flame turns white. The cubs open their eyes. A snowflake appears on each nose.")),
            new Tale("Borrowed winter","Trace the silver foxes back to their den.",
                new Beat(9,3,-1,"Crate stamp","A stamp shows a crown above three peaks. Beneath it someone has written: keep below freezing."),
                new Beat(-1,-6,-24,"Freight book","The cubs were entered as three blocks of ice. The captain paid extra for a box with air holes."),
                new Beat(1,-4,-1,"Beast atlas","The frost fox lives on glaciers. Where did the crate come from?",-1,"The high peaks","The salt marsh"),
                new Beat(4,-4,-1,"Old customs seal","Rue's family crest is pressed into the wax. A message in the lid reads 'Keep them safe until the passes thaw.'"),
                new Beat(3,4,-1,"Rue","My grandmother knew those peaks. She used to say the northern kingdom walked south every winter.",33)),
            new Tale("A missing minute","The keeper of Star House has lost a minute of sky.",
                new Beat(2,4,-1,"Lumi","Every night my clock skips from eleven fifty-nine to one past midnight. Check the archive under the library.",41),
                new Beat(1,-4,-1,"Clock plans","The town clock has sixty teeth. Beside tooth sixty a child has drawn a tiny door. The page lifts where the ink should be."),
                new Beat(4,-4,-1,"Brass pendulum","The escapement has an extra tooth. In the missing minute a line of tiny stars lights up."),
                new Beat(1,-4,-1,"Lamp register","The last keeper signed for eight lanterns, but only seven ever needed oil. One burned on borrowed time."),
                new Beat(2,4,-1,"Lumi","Those are harbor lights! Seven in a ring. One in the middle. Who put the eighth one out?",41)),
            new Tale("The moon dial","Read the lost constellation under a full moon.",
                new Beat(2,4,-1,"Lumi","When the moon is round, take the stair east of Star House. The outer lights are the key.",41),
                new Beat(2,-4,1,"Mirror stand","Lumi fits seven little mirrors around the rim. The empty middle reflects a star you can't see through the window."),
                new Beat(7,-4,1,"Moon dial","The dial has eight sockets. One is in the middle. How many outer lamps must be lit?",-1,"Seven","Eight"),
                new Beat(7,0,-2,"Cold socket","The center socket holds a drop of black wax. The needle points away from the light. Which part of the dial do you follow?",-1,"The shadow","The flame"),
                new Beat(7,4,-1,"Shadow map","Seven beams cross. An eighth runs north through a blank patch of sea.")),
            new Tale("Return address","Find out who kept sending the same letter through the storm.",
                new Beat(4,-4,-1,"Dead letters","A stack of waterlogged envelopes, all in the same hand. The first is dated tomorrow."),
                new Beat(1,-4,-1,"Ink blotter","A reversed seal shows through the blotter. Held up to a window it reads 'Return to sender, by way of Driftglass.'"),
                new Beat(6,4,1,"Mailboat seal","The seal matches your compass. The needle spins until you cover the eighth light."),
                new Beat(7,-4,1,"Letter slot","The compass needle steadies when the middle lamp goes dark. How do you keep the letter from vanishing?",-1,"Cover the center","Light every lamp"),
                new Beat(7,4,-1,"Frozen ink","The writing is yours. 'If you reach the port before me, leave the last lamp dark.' A second page waits under the moon dial.")),
            new Tale("The bell that rang twice","A second bell rings beneath the streets whenever it storms.",
                new Beat(8,-3,-1,"Ivo","My sister used to tap twice on the pipe when her shift was over. We closed her tunnel years ago. Last night I heard it again.",12),
                new Beat(8,3,-1,"Shift board","A rabbit scratched into the brass marks the last shift. The crew carried carrots instead of candles that day."),
                new Beat(5,4,-1,"Copper pipe","Two taps. A pause. Two taps. In the dust a small miner has drawn two ears and a tail. What do you tap back?",-1,"Twice","One long roll"),
                new Beat(5,-3,1,"Flood gauge","Water is rising behind a litter of kits. A narrow ledge leads out. You can coax them along it or make a raft.",-1,"Lay a carrot trail","Float a lunch tin",choice:true),
                new Beat(-1,-31,21,"Drain mouth","{Tiny orange teeth appear one by one.|The lunch tin bumps your boot, full of ears.} The smallest kit keeps tapping on a copper grate."),
                new Beat(1,-4,-1,"Drain plans","The grate catches storm water. A loop of wire leads to the bell. What carried the knocks all the way to the forge?",-1,"The copper pipe","The water below"),
                new Beat(8,-3,-1,"Ivo's locker","Behind a pair of work gloves lies a note from his sister. 'If the kits come back, give them my lunch. Don't tell the foreman.'"),
                new Beat(8,3,-1,"Ivo","{She left a carrot trail for me once.|That's my sister's lunch tin!} Let me show you how she sent a spark down the wire.",12)),
            new Tale("A sky too many","Swallows keep crashing into a second sky.",
                new Beat(3,4,-1,"Rue","I found this little one under the greenhouse. See how she keeps trying to fly into the reflection?",33),
                new Beat(3,-4,1,"Feather line","The feathers lie in a straight line beneath the east panes. In each one a second sky seems to go on forever."),
                new Beat(9,-3,-1,"Sample panes","A clear pane mirrors the clouds. On the other, tiny dots break up the sky. Which goes above the nest?",-1,"Dotted glass","Clear glass"),
                new Beat(9,3,-1,"Painter's wheel","The furnace has enough gold left for one pattern. What will the fledglings see on their first flight?",-1,"A row of suns","A flock of dots",choice:true),
                new Beat(-1,32,-4,"Flight path","{Little suns|A dotted flock} glow above the garden. One swallow still dives for a puddle of light on the ground."),
                new Beat(3,-4,1,"Watering tray","The light moves when you tilt the tray. Which surface is still fooling her?",-1,"The water","The painted wall"),
                new Beat(9,-3,-1,"A scrap of blue","The glassmaker gives you a strip of blue cloth. Stretched over the tray it shows the bird exactly where to land."),
                new Beat(3,4,-1,"Rue","Look at her go! Trace {the suns|the dots} in the air with me. A good shield tells a bird where the sky ends.",33)),
            new Tale("One last loaf","The bakery oven has gone cold on the eve of a wedding.",
                new Beat(0,3,-2,"Nell","My dad kept that starter alive for forty years. I promised him the first slice at my wedding. Now the oven won't catch.",22),
                new Beat(0,-5,-1,"Starter jar","A thumbprint dents the lid. Under it, in flour, a recipe begins 'First, save a spark for the next house.'"),
                new Beat(8,-3,-1,"Ember tin","The baker's tin has a pinhole in its lid. Inside, a coal glows brighter with every breath. How do you wake it?",-1,"Blow gently","Seal the hole"),
                new Beat(8,3,-1,"Night shift","The old stoker asks if the first spark should go to the bakery or to the cold wedding hall. Both need a fire.",-1,"Warm the bakery","Warm the hall",choice:true),
                new Beat(0,3,-2,"Kitchen door","{The dough doubles in the warm air.|The guests bring coals back in their cups.} Smoke spills under the kitchen door."),
                new Beat(0,-5,-1,"Chimney sketch","The damper is shut tight. The tin taught you what an ember needs. What should you do?",-1,"Open the flue","Pack in more coal"),
                new Beat(0,3,-2,"First crust","The smoke clears. A little boy reaches for the first slice. Nell laughs. 'Just like Dad.' She folds it into his napkin."),
                new Beat(0,-5,-1,"Nell","{A loaf for every guest!|They brought back enough fire for a feast!} Cup your hands like this. You can carry a little fire anywhere.",22)),
            new Tale("Tracks in summer","A trail of tiny wet footprints ends at a sleeping fox.",
                new Beat(3,4,-1,"Rue","Our little fox keeps pacing in her sleep. Her paws are burning. Can you bring her a piece of winter?",33),
                new Beat(3,-4,1,"Frozen postcard","A sketch of a glacier is tucked under the bedding. Three dark pools reflect the same crescent moon."),
                new Beat(6,-4,1,"Tide pools","In full sun one pool steams. Under a ledge another has a thin skin of ice. Where do you dip the jar?",-1,"Under the ledge","In the sun"),
                new Beat(6,4,1,"Tide cave","A fox-shaped print lies beside the pool. A second trail crosses it. Which keepsake will you take home?",-1,"A cast of the paw","A snow-white tuft",choice:true),
                new Beat(9,3,-1,"Glassmaker","{I can make a mold from that print.|That fur belongs to a grown fox.} The mother left a scent the cub can follow. Keep the jar cool."),
                new Beat(9,-3,-1,"Travelling case","One case is lined with wool, another with glowing coals. Which keeps the ice from melting?",-1,"Wool lining","Hot coals"),
                new Beat(-1,32,-4,"Garden gate","{The cub puts her paw in the print.|The cub buries her nose in the tuft.} A silver muzzle appears between the leaves."),
                new Beat(3,4,-1,"Rue","{Two sets of tracks in the snow!|Her mother came back for her!} Give the jar a turn. See the frost spread in a ring?",33)),
            new Tale("A sail with a voice","A retired pilot wants to hear his boat sing again.",
                new Beat(0,-5,-1,"Penn","I sold my boat to pay for the crossing. Funny thing is, I miss the whistle of that patched sail more than the sea.",18),
                new Beat(-1,-6,-24,"Harbor bill","A bill of sale lists Penn's sloop, the Lark, bought for parts. Penciled in the margin: 'Old sail drifted out to Driftglass.'"),
                new Beat(6,4,1,"Canvas scraps","The wind hums through a narrow slit beside the patch. A broad tear only flaps. Which cut makes the note?",-1,"A fine slit","A broad tear"),
                new Beat(6,-4,1,"Sewn hem","Red thread frames a brass eyelet around the slit. Inside the hem is inked: 'Cut to shriek whenever eastern reef gusts rise.'"),
                new Beat(1,-4,-1,"Pilot's register","Penn logged making that cut right before selling the Lark, after a green crew nearly hit the reef. Why leave it unmended?",-1,"To warn new pilots","To lower the price"),
                new Beat(8,3,-1,"Tuning reed","Only one brass reed survives from the Lark's sail. Frame it for Penn's sill, or hoist it on the beacon mast for new pilots?",-1,"Frame it for Penn","Hoist on the beacon",choice:true),
                new Beat(-1,30,-26,"Beacon wind","A gust strikes the slit and sings clear. {You wrap the humming strip in wool for Penn's sill.|High on the beacon mast, young pilots turn toward the warning note.}"),
                new Beat(0,-5,-1,"Penn","That's her! {For half a breath I was nineteen again.|My Lark still guards the reef, then.} Draw your hand along the note. Feel the wind follow?",18)),
            new Tale("Three turns home","An old dance is missing its last step.",
                new Beat(1,-4,-1,"Kit","Gran taught the whole quay to dance. I promised to lead this year, but her book ends halfway through a turn.",28),
                new Beat(0,-5,-1,"Scuffed floor","Chalk arcs curve around the Brass Mug floor to a loose plank. Beneath it hides a pass to the Lost Archive."),
                new Beat(4,-4,-1,"Dance card","Three little spirals mark the chorus. Two are scuffed by heels. What comes after the second spin?",-1,"Spin once more","Take a bow"),
                new Beat(-1,-31,21,"Torn page","Tucked in the orchard bench is Gran's missing page. Her margin note reads: 'Never finish turn three alone. Save it for a lost partner.'"),
                new Beat(-1,-6,-24,"Fiddler's score","The quay fiddler's score halts on beat two, marked 'For empty hands.' After Gran's husband vanished at sea, why hide turn three?",-1,"Missing her partner","She forgot the step"),
                new Beat(1,-4,-1,"Gran's book","You lay the torn page back in Gran's book. How should Kit end turn three: pause in tribute, or swap partners so none spin alone?",-1,"Pause in tribute","Swap every partner",choice:true),
                new Beat(-1,32,-4,"Garden rehearsal","The fiddler tries the restored third turn. {Every dancer stills a breath, then spins in quiet tribute.|Hands catch new hands; even lone watchers join the ring.}"),
                new Beat(0,3,-2,"Kit","You did it! {That hush honored Gran.|No one spun alone.} Keep your feet moving through all three turns and take the room with you.",28)),
            new Tale("The weight of a wish","A child wants a wish returned to the sky.",
                new Beat(2,4,-1,"Lumi","A star fell just as a boy wished his brother home. Now he's afraid he broke the sky. Could you find the star?",41),
                new Beat(1,-4,-1,"Watch log","Last night's watch logged a bright silver streak arcing over Star House and dropping straight into the Moonvault terrace."),
                new Beat(7,-4,1,"Silver crater","A stone sits in a hollow. Under it is a folded note in a sailor's hand. Which part can you read to the boy?",-1,"The note","The stone"),
                new Beat(7,4,-1,"Charred flare","A spent signal flare lies in the ash, stamped with a coastal schooner's crest. The silver stone wasn't a meteor; it was a paperweight."),
                new Beat(-1,-6,-24,"Harbor flare log","The midnight watch logged one landing flare from the brother's returning schooner. What was the falling star the boy saw?",-1,"A ship's flare","A broken star"),
                new Beat(8,-3,-1,"Polishing wheel","You wipe soot from the flare cap and silver stone. Explain the ship's flare plainly, or gift the stone as a safe borrowed star?",-1,"Explain the flare","Gift the star stone",choice:true),
                new Beat(-1,30,-26,"Beacon bench","The boy reads his brother's note twice. {He laughs at the brass flare cap, eyes fixed on the harbor.|He hugs the silver stone, relieved the sky forgave him.}"),
                new Beat(2,4,-1,"Lumi","'Save me a seat at breakfast.' {He's home, and the boy maps flares!|He's home, and the boy hugs his stone.} Come to the window. I'll show you how to call a star down gently.",41)),
            new Tale("Dawn in a bottle","A night nurse has missed a hundred sunrises.",
                new Beat(3,4,-1,"Sia","Every morning I close the blinds so the ward can sleep. Just once I'd like to see sunrise without waking anyone.",36),
                new Beat(-1,32,-4,"Ward shutter","A pinhole in the east shutter paints a warm gold coin on the sill. A note by the latch reads: 'Ask Glassworks for amber.'"),
                new Beat(9,3,-1,"Glass samples","A silver mirror floods the walls with light. A honey lens gathers it into a circle on your palm. Which keeps the ward dark?",-1,"The honey lens","The mirror"),
                new Beat(9,-3,-1,"Unclaimed order","An old order lists a honey lens 'for Sia.' A sailor's note beside it says: 'She took every night watch after my lantern boat sank.'"),
                new Beat(0,3,-2,"Nurse's roster","Every dawn shift on the roster has Sia's name crossed out and swapped with a junior nurse's. Why has Sia missed a hundred sunrises?",-1,"She covered shifts","She feared sunlight"),
                new Beat(8,3,-1,"Bottle clasp","The brass collar fits either a pocket bottle for Sia's hand alone, or a hooded ward sconce so waking patients can share the glow.",-1,"Pocket bottle","Hooded ward sconce",choice:true),
                new Beat(-1,30,-26,"First light","First sun strikes the sea and pours into the honey glass. {A gold coin of dawn settles warm in the bottle.|The hooded glass holds a quiet ring of dawn, soft as breath.}"),
                new Beat(3,4,-1,"Sia","{A whole sunrise on my hand.|A quiet sunrise none need miss.} Stay a minute, will you? Let the warmth spread to your fingertips. That's how I ease the pain.",36))
        };
        internal static Beat Current(HarborProgress p)
        {
            int id=p.trackedTale-1;
            return p.CanTrack(id) ? All[id].beats[p.TaleStep(id)] : null;
        }
    }
}
