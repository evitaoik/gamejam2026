using UnityEngine;

public class StairStartTrigger : MonoBehaviour
{
    [SerializeField] private StairController stairController;
    private bool hasTriggered;

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered) return;
        
        PlayerController player = other.GetComponent<PlayerController>();
        if (player == null) return;

        if (stairController == null)
        {
            Debug.LogError("StairController is not assigned.", this);
            return;
        }

        hasTriggered = true;
        stairController.StartStair(player);
    }
}
