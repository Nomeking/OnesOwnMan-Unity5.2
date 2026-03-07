using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance;

    [Header("Audio Sources")]
    [SerializeField]
    [Tooltip("SoundLibrary containing all audio clips and settings")]
    private SoundLibrary sfxLibrary;

    [SerializeField]
    [Tooltip("AudioSource for 2D sounds (UI, ambient, etc.)")]
    private AudioSource sfx2DSource;

    [Header("Volume Control")]
    [Tooltip("Master volume for all sound effects")]
    [Range(0f, 1f)]
    public float masterSFXVolume = 1f;

    [Tooltip("How often to check for volume updates from PlayerPrefs (in seconds)")]
    public float volumeUpdateInterval = 0.5f;
     
    [Header("3D Audio Pool")]
    [Tooltip("Number of 3D AudioSources to pre-create for spatial audio")]
    public int audioSourcePoolSize = 10;

    [Tooltip("Prefab for 3D audio sources (leave null to create automatically)")]
    public GameObject audioSourcePrefab;

    [Header("Debug")]
    [Tooltip("Show detailed debug information")]
    public bool debugMode = false;

    private float currentSoundVolume = 1f;
    private float volumeUpdateTimer = 0f;

    private Queue<AudioSource> availableAudioSources = new Queue<AudioSource>();
    private List<AudioSource> activeAudioSources = new List<AudioSource>();
    private Transform audioSourceContainer;

    #region Unity Lifecycle

    private void Awake()
    {
        SetupSingleton();
        InitializeComponents();
    }

    private void Start()
    {
        SetupAudioSources();
        LoadVolumeSettings();

        if (debugMode)
            Debug.Log("[SoundManager] Enhanced Sound Manager initialized");
    }

    private void Update()
    {
        UpdateVolumeSettings();
        UpdateActiveAudioSources();
    }

    #endregion

    #region Initialization

    private void SetupSingleton()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void InitializeComponents()
    {
        if (sfxLibrary == null)
        {
            sfxLibrary = GetComponent<SoundLibrary>();
        }

        if (sfx2DSource == null)
        {
            sfx2DSource = GetComponent<AudioSource>();

            if (sfx2DSource == null)
            {
                sfx2DSource = gameObject.AddComponent<AudioSource>();
                sfx2DSource.spatialBlend = 0f;
                sfx2DSource.playOnAwake = false;
            }
        }

        GameObject containerObj = new GameObject("3D Audio Sources");
        containerObj.transform.SetParent(transform);
        audioSourceContainer = containerObj.transform;
    }

    private void SetupAudioSources()
    {
        for (int i = 0; i < audioSourcePoolSize; i++)
        {
            CreatePooledAudioSource();
        }

        if (debugMode)
            Debug.Log($"[SoundManager] Created {audioSourcePoolSize} pooled 3D AudioSources");
    }

    private AudioSource CreatePooledAudioSource()
    {
        GameObject audioObj;

        if (audioSourcePrefab != null)
        {
            audioObj = Instantiate(audioSourcePrefab, audioSourceContainer);
        }
        else
        {
            audioObj = new GameObject($"3D AudioSource");
            audioObj.transform.SetParent(audioSourceContainer);
            audioObj.AddComponent<AudioSource>();
        }

        AudioSource audioSource = audioObj.GetComponent<AudioSource>();

        audioSource.spatialBlend = 1f;
        audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
        audioSource.minDistance = 1f;
        audioSource.maxDistance = 20f;
        audioSource.playOnAwake = false;

        availableAudioSources.Enqueue(audioSource);
        return audioSource;
    }

    #endregion

    #region Volume Control

    private void UpdateVolumeSettings()
    {
        volumeUpdateTimer += Time.unscaledDeltaTime;

        if (volumeUpdateTimer >= volumeUpdateInterval)
        {
            LoadVolumeSettings();
            volumeUpdateTimer = 0f;
        }
    }

    private void LoadVolumeSettings()
    {
        float newVolume = PlayerPrefs.GetFloat("SoundVolume", 0.8f);

        if (Mathf.Abs(currentSoundVolume - newVolume) > 0.01f)
        {
            currentSoundVolume = newVolume;

            if (sfx2DSource != null)
            {
                sfx2DSource.volume = currentSoundVolume * masterSFXVolume;
            }

            if (debugMode)
                Debug.Log($"[SoundManager] Volume updated to: {currentSoundVolume:F2}");
        }
    }

    public void SetSoundVolume(float volume)
    {
        currentSoundVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat("SoundVolume", currentSoundVolume);

        if (sfx2DSource != null)
        {
            sfx2DSource.volume = currentSoundVolume * masterSFXVolume;
        }

        if (debugMode)
            Debug.Log($"[SoundManager] Sound volume set to: {currentSoundVolume:F2}");
    }

    #endregion

    #region 3D Audio Management

    private void UpdateActiveAudioSources()
    {
        for (int i = activeAudioSources.Count - 1; i >= 0; i--)
        {
            AudioSource audioSource = activeAudioSources[i];

            if (audioSource != null && !audioSource.isPlaying)
            {
                ReturnAudioSourceToPool(audioSource);
                activeAudioSources.RemoveAt(i);
            }
        }
    }

    private AudioSource GetPooledAudioSource()
    {
        AudioSource audioSource;

        if (availableAudioSources.Count > 0)
        {
            audioSource = availableAudioSources.Dequeue();
        }
        else
        {
            audioSource = CreatePooledAudioSource();
            availableAudioSources.Dequeue();

            if (debugMode)
                Debug.Log("[SoundManager] Audio source pool exhausted, created new source");
        }

        activeAudioSources.Add(audioSource);
        return audioSource;
    }

    private void ReturnAudioSourceToPool(AudioSource audioSource)
    {
        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.clip = null;
            audioSource.pitch = 1f;
            audioSource.volume = 1f;
            availableAudioSources.Enqueue(audioSource);
        }
    }

    #endregion

    #region Public Audio Playback Methods

    public void PlaySound3D(AudioClip clip, Vector3 position, float volume = -1f, float pitch = -1f)
    {
        if (clip == null) return;

        AudioSource audioSource = GetPooledAudioSource();

        if (audioSource != null)
        {
            audioSource.transform.position = position;
            audioSource.clip = clip;
            audioSource.volume = volume > 0 ? volume * currentSoundVolume * masterSFXVolume : currentSoundVolume * masterSFXVolume;
            audioSource.pitch = pitch > 0 ? pitch : 1f;

            audioSource.Play();

            if (debugMode)
                Debug.Log($"[SoundManager] Playing 3D sound '{clip.name}' at {position} - Volume: {audioSource.volume:F2}, Pitch: {audioSource.pitch:F2}");
        }
    }

    public void PlaySound3D(string soundName, Vector3 position)
    {
        if (sfxLibrary == null)
        {
            Debug.LogWarning("[SoundManager] No SoundLibrary assigned!");
            return;
        }

        if (!sfxLibrary.CanPlaySound(soundName))
        {
            if (debugMode)
                Debug.Log($"[SoundManager] Sound '{soundName}' on cooldown, skipping");
            return;
        }

        AudioClip clip = sfxLibrary.GetClipFromName(soundName);
        if (clip != null)
        {
            var soundEffect = sfxLibrary.GetSoundEffect(soundName);
            float volume = soundEffect.volumeMultiplier * currentSoundVolume * masterSFXVolume;
            float pitch = sfxLibrary.GetRandomPitch(soundName);

            AudioSource audioSource = GetPooledAudioSource();
            if (audioSource != null)
            {
                audioSource.transform.position = position;
                audioSource.clip = clip;
                audioSource.volume = volume;
                audioSource.pitch = pitch;
                audioSource.spatialBlend = soundEffect.spatialBlend;
                audioSource.maxDistance = soundEffect.maxDistance;

                audioSource.Play();

                sfxLibrary.MarkSoundAsPlayed(soundName);

                if (debugMode)
                    Debug.Log($"[SoundManager] Playing 3D sound '{soundName}' ({clip.name}) at {position} - Volume: {volume:F2}, Pitch: {pitch:F2}");
            }
        }
        else if (debugMode)
        {
            Debug.LogWarning($"[SoundManager] Sound '{soundName}' not found in SoundLibrary!");
        }
    }

    public void PlaySound2D(string soundName)
    {
        if (sfxLibrary == null)
        {
            Debug.LogWarning("[SoundManager] No SoundLibrary assigned!");
            return;
        }

        if (!sfxLibrary.CanPlaySound(soundName))
        {
            if (debugMode)
                Debug.Log($"[SoundManager] Sound '{soundName}' on cooldown, skipping");
            return;
        }

        AudioClip clip = sfxLibrary.GetClipFromName(soundName);
        if (clip != null)
        {
            var soundEffect = sfxLibrary.GetSoundEffect(soundName);
            float volume = soundEffect.volumeMultiplier * currentSoundVolume * masterSFXVolume;
            float pitch = sfxLibrary.GetRandomPitch(soundName);

            float originalPitch = sfx2DSource.pitch;

            sfx2DSource.pitch = pitch;
            sfx2DSource.PlayOneShot(clip, volume);

            if (pitch != 1f)
            {
                StartCoroutine(RestorePitchAfterClip(originalPitch, clip.length));
            }

            sfxLibrary.MarkSoundAsPlayed(soundName);

            if (debugMode)
                Debug.Log($"[SoundManager] Playing 2D sound '{soundName}' ({clip.name}) - Volume: {volume:F2}, Pitch: {pitch:F2}");
        }
        else if (debugMode)
        {
            Debug.LogWarning($"[SoundManager] Sound '{soundName}' not found in SoundLibrary!");
        }
    }

    public void PlaySound2D(AudioClip clip, float volume = -1f)
    {
        if (clip != null && sfx2DSource != null)
        {
            float finalVolume = volume > 0 ? volume * currentSoundVolume * masterSFXVolume : currentSoundVolume * masterSFXVolume;
            sfx2DSource.PlayOneShot(clip, finalVolume);

            if (debugMode)
                Debug.Log($"[SoundManager] Playing 2D clip '{clip.name}' - Volume: {finalVolume:F2}");
        }
    }

    #endregion

    #region Utility Methods

    public void StopAllSounds()
    {
        if (sfx2DSource != null)
        {
            sfx2DSource.Stop();
        }

        foreach (AudioSource audioSource in activeAudioSources)
        {
            if (audioSource != null)
            {
                audioSource.Stop();
            }
        }

        if (debugMode)
            Debug.Log("[SoundManager] Stopped all sounds");
    }

    public bool HasSound(string soundName)
    {
        return sfxLibrary != null && sfxLibrary.HasSoundGroup(soundName);
    }

    public float GetCurrentSoundVolume()
    {
        return currentSoundVolume;
    }

    private IEnumerator RestorePitchAfterClip(float originalPitch, float clipLength)
    {
        yield return new WaitForSeconds(clipLength);

        if (sfx2DSource != null)
        {
            sfx2DSource.pitch = originalPitch;
        }
    }

    #endregion

    #region Debug Methods

    [ContextMenu("Test Play Random Sound")]
    public void TestPlayRandomSound()
    {
        if (sfxLibrary != null)
        {
            string[] soundGroups = sfxLibrary.GetAllSoundGroupIDs();
            if (soundGroups.Length > 0)
            {
                string randomSound = soundGroups[Random.Range(0, soundGroups.Length)];
                PlaySound2D(randomSound);
                Debug.Log($"[SoundManager] Tested sound: '{randomSound}'");
            }
        }
    }

    [ContextMenu("Log Audio Status")]
    public void LogAudioStatus()
    {
        Debug.Log("=== SOUND MANAGER STATUS ===");
        Debug.Log($"Current Sound Volume: {currentSoundVolume:F2}");
        Debug.Log($"Master SFX Volume: {masterSFXVolume:F2}");
        Debug.Log($"Available 3D Sources: {availableAudioSources.Count}");
        Debug.Log($"Active 3D Sources: {activeAudioSources.Count}");
        Debug.Log($"SoundLibrary: {(sfxLibrary != null ? "Connected" : "Missing")}");
        Debug.Log($"2D AudioSource: {(sfx2DSource != null ? "Connected" : "Missing")}");
        Debug.Log("=== END STATUS ===");
    }

    #endregion
}