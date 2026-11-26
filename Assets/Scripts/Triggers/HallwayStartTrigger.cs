using UnityEngine;

public class HallwayStartTrigger : MonoBehaviour
{
    [SerializeField] private CameraController cameraController;
    [SerializeField] private Transform secondHallwayCameraAnchor;
    [SerializeField] private TutorialTextController hallwayText;
    [SerializeField] private TutorialTextController puzzleTutorialText;
    
    [SerializeField] private bool hasTriggered;
    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered) return;

        PlayerController player = other.GetComponentInParent<PlayerController>();

        if (player == null) return;

        if (cameraController == null)
        {
            Debug.LogWarning("Camera controller is not assigned");
            return;
        }

        hasTriggered = true;
        cameraController.ShowHallwayCamera(secondHallwayCameraAnchor);
        player.EnterHallwayMode();

        Debug.Log("Player entered the hallway ");

        if (hallwayText != null)
        {
            hallwayText.FadeIn();
        }

        if (puzzleTutorialText != null)
        {
            puzzleTutorialText.FadeOut();
        }
    }
}
