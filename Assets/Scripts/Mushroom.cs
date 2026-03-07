using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Mushroom : Enemy
{
    [Header("Mushroom Stats")]
    [SerializeField] private float mushroomHealth = 2f;
    [SerializeField] private float mushroomDamage = 1f;
    [SerializeField] private float detectionRange = 8f;

    [Header("Charge Settings")]
    [SerializeField] private float chargeSpeed = 12f;
    [SerializeField] private float minChargeDistance = 0.5f;
    [SerializeField] private float maxChargeDistance = 8f;
    [SerializeField] private float stunDuration = 1.5f;

    [Header("Layer Detection")]
    [SerializeField] private LayerMask groundLayer = 4;

    [Header("Recoil")]
    [SerializeField] private float mushroomRecoilLength = 0.5f;
    [SerializeField] private float mushroomRecoilFactor = 2f;

    [Header("Death Settings")]
    [SerializeField] private float deathDuration = 2.5f;

    [Header("Debug")]
    [SerializeField] private bool showDebugGizmos = true;

    private enum MushroomState { Idle, Charging, Stunned, Dead }
    private MushroomState currentState = MushroomState.Idle;

    private Vector2 chargeDirection;
    private Vector2 chargeStartPosition;
    private float chargeDistanceTraveled;
    private bool facingRight = true;

    private float stunTimer;

    private Animator animator;

    protected override void Start()
    {
        health = mushroomHealth;
        damage = mushroomDamage;
        recoilLength = mushroomRecoilLength;
        recoilFactor = mushroomRecoilFactor;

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
        if (currentState == MushroomState.Dead) return;

        rb.velocity = new Vector2(0, rb.velocity.y);
        currentState = MushroomState.Dead;

        if (animator != null)
        {
            animator.SetTrigger("Death");
        }

        Collider2D mushroomCollider = GetComponent<Collider2D>();
        Collider2D playerCollider = PlayerController.Instance?.GetComponent<Collider2D>();

        if (mushroomCollider != null && playerCollider != null)
        {
            Physics2D.IgnoreCollision(mushroomCollider, playerCollider, true);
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
            currentState = MushroomState.Idle;
            rb.velocity = new Vector2(0, rb.velocity.y);
            return;
        }

        float distanceToPlayer = Vector2.Distance(transform.position, player.transform.position);

        switch (currentState)
        {
            case MushroomState.Idle:
                rb.velocity = new Vector2(0, rb.velocity.y);
                if (distanceToPlayer <= detectionRange && !isRecoiling)
                {
                    StartCharge();
                }
                break;

            case MushroomState.Charging:
                HandleChargingState();
                break;

            case MushroomState.Stunned:
                HandleStunnedState();
                break;
        }
    }

    private void HandleChargingState()
    {
        if (!isRecoiling)
        {
            rb.velocity = new Vector2(chargeDirection.x * chargeSpeed, rb.velocity.y);
        }

        chargeDistanceTraveled = Vector2.Distance(chargeStartPosition, transform.position);

        if (chargeDistanceTraveled >= maxChargeDistance)
        {
            GetStunned();
            if (showDebugGizmos)
                Debug.Log("Mushroom reached max charge distance!");
            return;
        }

        if (chargeDistanceTraveled >= minChargeDistance)
        {
            CheckForObstacles();
        }
    }

    private void HandleStunnedState()
    {
        rb.velocity = new Vector2(0, rb.velocity.y);

        stunTimer -= Time.deltaTime;
        if (stunTimer <= 0)
        {
            currentState = MushroomState.Idle;
        }
    }

    private void StartCharge()
    {
        Vector2 playerPosition = player.transform.position;
        chargeDirection = (playerPosition - (Vector2)transform.position).normalized;

        chargeStartPosition = transform.position;
        chargeDistanceTraveled = 0f;

        bool shouldFaceRight = chargeDirection.x > 0;
        if (shouldFaceRight != facingRight)
        {
            Flip();
        }

        currentState = MushroomState.Charging;

        if (showDebugGizmos)
            Debug.Log($"Mushroom starting charge toward: {playerPosition}");
    }

    private void CheckForObstacles()
    {
        RaycastHit2D hit = Physics2D.Raycast(transform.position, chargeDirection, 0.6f, groundLayer);

        if (hit.collider != null)
        {
            GetStunned();
            if (showDebugGizmos)
                Debug.Log("Mushroom hit obstacle: " + hit.collider.name);
        }
    }

    private void GetStunned()
    {
        currentState = MushroomState.Stunned;
        stunTimer = stunDuration;
        rb.velocity = new Vector2(0, rb.velocity.y);

        if (animator != null)
            animator.SetTrigger("Attack");

        if (showDebugGizmos)
            Debug.Log("Mushroom stunned!");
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

        animator.SetBool("IsIdle", currentState == MushroomState.Idle || currentState == MushroomState.Stunned);
        animator.SetBool("IsRunning", currentState == MushroomState.Charging && !isRecoiling);
    }

    protected override void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player") && !PlayerController.Instance.pState.invincible && !ShouldIgnorePlayer())
        {
            PlayerController.Instance.TakeDamage(damage);
            PlayerController.Instance.HitStopTime(0.1f, 5, 0.2f);

            if (currentState == MushroomState.Charging || currentState == MushroomState.Idle)
            {
                GetStunned();
            }

            if (showDebugGizmos)
                Debug.Log("Mushroom touching player - dealing damage!");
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

        if (currentState == MushroomState.Charging)
        {
            currentState = MushroomState.Idle;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!showDebugGizmos) return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        if (currentState == MushroomState.Charging)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(chargeStartPosition, minChargeDistance);

            Gizmos.color = new Color(1f, 0.5f, 0f);
            Gizmos.DrawWireSphere(chargeStartPosition, maxChargeDistance);

            Gizmos.color = Color.blue;
            Gizmos.DrawRay(transform.position, chargeDirection * 2f);
        }
    }
}