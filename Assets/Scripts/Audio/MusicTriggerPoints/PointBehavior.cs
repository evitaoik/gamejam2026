using UnityEngine;

public class PointBehavior : MusicPointTriggerBehavior
{
    private Vector3 entryPosition;
    private float percentage = 0f;

    public void SetPercentage(float value)
    {
        percentage = value;
    }

    public float GetPercentage()
    {
        return percentage;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject == player)
        {
            entryPosition = player.transform.position;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.gameObject == player)
        {
            Vector3 movement = player.transform.position - entryPosition;

            float movementDirection = Vector3.Dot(
                movement,
                transform.forward
            );

            if (movementDirection > 0f)
            {
                musicPointManager.ChangeToNextPoint();
            }
            else if (movementDirection < 0f)
            {
                musicPointManager.ChangeToPreviousPoint();
            }
        }
    }
}