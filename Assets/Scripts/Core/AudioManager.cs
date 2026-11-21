using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }
    private AudioSource musicSource;
    [SerializeField] private float fadeDuration = 1f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        musicSource = GetComponent<AudioSource>();
        if (musicSource == null)
        {
            Debug.LogError("AudioSource component is missing");
        }
    }

    
    public void FadeInMusic(AudioClip clip)
    {
        if (musicSource == null)
        {
            Debug.LogError("AudioSource is missing");
            return;
        }

        if (clip == null)
        {
            Debug.LogError("AudioClip is null");
            return;
        }

        // Για τεστ απλά ξεκινάει τη μουσική αμέσως χωρίς fade in
        Debug.Log("Fading in music");
        musicSource.clip = clip;
        musicSource.Play();
    }

    public void FadeOutMusic()
    {
        Debug.Log("Fading out music");
        // Για τεστ απλά σταματάει τη μουσική αμέσως χωρίς fade out
        musicSource.Stop();
        musicSource.clip = null; // Αφαιρεί το clip μετά το σταμάτημα της μουσικής
    }

    
    
}
