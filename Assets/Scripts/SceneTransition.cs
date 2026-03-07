using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneTransition : MonoBehaviour
{
    [SerializeField] private string transitionTo;
    [SerializeField] private Transform startPoint;
    [SerializeField] private Vector2 exitDirection;
    [SerializeField] private float exitTime;
    private bool hasTriggered = false;

    private void Start()
    {
        if (transitionTo == GameManager.Instance.transitionedFromScene)
        {
            StartCoroutine(SetupPlayerPosition());
        }

        StartCoroutine(StartSceneFade());
    }

    private IEnumerator StartSceneFade()
    {
        while (UIManager.Instance == null || UIManager.Instance.sceneFader == null)
        {
            yield return new WaitForEndOfFrame();
        }

        StartCoroutine(UIManager.Instance.sceneFader.Fade(SceneFader.FadeDirection.Out));
    }

    private IEnumerator SetupPlayerPosition()
    {
        yield return new WaitForFixedUpdate();

        if (PlayerController.Instance != null && startPoint != null)
        {
            PlayerController.Instance.GetComponent<Rigidbody2D>().velocity = Vector2.zero;

            PlayerController.Instance.transform.position = startPoint.position;

            yield return new WaitForFixedUpdate();

            StartCoroutine(PlayerController.Instance.WalkIntoNewScene(exitDirection, exitTime));
        }
    }

    private void OnTriggerEnter2D(Collider2D _other)
    {
        Debug.Log($"[SceneTransition] Something triggered: {_other.name}, Tag: {_other.tag}");

        if (_other.CompareTag("Player") && !hasTriggered)
        {
            Debug.Log("[SceneTransition] Player entered transition trigger!");
            Debug.Log($"[SceneTransition] PlayerController.Instance exists: {PlayerController.Instance != null}");
            Debug.Log($"[SceneTransition] GameManager.Instance exists: {GameManager.Instance != null}");
            Debug.Log($"[SceneTransition] Player GameObject: {_other.gameObject.name}");
            Debug.Log($"[SceneTransition] Transition target: {transitionTo}");

            hasTriggered = true;

            if (GameManager.Instance != null && PlayerController.Instance != null)
            {
                Debug.Log("[SceneTransition] Both instances found, starting transition...");

                GameManager.Instance.transitionedFromScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                PlayerController.Instance.pState.cutscene = true;

                Debug.Log($"[SceneTransition] Set transitionedFromScene to: {GameManager.Instance.transitionedFromScene}");
                Debug.Log($"[SceneTransition] Set player cutscene to: {PlayerController.Instance.pState.cutscene}");

                if (UIManager.Instance != null && UIManager.Instance.sceneFader != null)
                {
                    Debug.Log("[SceneTransition] UIManager found, starting fade and scene load...");
                    StartCoroutine(UIManager.Instance.sceneFader.FadeAndLoadScene(SceneFader.FadeDirection.In, transitionTo));
                }
                else
                {
                    Debug.LogWarning("[SceneTransition] UIManager or sceneFader not found, loading scene directly...");
                    UnityEngine.SceneManagement.SceneManager.LoadScene(transitionTo);
                }
            }
            else
            {
                Debug.LogError($"[SceneTransition] Missing instances - GameManager: {GameManager.Instance != null}, PlayerController: {PlayerController.Instance != null}");

                // Try fallback scene load anyway
                Debug.Log("[SceneTransition] Attempting fallback scene load...");
                UnityEngine.SceneManagement.SceneManager.LoadScene(transitionTo);
            }
        }
        else if (_other.CompareTag("Player") && hasTriggered)
        {
            Debug.Log("[SceneTransition] Player triggered but hasTriggered is already true");
        }
        else
        {
            Debug.Log($"[SceneTransition] Trigger ignored - Not player or wrong conditions. Tag: {_other.tag}, hasTriggered: {hasTriggered}");
        }
    }
}
