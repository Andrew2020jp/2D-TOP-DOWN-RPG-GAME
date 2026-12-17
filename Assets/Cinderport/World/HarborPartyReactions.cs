using UnityEngine;

namespace Cinderport
{
    // Short personal reactions during a fight. Presentation only: no stats,
    // no damage, no healing. One line at a time across the whole party, each
    // companion at most once every 20 seconds, never over the hero's counter cue.
    public sealed partial class HarborParty
    {
        const float ReactionCooldown = 20f;
        const float ReactionGap = 3.5f;      // quiet time after any reaction
        const float ReactionWait = 2.4f;     // drop a reaction that cannot show in time

        static readonly string[] KaelLines = { "Behind me.", "Got you.", "Not today." };
        static readonly string[] AriaLines = { "Stay with me.", "Breathe. I've got you.", "Up you get." };
        static readonly Color KaelTone = new Color(1f, .86f, .52f);
        static readonly Color LunaTone = new Color(.7f, .93f, 1f);
        static readonly Color AriaTone = new Color(.66f, 1f, .82f);

        readonly float[] reactReady = new float[HarborCompanions.Count];
        readonly int[] bossLines = new int[HarborCompanions.Count];
        Actor reactor;
        int reactLine, cleanGuards, lastEncounter = -1;
        float reactShowAt, reactBusyUntil;

        internal static void NotePerfectGuard()
        {
            var party = Active;
            if (!party) return;
            int streak = ++party.cleanGuards;
            if (!CompanionTactics.CountGuard(streak)) return;
            foreach (var actor in party.actors)
                if (actor.id == HarborCompanions.Luna) party.Queue(actor, .35f, streak);
        }

        internal static void NoteMissedGuard()
        {
            var party = Active;
            if (!party) return;
            party.cleanGuards = 0;
            if (party.reactor?.id == HarborCompanions.Luna) party.reactor = null;
        }

        void NoteCover(Actor actor) => Queue(actor, .5f);
        void NoteRescue(Actor actor) => Queue(actor, .6f);

        void ResetReactions()
        {
            reactor = null;
            cleanGuards = 0;
            CombatJuice.ClearRemarks();
        }

        // Reserve a single speaker. Only a reaction actually shown spends its cooldown.
        void Queue(Actor actor, float delay, int detail = 0)
        {
            if (!HarborSettings.ShowHints || reactor != null || Time.time < reactBusyUntil ||
                Time.time < reactReady[actor.id] || !Present(actor) || HarborGame.Blocked) return;
            reactor = actor;
            reactLine = detail;
            reactShowAt = Time.time + delay;
        }

        bool Present(Actor actor)
        {
            var game = HarborGame.Instance;
            var life = PlayerHealth.Instance;
            return actor.root && actor.root.gameObject.activeInHierarchy && game && life && !life.isDead &&
                game.Progress.FightingFit(actor.id);
        }

        void TickReactions()
        {
            var game = HarborGame.Instance;
            if (!game || HarborGame.Blocked || game.InMenu) return;
            int encounter = game.ActiveEncounter;
            if (encounter != lastEncounter)
            {
                System.Array.Clear(bossLines, 0, bossLines.Length);
                lastEncounter = encounter;
            }
            if (reactor == null) return;
            int id = reactor.id;
            if (!HarborSettings.ShowHints || !Present(reactor) || Time.time > reactShowAt + ReactionWait ||
                encounter >= 0 && bossLines[id] >= 3)
            {
                reactor = null;
                return;
            }
            if (Time.time < reactShowAt || Time.time < reactor.hurtUntil || GiveCounterSpace) return;
            Speak(reactor, id, reactLine);
            reactReady[id] = Time.time + ReactionCooldown;
            reactBusyUntil = Time.time + CombatJuice.RemarkDuration + ReactionGap;
            if (encounter >= 0) bossLines[id]++;
            reactor = null;
        }

        void ShieldTap(Actor kael)
        {
            // Reuse Kael's own guard frame only when idle, so no attack is cut short.
            if (kael.combatState == CombatState.None && kael.covering)
                kael.braceUntil = Mathf.Max(kael.braceUntil, Time.time + .12f);
            var crest = kael.rb.position + Vector2.up * .52f;
            InlandFade.Companion(InlandCombat.FxRoot, CompanionFlourish.Art(0, 0), crest,
                Vector3.one * .28f, Vector3.one * .42f, CompanionFlourish.Gold,
                HarborSettings.Flashes ? .7f : .4f, .22f, 9);
            PlayCue("buckler", .16f, 1.45f);
        }

        void Speak(Actor actor, int kind, int detail)
        {
            Vector2 head = actor.rb.position + Vector2.up * 1.45f;
            float glow = HarborSettings.Flashes ? .82f : .45f;
            string line;
            Color tone;
            if (kind == HarborCompanions.Kael)
            {
                ShieldTap(actor);
                line = KaelLines[Random.Range(0, KaelLines.Length)];
                tone = KaelTone;
            }
            else if (kind == HarborCompanions.Luna)
            {
                line = detail == 3 ? "Three clean." : detail == 5 ? "Five. Steady hands." :
                    detail == 8 ? "Eight! I'm counting." : detail + ". Still counting.";
                tone = LunaTone;
                int stars = Mathf.Clamp(detail / 3, 1, 3);
                for (int i = 0; i < stars; i++)
                    InlandFade.Companion(InlandCombat.FxRoot, CompanionFlourish.Art(1, 1),
                        head + new Vector2((i - (stars - 1) * .5f) * .26f, .06f * (i % 2)),
                        Vector3.one * .22f, Vector3.one * .3f, LunaTone, glow, .55f + .08f * i, 9);
                PlayCue("starlight", .2f, 1.1f + .04f * Mathf.Min(detail, 12));
            }
            else
            {
                line = AriaLines[Random.Range(0, AriaLines.Length)];
                tone = AriaTone;
                InlandFade.Companion(InlandCombat.FxRoot, CompanionFlourish.Art(2, 2), head,
                    Vector3.one * .26f, Vector3.one * .34f, AriaTone, glow, .6f, 9);
                PlayCue("handbell", .14f, 1.25f);
            }
            CombatJuice.Remark(actor.root, actor.id, line, tone);
        }
    }
}
