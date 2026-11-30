using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OptionsController : MonoBehaviour
{
    private const string MasterVolumeKey = "MasterVolume";
    private const string MusicVolumeKey = "MusicVolume";
    private const string SFXVolumeKey = "SFXVolume";
    private const string AmbienceVolumeKey = "AmbienceVolume";
    private const string DialogueVolumeKey = "DialogueVolume";

    private const string ColorblindFilterKey = "ColorblindFilter";

    [Header("Audio Sliders")]
    [SerializeField] private Slider soundSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Slider ambienceSlider;
    [SerializeField] private Slider dialogueSlider;

   
    private void OnEnable()
    {
        LoadSettings();
    }

    private void LoadSettings()
    {
        float savedSound =
            PlayerPrefs.GetFloat(MasterVolumeKey, 1f);

        float savedMusic =
            PlayerPrefs.GetFloat(MusicVolumeKey, 1f);
        
        float savedSFX =
            PlayerPrefs.GetFloat(SFXVolumeKey, 1f);

        float savedAmbience =
            PlayerPrefs.GetFloat(AmbienceVolumeKey, 1f);

        float savedDialogue =
            PlayerPrefs.GetFloat(DialogueVolumeKey, 1f);

        

        if (soundSlider != null)
        {
            soundSlider.SetValueWithoutNotify(savedSound);
        }

        if (musicSlider != null)
        {
            musicSlider.SetValueWithoutNotify(savedMusic);
        }

        if (sfxSlider != null)
        {
            sfxSlider.SetValueWithoutNotify(savedSFX);
        }

        if (ambienceSlider != null)
        {
            ambienceSlider.SetValueWithoutNotify(savedAmbience);
        }

        if (dialogueSlider != null)
        {
            dialogueSlider.SetValueWithoutNotify(savedDialogue);
        }

        //ApplySoundVolume(savedSound);
      
    }

    public void SetMainVolume(float volume)
    {
        AudioListener.volume = volume;
        PlayerPrefs.SetFloat("MasterVolume", volume);
        Debug.Log("Master Volume: " + volume);
    }

    public void SetMusicVolume(float volume)
    {
        PlayerPrefs.SetFloat("MusicVolume", volume);
        Debug.Log("Music Volume: " + volume);
    }

    public void SetSFXVolume(float volume)
    {
        PlayerPrefs.SetFloat("SFXVolume", volume);
        Debug.Log("SFX Volume: " + volume);
    }

    public void SetAmbienceVolume(float volume)
    {
        PlayerPrefs.SetFloat("AmbienceVolume", volume);
        Debug.Log("Ambience Volume: " + volume);
    }

    public void SetDialogueVolume(float volume)
    {
        PlayerPrefs.SetFloat("DialogueVolume", volume);
        Debug.Log("Dialogue Volume: " + volume);
    }


    /*private void ApplySoundVolume(float volume)
    {
        AudioListener.volume = volume;
    }*/

  
}