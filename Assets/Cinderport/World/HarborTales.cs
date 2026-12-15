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
            internal readonly Vector2 point;
            internal readonly string label, line, answer, decoy;
            internal Beat(int room,float x,float y,string label,string line,int person=-1,
                          string answer=null,string decoy=null,int foe=-1)
            {
                this.room=room;
                point=new Vector2(x,y)+(room<0 ? Vector2.zero : HarborWorld.RoomCentre(room));
                this.label=label; this.line=line; this.person=person;
                this.answer=answer; this.decoy=decoy; this.foe=foe;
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
                new Beat(-1,-31,21,"Blue thread","A strand leads under a copper rail. Three faint knocks come from the mine."),
                new Beat(5,4,-1,"Finn","Nila sent you? My lantern went out. Someone cut the bell rope from above.",20)),
            new Tale("A knot of light","Lead Finn through the dark and get him home for supper.",
                new Beat(5,4,-1,"Finn","Stay close. My eyes haven't got used to daylight yet. Can we stop at the orchard on the way?",20),
                new Beat(-1,-31,21,"Orchard bench","Finn catches his breath. He unties his scarf and marks the safe road for the next miner."),
                new Beat(0,-5,-1,"Nila","You brought him back! Sit down, both of you. I'll put another log on.",12)),
            new Tale("The third knock","Why did the miners cut their own alarm?",
                new Beat(8,-3,-1,"Bell mould","A note inside the mould reads: one knock for ore, two for fire, three for a ship in the fog."),
                new Beat(5,-3,1,"Cut rope","Finn heard three knocks. Which alarm was silenced?",-1,"A ship in fog","A mine fire"),
                new Beat(8,-3,-1,"Foundry ledger","Finn's crew rang the bell until the sound began drawing ships onto the reef. The sea was answering.")),
            new Tale("Unclaimed freight","The last mail boat returned with a dry sail and a flooded hold.",
                new Beat(-1,-6,-24,"Ivo","My sister's boat is missing. The gulls keep dropping bits of her sail here. Try Driftglass Isle.",22),
                new Beat(6,4,1,"Torn sail","The cloth is bone dry. White crystals melt in your hand. Snow, in summer."),
                new Beat(9,3,-1,"Salt chart","There is no salt in the hold water. A river has opened under the sea.")),
            new Tale("The wrong tide","Reconstruct the mail boat's final crossing.",
                new Beat(1,-4,-1,"Pilot's log","At noon the shadow of our mast fell north. At dusk it pointed straight at the rising moon."),
                new Beat(6,-4,1,"Compass","East is scratched into the rim beneath a small moon. Which way did the shadow point at dusk?",-1,"East","West"),
                new Beat(-1,-6,-24,"Ivo","East! Then she made for the lighthouse. I kept searching the western shoals.",22)),
            new Tale("A coat of gulls","A stranded pilot has one more passenger to deliver.",
                new Beat(-1,30,-26,"Mina","I swam ashore. My last passenger is nesting on the island. Please bring him back.",25),
                new Beat(6,-4,-2,"Saltwing","A great bird shields a nest of paper boats. Its feathers settle. A tiny gull steps into your pocket.",foe:3),
                new Beat(-1,-6,-24,"Ivo","She sent our gull! Look at his leg. There's a letter addressed to the keeper of the eighth light.",22)),
            new Tale("The herb thief","Someone has been stealing only the roots of the feverfew.",
                new Beat(3,4,-1,"Rue","Find who's digging up my plants. They leave the flowers in perfect little rows.",33),
                new Beat(-1,32,-4,"Paw prints","Two muddy paws. A trail of roots leads to the glassworks."),
                new Beat(9,3,-1,"Warm nest","A fox has lined a crate with the roots. Three silver cubs sleep against a block of ice.")),
            new Tale("Fever glass","The glassmaker needs a cold flame to save the cubs.",
                new Beat(9,-3,-1,"Glass recipe","A cold flame lives in the heart of a prism. The little sentry hoards every shard."),
                new Beat(5,3,-2,"Shardling","The crystal cracks open. A blue flame curls into your empty bottle.",foe:2),
                new Beat(9,3,-1,"Warm nest","The flame turns white. The cubs open their eyes. A snowflake appears on each nose.")),
            new Tale("Borrowed winter","Trace the silver foxes back to their den.",
                new Beat(9,3,-1,"Crate stamp","A stamp shows a crown above three peaks. Beneath it someone has written: keep below freezing."),
                new Beat(1,-4,-1,"Beast atlas","The frost fox lives on glaciers. Where did the crate come from?",-1,"The high peaks","The salt marsh"),
                new Beat(3,4,-1,"Rue","My grandmother knew those peaks. She used to say the northern kingdom walked south every winter.",33)),
            new Tale("A missing minute","The keeper of Star House has lost a minute of sky.",
                new Beat(2,4,-1,"Lumi","Every night my clock skips from eleven fifty-nine to one past midnight. Check the archive under the library.",41),
                new Beat(4,-4,-1,"Brass pendulum","The escapement has an extra tooth. In the missing minute a line of tiny stars lights up."),
                new Beat(2,4,-1,"Lumi","Those are harbor lights! Seven in a ring. One in the middle. Who put the eighth one out?",41)),
            new Tale("The moon dial","Read the lost constellation under a full moon.",
                new Beat(2,4,-1,"Lumi","When the moon is round, take the stair east of Star House. The outer lights are the key.",41),
                new Beat(7,-4,1,"Moon dial","The dial has eight sockets. One is in the middle. How many outer lamps must be lit?",-1,"Seven","Eight"),
                new Beat(7,4,-1,"Shadow map","Seven beams cross. An eighth runs north through a blank patch of sea.")),
            new Tale("Return address","Find out who kept sending the same letter through the storm.",
                new Beat(4,-4,-1,"Dead letters","A stack of waterlogged envelopes, all in the same hand. The first is dated tomorrow."),
                new Beat(6,4,1,"Mailboat seal","The seal matches your compass. The needle spins until you cover the eighth light."),
                new Beat(7,4,-1,"Frozen ink","The writing is yours. 'If you reach the port before me, leave the last lamp dark.' A second page waits under the moon dial.")),
            new Tale("The bell that rang twice","A second bell rings beneath the streets whenever it storms.",
                new Beat(8,-3,-1,"Ivo","My sister used to tap twice on the pipe when her shift was over. We closed her tunnel years ago. Last night I heard it again.",12),
                new Beat(5,4,-1,"Copper pipe","Two taps. A pause. Two taps. In the dust a small miner has drawn two ears and a tail. What do you tap back?",-1,"Twice","One long roll"),
                new Beat(8,3,-1,"Ivo","A whole family of rabbits! She taught them to call for supper. Here, I'll show you how to carry a spark all the way down a wire.",12)),
            new Tale("A sky too many","Swallows keep crashing into a second sky.",
                new Beat(3,4,-1,"Rue","I found this little one under the greenhouse. See how she keeps trying to fly into the reflection?",33),
                new Beat(9,-3,-1,"Sample panes","A clear pane mirrors the clouds. On the other, tiny dots break up the sky. Which goes above the nest?",-1,"Dotted glass","Clear glass"),
                new Beat(3,4,-1,"Rue","Look at her go! A good shield tells a bird where the sky ends. Trace those dots in the air with me.",33)),
            new Tale("One last loaf","The bakery oven has gone cold on the eve of a wedding.",
                new Beat(0,3,-2,"Nell","My dad kept that starter alive for forty years. I promised him the first slice at my wedding. Now the oven won't catch.",22),
                new Beat(8,-3,-1,"Ember tin","The baker's tin has a pinhole in its lid. Inside, a coal glows brighter with every breath. How do you wake it?",-1,"Blow gently","Seal the hole"),
                new Beat(0,-5,-1,"Nell","That smell! Dad would have pinched the crust already. Cup your hands like this. You can carry a little fire anywhere.",22)),
            new Tale("Tracks in summer","A trail of tiny wet footprints ends at a sleeping fox.",
                new Beat(3,4,-1,"Rue","Our little fox keeps pacing in her sleep. Her paws are burning. Can you bring her a piece of winter?",33),
                new Beat(6,-4,1,"Tide pools","In full sun one pool steams. Under a ledge another has a thin skin of ice. Where do you dip the jar?",-1,"Under the ledge","In the sun"),
                new Beat(3,4,-1,"Rue","She's dreaming of running on snow now. Give the jar a turn. See the frost spread in a ring?",33)),
            new Tale("A sail with a voice","A retired pilot wants to hear his boat sing again.",
                new Beat(0,-5,-1,"Penn","I sold my boat to pay for the crossing. Funny thing is, I miss the whistle of that patched sail more than the sea.",18),
                new Beat(6,4,1,"Canvas scraps","The wind hums through a narrow slit beside the patch. A broad tear only flaps. Which cut makes the note?",-1,"A fine slit","A broad tear"),
                new Beat(0,-5,-1,"Penn","That's her! For half a breath I was nineteen again. Draw your hand along the note. Feel the wind follow?",18)),
            new Tale("Three turns home","An old dance is missing its last step.",
                new Beat(1,-4,-1,"Kit","Gran taught the whole quay to dance. I promised to lead this year, but her book ends halfway through a turn.",28),
                new Beat(4,-4,-1,"Dance card","Three little spirals mark the chorus. Two are scuffed by heels. What comes after the second spin?",-1,"Spin once more","Take a bow"),
                new Beat(0,3,-2,"Kit","You did it! Even the napkins are dancing. Keep your feet moving through all three turns and take the room with you.",28)),
            new Tale("The weight of a wish","A child wants a wish returned to the sky.",
                new Beat(2,4,-1,"Lumi","A star fell just as a boy wished his brother home. Now he's afraid he broke the sky. Could you find the star?",41),
                new Beat(7,-4,1,"Silver crater","A stone sits in a hollow. Under it is a folded note in a sailor's hand. Which part can you read to the boy?",-1,"The note","The stone"),
                new Beat(2,4,-1,"Lumi","'Save me a seat at breakfast.' His brother made it! Come to the window. I'll show you how to call a star down gently.",41)),
            new Tale("Dawn in a bottle","A night nurse has missed a hundred sunrises.",
                new Beat(3,4,-1,"Sia","Every morning I close the blinds so the ward can sleep. Just once I'd like to see sunrise without waking anyone.",36),
                new Beat(9,3,-1,"Glass samples","A silver mirror floods the walls with light. A honey lens gathers it into a circle on your palm. Which keeps the ward dark?",-1,"The honey lens","The mirror"),
                new Beat(3,4,-1,"Sia","A whole sunrise on my hand. Stay a minute, will you? Let the warmth spread to your fingertips. That's how I ease the pain.",36))
        };
        internal static Beat Current(HarborProgress p)
        {
            int id=p.trackedTale-1;
            return p.CanTrack(id) ? All[id].beats[p.TaleStep(id)] : null;
        }
    }
}
