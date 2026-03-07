using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class LifeSystem : MonoBehaviour
{
    [Header("Life Settings")]
    [Tooltip("Maximum number of lives the player can have")]
    public int maxLives = 3;

    [Tooltip("Starting number of lives")]
    public int startingLives = 3;

    [Header("Debug")]
    [Tooltip("Show debug messages")]
    public bool debugMode = true;

    private int currentLives;

    public System.Action<int> OnLivesChanged;
    public System.Action OnLifeLost;
    public System.Action OnGameOver;

    public static LifeSystem Instance { get; private set; }

    public int CurrentLives
    {
        get { return currentLives; }
        private set
        {
            if (currentLives != value)
            {
                currentLives = Mathf.Clamp(value, 0, maxLives);
                OnLivesChanged?.Invoke(currentLives);

                if (debugMode)
                    Debug.Log($"[LifeSystem] Lives changed to: {currentLives}");
            }
        }
    }

    public bool HasLivesRemaining => currentLives > 0;
    public bool IsGameOver => currentLives <= 0;

    #region Unity Lifecycle

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        CurrentLives = startingLives;

        if (debugMode)
            Debug.Log($"[LifeSystem] Initialized with {currentLives} lives");
    }

    private void Start()
    {
        SubscribeToPlayerEvents();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        UnsubscribeFromPlayerEvents();
    }

    #endregion

    #region Life Management

    public void LoseLife()
    {
        if (currentLives <= 0)
        {
            if (debugMode)
                Debug.LogWarning("[LifeSystem] Tried to lose life but already at 0!");
            return;
        }

        CurrentLives--;
        OnLifeLost?.Invoke();

        if (debugMode)
            Debug.Log($"[LifeSystem] Life lost! Remaining: {currentLives}");

        if (currentLives <= 0)
        {
            TriggerGameOver();
        }
    }

    public void GainLife()
    {
        if (currentLives >= maxLives)
        {
            if (debugMode)
                Debug.Log("[LifeSystem] Already at max lives!");
            return;
        }

        CurrentLives++;

        if (debugMode)
            Debug.Log($"[LifeSystem] Life gained! Current: {currentLives}");
    }

    public void ResetLives()
    {
        CurrentLives = startingLives;

        if (debugMode)
            Debug.Log($"[LifeSystem] Lives reset to: {currentLives}");
    }

    public void SetLives(int amount)
    {
        CurrentLives = amount;

        if (debugMode)
            Debug.Log($"[LifeSystem] Lives set to: {currentLives}");
    }

    #endregion

    #region Game Over and Restart Logic

    private void TriggerGameOver()
    {
        if (debugMode)
            Debug.Log("[LifeSystem] GAME OVER! All lives lost.");

        OnGameOver?.Invoke();

        var canvasManager = FindObjectOfType<CanvasManager>();
        if (canvasManager != null)
        {
            canvasManager.ShowGameOverScreen();
        }
        else
        {
            if (debugMode)
                Debug.LogWarning("[LifeSystem] No CanvasManager found to show game over screen");
        }
    }

    private void RestartCurrentLevel()
    {
        if (debugMode)
            Debug.Log("[LifeSystem] Restarting current level after life loss");

        if (GameManager.Instance != null)
        {
            GameManager.Instance.RestartCurrentLevel();
        }
        else
        {
            string currentScene = SceneManager.GetActiveScene().name;
            SceneManager.LoadScene(currentScene);
        }
    }

    public void RestartFromLevel1()
    {
        if (debugMode)
            Debug.Log("[LifeSystem] Restarting from Level_1 with full lives");

        ResetLives();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.RestartFromLevel1();
        }
        else
        {
            SceneManager.LoadScene("Level_1");
        }
    }

    #endregion

    #region Player Event Integration

    public void ForceReconnectToPlayer()
    {
        if (debugMode)
            Debug.Log("[LifeSystem] Forcing reconnection to player...");

        UnsubscribeFromPlayerEvents();
        SubscribeToPlayerEvents();
    }

    private IEnumerator DelayedPlayerReconnection()
    {
        yield return new WaitForEndOfFrame();

        SubscribeToPlayerEvents();

        if (debugMode)
            Debug.Log("[LifeSystem] Reconnected to newly spawned player");
    }

    private void SubscribeToPlayerEvents()
    {
        if (PlayerController.Instance != null)
        {
            PlayerController.Instance.onPlayerDeathCallback -= OnPlayerDied;
            PlayerController.Instance.onPlayerDeathCallback += OnPlayerDied;

            if (debugMode)
                Debug.Log("[LifeSystem] Subscribed to player death events");
        }
        else if (debugMode)
        {
            Debug.Log("[LifeSystem] No PlayerController found to subscribe to");
        }
    }

    private void UnsubscribeFromPlayerEvents()
    {
        if (PlayerController.Instance != null)
        {
            PlayerController.Instance.onPlayerDeathCallback -= OnPlayerDied;

            if (debugMode)
                Debug.Log("[LifeSystem] Unsubscribed from player death events");
        }
    }

    private void OnPlayerDied()
    {
        if (debugMode)
            Debug.Log("[LifeSystem] Player died, processing life loss...");

        LoseLife();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (debugMode)
            Debug.Log($"[LifeSystem] Scene loaded: {scene.name}, reestablishing player connection");

        StartCoroutine(DelayedPlayerSubscription());
    }

    private IEnumerator DelayedPlayerSubscription()
    {
        yield return new WaitForEndOfFrame();
        SubscribeToPlayerEvents();
    }

    #endregion

    #region Debug Methods

    [ContextMenu("Debug: Lose Life")]
    public void DebugLoseLife()
    {
        LoseLife();
    }

    [ContextMenu("Debug: Gain Life")]
    public void DebugGainLife()
    {
        GainLife();
    }

    [ContextMenu("Debug: Reset Lives")]
    public void DebugResetLives()
    {
        ResetLives();
    }

    [ContextMenu("Debug: Trigger Game Over")]
    public void DebugTriggerGameOver()
    {
        CurrentLives = 0;
        TriggerGameOver();
    }

    #endregion
}