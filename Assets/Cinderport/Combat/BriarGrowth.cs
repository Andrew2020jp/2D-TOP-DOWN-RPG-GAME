using UnityEngine;

namespace Cinderport
{
    // This temporary summon uses the normal weapon hit path without awarding kill loot or XP.
    public sealed class BriarGrowth : MonoBehaviour, IBossEncounter
    {
        BossShrink sovereign;
        SpriteRenderer rune;
        CircleCollider2D hitbox;
        float opensAt;
        bool exposed, spent;
        public string Title => exposed ? "Exposed core" : "Briar bud";
        public string Hint => string.Empty;
        public string Status => Title;
        public int Health => spent ? 0 : 1;
        public int MaxHealth => 1;
        public bool IsDefeated => spent;

        internal static BriarGrowth Create(BossShrink owner, Vector2 at, bool expose)
        {
            var body = new GameObject(expose ? "Briar counter core" : "Briar spell bud");
            body.transform.SetParent(InlandCombat.FxRoot, false);
            body.transform.position = at;
            var growth = body.AddComponent<BriarGrowth>();
            growth.sovereign = owner;
            growth.exposed = expose;
            growth.hitbox = body.AddComponent<CircleCollider2D>();
            growth.hitbox.radius = .46f;
            growth.hitbox.isTrigger = true;
            // Let the current swing finish before the new target can be hit.
            growth.opensAt = Time.time + (expose ? .33f : 0f);
            growth.hitbox.enabled = !expose;
            body.AddComponent<EnemyHealth>().ScaleHealth(1);

            var tint = expose ? new Color(.53f, 1f, .79f) : new Color(1f, .48f, .73f);
            growth.rune = BossArt.NewSprite(body.transform, "Spell limit", BossArt.Ring, tint, 1);
            var blossom = HarborArt.Place(body.transform, "Spell growth", HarborRebirthArt.CrystalVeinFull,
                Vector2.up * .16f, expose ? .91f : .78f, 6);
            blossom.color = tint;
            var glow = BossArt.NewSprite(body.transform, "Spell glow", BossArt.SoftDisc, InlandCombat.A(tint, .47f), 1);
            glow.transform.localScale = Vector3.one * 1.62f;
            return growth;
        }

        void Update()
        {
            if (!spent && !hitbox.enabled && Time.time >= opensAt) hitbox.enabled = true;
            float pulse = 1.12f + .16f * Mathf.Sin(Time.time * 7f);
            rune.transform.localScale = new Vector3(pulse, pulse * .68f, 1f);
        }

        public int FilterDamage(int rawDamage) => !spent && sovereign && hitbox.enabled && rawDamage > 0 ? 1 : 0;

        public void OnBossDefeated()
        {
            if (spent || !sovereign) return;
            spent = true;
            if (exposed) BossAccent.Finish(transform.position);
            else if (sovereign.VolleysLeft > 1) BossAccent.Break(transform.position);
            sovereign.BreakBriarGrowth(this, exposed);
        }
    }
}
