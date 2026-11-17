using UnityEngine;

public class HesitantNPC : StairNPC
{
    public override bool BlocksPlayer(float palyerY, float blockDistance)
    {
        float distanceToNPC = transform.position.y - palyerY;

        return distanceToNPC > 0f && distanceToNPC < blockDistance;
    }
}
