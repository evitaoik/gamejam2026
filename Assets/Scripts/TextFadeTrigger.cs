using UnityEngine;

public class TextFadeTrigger : MonoBehaviour
{
    [SerializeField] private TutorialTextController textToFadeIn; // Αναφορά στο TutorialTextController για το κείμενο που θα εμφανιστεί
    [SerializeField] private TutorialTextController textToFadeOut; // Αναφορά στο TutorialTextController για το κείμενο του διαδρόμου
    private bool hasTriggered;

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered) return;

        if (other.CompareTag("Player"))
        {
            hasTriggered = true;

            if (textToFadeIn != null)
            {
                textToFadeIn.FadeIn();
            }
            
            if (textToFadeOut != null)
            {
                textToFadeOut.FadeOut();
            }
        }
    }
}
