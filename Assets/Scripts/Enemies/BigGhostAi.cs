using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BigGhostAi : MonoBehaviour, IEnemy
{
    [Header("Boss attack / ボス攻撃 / Boss 攻击")]
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float projectileSpeed = 5f;

    [Header("Summons / 召喚 / 召唤")]
    [SerializeField] private GameObject minionPrefab;
    [SerializeField] private Transform[] summonPoints;
    [SerializeField] private int summonCount = 2;
    [SerializeField] private float summonRadius = 1.5f;

    [Header("Shooter fan (optional) / 扇状弾 / 可选扇形弹幕")]
    // Big Ghost's prefab already has a Shooter fan (EnemyAI.enemyType). Assign it here when
    // this script becomes enemyType, so the shoot half keeps that authored spread.
    [SerializeField] private Shooter burstShooter;

    private EnemyHealth health;
    private readonly List<GameObject> court = new List<GameObject>();
    private bool firstSweep = true;

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
    }

    // Called by EnemyAI / EnemyAI から呼び出す / 由 EnemyAI 调用
    public void Attack()
    {
        if (!isActiveAndEnabled || (health && health.Defeated)) return;
        if (PlayerHealth.Instance && PlayerHealth.Instance.isDead) return;
        // After the opener, summon half the time if space permits.
        // 初撃の後は空きがあれば半分の確率で召喚する。
        // 首次出招后，召唤数未满时有一半概率召唤。
        court.RemoveAll(minion => !minion);
        if (firstSweep || !minionPrefab || court.Count >= summonCount * 2 || Random.value > 0.5f)
        {
            firstSweep = false;
            Shoot();
        }
        else
        {
            SummonMinions();
            if (TryGetComponent<Cinderport.InlandBoss>(out var encounter))
            {
                encounter.MarkAttack();
                encounter.OpenAfterAttack(1.45f);
            }
        }
    }

    private void Shoot()
    {
        if (burstShooter != null && burstShooter.isActiveAndEnabled)
        {
            burstShooter.Attack();
            return;
        }
        if (projectilePrefab == null || PlayerController.Instance == null) return;

        Transform from = firePoint != null ? firePoint : transform;
        Vector2 dir = (PlayerController.Instance.transform.position - from.position).normalized;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        GameObject proj = Instantiate(projectilePrefab, from.position, Quaternion.AngleAxis(angle, Vector3.forward));
        if (TryGetComponent<Cinderport.InlandBoss>(out var encounter)) encounter.OpenAfterAttack(1.25f);
        // The game's Projectile script flies along its own right axis; only plain bodies need a push.
        if (proj.GetComponent<Projectile>() == null)
        {
            Rigidbody2D rb = proj.GetComponent<Rigidbody2D>();
            if (rb != null) rb.velocity = dir * projectileSpeed;
        }
    }

    private void SummonMinions()
    {
        if (minionPrefab == null) return;

        for (int i = 0; i < summonCount && court.Count < summonCount * 2; i++)
        {
            Transform point = summonPoints != null && summonPoints.Length > 0
                ? summonPoints[Random.Range(0, summonPoints.Length)] : null;
            // Without authored points (or with a deleted one) summon in a ring around the ghost.
            Vector2 at = point != null ? (Vector2)point.position
                : (Vector2)transform.position + Random.insideUnitCircle.normalized * summonRadius;
            if (point == null)
            {
                for (int n = 0; n < 8 && !Cinderport.InlandCombat.Clear(at, .34f, transform); n++)
                    at = (Vector2)transform.position + Random.insideUnitCircle.normalized * summonRadius;
                if (!Cinderport.InlandCombat.Clear(at, .34f, transform)) continue;
            }
            court.Add(Instantiate(minionPrefab, at, Quaternion.identity));
        }
    }
}
