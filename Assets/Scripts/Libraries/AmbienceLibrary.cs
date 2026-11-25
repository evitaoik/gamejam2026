using UnityEngine;

[CreateAssetMenu(menuName = "Audio/Ambience Library")]
public class AmbienceLibrary : ScriptableObject
{
    [System.Serializable]
    public class AmbienceEntry
    {
        public AmbienceID id;
        public AudioClip clip;
        
        [Range(0f, 1f)]
        public float volume = 1f;
    }

    [SerializeField] private AmbienceEntry[] ambience;

    public AmbienceEntry GetAmbience(AmbienceID id)
    {
        foreach (AmbienceEntry entry in ambience)
        {
            if (entry.id == id)
                return entry;
        }

        Debug.LogWarning($"Ambience ID {id} was not found!");
        return null;
    }
}