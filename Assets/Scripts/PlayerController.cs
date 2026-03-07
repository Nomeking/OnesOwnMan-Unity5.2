using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UI;

public class PlayerController : MonoBehaviour
{
    [Header("Horizontal Movement Settings:")]
    [SerializeField] private float walkSpeed = 1;
    [Space(5)]

    [Header("Vertical Movement Settings:")]
    [SerializeField] private float jumpForce = 45;
    private float jumpBufferCounter = 0;
    [SerializeField] private float jumpBufferFrames;
    private float coyoteTimeCounter = 0;
    [SerializeField] private float coyoteTime;
    private int airJumpCounter = 0;
    [SerializeField] private int maxAirJumps;
    [Space(5)]

    [Header("Ground Check Settings:")]
    [SerializeField] private Transform groundCheckPoint;
    [SerializeField] private float groundCheckY = 0.2f;
    [SerializeField] private float groundCheckX = 0.5f;
    [SerializeField] private LayerMask whatIsGround;
    [Space(5)]

    [Header("Wall Jump Settings:")]
    [SerializeField] private Transform wallCheckPoint;
    [SerializeField] private float wallCheckDistance = 1.0f;
    [SerializeField] private LayerMask wallLayer = 4;
    [SerializeField] private float wallSlideSpeed = 0.7f;
    [SerializeField] private float wallStickiness = 2.0f;
    [SerializeField] private Vector2 wallJumpDirection = new Vector2(12f, 18f);
    [SerializeField] private float wallJumpCooldown = 0.05f;
    [SerializeField] private float wallJumpControlTime = 0.3f;
    [Space(5)]

    [Header("Dash Settings:")]
    [SerializeField] private float dashSpeed;
    [SerializeField] private float dashTime;
    [SerializeField] private float dashCooldown;
    [SerializeField] GameObject dashEffect;
    private bool canDash = true, dashed;
    [Space(5)]

    [Header("Attacking Settings:")]
    [SerializeField] private Transform SideAttackTransform, UpAttackTransform, DownAttackTransform;
    [SerializeField] private Vector2 SideAttackArea, UpAttackArea, DownAttackArea;
    [SerializeField] private LayerMask attackableLayer;
    [SerializeField] float damage;
    [SerializeField] GameObject slashEffect;
    [SerializeField] private float timeBetweenAttack;
    private float timeSinceAttack;
    bool restoreTime;
    float restoreTimeSpeed;
    [Space(5)]

    [Header("Recoil Settings:")]
    [SerializeField] int recoilXSteps = 5;
    [SerializeField] int recoilYSteps = 5;
    [SerializeField] float recoilXSpeed = 100;
    [SerializeField] float recoilYSpeed = 100;
    int stepsXRecoiled, stepsYRecoiled;
    [Space(5)]

    [Header("Health Settings:")]
    public int health;
    public int maxHealth;
    [SerializeField] GameObject bloodSpurt;
    [SerializeField] float hitFlashSpeed;
    public delegate void OnHpChangedDelegate();
    [HideInInspector] public OnHpChangedDelegate onHpChangedCallback;

    [Header("Death Settings")]
    [SerializeField] private bool isDead = false;
    [SerializeField] private float deathAnimationDuration = 2f;
    [SerializeField] private GameObject deathParticleEffect;
    [SerializeField] private Transform deathParticleSpawnPoint;
    public delegate void OnPlayerDeathDelegate();
    [HideInInspector] public OnPlayerDeathDelegate onPlayerDeathCallback;

    [Header("Mana Settings")]
    [SerializeField] UnityEngine.UI.Image manaStorage;
    [SerializeField] float mana;
    [SerializeField] float manaDrainSpeed;
    [SerializeField] float manaGain;
    [Space(5)]

    [Header("Spell Settings")]
    [SerializeField] float manaSpellCost = 0.3f;
    [SerializeField] float timeBetweenCast = 0.5f;
    [SerializeField] float spellDamage;
    [SerializeField] float downSpellForce;
    [SerializeField] GameObject sideSpellFireball;
    [SerializeField] GameObject upSpellExplosion;
    [SerializeField] GameObject downSpell;
    float timeSinceCast;
    float castOrHealTimer;
    [Space(5)]

    float healTimer;
    [SerializeField] float timeToHeal;
    [Space(5)]

    [HideInInspector] public PlayerStateList pState;
    Animator anim;
    private Rigidbody2D rb;
    private SpriteRenderer sr;

    private float xAxis, yAxis;
    bool attack = false;
    private float gravity;
    private bool canFlash = true;

    private bool isWallSliding = false;
    private bool canWallJump = true;
    private float wallJumpCooldownTimer = 0f;
    private float wallJumpControlTimer = 0f;
    private int wallDirection = 0;

    public static PlayerController Instance;

    public bool IsDead => isDead;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (currentScene != "ParallaxMenu" && currentScene != "MainMenu")
        {
            if (!PlayerSpawner.IsRespawning())
            {
                DontDestroyOnLoad(gameObject);
            }
        }
    }

    void Start()
    {
        pState = GetComponent<PlayerStateList>();
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        gravity = rb.gravityScale;

        Health = maxHealth;
        Mana = 1f;

        if (manaStorage == null)
        {
            var manaStorageObject = GameObject.Find("Mana");
            if (manaStorageObject != null)
            {
                manaStorage = manaStorageObject.GetComponent<UnityEngine.UI.Image>();
            }
        }

        if (manaStorage != null)
        {
            manaStorage.fillAmount = Mana;
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(SideAttackTransform.position, SideAttackArea);
        Gizmos.DrawWireCube(UpAttackTransform.position, UpAttackArea);
        Gizmos.DrawWireCube(DownAttackTransform.position, DownAttackArea);

        if (wallCheckPoint != null)
        {
            Vector3[] checkPoints = {
                wallCheckPoint.position + Vector3.up * 0.4f,
                wallCheckPoint.position + Vector3.up * 0.2f,
                wallCheckPoint.position,
                wallCheckPoint.position + Vector3.down * 0.2f,
                wallCheckPoint.position + Vector3.down * 0.4f
            };

            if (Application.isPlaying && isWallSliding)
                Gizmos.color = Color.green;
            else if (Application.isPlaying && WallCheck())
                Gizmos.color = Color.yellow;
            else
                Gizmos.color = Color.blue;

            foreach (Vector3 point in checkPoints)
            {
                Gizmos.DrawLine(point, point + Vector3.right * wallCheckDistance);
                Gizmos.DrawLine(point, point + Vector3.left * wallCheckDistance);
            }

            Gizmos.color = Color.white;
            foreach (Vector3 point in checkPoints)
            {
                Gizmos.DrawWireSphere(point, 0.05f);
            }
        }
    }

    void Update()
    {
        if (pState.cutscene || isDead) return;

        GetInputs();
        UpdateJumpVariables();
        UpdateWallJumpTimers();

        if (pState.dashing) return;
        RestoreTimeScale();
        FlashWhileInvincible();
        Move();
        Heal();
        CastSpell();

        if (pState.healing) return;
        Flip();
        Jump();
        WallSlide();
        StartDash();
        Attack();
    }

    private void OnTriggerEnter2D(Collider2D _other)
    {
        if (_other.GetComponent<Enemy>() != null && pState.casting)
        {
            _other.GetComponent<Enemy>().EnemyHit(spellDamage, (_other.transform.position - transform.position).normalized, -recoilYSpeed);
        }
    }

    private void FixedUpdate()
    {
        if (pState.cutscene || isDead) return;

        if (pState.dashing) return;
        Recoil();
    }

    void GetInputs()
    {
        xAxis = Input.GetAxisRaw("Horizontal");
        yAxis = Input.GetAxisRaw("Vertical");
        attack = Input.GetButtonDown("Attack");

        if (Input.GetButton("Cast/Heal"))
        {
            castOrHealTimer += Time.deltaTime;
        }
    }

    void Flip()
    {
        if (xAxis < 0)
        {
            transform.localScale = new Vector2(-Mathf.Abs(transform.localScale.x), transform.localScale.y);
            pState.lookingRight = false;
        }
        else if (xAxis > 0)
        {
            transform.localScale = new Vector2(Mathf.Abs(transform.localScale.x), transform.localScale.y);
            pState.lookingRight = true;
        }
    }

    private void Move()
    {
        if (pState.healing)
        {
            rb.velocity = new Vector2(0, rb.velocity.y);
            return;
        }

        float moveMultiplier = 1f;
        if (wallJumpControlTimer > 0)
        {
            moveMultiplier = 0.3f;
        }

        rb.velocity = new Vector2(walkSpeed * xAxis * moveMultiplier, rb.velocity.y);
        anim.SetBool("Walking", rb.velocity.x != 0 && Grounded());
    }

    void StartDash()
    {
        if (isWallSliding) return;

        if (Input.GetButtonDown("Dash") && canDash && !dashed)
        {
            StartCoroutine(Dash());
            dashed = true;
        }

        if (Grounded())
        {
            dashed = false;
        }
    }

    IEnumerator Dash()
    {
        canDash = false;
        pState.dashing = true;
        anim.SetTrigger("Dashing");
        rb.gravityScale = 0;
        int _dir = pState.lookingRight ? 1 : -1;
        rb.velocity = new Vector2(_dir * dashSpeed, 0);
        if (Grounded()) Instantiate(dashEffect, transform);
        yield return new WaitForSeconds(dashTime);
        rb.gravityScale = gravity;
        pState.dashing = false;
        yield return new WaitForSeconds(dashCooldown);
        canDash = true;
    }

    public IEnumerator WalkIntoNewScene(Vector2 _exitDir, float _delay)
    {
        var initialRb = rb;
        var initialAnim = anim;

        pState.cutscene = true;

        if (initialRb == null)
        {
            Debug.LogWarning("[PlayerController] WalkIntoNewScene: Rigidbody2D is null at start, stopping coroutine");
            yield break;
        }

        if (_exitDir.y > 0)
        {
            initialRb.velocity = jumpForce * _exitDir;
        }

        if (_exitDir.x != 0)
        {
            float moveDirection = _exitDir.x > 0 ? 1 : -1;
            float timer = 0;

            while (timer < _delay)
            {
                if (this == null || gameObject == null || initialRb == null || initialRb != rb)
                {
                    Debug.LogWarning("[PlayerController] WalkIntoNewScene: Player or components destroyed during transition, stopping coroutine");
                    yield break;
                }

                try
                {
                    initialRb.velocity = new Vector2(walkSpeed * moveDirection, initialRb.velocity.y);

                    if (moveDirection < 0)
                    {
                        transform.localScale = new Vector2(-Mathf.Abs(transform.localScale.x), transform.localScale.y);
                        pState.lookingRight = false;
                    }
                    else if (moveDirection > 0)
                    {
                        transform.localScale = new Vector2(Mathf.Abs(transform.localScale.x), transform.localScale.y);
                        pState.lookingRight = true;
                    }

                    if (initialAnim != null && initialAnim == anim)
                    {
                        initialAnim.SetBool("Walking", true);
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"[PlayerController] WalkIntoNewScene: Exception during movement - {e.Message}. Stopping coroutine.");
                    yield break;
                }

                timer += Time.deltaTime;
                yield return null;
            }
        }
        else
        {
            yield return new WaitForSeconds(_delay);
        }

        try
        {
            if (this != null && gameObject != null && initialRb != null && initialRb == rb)
            {
                initialRb.velocity = new Vector2(0, initialRb.velocity.y);

                if (initialAnim != null && initialAnim == anim)
                {
                    initialAnim.SetBool("Walking", false);
                }

                pState.cutscene = false;
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[PlayerController] WalkIntoNewScene: Exception during cleanup - {e.Message}");
        }
    }

    void Attack()
    {
        if (isWallSliding) return;

        timeSinceAttack += Time.deltaTime;
        if (attack && timeSinceAttack >= timeBetweenAttack)
        {
            timeSinceAttack = 0;
            anim.SetTrigger("Attacking");

            if (yAxis == 0 || yAxis < 0 && Grounded())
            {
                Hit(SideAttackTransform, SideAttackArea, ref pState.recoilingX, recoilXSpeed);
                Instantiate(slashEffect, SideAttackTransform);
            }
            else if (yAxis > 0)
            {
                Hit(UpAttackTransform, UpAttackArea, ref pState.recoilingY, recoilYSpeed);
                SlashEffectAtAngle(slashEffect, 80, UpAttackTransform);
            }
            else if (yAxis < 0 && !Grounded())
            {
                Hit(DownAttackTransform, DownAttackArea, ref pState.recoilingY, recoilYSpeed);
                SlashEffectAtAngle(slashEffect, -90, DownAttackTransform);
            }
        }
    }

    void Hit(Transform _attackTransform, Vector2 _attackArea, ref bool _recoilDir, float _recoilStrength)
    {
        Collider2D[] objectsToHit = Physics2D.OverlapBoxAll(_attackTransform.position, _attackArea, 0, attackableLayer);

        if (objectsToHit.Length > 0)
        {
            _recoilDir = true;
        }
        for (int i = 0; i < objectsToHit.Length; i++)
        {
            var enemy = objectsToHit[i].GetComponent<Enemy>();
            var skeleton = objectsToHit[i].GetComponent<Skeleton>();
            var mushroom = objectsToHit[i].GetComponent<Mushroom>();
            var flyingEye = objectsToHit[i].GetComponent<FlyingEye>();
            var zombie = objectsToHit[i].GetComponent<Zombie>();

            if (enemy != null)
            {
                enemy.EnemyHit(damage, (transform.position - objectsToHit[i].transform.position).normalized, _recoilStrength);

                if (objectsToHit[i].CompareTag("Enemy"))
                {
                    Mana += manaGain;
                }
            }
            else if (skeleton != null)
            {
                skeleton.EnemyHit(damage, (transform.position - objectsToHit[i].transform.position).normalized, _recoilStrength);

                if (objectsToHit[i].CompareTag("Enemy"))
                {
                    Mana += manaGain;
                }
            }
            else if (mushroom != null)
            {
                mushroom.EnemyHit(damage, (transform.position - objectsToHit[i].transform.position).normalized, _recoilStrength);

                if (objectsToHit[i].CompareTag("Enemy"))
                {
                    Mana += manaGain;
                }
            }
            else if (flyingEye != null)
            {
                flyingEye.EnemyHit(damage, (transform.position - objectsToHit[i].transform.position).normalized, _recoilStrength);

                if (objectsToHit[i].CompareTag("Enemy"))
                {
                    Mana += manaGain;
                }
            }
            else if (zombie != null)
            {
                zombie.EnemyHit(damage, (transform.position - objectsToHit[i].transform.position).normalized, _recoilStrength);

                if (objectsToHit[i].CompareTag("Enemy"))
                {
                    Mana += manaGain;
                }
            }
        }
    }

    void SlashEffectAtAngle(GameObject _slashEffect, int _effectAngle, Transform _attackTransform)
    {
        _slashEffect = Instantiate(_slashEffect, _attackTransform);
        _slashEffect.transform.eulerAngles = new Vector3(0, 0, _effectAngle);
        _slashEffect.transform.localScale = new Vector2(transform.localScale.x, transform.localScale.y);
    }

    void Recoil()
    {
        if (pState.recoilingX)
        {
            if (pState.lookingRight)
            {
                rb.velocity = new Vector2(-recoilXSpeed, 0);
            }
            else
            {
                rb.velocity = new Vector2(recoilXSpeed, 0);
            }
        }

        if (pState.recoilingY)
        {
            rb.gravityScale = 0;
            if (yAxis < 0)
            {
                rb.velocity = new Vector2(rb.velocity.x, recoilYSpeed);
            }
            else
            {
                rb.velocity = new Vector2(rb.velocity.x, -recoilYSpeed);
            }
            airJumpCounter = 0;
        }
        else
        {
            rb.gravityScale = gravity;
        }

        if (pState.recoilingX && stepsXRecoiled < recoilXSteps)
        {
            stepsXRecoiled++;
        }
        else
        {
            StopRecoilX();
        }
        if (pState.recoilingY && stepsYRecoiled < recoilYSteps)
        {
            stepsYRecoiled++;
        }
        else
        {
            StopRecoilY();
        }

        if (Grounded())
        {
            StopRecoilY();
        }
    }

    void StopRecoilX()
    {
        stepsXRecoiled = 0;
        pState.recoilingX = false;
    }

    void StopRecoilY()
    {
        stepsYRecoiled = 0;
        pState.recoilingY = false;
    }

    public void TakeDamage(float _damage)
    {
        if (isDead) return;

        Health -= Mathf.RoundToInt(_damage);

        if (!pState.invincible)
        {
            var audioController = GetComponent<PlayerAudioController>();
            if (audioController != null)
            {
                audioController.PlayHitSound();
            }
        }

        if (!isDead)
        {
            StartCoroutine(StopTakingDamage());
        }
    }

    IEnumerator StopTakingDamage()
    {
        pState.invincible = true;
        GameObject _bloodSpurtParticles = Instantiate(bloodSpurt, transform.position, Quaternion.identity);
        Destroy(_bloodSpurtParticles, 1.5f);
        anim.SetTrigger("TakeDamage");
        yield return new WaitForSeconds(1f);
        pState.invincible = false;
    }

    private IEnumerator HandlePlayerDeath()
    {
        isDead = true;
        pState.cutscene = true;

        Time.timeScale = 1f;
        restoreTime = false;

        rb.velocity = Vector2.zero;

        if (anim != null)
        {
            anim.SetTrigger("Death");
        }

        if (Camera.main != null)
        {
            StartCoroutine(DeathScreenShake());
        }

        yield return new WaitForSeconds(deathAnimationDuration);

        if (UIManager.Instance != null && UIManager.Instance.sceneFader != null)
        {
            StartCoroutine(UIManager.Instance.sceneFader.Fade(SceneFader.FadeDirection.In));
            yield return new WaitForSeconds(0.5f);
        }

        onPlayerDeathCallback?.Invoke();
    }

    public void SpawnDeathParticles()
    {
        if (deathParticleEffect != null && isDead)
        {
            Vector3 spawnPosition;

            if (deathParticleSpawnPoint != null)
            {
                spawnPosition = deathParticleSpawnPoint.position;
            }
            else
            {
                Vector3 offset = new Vector3(0.2f, -0.3f, 0f);
                if (!pState.lookingRight)
                {
                    offset.x = -offset.x;
                }
                spawnPosition = transform.position + offset;
            }

            GameObject deathFX = Instantiate(deathParticleEffect, spawnPosition, Quaternion.identity);
            Destroy(deathFX, 5f);
        }
    }

    private IEnumerator DeathScreenShake()
    {
        Vector3 originalPosition = Camera.main.transform.position;
        float shakeDuration = 0.5f;
        float shakeIntensity = 0.1f;
        float elapsed = 0f;

        while (elapsed < shakeDuration)
        {
            float x = originalPosition.x + Random.Range(-shakeIntensity, shakeIntensity);
            float y = originalPosition.y + Random.Range(-shakeIntensity, shakeIntensity);

            Camera.main.transform.position = new Vector3(x, y, originalPosition.z);

            elapsed += Time.deltaTime;
            yield return null;
        }

        Camera.main.transform.position = originalPosition;
    }

    IEnumerator Flash()
    {
        sr.enabled = !sr.enabled;
        canFlash = false;
        yield return new WaitForSeconds(0.1f);
        canFlash = true;
    }

    void FlashWhileInvincible()
    {
        if (pState.invincible && !isDead)
        {
            if (Time.timeScale > 0.2 && canFlash)
            {
                StartCoroutine(Flash());
            }
        }
        else
        {
            sr.enabled = true;
        }
    }

    void RestoreTimeScale()
    {
        if (isDead) return;

        if (restoreTime)
        {
            if (Time.timeScale < 1)
            {
                Time.timeScale += Time.unscaledDeltaTime * restoreTimeSpeed;
            }
            else
            {
                Time.timeScale = 1;
                restoreTime = false;
            }
        }
    }

    public void HitStopTime(float _newTimeScale, int _restoreSpeed, float _delay)
    {
        if (isDead) return;

        restoreTimeSpeed = _restoreSpeed;
        Time.timeScale = _newTimeScale;
        if (_delay > 0)
        {
            StopCoroutine(StartTimeAgain(_delay));
            StartCoroutine(StartTimeAgain(_delay));
        }
        else
        {
            restoreTime = true;
        }
    }

    IEnumerator StartTimeAgain(float _delay)
    {
        yield return new WaitForSecondsRealtime(_delay);

        if (!isDead)
        {
            restoreTime = true;
        }
    }

    public int Health
    {
        get { return health; }
        set
        {
            if (health != value)
            {
                health = Mathf.Clamp(value, 0, maxHealth);

                if (onHpChangedCallback != null)
                {
                    onHpChangedCallback.Invoke();
                }

                if (health <= 0 && !isDead)
                {
                    StartCoroutine(HandlePlayerDeath());
                }
            }
        }
    }

    public void ResetPlayerStats()
    {
        Health = maxHealth;
        Mana = 1f;

        isDead = false;
        pState.cutscene = false;
        pState.invincible = false;
        pState.healing = false;
        pState.casting = false;
        pState.dashing = false;
        pState.jumping = false;
        pState.recoilingX = false;
        pState.recoilingY = false;

        isWallSliding = false;
        canWallJump = true;
        wallJumpCooldownTimer = 0f;
        wallJumpControlTimer = 0f;
        wallDirection = 0;

        var rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.velocity = Vector2.zero;
            rb.gravityScale = gravity;
        }

        Time.timeScale = 1f;

        StopAllCoroutines();

        if (sr != null)
        {
            sr.enabled = true;
            sr.color = Color.white;
        }

        if (anim != null)
        {
            anim.SetBool("Walking", false);
            anim.SetBool("Jumping", false);
            anim.SetBool("Healing", false);
            anim.SetBool("Casting", false);
            anim.SetBool("WallSliding", false);
        }

        Debug.Log($"[PlayerController] Player stats and state fully reset: HP={Health}/{maxHealth}, Mana={Mana:F2}");
    }

    void Heal()
    {
        if (isDead) return;

        bool hasInput = Input.GetButton("Cast/Heal");
        bool isReady = castOrHealTimer > 0.15f;
        bool canHeal = Health < maxHealth && Mana > 0;
        bool isAbleToMove = Grounded() && !pState.dashing;

        if (hasInput && isReady && canHeal && isAbleToMove)
        {
            pState.healing = true;
            anim.SetBool("Healing", true);

            healTimer += Time.deltaTime;
            if (healTimer >= timeToHeal)
            {
                Health++;
                healTimer = 0;
            }

            Mana -= Time.deltaTime * manaDrainSpeed;
        }
        else
        {
            pState.healing = false;
            anim.SetBool("Healing", false);
            healTimer = 0;
        }
    }

    float Mana
    {
        get { return mana; }
        set
        {
            if (mana != value)
            {
                mana = Mathf.Clamp(value, 0, 1);

                if (manaStorage == null)
                {
                    var manaStorageObject = GameObject.Find("Mana");
                    if (manaStorageObject != null)
                    {
                        manaStorage = manaStorageObject.GetComponent<UnityEngine.UI.Image>();
                    }
                }

                if (manaStorage != null)
                {
                    manaStorage.fillAmount = Mana;
                }
                else if (Time.frameCount % 60 == 0)
                {
                    Debug.LogWarning("[PlayerController] Mana storage UI reference is missing");
                }
            }
        }
    }

    void CastSpell()
    {
        if (isDead) return;

        if (Input.GetButtonUp("Cast/Heal") &&
            castOrHealTimer <= 0.1f &&
            !pState.healing &&
            timeSinceCast >= timeBetweenCast &&
            Mana >= manaSpellCost)
        {
            pState.casting = true;
            timeSinceCast = 0;
            castOrHealTimer = 0;
            StartCoroutine(CastCoroutine());
        }
        else if (Input.GetButtonUp("Cast/Heal"))
        {
            castOrHealTimer = 0;
        }
        else
        {
            timeSinceCast += Time.deltaTime;
        }

        if (Grounded())
        {
            downSpell.SetActive(false);
        }
        if (downSpell.activeInHierarchy)
        {
            rb.velocity = new Vector2(rb.velocity.x, -downSpellForce);
        }
    }

    IEnumerator CastCoroutine()
    {
        anim.SetBool("Casting", true);
        yield return new WaitForSeconds(0.15f);

        if (yAxis == 0 || (yAxis < 0 && Grounded()))
        {
            GameObject _fireBall = Instantiate(sideSpellFireball, SideAttackTransform.position, Quaternion.identity);

            if (pState.lookingRight)
            {
                _fireBall.transform.eulerAngles = Vector3.zero;
            }
            else
            {
                _fireBall.transform.eulerAngles = new Vector2(_fireBall.transform.eulerAngles.x, 180);
            }
            pState.recoilingX = true;
        }

        else if (yAxis > 0)
        {
            Instantiate(upSpellExplosion, transform);
            rb.velocity = Vector2.zero;
        }

        else if (yAxis < 0 && !Grounded())
        {
            downSpell.SetActive(true);
        }

        Mana -= manaSpellCost;
        yield return new WaitForSeconds(0.3f);
        anim.SetBool("Casting", false);
        pState.casting = false;
    }

    public bool WallCheck()
    {
        if (wallCheckPoint == null) return false;

        Vector3[] checkPoints = {
            wallCheckPoint.position + Vector3.up * 0.4f,
            wallCheckPoint.position + Vector3.up * 0.2f,
            wallCheckPoint.position,
            wallCheckPoint.position + Vector3.down * 0.2f,
            wallCheckPoint.position + Vector3.down * 0.4f
        };

        bool rightWall = false;
        bool leftWall = false;

        foreach (Vector3 point in checkPoints)
        {
            if (Physics2D.Raycast(point, Vector2.right, wallCheckDistance, wallLayer))
                rightWall = true;
            if (Physics2D.Raycast(point, Vector2.left, wallCheckDistance, wallLayer))
                leftWall = true;
        }

        if (rightWall && (pState.lookingRight || !leftWall))
        {
            wallDirection = 1;
            return true;
        }
        else if (leftWall && (!pState.lookingRight || !rightWall))
        {
            wallDirection = -1;
            return true;
        }

        wallDirection = 0;
        return false;
    }

    void WallSlide()
    {
        if (Grounded() || pState.dashing || isDead)
        {
            isWallSliding = false;
            anim.SetBool("WallSliding", false);
            return;
        }

        bool touchingWall = WallCheck();

        bool pullingAway = false;
        if (wallDirection == 1 && xAxis < -0.8f)
            pullingAway = true;
        else if (wallDirection == -1 && xAxis > 0.8f)
            pullingAway = true;

        if (touchingWall && !pullingAway && rb.velocity.y <= 0.5f)
        {
            isWallSliding = true;

            if (wallDirection == 1)
            {
                transform.localScale = new Vector2(-Mathf.Abs(transform.localScale.x), transform.localScale.y);
                pState.lookingRight = false;
            }
            else if (wallDirection == -1)
            {
                transform.localScale = new Vector2(Mathf.Abs(transform.localScale.x), transform.localScale.y);
                pState.lookingRight = true;
            }

            rb.velocity = new Vector2(wallDirection * wallStickiness, -wallSlideSpeed);
        }
        else
        {
            isWallSliding = false;
        }

        anim.SetBool("WallSliding", isWallSliding);
    }

    void UpdateWallJumpTimers()
    {
        if (wallJumpCooldownTimer > 0)
        {
            wallJumpCooldownTimer -= Time.deltaTime;
            if (wallJumpCooldownTimer <= 0)
                canWallJump = true;
        }

        if (wallJumpControlTimer > 0)
        {
            wallJumpControlTimer -= Time.deltaTime;
        }
    }

    public bool Grounded()
    {
        if (Physics2D.Raycast(groundCheckPoint.position, Vector2.down, groundCheckY, whatIsGround)
            || Physics2D.Raycast(groundCheckPoint.position + new Vector3(groundCheckX, 0, 0), Vector2.down, groundCheckY, whatIsGround)
            || Physics2D.Raycast(groundCheckPoint.position + new Vector3(-groundCheckX, 0, 0), Vector2.down, groundCheckY, whatIsGround))
        {
            return true;
        }
        else
        {
            return false;
        }
    }

    void Jump()
    {
        if (Input.GetButtonUp("Jump") && rb.velocity.y > 3)
        {
            rb.velocity = new Vector2(rb.velocity.x, 0);
            pState.jumping = false;
        }

        if (Input.GetButtonDown("Jump") && isWallSliding && canWallJump)
        {
            WallJump();
            return;
        }

        if (jumpBufferCounter > 0 && coyoteTimeCounter > 0 && !pState.jumping)
        {
            rb.velocity = new Vector3(rb.velocity.x, jumpForce);
            pState.jumping = true;
        }

        if (!Grounded() && airJumpCounter < maxAirJumps && Input.GetButtonDown("Jump") && !isWallSliding)
        {
            pState.jumping = true;
            airJumpCounter++;
            rb.velocity = new Vector3(rb.velocity.x, jumpForce);
        }

        anim.SetBool("Jumping", !Grounded() && !isWallSliding);
    }

    void WallJump()
    {
        Debug.Log($"Wall Jump executed! Wall direction: {wallDirection}");

        anim.SetTrigger("WallJumping");

        isWallSliding = false;
        anim.SetBool("WallSliding", false);

        float jumpX = -wallDirection * wallJumpDirection.x;
        float jumpY = wallJumpDirection.y;

        rb.velocity = new Vector2(jumpX, jumpY);

        if (wallDirection == 1)
        {
            transform.localScale = new Vector2(Mathf.Abs(transform.localScale.x), transform.localScale.y);
            pState.lookingRight = true;
        }
        else if (wallDirection == -1)
        {
            transform.localScale = new Vector2(-Mathf.Abs(transform.localScale.x), transform.localScale.y);
            pState.lookingRight = false;
        }

        canWallJump = false;
        wallJumpCooldownTimer = wallJumpCooldown;
        wallJumpControlTimer = wallJumpControlTime;

        airJumpCounter = 0;

        pState.jumping = true;

        Debug.Log($"Wall Jump applied! Velocity: {rb.velocity}, Now facing: {(pState.lookingRight ? "Right" : "Left")}");
    }

    void UpdateJumpVariables()
    {
        if (Grounded())
        {
            pState.jumping = false;
            coyoteTimeCounter = coyoteTime;
            airJumpCounter = 0;
            canWallJump = true;
            wallJumpCooldownTimer = 0;
        }
        else
        {
            coyoteTimeCounter -= Time.deltaTime;
        }

        if (Input.GetButtonDown("Jump"))
        {
            jumpBufferCounter = jumpBufferFrames;
        }
        else
        {
            jumpBufferCounter = jumpBufferCounter - Time.deltaTime * 10;
        }
    }
}

//egg