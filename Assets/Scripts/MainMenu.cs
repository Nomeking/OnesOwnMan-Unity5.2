using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class MainMenu : MonoBehaviour
{
    [Header("UI Panels")]
    public GameObject mainMenuPanel;
    public GameObject optionsPanel;

    [Header("Buttons")]
    public Button playButton;
    public Button optionsButton;
    public Button quitButton;
    public Button backButton;

    [Header("Options")]
    public Slider musicSlider;
    public Slider soundSlider;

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
        ShowMainMenu();
        ConnectToSoundManager();
        LoadSettings();
    }

    private void SetupButtonListeners()
    {
        if (playButton != null)
        {
            playButton.onClick.RemoveAllListeners();
            playButton.onClick.AddListener(OnPlayClicked);
            AddButtonSounds(playButton);
        }

        if (optionsButton != null)
        {
            optionsButton.onClick.RemoveAllListeners();
            optionsButton.onClick.AddListener(OnOptionsClicked);
            AddButtonSounds(optionsButton);
        }

        if (quitButton != null)
        {
            quitButton.onClick.RemoveAllListeners();
            quitButton.onClick.AddListener(OnQuitClicked);
            AddButtonSounds(quitButton);
        }

        if (backButton != null)
        {
            backButton.onClick.RemoveAllListeners();
            backButton.onClick.AddListener(OnBackClicked);
            AddButtonSounds(backButton);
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

    private void ConnectToSoundManager()
    {
        if (SoundManager.Instance == null)
        {
            SoundManager soundManager = FindObjectOfType<SoundManager>();
            if (soundManager == null)
            {
                GameObject soundManagerObj = new GameObject("SoundManager");
                soundManagerObj.AddComponent<SoundManager>();
                DontDestroyOnLoad(soundManagerObj);
            }
        }
    }

    #region Button Callbacks

    private void OnPlayClicked()
    {
        Debug.Log("Play button clicked!");
        StartCoroutine(StartGameWithFade());
    }

    private IEnumerator StartGameWithFade()
    {
        if (UIManager.Instance != null && UIManager.Instance.sceneFader != null)
        {
            yield return StartCoroutine(UIManager.Instance.sceneFader.Fade(SceneFader.FadeDirection.In));
        }
        else
        {
            yield return new WaitForSeconds(0.5f);
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.StartNewGame();
        }
        else
        {
            SceneManager.LoadScene("Level_1");
        }
    }

    private void OnOptionsClicked()
    {
        ShowOptionsMenu();
    }

    private void OnBackClicked()
    {
        ShowMainMenu();
        SaveSettings();
    }

    private void OnQuitClicked()
    {
        SaveSettings();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    #endregion

    #region UI Management

    private void ShowMainMenu()
    {
        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(true);

        if (optionsPanel != null)
            optionsPanel.SetActive(false);
    }

    private void ShowOptionsMenu()
    {
        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(false);

        if (optionsPanel != null)
            optionsPanel.SetActive(true);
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
            if (source.gameObject.name.Contains("Music") || source.gameObject.GetComponent<RandomMusicPlayer>() != null)
            {
                source.volume = value;
            }
        }

        PlayerPrefs.SetFloat("MusicVolume", value);
    }

    private void OnSoundVolumeChanged(float value)
    {
        if (audioSource != null)
        {
            audioSource.volume = value;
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
}