using UnityEngine;

public class StairNPC : NPC
{
    private StairLane assignedLane;
    public StairLane AssignedLane => assignedLane;

    public void SetAssignedLane(StairLane lane)
    {
        assignedLane = lane;
    }

    public virtual bool BlocksPlayer(float palyerY, float blockDistance)
    {
        return false;
    }
}
