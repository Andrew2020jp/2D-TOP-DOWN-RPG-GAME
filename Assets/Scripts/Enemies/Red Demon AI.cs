using UnityEngine;

public class RedDemonAI : MonoBehaviour
{
    [Header("Combat / 戦闘 / 战斗")]
    public float moveSpeed = 3f;
    public float chaseRange = 8f;
    public float attackRange = 2f;
    public float attackCooldown = 1.5f;
    public int attackDamage = 20;

    [Header("References / 参照 / 引用")]
    public Transform target;
    private Animator animator;
    private Rigidbody2D rb;

    private float lastAttackTime;
    private string currentState;

    private void Start()
    {
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();

        // Find the player. / プレイヤーを探す。/ 自动寻找玩家。
        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                target = player.transform;
        }
    }

    private void FixedUpdate()
    {
        if (target == null) return;

        float distance = Vector2.Distance(transform.position, target.position);

        // In attack range / 攻撃範囲内 / 攻击范围内
        if (distance <= attackRange)
        {
            rb.velocity = Vector2.zero;

            // Attack interval / 攻撃間隔 / 攻击间隔
            if (Time.time >= lastAttackTime + attackCooldown)
            {
                Debug.Log("Red Demon attacks / 赤い悪魔が攻撃 / 红魔发起攻击");
                ChangeAnimationState("Attack");
                lastAttackTime = Time.time;
            }
            else
            {
                ChangeAnimationState("Idle");
            }
        }
        // In pursuit range / 追跡範囲内 / 追击范围内
        else if (distance <= chaseRange)
        {
            Vector2 direction = (target.position - transform.position).normalized;
            rb.velocity = direction * moveSpeed;

            // Turn to face the player. / プレイヤーの方を向く。/ 转向玩家。
            if (direction.x != 0)
            {
                Vector3 scale = transform.localScale;
                scale.x = Mathf.Sign(direction.x) * Mathf.Abs(scale.x);
                transform.localScale = scale;
            }

            ChangeAnimationState("Walk");
        }
        // Out of range, idle. / 範囲外で待機。/ 超出范围后待机。
        else
        {
            rb.velocity = Vector2.zero;
            ChangeAnimationState("Idle");
        }
    }

    // Change animation / アニメーション切替 / 切换动画
    void ChangeAnimationState(string newState)
    {
        if (animator == null) return;

        animator.ResetTrigger("Idle");
        animator.ResetTrigger("Walk");
        animator.ResetTrigger("Attack");

        animator.SetTrigger(newState);
    }

    // Called by the attack animation. / 攻撃アニメから呼び出す。/ 由攻击动画事件触发。
    public void DealDamage()
    {
        if (target != null && Vector2.Distance(transform.position, target.position) <= attackRange)
        {
            PlayerHealth playerHealth = target.GetComponent<PlayerHealth>();
            if (playerHealth != null)
            {
                // Use the boss as the hit source. / ボスを攻撃元に指定。/ 以 Boss 为伤害来源。
                playerHealth.TakeDamage(attackDamage, transform);
                Debug.Log($"Red Demon damage / 赤い悪魔のダメージ / 红魔伤害 {attackDamage}");
            }
        }
    }
}
