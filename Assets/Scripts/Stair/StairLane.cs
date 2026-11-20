using UnityEngine;

public class StairLane : MonoBehaviour
{
    [Header("Lane Settings")]
    [SerializeField] private Transform bottomSpawnPoint;
    [SerializeField] private Transform topSpawnPoint;
    [SerializeField] private Vector3 npcSpawnOffset;
    [SerializeField] private Transform obstacleSpawnPoint;
    [SerializeField] private float stepHeight;
    
    
    public Transform BottomSpawnPoint => bottomSpawnPoint;
    public Transform TopSpawnPoint => topSpawnPoint;
    public Transform ObstacleSpawnPoint => obstacleSpawnPoint;

    public Vector3 GetRandomSpawnPosition()
    {
        float bottomY = bottomSpawnPoint.position.y;
        float topY = topSpawnPoint.position.y;

        int stepCount = Mathf.FloorToInt((topY - bottomY) / stepHeight);
        int randomStep = Random.Range(0, stepCount+1);

        //int randomStep = 0;

        float spawnY = bottomY + randomStep * stepHeight;

        Debug.Log(bottomY);
        Debug.Log(spawnY);

        return new Vector3(transform.position.x, spawnY, transform.position.z) + npcSpawnOffset;
    }
}
