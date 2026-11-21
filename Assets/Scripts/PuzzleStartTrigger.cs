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
        

        hasTriggered = true;
        cameraController.ShowPuzzleCamera(); // Εμφανίζει την κάμερα του puzzle
        player.ChangeMode(PlayerMode.Puzzle); // Αλλάζει τον παίκτη σε Puzzle mode όταν εισέρχεται στο puzzle
    }
}
