using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class PauseMenu : MonoBehaviour
{
    [Header("Panels")]
    public GameObject pauseMainPanel;
    public GameObject optionsPanel;

    [Header("Pause Menu Buttons")]
    public Button resumeButton;
    public Button restartButton;
    public Button optionsButton;
    public Button mainMenuButton;
    public Button quitButton;

    [Header("Options")]
    public Button optionsBackButton;
    public Slider musicSlider;
    public Slider soundSlider;
    public Text musicVolumeText;
    public Text soundVolumeText;

    [Header("Sound")]
    public AudioClip buttonClickSound;
    public AudioClip buttonHoverSound;
    private AudioSource audioSource;

    private void Start()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        SetupButtonListeners();
        LoadSettings();
        ShowPauseMain();
    }

    private void SetupButtonListeners()
    {
        if (resumeButton != null)
        {
            resumeButton.onClick.RemoveAllListeners();
            resumeButton.onClick.AddListener(ResumeGame);
            AddButtonSounds(resumeButton);
        }

        if (restartButton != null)
        {
            restartButton.onClick.RemoveAllListeners();
            restartButton.onClick.AddListener(RestartLevel);
            AddButtonSounds(restartButton);
        }

        if (optionsButton != null)
        {
            optionsButton.onClick.RemoveAllListeners();
            optionsButton.onClick.AddListener(ShowOptions);
            AddButtonSounds(optionsButton);
        }

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.RemoveAllListeners();
            mainMenuButton.onClick.AddListener(GoToMainMenu);
            AddButtonSounds(mainMenuButton);
        }

        if (quitButton != null)
        {
            quitButton.onClick.RemoveAllListeners();
            quitButton.onClick.AddListener(QuitGame);
            AddButtonSounds(quitButton);
        }

        if (optionsBackButton != null)
        {
            optionsBackButton.onClick.RemoveAllListeners();
            optionsBackButton.onClick.AddListener(BackFromOptions);
            AddButtonSounds(optionsBackButton);
        }

        if (musicSlider != null)
        {
            musicSlider.onValueChanged.RemoveAllListeners();
            musicSlider.onValueChanged.AddListener(OnMusicVolumeChanged);
        }

        if (soundSlider != null)
        {
            soundSlider.onValueChanged.RemoveAllListeners();
            soundSlider.onValueChanged.AddListener(OnSoundVolumeChanged);
        }
    }

    private void AddButtonSounds(Button button)
    {
        EventTrigger trigger = button.gameObject.GetComponent<EventTrigger>();
        if (trigger == null)
        {
            trigger = button.gameObject.AddComponent<EventTrigger>();
        }

        trigger.triggers.Clear();

        EventTrigger.Entry hoverEntry = new EventTrigger.Entry();
        hoverEntry.eventID = EventTriggerType.PointerEnter;
        hoverEntry.callback.AddListener((data) => { PlayHoverSound(); });
        trigger.triggers.Add(hoverEntry);

        button.onClick.AddListener(() => PlayClickSound());
    }

    #region Panel Management

    private void ShowPauseMain()
    {
        if (pauseMainPanel != null)
            pauseMainPanel.SetActive(true);

        if (optionsPanel != null)
            optionsPanel.SetActive(false);
    }

    private void ShowOptions()
    {
        if (pauseMainPanel != null)
            pauseMainPanel.SetActive(false);

        if (optionsPanel != null)
            optionsPanel.SetActive(true);
    }

    private void BackFromOptions()
    {
        SaveSettings();
        ShowPauseMain();
    }

    #endregion

    #region Button Actions

    public void ResumeGame()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.ResumeGame();
    }

    public void RestartLevel()
    {
        SaveSettings();
        if (GameManager.Instance != null)
            GameManager.Instance.RestartLevel();
    }

    public void GoToMainMenu()
    {
        SaveSettings();
        if (GameManager.Instance != null)
            GameManager.Instance.GoToMainMenu();
    }

    public void QuitGame()
    {
        SaveSettings();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    #endregion

    #region Audio

    private void PlayClickSound()
    {
        if (buttonClickSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(buttonClickSound);
        }
        else if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySound2D("ButtonClick");
        }
    }

    private void PlayHoverSound()
    {
        if (buttonHoverSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(buttonHoverSound, 0.5f);
        }
        else if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySound2D("ButtonHover");
        }
    }

    private void OnMusicVolumeChanged(float value)
    {
        AudioSource[] musicSources = GameObject.FindObjectsOfType<AudioSource>();
        foreach (var source in musicSources)
        {
            if (source.gameObject.name.Contains("Music") ||
                source.gameObject.GetComponent<RandomMusicPlayer>() != null)
            {
                source.volume = value;
            }
        }

        if (musicVolumeText != null)
        {
            musicVolumeText.text = $"{Mathf.RoundToInt(value * 100)}%";
        }

        PlayerPrefs.SetFloat("MusicVolume", value);
    }

    private void OnSoundVolumeChanged(float value)
    {
        if (audioSource != null)
        {
            audioSource.volume = value;
        }

        if (SoundManager.Instance != null)
        {
            AudioSource sfxSource = SoundManager.Instance.GetComponent<AudioSource>();
            if (sfxSource != null)
            {
                sfxSource.volume = value;
            }
        }

        if (soundVolumeText != null)
        {
            soundVolumeText.text = $"{Mathf.RoundToInt(value * 100)}%";
        }

        PlayerPrefs.SetFloat("SoundVolume", value);
    }

    #endregion

    #region Settings

    private void LoadSettings()
    {
        if (musicSlider != null)
        {
            float musicVolume = PlayerPrefs.GetFloat("MusicVolume", 0.7f);
            musicSlider.value = musicVolume;
            OnMusicVolumeChanged(musicVolume);
        }

        if (soundSlider != null)
        {
            float soundVolume = PlayerPrefs.GetFloat("SoundVolume", 0.8f);
            soundSlider.value = soundVolume;
            OnSoundVolumeChanged(soundVolume);
        }
    }

    private void SaveSettings()
    {
        PlayerPrefs.Save();
    }

    #endregion

    private void OnEnable()
    {
        ShowPauseMain();
        LoadSettings();
    }
}