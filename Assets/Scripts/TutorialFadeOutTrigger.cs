using UnityEngine;

public class TutorialFadeOutTrigger : MonoBehaviour
{
    [SerializeField] private TutorialTextController textToFadeOut; // Αναφορά στο TutorialTextController για το κείμενο του διαδρόμου
    private bool hasTriggered;

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered) return;

        if (other.CompareTag("Player"))
        {
            hasTriggered = true;

            if (textToFadeOut != null)
            {
                textToFadeOut.FadeOut();
            }
        }
    }
}
