using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Skeleton : Enemy
{
    [Header("Skeleton Stats")]
    [SerializeField] private float skeletonHealth = 3f;
    [SerializeField] private float skeletonDamage = 1f;
    [SerializeField] private float detectionRange = 6f;
    [SerializeField] private float attackRange = 1.5f;
    [SerializeField] private float walkSpeed = 2f;
    [SerializeField] private float attackCooldown = 2f;
    [SerializeField] private float attackWindupTime = 0.5f;

    [Header("Recoil")]
    [SerializeField] private float skeletonRecoilLength = 0.5f;
    [SerializeField] private float skeletonRecoilFactor = 2f;

    [Header("Death Settings")]
    [SerializeField] private float deathDuration = 2f;

    private enum SkeletonState { Idle, Chasing, Attacking, Dead }
    private SkeletonState currentState = SkeletonState.Idle;
    private float lastAttackTime;
    private bool isAttacking = false;
    private bool facingRight = true;

    private Animator animator;

    protected override void Start()
    {
        health = skeletonHealth;
        damage = skeletonDamage;
        recoilLength = skeletonRecoilLength;
        recoilFactor = skeletonRecoilFactor;

        canDamageOnCollision = false;

        base.Start();

        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        player = PlayerController.Instance;
        gameObject.tag = "Enemy";
    }

    protected override void Update()
    {
        base.Update();

        if (health <= 0)
        {
            return;
        }

        HandleRecoil();
        HandleState();
        UpdateAnimations();
    }

    protected override void HandleDeath()
    {
        if (currentState == SkeletonState.Dead) return;

        currentState = SkeletonState.Dead;

        rb.velocity = new Vector2(0, rb.velocity.y);
        isAttacking = false;

        StopAllCoroutines();

        if (animator != null)
        {
            animator.SetTrigger("Death");
        }

        Collider2D skeletonCollider = GetComponent<Collider2D>();
        Collider2D playerCollider = PlayerController.Instance?.GetComponent<Collider2D>();

        if (skeletonCollider != null && playerCollider != null)
        {
            Physics2D.IgnoreCollision(skeletonCollider, playerCollider, true);
        }

        StartCoroutine(DeathSequence());
    }

    private IEnumerator DeathSequence()
    {
        float elapsed = 0f;

        while (elapsed < deathDuration)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (gameObject != null)
        {
            Destroy(gameObject);
        }
    }

    private void HandleRecoil()
    {
        if (isRecoiling)
        {
            recoilTimer += Time.deltaTime;
            if (recoilTimer >= recoilLength)
            {
                isRecoiling = false;
                recoilTimer = 0;
            }
        }
    }

    private void HandleState()
    {
        if (ShouldIgnorePlayer())
        {
            currentState = SkeletonState.Idle;
            rb.velocity = new Vector2(0, rb.velocity.y);
            return;
        }

        float distanceToPlayer = Vector2.Distance(transform.position, player.transform.position);

        switch (currentState)
        {
            case SkeletonState.Idle:
                rb.velocity = new Vector2(0, rb.velocity.y);
                if (distanceToPlayer <= detectionRange)
                    currentState = SkeletonState.Chasing;
                break;

            case SkeletonState.Chasing:
                if (distanceToPlayer > detectionRange)
                {
                    currentState = SkeletonState.Idle;
                    rb.velocity = new Vector2(0, rb.velocity.y);
                }
                else if (distanceToPlayer <= attackRange && CanAttack())
                {
                    StartAttack();
                }
                else if (!isRecoiling)
                {
                    Vector2 direction = (player.transform.position - transform.position).normalized;
                    rb.velocity = new Vector2(direction.x * walkSpeed, rb.velocity.y);

                    bool shouldFaceRight = player.transform.position.x > transform.position.x;
                    if (shouldFaceRight != facingRight)
                        Flip();
                }
                break;

            case SkeletonState.Attacking:
                rb.velocity = new Vector2(0, rb.velocity.y);
                break;
        }
    }

    private bool CanAttack()
    {
        return Time.time >= lastAttackTime + attackCooldown && !isAttacking && !isRecoiling;
    }

    private void StartAttack()
    {
        currentState = SkeletonState.Attacking;
        isAttacking = true;
        lastAttackTime = Time.time;

        if (animator != null)
            animator.SetTrigger("Attack");
    }

    private void Flip()
    {
        facingRight = !facingRight;
        Vector3 scale = transform.localScale;
        scale.x *= -1;
        transform.localScale = scale;
    }

    private void UpdateAnimations()
    {
        if (animator == null) return;

        animator.SetBool("IsWalking", currentState == SkeletonState.Chasing && !isRecoiling);
        animator.SetBool("IsIdle", currentState == SkeletonState.Idle);
    }

    protected override void OnCollisionStay2D(Collision2D collision)
    {
    }

    public override void EnemyHit(float _damageDone, Vector2 _hitDirection, float _hitForce)
    {
        health -= _damageDone;

        if (animator != null)
            animator.SetTrigger("TakeHit");

        if (!isRecoiling)
        {
            rb.AddForce(-_hitForce * recoilFactor * _hitDirection);
            isRecoiling = true;
            recoilTimer = 0;
        }

        if (isAttacking)
        {
            StopAllCoroutines();
            isAttacking = false;
            currentState = SkeletonState.Chasing;
        }
    }

    public void OnAttackHit()
    {
        if (!ShouldIgnorePlayer() && isAttacking)
        {
            float distanceToPlayer = Vector2.Distance(transform.position, player.transform.position);
            if (distanceToPlayer <= attackRange && !PlayerController.Instance.pState.invincible)
            {
                PlayerController.Instance.TakeDamage(damage);
                PlayerController.Instance.HitStopTime(0.1f, 5, 0.2f);

                Debug.Log("[Skeleton] Animation event damage dealt!");
            }
        }
    }

    public void OnAttackComplete()
    {
        isAttacking = false;
        currentState = SkeletonState.Chasing;

        Debug.Log("[Skeleton] Attack animation completed");
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        if (isAttacking)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(transform.position, Vector3.one * 0.5f);
        }
    }
}