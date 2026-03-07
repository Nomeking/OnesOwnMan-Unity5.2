using UnityEngine;
using TMPro;
using System.Collections;

public class LifeCounterUI : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("The TextMeshPro component that displays the life count")]
    public TextMeshProUGUI lifeCountText;

    [Header("Display Settings")]
    [Tooltip("Prefix text before the number (e.g., 'x' for 'x3')")]
    public string lifePrefix = "x";

    [Tooltip("Color when player has multiple lives")]
    public Color normalColor = Color.white;

    [Tooltip("Color when player has 1 life left")]
    public Color warningColor = Color.yellow;

    [Tooltip("Color when player has 0 lives")]
    public Color dangerColor = Color.red;

    [Header("Animation Settings")]
    [Tooltip("Enable life loss animation")]
    public bool enableLossAnimation = true;

    [Tooltip("Duration of the life loss flash animation")]
    public float flashDuration = 0.5f;

    [Tooltip("Number of flashes when losing a life")]
    public int flashCount = 3;

    [Tooltip("Scale effect when losing a life")]
    public float lossScaleMultiplier = 1.3f;

    [Tooltip("Duration of scale animation")]
    public float scaleDuration = 0.4f;

    [Header("Debug")]
    [Tooltip("Show debug messages")]
    public bool debugMode = false;

    private Vector3 originalScale;
    private bool isAnimating = false;

    #region Unity Lifecycle

    private void Awake()
    {
        if (lifeCountText == null)
        {
            lifeCountText = GetComponent<TextMeshProUGUI>();
            if (lifeCountText == null)
            {
                lifeCountText = GetComponentInChildren<TextMeshProUGUI>();
            }
        }

        if (lifeCountText != null)
        {
            originalScale = lifeCountText.transform.localScale;
        }
        else if (debugMode)
        {
            Debug.LogError("[LifeCounterUI] No TextMeshProUGUI component found!");
        }
    }

    private void Start()
    {
        SubscribeToLifeSystem();
        UpdateLifeDisplay();

        if (debugMode)
            Debug.Log("[LifeCounterUI] Initialized");
    }

    private void OnEnable()
    {
        SubscribeToLifeSystem();
        UpdateLifeDisplay();
    }

    private void OnDisable()
    {
        UnsubscribeFromLifeSystem();
    }

    private void OnDestroy()
    {
        UnsubscribeFromLifeSystem();
    }

    #endregion

    #region Life System Integration

    private void SubscribeToLifeSystem()
    {
        if (LifeSystem.Instance != null)
        {
            LifeSystem.Instance.OnLivesChanged -= OnLivesChanged;
            LifeSystem.Instance.OnLifeLost -= OnLifeLost;

            LifeSystem.Instance.OnLivesChanged += OnLivesChanged;
            LifeSystem.Instance.OnLifeLost += OnLifeLost;

            if (debugMode)
                Debug.Log("[LifeCounterUI] Subscribed to LifeSystem events");
        }
        else if (debugMode)
        {
            Debug.LogWarning("[LifeCounterUI] LifeSystem.Instance not found!");
        }
    }

    private void UnsubscribeFromLifeSystem()
    {
        if (LifeSystem.Instance != null)
        {
            LifeSystem.Instance.OnLivesChanged -= OnLivesChanged;
            LifeSystem.Instance.OnLifeLost -= OnLifeLost;

            if (debugMode)
                Debug.Log("[LifeCounterUI] Unsubscribed from LifeSystem events");
        }
    }

    #endregion

    #region Event Handlers

    private void OnLivesChanged(int newLifeCount)
    {
        if (debugMode)
            Debug.Log($"[LifeCounterUI] Lives changed to: {newLifeCount}");

        UpdateLifeDisplay();
    }

    private void OnLifeLost()
    {
        if (debugMode)
            Debug.Log("[LifeCounterUI] Life lost, playing animation");

        if (enableLossAnimation && !isAnimating)
        {
            StartCoroutine(PlayLifeLossAnimation());
        }
    }

    #endregion

    #region Display Updates

    public void UpdateLifeDisplay()
    {
        if (lifeCountText == null)
        {
            if (debugMode)
                Debug.LogError("[LifeCounterUI] lifeCountText is null!");
            return;
        }

        int currentLives = LifeSystem.Instance != null ? LifeSystem.Instance.CurrentLives : 0;

        lifeCountText.text = lifePrefix + currentLives.ToString();

        UpdateLifeColor(currentLives);

        if (debugMode)
            Debug.Log($"[LifeCounterUI] Updated display: {lifeCountText.text}");
    }

    private void UpdateLifeColor(int lifeCount)
    {
        if (lifeCountText == null) return;

        Color targetColor;

        if (lifeCount <= 0)
        {
            targetColor = dangerColor;
        }
        else if (lifeCount == 1)
        {
            targetColor = warningColor;
        }
        else
        {
            targetColor = normalColor;
        }

        lifeCountText.color = targetColor;
    }

    #endregion

    #region Animations

    private IEnumerator PlayLifeLossAnimation()
    {
        isAnimating = true;

        if (flashCount > 0)
        {
            yield return StartCoroutine(FlashAnimation());
        }

        yield return StartCoroutine(ScaleAnimation());

        isAnimating = false;

        if (debugMode)
            Debug.Log("[LifeCounterUI] Life loss animation completed");
    }

    private IEnumerator FlashAnimation()
    {
        if (lifeCountText == null) yield break;

        Color originalColor = lifeCountText.color;
        float flashInterval = flashDuration / (flashCount * 2);

        for (int i = 0; i < flashCount; i++)
        {
            lifeCountText.color = dangerColor;
            yield return new WaitForSeconds(flashInterval);

            lifeCountText.color = originalColor;
            yield return new WaitForSeconds(flashInterval);
        }

        UpdateLifeDisplay();
    }

    private IEnumerator ScaleAnimation()
    {
        if (lifeCountText == null) yield break;

        Transform textTransform = lifeCountText.transform;
        Vector3 targetScale = originalScale * lossScaleMultiplier;

        float elapsedTime = 0f;
        while (elapsedTime < scaleDuration / 2)
        {
            float progress = elapsedTime / (scaleDuration / 2);
            textTransform.localScale = Vector3.Lerp(originalScale, targetScale, progress);
            elapsedTime += Time.unscaledDeltaTime;
            yield return null;
        }

        elapsedTime = 0f;
        while (elapsedTime < scaleDuration / 2)
        {
            float progress = elapsedTime / (scaleDuration / 2);
            textTransform.localScale = Vector3.Lerp(targetScale, originalScale, progress);
            elapsedTime += Time.unscaledDeltaTime;
            yield return null;
        }

        textTransform.localScale = originalScale;
    }

    #endregion

    #region Public Methods

    public void RefreshDisplay()
    {
        SubscribeToLifeSystem();
        UpdateLifeDisplay();

        if (debugMode)
            Debug.Log("[LifeCounterUI] Display refreshed manually");
    }

    public void SetCustomText(string customText)
    {
        if (lifeCountText != null)
        {
            lifeCountText.text = customText;
        }
    }

    public void ResetScale()
    {
        if (lifeCountText != null)
        {
            lifeCountText.transform.localScale = originalScale;
        }
    }

    #endregion

    #region Debug Methods

    [ContextMenu("Test Life Loss Animation")]
    public void TestLifeLossAnimation()
    {
        if (enableLossAnimation && !isAnimating)
        {
            StartCoroutine(PlayLifeLossAnimation());
        }
    }

    [ContextMenu("Test: Set 3 Lives")]
    public void TestSet3Lives()
    {
        SetCustomText("x3");
        UpdateLifeColor(3);
    }

    [ContextMenu("Test: Set 1 Life")]
    public void TestSet1Life()
    {
        SetCustomText("x1");
        UpdateLifeColor(1);
    }

    [ContextMenu("Test: Set 0 Lives")]
    public void TestSet0Lives()
    {
        SetCustomText("x0");
        UpdateLifeColor(0);
    }

    #endregion
}