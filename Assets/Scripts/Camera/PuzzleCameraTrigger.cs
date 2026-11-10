using UnityEngine;

public class PuzzleCameraTrigger : MonoBehaviour
{
    [SerializeField] private GameObject puzzleCamera;
    [SerializeField] private GameObject stairCamera;

    private bool hasTriggered;

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered) return;
        if (!other.CompareTag("Player")) return;
        if (puzzleCamera == null || stairCamera == null) return;

        hasTriggered = true;
        puzzleCamera.SetActive(true);
        stairCamera.SetActive(false);

        Debug.Log("Puzzle camera triggered.");
        Debug.Log("Stair camera deactivated.");
       
    }
}
