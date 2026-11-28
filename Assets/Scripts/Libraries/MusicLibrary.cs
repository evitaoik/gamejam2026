
using UnityEngine;

[CreateAssetMenu(menuName = "Audio/Music Library")]
public class MusicLibrary : ScriptableObject
{
    [System.Serializable]
    public class MusicEntry
    {
        public MusicID id;


        public AudioClip mainStem;
        public AudioClip secondaryStem;
        public AudioClip thirdStem;

    
        [Range(0f, 1f)]
        public float volume = 1f;

  
        [Range(0f, 1f)]
        public float secondaryStemVolume = 1f;
        public float secondaryStemDelay = 9f;
        public float secondaryStemFadeDuration = 3f;


        [Range(0f, 1f)]
        public float thirdStemVolume = 1f;
        public float thirdStemDelay = 15f;
        public float thirdStemFadeDuration = 3f;

        [Range(3f, 40f)]
        public float mainStemFadeOutDuration = 40f;

        [Range(3f, 40f)]
        public float secondaryStemFadeOutDuration = 40f;

        [Range(0.1f, 40f)]
        public float thirdStemFadeOutDuration = 40f;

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
