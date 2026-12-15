using UnityEngine;

namespace Cinderport
{
    // A readout and reward bridge only. All movement, timing, projectiles,
    // summons and phase changes belong to the original scene components.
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
            // Briar uses a survival timer measured in volleys rather than HP.
            if (health && !grape)
                health.ScaleHealth(id switch { 0 => 96, 1 => 88, 2 => 132, 4 => 112, _ => health.StartingHealth });
            hintUntil = Time.time + 5;
            if (HarborGame.Instance) HarborGame.Instance.ActiveInlandBoss = this;
        }

        public string Title => HarborMarket.InlandBosses[bossId].title;
        public int Health => defeated ? 0 : grape ? grape.VolleysLeft : health ? Mathf.Max(0, health.CurrentHealth) : 0;
        public int MaxHealth => grape ? grape.TotalVolleys : health ? Mathf.Max(1, health.StartingHealth) : 1;
        public bool IsDefeated => defeated;
        internal bool SuppressContact => defeated || Health == 0;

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
                if (grape)
                {
                    if (grape.IsChanneling) return "[ "+HarborSettings.AttackHint+" ]   Break the glowing bud to stop the spell.";
                    if (grape.IsExposed) return "[ "+HarborSettings.AttackHint+" ]   Strike the exposed core!";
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
            Mathf.Clamp(rawDamage, 0, Mathf.CeilToInt(MaxHealth * .16f));

        public void OnBossDefeated()
        {
            if (defeated || bossId < 0) return;
            defeated = true;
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
            var game = HarborGame.Instance;
            if (game && ReferenceEquals(game.ActiveInlandBoss, this)) game.ActiveInlandBoss = null;
        }
    }
}
