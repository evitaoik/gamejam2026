using UnityEngine;

public class FinalCameraTarget : MonoBehaviour
{
    private Transform playerTarget;

    private void Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player == null)
        {
            Debug.LogError("Player not found!");
            return;
        }

        playerTarget = player.transform;
        transform.position = playerTarget.position;
    }

    private void LateUpdate()
    {
        if (playerTarget != null)
        {
            transform.position = playerTarget.position;
        }
    }
}
