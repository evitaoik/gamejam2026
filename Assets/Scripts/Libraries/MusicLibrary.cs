using UnityEngine;

[CreateAssetMenu(menuName = "Audio/Music Library")]
public class MusicLibrary : ScriptableObject
{
    [System.Serializable]
    public class MusicEntry
    {
        public MusicID id;
        public AudioClip clip;
        
        [Range(0f, 1f)]
        public float volume = 1f;
    }

    [SerializeField] private MusicEntry[] music;

    public MusicEntry GetMusic(MusicID id)
    {
        foreach (MusicEntry entry in music)
        {
            if (entry.id == id)
                return entry;
        }

        Debug.LogWarning($"Music ID {id} was not found!");
        return null;
    }
}