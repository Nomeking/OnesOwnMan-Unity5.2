using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Enemy : MonoBehaviour
{
    [SerializeField] protected float health;
    [SerializeField] protected float recoilLength;
    [SerializeField] protected float recoilFactor;
    [SerializeField] protected bool isRecoiling = false;

    [SerializeField] protected PlayerController player;
    [SerializeField] protected float speed;
    [SerializeField] protected float damage;
    [SerializeField] protected bool canDamageOnCollision = true;
    [SerializeField] protected float ignoreDeadPlayerDelay = 2f;
    protected bool isIgnoringPlayer = false;
    protected Coroutine ignorePlayerCoroutine;

    [Header("Collision Damage")]
    [SerializeField] protected float collisionDamageCooldown = 1f;
    protected float lastCollisionDamageTime = 0f;

    [Header("Debug")]
    [SerializeField] protected bool debugCollisionDamage = false;

    protected float recoilTimer;
    protected Rigidbody2D rb;

    protected virtual void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        FindPlayer();

        if (player != null)
        {
            player.onPlayerDeathCallback += OnPlayerDied;
        }
    }

    protected virtual void OnDestroy()
    {
        if (player != null)
        {
            player.onPlayerDeathCallback -= OnPlayerDied;
        }
    }

    protected virtual void Update()
    {
        if (player == null)
        {
            FindPlayer();
        }

        if (health <= 0)
        {
            HandleDeath();
            return;
        }

        if (isRecoiling)
        {
            if (recoilTimer < recoilLength)
            {
                recoilTimer += Time.deltaTime;
            }
            else
            {
                isRecoiling = false;
                recoilTimer = 0;
            }
        }
    }

    protected virtual void HandleDeath()
    {
        Destroy(gameObject);
    }

    protected void FindPlayer()
    {
        if (PlayerController.Instance != null)
        {
            player = PlayerController.Instance;
            return;
        }

        GameObject playerObject = GameObject.FindWithTag("Player");
        if (playerObject != null)
        {
            player = playerObject.GetComponent<PlayerController>();
            if (player != null)
            {
                return;
            }
        }

        player = FindObjectOfType<PlayerController>();
    }

    protected bool ShouldIgnorePlayer()
    {
        return isIgnoringPlayer || (player != null && player.IsDead) || player == null;
    }

    protected virtual void OnPlayerDied()
    {
        if (ignorePlayerCoroutine != null)
        {
            StopCoroutine(ignorePlayerCoroutine);
        }

        ignorePlayerCoroutine = StartCoroutine(IgnorePlayerTemporarily());
    }

    protected IEnumerator IgnorePlayerTemporarily()
    {
        isIgnoringPlayer = true;

        if (rb != null)
        {
            rb.velocity = new Vector2(0, rb.velocity.y);
        }

        yield return new WaitForSeconds(ignoreDeadPlayerDelay);

        if (player == null || !player.IsDead)
        {
            isIgnoringPlayer = false;
        }
    }

    public virtual void EnemyHit(float _damageDone, Vector2 _hitDirection, float _hitForce)
    {
        health -= _damageDone;
        if (!isRecoiling)
        {
            rb.AddForce(-_hitForce * recoilFactor * _hitDirection);
            isRecoiling = true;
        }
    }

    protected virtual void OnCollisionStay2D(Collision2D _other)
    {
        if (debugCollisionDamage)
            Debug.Log($"[Enemy] {gameObject.name} colliding with: {_other.gameObject.name}, Tag: {_other.gameObject.tag}");

        if (_other.gameObject.CompareTag("Player"))
        {
            PlayerController collidingPlayer = _other.gameObject.GetComponent<PlayerController>();

            if (collidingPlayer != null &&
                !collidingPlayer.pState.invincible &&
                canDamageOnCollision &&
                !ShouldIgnorePlayer() &&
                Time.time - lastCollisionDamageTime >= collisionDamageCooldown)
            {
                if (debugCollisionDamage)
                    Debug.Log($"[Enemy] {gameObject.name} dealing collision damage ({damage}) to player!");

                lastCollisionDamageTime = Time.time;
                Attack(collidingPlayer);
                collidingPlayer.HitStopTime(0.1f, 5, 0.2f);
            }
            else if (debugCollisionDamage)
            {
                Debug.Log($"[Enemy] {gameObject.name} collision damage blocked:");
                Debug.Log($"  Player null: {collidingPlayer == null}");
                Debug.Log($"  Invincible: {collidingPlayer?.pState.invincible}");
                Debug.Log($"  CanDamage: {canDamageOnCollision}");
                Debug.Log($"  ShouldIgnore: {ShouldIgnorePlayer()}");
                Debug.Log($"  Cooldown active: {Time.time - lastCollisionDamageTime < collisionDamageCooldown}");
            }
        }
    }

    protected virtual void Attack(PlayerController targetPlayer = null)
    {
        PlayerController playerToAttack = targetPlayer ?? player;

        if (ShouldIgnorePlayer() || playerToAttack == null) return;

        playerToAttack.TakeDamage(damage);
    }

    protected virtual void Attack()
    {
        Attack(null);
    }
}