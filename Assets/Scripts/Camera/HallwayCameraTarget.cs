using UnityEngine;

public class HallwayCameraTarget : MonoBehaviour
{
    private Transform playerTarget;
    private Vector3 anchorPosition;
    private float playerStartX;
    private bool isFollowingPlayer;

    private void Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player"); 
        if (player == null)
        {
            Debug.LogError("Player not found");
            return;
        }
        playerTarget = player.transform;
        
    }

    public void StartFollowingPlayer(Transform hallwayCameraAnchor)
    {
        if (playerTarget == null) return;
        if (hallwayCameraAnchor == null)
        {
            Debug.LogWarning("Hallway camera anchor is not assigned");
            return;
        }

        anchorPosition = hallwayCameraAnchor.position;
        playerStartX = playerTarget.position.x;

        isFollowingPlayer = true;

        transform.position = anchorPosition;
        Debug.Log(
            $"HallwayCameraTarget updated | " +
            $"Anchor: {hallwayCameraAnchor.name} | " +
            $"Anchor position: {hallwayCameraAnchor.position} | " +
            $"Player X: {playerTarget.position.x} | " +
            $"Target position: {transform.position}",
            this);
    
    }

    public void StopFollowingPlayer()
    {
        isFollowingPlayer = false;
    }

    private void LateUpdate()
    {
        if (playerTarget == null || !isFollowingPlayer) return;
        float playerMovementX = playerTarget.position.x - playerStartX;
        transform.position = new Vector3(
            anchorPosition.x + playerMovementX,
            anchorPosition.y,
            anchorPosition.z
        );
    }


}
