using UnityEngine;

public class StairTopTrigger : MonoBehaviour
{
    [SerializeField] private StairController stairController;
    [SerializeField] private Transform ladderExitPoint; 
    private bool hasTriggered;

    private void OnTriggerEnter(Collider other) 
    {
        if (hasTriggered) return;

        PlayerController playerController = other.GetComponentInParent<PlayerController>();

        if (playerController == null) return;

        if (stairController == null)
        {
            Debug.LogError("StairController is not assigned.", this);
            return;
        }

        if (ladderExitPoint == null)
        {
            Debug.LogError("LadderExitPoint is not assigned.", this);
            return;
        }

        // O Player έχει μπει στην περιοχή του trigger αλλα δεν έχει φτάσει ακόμη στο σωστό ύψος
        if (playerController.transform.position.y < ladderExitPoint.position.y)
            return;

        hasTriggered = true;
        stairController.ReachTop();
    }
} 
