using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections;

public class GameOverUI : MonoBehaviour
{
    [Header("UI Elements")]
    [Tooltip("Main game over title text")]
    public TextMeshProUGUI gameOverTitle;

    [Tooltip("Optional subtitle/message text")]
    public TextMeshProUGUI gameOverMessage;

    [Tooltip("Play Again button (restarts from Level_1 with full lives)")]
    public Button playAgainButton;

    [Tooltip("Quit button (exits game)")]
    public Button quitButton;

    [Header("Animation")]
    [Tooltip("Canvas group for fade animations")]
    public CanvasGroup canvasGroup;

    [Tooltip("Fade in duration when showing game over")]
    public float fadeInDuration = 1f;

    [Tooltip("Animation curve for fade")]
    public AnimationCurve fadeCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Sound")]
    [Tooltip("Sound to play when game over appears")]
    public AudioClip gameOverSound;

    [Tooltip("Button click sound")]
    public AudioClip buttonClickSound;

    [Tooltip("Button hover sound")]
    public AudioClip buttonHoverSound;
    private AudioSource audioSource;

    [Header("Messages")]
    [Tooltip("Main game over title")]
    public string titleText = "GAME OVER";

    [Tooltip("Game over message")]
    public string messageText = "All lives lost! Try again?";

    [Header("Debug")]
    [Tooltip("Show debug messages")]
    public bool debugMode = true;

    #region Unity Lifecycle

    private void Awake()
    {
        Debug.Log("[GameOverUI] Awake started");

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        if (canvasGroup == null)
        {
            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = gameObject.AddComponent<CanvasGroup>();
                Debug.Log("[GameOverUI] Added CanvasGroup component");
            }
        }

        Debug.Log($"[GameOverUI] CanvasGroup found: Alpha={canvasGroup.alpha}, Interactable={canvasGroup.interactable}, BlocksRaycasts={canvasGroup.blocksRaycasts}");

        SetCanvasGroupState(0f, false, false);

        Debug.Log("[GameOverUI] Awake completed");
    }

    private void Start()
    {
        Debug.Log("[GameOverUI] Start began");

        SetupUI();
        SetupButtons();

        Debug.Log("[GameOverUI] Start completed");
    }

    private void OnEnable()
    {
        Debug.Log("[GameOverUI] OnEnable - Game Over screen is being shown");
        ShowGameOver();
    }

    #endregion

    #region UI Setup

    private void SetupUI()
    {
        if (gameOverTitle != null)
        {
            gameOverTitle.text = titleText;
        }
        else
        {
            Debug.LogWarning("[GameOverUI] gameOverTitle is null!");
        }

        if (gameOverMessage != null)
        {
            gameOverMessage.text = messageText;
        }
        else
        {
            Debug.LogWarning("[GameOverUI] gameOverMessage is null!");
        }

        if (debugMode)
            Debug.Log("[GameOverUI] UI setup complete");
    }

    private void SetupButtons()
    {
        if (playAgainButton != null)
        {
            playAgainButton.onClick.RemoveAllListeners();
            playAgainButton.onClick.AddListener(OnPlayAgainClicked);
            AddButtonSounds(playAgainButton);

            if (debugMode)
                Debug.Log("[GameOverUI] Play Again button setup complete");
        }
        else
        {
            Debug.LogError("[GameOverUI] playAgainButton is null!");
        }

        if (quitButton != null)
        {
            quitButton.onClick.RemoveAllListeners();
            quitButton.onClick.AddListener(OnQuitClicked);
            AddButtonSounds(quitButton);

            if (debugMode)
                Debug.Log("[GameOverUI] Quit button setup complete");
        }
        else
        {
            Debug.LogError("[GameOverUI] quitButton is null!");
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

    #endregion

    #region Show/Hide

    public void ShowGameOver()
    {
        if (debugMode)
            Debug.Log("[GameOverUI] ShowGameOver called");

        if (gameOverSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(gameOverSound);
        }

        StartCoroutine(FadeIn());
    }

    public void HideGameOver()
    {
        if (debugMode)
            Debug.Log("[GameOverUI] HideGameOver called");

        StartCoroutine(FadeOut(() => {
            gameObject.SetActive(false);
        }));
    }

    private IEnumerator FadeIn()
    {
        Debug.Log("[GameOverUI] Starting fade in animation");

        float elapsedTime = 0f;
        SetCanvasGroupState(0f, false, true);

        while (elapsedTime < fadeInDuration)
        {
            elapsedTime += Time.unscaledDeltaTime;
            float normalizedTime = elapsedTime / fadeInDuration;
            float alpha = fadeCurve.Evaluate(normalizedTime);

            canvasGroup.alpha = alpha;
            yield return null;
        }

        SetCanvasGroupState(1f, true, true);

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            Debug.Log("[GameOverUI] Cleared button selection - no button highlighted");
        }

        if (debugMode)
            Debug.Log("[GameOverUI] Fade in complete - Game Over is now visible and interactive");
    }

    private IEnumerator FadeOut(System.Action onComplete)
    {
        float elapsedTime = 0f;
        canvasGroup.interactable = false;

        while (elapsedTime < fadeInDuration * 0.5f)
        {
            elapsedTime += Time.unscaledDeltaTime;
            float normalizedTime = elapsedTime / (fadeInDuration * 0.5f);
            canvasGroup.alpha = 1f - fadeCurve.Evaluate(normalizedTime);
            yield return null;
        }

        SetCanvasGroupState(0f, false, false);
        onComplete?.Invoke();

        if (debugMode)
            Debug.Log("[GameOverUI] Fade out complete");
    }

    private void SetCanvasGroupState(float alpha, bool interactable, bool blocksRaycasts)
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = alpha;
            canvasGroup.interactable = interactable;
            canvasGroup.blocksRaycasts = blocksRaycasts;

            if (debugMode)
                Debug.Log($"[GameOverUI] Canvas Group: Alpha={alpha:F2}, Interactable={interactable}, BlocksRaycasts={blocksRaycasts}");
        }
    }

    #endregion

    #region Button Actions

    private void OnPlayAgainClicked()
    {
        if (debugMode)
            Debug.Log("[GameOverUI] Play Again clicked - restarting from Level_1 with full lives");

        StartCoroutine(FadeOutAndRestart());
    }

    private void OnQuitClicked()
    {
        if (debugMode)
            Debug.Log("[GameOverUI] Quit clicked");

        QuitGame();
    }

    private IEnumerator FadeOutAndRestart()
    {
        yield return StartCoroutine(FadeOut(() => { }));

        if (LifeSystem.Instance != null)
        {
            LifeSystem.Instance.RestartFromLevel1();
        }
        else
        {
            if (debugMode)
                Debug.LogWarning("[GameOverUI] LifeSystem not found, using fallback Level_1 load");

            UnityEngine.SceneManagement.SceneManager.LoadScene("Level_1");
        }
    }

    private void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        if (debugMode)
            Debug.Log("[GameOverUI] Quitting game (Editor)");
#else
        Application.Quit();
        if (debugMode)
            Debug.Log("[GameOverUI] Quitting game");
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

    #endregion

    #region Public Methods

    public void SetGameOverMessage(string message)
    {
        if (gameOverMessage != null)
        {
            gameOverMessage.text = message;
        }*
