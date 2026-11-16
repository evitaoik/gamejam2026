using UnityEngine;

public class StairLane : MonoBehaviour
{
    private int laneIndex;
    [SerializeField] private Transform bottomSpawnPoint;
    [SerializeField] private Transform topSpawnPoint;
    
    public int LaneIndex => laneIndex;
    public Transform BottomSpawnPoint => bottomSpawnPoint;
    public Transform TopSpawnPoint => topSpawnPoint;
}
