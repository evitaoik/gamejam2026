using UnityEngine;

public class PuzzleStartTrigger : MonoBehaviour
{
    private bool hasTriggered;
    [SerializeField] private CameraController cameraController;

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered) return;
        
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        if (cameraController == null)
        {
            Debug.LogWarning("CameraController is not assigned");
            return;
        }
        cameraController.ShowPuzzleCamera();
        

        hasTriggered = true;
        player.ChangeMode(PlayerMode.Puzzle); // Αλλάζει τον παίκτη σε Puzzle mode όταν εισέρχεται στο puzzle

        Chapter chapter = GetComponentInParent<Chapter>();
        if (chapter != null)
        {
            
            chapter.RaisePlayerEnteredPuzzle();
        }
    }
}
