using UnityEngine;

public class StairNPC : MonoBehaviour
{
    private int laneIndex;
    public int LaneIndex => laneIndex;
    public bool isActive = true; 

    public void SetLaneIndex(int index)
    {
        laneIndex = index;
    }
}
