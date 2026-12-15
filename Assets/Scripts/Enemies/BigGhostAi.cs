using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BigGhostAi : MonoBehaviour, IEnemy
{
    [Header("Boss 攻击配置")]
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float projectileSpeed = 5f;

    [Header("召唤配置")]
    [SerializeField] private GameObject minionPrefab;
    [SerializeField] private Transform[] summonPoints;
    [SerializeField] private int summonCount = 2;
    [SerializeField] private float summonRadius = 1.5f;

    [Header("可选：用同一物体上的 Shooter 弹幕代替单发")]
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

    // EnemyAI 会调用这个方法
    public void Attack()
    {
        if (!isActiveAndEnabled || (health && health.Defeated)) return;
        if (PlayerHealth.Instance && PlayerHealth.Instance.isDead) return;
        // 50% 概率发射子弹，50% 概率召唤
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
