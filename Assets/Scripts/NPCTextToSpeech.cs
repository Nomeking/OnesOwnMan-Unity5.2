using System.Collections;
using UnityEngine;
using Piper;

[RequireComponent(typeof(AudioSource))]
public class NPCTextToSpeech : MonoBehaviour
{
    [Header("TTS Configuration")]
    [Tooltip("Enable/disable text-to-speech for this NPC")]
    public bool enableTTS = true;

    [Tooltip("Audio volume for this NPC's voice (0-1)")]
    [Range(0f, 1f)]
    public float volume = 0.8f;

    [Tooltip("Speech speed multiplier (0.5 = slow, 2.0 = fast)")]
    [Range(0.5f, 2f)]
    public float speechSpeed = 1f;

    [Tooltip("Override global voice language (leave empty for default)")]
    public string voiceOverride = "";

    [Header("Audio Spatial Settings")]
    [Tooltip("How 3D the audio is (0 = 2D, 1 = full 3D)")]
    [Range(0f, 1f)]
    public float spatialBlend = 0.7f;

    [Tooltip("Maximum distance for hearing this NPC")]
    public float maxHearingDistance = 15f;

    [Header("Debug & Monitoring")]
    [Tooltip("Show detailed TTS debug messages")]
    public bool debugMode = false;

    [Tooltip("Current TTS status (read-only)")]
    [SerializeField] private TTSStatus currentStatus = TTSStatus.Idle;

    private PiperManager piperManager;
    private AudioSource audioSource;

    private bool isSpeaking = false;
    private Coroutine speechCoroutine;
    private AudioClip currentClip;

    public System.Action<string> OnSpeechStarted;
    public System.Action OnSpeechCompleted;
    public System.Action OnSpeechInterrupted;

    public enum TTSStatus
    {
        Idle,
        Generating,
        Speaking,
        Error
    }

    #region Unity Lifecycle

    private void Awake()
    {
        InitializeComponents();
    }

    private void Start()
    {
        SetupAudioSource();
        ValidateSetup();
    }

    private void Update()
    {
        UpdateStatus();
    }

    private void OnDestroy()
    {
        CleanupResources();
    }

    #endregion

    #region Initialization

    private void InitializeComponents()
    {
        piperManager = FindObjectOfType<PiperManager>();
        if (piperManager == null)
        {
            Debug.LogError($"[NPCTextToSpeech] PiperManager not found in scene! TTS will not work for {gameObject.name}");
            enableTTS = false;
            return;
        }

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        if (debugMode)
            Debug.Log($"[NPCTextToSpeech] Initialized TTS for {gameObject.name}");
    }

    private void SetupAudioSource()
    {
        if (audioSource == null) return;

        audioSource.volume = volume;
        audioSource.pitch = speechSpeed;
        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = spatialBlend;
        audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
        audioSource.maxDistance = maxHearingDistance;
        audioSource.minDistance = 1f;
        audioSource.dopplerLevel = 0f;

        if (debugMode)
            Debug.Log($"[NPCTextToSpeech] Configured AudioSource for {gameObject.name}");
    }

    private void ValidateSetup()
    {
        if (!enableTTS) return;

        bool isValid = true;

        if (piperManager == null)
        {
            Debug.LogError($"[NPCTextToSpeech] Missing PiperManager for {gameObject.name}");
            isValid = false;
        }

        if (audioSource == null)
        {
            Debug.LogError($"[NPCTextToSpeech] Missing AudioSource for {gameObject.name}");
            isValid = false;
        }

        if (!isValid)
        {
            enableTTS = false;
            currentStatus = TTSStatus.Error;
        }
    }

    #endregion

    #region Public API

    public void SpeakText(string text, System.Action onComplete = null, bool interruptCurrent = true)
    {
        if (!enableTTS || string.IsNullOrEmpty(text) || piperManager == null)
        {
            if (debugMode)
                Debug.Log($"[NPCTextToSpeech] SpeakText cancelled: enableTTS={enableTTS}, textEmpty={string.IsNullOrEmpty(text)}, piperManager={piperManager != null}");

            onComplete?.Invoke();
            return;
        }

        string cleanText = CleanTextForSpeech(text);
        if (string.IsNullOrEmpty(cleanText))
        {
            if (debugMode)
                Debug.Log($"[NPCTextToSpeech] Text cleaned to empty, skipping TTS: \"{text}\"");

            onComplete?.Invoke();
            return;
        }

        if (isSpeaking && interruptCurrent)
        {
            StopSpeaking(true);
        }
        else if (isSpeaking)
        {
            if (debugMode)
                Debug.Log($"[NPCTextToSpeech] Already speaking, ignoring new request: \"{cleanText}\"");
            return;
        }

        speechCoroutine = StartCoroutine(GenerateAndPlaySpeech(cleanText, onComplete));
    }

    public void StopSpeaking(bool isInterruption = false)
    {
        if (speechCoroutine != null)
        {
            StopCoroutine(speechCoroutine);
            speechCoroutine = null;
        }

        if (audioSource != null && audioSource.isPlaying)
        {
            audioSource.Stop();
        }

        if (isSpeaking)
        {
            isSpeaking = false;
            currentStatus = TTSStatus.Idle;

            if (isInterruption)
            {
                OnSpeechInterrupted?.Invoke();
                if (debugMode)
                    Debug.Log($"[NPCTextToSpeech] Speech interrupted for {gameObject.name}");
            }
            else
            {
                OnSpeechCompleted?.Invoke();
                if (debugMode)
                    Debug.Log($"[NPCTextToSpeech] Speech completed for {gameObject.name}");
            }
        }

        CleanupCurrentClip();
    }

    public bool IsSpeaking => isSpeaking;

    public TTSStatus Status => currentStatus;

    public void UpdateSettings(float newVolume, float newSpeed, float newSpatialBlend = -1f)
    {
        volume = Mathf.Clamp01(newVolume);
        speechSpeed = Mathf.Clamp(newSpeed, 0.5f, 2f);

        if (newSpatialBlend >= 0f)
        {
            spatialBlend = Mathf.Clamp01(newSpatialBlend);
        }

        if (audioSource != null)
        {
            audioSource.volume = volume;
            audioSource.pitch = speechSpeed;
            audioSource.spatialBlend = spatialBlend;
        }

        if (debugMode)
            Debug.Log($"[NPCTextToSpeech] Updated settings for {gameObject.name}: Vol={volume}, Speed={speechSpeed}, Spatial={spatialBlend}");
    }

    #endregion

    #region Speech Processing

    private IEnumerator GenerateAndPlaySpeech(string text, System.Action onComplete)
    {
        isSpeaking = true;
        currentStatus = TTSStatus.Generating;
        OnSpeechStarted?.Invoke(text);

        if (debugMode)
            Debug.Log($"[NPCTextToSpeech] Generating speech for {gameObject.name}: \"{text}\"");

        var ttsTask = piperManager.TextToSpeech(text);

        float timeout = 10f;
        float elapsed = 0f;

        while (!ttsTask.IsCompleted && elapsed < timeout)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (!ttsTask.IsCompleted)
        {
            Debug.LogError($"[NPCTextToSpeech] TTS generation timed out for {gameObject.name}");
            currentStatus = TTSStatus.Error;
            StopSpeaking(true);
            onComplete?.Invoke();
            yield break;
        }

        if (ttsTask.Exception != null)
        {
            Debug.LogError($"[NPCTextToSpeech] TTS generation failed for {gameObject.name}: {ttsTask.Exception}");
            currentStatus = TTSStatus.Error;
            StopSpeaking(true);
            onComplete?.Invoke();
            yield break;
        }

        AudioClip generatedClip = ttsTask.Result;
        if (generatedClip == null)
        {
            Debug.LogError($"[NPCTextToSpeech] Generated audio clip is null for {gameObject.name}");
            currentStatus = TTSStatus.Error;
            StopSpeaking(true);
            onComplete?.Invoke();
            yield break;
        }

        yield return StartCoroutine(PlaySpeechClip(generatedClip, onComplete));
    }

    private IEnumerator PlaySpeechClip(AudioClip clip, System.Action onComplete)
    {
        if (clip == null || audioSource == null)
        {
            onComplete?.Invoke();
            yield break;
        }

        CleanupCurrentClip();

        currentClip = clip;
        audioSource.clip = currentClip;
        currentStatus = TTSStatus.Speaking;

        audioSource.Play();

        if (debugMode)
            Debug.Log($"[NPCTextToSpeech] Playing speech for {gameObject.name} (duration: {clip.length:F2}s)");

        float playbackDuration = clip.length / speechSpeed;
        yield return new WaitForSeconds(playbackDuration);

        StopSpeaking(false);
        onComplete?.Invoke();
    }

    private string CleanTextForSpeech(string rawText)
    {
        if (string.IsNullOrEmpty(rawText)) return "";

        string text = rawText.Trim();

        string[] systemMessages =
        {
            "thinking", "processing", "connection issues", "loading",
            "please wait", "one moment", "*connection issues*",
            "is thinking", "processing speech"
        };

        foreach (string systemMsg in systemMessages)
        {
            if (text.ToLower().Contains(systemMsg.ToLower()))
            {
                return "";
            }
        }

        text = text.Replace("*", "")
                  .Replace("_", "")
                  .Replace("...", ".")
                  .Replace("  ", " ");

        text = System.Text.RegularExpressions.Regex.Replace(text, @"\(\s*\)", "");
        text = System.Text.RegularExpressions.Regex.Replace(text, @"\[\s*\]", "");

        return text.Trim();
    }

    #endregion

    #region Status Management

    private void UpdateStatus()
    {
        if (!enableTTS) return;

        if (currentStatus == TTSStatus.Speaking && audioSource != null && !audioSource.isPlaying && isSpeaking)
        {
            StopSpeaking(false);
        }
    }

    #endregion

    #region Cleanup

    private void CleanupCurrentClip()
    {
        if (currentClip != null)
        {
            if (audioSource != null)
            {
                audioSource.clip = null;
            }

            Destroy(currentClip);
            currentClip = null;
        }
    }

    private void CleanupResources()
    {
        StopSpeaking(true);
        CleanupCurrentClip();

        if (debugMode)
            Debug.Log($"[NPCTextToSpeech] Cleaned up resources for {gameObject.name}");
    }

    #endregion

    #region Editor Helpers

    private void OnValidate()
    {
        if (audioSource != null && Application.isPlaying)
        {
            UpdateSettings(volume, speechSpeed, spatialBlend);
        }
    }

    #endregion
}