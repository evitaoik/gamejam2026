using UnityEngine;

public class StairTopTrigger : MonoBehaviour
{
    [SerializeField] private StairController stairController;
    private bool hasTriggered;

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered) return;

        if (stairController == null)
        {
            Debug.LogError("StairController is not assigned.", this);
            return;
        }

        hasTriggered = true;
        stairController.ReachTop();
    }
}
