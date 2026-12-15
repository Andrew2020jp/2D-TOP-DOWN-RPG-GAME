using UnityEngine;

public class Sword : MonoBehaviour, IWeapon
{
    [SerializeField] private GameObject slashAnimPrefab;
    [SerializeField] private Transform slashAnimSpawnPoint;
    [SerializeField] private float swordAttackCD = .5f;
    [SerializeField] private WeaponInfo weaponInfo;

    private Transform weaponCollider;
    private Animator myAnimator;
    public WeaponAudioController audioController;

    private GameObject slashAnim;

    private void Awake()
    {
        myAnimator = GetComponent<Animator>();
    }

    private void Start()
    {
        weaponCollider = PlayerController.Instance.GetWeaponCollider();
        slashAnimSpawnPoint = GameObject.Find("SlashSpawnPoint").transform;
    }

    private void OnDisable()
    {
        if (slashAnim) Destroy(slashAnim);
    }

    public WeaponInfo GetWeaponInfo()
    {
        return weaponInfo;
    }

    public void Attack()
    {
        myAnimator.SetTrigger("Attack");
        // Even at high Focus, a new cut starts a fresh hit window.
        weaponCollider.gameObject.SetActive(false);
        weaponCollider.gameObject.SetActive(true);
        slashAnim = Instantiate(slashAnimPrefab, slashAnimSpawnPoint.position, transform.parent.rotation, transform.parent);
        bool finishing = ActiveWeapon.Instance && (ActiveWeapon.Instance.HeavyStrike || ActiveWeapon.Instance.SwordComboStep == 3);
        if (finishing)
        {
            slashAnim.transform.localScale *= 1.2f;
            if (slashAnim.TryGetComponent<SpriteRenderer>(out var arc))
                arc.color = new Color(1f, .82f, .45f);
        }
        if (audioController != null)
        {
            audioController.PlayAttackSound();
        }
    }

    public void DoneAttackingAnimEvent()
    {
        weaponCollider.gameObject.SetActive(false);
    }


    public void SwingUpFlipAnimEvent()
    {
        if (slashAnim) slashAnim.transform.localRotation = Quaternion.Euler(180, 0, 0);
    }

    public void SwingDownFlipAnimEvent()
    {
        if (slashAnim) slashAnim.transform.localRotation = Quaternion.identity;
    }
}
