using UnityEngine;

namespace Cinderport
{
    // Scene controllers choose their attacks. This bridge owns their shared
    // telegraphs, readout and rewards.
    [DisallowMultipleComponent]
    public sealed class InlandBoss : MonoBehaviour, IBossEncounter
    {
        int bossId = -1;
        bool defeated;
        EnemyHealth health;
        BossShrink grape;
        SpiderBossAI spider;
        SlimeKingAI king;
        CrystalKnightAI knight;
        float hintUntil;
        InlandStrike mark;
        float impactAt, recoveryUntil;
        Vector2 watchedPoint;
        float stationaryTime, nextPunish;
        bool secondLanding, wasRecovering;
        InlandBossShow show;
        internal BossGuard Guard { get; private set; }
        internal bool Committed => king && Time.time < recoveryUntil;
        internal bool Recovering => !secondLanding && Time.time >= impactAt && Time.time < recoveryUntil;
        internal bool PausedAfterLeap => spider && Time.time < recoveryUntil;

        internal void OpenAfterAttack(float seconds)
        {
            if (defeated || king || grape || knight) return;
            if (show) show.Recover(seconds);
            recoveryUntil = Mathf.Max(Time.time, impactAt) + seconds;
            stationaryTime = 0;
        }

        internal static Color ThemeMain(int id) => id switch
        {
            0 => new Color(.25f, .95f, .85f),
            1 => new Color(.68f, .48f, 1),
            2 => new Color(.32f, .58f, 1),
            3 => new Color(1, .36f, .76f),
            _ => new Color(.58f, 1, .26f)
        };

        internal void Begin(int id)
        {
            bossId = id;
            health = GetComponent<EnemyHealth>();
            grape = GetComponent<BossShrink>();
            spider = GetComponent<SpiderBossAI>();
            king = GetComponent<SlimeKingAI>();
            knight = GetComponent<CrystalKnightAI>();
            show = InlandBossShow.Attach(this, id);
            // Briar uses a survival timer measured in volleys rather than HP.
            if (health && !grape)
            {
                Guard = new BossGuard();
                int solo = id switch { 0 => 96, 1 => 108, 2 => 156, 4 => 136, _ => health.StartingHealth };
                health.ScaleHealth(HarborGame.Instance ? HarborGame.Instance.Progress.BossHealth(solo) : solo);
            }
            hintUntil = Time.time + 5;
            if (HarborGame.Instance) HarborGame.Instance.ActiveInlandBoss = this;
        }

        internal int EncounterId => HarborAftermath.ForInlandBoss(bossId);
        public string Title => HarborMarket.InlandBosses[bossId].title;
        public int Health => defeated ? 0 : grape ? grape.VolleysLeft : health ? Mathf.Max(0, health.CurrentHealth) : 0;
        public int MaxHealth => grape ? grape.TotalVolleys : health ? Mathf.Max(1, health.StartingHealth) : 1;
        public bool IsDefeated => defeated;
        // The king deals damage on impact only, including when the player
        // steps into melee reach during the recovery.
        internal bool SuppressContact => defeated || Health == 0 || king || Recovering || (knight && knight.IsResting);

        internal void MarkAttack()
        {
            if (!defeated && show) show.Attack();
            if (!isActiveAndEnabled || defeated || mark || !InlandCombat.CanAct ||
                !InlandCombat.TryGetPlayerPoint(out Vector2 point)) return;
            bool late = Health * 2 <= MaxHealth;
            if (king)
            {
                float windup = late ? .72f : .9f;
                mark = InlandStrike.Circle(InlandCombat.FxRoot, null, point, late ? 1.75f : 1.45f,
                    windup, late ? 3 : 2, ThemeMain(0));
                if (show) show.Telegraph(mark, windup);
                impactAt = Time.time + windup;
                recoveryUntil = impactAt + 1.55f;
                secondLanding = late;
            }
            else if (late && bossId == 1)
            {
                impactAt = Time.time + 1.05f;
                // Cut across the player's path. Moving towards the ghost clears the lane.
                Vector2 across = Vector2.Perpendicular(point - (Vector2)transform.position).normalized;
                mark = InlandStrike.Line(InlandCombat.FxRoot, null, point - across * 4,
                    Mathf.Atan2(across.y, across.x) * Mathf.Rad2Deg, 8, 1.4f, 1.05f, 2, ThemeMain(1));
                if (show) show.Telegraph(mark, 1.05f);
            }
            else if (late && knight)
            {
                mark = InlandStrike.Circle(InlandCombat.FxRoot, null, point, 1.55f,
                    1.25f, 3, ThemeMain(2), falling:true);
                if (show) show.Telegraph(mark, 1.25f);
            }
            if (mark) InlandCombat.Play("blip", .4f);
        }

        void Update()
        {
            if(!defeated && bossId>=0 && Health>0 && Health*5<=MaxHealth && !mark)
                LastStand.TryBegin(this,Health,MaxHealth,bossId,ThemeMain(bossId));
            if (defeated || grape || !health || Health<=0 || !InlandCombat.CanAct ||
                !InlandCombat.TryGetPlayerPoint(out Vector2 point)) return;
            bool resting = knight ? knight.IsResting : Recovering;
            if (resting && !wasRecovering && Guard != null)
            {
                float window = Guard.Recovery(this, Mathf.Max(0, recoveryUntil - Time.time));
                if (!knight) recoveryUntil = Time.time + window;
            }
            if (!resting && wasRecovering) Guard?.Close();
            wasRecovering = resting;
            if (king)
            {
                // Give the first ring time to resolve, then lock the second on a fresh position.
                if (!secondLanding || Time.time < impactAt+.22f || mark) return;
                secondLanding=false;
                mark=InlandStrike.Circle(InlandCombat.FxRoot,null,point,1.6f,.9f,3,ThemeMain(0));
                if (show) show.Telegraph(mark,.9f);
                impactAt=Time.time+.9f;
                recoveryUntil=impactAt+1.75f;
                InlandCombat.Play("blip",.5f);
                return;
            }

            // Only pressure a stationary player after combat begins. The warning never homes.
            if (Health==MaxHealth || mark || Recovering || Time.time<nextPunish || (knight && knight.IsResting) ||
                (point-(Vector2)transform.position).sqrMagnitude>121 || (point-watchedPoint).sqrMagnitude>1.44f)
            {
                watchedPoint=point;
                stationaryTime=0;
                return;
            }
            stationaryTime+=Time.deltaTime;
            bool late=Health*2<=MaxHealth;
            if (stationaryTime<(late?1.65f:2.3f)) return;
            if (bossId==1)
            {
                Vector2 lane=Vector2.Perpendicular(point-(Vector2)transform.position).normalized;
                if (lane==Vector2.zero) lane=Vector2.right;
                mark=InlandStrike.Line(InlandCombat.FxRoot,null,point-lane*4,
                    Mathf.Atan2(lane.y,lane.x)*Mathf.Rad2Deg,8,1.5f,1f,late?3:2,ThemeMain(1));
            }
            else
                mark=InlandStrike.Circle(InlandCombat.FxRoot,null,point,spider?1.85f:1.6f,
                    1.05f,late?3:2,ThemeMain(bossId),falling:knight);
            InlandCombat.Play("blip",.45f);
            if (show) show.Telegraph(mark,bossId==1 ? 1f : 1.05f);
            impactAt=Time.time+(bossId==1 ? 1f : 1.05f);
            nextPunish=Time.time+4;
            stationaryTime=0;
        }

        public string Status
        {
            get
            {
                if (grape)
                {
                    if (grape.Finishing) return "Spell fading";
                    if (grape.IsChanneling) return "Channeling   /   "+Health+" volleys left";
                    if (grape.IsExposed) return "Exposed   /   "+Health+" volleys left";
                    return Health + " volleys left";
                }
                if (spider && spider.phaseTwo) return "Phase 2  /  " + Health + " HP";
                return Health + " / " + MaxHealth + " HP";
            }
        }

        public string Hint
        {
            get
            {
                if (defeated || !HarborSettings.ShowHints) return string.Empty;
                if (secondLanding) return "[ "+HarborSettings.MoveHint+" ]   Two impacts! Keep moving.";
                if (Committed) return Time.time < impactAt ? "[ "+HarborSettings.MoveHint+" ]   Leave the impact ring." :
                    "[ "+HarborSettings.AttackHint+" ]   Strike while the king recovers!";
                if (mark && !king) return "[ "+HarborSettings.MoveHint+" ]   "+(spider ? "Leave the venom ring." : knight ?
                    "Move clear of the falling crystal." : "Step out of the ghost lane.");
                if (Recovering) return "[ "+HarborSettings.AttackHint+" ]   "+(spider ?
                    "The spider landed! Strike now." : "The ghost is resting. Strike now.");
                if (grape)
                {
                    if (grape.IsChanneling) return "[ "+HarborSettings.AttackHint+" ]   Break the glowing bud to stop the spell.";
                    if (grape.IsExposed) return "[ "+HarborSettings.AttackHint+" ]   Finish the exposed core!";
                    return "[ "+HarborSettings.MoveHint+" ]   Move out of the fruit shadows.";
                }
                if (knight && knight.enabled && knight.IsResting) return "[ "+HarborSettings.AttackHint+" ]   Knight resting! Attack now.";
                if (Time.time >= hintUntil) return string.Empty;
                if (king) return "[ "+HarborSettings.MoveHint+" ]   Move when the king vanishes.";
                if (spider) return "[ "+HarborSettings.RollHint+" ]   Roll away from the leap.";
                return "[ "+HarborSettings.RollHint+" ]   "+(bossId == 1 ? "Roll through the sweep." : "Dodge the returning sweep.");
            }
        }

        // Respect the original pool and the survival fight's immunity.
        public int FilterDamage(int rawDamage) => defeated || grape || !health ? 0 :
            Mathf.Clamp(rawDamage, 0, HarborProgress.BossHitLimit(MaxHealth));

        public void OnBossDefeated()
        {
            if (defeated || bossId < 0) return;
            defeated = true;
            if (show) show.Cancel();
            LastStand.Cancel(this);
            var game = HarborGame.Instance;
            if (game && InlandCombat.PlayerAlive) game.RecordInlandVictory(bossId);
            var fx = InlandCombat.FxRoot;
            var tint = ThemeMain(bossId);
            BossArt.Burst(fx, transform.position, tint, Color.white, 26, 2, 5, .05f, .14f, .65f, order:12);
            InlandFade.Create(fx, BossArt.Ring, transform.position, Vector3.one * .5f, Vector3.one * 6,
                tint, .87f, .57f, BossArt.FxOrder + 2);
            InlandCombat.Play("chime", .45f);
            InlandCombat.Shake();
            Detach();
        }

        void OnEnable()
        {
            if (bossId >= 0 && !defeated && HarborGame.Instance) HarborGame.Instance.ActiveInlandBoss = this;
        }

        void OnDisable() => Detach();

        void Detach()
        {
            if (show) show.Cancel();
            LastStand.Cancel(this);
            if (mark)
            {
                mark.gameObject.SetActive(false);
                Destroy(mark.gameObject);
            }
            recoveryUntil = impactAt = 0;
            Guard?.Close();
            wasRecovering=false;
            secondLanding=false;
            stationaryTime=0;
            var game = HarborGame.Instance;
            if (game && ReferenceEquals(game.ActiveInlandBoss, this)) game.ActiveInlandBoss = null;
        }
    }
}
