using System.Collections;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class PlayerAudioController : MonoBehaviour
{
    [Header("Audio Settings")]
    [Tooltip("Master volume multiplier for all player sounds (0-1)")]
    [Range(0f, 1f)]
    public float masterVolume = 1f;

    [Tooltip("Volume for footstep sounds (0-1)")]
    [Range(0f, 1f)]
    public float footstepVolume = 0.8f;

    [Tooltip("Volume for sword swish sounds (0-1)")]
    [Range(0f, 1f)]
    public float swordVolume = 1f;

    [Tooltip("Volume for other player sounds like jumps, landings (0-1)")]
    [Range(0f, 1f)]
    public float miscVolume = 0.9f;

    [Header("Footstep Settings")]
    [Tooltip("Time between footstep sounds when walking")]
    public float walkStepInterval = 0.5f;

    [Tooltip("Time between footstep sounds when running (faster movement)")]
    public float runStepInterval = 0.35f;

    [Tooltip("Minimum movement speed required to play footsteps")]
    public float minimumWalkSpeed = 0.1f;

    [Tooltip("Speed threshold to switch from walk to run footsteps")]
    public float runSpeedThreshold = 3f;

    [Header("Sword Audio Settings")]
    [Tooltip("Pitch variation for sword swishes (adds randomness)")]
    [Range(0f, 0.5f)]
    public float swordPitchVariation = 0.2f;

    [Tooltip("Volume variation for sword swishes")]
    [Range(0f, 0.3f)]
    public float swordVolumeVariation = 0.1f;

    [Header("Ground Detection")]
    [Tooltip("Layer mask for ground detection (for footstep sounds)")]
    public LayerMask groundLayer = 4;

    [Tooltip("Distance to raycast down for ground detection")]
    public float groundCheckDistance = 0.3f;

    [Header("Debug")]
    [Tooltip("Show debug information in console")]
    public bool debugMode = false;

    private AudioSource playerAudioSource;
    private PlayerController playerController;
    private Rigidbody2D playerRb;
    private SpriteRenderer playerSr;

    private float footstepTimer = 0f;
    private bool wasGroundedLastFrame = false;
    private bool wasMovingLastFrame = false;
    private Vector2 lastPosition;

    private bool isPlayingFootsteps = false;
    private float currentStepInterval;

    private float globalSoundVolume = 1f;

    #region Unity Lifecycle

    private void Awake()
    {
        InitializeComponents();
    }

    private void Start()
    {
        SetupAudio();
        LoadVolumeSettings();

        if (debugMode)
            Debug.Log($"[PlayerAudioController] Initialized for {gameObject.name}");
    }

    private void Update()
    {
        HandleFootstepAudio();
        UpdateVolumeSettings();
    }

    public void OnFootstep()
    {
        PlayFootstepSound();
    }

    #endregion

    #region Component Initialization

    private void InitializeComponents()
    {
        playerAudioSource = GetComponent<AudioSource>();
        playerController = GetComponent<PlayerController>();
        playerRb = GetComponent<Rigidbody2D>();
        playerSr = GetComponent<SpriteRenderer>();

        lastPosition = transform.position;
    }

    private void SetupAudio()
    {
        if (playerAudioSource != null)
        {
            playerAudioSource.spatialBlend = 1f;
            playerAudioSource.rolloffMode = AudioRolloffMode.Logarithmic;
            playerAudioSource.minDistance = 1f;
            playerAudioSource.maxDistance = 20f;
            playerAudioSource.playOnAwake = false;

            if (debugMode)
                Debug.Log("[PlayerAudioController] AudioSource configured for 3D spatial audio");
        }
        else
        {
            Debug.LogError("[PlayerAudioController] No AudioSource found! Please add an AudioSource component.");
        }
    }

    #endregion

    #region Footstep System

    private void HandleFootstepAudio()
    {
        if (playerController == null || playerRb == null) return;

        bool isGrounded = IsGrounded();

        bool isMoving = Mathf.Abs(playerRb.velocity.x) > minimumWalkSpeed;

        float movementSpeed = Mathf.Abs(playerRb.velocity.x);

        currentStepInterval = movementSpeed > runSpeedThreshold ? runStepInterval : walkStepInterval;

        if (isGrounded && !wasGroundedLastFrame && playerRb.velocity.y <= 0.1f)
        {
        }

        if (isGrounded && isMoving && !playerController.pState.dashing)
        {
            if (!isPlayingFootsteps)
            {
                StartFootsteps();
            }

            footstepTimer += Time.deltaTime;
            if (footstepTimer >= currentStepInterval)
            {
                PlayFootstepSound();
                footstepTimer = 0f;
            }
        }
        else
        {
            if (isPlayingFootsteps)
            {
                StopFootsteps();
            }
        }

        wasGroundedLastFrame = isGrounded;
        wasMovingLastFrame = isMoving;
        lastPosition = transform.position;
    }

    private bool IsGrounded()
    {
        if (playerController != null)
        {
            return playerController.Grounded();
        }

        RaycastHit2D hit = Physics2D.Raycast(transform.position, Vector2.down, groundCheckDistance, groundLayer);
        return hit.collider != null;
    }

    private void StartFootsteps()
    {
        isPlayingFootsteps = true;
        footstepTimer = 0f;

        if (debugMode)
            Debug.Log("[PlayerAudioController] Started footstep sequence");
    }

    private void StopFootsteps()
    {
        isPlayingFootsteps = false;
        footstepTimer = 0f;

        if (debugMode)
            Debug.Log("[PlayerAudioController] Stopped footstep sequence");
    }

    #endregion

    #region Sound Playback Methods

    public void PlayFootstepSound()
    {
        if (SoundManager.Instance != null)
        {
            float finalVolume = masterVolume * footstepVolume * globalSoundVolume;

            AudioClip footstepClip = GetFootstepClip();
            if (footstepClip != null)
            {
                SoundManager.Instance.PlaySound3D(footstepClip, transform.position);

                if (debugMode)
                    Debug.Log($"[PlayerAudioController] Played footstep at volume: {finalVolume:F2}");
            }
            else if (debugMode)
            {
                Debug.LogWarning("[PlayerAudioController] No footstep clip found! Make sure 'PlayerFootstep' is added to SoundLibrary");
            }
        }
    }

    public void PlaySwordSwishSound()
    {
        if (SoundManager.Instance != null)
        {
            AudioClip swordClip = SoundManager.Instance.GetComponent<SoundLibrary>()?.GetClipFromName("PlayerSwordSwish");

            if (swordClip != null && playerAudioSource != null)
            {
                float volumeVar = Random.Range(-swordVolumeVariation, swordVolumeVariation);
                float finalVolume = Mathf.Clamp01(masterVolume * swordVolume * globalSoundVolume + volumeVar);

                float pitchVar = Random.Range(-swordPitchVariation, swordPitchVariation);
                float finalPitch = Mathf.Clamp(1f + pitchVar, 0.5f, 2f);

                playerAudioSource.pitch = finalPitch;
                playerAudioSource.PlayOneShot(swordClip, finalVolume);

                StartCoroutine(ResetPitchAfterDelay(0.5f));

                if (debugMode)
                    Debug.Log($"[PlayerAudioController] Played sword swish - Volume: {finalVolume:F2}, Pitch: {finalPitch:F2}");
            }
            else if (debugMode)
            {
                Debug.LogWarning("[PlayerAudioController] No sword swish clip found! Make sure 'PlayerSwordSwish' is added to SoundLibrary");
            }
        }
    }

    public void PlayJumpSound()
    {
        if (SoundManager.Instance != null)
        {
            float finalVolume = masterVolume * miscVolume * globalSoundVolume;
            SoundManager.Instance.PlaySound3D("PlayerJump", transform.position);

            if (debugMode)
                Debug.Log($"[PlayerAudioController] Played jump sound at volume: {finalVolume:F2}");
        }
    }

    public void PlayDeathSound()
    {
        if (SoundManager.Instance != null)
        {
            float finalVolume = masterVolume * miscVolume * globalSoundVolume;
            SoundManager.Instance.PlaySound3D("PlayerDeath", transform.position);

            if (debugMode)
                Debug.Log($"[PlayerAudioController] Played death sound at volume: {finalVolume:F2}");
        }
    }

    public void PlayHitSound()
    {
        if (SoundManager.Instance != null)
        {
            float finalVolume = masterVolume * miscVolume * globalSoundVolume;
            SoundManager.Instance.PlaySound3D("PlayerHit", transform.position);

            if (debugMode)
                Debug.Log($"[PlayerAudioController] Played hit sound at volume: {finalVolume:F2}");
        }
    }

    public void PlayDashSound()
    {
        if (SoundManager.Instance != null)
        {
            float finalVolume = masterVolume * miscVolume * globalSoundVolume;
            SoundManager.Instance.PlaySound3D("PlayerDash", transform.position);

            if (debugMode)
                Debug.Log($"[PlayerAudioController] Played dash sound at volume: {finalVolume:F2}");
        }
    }

    #endregion

    #region Animation Event Methods

    public void OnSwordSwish()
    {
        PlaySwordSwishSound();
    }

    public void OnJump()
    {
        PlayJumpSound();
    }

    public void OnDash()
    {
        PlayDashSound();
    }

    public void OnDeath()
    {
        PlayDeathSound();
    }

    public void OnHit()
    {
        PlayHitSound();
    }

    #endregion

    #region Volume Control Integration

    private void UpdateVolumeSettings()
    {
        if (Time.frameCount % 10 == 0)
        {
            LoadVolumeSettings();
        }
    }

    private void LoadVolumeSettings()
    {
        globalSoundVolume = PlayerPrefs.GetFloat("SoundVolume", 0.8f);
    }

    public void SetSoundVolume(float volume)
    {
        globalSoundVolume = Mathf.Clamp01(volume);

        if (debugMode)
            Debug.Log($"[PlayerAudioController] Sound volume set to: {globalSoundVolume:F2}");
    }

    #endregion

    #region Helper Methods

    private AudioClip GetFootstepClip()
    {
        if (SoundManager.Instance != null)
        {
            var soundLibrary = SoundManager.Instance.GetComponent<SoundLibrary>();
            return soundLibrary?.GetClipFromName("PlayerFootstep");
        }
        return null;
    }

    private IEnumerator ResetPitchAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (playerAudioSource != null)
        {
            playerAudioSource.pitch = 1f;
        }
    }

    #endregion

    #region Public Control Methods

    public void SetAudioEnabled(bool enabled)
    {
        if (playerAudioSource != null)
        {
            playerAudioSource.enabled = enabled;
        }

        this.enabled = enabled;

        if (debugMode)
            Debug.Log($"[PlayerAudioController] Audio enabled: {enabled}");
    }

    public void SetMasterVolume(float volume)
    {
        masterVolume = Mathf.Clamp01(volume);

        if (debugMode)
            Debug.Log($"[PlayerAudioController] Master volume set to: {masterVolume:F2}");
    }

    public void StopAllSounds()
    {
        if (playerAudioSource != null)
        {
            playerAudioSource.Stop();
        }

        StopFootsteps();

        if (debugMode)
            Debug.Log("[PlayerAudioController] Stopped all player sounds");
    }

    #endregion

    #region Debug Gizmos

    private void OnDrawGizmosSelected()
    {
        if (!debugMode) return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(transform.position, Vector3.down * groundCheckDistance);

        Gizmos.color = Color.green;
        if (playerAudioSource != null)
        {
            Gizmos.DrawWireSphere(transform.position, playerAudioSource.maxDistance);
        }
    }

    #endregion
}