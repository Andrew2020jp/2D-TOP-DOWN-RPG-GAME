using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Knockback : MonoBehaviour
{
    public bool GettingKnockedBack { get; private set; }

    [SerializeField] private float knockBackTime = .2f;

    private Rigidbody2D rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    public void GetKnockedBack(Transform damageSource, float knockBackThrust)
    {
        ApplyImpulse((transform.position - damageSource.position).normalized, knockBackThrust);
    }

    internal void PushFrom(Vector2 origin, float thrust)
    {
        Vector2 direction = ((Vector2)transform.position - origin).normalized;
        if (direction == Vector2.zero || !rb) return;
        ApplyImpulse(direction, thrust);
    }

    private void ApplyImpulse(Vector2 direction, float thrust)
    {
        GettingKnockedBack = true;
        rb.AddForce(direction * thrust * rb.mass, ForceMode2D.Impulse);
        StartCoroutine(KnockRoutine());
    }

    private IEnumerator KnockRoutine()
    {
        yield return new WaitForSeconds(knockBackTime);
        rb.velocity = Vector2.zero;
        GettingKnockedBack = false;
    }
}
