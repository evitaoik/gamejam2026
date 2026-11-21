using UnityEngine;
using UnityEngine.Audio;
using System.Collections;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [SerializeField] private MixerManager audioMixer;
    [SerializeField] private SFXLibrary sfxLibrary;
    [SerializeField] private MusicLibrary musicLibrary;
    [SerializeField] private AmbienceLibrary ambienceLibrary;
    [SerializeField] private DialogueLibrary dialogueLibrary;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource ambienceSource;
    [SerializeField] private AudioSource dialogueSource;
    [SerializeField] private float fadeInDuration = 2f;
    [SerializeField] private float fadeOutDuration = 1f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    
    //MUSIC METHODS
    public void FadeInMusic(MusicID id)
    {
        MusicLibrary.MusicEntry entry = musicLibrary.GetMusic(id);
        if (entry == null || entry.clip == null)
        {
            Debug.LogError("AudioClip is null");
            return;
        }

        if (musicSource.clip == entry.clip && musicSource.isPlaying)
            return;
        
        StopAllCoroutines();
        musicSource.Stop();
        musicSource.clip = entry.clip;
        musicSource.volume = entry.volume;
        musicSource.Play();
        StartCoroutine(FadeInCoroutine(musicSource, fadeInDuration));
        // Για τεστ απλά ξεκινάει τη μουσική αμέσως χωρίς fade in
        Debug.Log("Fading in music");
    }

    public void FadeOutMusic()
    {
        Debug.Log("Fading out music");
        StopAllCoroutines();
        // Για τεστ απλά σταματάει τη μουσική αμέσως χωρίς fade out
        StartCoroutine(FadeOutCoroutine(musicSource, fadeOutDuration));

    }

    private IEnumerator FadeInCoroutine(AudioSource audio, float fadeDuration)
    {
        Debug.Log("Fading in music over " + fadeDuration + " seconds.");
        float targetVolume  = audio.volume;
        audio.volume = 0f;

        // Ensure fadeDuration is positive to avoid division by zero
        if (fadeDuration <= 0f)
        {
            audio.volume = targetVolume; 
            yield break;
        }

        while (audio.volume < targetVolume)
        {
            audio.volume = Mathf.Min(targetVolume, audio.volume + targetVolume * Time.deltaTime / fadeDuration);
            yield return null; // Wait for next frame
        }

        audio.volume = targetVolume;
        Debug.Log("Music fade-in complete.");
    }

    private IEnumerator FadeOutCoroutine(AudioSource audio, float fadeDuration)
    {
        Debug.Log("Fading out music over " + fadeDuration + " seconds.");
        float startVolume = audio.volume;

        // Ensure fadeDuration is positive to avoid division by zero
        if (fadeDuration <= 0f)
        {
            audio.volume = 0f;
            audio.Stop();
            audio.volume = startVolume; 
            yield break;
        }

        while (audio.volume > 0f)
        {
            audio.volume = Mathf.Max(0f, audio.volume - startVolume * Time.deltaTime / fadeDuration);
            yield return null; // Wait for next frame
        }

        audio.volume = 0f;
        audio.Stop();
        audio.clip = null; // Αφαιρεί το clip μετά το σταμάτημα της μουσικής
        audio.volume = startVolume; 
    } 


    //SFX METHODS
    public void PlaySFX(SFXID id)
    {
        SFXLibrary.SFXEntry entry = sfxLibrary.GetSFX(id);
        if (entry == null || entry.clip == null)
        {
            Debug.LogError("AudioClip is null");
            return;
        }

        sfxSource.PlayOneShot(entry.clip, entry.volume);
    }

    public void PlayWalking()
    {
        AudioClip clip = sfxLibrary.Walking[Random.Range(0, sfxLibrary.Walking.Count)];
        sfxSource.pitch = Random.Range(0.9f, 1.1f);
        sfxSource.PlayOneShot(clip, 1f);
        sfxSource.pitch = 1f;
    }

    public void PlayRunning()
    {
        AudioClip clip = sfxLibrary.Running[Random.Range(0, sfxLibrary.Running.Count)];
        sfxSource.pitch = Random.Range(0.9f, 1.1f);
        sfxSource.PlayOneShot(clip, 1f);
        sfxSource.pitch = 1f;
    }

    public void PlayClimbing()
    {
        AudioClip clip = sfxLibrary.Climbing[Random.Range(0, sfxLibrary.Climbing.Count)];
        sfxSource.pitch = Random.Range(0.9f, 1.1f);
        sfxSource.PlayOneShot(clip, 1f);
        sfxSource.pitch = 1f;
    }



    //DIALOGUE METHODS
    public void PlayDialogue(DialogueID id)
    {
        DialogueLibrary.DialogueEntry entry = dialogueLibrary.GetDialogue(id);
        if (entry == null || entry.clip == null)
        {
            Debug.LogError("AudioClip is null");
            return;
        }

        dialogueSource.clip = entry.clip[Random.Range(0, entry.clip.Count)];
        dialogueSource.volume = entry.volume;
        dialogueSource.PlayOneShot(dialogueSource.clip, dialogueSource.volume);
    }


    //AMBIENCE METHODS
    public void PlayAmbience(AmbienceID id)
    {
        AmbienceLibrary.AmbienceEntry entry = ambienceLibrary.GetAmbience(id);
        if (entry == null || entry.clip == null)
        {
            Debug.LogError("AudioClip is null");
            return;
        }

        ambienceSource.clip = entry.clip;
        ambienceSource.volume = entry.volume;
        ambienceSource.loop = true;
        ambienceSource.Play();
    }
}
