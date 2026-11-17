using UnityEngine;

public class StairLane : MonoBehaviour
{
    //private int laneIndex;
    [SerializeField] private Transform bottomSpawnPoint;
    [SerializeField] private Transform topSpawnPoint;
    
    //public int LaneIndex => laneIndex;
    public Transform BottomSpawnPoint => bottomSpawnPoint;
    public Transform TopSpawnPoint => topSpawnPoint;

    public Vector3 GetRandomSpawnPosition()
    {
        float randomY = Random.Range(bottomSpawnPoint.position.y, topSpawnPoint.position.y);
        return new Vector3(transform.position.x, randomY, transform.position.z);
    }
}
