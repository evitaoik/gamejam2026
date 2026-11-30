using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "Audio/Dialogue Library")]
public class DialogueLibrary : ScriptableObject
{
    [System.Serializable]
    public class DialogueEntry
    {
        public DialogueID id;
        public List<AudioClip> clip = new List<AudioClip>();

        [Range(0f, 1f)]
        public float volume = 1f;

        [System.NonSerialized]
        public int currentIndex = 0;
    }

    public List<AudioClip> VoiceGettingHit = new List<AudioClip>();
    public List<AudioClip> VoiceWrongButton = new List<AudioClip>();
    public List<AudioClip> VoiceJumping = new List<AudioClip>();

    [SerializeField] private DialogueEntry[] dialogues;

    public DialogueEntry GetDialogue(DialogueID id)
    {
        foreach (DialogueEntry entry in dialogues)
        {
            if (entry.id == id)
                return entry;
        }

        Debug.LogWarning($"Dialogue ID {id} was not found!");
        return null;
    }
}