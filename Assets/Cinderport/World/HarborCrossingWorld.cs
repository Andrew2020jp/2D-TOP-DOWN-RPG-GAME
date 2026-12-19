using UnityEngine;

namespace Cinderport
{
    internal static class HarborCrossings
    {
        internal static readonly string[] Titles={"A house for the tide","The borrowed voice","A harvest of glass"};
        internal readonly struct Scene
        {
            internal readonly int room;
            internal readonly string name,text,a,b;
            internal Scene(int r,string n,string t,string left=null,string right=null)
            {room=r;name=n;text=t;a=left;b=right;}
            internal Vector2 Point=>HarborWorld.RoomCentre(room)+new Vector2(3.6f,-.85f);
        }
        internal static Scene At(HarborProgress p,int id)
        {
            int step=p.ChapterStep(id);
            bool a=p.Vote(id,0),b=p.Vote(id,1),c=p.Vote(id,2);
            if(step==10)
            {
                if(id==0) return new Scene(0,"Bo","We found another blue nail on the north shore. Keep an eye out for the rest of that old pier.");
                if(id==1) return new Scene(2,"Enna","I heard the same tune from a ship heading north. Next time she docks, I want to meet her crew.");
                return new Scene(3,"Iris","The seed has sprouted. When the leaves open, we might finally know what grew here before the glass.");
            }
            if(id==0) switch(step)
            {
                case 0:return new Scene(0,"Bo","The last ferry home costs a day's pay. We could rebuild the old landing, if we knew who owned it.");
                case 1:return new Scene(1,"Title deed","A child's drawing hides a second signature. Who gets to see the deed first?","The dock union","The last tenants");
                case 2:return a?new Scene(6,"Stove tiles","Rain runs down the chimney. The last tenants left their heights scratched into a brick. The youngest barely reached the grate."):
                    new Scene(8,"Pay book","Workers were paid in timber until the landing belonged to them plank by plank. Nobody ever signed for the roof.");
                case 3:return new Scene(4,"Tax roll","The house and pier have different owners. Both contracts end when the tide reaches the blue nail.");
                case 4:return new Scene(6,"Flood line","The nail is underwater. Enough timber remains for one repair. What goes first?","The landing","The roof");
                case 5:return b?new Scene(9,"Glazier","A dry roof costs us a week of fares. I'll donate the skylight. My mother grew up under that roof."):
                    new Scene(8,"Shipwright","The ramp is ready. Leave a gap under the boards. My son spotted an otter carrying reeds down there.");
                case 6:return new Scene(0,"Bo","The last tenant is here. She brought the blue nail in her pocket. It rusted through two winters ago.");
                case 7:return new Scene(1,"Harbor hearing","A pencilled clause protects the nesting cove. Which claim will you enter in the permanent register?","Public crossing","Right of shelter");
                case 8:return c?new Scene(6,"Quiet water","Three brown heads bob up beside the new timbers. Someone has nailed a tiny KEEP QUIET sign to a piling."):
                    new Scene(8,"Fare press","A child cuts a blank token from the blue nail. The very first free ticket is yours.");
                default:return new Scene(0,"Bo","The hearing is over for today. I'll keep the plans dry until the council meets again.");
            }
            if(id==1) switch(step)
            {
                case 0:return new Scene(2,"Enna","Every night the foghorn sings in my father's voice. He never came back from the winter crossing.");
                case 1:return new Scene(8,"Wax cylinder","The recording is wearing thin. Will you let the apprentices hear it?","Play it for them","Keep it sealed");
                case 2:return a?new Scene(4,"Sealed case","A second date is carved inside the lid. The recording was made a year after the crossing."):
                    new Scene(0,"Children","We know that verse! Our teacher sings it backwards so we remember where to breathe.");
                case 3:return new Scene(1,"Music ledger","The same eight notes appear in twelve hands. Each singer gave the lighthouse one long breath.");
                case 4:return new Scene(2,"Enna","I can pick out his part now. Do we let the harbor hear just that one note?","Share the note","Keep it private");
                case 5:return b?new Scene(9,"Glassblower","I can blow a silent copy. Hold the glass against your cheek and you'll feel the note in your bones."):
                    new Scene(6,"Skipper","I heard the note. I was on that boat. Your father had already taught us all to sing it.");
                case 6:return new Scene(4,"Last verse","A line in his own hand: 'When the lamp goes out, give my turn to the youngest voice.'");
                case 7:return new Scene(8,"Empty groove","One final groove remains in the wax. Who should have it?","The next class","Nobody");
                case 8:return c?new Scene(1,"Rest mark","You draw a rest at the end of the score. Enna folds the paper into a little boat."):
                    new Scene(0,"First rehearsal","The youngest singer hiccups halfway through. Enna laughs so hard the others lose their places.");
                default:return new Scene(2,"Enna","Listen. There's a whole harbor between one breath and the next.");
            }
            switch(step)
            {
                case 0:return new Scene(3,"Iris","These pears ripen only under glass. My sister says the trees remember a time before the walls.");
                case 1:return new Scene(9,"Broken pane","A storm tore the roof open. The buds are turning pink. What shall we do tonight?","Cover the gap","Let the rain in");
                case 2:return a?new Scene(3,"Wild shoot","A thorny shoot pushes through the paving. Its leaves smell of cinnamon."):
                    new Scene(8,"Tin patch","The tin holds the warmth, but a moth has spent all morning trying to get through.");
                case 3:return new Scene(1,"Garden book","The orchard was once a schoolyard. Someone drew a pear tree beside every child's name.");
                case 4:return new Scene(0,"School cook","I can make enough jam for the whole class, or we can leave the fruit for the birds.","Fill the jars","Leave the pears");
                case 5:return b?new Scene(6,"Bird island","Finches dropped a seed here. It grew without a roof and survived the salt."):
                    new Scene(3,"Jam labels","Each child brings back a clean jar filled with earth. Little green hooks already break the surface.");
                case 6:return new Scene(5,"Root cellar","A bundle of twigs has slept here for a century. The tag says: 'For the winter after the glass breaks.'");
                case 7:return new Scene(9,"Last frame","The old rootstock is strong enough to graft. Where should the first cutting grow?","By the school","Beyond the wall");
                case 8:return c?new Scene(6,"Island soil","You plant the first cutting above the tide line. A finch settles on the new branch."):
                    new Scene(0,"Lunch bell","The children vote to give their tree a name. After an hour of debate they settle on Pear.");
                default:return new Scene(3,"Iris","My sister and I saved a seed for you. In ten years, bring us a pear.");
            }
        }

        internal static readonly string[] Road={
            "A kite caught in the reeds|A girl holds the snapped string. A nest rocks in the paper tail.|Unhook the kite|Leave the nest",
            "Night watch|A sleepy lookout asks for one more story before the next bell.|Tell a sea tale|Take his watch",
            "Two fares|A ferryman has room for one parcel. Rain threatens both.|Send the medicine|Send the seeds",
            "The empty bowl|A stray dog guards a bowl stamped with the harbor crest.|Call the owner|Sit beside it",
            "Cloudburst|A peddler has one dry sheet and a cart full of books.|Cover the books|Shelter the child",
            "Drifting lanterns|Two lanterns slip free. One carries a wish and one a warning.|Follow the wish|Follow the warning",
            "Crooked measure|A market scale leans to one side. A child counts out her last coin.|Fix the scale|Pay the difference",
            "Fallen rook|A chess player has lost a piece down a drain.|Carve a new rook|Fish it out",
            "A silver puddle|Minnows circle in a shrinking pool. The river is a long walk away.|Carry them back|Dig a channel",
            "Midnight tune|A fiddler forgets the final bar. The audience waits.|Hum the ending|Lead the applause",
            "The last stamp|Two letters wait on a bench. Only one has a proper address.|Post the first|Find the writer",
            "An old map|A traveler offers a chart of a road erased by the sea.|Copy the chart|Show the new road"};
    }
}

namespace Cinderport
{
    public sealed partial class HarborWorld
    {
        SpriteRenderer chronicler,roadGuest;
        BoxCollider2D guestFeet;
        readonly SpriteRenderer[] residentsAfter=new SpriteRenderer[3];
        int incident=-1, region=-1, incidentWeek=-1, lastLead=-1;
        bool guestSafe;
        float nextGuestCheck;
        internal const int RoadGuest=700, LetterLead=750, AfterGuest=751;
        internal bool IsCrossingAction(int id)=>id==RoadGuest || (uint)(id-LetterLead)<4;
        void BuildCrossings()
        {
            var g=HarborGame.Instance;
            if(g.Progress.incidentSeed==0) g.Progress.incidentSeed=Random.Range(1,1000000);
            // The Causeway and Reach are dedicated to the seal encounters.
            foreach(var spot in RainSpots)
                if(area<3 && g.SceneName==spot.scene)
                {
                    region=spot.id;
                    // A clear patch of ground may be the only way through a hedge.
                    // Use the roadside spot tested with the traveler's feet in place.
                    roadGuest=SceneArt("Passing traveler");
                    if (roadGuest) BossArt.Apply(roadGuest);
                    else
                    {
                        // The original desktop preview has no authored roadside stops.
                        Physics2D.SyncTransforms();
                        Vector2 at=FindOpenSeasonSpot(spot.point+Vector2.right*1.7f,.48f,area<0);
                        roadGuest=HarborArt.Place(transform,"Passing traveler",HarborArt.Resident(17),at,1.13f,area<0?2:-5);
                    }
                    if (!roadGuest.TryGetComponent(out guestFeet)) guestFeet=ResidentFeet(roadGuest);
                    guestFeet.enabled=roadGuest.enabled=false;
                    break;
                }
            if(area!=0) return;
            chronicler=HarborArt.Place(transform,"Chronicle",HarborArt.Trail(10),Vector2.zero,1.22f,-5);
            chronicler.enabled=false;
            for(int i=0;i<3;i++)
            {
                residentsAfter[i]=HarborArt.Place(transform,"New neighbor",HarborArt.Resident(i==0?12:i==1?41:33),RoomCentre(DepthRooms[i])+new Vector2(-2,1),1.12f,-5);
                ResidentFeet(residentsAfter[i]);
                residentsAfter[i].gameObject.SetActive(false);
            }
        }
        internal bool ChronicleTarget(out Vector2 at,out string label)
        {
            var p=HarborGame.Instance.Progress;
            int id=p.trackedChronicle-1;
            at=default;label=null;
            if(id<0 || area!=0 || AtSea || InFrontier || InDepth) return false;
            var beat=HarborCrossings.At(p,id);
            bool archive=beat.room==ArchiveRoom;
            at=RoomIndex==beat.room ? beat.Point : RoomIndex==1 && archive ? HiddenShelf : Inside ? RoomExit : DoorPoint(beat.room);
            label=RoomIndex==beat.room ? beat.name : RoomIndex==1 && archive ? "Loose page" : Inside ? "Exit south" : RoomNames[archive?1:beat.room];
            return true;
        }
        void UpdateCrossings(ref float best,ref int nearest)
        {
            var p=HarborGame.Instance.Progress;
            if(roadGuest)
            {
                int window=p.TotalMinutes/60;
                if(window!=incidentWeek)
                {
                    incidentWeek=window;
                    incident=p.IncidentFor(region);
                    if(incident>=0) roadGuest.sprite=HarborArt.Resident(12+incident);
                }
                bool available=incident>=0 && !IsSheltered && !p.NeedsChart && p.basicsStep==0;
                float distance=(player.position-roadGuest.transform.position).sqrMagnitude;
                bool near=available && distance<196f;
                if(near && Time.time>=nextGuestCheck)
                {
                    guestSafe=!HarborEncounterSafety.InCombat(player.position) &&
                        !HarborEncounterSafety.EnemiesNearby(roadGuest.transform.position,4.25f);
                    nextGuestCheck=Time.time+.22f;
                }
                if(!near) nextGuestCheck=0f;
                // Wait for space when an encounter becomes available under the player.
                guestFeet.enabled=roadGuest.enabled=near && guestSafe && (guestFeet.enabled || distance>1.44f);
                if(roadGuest.enabled) ConsiderGuest(roadGuest,RoadGuest,ref best,ref nearest);
            }
            if(area!=0) return;
            int id=p.trackedChronicle-1;
            int key=id<0 ? -1 : id*16+p.ChapterStep(id);
            if(lastLead!=key)
            {
                lastLead=key;
                chronicler.enabled=id>=0;
                if(id>=0) chronicler.transform.position=HarborCrossings.At(p,id).Point;
            }
            if(!Inside || AtSea || InFrontier || InDepth || FightingGuardian) return;
            if(chronicler.enabled) ConsiderGuest(chronicler,LetterLead,ref best,ref nearest);
            for(int i=0;i<3;i++)
            {
                if(p.ChapterStep(i)!=10) continue;
                var actor=residentsAfter[i];
                if(!actor.gameObject.activeSelf) actor.gameObject.SetActive(true);
                ConsiderGuest(actor,AfterGuest+i,ref best,ref nearest);
            }
        }
        void ConsiderGuest(SpriteRenderer actor,int id,ref float best,ref int nearest)
        {
            if (id != LetterLead) actor.sortingOrder=ResidentDrawOrder(actor.transform.position);
            float d=Vector2.Distance(player.position,actor.transform.position);
            if(d<best){best=d;nearest=id;}
        }
        internal string CrossingLabel(int id)
        {
            var p=HarborGame.Instance.Progress;
            if(id==RoadGuest) return "Road encounter";
            int story=id==LetterLead ? p.trackedChronicle-1 : id-AfterGuest;
            return story<0?"Chronicles":HarborCrossings.At(p,story).name;
        }
        internal void CrossingAction(int id)
        {
            if(id!=Nearby) return;
            var g=HarborGame.Instance;
            if(id==RoadGuest)
            {
                if(roadGuest && roadGuest.enabled && incident>=0 && !HarborEncounterSafety.InCombat(player.position))
                    g.Interface.MeetTraveler(incident);
                incidentWeek=-1;
            }
            else g.Interface.ReadChapter(id==LetterLead ? g.Progress.trackedChronicle-1 : id-AfterGuest);
        }
    }
}
