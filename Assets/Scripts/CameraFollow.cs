using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private float followSpeed = 0.1f;
    [SerializeField] private Vector3 offset;

    private Transform playerTransform;

    void Start()
    {
        FindPlayer();
    }

    void Update()
    {
        if (playerTransform == null)
        {
            FindPlayer();
        }

        if (playerTransform != null)
        {
            transform.position = Vector3.Lerp(transform.position, playerTransform.position + offset, Time.deltaTime * followSpeed);
        }
    }

    private void FindPlayer()
    {
        if (PlayerController.Instance != null)
        {
            playerTransform = PlayerController.Instance.transform;
            return;
        }

        GameObject playerObject = GameObject.FindWithTag("Player");
        if (playerObject != null)
        {
            PlayerController playerController = playerObject.GetComponent<PlayerController>();
            if (playerController != null)
            {
                playerTransform = playerController.transform;
                return;
            }
        }

        PlayerController foundPlayer = FindObjectOfType<PlayerController>();
        if (foundPlayer != null)
        {
            playerTransform = foundPlayer.transform;
        }
    }

    public void SetPlayer(Transform newPlayer)
    {
        playerTransform = newPlayer;
    }
}