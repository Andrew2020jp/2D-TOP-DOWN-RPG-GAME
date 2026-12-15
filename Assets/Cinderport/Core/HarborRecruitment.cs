namespace Cinderport
{
    public sealed partial class HarborProgress
    {
        // Public fields persist in the quest save. The guest exists only for a room encounter.
        public int introductions, trialInvites;
        [System.NonSerialized] int guestMask, guestWounds;
        internal const int ClinicHerbs = 2;
        internal bool Introduced(int id) => (uint)id < CompanionCount && (introductions & 1 << id) != 0;
        internal bool InvitedToTrial(int id) => (uint)id < CompanionCount && (trialInvites & 1 << id) != 0;
        internal bool MeetCandidate(int id)
        {
            if ((uint)id >= CompanionCount || Recruited(id) || Introduced(id)) return false;
            introductions |= 1 << id;
            return true;
        }

        // Completing a later chapter of a serial already requires its earlier chapters.
        // The remaining stories are the player's choice, including the skill lessons.
        internal bool TrustEarned(int id) => id switch
        {
            HarborCompanions.Kael => TaleDone(5) && TalesFinished >= 3,
            HarborCompanions.Luna => TaleDone(10) && TalesFinished >= 5,
            HarborCompanions.Aria => TaleDone(7) && TalesFinished >= 7,
            _ => false
        };

        internal int NextLead(int id)
        {
            if (!Introduced(id) || Recruited(id) || TrustEarned(id)) return -1;
            int start = id == 0 ? 3 : id == 1 ? 9 : 6;
            for (int t = start; t < start + (id == 0 ? 3 : 2); t++)
                if (CanTrack(t)) return t;
            // Prefer unfinished business before suggesting a fresh letter.
            for (int t = 0; t < TaleCount; t++)
                if (CanTrack(t) && TaleStep(t) > 0) return t;
            for (int t = 0; t < TaleCount; t++)
                if (CanTrack(t)) return t;
            return -1;
        }

        internal bool CanStartTrial(int id, SupplyPack bag) =>
            Introduced(id) && !Recruited(id) && !InvitedToTrial(id) && TrustEarned(id) &&
            (id != HarborCompanions.Aria || bag != null && Spare(bag,1) >= ClinicHerbs);

        internal bool AcceptTrial(int id, SupplyPack bag)
        {
            if (!CanStartTrial(id,bag)) return false;
            if (id == HarborCompanions.Aria) bag.herbs -= ClinicHerbs;
            trialInvites |= 1 << id;
            return true;
        }

        internal bool ReadyToJoin(int id) => InvitedToTrial(id) && WonDepth(id) && !Recruited(id);
        public bool Recruit(int id)
        {
            if (!ReadyToJoin(id) || !AddCompanion(id)) return false;
            // Solo rewards were held in the seal record until the invitation was accepted.
            SoloXp(id, TrialExperience(id));
            AddCompanionBond(id,20);
            return true;
        }

        // The story starts before the party slot exists. Reconstruct earned XP from
        // unique seals so reloading or replaying a floor never grants extra levels.
        int TrialExperience(int id)
        {
            int xp = WonDepth(id) ? 150 : 0;
            for (int i = 0; i < 4; i++) xp += 20 * Count(Seals(4*id+i));
            return xp;
        }
        internal int TrialLevel(int id) => Recruited(id) ? CompanionLevel(id) : LevelFromXp(TrialExperience(id));
        internal bool ValidInvitations
        {
            get
            {
                if ((uint)introductions >= 1 << CompanionCount || (trialInvites & ~introductions) != 0) return false;
                for (int i = 0; i < CompanionCount; i++)
                    if (InvitedToTrial(i) && !TrustEarned(i)) return false;
                return true;
            }
        }

        // Guests can fight and be wounded, but cannot train, earn a share of XP,
        // join camp, provide permanent bonuses or travel to the next room.
        internal bool Guest(int id) => (uint)id < CompanionCount && (guestMask & 1 << id) != 0;
        internal bool BeginGuest(int foe)
        {
            int id = foe == 3 ? HarborCompanions.Kael : foe == 1 ? HarborCompanions.Luna :
                foe == 2 ? HarborCompanions.Aria : -1;
            if (guestMask != 0 || !Introduced(id) || Recruited(id) || Fallen(foe)) return false;
            guestMask = 1 << id;
            return true;
        }
        internal bool EndGuest()
        {
            if (guestMask == 0) return false;
            guestMask = guestWounds = 0;
            return true;
        }
    }
}
