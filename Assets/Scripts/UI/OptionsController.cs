using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OptionsController : MonoBehaviour
{
    private const string SoundVolumeKey = "SoundVolume";
    private const string MusicVolumeKey = "MusicVolume";
    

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
        // Αποθήκευση της έντασης ήχου
    }

    public void SetMusicVolume(float volume)
    {
        // Αποθήκευση της έντασης μουσικής

        // Θα συνδεθεί με τον AudioManager όταν προσθέσουμε
        // ξεχωριστό έλεγχο έντασης μουσικής.
    }


    private void ApplySoundVolume(float volume)
    {
        // Εφαρμογή της έντασης ήχου στο AudioListener
    }

  
}