using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborParty
    {
        Component marked;
        float markUntil, aimUntil, awayDistance, regroupUntil, recoveryCheck, safeSince;
        bool regrouping;
        Vector2 retreatDirection;

        static HarborParty Active
        {
            get
            {
                var game = HarborGame.Instance;
                var party = game ? game.Party : null;
                return party && party.isActiveAndEnabled && party.actors.Count > 0 ? party : null;
            }
        }

        // Only the hero can issue a focus order. Keep the aimed target when a
        // sweeping attack also clips other enemies during the same swing.
        internal static void Assist(Component target, bool aimed = false)
        {
            var party = Active;
            if (!party || !HarborCompanionCombat.IsValidHostile(target)) return;
            if (!aimed && (party.regrouping || Time.time < party.aimUntil &&
                HarborCompanionCombat.IsValidHostile(party.marked))) return;
            // Multi-target hits from one cast should only mark once.
            party.aimUntil = Time.time + (aimed ? .45f : .15f);
            party.marked = target;
            party.markUntil = Time.time + 2f;
            party.awayDistance = 0;
            party.regrouping = false;
        }

        void ClearOrders()
        {
            marked = null;
            markUntil = aimUntil = awayDistance = 0;
            regrouping = false;
        }

        internal static void ResumeCombat()
        {
            var party = Active;
            if (party) party.ClearOrders();
        }

        // Regeneration is continuous. Show its source once when it resumes,
        // instead of spawning a particle every tick or lighting the hero permanently.
        internal static void Passive(int id)
        {
            var party = Active;
            if (!party) return;
            int rank = HarborGame.Instance.Progress.PassiveRank(id);
            if (rank == 0) return;
            foreach (var actor in party.actors)
            {
                if (actor.id != id || Time.time < actor.passiveReady) continue;
                actor.passiveReady = Time.time + 3f;
                CompanionSkillFx.Play(actor.root, id * 3 + 2, rank,
                    (Vector2)actor.root.position + Vector2.up * 1.06f);
            }
        }

        static void CancelCombat(Actor actor)
        {
            actor.combatState = CombatState.None;
            actor.stateTimer = 0;
            actor.focus = actor.combatTarget = null;
        }

        void UpdateOrders(Vector2 feet, Vector2 delta, Vector2 intent, float dt)
        {
            if (regrouping)
            {
                if (intent.sqrMagnitude > .04f && delta.sqrMagnitude > .00001f &&
                    Vector2.Dot(intent, retreatDirection) > 0)
                    regroupUntil = Time.time + .65f;
                regrouping = Time.time < regroupUntil;
                return;
            }
            if (Time.time > markUntil || !HarborCompanionCombat.IsValidHostile(marked)) marked = null;
            Component threat = marked;
            float closest = float.MaxValue;
            foreach (var actor in actors)
            {
                if (!HarborCompanionCombat.IsValidHostile(actor.focus)) actor.focus = null;
                if (marked || !actor.focus) continue;
                float distance = ((Vector2)actor.focus.transform.position - feet).sqrMagnitude;
                if (distance < closest) { closest = distance; threat = actor.focus; }
            }
            // Measure intentional retreat, excluding knockback and orbiting.
            if (threat && intent.sqrMagnitude > .04f)
            {
                Vector2 away = (feet - (Vector2)threat.transform.position).normalized;
                if (Vector2.Dot(away, intent.normalized) > .55f)
                {
                    awayDistance += Mathf.Max(0, Vector2.Dot(away, delta));
                    if (awayDistance >= .9f)
                    {
                        ClearOrders();
                        regrouping = true;
                        retreatDirection = away;
                        regroupUntil = Time.time + .65f;
                    }
                    return;
                }
            }
            awayDistance = Mathf.Max(0, awayDistance - dt * 3);
        }

        bool ChooseEnemy(Actor actor, Vector2 from, Vector2 hero, float range, float leash,
            out Component target, out Vector2 point)
        {
            bool found = HarborCompanionCombat.FindTarget(from, hero, range, leash, true,
                out target, out point, assist: marked, locked: actor.focus);
            actor.focus = target;
            return found;
        }

        Actor WoundedAlly()
        {
            var p = HarborGame.Instance.Progress;
            Actor patient = null;
            float lowest = 1;
            foreach (var actor in actors)
            {
                if (!p.FightingFit(actor.id)) continue;
                float fraction = (float)p.CompanionHp(actor.id) / p.CompanionMaxHp(actor.id);
                if (fraction < lowest) { lowest = fraction; patient = actor; }
            }
            return patient;
        }

        internal bool HealAlly(Vector2 from, int amount)
        {
            Actor patient = WoundedAlly();
            if (patient == null) return false;
            int healed = HarborGame.Instance.Progress.HealCompanion(patient.id, amount);
            if (healed > 0)
            {
                CombatJuice.Heal(patient.rb.position + Vector2.up, healed);
                int rank = HarborGame.Instance.Progress.CompanionRank(2,0);
                Vector2 to = patient.rb.position + Vector2.up * .4f;
                CompanionCast.Heal(InlandCombat.FxRoot,from,patient.root,to,rank);
                CompanionSkillFx.Play(InlandCombat.FxRoot,6,rank,to);
            }
            return healed > 0;
        }

        void RecoverAllies(HarborGame game, Vector2 feet)
        {
            if (Time.time < recoveryCheck) return;
            recoveryCheck = Time.time + .25f;
            var p = game.Progress;
            bool down = false;
            foreach (var a in actors) if (p.CompanionHp(a.id) == 0) down = true;
            if (!down || game.FightingBoss || HarborEncounterSafety.EnemiesNearby(feet, 8f))
            {
                safeSince = Time.time;
                return;
            }
            if (Time.time - safeSince < 8f) return;
            foreach (var a in actors)
                if (p.CompanionHp(a.id) == 0)
                    CombatJuice.Heal(a.rb.position + Vector2.up, p.HealCompanion(a.id, p.CompanionMaxHp(a.id) / 3));
        }

        static void AddHealthBar(Actor actor)
        {
            actor.healthBar = BossArt.NewSprite(actor.root, "Companion HP", BossArt.Square,
                new Color(.09f,.06f,.14f), 0);
            actor.healthBar.transform.localPosition = Vector3.up * 1.31f;
            actor.healthBar.transform.localScale = new Vector3(.81f,.085f,1);
            actor.healthFill = BossArt.NewSprite(actor.healthBar.transform, "HP", BossArt.Square, Color.white, 1);
            actor.healthBar.gameObject.SetActive(false);
        }

        static void DisplayHealth(Actor actor, int layer, int order)
        {
            var p = HarborGame.Instance.Progress;
            int hp = p.CompanionHp(actor.id), max = p.CompanionMaxHp(actor.id);
            actor.body.color = hp == 0 ? new Color(.63f,.63f,.72f) :
                HarborSettings.Flashes && Time.time < actor.hurtUntil - .58f ? new Color(1,.52f,.48f) : Color.white;
            var bar = actor.healthBar;
            bool show = hp < max;
            if (bar.gameObject.activeSelf != show) bar.gameObject.SetActive(show);
            if (!show) return;
            var fill = actor.healthFill;
            bar.sortingLayerID = fill.sortingLayerID = layer;
            bar.sortingOrder = order + 4;
            fill.sortingOrder = order + 5;
            float width = .94f * hp / max;
            fill.transform.localScale = new Vector3(width,.61f,1);
            fill.transform.localPosition = new Vector3((width - .94f) * .5f,0,0);
            fill.color = hp * 3 <= max ? new Color(1,.55f,.32f) : new Color(.35f,.94f,.76f);
        }

        // Followers don't physically block monsters. Sample overlapping solid
        // bodies separately so contact damage still respects stuns and boss phases.
        float nextContact;
        void CheckContact(Actor actor, Vector2 feet)
        {
            if (Time.time < actor.hurtUntil) return;
            Vector2 center = feet + Vector2.up * BodyRadius;
            int count = Physics2D.OverlapCircleNonAlloc(center, BodyRadius, probeHits);
            for (int i = 0; i < count; i++)
            {
                var col = probeHits[i];
                if (!col || col.isTrigger) continue;
                bool enemy = col.TryGetComponent<EnemyAI>(out _);
                var king = enemy ? null : col.GetComponent<SlimeKingAI>();
                if (!enemy && !king) continue;
                if (col.TryGetComponent<EnemyHealth>(out var health) &&
                    (health.Defeated || health.CurrentHealth <= 0 || EnemyStatus.StunnedOn(health))) continue;
                if (col.TryGetComponent<InlandBoss>(out var boss) && boss.SuppressContact) continue;
                ApplyDamage(actor, enemy ? 1 : king.slimeKingContactDamage);
                return;
            }
        }

        internal static void Trigger(Collider2D other, int damage)
        {
            if (!other.TryGetComponent<HarborCompanionBody>(out var body) || !body.following) return;
            var party = Active;
            if (!party || !InlandCombat.CanAct) return;
            foreach (var actor in party.actors)
                if (actor.collider == other) party.ApplyDamage(actor, damage);
        }

        void ApplyDamage(Actor actor, int damage)
        {
            if (Time.time < actor.hurtUntil || damage <= 0) return;
            var game = HarborGame.Instance;
            var p = game.Progress;
            int raw = game.FightingBoss ? HarborProgress.BossImpact(damage) : HarborProgress.FieldImpact(damage);
            int lost = p.HurtCompanion(actor.id, raw);
            if (lost == 0) return;
            Clash();
            actor.hurtUntil = Time.time + .75f;
            safeSince = Time.time;
            bool down = p.CompanionHp(actor.id) == 0;
            if (down) CancelCombat(actor);
            CombatJuice.HitCompanion(actor.rb.position + Vector2.up * 1.26f, lost, down);
        }

        // Each hazard owns its own hit mask. A companion never consumes the
        // player's hit, blocks a projectile, or takes damage from a warning.
        internal struct Strike
        {
            int hitMask;
            public void Disc(Vector2 center, float radius, int damage, Transform source = null)
                => Test(damage, null, center, radius, source);

            public void Test(int damage, System.Predicate<Vector2> contains, Vector2 center = default,
                float radius = 0, Transform source = null)
            {
                var party = Active;
                if (!party || damage <= 0 || !InlandCombat.CanAct) return;
                var game = HarborGame.Instance;
                var p = game.Progress;
                foreach (var actor in party.actors)
                {
                    int bit = 1 << actor.id;
                    if ((hitMask & bit) != 0 || !p.FightingFit(actor.id)) continue;
                    Vector2 at = actor.rb.position + Vector2.up * BodyRadius;
                    if (contains != null ? !contains(at) : (at - center).sqrMagnitude > radius * radius) continue;
                    if (source && !InlandCombat.LineOfSight(source.position, at, source)) continue;
                    hitMask |= bit;
                    party.ApplyDamage(actor, damage);
                }
            }
        }
    }
}
