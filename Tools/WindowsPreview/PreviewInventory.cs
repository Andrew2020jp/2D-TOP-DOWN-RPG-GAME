using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Compatibility for the project's older Windows player whose scenes omit the
// fifth GoldGun slot. Builds the runtime WeaponInfo and hidden templates from
// local StreamingAssets art and the Bow's existing projectile template.
namespace Cinderport
{
    internal static class PreviewInventory
    {
        const int GoldSlotIndex = ActiveInventory.SlotCount - 1;
        const float GoldGunCooldown = 0.05f;
        const int GoldGunDamage = 1;
        const float GoldGunRange = 20f;
        const float GoldBulletSpeed = 40f;

        internal static void Complete(ActiveInventory inventory)
        {
            if (!inventory) return;
            var root = inventory.transform;
            if (root.childCount < GoldSlotIndex) return;

            GameObject arrowTemplate = null;
            Material weaponMaterial = null;
            int weaponSortingLayerId = 0;

            for (int i = 0; i < root.childCount; i++)
            {
                var existingSlot = root.GetChild(i).GetComponentInChildren<InventorySlot>(true);
                var existingInfo = existingSlot ? existingSlot.GetWeaponInfo() : null;
                var prefab = existingInfo ? existingInfo.weaponPrefab : null;
                if (!prefab) continue;

                if (prefab.GetComponent<GoldGun>() != null) return;
                if (i == GoldSlotIndex && prefab.GetComponent<IWeapon>() != null) return;

                if (!arrowTemplate && prefab.TryGetComponent(out Bow bow) && bow.ArrowTemplate)
                {
                    arrowTemplate = bow.ArrowTemplate;
                    if (prefab.TryGetComponent(out SpriteRenderer bowRenderer))
                    {
                        if (bowRenderer.sharedMaterial) weaponMaterial = bowRenderer.sharedMaterial;
                        weaponSortingLayerId = bowRenderer.sortingLayerID;
                    }
                }
                else if (!weaponMaterial && prefab.TryGetComponent(out SpriteRenderer renderer) && renderer.sharedMaterial)
                {
                    weaponMaterial = renderer.sharedMaterial;
                    weaponSortingLayerId = renderer.sortingLayerID;
                }
            }

            if (!arrowTemplate)
            {
                Debug.LogWarning("PreviewInventory: Could not find Bow arrow template for GoldGun.");
                return;
            }

            var gunSprite = LoadSprite("GoldGun");
            var bulletSprite = LoadSprite("GoldBullet");
            if (!gunSprite || !bulletSprite) return;

            if (!weaponMaterial)
            {
                if (arrowTemplate.TryGetComponent(out SpriteRenderer arrowRenderer) && arrowRenderer.sharedMaterial)
                    weaponMaterial = arrowRenderer.sharedMaterial;
                else
                    weaponMaterial = BossArt.SpriteMat;
            }

            Transform cell;
            if (root.childCount > GoldSlotIndex)
            {
                cell = root.GetChild(GoldSlotIndex);
            }
            else
            {
                var templateCell = root.GetChild(root.childCount - 1).gameObject;
                var clone = UnityEngine.Object.Instantiate(templateCell, root, false);
                clone.name = "Inventory (4)";
                cell = clone.transform;
            }

            var slot = cell.GetComponentInChildren<InventorySlot>(true);
            if (!slot) slot = cell.gameObject.AddComponent<InventorySlot>();

            var container = new GameObject("PreviewWeaponTemplates");
            container.SetActive(false);
            container.transform.SetParent(root.root, false);

            var bulletTemplate = BuildBulletTemplate(container.transform, arrowTemplate, bulletSprite, weaponMaterial);
            var info = ScriptableObject.CreateInstance<WeaponInfo>();
            info.name = "GoldGun";
            info.weaponCooldown = GoldGunCooldown;
            info.weaponDamage = GoldGunDamage;
            info.weaponRange = GoldGunRange;

            var gunTemplate = BuildGunTemplate(container.transform, info, bulletTemplate, gunSprite, weaponMaterial, weaponSortingLayerId);
            info.weaponPrefab = gunTemplate;

            var owner = inventory.GetComponent<OwnedResources>();
            if (!owner) owner = inventory.gameObject.AddComponent<OwnedResources>();
            owner.Track(info);
            owner.Track(container);

            cell.gameObject.SetActive(false);
            SetSlotIcon(cell, gunSprite);
            slot.Assign(info);
        }

        static Sprite LoadSprite(string name)
        {
            try
            {
                return HarborArt.Full(name);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("PreviewInventory: Could not load sprite " + name + ": " + ex.Message);
                return null;
            }
        }

        static GameObject BuildBulletTemplate(Transform container, GameObject arrowTemplate, Sprite bulletSprite, Material fallbackMaterial)
        {
            var bullet = UnityEngine.Object.Instantiate(arrowTemplate, container, false);
            bullet.name = "GoldBullet";
            bullet.SetActive(true);
            bullet.transform.localPosition = Vector3.zero;
            bullet.transform.localRotation = Quaternion.identity;
            bullet.transform.localScale = new Vector3(0.4f, 0.4f, 0.4f);

            var sr = bullet.GetComponent<SpriteRenderer>();
            if (!sr) sr = bullet.AddComponent<SpriteRenderer>();
            sr.enabled = true;
            sr.sprite = bulletSprite;
            sr.color = Color.white;
            sr.flipX = false;
            sr.flipY = false;
            sr.sortingOrder = 0;
            if (!sr.sharedMaterial && fallbackMaterial) sr.sharedMaterial = fallbackMaterial;

            var collider = bullet.GetComponent<CapsuleCollider2D>();
            if (collider)
            {
                collider.enabled = true;
                collider.isTrigger = true;
                collider.offset = Vector2.zero;
                collider.size = Vector2.one;
                collider.direction = CapsuleDirection2D.Vertical;
            }

            var rb = bullet.GetComponent<Rigidbody2D>();
            if (rb)
            {
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.simulated = true;
                rb.gravityScale = 0f;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            }

            var trail = bullet.GetComponent<TrailRenderer>();
            if (trail)
            {
                trail.enabled = true;
                trail.emitting = true;
                trail.time = 0.12f;
                trail.sortingOrder = -1;
                trail.widthMultiplier = 1f;
                trail.widthCurve = new AnimationCurve(
                    new Keyframe(0f, 0.03846065f),
                    new Keyframe(0.43639278f, 0f));
                trail.Clear();
            }

            var projectile = bullet.GetComponent<Projectile>();
            if (projectile)
            {
                projectile.enabled = true;
                projectile.UpdateMoveSpeed(GoldBulletSpeed);
                projectile.UpdateProjectileRange(GoldGunRange);
            }

            var damage = bullet.GetComponent<DamageSource>();
            if (!damage) damage = bullet.AddComponent<DamageSource>();
            damage.enabled = true;

            return bullet;
        }

        static GameObject BuildGunTemplate(Transform container, WeaponInfo info, GameObject bulletTemplate,
            Sprite gunSprite, Material material, int sortingLayerId)
        {
            var gun = new GameObject("GoldGun");
            gun.transform.SetParent(container, false);

            // Original GoldGun.png is 32x32 at 16 PPU (2 units tall); HarborArt.Full produces height 1.
            float scaleFactor = gunSprite.bounds.size.y > 0f ? 2f / gunSprite.bounds.size.y : 2f;
            // The legacy player lacks the native animator. Use its resting
            // pose from Assets/Animations/GoldGun/GoldGun0.anim.
            gun.transform.localPosition = new Vector3(.79f, .11f, -.02f);
            gun.transform.localRotation = Quaternion.Euler(0f, 0f, -42f);
            gun.transform.localScale = new Vector3(0.524264f * scaleFactor, 0.4906519f * scaleFactor, 1f);

            var sr = gun.AddComponent<SpriteRenderer>();
            sr.sprite = gunSprite;
            sr.color = Color.white;
            sr.sortingLayerID = sortingLayerId;
            sr.sortingOrder = 0;
            if (material) sr.sharedMaterial = material;

            var spawn = new GameObject("BulletSpawnPoint");
            spawn.transform.SetParent(gun.transform, false);
            spawn.transform.localPosition = new Vector3(1f / scaleFactor, 0.97f / scaleFactor, 0f);
            spawn.transform.localRotation = Quaternion.identity;
            spawn.transform.localScale = Vector3.one;

            var weapon = gun.AddComponent<GoldGun>();
            weapon.Configure(info, bulletTemplate, spawn.transform);
            return gun;
        }

        static void SetSlotIcon(Transform cell, Sprite icon)
        {
            var activeChild = cell.Find("Active");
            if (activeChild) activeChild.gameObject.SetActive(false);

            Image iconImage = null;
            var named = cell.Find("Image");
            if (named) iconImage = named.GetComponent<Image>();

            if (!iconImage)
            {
                foreach (var img in cell.GetComponentsInChildren<Image>(true))
                {
                    if (img.transform == cell || img.name == "Active") continue;
                    iconImage = img;
                    break;
                }
            }

            if (!iconImage)
            {
                var go = new GameObject("Image", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(cell, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(100f, 100f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                iconImage = go.GetComponent<Image>();
            }

            iconImage.gameObject.SetActive(true);
            iconImage.enabled = true;
            iconImage.sprite = icon;
            iconImage.color = Color.white;
        }

        sealed class OwnedResources : MonoBehaviour
        {
            readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();

            internal void Track(UnityEngine.Object asset)
            {
                if (asset) owned.Add(asset);
            }

            void OnDestroy()
            {
                for (int i = owned.Count - 1; i >= 0; i--)
                {
                    if (owned[i]) Destroy(owned[i]);
                }
                owned.Clear();
            }
        }
    }
}
