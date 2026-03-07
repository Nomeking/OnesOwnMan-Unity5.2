using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Game State")]
    public bool gameIsPaused = false;
    public bool playerIsDead = false;
    public bool isInMainMenu = true;
    public bool isGameOver = false;

    [Header("Scene Management")]
    public string transitionedFromScene;
    private string mainMenuSceneName = "ParallaxMenu";

    [Header("Death Settings")]
    public float respawnDelay = 2f; // Short delay before respawn
    public float playerSpawnCheckDelay = 1f;

    [Header("UI References")]
    private CanvasManager canvasManager;

    [Header("Debug")]
    public bool debugMode = false;

    private void Awake()
    {
        // Enhanced singleton
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (debugMode)
            Debug.Log("[GameManager] Instance created and set to DontDestroyOnLoad");
    }

    private void Start()
    {
        // Check if we're in main menu
        isInMainMenu = SceneManager.GetActiveScene().name == mainMenuSceneName;

        if (!isInMainMenu)
        {
            SetupGameScene();
        }

        if (debugMode)
            Debug.Log($"[GameManager] Started. In main menu: {isInMainMenu}");
    }

    private void Update()
    {
        // Only handle pause in game scenes, not main menu, and not during game over
        if (!isInMainMenu && !playerIsDead && !isGameOver && Input.GetKeyDown(KeyCode.Escape))
        {
            if (gameIsPaused)
                ResumeGame();
            else
                PauseGame();
        }
    }

    #region Scene Setup

    private void SetupGameScene()
    {
        StartCoroutine(DelayedGameSetup());
    }

    private IEnumerator DelayedGameSetup()
    {
        // Wait a frame for everything to initialize
        yield return new WaitForEndOfFrame();

        // Find Canvas Manager
        canvasManager = FindObjectOfType<CanvasManager>();

        // Subscribe to life system events
        if (LifeSystem.Instance != null)
        {
            LifeSystem.Instance.OnGameOver -= HandleGameOver;
            LifeSystem.Instance.OnGameOver += HandleGameOver;

            if (debugMode)
                Debug.Log("[GameManager] Subscribed to LifeSystem events");
        }

        // Reset game state
        gameIsPaused = false;
        playerIsDead = false;
        isGameOver = false;
        Time.timeScale = 1f;

        // Wait for PlayerSpawner to spawn player, then subscribe to events
        yield return StartCoroutine(WaitForPlayerAndSubscribe());

        if (debugMode)
            Debug.Log("[GameManager] Game scene setup complete with PlayerSpawner integration");
    }

    /// <summary>
    /// Wait for PlayerSpawner to create player, then subscribe to death events
    /// FIXED: Ensure LifeSystem subscribes too
    /// </summary>
    private IEnumerator WaitForPlayerAndSubscribe()
    {
        int attempts = 0;
        while (PlayerController.Instance == null && attempts < 100) // Max 10 seconds
        {
            yield return new WaitForSeconds(0.1f);
            attempts++;
        }

        if (PlayerController.Instance != null)
        {
            // Subscribe to player death event
            PlayerController.Instance.onPlayerDeathCallback -= OnPlayerDeath;
            PlayerController.Instance.onPlayerDeathCallback += OnPlayerDeath;

            // FIXED: Ensure LifeSystem also subscribes to the new player
            if (LifeSystem.Instance != null)
            {
                // Force LifeSystem to reestablish connection with new player
                LifeSystem.Instance.ForceReconnectToPlayer();
            }

            // FIXED: Give enemies time to find the new player
            yield return new WaitForSeconds(0.2f);

            if (debugMode)
                Debug.Log("[GameManager] Successfully subscribed to PlayerController death events and connected LifeSystem");
        }
        else
        {
            Debug.LogError("[GameManager] Failed to find PlayerController after PlayerSpawner attempts!");
        }
    }

    #endregion

    #region Pause System

    public void PauseGame()
    {
        if (playerIsDead || isInMainMenu || isGameOver) return;

        gameIsPaused = true;
        Time.timeScale = 0f;

        if (canvasManager != null)
        {
            canvasManager.ShowPauseMenu();
        }

        // Stop player input
        if (PlayerController.Instance != null)
            PlayerController.Instance.pState.cutscene = true;

        if (debugMode)
            Debug.Log("[GameManager] Game paused");
    }

    public void ResumeGame()
    {
        gameIsPaused = false;
        Time.timeScale = 1f;

        if (canvasManager != null)
        {
            canvasManager.HidePauseMenu();
        }

        // Restore player input
        if (PlayerController.Instance != null && !playerIsDead)
            PlayerController.Instance.pState.cutscene = false;

        if (debugMode)
            Debug.Log("[GameManager] Game resumed");
    }

    #endregion

    #region Death and Life System Integration

    private void OnPlayerDeath()
    {
        if (playerIsDead) return; // Prevent multiple calls

        if (debugMode)
            Debug.Log("[GameManager] Player died!");

        playerIsDead = true;

        // Start respawn process after short delay
        StartCoroutine(HandlePlayerDeathSequence());
    }

    /// <summary>
    /// Handle player death - either restart level or trigger game over
    /// </summary>
    private IEnumerator HandlePlayerDeathSequence()
    {
        // Ensure normal time scale
        Time.timeScale = 1f;

        // Wait for death animation to play
        yield return new WaitForSeconds(respawnDelay);

        // Check if player has lives remaining (LifeSystem handles life loss automatically)
        if (LifeSystem.Instance != null && LifeSystem.Instance.HasLivesRemaining)
        {
            // Player has lives - restart current level
            if (debugMode)
                Debug.Log("[GameManager] Player has lives remaining, restarting level");

            RestartCurrentLevel();
        }
        // If no lives remaining, LifeSystem will call HandleGameOver automatically
    }

    /// <summary>
    /// Handle game over (called by LifeSystem when all lives are lost)
    /// </summary>
    public void HandleGameOver()
    {
        if (isGameOver) return; // Prevent multiple calls

        if (debugMode)
            Debug.Log("[GameManager] Handling game over - all lives lost");

        isGameOver = true;
        playerIsDead = true;

        // Show game over screen
        if (canvasManager != null)
        {
            canvasManager.ShowGameOverScreen();
        }

        // Keep normal time scale so UI works
        Time.timeScale = 1f;
    }

    /// <summary>
    /// Restart current level using PlayerSpawner system (when player has lives remaining)
    /// FIXED: Use specific death respawn method
    /// </summary>
    public void RestartCurrentLevel()
    {
        if (debugMode)
            Debug.Log("[GameManager] Restarting current level with PlayerSpawner death respawn system");

        StartCoroutine(RestartCurrentLevelCoroutine());
    }

    private IEnumerator RestartCurrentLevelCoroutine()
    {
        // Reset game state
        Time.timeScale = 1f;
        playerIsDead = false;
        gameIsPaused = false;

        // Clean up current player before respawn
        if (PlayerController.Instance != null)
        {
            PlayerController.Instance.onPlayerDeathCallback -= OnPlayerDeath;
            // Let PlayerSpawner handle cleanup, don't destroy manually
        }

        // Small delay to ensure cleanup
        yield return new WaitForEndOfFrame();

        // FIXED: Use specific death respawn method
        PlayerSpawner.InitiateDeathRespawn(); // This will reload current scene and spawn player

        if (debugMode)
            Debug.Log("[GameManager] Initiated DEATH respawn sequence for current level");
    }

    /// <summary>
    /// Restart from Level_1 with full lives using PlayerSpawner system (for game over restart)
    /// FIXED: Use specific death respawn method
    /// </summary>
    public void RestartFromLevel1()
    {
        if (debugMode)
            Debug.Log("[GameManager] Restarting from Level_1 with PlayerSpawner death respawn system");

        StartCoroutine(RestartFromLevel1Coroutine());
    }

    private IEnumerator RestartFromLevel1Coroutine()
    {
        // Reset game state
        Time.timeScale = 1f;
        playerIsDead = false;
        gameIsPaused = false;
        isGameOver = false;

        // Reset life system
        if (LifeSystem.Instance != null)
        {
            LifeSystem.Instance.ResetLives();
        }

        // Clean up current player
        if (PlayerController.Instance != null)
        {
            PlayerController.Instance.onPlayerDeathCallback -= OnPlayerDeath;
            // Let PlayerSpawner handle cleanup
        }

        // Hide game over screen
        if (canvasManager != null)
        {
            canvasManager.HideGameOverScreen();
        }

        yield return new WaitForEndOfFrame();

        // FIXED: Use specific death respawn method
        PlayerSpawner.InitiateDeathRespawn("Level_1"); // This will load Level_1 and spawn player

        if (debugMode)
            Debug.Log("[GameManager] Initiated DEATH respawn sequence for Level_1");
    }

    /// <summary>
    /// LEGACY: Keep for compatibility with existing systems
    /// </summary>
    public void RestartLevel()
    {
        if (debugMode)
            Debug.Log("[GameManager] RestartLevel called (legacy method)");

        // If in game over state, restart from Level_1
        if (isGameOver || (LifeSystem.Instance != null && !LifeSystem.Instance.HasLivesRemaining))
        {
            RestartFromLevel1();
        }
        else
        {
            RestartCurrentLevel();
        }
    }

    #endregion

    #region Menu Navigation

    public void GoToMainMenu()
    {
        StartCoroutine(TransitionToMainMenu());
    }

    private IEnumerator TransitionToMainMenu()
    {
        Time.timeScale = 1f;

        // Clean up game state
        playerIsDead = false;
        gameIsPaused = false;
        isGameOver = false;
        isInMainMenu = true;

        // Reset life system
        if (LifeSystem.Instance != null)
        {
            LifeSystem.Instance.ResetLives();
        }

        // Destroy the player to ensure clean state
        if (PlayerController.Instance != null)
        {
            PlayerController.Instance.onPlayerDeathCallback -= OnPlayerDeath;
            Destroy(PlayerController.Instance.gameObject);
        }

        yield return new WaitForEndOfFrame();

        // Load main menu
        SceneManager.LoadScene(mainMenuSceneName);
    }

    public void StartNewGame()
    {
        StartCoroutine(TransitionToGame());
    }

    private IEnumerator TransitionToGame()
    {
        Time.timeScale = 1f;
        isInMainMenu = false;
        gameIsPaused = false;
        playerIsDead = false;
        isGameOver = false;

        // Reset life system for new game
        if (LifeSystem.Instance != null)
        {
            LifeSystem.Instance.ResetLives();
        }

        // Clean up any existing player
        if (PlayerController.Instance != null)
        {
            Destroy(PlayerController.Instance.gameObject);
        }

        yield return new WaitForEndOfFrame();

        // Load Level_1
        SceneManager.LoadScene("Level_1");
    }

    #endregion

    #region Scene Management

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Determine if we're in main menu
        isInMainMenu = (scene.name == mainMenuSceneName);

        if (!isInMainMenu)
        {
            // We're in a game scene - setup with PlayerSpawner integration
            SetupGameScene();
        }
        else
        {
            // We're in main menu - ensure clean state
            gameIsPaused = false;
            playerIsDead = false;
            isGameOver = false;
            Time.timeScale = 1f;
        }

        // Notify PlayerSpawner system of scene change
        PlayerSpawner.OnSceneLoadComplete();

        if (debugMode)
            Debug.Log($"[GameManager] Scene loaded: {scene.name}, isInMainMenu: {isInMainMenu}");
    }

    #endregion

    #region Utility Methods

    public bool IsGameActive()
    {
        return !isInMainMenu && !gameIsPaused && !playerIsDead && !isGameOver;
    }

    public void ResetGameState()
    {
        gameIsPaused = false;
        playerIsDead = false;
        isGameOver = false;
        Time.timeScale = 1f;

        if (debugMode)
            Debug.Log("[GameManager] Game state reset");
    }

    /// <summary>
    /// Get current life count (helper method for UI)
    /// </summary>
    public int GetCurrentLives()
    {
        return LifeSystem.Instance != null ? LifeSystem.Instance.CurrentLives : 0;
    }

    /// <summary>
    /// Check if player has lives remaining
    /// </summary>
    public bool HasLivesRemaining()
    {
        return LifeSystem.Instance != null && LifeSystem.Instance.HasLivesRemaining;
    }

    #endregion
}