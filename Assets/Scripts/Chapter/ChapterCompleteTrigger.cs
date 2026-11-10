using UnityEngine;
/*
 * Βοηθητικό script για την ολοκλήρωση ενός Chapter όταν ο παίκτης εισέλθει στο trigger.
 */
public class ChapterCompleteTrigger : MonoBehaviour
{
    [SerializeField] private Chapter chapter;
    private bool hasTriggered;

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered)
        {
            return;
        }

        if (!other.CompareTag("Player"))
        {
            return;
        }

        if (chapter == null)
        {
            Debug.LogError(
                "Chapter is not assigned.",
                this
            );
            return;
        }

        hasTriggered = true;

        Debug.Log(
            $"Completing Chapter {chapter.ChapterIndex}.",
            this
        );

        chapter.CompleteChapter();
    }
}