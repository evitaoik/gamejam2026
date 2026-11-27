using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OptionsController : MonoBehaviour
{
    private const string SoundVolumeKey = "SoundVolume";
    private const string MusicVolumeKey = "MusicVolume";
    private const string ColorblindFilterKey = "ColorblindFilter";

    [Header("Audio Sliders")]
    [SerializeField] private Slider soundSlider;
    [SerializeField] private Slider musicSlider;

   
    private void OnEnable()
    {
        LoadSettings();
    }

    private void LoadSettings()
    {
        float savedSound =
            PlayerPrefs.GetFloat(SoundVolumeKey, 1f);

        float savedMusic =
            PlayerPrefs.GetFloat(MusicVolumeKey, 1f);

        

        if (soundSlider != null)
        {
            soundSlider.SetValueWithoutNotify(savedSound);
        }

        if (musicSlider != null)
        {
            musicSlider.SetValueWithoutNotify(savedMusic);
        }

        //ApplySoundVolume(savedSound);
      
    }

    public void SetSoundVolume(float volume)
    {
        ApplySoundVolume(volume);

        PlayerPrefs.SetFloat(
            SoundVolumeKey,
            volume);
    }

    public void SetMusicVolume(float volume)
    {
        PlayerPrefs.SetFloat(
            MusicVolumeKey,
            volume);

        // Θα συνδεθεί με τον AudioManager όταν προσθέσουμε
        // ξεχωριστό έλεγχο έντασης μουσικής.
    }


    private void ApplySoundVolume(float volume)
    {
        AudioListener.volume = volume;
    }

  
}