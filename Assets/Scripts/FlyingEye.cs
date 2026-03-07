using System.Collections;
using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class FlyingEye : Enemy
{
    [Header("Flying Eye Stats")]
    [SerializeField] private float eyeHealth = 2f;
    [SerializeField] private float eyeDamage = 1f;
    [SerializeField] private float detectionRange = 10f;

    [Header("Flight Settings")]
    [SerializeField] private float hoverSpeed = 3f;
    [SerializeField] private float flightHeight = 3f;
    [SerializeField] private float followDistance = 2f;

    [Header("Dash Settings")]
    [SerializeField] private float dashSpeed = 15f;
    [SerializeField] private float dashRange = 6f;
    [SerializeField] private float dashCooldown = 2f;
    [SerializeField] private float recoveryTime = 1f;

    [Header("Layer Detection")]
    [SerializeField] private LayerMask groundLayer = 4;

    [Header("Recoil")]
    [SerializeField] private float eyeRecoilLength = 0.5f;
    [SerializeField] private float eyeRecoilFactor = 2f;

    [Header("Death Settings")]
    [SerializeField] private float deathDuration = 2.5f;

    [Header("Debug")]
    [SerializeField] private bool showDebugGizmos = true;

    private enum FlyingEyeState { Idle, Following, Dashing, Recovering, Dead }
    private FlyingEyeState currentState = FlyingEyeState.Idle;

    private Vector2 dashTarget;
    private Vector2 dashDirection;
    private float lastDashTime = -999f;
    private bool facingRight = true;

    private float recoveryTimer;

    private Animator animator;

    protected override void Start()
    {
        health = eyeHealth;
        damage = eyeDamage;
        recoilLength = eyeRecoilLength;
        recoilFactor = eyeRecoilFactor;

        base.Start();

        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        player = PlayerController.Instance;
        gameObject.tag = "Enemy";

        rb.gravityScale = 0;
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
        if (currentState == FlyingEyeState.Dead) return;

        currentState = FlyingEyeState.Dead;

        if (animator != null)
        {
            animator.SetTrigger("Death");
        }

        rb.gravityScale = 5f;

        Collider2D eyeCollider = GetComponent<Collider2D>();
        Collider2D playerCollider = PlayerController.Instance?.GetComponent<Collider2D>();

        if (eyeCollider != null && playerCollider != null)
        {
            Physics2D.IgnoreCollision(eyeCollider, playerCollider, true);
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
            currentState = FlyingEyeState.Idle;
            rb.velocity = Vector2.zero;
            return;
        }

        float distanceToPlayer = Vector2.Distance(transform.position, player.transform.position);

        switch (currentState)
        {
            case FlyingEyeState.Idle:
                HandleIdleState(distanceToPlayer);
                break;

            case FlyingEyeState.Following:
                HandleFollowingState(distanceToPlayer);
                break;

            case FlyingEyeState.Dashing:
                HandleDashingState();
                break;

            case FlyingEyeState.Recovering:
                HandleRecoveringState(distanceToPlayer);
                break;
        }
    }

    private void HandleIdleState(float distanceToPlayer)
    {
        MaintainFlightHeight();

        if (distanceToPlayer <= detectionRange && !isRecoiling)
        {
            currentState = FlyingEyeState.Following;
        }
    }

    private void HandleFollowingState(float distanceToPlayer)
    {
        if (distanceToPlayer > detectionRange)
        {
            currentState = FlyingEyeState.Idle;
            rb.velocity = Vector2.zero;
            return;
        }

        if (distanceToPlayer <= dashRange && CanDash())
        {
            StartDash();
            return;
        }

        FollowPlayer(distanceToPlayer);
    }

    private void HandleDashingState()
    {
        if (!isRecoiling)
        {
            rb.velocity = dashDirection * dashSpeed;
        }
    }

    private void HandleRecoveringState(float distanceToPlayer)
    {
        rb.velocity = Vector2.zero;
        MaintainFlightHeight();

        recoveryTimer -= Time.deltaTime;
        if (recoveryTimer <= 0)
        {
            if (distanceToPlayer <= detectionRange)
            {
                currentState = FlyingEyeState.Following;
            }
            else
            {
                currentState = FlyingEyeState.Idle;
            }
        }
    }

    private void FollowPlayer(float distanceToPlayer)
    {
        Vector2 playerPosition = player.transform.position;
        Vector2 targetPosition = playerPosition;

        if (distanceToPlayer < followDistance)
        {
            Vector2 awayDirection = ((Vector2)transform.position - playerPosition).normalized;
            targetPosition = playerPosition + awayDirection * followDistance;
        }

        targetPosition.y += flightHeight;

        Vector2 moveDirection = (targetPosition - (Vector2)transform.position).normalized;

        if (!isRecoiling)
        {
            rb.velocity = moveDirection * hoverSpeed;
        }

        if (moveDirection.x > 0 && !facingRight)
            Flip();
        else if (moveDirection.x < 0 && facingRight)
            Flip();
    }

    private void MaintainFlightHeight()
    {
        RaycastHit2D groundHit = Physics2D.Raycast(transform.position, Vector2.down, 20f, groundLayer);

        if (groundHit.collider != null)
        {
            float currentHeight = transform.position.y - groundHit.point.y;
            float targetY = groundHit.point.y + flightHeight;

            if (currentHeight < flightHeight - 0.5f)
            {
                rb.velocity = new Vector2(rb.velocity.x, 2f);
            }
            else if (currentHeight > flightHeight + 0.5f)
            {
                rb.velocity = new Vector2(rb.velocity.x, -2f);
            }
        }
    }

    private bool CanDash()
    {
        return Time.time >= lastDashTime + dashCooldown && !isRecoiling;
    }

    private void StartDash()
    {
        dashTarget = player.transform.position;
        dashDirection = (dashTarget - (Vector2)transform.position).normalized;

        lastDashTime = Time.time;
        currentState = FlyingEyeState.Dashing;

        if (dashDirection.x > 0 && !facingRight)
            Flip();
        else if (dashDirection.x < 0 && facingRight)
            Flip();

        if (animator != null)
            animator.SetTrigger("Attack");

        if (showDebugGizmos)
            Debug.Log($"Flying Eye dashing toward: {dashTarget}");
    }

    private void StartRecovery()
    {
        currentState = FlyingEyeState.Recovering;
        recoveryTimer = recoveryTime;
        rb.velocity = Vector2.zero;

        if (showDebugGizmos)
            Debug.Log("Flying Eye recovering from dash");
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

        animator.SetBool("IsIdle", currentState != FlyingEyeState.Dashing);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            if (currentState == FlyingEyeState.Dashing && !PlayerController.Instance.pState.invincible && !ShouldIgnorePlayer())
            {
                PlayerController.Instance.TakeDamage(damage);
                PlayerController.Instance.HitStopTime(0.1f, 5, 0.2f);

                if (showDebugGizmos)
                    Debug.Log("Flying Eye hit player with dash!");
            }

            StartRecovery();
        }
        else if (currentState == FlyingEyeState.Dashing)
        {
            StartRecovery();

            if (showDebugGizmos)
                Debug.Log("Flying Eye hit obstacle during dash");
        }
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

        if (currentState == FlyingEyeState.Dashing)
        {
            StartRecovery();
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!showDebugGizmos) return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, dashRange);

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, followDistance);

        Gizmos.color = Color.cyan;
        Gizmos.DrawRay(transform.position, Vector3.down * flightHeight);

        if (currentState == FlyingEyeState.Dashing)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(dashTarget, 0.5f);
            Gizmos.DrawRay(transform.position, dashDirection * 3f);
        }

#if UNITY_EDITOR
        if (Application.isPlaying)
        {
            Handles.Label(transform.position + Vector3.up * 2, $"State: {currentState}");
        }
#endif
    }
}