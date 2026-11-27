using UnityEngine;

public class TutorialFadeOutTrigger : MonoBehaviour
{
    [SerializeField] private TutorialTextController hallwayTutorialText; // Αναφορά στο TutorialTextController για το κείμενο του διαδρόμου
    private bool hasTriggered;

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered) return;

        if (other.CompareTag("Player"))
        {
            hasTriggered = true;

            if (hallwayTutorialText != null)
            {
                hallwayTutorialText.FadeOut();
            }
        }
    }
}
