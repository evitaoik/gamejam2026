using UnityEngine;

public class DialogueCueTrigger : MonoBehaviour
{
    [SerializeField] private DialogueID dialogueID;

    [SerializeField] private bool hasTriggered;

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered) return;

        PlayerController player = other.GetComponentInParent<PlayerController>();

        if (player == null) return;

        if (AudioManager.Instance == null)
        {
            Debug.LogWarning("AudioManager instance is missing");
            return;
        }

        hasTriggered = true;

        AudioManager.Instance.PlayDialogue(DialogueID.BeforeLadder);

        Debug.Log($"Player entered dialogue trigger: {dialogueID}");
    }
}