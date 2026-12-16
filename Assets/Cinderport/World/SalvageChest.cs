using UnityEngine;

namespace Cinderport
{
    // The lid can change size without moving the footprint or pushing the hero.
    internal sealed class SalvageChest : MonoBehaviour
    {
        int id;
        SpriteRenderer art;
        Vector3 closedSize;
        Sprite closedLid;
        BoxCollider2D footprint, hitArea;
        PolygonCollider2D solid;

        internal bool Opened => HarborGame.Instance.Progress.ChestOpened(id);
        internal Vector2 Centre => (Vector2)transform.position + footprint.offset;

        internal void Begin(int index)
        {
            id = index;
            if (!TryGetComponent(out footprint))
            {
                footprint = gameObject.AddComponent<BoxCollider2D>();
                footprint.offset = new Vector2(0, .33f);
                footprint.size = new Vector2(.94f, .62f);
            }
            var lid = transform.Find("Chest");
            art = lid ? lid.GetComponent<SpriteRenderer>() : null;
            if (!art) art = HarborArt.Place(transform, "Chest", HarborArt.Trail(8), Vector2.zero, .94f, 2);
            closedLid = art.sprite;
            closedSize = art.transform.localScale;
            // With the hero in front, share their sorting order and sit just
            // behind them, above the original ground tiles.
            art.transform.localPosition = Vector3.forward * .58f;
            // The closed chest blocks exactly where it is drawn. The box only
            // marks its centre now. A raised lid may cover the hero, who is
            // sorted against the chest, so the solid keeps its closed shape.
            footprint.enabled = false;
            solid = SpriteContour.Solid(art);
            solid.transform.SetParent(transform, true);
            hitArea = gameObject.AddComponent<BoxCollider2D>();
            hitArea.isTrigger = true;
            SetLid(Opened);
        }

        internal void Sort(float heroY)
        {
            int order = heroY < Centre.y ? 0 : 2;
            if (art.sortingOrder != order) art.sortingOrder = order;
        }

        void SetLid(bool open)
        {
            art.sprite = open ? HarborArt.Trail(9) : closedLid;
            art.transform.localScale = closedSize * (open ? 1.12f / .94f : 1);
            // Hits on the raised lid count too. Only the base blocks movement.
            var shape = art.sprite.bounds;
            hitArea.offset = Vector2.Scale(shape.center, art.transform.localScale);
            hitArea.size = Vector2.Scale(shape.size, art.transform.localScale);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            // Only the player's melee and ranged attacks carry DamageSource.
            // Enemy projectiles, pickups and walking against the box do nothing.
            if (other.TryGetComponent<DamageSource>(out _)) Open(true);
        }

        internal void Open(bool smash)
        {
            var game = HarborGame.Instance;
            // An attack already in flight can land on the first frame after resuming.
            if (!game || game.Busy || game.InMenu || Time.timeScale == 0 || !PlayerHealth.Instance || PlayerHealth.Instance.isDead ||
                !EconomyManager.Instance || !game.Progress.TryOpenChest(id, smash, out bool reward)) return;

            var parent = transform.parent;
            Vector2 at = Centre;
            if (smash)
            {
                // The shadow goes away with the chest. Clear the colliders now,
                // even if more than one hit arrives during this physics step.
                footprint.enabled = hitArea.enabled = solid.enabled = false;
                Destroy(gameObject);
                BossArt.Burst(parent, at, new Color(.56f,.24f,.09f), new Color(1,.72f,.32f),
                    16, 1, 3, .06f, .14f, .44f, 1, .28f, order: 5);
            }
            else SetLid(true);

            var sound = parent.GetComponent<AudioSource>();
            if (sound) sound.PlayOneShot(BossArt.Synth(smash ? "thud" : "chime"), .5f);
            if (reward)
            {
                // Only the first opening of the last missing chest can complete the set.
                bool complete=game.Progress.Salvaged==HarborProgress.ChestCount;
                if (complete) EconomyManager.Instance.AddGold(30);
                if (id>=6) game.Progress.AddDust(4);
                EconomyManager.Instance.AddGold(5);
                int xp = game.Growth.Earn(15);
                BossArt.Burst(parent, at + Vector2.up * .37f, Color.yellow, Color.white,
                    10, .7f, 2, .035f, .08f, .54f, order: 5);
                string gear = game.CollectEquipment();
                game.Notify((complete ? "Salvage complete! +30 bonus gold" : gear == null ? "Salvage" : "Unlocked " + gear) +
                    (id>=6 ? "   /   +4 Skill dust" : "")+"   /   +5 gold" + (xp > 0 ? "   /   +" + xp + " XP" : ""));
            }
            game.Save();
        }
    }
}
