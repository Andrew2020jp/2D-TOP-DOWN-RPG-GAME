using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Bow : MonoBehaviour, IWeapon
{
    [SerializeField] private WeaponInfo weaponInfo;
    [SerializeField] private GameObject arrowPrefab;
    [SerializeField] private Transform arrowSpawnPoint;
    public WeaponAudioController audioController;
#if CINDERPORT_DESKTOP_PREVIEW
    internal GameObject ArrowTemplate => arrowPrefab;
#endif

    readonly int FIRE_HASH = Animator.StringToHash("Fire");

    private Animator myAnimator;

    private void Awake()
    {
#if CINDERPORT_DESKTOP_PREVIEW
        // The legacy player's bow prefab has two enabled Bow components.
        // Keep the same first component that supplies the inventory template.
        if (GetComponent<Bow>() != this)
        {
            enabled = false;
            Destroy(this);
            return;
        }
#endif
        myAnimator = GetComponent<Animator>();
    }

    public void Attack()
    {
        myAnimator.SetTrigger(FIRE_HASH);
        GameObject newArrow = Instantiate(arrowPrefab, arrowSpawnPoint.position, ActiveWeapon.Instance.transform.rotation);
        newArrow.GetComponent<Projectile>().UpdateProjectileRange(weaponInfo.weaponRange);
        if (audioController != null)
        {
            audioController.PlayAttackSound();
        }
    }

    public WeaponInfo GetWeaponInfo()
    {
        return weaponInfo;
    }
}
