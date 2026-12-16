using System;
using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        static readonly string[][] Introductions = {
            new[] {
                "I'm Kael. I count every passenger twice now. Once I missed someone, and the captain never made it back.",
                "Ivo's missing a boat too. Will you look in on him at South Pier? If Saltwing finds you, I'll be there."
            },
            new[] {
                "I'm Luna. See that gap between the stars? My teacher left it blank. Last night it swallowed a whole minute.",
                "Lumi keeps the other clock here in Star House. Ask her about it. If you wake the moth in Moonvault, I'll help."
            },
            new[] {
                "I'm Aria. Rue brought me these flowers. Someone took the roots, then wrapped each stem so it wouldn't wilt.",
                "Ask Rue at Glass Garden who needs those roots. If the trail leads into the mine, I'll bring my bell."
            }
        };
        static readonly string[][] Invitation = {
            new[] {
                "Ivo let me read his sister's letter. Even with the boat sinking, she went back for that little gull.",
                "I want to bring the captain home. The stone at the Brass Mug still rings when I put my ear to it."
            },
            new[] {
                "You found the eighth light. I tried drawing it in ink. My teacher used pinholes so she could feel the route.",
                "I think I know why now. Come to the stone in Star House. I'll follow her chart into Starfall Vault."
            },
            new[] {
                "The foxes are warm again. Now the orchard patients have those same little scratches under their tongues.",
                "Two river herbs will last the ward until morning. Then I can follow the call from the stone in Glass Garden."
            }
        };

        static string TrialRoom(int id) => HarborWorld.RoomNames[HarborWorld.DepthRooms[id]];
        static readonly string[] RoadNotes = {
            "The west furnace is still burning. I have to stay at the ferry until the Kiln Warden falls.",
            "The tide has covered my charts. Come back when the Tide Shrine is quiet.",
            "The inland road is full of wounded travelers. Bring back two inland relics so I can leave the clinic."
        };
        string CandidateHint(int id)
        {
            var p=game.Progress;
            var who=HarborCompanions.All[id];
            if (!p.Introduced(id)) return who.hint;
            if (p.ReadyToJoin(id)) return who.name+" is waiting at "+who.location+".";
            if (p.InvitedToTrial(id)) return TrialRoom(id)+"   /   Find the glowing stone at the lower left.";
            int lead=p.NextLead(id);
            if (lead>=0) return HarborTales.All[lead].title+"   /   "+BeatHint(HarborTales.All[lead].beats[p.TaleStep(lead)]);
            if (!p.RoadOpen(id)) return RoadNotes[id];
            if (id==HarborCompanions.Aria && !p.CanStartTrial(id,game.Bag)) return "Bring two spare river herbs to Aria at Mint Garden.";
            return "News from "+who.location+". Go back and talk to "+who.name+".";
        }

        string[] CandidateLines(int id)
        {
            var p=game.Progress;
            var profile=HarborCompanions.All[id];
            if (p.Recruited(id)) return profile.chatLines;
            if (!p.Introduced(id)) return Introductions[id];
            if (p.ReadyToJoin(id)) return profile.recruitLines;
            if (p.InvitedToTrial(id)) return new[] { "Meet me by the glowing stone in the lower left of "+TrialRoom(id)+". We can pick up where we left off." };
            int lead=p.NextLead(id);
            if (lead<0) return p.RoadOpen(id) ? Invitation[id] : new[]{ RoadNotes[id] };
            var tale=HarborTales.All[lead];
            return new[] { tale.hook, "I've marked a lead in my letter. "+CandidateHint(id) };
        }

        string CandidateAction(int id)
        {
            var p=game.Progress;
            if (p.Recruited(id)) return "Bring along";
            if (!p.Introduced(id)) return "Take letter";
            if (p.ReadyToJoin(id)) return "Invite to party";
            if (p.InvitedToTrial(id)) return "See you there";
            if (p.NextLead(id)>=0) return "Read letter";
            if (!p.RoadOpen(id)) return "Understood";
            if (p.CanStartTrial(id,game.Bag)) return id==2 ? "Give 2 herbs" : "I'll help";
            return "I'll look";
        }

        void CandidateVisit(int id)
        {
            var p=game.Progress;
            if (p.MeetCandidate(id)) game.Save();
            else if (p.AcceptTrial(id,game.Bag)) { ClearMapPin(); game.Save(); }
            CandidateLetter(id,Play);
        }

        static string LetterText(int id,int lead)
        {
            switch(lead)
            {
                case 3: return "Ivo still sets out two cups at South Pier. His sister's boat came back with a dry sail and a flooded hold. Will you sit with him a while?";
                case 4: return "I tried sailing Mina's route on paper. I hit the reef every time. Could you check her log against the sun table in the library?";
                case 5: return "Mina made it! She keeps looking out at Driftglass Isle. I know that look. Someone else is still out there.";
                case 9: return "A minute is missing from Lumi's clock. I drew a tiny circle where it should be. This morning there was a star inside it.";
                case 10: return "I found a dial with an empty center. Bring moonlight. If the sky is wrong, we can wait at the stair east of Star House.";
                case 6: return "There are little muddy prints on Rue's windowsill. I left a saucer of water beside them. Please find out who needs her roots.";
                case 7: return "The smallest cub fits in my palm. I'll keep her cool. Can you ask the glassmaker about a flame that gives no heat?";
                default:
                    string signoff=id==HarborCompanions.Luna ? "A few lines on a chart won't tell me who lives there. Will you listen to their story?" :
                        "I can't leave the ward today. Could you lend a hand for me?";
                    return HarborTales.All[lead].hook+" "+signoff;
            }
        }

        // Do not divert a tracked quest or interrupt a skill reward when a letter changes.
        int PendingLetters() => game.Progress.LetterReadyMask;

        void CandidateLetter(int id,Action close)
        {
            Begin(Page.People,close);
            var p=game.Progress;
            if((p.unreadLetters & (1<<id))!=0) { p.unreadLetters &= ~(1<<id); game.Save(); }
            var who=HarborCompanions.All[id];
            int lead=p.NextLead(id);
            var f=Frame(root,0,0,800,446);
            Panel(f,-271,59,150,185,Color.white,HarborArt.CompanionPortrait(id)).preserveAspect=true;
            Label(f,"A letter from "+who.name,81,155,486,46,28,Gold,TextAnchor.MiddleLeft,true);
            string body=p.ReadyToJoin(id) ? who.recruitLines[0] :
                p.InvitedToTrial(id) ? Invitation[id][0]+" "+Invitation[id][1] :
                lead>=0 ? LetterText(id,lead) : Invitation[id][0];
            Label(f,body,89,41,505,164,20,Cream,TextAnchor.MiddleLeft);
            Label(f,CandidateHint(id),0,-83,701,65,19,Mint);
            bool visit=lead<0 && p.RoadOpen(id);
            bool track=visit || lead>=0 && p.trackedTale!=lead+1;
            ActionButton(f,"Back",track?-153:0,-165,241,close);
            if(visit) ActionButton(f,p.trackedFriend==id+1?"Stop guiding":"Guide me",150,-165,264,()=>{
                p.trackedFriend=p.trackedFriend==id+1 ? 0 : id+1;
                if(p.trackedFriend!=0) { p.trackedTale=p.trackedChronicle=0; ClearMapPin(); }
                game.Save(); Play();
                Notify(p.trackedFriend==0?"Returned to the main story.":CandidateHint(id));
            },true);
            else if (track) ActionButton(f,"Follow lead",150,-165,264,()=>{
                if (!p.Track(lead)) { close(); return; }
                p.trackedChronicle=0;
                ClearMapPin();
                game.Save();
                Play();
                Notify(game.Area==0 ? BeatHint(HarborTales.Current(p)) : "Take the ferry to Cinderport.");
            },true);
            Select(track && !visit ? 1 : 0);
        }
    }
}
