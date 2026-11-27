using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "Audio/SFX Library")]
public class SFXLibrary : ScriptableObject
{
    [System.Serializable]
    public class SFXEntry
    {
        public SFXID id;
        public AudioClip clip;
        
        [Range(0f, 1f)]
        public float volume = 1f;
    }

    public List<AudioClip> Walking = new List<AudioClip>();
    public List<AudioClip> Running = new List<AudioClip>();
    public List<AudioClip> Climbing = new List<AudioClip>();
    public List<AudioClip> LineMoving= new List<AudioClip>();

    public List<AudioClip> Kicks= new List<AudioClip>();

    [SerializeField] private SFXEntry[] sfx;

    public SFXEntry GetSFX(SFXID id)
    {
        foreach (SFXEntry entry in sfx)
        {
            if (entry.id == id)
                return entry;
        }

        Debug.LogWarning($"SFX ID {id} was not found!");
        return null;
    }
}