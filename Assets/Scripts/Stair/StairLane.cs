using UnityEngine;

public class StairLane : MonoBehaviour
{
    //private int laneIndex;
    [SerializeField] private Transform bottomSpawnPoint;
    [SerializeField] private Transform topSpawnPoint;
    [SerializeField] private Vector3 spawnOffset;
    [SerializeField] private float stepHeight;
    
    //public int LaneIndex => laneIndex;
    public Transform BottomSpawnPoint => bottomSpawnPoint;
    public Transform TopSpawnPoint => topSpawnPoint;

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

        return new Vector3(transform.position.x, spawnY, transform.position.z) + spawnOffset;
    }
}
