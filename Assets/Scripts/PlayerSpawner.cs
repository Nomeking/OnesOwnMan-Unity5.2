using UnityEngine;
using System.Collections;

public class PlayerSpawner : MonoBehaviour
{
    [Header("Player Spawning")]
    [Tooltip("Drag your player prefab here from the Project window")]
    public GameObject playerPrefab;

    [Header("Spawn Settings")]
    [Tooltip("Fine-tune spawn position relative to this GameObject")]
    public Vector3 spawnOffset = Vector3.zero;

    [Header("Respawn Effects")]
    [Tooltip("Duration of fade effect when respawning (in seconds)")]
    [Range(0.1f, 3f)]
    public float respawnFadeDuration = 0.8f;

    [Tooltip("Delay before starting respawn sequence after death (in seconds)")]
    [Range(0.1f, 5f)]
    public float respawnDelay = 2f;

    [Tooltip("Should we use fade effects when respawning?")]
    public bool useFadeEffect = true;

    [Header("Visual Feedback")]
    [Tooltip("Show spawn point in Scene view for easy positioning")]
    public bool showSpawnGizmo = true;

    [Tooltip("Color of spawn point visualization")]
    public Color gizmoColor = Color.green;

    [Tooltip("Size of spawn point gizmo")]
    public float gizmoSize = 1f;

    [Header("Debug")]
    [Tooltip("Show detailed debug messages in Console")]
    public bool debugMode = false;

    public static PlayerSpawner activeSpawner;
    private static bool isRespawning = false;
    private static bool isDeathRespawn = false;

    #region Unity Lifecycle

    private void Awake()
    {
        activeSpawner = this;

        if (debugMode)
            Debug.Log($"[PlayerSpawner] Registered spawner in scene: {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
    }

    private void Start()
    {
        if (isRespawning && isDeathRespawn)
        {
            if (debugMode)
                Debug.Log("[PlayerSpawner] Handling DEATH respawn sequence");

            StartCoroutine(HandleRespawnSequence());
        }
        else
        {
            if (debugMode)
            {
                if (isRespawning)
                    Debug.Log("[PlayerSpawner] Scene transition detected - NOT spawning (letting scene player handle this)");
                else
                    Debug.Log("[PlayerSpawner] Normal scene load - using existing scene player");
            }
        }
    }

    #endregion

    #region Spawning Methods

    public GameObject SpawnPlayer(bool resetStats = true)
    {
        if (playerPrefab == null)
        {
            Debug.LogError($"[PlayerSpawner] No player prefab assigned to spawner in {gameObject.name}!");
            return null;
        }

        Vector3 spawnPosition = transform.position + spawnOffset;

        if (isRespawning && isDeathRespawn)
        {
            CleanupExistingPlayer();
        }

        GameObject newPlayer = Instantiate(playerPrefab, spawnPosition, Quaternion.identity);

        SetupPlayerForTransitions(newPlayer);

        if (resetStats && isDeathRespawn)
        {
            ResetPlayerStats(newPlayer);
        }

        if (debugMode)
            Debug.Log($"[PlayerSpawner] Spawned player at {spawnPosition} in scene {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");

        return newPlayer;
    }

    private void SetupPlayerForTransitions(GameObject player)
    {
        PlayerController playerController = player.GetComponent<PlayerController>();
        if (playerController != null)
        {
            player.tag = "Player";

            PlayerController.Instance = playerController;

            player.SetActive(true);

            if (debugMode)
                Debug.Log("[PlayerSpawner] Player properly configured for transitions");
        }
    }

    private void ResetPlayerStats(GameObject player)
    {
        PlayerController playerController = player.GetComponent<PlayerController>();
        if (playerController != null)
        {
            StartCoroutine(DelayedStatsReset(playerController));
        }
    }

    private IEnumerator DelayedStatsReset(PlayerController playerController)
    {
        yield return new WaitForEndOfFrame();

        if (playerController != null)
        {
            playerController.ResetPlayerStats();

            if (debugMode)
                Debug.Log("[PlayerSpawner] Player stats reset to full HP and Mana");
        }
    }

    private void CleanupExistingPlayer()
    {
        PlayerController[] existingPlayers = FindObjectsOfType<PlayerController>();

        foreach (PlayerController player in existingPlayers)
        {
            if (debugMode)
                Debug.Log($"[PlayerSpawner] Cleaning up existing player: {player.gameObject.name}");

            player.StopAllCoroutines();

            try
            {
                if (player.onPlayerDeathCallback != null)
                {
                    System.Delegate[] subscribers = player.onPlayerDeathCallback.GetInvocationList();
                    foreach (var subscriber in subscribers)
                    {
                        player.onPlayerDeathCallback -= (PlayerController.OnPlayerDeathDelegate)subscriber;
                    }
                }

                if (player.onHpChangedCallback != null)
                {
                    System.Delegate[] subscribers = player.onHpChangedCallback.GetInvocationList();
                    foreach (var subscriber in subscribers)
                    {
                        player.onHpChangedCallback -= (PlayerController.OnHpChangedDelegate)subscriber;
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[PlayerSpawner] Error during event cleanup: {e.Message}");
            }

            DestroyImmediate(player.gameObject);
        }

        PlayerController.Instance = null;

        if (debugMode)
            Debug.Log("[PlayerSpawner] Player cleanup completed");
    }

    #endregion

    #region Respawn System

    public static void InitiateDeathRespawn(string targetScene = "")
    {
        if (isRespawning)
        {
            Debug.LogWarning("[PlayerSpawner] Respawn already in progress!");
            return;
        }

        isRespawning = true;
        isDeathRespawn = true;

        if (activeSpawner != null && activeSpawner.debugMode)
            Debug.Log($"[PlayerSpawner] Initiating DEATH respawn sequence. Target scene: {(string.IsNullOrEmpty(targetScene) ? "Current" : targetScene)}");

        if (activeSpawner != null)
        {
            activeSpawner.StartCoroutine(activeSpawner.ExecuteRespawn(targetScene));
        }
        else
        {
            Debug.LogWarning("[PlayerSpawner] No active spawner found! Using fallback respawn.");
            ResetRespawnSystem();
        }
    }

    private IEnumerator ExecuteRespawn(string targetScene)
    {
        yield return new WaitForSeconds(respawnDelay);

        if (useFadeEffect && UIManager.Instance != null && UIManager.Instance.sceneFader != null)
        {
            yield return StartCoroutine(UIManager.Instance.sceneFader.Fade(SceneFader.FadeDirection.In));
        }
        else
        {
            yield return new WaitForSeconds(respawnFadeDuration);
        }

        if (!string.IsNullOrEmpty(targetScene))
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(targetScene);
        }
        else
        {
            string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            UnityEngine.SceneManagement.SceneManager.LoadScene(currentScene);
        }
    }

    private IEnumerator HandleRespawnSequence()
    {
        if (debugMode)
            Debug.Log("[PlayerSpawner] Handling DEATH respawn sequence in new scene");

        if (useFadeEffect && UIManager.Instance != null && UIManager.Instance.sceneFader != null)
        {
            var sceneFader = UIManager.Instance.sceneFader;
            var fadeImage = sceneFader.GetComponent<UnityEngine.UI.Image>();
            if (fadeImage != null)
            {
                fadeImage.enabled = true;
                fadeImage.color = new Color(fadeImage.color.r, fadeImage.color.g, fadeImage.color.b, 1f);
            }
        }

        SpawnPlayer(true);

        yield return new WaitForEndOfFrame();
        yield return new WaitForSeconds(0.2f);

        if (useFadeEffect && UIManager.Instance != null && UIManager.Instance.sceneFader != null)
        {
            yield return StartCoroutine(UIManager.Instance.sceneFader.Fade(SceneFader.FadeDirection.Out));
        }
        else
        {
            yield return new WaitForSeconds(0.5f);
        }

        ResetRespawnSystem();

        if (debugMode)
            Debug.Log("[PlayerSpawner] DEATH respawn sequence completed - transitions should now work normally");
    }

    #endregion

    #region Static Utility Methods

    public static PlayerSpawner GetActiveSpawner()
    {
        return activeSpawner;
    }

    public static bool IsRespawning()
    {
        return isRespawning;
    }

    public static bool IsDeathRespawn()
    {
        return isDeathRespawn;
    }

    public static void ResetRespawnSystem()
    {
        isRespawning = false;
        isDeathRespawn = false;

        if (activeSpawner != null && activeSpawner.debugMode)
            Debug.Log("[PlayerSpawner] Respawn system reset - normal transitions enabled");
    }

    public static void InitiateRespawn(string targetScene = "")
    {
        InitiateDeathRespawn(targetScene);
    }

    #endregion

    #region Scene Integration

    public static void OnSceneLoadComplete()
    {
        if (!isDeathRespawn)
        {
            ResetRespawnSystem();
        }

        if (activeSpawner != null && activeSpawner.debugMode)
            Debug.Log($"[PlayerSpawner] Scene load complete: {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}, isDeathRespawn: {isDeathRespawn}");
    }

    #endregion

    #region Visual Gizmos

    private void OnDrawGizmos()
    {
        if (!showSpawnGizmo) return;

        Vector3 spawnPos = transform.position + spawnOffset;

        Gizmos.color = gizmoColor;
        Gizmos.DrawWireSphere(spawnPos, gizmoSize * 0.5f);
        Gizmos.DrawLine(spawnPos, spawnPos + Vector3.up * gizmoSize);

        Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 0.3f);
        Gizmos.DrawCube(spawnPos, new Vector3(gizmoSize * 0.8f, gizmoSize * 1.6f, gizmoSize * 0.8f));
    }

    private void OnDrawGizmosSelected()
    {
        if (!showSpawnGizmo) return;

        Vector3 spawnPos = transform.position + spawnOffset;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(spawnPos, gizmoSize * 0.7f);

        Gizmos.color = new Color(1f, 1f, 0f, 0.2f);
        Gizmos.DrawSphere(spawnPos, gizmoSize);

#if UNITY_EDITOR
        UnityEditor.Handles.Label(
            spawnPos + Vector3.up * (gizmoSize + 0.5f),
            $"DEATH RESPAWN POINT\n{gameObject.name}\nPos: {spawnPos}\nScene: {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}"
        );
#endif
    }

    #endregion

    #region Editor Helper Methods

    [ContextMenu("Test Spawn Player")]
    public void TestSpawnPlayer()
    {
        if (Application.isPlaying)
        {
            SpawnPlayer(true);
        }
        else
        {
            Debug.Log($"[PlayerSpawner] Would spawn player at: {transform.position + spawnOffset}");
        }
    }

    [ContextMenu("Log Spawner Info")]
    public void LogSpawnerInfo()
    {
        Debug.Log($"[PlayerSpawner] === SPAWNER INFO ===");
        Debug.Log($"Name: {gameObject.name}");
        Debug.Log($"Scene: {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
        Debug.Log($"Position: {transform.position}");
        Debug.Log($"Spawn Position: {transform.position + spawnOffset}");
        Debug.Log($"Has Player Prefab: {playerPrefab != null}");
        Debug.Log($"Is Respawning: {isRespawning}");
        Debug.Log($"Is Death Respawn: {isDeathRespawn}");
    }

    #endregion
}