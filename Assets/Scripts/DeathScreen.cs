using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;

public class DeathScreen : MonoBehaviour
{
    [Header("UI Elements")]
    public TextMeshProUGUI deathTitle;
    public TextMeshProUGUI deathMessage;
    public TextMeshProUGUI statsText;

    [Header("Buttons")]
    public Button respawnButton;
    public Button quitButton;

    [Header("Animation")]
    public CanvasGroup canvasGroup;
    public float fadeInDuration = 1f;
    public AnimationCurve fadeCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Death Messages")]
    public string[] deathTitles = new string[]
    {
        "YOU DIED",
        "DEFEATED",
        "TRY AGAIN",
        "FALLEN HERO"
    };

    public string[] deathMessages = new string[]
    {
        "The darkness claims another soul...",
        "Your journey ends here, but legends never die.",
        "Death is not the end, merely a new beginning.",
        "The shadows have consumed you.",
        "Your light fades, but hope remains."
    };

    [Header("Sound")]
    public AudioClip deathSound;
    public AudioClip buttonClickSound;
    public AudioClip buttonHoverSound;
    private AudioSource audioSource;

    [Header("Debug")]
    public bool debugMode = true;

    private void Awake()
    {
        Debug.Log("=== DEATHSCREEN AWAKE ===");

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
            }
        }

        Debug.Log("=== DEATHSCREEN AWAKE COMPLETE ===");
    }

    private void Start()
    {
        Debug.Log("=== DEATHSCREEN START ===");

        SetupButtonListeners();
        canvasGroup.alpha = 0;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        Debug.Log("=== DEATHSCREEN START COMPLETE ===");
    }

    private void SetupButtonListeners()
    {
        Debug.Log("=== SETTING UP BUTTON LISTENERS ===");

        if (respawnButton != null)
        {
            Debug.Log("Respawn button found, setting up listener");
            respawnButton.onClick.RemoveAllListeners();
            respawnButton.onClick.AddListener(OnRespawnClicked);
            respawnButton.onClick.AddListener(() => Debug.Log("=== RESPAWN ONCLICK FIRED ==="));
            AddButtonSounds(respawnButton);
        }
        else
        {
            Debug.LogError("RESPAWN BUTTON IS NULL!");
        }

        if (quitButton != null)
        {
            Debug.Log("Quit button found, setting up listener");
            quitButton.onClick.RemoveAllListeners();
            quitButton.onClick.AddListener(OnQuitClicked);
            quitButton.onClick.AddListener(() => Debug.Log("=== QUIT ONCLICK FIRED ==="));
            AddButtonSounds(quitButton);
        }
        else
        {
            Debug.LogError("QUIT BUTTON IS NULL!");
        }

        Debug.Log("=== BUTTON LISTENERS SETUP COMPLETE ===");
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
        hoverEntry.callback.AddListener((data) => {
            Debug.Log("=== BUTTON HOVER DETECTED ===");
            PlayHoverSound();
        });
        trigger.triggers.Add(hoverEntry);

        button.onClick.AddListener(() => {
            Debug.Log("=== BUTTON CLICK SOUND TRIGGERED ===");
            PlayClickSound();
        });
    }

    private void OnEnable()
    {
        Debug.Log("=== DEATHSCREEN ENABLED ===");
        ShowDeathScreen();
    }

    private void ShowDeathScreen()
    {
        Debug.Log("=== SHOWING DEATH SCREEN ===");

        if (deathTitle != null && deathTitles.Length > 0)
        {
            deathTitle.text = deathTitles[Random.Range(0, deathTitles.Length)];
        }

        if (deathMessage != null && deathMessages.Length > 0)
        {
            deathMessage.text = deathMessages[Random.Range(0, deathMessages.Length)];
        }

        UpdateStats();

        if (deathSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(deathSound);
        }

        StartCoroutine(FadeIn());
    }

    private void UpdateStats()
    {
        if (statsText != null)
        {
            string stats = "";

            if (PlayerController.Instance != null)
            {
                stats += $"Final Health: {PlayerController.Instance.Health}/{PlayerController.Instance.maxHealth}\n";
            }

            if (LifeSystem.Instance != null)
            {
                stats += $"Lives Remaining: {LifeSystem.Instance.CurrentLives}\n";
            }

            statsText.text = stats;
        }
    }

    private IEnumerator FadeIn()
    {
        Debug.Log("=== STARTING FADE IN ===");

        float elapsedTime = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = true;

        while (elapsedTime < fadeInDuration)
        {
            elapsedTime += Time.unscaledDeltaTime;
            float normalizedTime = elapsedTime / fadeInDuration;
            canvasGroup.alpha = fadeCurve.Evaluate(normalizedTime);
            yield return null;
        }

        canvasGroup.alpha = 1f;
        canvasGroup.interactable = true;

        Debug.Log($"=== FADE IN COMPLETE - Alpha: {canvasGroup.alpha}, Interactable: {canvasGroup.interactable}, BlocksRaycasts: {canvasGroup.blocksRaycasts} ===");

        if (respawnButton != null)
        {
            Debug.Log($"Respawn button interactable: {respawnButton.interactable}");
            EventSystem.current.SetSelectedGameObject(respawnButton.gameObject);
        }

        if (quitButton != null)
        {
            Debug.Log($"Quit button interactable: {quitButton.interactable}");
        }

        if (EventSystem.current == null)
        {
            Debug.LogError("=== NO EVENTSYSTEM FOUND! ===");
        }
        else
        {
            Debug.Log("=== EVENTSYSTEM EXISTS ===");
        }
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

        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        onComplete?.Invoke();
    }

    private void OnRespawnClicked()
    {
        Debug.Log("=== RESPAWN BUTTON CLICKED! ===");
        Debug.Log("=== RESPAWN BUTTON CLICKED! ===");
        Debug.Log("=== RESPAWN BUTTON CLICKED! ===");

        if (debugMode)
            Debug.Log("[DeathScreen] Respawn clicked - restarting current level");

        StartCoroutine(FadeOut(() =>
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RestartCurrentLevel();
            }
            else
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }));
    }

    private void OnQuitClicked()
    {
        Debug.Log("=== QUIT BUTTON CLICKED! ===");
        Debug.Log("=== QUIT BUTTON CLICKED! ===");
        Debug.Log("=== QUIT BUTTON CLICKED! ===");

        if (debugMode)
            Debug.Log("[DeathScreen] Quit clicked");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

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

    private void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Debug.Log($"=== MOUSE CLICKED AT: {Input.mousePosition} ===");

            if (EventSystem.current != null)
            {
                var raycastResults = new System.Collections.Generic.List<RaycastResult>();
                var eventData = new PointerEventData(EventSystem.current);
                eventData.position = Input.mousePosition;
                EventSystem.current.RaycastAll(eventData, raycastResults);

                Debug.Log($"=== RAYCAST HITS: {raycastResults.Count} ===");
                foreach (var result in raycastResults)
                {
                    Debug.Log($"Hit: {result.gameObject.name}");
                }
                if (Input.GetKeyDown(KeyCode.Space))
                {
                    Debug.Log("=== FORCING RESPAWN BUTTON CLICK ===");
                    OnRespawnClicked();
                }
            }
        }
    }
}