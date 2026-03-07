using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class HeartController : MonoBehaviour
{
    PlayerController player;

    private GameObject[] hpContainers;
    private Image[] hpFills;
    public Transform hpParent;
    public GameObject hpContainerPrefab;

    [Header("Debug")]
    public bool debugMode = false;

    void Start()
    {
        StartCoroutine(WaitForPlayerAndInitialize());
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (player != null)
        {
            player.onHpChangedCallback -= UpdateHpHUD;
        }
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (debugMode)
            Debug.Log("[HeartController] Scene loaded, reconnecting to player...");

        StartCoroutine(WaitForPlayerAndInitialize());
    }

    private IEnumerator WaitForPlayerAndInitialize()
    {
        if (player != null)
        {
            player.onHpChangedCallback -= UpdateHpHUD;
            player = null;
        }

        int attempts = 0;
        while (PlayerController.Instance == null && attempts < 100)
        {
            yield return new WaitForSeconds(0.1f);
            attempts++;
        }

        if (PlayerController.Instance == null)
        {
            Debug.LogError("[HeartController] Failed to find PlayerController after 10 seconds!");
            yield break;
        }

        yield return new WaitForEndOfFrame();

        player = PlayerController.Instance;

        ClearExistingContainers();

        hpContainers = new GameObject[player.maxHealth];
        hpFills = new Image[player.maxHealth];

        if (player.onHpChangedCallback == null)
        {
            player.onHpChangedCallback = UpdateHpHUD;
        }
        else
        {
            player.onHpChangedCallback += UpdateHpHUD;
        }

        InstantiateHpContainers();
        UpdateHpHUD();

        if (debugMode)
            Debug.Log($"[HeartController] Successfully initialized with player. Health: {player.Health}/{player.maxHealth}");
    }

    private void ClearExistingContainers()
    {
        if (hpParent != null)
        {
            foreach (Transform child in hpParent)
            {
                Destroy(child.gameObject);
            }
        }

        hpContainers = null;
        hpFills = null;

        if (debugMode)
            Debug.Log("[HeartController] Cleared existing heart containers");
    }

    void SetHpContainers()
    {
        if (player == null || hpContainers == null) return;

        for (int i = 0; i < hpContainers.Length; i++)
        {
            if (i < player.maxHealth)
            {
                hpContainers[i].SetActive(true);
            }
            else
            {
                hpContainers[i].SetActive(false);
            }
        }
    }

    void SetFilledHp()
    {
        if (player == null || hpFills == null) return;

        for (int i = 0; i < hpFills.Length; i++)
        {
            if (i < player.Health)
            {
                hpFills[i].fillAmount = 1;
            }
            else
            {
                hpFills[i].fillAmount = 0;
            }
        }
    }

    void InstantiateHpContainers()
    {
        if (player == null || hpParent == null || hpContainerPrefab == null)
        {
            Debug.LogError("[HeartController] Missing references for InstantiateHpContainers");
            return;
        }

        for (int i = 0; i < player.maxHealth; i++)
        {
            GameObject temp = Instantiate(hpContainerPrefab);
            temp.transform.SetParent(hpParent, false);
            hpContainers[i] = temp;

            Transform hpFillTransform = temp.transform.Find("HpFill");
            if (hpFillTransform != null)
            {
                hpFills[i] = hpFillTransform.GetComponent<Image>();
            }
            else
            {
                Debug.LogError($"[HeartController] Could not find HpFill in heart container {i}");
            }
        }

        if (debugMode)
            Debug.Log($"[HeartController] Created {player.maxHealth} heart containers");
    }

    void UpdateHpHUD()
    {
        if (player == null || hpContainers == null || hpFills == null)
        {
            if (debugMode)
                Debug.LogWarning("[HeartController] UpdateHpHUD called but components not ready");
            return;
        }

        SetHpContainers();
        SetFilledHp();

        if (debugMode)
            Debug.Log($"[HeartController] Updated HP HUD: {player.Health}/{player.maxHealth}");
    }

    [ContextMenu("Force Refresh HP HUD")]
    public void ForceRefresh()
    {
        if (player != null)
        {
            UpdateHpHUD();
        }
        else
        {
            StartCoroutine(WaitForPlayerAndInitialize());
        }
    }
}