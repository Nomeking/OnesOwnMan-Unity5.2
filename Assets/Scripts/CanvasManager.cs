using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class CanvasManager : MonoBehaviour
{
    [Header("UI Panels")]
    public GameObject mainMenuPanel;
    public GameObject optionsMenuPanel;
    public GameObject gameUIPanel; // HP 
    public GameObject manaPanel;
    public GameObject pauseMenuPanel;
    public GameObject gameOverPanel; // Game Over screen
    public GameObject lifeCounterPanel; 

    [Header("Debug")]
    public bool debugMode = true; 

    private void Start()
    {
        LogAllPanelReferences();
        UpdateUIForCurrentScene();
        SceneManager.sceneLoaded += OnSceneLoaded;

        if (debugMode)
            Debug.Log("[CanvasManager] Initialized");
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void LogAllPanelReferences()
    {
        Debug.Log("=== CANVAS MANAGER PANEL REFERENCES ===");
        Debug.Log($"mainMenuPanel: {(mainMenuPanel != null ? mainMenuPanel.name : "NULL")}");
        Debug.Log($"optionsMenuPanel: {(optionsMenuPanel != null ? optionsMenuPanel.name : "NULL")}");
        Debug.Log($"gameUIPanel: {(gameUIPanel != null ? gameUIPanel.name : "NULL")}");
        Debug.Log($"manaPanel: {(manaPanel != null ? manaPanel.name : "NULL")}");
        Debug.Log($"pauseMenuPanel: {(pauseMenuPanel != null ? pauseMenuPanel.name : "NULL")}");
        Debug.Log($"gameOverPanel: {(gameOverPanel != null ? gameOverPanel.name : "NULL")}");
        Debug.Log($"lifeCounterPanel: {(lifeCounterPanel != null ? lifeCounterPanel.name : "NULL")}");
        Debug.Log("=== END PANEL REFERENCES ===");
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        UpdateUIForCurrentScene();

        if (debugMode)
            Debug.Log($"[CanvasManager] Scene loaded: {scene.name}");
    }

    private void UpdateUIForCurrentScene()
    {
        string currentScene = SceneManager.GetActiveScene().name;

        if (currentScene == "MainMenu" || currentScene == "ParallaxMenu")
        {
            ShowMainMenu();
        }
        else
        {
            ShowGameUI();
        }
    }

    public void ShowMainMenu()
    {
        Debug.Log("[CanvasManager] === SHOWING MAIN MENU ===");
        SetPanelActive("mainMenuPanel", mainMenuPanel, true);
        SetPanelActive("gameUIPanel", gameUIPanel, false);
        SetPanelActive("manaPanel", manaPanel, false);
        SetPanelActive("pauseMenuPanel", pauseMenuPanel, false);
        SetPanelActive("gameOverPanel", gameOverPanel, false);
        SetPanelActive("lifeCounterPanel", lifeCounterPanel, false);

        if (PlayerController.Instance != null)
        {
            PlayerController.Instance.gameObject.SetActive(false);
        }
    }

    public void ShowGameUI()
    {
        Debug.Log("[CanvasManager] === SHOWING GAME UI ===");
        SetPanelActive("mainMenuPanel", mainMenuPanel, false);
        SetPanelActive("gameUIPanel", gameUIPanel, true);
        SetPanelActive("manaPanel", manaPanel, true);
        SetPanelActive("pauseMenuPanel", pauseMenuPanel, false);
        SetPanelActive("gameOverPanel", gameOverPanel, false);
        SetPanelActive("lifeCounterPanel", lifeCounterPanel, true);

        if (PlayerController.Instance != null)
        {
            PlayerController.Instance.gameObject.SetActive(true);
        }
    }

    public void ShowPauseMenu()
    {
        Debug.Log("[CanvasManager] === SHOWING PAUSE MENU ===");
        SetPanelActive("pauseMenuPanel", pauseMenuPanel, true);
    }

    public void HidePauseMenu()
    {
        Debug.Log("[CanvasManager] === HIDING PAUSE MENU ===");
        SetPanelActive("pauseMenuPanel", pauseMenuPanel, false);
    }

    public void ShowGameOverScreen()
    {
        Debug.Log("[CanvasManager] === SHOWING GAME OVER SCREEN ===");

        SetPanelActive("pauseMenuPanel", pauseMenuPanel, false);
        SetPanelActive("gameUIPanel", gameUIPanel, false);
        SetPanelActive("manaPanel", manaPanel, false);
        SetPanelActive("lifeCounterPanel", lifeCounterPanel, false);
        SetPanelActive("mainMenuPanel", mainMenuPanel, false);
        SetPanelActive("optionsMenuPanel", optionsMenuPanel, false);

        SetPanelActive("gameOverPanel", gameOverPanel, true);

        Debug.Log("[CanvasManager] === GAME OVER SCREEN SETUP COMPLETE ===");
        LogCurrentPanelStates();
    }

    public void HideGameOverScreen()
    {
        Debug.Log("[CanvasManager] === HIDING GAME OVER SCREEN ===");
        SetPanelActive("gameOverPanel", gameOverPanel, false);
    }

    private void SetPanelActive(string panelName, GameObject panel, bool active)
    {
        if (panel != null)
        {
            bool wasActive = panel.activeInHierarchy;
            panel.SetActive(active);

            if (debugMode)
                Debug.Log($"[CanvasManager] {panelName}: {wasActive} -> {active} (GameObject: {panel.name})");
        }
        else
        {
            if (debugMode)
                Debug.LogWarning($"[CanvasManager] {panelName} is NULL!");
        }
    }

    [ContextMenu("Log Current Panel States")]
    public void LogCurrentPanelStates()
    {
        Debug.Log("=== CURRENT PANEL STATES ===");
        LogPanelState("mainMenuPanel", mainMenuPanel);
        LogPanelState("optionsMenuPanel", optionsMenuPanel);
        LogPanelState("gameUIPanel", gameUIPanel);
        LogPanelState("manaPanel", manaPanel);
        LogPanelState("pauseMenuPanel", pauseMenuPanel);
        LogPanelState("gameOverPanel", gameOverPanel);
        LogPanelState("lifeCounterPanel", lifeCounterPanel);
        Debug.Log("=== END PANEL STATES ===");
    }

    private void LogPanelState(string panelName, GameObject panel)
    {
        if (panel != null)
        {
            Debug.Log($"{panelName}: {(panel.activeInHierarchy ? "ACTIVE" : "INACTIVE")} (GameObject: {panel.name})");
        }
        else
        {
            Debug.Log($"{panelName}: NULL REFERENCE");
        }
    }

    public void ShowOptionsMenu()
    {
        if (optionsMenuPanel != null) optionsMenuPanel.SetActive(true);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);

        if (debugMode)
            Debug.Log("[CanvasManager] Showing options menu");
    }

    public void HideOptionsMenu()
    {
        if (optionsMenuPanel != null) optionsMenuPanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);

        if (debugMode)
            Debug.Log("[CanvasManager] Hiding options menu");
    }

    public void ShowLifeCounter()
    {
        if (lifeCounterPanel != null) lifeCounterPanel.SetActive(true);

        if (debugMode)
            Debug.Log("[CanvasManager] Showing life counter");
    }

    public void HideLifeCounter()
    {
        if (lifeCounterPanel != null) lifeCounterPanel.SetActive(false);

        if (debugMode)
            Debug.Log("[CanvasManager] Hiding life counter");
    }

    public void HideAllPanels()
    {
        Debug.Log("[CanvasManager] === HIDING ALL PANELS ===");
        SetPanelActive("mainMenuPanel", mainMenuPanel, false);
        SetPanelActive("optionsMenuPanel", optionsMenuPanel, false);
        SetPanelActive("gameUIPanel", gameUIPanel, false);
        SetPanelActive("manaPanel", manaPanel, false);
        SetPanelActive("pauseMenuPanel", pauseMenuPanel, false);
        SetPanelActive("gameOverPanel", gameOverPanel, false);
        SetPanelActive("lifeCounterPanel", lifeCounterPanel, false);
    }

    public bool IsAnyMenuOpen()
    {
        bool pauseOpen = pauseMenuPanel != null && pauseMenuPanel.activeInHierarchy;
        bool gameOverOpen = gameOverPanel != null && gameOverPanel.activeInHierarchy;
        bool optionsOpen = optionsMenuPanel != null && optionsMenuPanel.activeInHierarchy;

        return pauseOpen || gameOverOpen || optionsOpen;
    }

    public void RefreshAllUI()
    {
        UpdateUIForCurrentScene();

        if (debugMode)
            Debug.Log("[CanvasManager] Refreshed all UI components");
    }

    public void UpdateLifeCounterText(string text)
    {
        if (lifeCounterPanel != null)
        {
            var textComponent = lifeCounterPanel.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            if (textComponent != null)
            {
                textComponent.text = text;
            }
        }
    }
}