using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class OptionsMenu : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("Reference to CanvasManager for menu navigation")]
    public CanvasManager canvasManager;

    [Header("Audio Controls")]
    [Tooltip("Slider for music volume control")]
    public Slider musicSlider;

    [Tooltip("Slider for sound effects volume control")]
    public Slider soundSlider;

    [Tooltip("Text display for music volume percentage (optional)")]
    public TextMeshProUGUI musicVolumeText;

    [Tooltip("Text display for sound volume percentage (optional)")]
    public TextMeshProUGUI soundVolumeText;

    [Header("Buttons")]
    [Tooltip("Button to return to previous menu")]
    public Button backButton;

    [Tooltip("Button to reset settings to defaults")]
    public Button resetButton;

    [Header("Audio Feedback")]
    [Tooltip("Test sound to play when adjusting sound volume")]
    public string testSoundName = "PlayerSwordSwish";

    [Tooltip("Delay between test sounds to prevent spam")]
    public float testSoundCooldown = 0.3f;

    [Tooltip("Play test sound when adjusting volume")]
    public bool enableTestSounds = true;

    [Header("Default Values")]
    [Tooltip("Default music volume")]
    [Range(0f, 1f)]
    public float defaultMusicVolume = 0.7f;

    [Tooltip("Default sound effects volume")]
    [Range(0f, 1f)]
    public float defaultSoundVolume = 0.8f;

    [Header("Debug")]
    [Tooltip("Show debug information in console")]
    public bool debugMode = false;

    private float lastTestSoundTime = 0f;
    private bool isInitialized = false;
    private Coroutine musicVolumeCoroutine;
    private Coroutine soundVolumeCoroutine;

    #region Unity Lifecycle

    private void Awake()
    {
        FindRequiredComponents();
    }

    private void Start()
    {
        InitializeMenu();
    }

    private void OnEnable()
    {
        if (isInitialized)
        {
            LoadSettings();
        }
    }

    #endregion

    #region Initialization

    private void FindRequiredComponents()
    {
        if (canvasManager == null)
        {
            canvasManager = FindObjectOfType<CanvasManager>();

            if (canvasManager == null && debugMode)
                Debug.LogWarning("[OptionsMenu] CanvasManager not found!");
        }
    }

    private void InitializeMenu()
    {
        SetupSliders();
        SetupButtons();
        LoadSettings();

        isInitialized = true;

        if (debugMode)
            Debug.Log("[OptionsMenu] Enhanced options menu initialized");
    }

    private void SetupSliders()
    {
        if (musicSlider != null)
        {
            musicSlider.minValue = 0f;
            musicSlider.maxValue = 1f;
            musicSlider.onValueChanged.RemoveAllListeners();
            musicSlider.onValueChanged.AddListener(OnMusicVolumeChanged);

            if (debugMode)
                Debug.Log("[OptionsMenu] Music slider configured");
        }
        else if (debugMode)
        {
            Debug.LogWarning("[OptionsMenu] Music slider not assigned!");
        }

        if (soundSlider != null)
        {
            soundSlider.minValue = 0f;
            soundSlider.maxValue = 1f;
            soundSlider.onValueChanged.RemoveAllListeners();
            soundSlider.onValueChanged.AddListener(OnSoundVolumeChanged);

            if (debugMode)
                Debug.Log("[OptionsMenu] Sound slider configured");
        }
        else if (debugMode)
        {
            Debug.LogWarning("[OptionsMenu] Sound slider not assigned!");
        }
    }

    private void SetupButtons()
    {
        if (backButton != null)
        {
            backButton.onClick.RemoveAllListeners();
            backButton.onClick.AddListener(BackToMainMenu);

            if (debugMode)
                Debug.Log("[OptionsMenu] Back button configured");
        }

        if (resetButton != null)
        {
            resetButton.onClick.RemoveAllListeners();
            resetButton.onClick.AddListener(ResetToDefaults);

            if (debugMode)
                Debug.Log("[OptionsMenu] Reset button configured");
        }
    }

    #endregion

    #region Volume Control Methods

    private void OnMusicVolumeChanged(float value)
    {
        AudioSource[] allAudioSources = FindObjectsOfType<AudioSource>();

        foreach (AudioSource source in allAudioSources)
        {
            if (IsMusicSource(source))
            {
                source.volume = value;
            }
        }

        PlayerPrefs.SetFloat("MusicVolume", value);
        PlayerPrefs.Save();

        UpdateVolumeText(musicVolumeText, value);

        if (debugMode)
            Debug.Log($"[OptionsMenu] Music volume changed to: {value:F2}");
    }

    private void OnSoundVolumeChanged(float value)
    {
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.SetSoundVolume(value);
        }

        var audioController = FindObjectOfType<PlayerAudioController>();
        if (audioController != null)
        {
            audioController.SetSoundVolume(value);
        }

        PlayerPrefs.SetFloat("SoundVolume", value);
        PlayerPrefs.Save();

        UpdateVolumeText(soundVolumeText, value);

        PlayTestSound();

        if (debugMode)
            Debug.Log($"[OptionsMenu] Sound volume changed to: {value:F2}");
    }

    private IEnumerator UpdateMusicVolumeDelayed(float value)
    {
        yield return new WaitForSeconds(0.1f);

        ApplyMusicVolume(value);

        PlayerPrefs.SetFloat("MusicVolume", value);

        if (debugMode)
            Debug.Log($"[OptionsMenu] Applied music volume: {value:F2}");
    }

    private IEnumerator UpdateSoundVolumeDelayed(float value)
    {
        yield return new WaitForSeconds(0.1f);

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.SetSoundVolume(value);
        }
        else
        {
            PlayerPrefs.SetFloat("SoundVolume", value);
        }

        UpdateAllPlayerAudioControllers(value);

        if (debugMode)
            Debug.Log($"[OptionsMenu] Applied sound volume: {value:F2}");
    }

    private void ApplyMusicVolume(float volume)
    {
        AudioSource[] allAudioSources = FindObjectsOfType<AudioSource>();

        foreach (AudioSource source in allAudioSources)
        {
            if (IsMusicSource(source))
            {
                source.volume = volume;

                if (debugMode)
                    Debug.Log($"[OptionsMenu] Updated music source '{source.gameObject.name}' volume to {volume:F2}");
            }
        }
    }

    private bool IsMusicSource(AudioSource audioSource)
    {
        if (audioSource == null) return false;

        string objectName = audioSource.gameObject.name.ToLower();

        if (objectName.Contains("music") ||
            objectName.Contains("bgm") ||
            objectName.Contains("background"))
        {
            return true;
        }

        if (audioSource.GetComponent<RandomMusicPlayer>() != null)
        {
            return true;
        }

        if (audioSource.gameObject.CompareTag("Music"))
        {
            return true;
        }

        return false;
    }

    private void UpdateAllPlayerAudioControllers(float volume)
    {
        PlayerAudioController[] playerAudioControllers = FindObjectsOfType<PlayerAudioController>();

        foreach (PlayerAudioController controller in playerAudioControllers)
        {
            controller.SetSoundVolume(volume);
        }

        if (debugMode && playerAudioControllers.Length > 0)
            Debug.Log($"[OptionsMenu] Updated {playerAudioControllers.Length} PlayerAudioController(s) with new volume");
    }

    private void UpdateVolumeText(TextMeshProUGUI textComponent, float volume)
    {
        if (textComponent != null)
        {
            int percentage = Mathf.RoundToInt(volume * 100);
            textComponent.text = $"{percentage}%";
        }
    }

    #endregion

    #region Audio Feedback

    private void PlayTestSound()
    {
        if (!enableTestSounds || string.IsNullOrEmpty(testSoundName))
            return;

        if (Time.time < lastTestSoundTime + testSoundCooldown)
            return;

        if (SoundManager.Instance != null && SoundManager.Instance.HasSound(testSoundName))
        {
            SoundManager.Instance.PlaySound2D(testSoundName);
            lastTestSoundTime = Time.time;

            if (debugMode)
                Debug.Log($"[OptionsMenu] Played test sound: {testSoundName}");
        }
        else if (debugMode)
        {
            Debug.LogWarning($"[OptionsMenu] Test sound '{testSoundName}' not available");
        }
    }

    #endregion

    #region Settings Management

    private void LoadSettings()
    {
        if (musicSlider != null)
        {
            float musicVolume = PlayerPrefs.GetFloat("MusicVolume", defaultMusicVolume);
            musicSlider.value = musicVolume;
            ApplyMusicVolume(musicVolume);
            UpdateVolumeText(musicVolumeText, musicVolume);
        }

        if (soundSlider != null)
        {
            float soundVolume = PlayerPrefs.GetFloat("SoundVolume", defaultSoundVolume);
            soundSlider.value = soundVolume;

            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.SetSoundVolume(soundVolume);
            }

            UpdateAllPlayerAudioControllers(soundVolume);
            UpdateVolumeText(soundVolumeText, soundVolume);
        }

        if (debugMode)
            Debug.Log("[OptionsMenu] Settings loaded from PlayerPrefs");
    }

    private void SaveSettings()
    {
        PlayerPrefs.Save();

        if (debugMode)
            Debug.Log("[OptionsMenu] Settings saved to PlayerPrefs");
    }

    #endregion

    #region Button Actions

    public void BackToMainMenu()
    {
        SaveSettings();

        if (canvasManager != null)
        {
            canvasManager.HideOptionsMenu();
        }
        else
        {
            gameObject.SetActive(false);
        }

        if (debugMode)
            Debug.Log("[OptionsMenu] Returned to main menu and saved settings");
    }

    public void ResetToDefaults()
    {
        if (debugMode)
            Debug.Log("[OptionsMenu] Resetting settings to defaults");

        if (musicSlider != null)
        {
            musicSlider.value = defaultMusicVolume;
            PlayerPrefs.SetFloat("MusicVolume", defaultMusicVolume);
        }

        if (soundSlider != null)
        {
            soundSlider.value = defaultSoundVolume;
            PlayerPrefs.SetFloat("SoundVolume", defaultSoundVolume);

            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.SetSoundVolume(defaultSoundVolume);
            }
        }

        SaveSettings();
        PlayTestSound();

        if (debugMode)
            Debug.Log("[OptionsMenu] Settings reset to defaults");
    }

    #endregion

    #region Public Methods

    public void RefreshSettings()
    {
        LoadSettings();

        if (debugMode)
            Debug.Log("[OptionsMenu] Settings refreshed");
    }

    public void SetMusicVolume(float volume)
    {
        volume = Mathf.Clamp01(volume);

        if (musicSlider != null)
        {
            musicSlider.value = volume;
        }
        else
        {
            ApplyMusicVolume(volume);
            PlayerPrefs.SetFloat("MusicVolume", volume);
        }

        if (debugMode)
            Debug.Log($"[OptionsMenu] Music volume set programmatically to: {volume:F2}");
    }

    public void SetSoundVolume(float volume)
    {
        volume = Mathf.Clamp01(volume);

        if (soundSlider != null)
        {
            soundSlider.value = volume;
        }
        else
        {
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.SetSoundVolume(volume);
            }
            else
            {
                PlayerPrefs.SetFloat("SoundVolume", volume);
            }

            UpdateAllPlayerAudioControllers(volume);
        }

        if (debugMode)
            Debug.Log($"[OptionsMenu] Sound volume set programmatically to: {volume:F2}");
    }

    public float GetMusicVolume()
    {
        return PlayerPrefs.GetFloat("MusicVolume", defaultMusicVolume);
    }

    public float GetSoundVolume()
    {
        return PlayerPrefs.GetFloat("SoundVolume", defaultSoundVolume);
    }

    #endregion

    #region Debug Methods

    [ContextMenu("Test Music Volume")]
    public void TestMusicVolume()
    {
        if (debugMode)
        {
            Debug.Log("=== MUSIC VOLUME TEST ===");

            AudioSource[] musicSources = FindObjectsOfType<AudioSource>();
            int musicSourceCount = 0;

            foreach (AudioSource source in musicSources)
            {
                if (IsMusicSource(source))
                {
                    musicSourceCount++;
                    Debug.Log($"Music Source: {source.gameObject.name} - Volume: {source.volume:F2} - Playing: {source.isPlaying}");
                }
            }

            Debug.Log($"Total Music Sources Found: {musicSourceCount}");
            Debug.Log($"Current Music Volume Setting: {GetMusicVolume():F2}");
            Debug.Log("=== END MUSIC TEST ===");
        }
    }

    [ContextMenu("Test Sound Volume")]
    public void TestSoundVolume()
    {
        if (debugMode)
        {
            Debug.Log("=== SOUND VOLUME TEST ===");
            Debug.Log($"Current Sound Volume Setting: {GetSoundVolume():F2}");

            if (SoundManager.Instance != null)
            {
                Debug.Log($"SoundManager Current Volume: {SoundManager.Instance.GetCurrentSoundVolume():F2}");
                SoundManager.Instance.LogAudioStatus();
            }
            else
            {
                Debug.LogWarning("SoundManager not found!");
            }

            PlayerAudioController[] controllers = FindObjectsOfType<PlayerAudioController>();
            Debug.Log($"PlayerAudioControllers Found: {controllers.Length}");

            Debug.Log("=== END SOUND TEST ===");
        }

        PlayTestSound();
    }

    [ContextMenu("Reset All Settings")]
    public void ForceResetAllSettings()
    {
        PlayerPrefs.DeleteKey("MusicVolume");
        PlayerPrefs.DeleteKey("SoundVolume");
        PlayerPrefs.Save();

        LoadSettings();

        Debug.Log("[OptionsMenu] All audio settings force reset");
    }

    #endregion
}