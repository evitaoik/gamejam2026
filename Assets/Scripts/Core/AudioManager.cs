using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Libraries")]
    [SerializeField] private MixerManager audioMixer;
    [SerializeField] private SFXLibrary sfxLibrary;
    [SerializeField] private MusicLibrary musicLibrary;
    [SerializeField] private AmbienceLibrary ambienceLibrary;
    [SerializeField] private DialogueLibrary dialogueLibrary;

    [Header("Audio Sources")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource characterSFXSource;
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource secondaryMusicSource;
    [SerializeField] private AudioSource thirdMusicSource;
    [SerializeField] private AudioSource ambienceSource;
    [SerializeField] private AudioSource dialogueSource;

    [Header("Music Settings")]
    [SerializeField] private float fadeInDuration = 2f;
    [Range(0f, 100f)]
    [SerializeField] private float mainVolumeHallwayThreshold = 90f;
    [Range(0f, 100f)]
    [SerializeField] private float secondaryVolumeHallwayThreshold = 70f;
    [Range(0f, 100f)]
    [SerializeField] private float thirdyVolumeHallwayThreshold = 50f;

    private Coroutine mainMusicCoroutine;
    private Coroutine secondaryMusicCoroutine;
    private Coroutine thirdMusicCoroutine;
    private Coroutine fadeOutCoroutine;

    private MusicLibrary.MusicEntry currentMusicEntry;
    private DialogueLibrary.DialogueEntry currentDialogueEntry;

    [Header("Movement SFX Variation")]
    [SerializeField] private int avoidPreviousSFX = 2;

    private List<AudioClip> recentWalkingClips = new List<AudioClip>();
    private List<AudioClip> recentRunningClips = new List<AudioClip>();
    private List<AudioClip> recentClimbingClips = new List<AudioClip>();
    private List<AudioClip> recentLineMovingClips = new List<AudioClip>();
    private List<AudioClip> recentVoiceHitClips = new List<AudioClip>();
    private List<AudioClip> recentVoiceJumpingClips = new List<AudioClip>();
    

    [Header("Pause Audio Settings")]
    [SerializeField, Range(0f, 1f)]
    private float pausedMusicVolume = 0.25f;

    [SerializeField]
    private float pauseAudioFadeDuration = 0.05f;

    private Coroutine pauseAudioCoroutine;

    private bool isMusicPaused;

    private float savedMainMusicVolume;
    private float savedSecondaryMusicVolume;
    private float savedThirdMusicVolume;
    private bool dialogueWasPlaying;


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



    // MUSIC METHODS

    public void FadeInMusic(MusicID id)
    {
        MusicLibrary.MusicEntry entry = musicLibrary.GetMusic(id);


        if (entry == null || entry.mainStem == null)
        {
            Debug.LogWarning("Music entry or main stem is missing! Keeping current music.");
            return;
        }

        if (musicSource == null ||
            secondaryMusicSource == null ||
            thirdMusicSource == null)
        {
            Debug.LogError("One or more music AudioSources are missing!");
            return;
        }

        if (musicSource.clip == entry.mainStem &&
            musicSource.isPlaying &&
            currentMusicEntry == entry)
        {
            return;
        }

        StopMusicTransitions();

        // Stop any pause/resume fade that might still affect volume
        if (pauseAudioCoroutine != null)
        {
            StopCoroutine(pauseAudioCoroutine);
            pauseAudioCoroutine = null;
        }

        // Stop all existing tracks
        musicSource.Stop();
        secondaryMusicSource.Stop();
        thirdMusicSource.Stop();

        // FORCE RESET ALL VOLUMES BEFORE STARTING NEW TRACK
        musicSource.volume = 0f;
        secondaryMusicSource.volume = 0f;
        thirdMusicSource.volume = 0f;

        // Clear old clips
        musicSource.clip = null;
        secondaryMusicSource.clip = null;
        thirdMusicSource.clip = null;

        currentMusicEntry = entry;

        // MAIN STEM
        musicSource.clip = entry.mainStem;
        musicSource.volume = 0f;
        musicSource.Play();

        // SECONDARY STEM
        if (entry.secondaryStem != null)
        {
            secondaryMusicSource.clip = entry.secondaryStem;
            secondaryMusicSource.volume = 0f;
            secondaryMusicSource.Play();

            secondaryMusicCoroutine = StartCoroutine(
                DelayedStemFade(
                    entry.secondaryStemDelay,
                    entry.secondaryStemVolume,
                    entry.secondaryStemFadeDuration,
                    secondaryMusicSource
                )
            );
        }
        else
        {
            secondaryMusicSource.clip = null;
        }

        // THIRD STEM
        if (entry.thirdStem != null)
        {
            thirdMusicSource.clip = entry.thirdStem;
            thirdMusicSource.volume = 0f;
            thirdMusicSource.Play();

            thirdMusicCoroutine = StartCoroutine(
                DelayedStemFade(
                    entry.thirdStemDelay,
                    entry.thirdStemVolume,
                    entry.thirdStemFadeDuration,
                    thirdMusicSource
                )
            );
        }
        else
        {
            thirdMusicSource.clip = null;
        }

        // MAIN STEM FADE IN
        mainMusicCoroutine = StartCoroutine(
            FadeVolume(
                musicSource,
                entry.volume,
                fadeInDuration
            )
        );

        Debug.Log(
    $"START VOLUMES | Main: {musicSource.volume} | " +
    $"Secondary: {secondaryMusicSource.volume} | " +
    $"Third: {thirdMusicSource.volume}"
);
    }


    // MUSIC FADE OUT

    public void FadeOutMusic()
    {
        if (currentMusicEntry == null)
            return;

        StopMusicTransitions();

        fadeOutCoroutine = StartCoroutine(FadeOutMusicSequence());
    }

    private IEnumerator FadeOutMusicSequence()
    {


        mainMusicCoroutine = StartCoroutine(
            FadeVolume(
                musicSource,
                0f,
                currentMusicEntry.mainStemFadeOutDuration
            )
        );

        secondaryMusicCoroutine = StartCoroutine(
            FadeVolume(
                secondaryMusicSource,
                0f,
                currentMusicEntry.secondaryStemFadeOutDuration
            )
        );

        thirdMusicCoroutine = StartCoroutine(
            FadeVolume(
                thirdMusicSource,
                0f,
                currentMusicEntry.thirdStemFadeOutDuration
            )
        );



        yield return mainMusicCoroutine;
        yield return secondaryMusicCoroutine;
        yield return thirdMusicCoroutine;



        musicSource.Stop();
        secondaryMusicSource.Stop();
        thirdMusicSource.Stop();

        musicSource.clip = null;
        secondaryMusicSource.clip = null;
        thirdMusicSource.clip = null;

        currentMusicEntry = null;
        fadeOutCoroutine = null;

        Debug.Log("All music stems faded out and stopped.");
    }



    // DELAYED STEM FADE IN

    private IEnumerator DelayedStemFade(
        float delay,
        float targetVolume,
        float fadeDuration,
        AudioSource audioSource)
    {
        yield return new WaitForSeconds(delay);

        yield return FadeVolume(
            audioSource,
            targetVolume,
            fadeDuration
        );
    }

    // GENERAL VOLUME FADE


    private IEnumerator FadeVolume(
        AudioSource audio,
        float targetVolume,
        float duration)
    {
        float startVolume = audio.volume;

        if (duration <= 0f)
        {
            audio.volume = targetVolume;
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            audio.volume = Mathf.Lerp(
                startVolume,
                targetVolume,
                Mathf.Clamp01(elapsed / duration)
            );

            yield return null;
        }

        audio.volume = targetVolume;
    }



    // MANUAL STEM VOLUME CONTROL

    public void SetMainStemVolume(
        float targetVolume,
        float duration)
    {
        if (mainMusicCoroutine != null)
        {
            StopCoroutine(mainMusicCoroutine);
            mainMusicCoroutine = null;
        }

        mainMusicCoroutine = StartCoroutine(
            FadeVolume(
                musicSource,
                Mathf.Clamp01(targetVolume),
                duration
            )
        );
    }

    public void SetSecondaryStemVolume(
        float targetVolume,
        float duration = 1f)
    {
        if (secondaryMusicCoroutine != null)
        {
            StopCoroutine(secondaryMusicCoroutine);
            secondaryMusicCoroutine = null;
        }

        secondaryMusicCoroutine = StartCoroutine(
            FadeVolume(
                secondaryMusicSource,
                Mathf.Clamp01(targetVolume),
                duration
            )
        );
    }

    public void SetThirdStemVolume(
        float targetVolume,
        float duration = 1f)
    {
        if (thirdMusicCoroutine != null)
        {
            StopCoroutine(thirdMusicCoroutine);
            thirdMusicCoroutine = null;
        }

        thirdMusicCoroutine = StartCoroutine(
            FadeVolume(
                thirdMusicSource,
                Mathf.Clamp01(targetVolume),
                duration
            )
        );
    }


    // STOP MUSIC TRANSITIONS

    public void StopMusicTransitions()
    {
        if (mainMusicCoroutine != null)
        {
            StopCoroutine(mainMusicCoroutine);
            mainMusicCoroutine = null;
        }

        if (secondaryMusicCoroutine != null)
        {
            StopCoroutine(secondaryMusicCoroutine);
            secondaryMusicCoroutine = null;
        }

        if (thirdMusicCoroutine != null)
        {
            StopCoroutine(thirdMusicCoroutine);
            thirdMusicCoroutine = null;
        }

        if (fadeOutCoroutine != null)
        {
            StopCoroutine(fadeOutCoroutine);
            fadeOutCoroutine = null;
        }
    }

    public void ResetMusicImmediately()
    {
        // Stop all music transitions and fades
        StopMusicTransitions();

        // Stop pause/resume volume fading
        if (pauseAudioCoroutine != null)
        {
            StopCoroutine(pauseAudioCoroutine);
            pauseAudioCoroutine = null;
        }

        // Stop all music sources
        musicSource.Stop();
        secondaryMusicSource.Stop();
        thirdMusicSource.Stop();

        // Force all volumes to zero
        musicSource.volume = 0f;
        secondaryMusicSource.volume = 0f;
        thirdMusicSource.volume = 0f;

        // Clear all clips
        musicSource.clip = null;
        secondaryMusicSource.clip = null;
        thirdMusicSource.clip = null;

        // Reset saved pause volumes
        savedMainMusicVolume = 0f;
        savedSecondaryMusicVolume = 0f;
        savedThirdMusicVolume = 0f;

        // Clear current track
        currentMusicEntry = null;

        Debug.Log("MUSIC RESET - All stems stopped and volumes set to 0.");
    }



    //SFX METHODS


    // Randomd Selection / Exceptions of previous hits
    private AudioClip GetRandomClip(
    List<AudioClip> clips,
    List<AudioClip> recentClips)
    {
        if (clips == null || clips.Count == 0)
            return null;

        List<AudioClip> availableClips = clips.FindAll(
            clip => clip != null && !recentClips.Contains(clip)
        );

        if (availableClips.Count == 0)
        {
            recentClips.Clear();

            availableClips = clips.FindAll(
                clip => clip != null
            );
        }

        if (availableClips.Count == 0)
            return null;

        AudioClip selectedClip = availableClips[
            Random.Range(0, availableClips.Count)
        ];

        recentClips.Add(selectedClip);

        while (recentClips.Count > avoidPreviousSFX)
        {
            recentClips.RemoveAt(0);
        }

        return selectedClip;
    }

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


    public void PlaySFX(SFXID id, float pitch)
    {
        SFXLibrary.SFXEntry entry = sfxLibrary.GetSFX(id);

        if (entry == null || entry.clip == null)
        {
            Debug.LogError("AudioClip is null");
            return;
        }

        sfxSource.pitch = pitch;
        sfxSource.PlayOneShot(entry.clip, entry.volume);
        sfxSource.pitch = 1f;
    }

    public void PlayWalking()
    {
        AudioClip clip = GetRandomClip(
            sfxLibrary.Walking,
            recentWalkingClips
        );

        if (clip == null) return;

        characterSFXSource.pitch = Random.Range(0.9f, 1.1f);
        characterSFXSource.PlayOneShot(clip, 1f);
        characterSFXSource.pitch = 1f;
    }


    public void PlayRunning()
    {
        AudioClip clip = GetRandomClip(
            sfxLibrary.Running,
            recentRunningClips
        );

        if (clip == null) return;

        characterSFXSource.pitch = Random.Range(0.9f, 1.1f);
        characterSFXSource.PlayOneShot(clip, 1f);
        characterSFXSource.pitch = 1f;
    }

public void PlayClimbing()
{
    AudioClip clip = GetRandomClip(
        sfxLibrary.Climbing,
        recentClimbingClips
    );

    if (clip == null) return;

    characterSFXSource.pitch = Random.Range(0.9f, 1.1f);
    characterSFXSource.PlayOneShot(clip, 1f);
    characterSFXSource.pitch = 1f;
}


    public void PlayLineMoving()
    {
        AudioClip clip = GetRandomClip(
            sfxLibrary.LineMoving,
            recentLineMovingClips
        );

        if (clip == null) return;

        sfxSource.pitch = Random.Range(0.9f, 1.1f);
        sfxSource.PlayOneShot(clip, 1f);
        sfxSource.pitch = 1f;
    }



    //DIALOGUE METHODS
    public void PlayDialogue(DialogueID id)
    {
        DialogueLibrary.DialogueEntry entry = dialogueLibrary.GetDialogue(id);

        if (entry == null || entry.clip == null || entry.clip.Count == 0)
        {
            Debug.LogError($"Dialogue entry or clips are missing for {id}!");
            return;
        }

        if (dialogueSource == null)
        {
            Debug.LogError("Dialogue AudioSource is missing!");
            return;
        }

        
        AudioClip clip = entry.clip[entry.currentIndex];

        if (clip == null)
        {
            Debug.LogWarning($"Dialogue clip is missing at index {entry.currentIndex}!");
            return;
        }

        
        dialogueSource.PlayOneShot(clip, entry.volume);

       
        entry.currentIndex++;

        
        if (entry.currentIndex >= entry.clip.Count)
        {
            entry.currentIndex = 0;
        }
}


      public void PlayVoiceGettingHit()
    {
        AudioClip clip = GetRandomClip(
            dialogueLibrary.VoiceGettingHit,
            recentVoiceHitClips
        );

        if (clip == null) return;

        dialogueSource.PlayOneShot(clip, 1f);

    }


    public void PlayVoiceJumpSound()
    {
        AudioClip clip = GetRandomClip(
            dialogueLibrary.VoiceJumping,
            recentVoiceJumpingClips
        );

        if (clip == null) return;

        dialogueSource.PlayOneShot(clip, 1f);
    }

    //AMBIENCE METHODS
    public void PlayAmbience(AmbienceID id, float fadeDuration = 6f)
    {
        AmbienceLibrary.AmbienceEntry entry = ambienceLibrary.GetAmbience(id);

        if (entry == null || entry.clip == null)
        {
            Debug.LogError("AudioClip is null");
            return;
        }

        ambienceSource.clip = entry.clip;
        ambienceSource.loop = true;


        float targetVolume = entry.volume;


        ambienceSource.volume = 0f;

        ambienceSource.Play();

        StartCoroutine(FadeAmbience(targetVolume, fadeDuration));
    }

    public void StopAmbience()
    {
        ambienceSource.Stop();
        ambienceSource.clip = null;
    }
    public void FadePuzzleFilter(float targetFrequency, float duration)
    {
        audioMixer.FadePuzzleFilter(targetFrequency, duration);
    }

    public void ReadProgressAndBalanceMusic(float progressPercentage)
    {
        if (currentMusicEntry == null)
            return;

        float mainVolume = currentMusicEntry.volume;
        float secondaryVolume = currentMusicEntry.secondaryStemVolume;
        float thirdyVolume = currentMusicEntry.thirdStemVolume;

        if (progressPercentage <= 70f)
        {
            float t1 = progressPercentage / mainVolumeHallwayThreshold;
            float wantedVolume1 = Mathf.Lerp(mainVolume, 0f, t1);
            SetMainStemVolume(wantedVolume1, 0f);
            float t2 = progressPercentage / secondaryVolumeHallwayThreshold;
            float wantedVolume2 = Mathf.Lerp(secondaryVolume, 0f, t2);
            SetSecondaryStemVolume(wantedVolume2, 0f);
            float t3 = progressPercentage / thirdyVolumeHallwayThreshold;
            float wantedVolume3 = Mathf.Lerp(thirdyVolume, 0f, t3);
            SetThirdStemVolume(wantedVolume3, 0f);
        }
    }
    private IEnumerator FadeAmbience(float targetVolume, float duration)
    {
        float startVolume = 0f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            ambienceSource.volume = Mathf.Lerp(
                startVolume,
                targetVolume,
                elapsed / duration
            );

            yield return null;
        }

        ambienceSource.volume = targetVolume;
    }


    // PAUSE AUDIO

    public void PauseMusicAudio()
    {
        if (isMusicPaused)
            return;

        isMusicPaused = true;

        if (dialogueSource != null && dialogueSource.isPlaying)
        {
            dialogueWasPlaying = true;
            dialogueSource.Pause();
        }
        else
        {
            dialogueWasPlaying = false;
        }

        savedMainMusicVolume = musicSource.volume;
        savedSecondaryMusicVolume = secondaryMusicSource.volume;
        savedThirdMusicVolume = thirdMusicSource.volume;

        if (pauseAudioCoroutine != null)
            StopCoroutine(pauseAudioCoroutine);

        pauseAudioCoroutine = StartCoroutine(FadePausedMusic(0.25f));

    }


    // RESUME AUDIO

    public void ResumeMusicAudio()
{
    if (!isMusicPaused) return;

    isMusicPaused = false;

    if (dialogueSource != null && dialogueWasPlaying)
    {
        dialogueSource.UnPause();
        dialogueWasPlaying = false;
    }

        if (pauseAudioCoroutine != null)
    {
        StopCoroutine(pauseAudioCoroutine);
    }

    pauseAudioCoroutine = StartCoroutine(
        RestoreMusicVolume()
    );

}


// PAUSE MUSIC FADE

private IEnumerator FadePausedMusic(float multiplier)
{
    yield return FadeMusicSource(
        musicSource,
        savedMainMusicVolume * multiplier,
        pauseAudioFadeDuration
    );

    yield return FadeMusicSource(
        secondaryMusicSource,
        savedSecondaryMusicVolume * multiplier,
        pauseAudioFadeDuration
    );

    yield return FadeMusicSource(
        thirdMusicSource,
        savedThirdMusicVolume * multiplier,
        pauseAudioFadeDuration
    );

    pauseAudioCoroutine = null;
}


// RESTORE MUSIC VOLUME

private IEnumerator RestoreMusicVolume()
{
    Coroutine main = StartCoroutine(
        FadeMusicSource(
            musicSource,
            savedMainMusicVolume,
            pauseAudioFadeDuration
        )
    );

    Coroutine secondary = StartCoroutine(
        FadeMusicSource(
            secondaryMusicSource,
            savedSecondaryMusicVolume,
            pauseAudioFadeDuration
        )
    );

    Coroutine third = StartCoroutine(
        FadeMusicSource(
            thirdMusicSource,
            savedThirdMusicVolume,
            pauseAudioFadeDuration
        )
    );

    yield return main;
    yield return secondary;
    yield return third;

    pauseAudioCoroutine = null;
}


// UN-SCALED FADE (WORKS WHEN TIME.TIMESCALE = 0)

private IEnumerator FadeMusicSource(
    AudioSource source,
    float targetVolume,
    float duration)
{
    if (source == null) yield break;

    float startingVolume = source.volume;

    if (duration <= 0f)
    {
        source.volume = targetVolume;
        yield break;
    }

    float elapsed = 0f;

    while (elapsed < duration)
    {
        elapsed += Time.unscaledDeltaTime;

        source.volume = Mathf.Lerp(
            startingVolume,
            targetVolume,
            Mathf.Clamp01(elapsed / duration)
        );

        yield return null;
    }

    source.volume = targetVolume;
}
}

