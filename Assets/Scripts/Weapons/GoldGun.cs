using UnityEngine;

public class GoldGun : MonoBehaviour, IWeapon
{
    [SerializeField] private WeaponInfo weaponInfo;
    [SerializeField] private GameObject goldBullet;
    [SerializeField] private Transform bulletSpawnPoint;
    [SerializeField] private int goldCostPerShot = 1;

    public int Cost => goldCostPerShot;
    public bool CanAfford => EconomyManager.Instance && EconomyManager.Instance.CanSpendGold(Cost);

#if CINDERPORT_DESKTOP_PREVIEW
    internal void Configure(WeaponInfo info, GameObject projectile, Transform spawnPoint)
    {
        weaponInfo = info;
        goldBullet = projectile;
        bulletSpawnPoint = spawnPoint;
    }
#endif

    readonly int TRIGGER_HASH = Animator.StringToHash("Trigger");

    private Animator myAnimator;

    private void Awake()
    {
        myAnimator = GetComponent<Animator>();
    }

    public void Attack()
    {
        if (!CanAfford || !EconomyManager.Instance.SpendGold(Cost)) return;

        if (myAnimator && myAnimator.runtimeAnimatorController) myAnimator.SetTrigger(TRIGGER_HASH);

        GameObject newBullet = Instantiate(
            goldBullet,
            bulletSpawnPoint.position,
            ActiveWeapon.Instance.transform.rotation
        );

        newBullet
            .GetComponent<Projectile>()
            .UpdateProjectileRange(weaponInfo.weaponRange);
    }

    public WeaponInfo GetWeaponInfo()
    {
        return weaponInfo;
    }
}