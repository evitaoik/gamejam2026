using UnityEngine;

public class PuzzleStartTrigger : MonoBehaviour
{
    private bool hasTriggered;
    [SerializeField] private CameraController cameraController;
    [SerializeField] private TutorialTextController hallwayTutorialText;
    [SerializeField] private TutorialTextController puzzleTutorialText;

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

        if (hallwayTutorialText != null)
        {
            hallwayTutorialText.FadeOut();
        }

        if (puzzleTutorialText != null)
        {
            puzzleTutorialText.FadeIn();
        }

        Chapter chapter = GetComponentInParent<Chapter>();
        if (chapter != null)
        {
            
            chapter.RaisePlayerEnteredPuzzle();
        }
    }
}
