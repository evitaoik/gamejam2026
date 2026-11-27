using UnityEngine;
using UnityEngine.Audio;
using System.Collections;

public class MixerManager : MonoBehaviour
{
    [SerializeField] private AudioMixer mixer;

    private Coroutine filterFadeCoroutine;

    public void SetMasterVolume(float sliderValue)
    {
        mixer.SetFloat("MasterVolume", sliderValue == 0 ? -80f : Mathf.Log10(sliderValue) * 20);
    }

    public void SetMusicVolume(float sliderValue)
    {
        mixer.SetFloat("MusicVolume", sliderValue == 0 ? -80f : Mathf.Log10(sliderValue) * 20);
    }

    public void SetSFXVolume(float sliderValue)
    {
        mixer.SetFloat("SFXVolume", sliderValue == 0 ? -80f : Mathf.Log10(sliderValue) * 20);
    }

    public void SetAmbienceVolume(float sliderValue)
    {
        mixer.SetFloat("AmbienceVolume", sliderValue == 0 ? -80f : Mathf.Log10(sliderValue) * 20);
    }

    public void SetDialogueVolume(float sliderValue)
    {
        mixer.SetFloat("DialogueVolume", sliderValue == 0 ? -80f : Mathf.Log10(sliderValue) * 20);
    }

    public void FadePuzzleFilter(float targetFrequency, float duration)
    {
        if (filterFadeCoroutine != null)
        {
            StopCoroutine(filterFadeCoroutine);
        }

        filterFadeCoroutine = StartCoroutine(
            FadeFilter(targetFrequency, duration)
        );
    }

    private IEnumerator FadeFilter(float targetFrequency, float duration)
    {
        mixer.GetFloat("HighpassPuzzle", out float startFrequency);

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            float frequency = Mathf.Lerp(
                startFrequency,
                targetFrequency,
                t
            );

            mixer.SetFloat("HighpassPuzzle", frequency);

            yield return null;
        }

        mixer.SetFloat("HighpassPuzzle", targetFrequency);

        filterFadeCoroutine = null;
    }
}