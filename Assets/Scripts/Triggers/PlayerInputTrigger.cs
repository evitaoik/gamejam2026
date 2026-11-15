using UnityEngine;

public class PlayerInputTrigger : MonoBehaviour
{
    public StairController stair;
    public bool isTopTrigger;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || stair == null)
            return;
        
        if (isTopTrigger)
        {
            stair.ReachTop();
        }
        else
        {
           // stair.StartStair();
        }        
    }
}
