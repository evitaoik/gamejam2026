using UnityEngine;

public class StartPointBehavior : MusicPointTriggerBehavior
{
    private float entrySide;
    
    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject == player)
        {
            Vector3 direction = transform.forward;
            entrySide = Vector3.Dot(player.transform.position - transform.position, direction);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.gameObject == player)
        {
            Vector3 direction = transform.forward;
            float exitSide = Vector3.Dot(player.transform.position - transform.position, direction);
            
            if(entrySide < 0 && exitSide > 0)
            {
                StartMusicPointDetection();
            }
            else if(entrySide > 0 && exitSide < 0)
            {
                StopMusicPointDetection();
            }
        }
    }
}
