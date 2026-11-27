using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

public class MainMenuButtons : MonoBehaviour
{
    [Header("Panels")]
    public GameObject mainMenuPanel;
    public GameObject optionsPanel;
    public GameObject creditsPanel;
    public GameObject howToPlayPanel;

    [Header("Pause Menu Panels")]
    public GameObject hudPauseButton;
    public GameObject pauseMenuPanel;

    [Header("Settings")]
    public string firstLevelSceneName = "Chapter_00";
    public TextMeshProUGUI colorblindText;
    private bool isColorblindOn = false;
    public GameObject colorblindOverlay;

    [Header("Audio Sliders")]
    public Slider soundSlider;
    public Slider musicSlider;
    public Slider sfxSlider;
    public Slider ambienceSlider;
    public Slider dialogueSlider;

    private SceneLoader sceneLoader;

    private void Start()
    {   
        sceneLoader = FindFirstObjectByType<SceneLoader>();
        if (sceneLoader == null)
        {
            Debug.LogError("SceneLoader not found in the scene.", this);
        }

        float savedSound = PlayerPrefs.GetFloat("SoundVolume", 1f);
        float savedMusic = PlayerPrefs.GetFloat("MusicVolume", 1f);

        if (soundSlider != null)
        {
            soundSlider.value = savedSound;
        }

        if (musicSlider != null)
        { 
            musicSlider.value = savedMusic;
        }

        // AudioListener.volume = savedSound;

        int savedColorblind = PlayerPrefs.GetInt("ColorblindFilter", 0);

        if (savedColorblind == 1)
        {
            isColorblindOn = true;
            if (colorblindText != null) colorblindText.text = "ON";
        }
        else
        {
            isColorblindOn = false;
            if (colorblindText != null) colorblindText.text = "OFF";
        }

        if (colorblindOverlay != null)
        {
            colorblindOverlay.SetActive(isColorblindOn);
        }
    }

    public void StartGame()
    {
        if (sceneLoader == null)
        { 
            Debug.LogError("SceneLoader not found in the scene.", this);
            return;
        }

        if (sceneLoader.IsLoading)
        {
            Debug.LogWarning("SceneLoader is currently loading a scene.", this);
            return;
        }

        Time.timeScale = 1f;
        sceneLoader.StartGame();
        AudioManager.Instance.PlaySFX(SFXID.UI_Click_Play);

        Debug.Log("Start Game button clicked!");
    }
        
    public void OpenHowToPlay()
    {
        AudioManager.Instance.PlaySFX(SFXID.UI_Click_Generic);
        mainMenuPanel.SetActive(false);
        howToPlayPanel.SetActive(true);
        Debug.Log("how to play button clicked!");
    }

    public void OpenOptions()
    {
        AudioManager.Instance.PlaySFX(SFXID.UI_Click_Generic);
        mainMenuPanel.SetActive(false);
        optionsPanel.SetActive(true);
        Debug.Log("options button clicked!");
    }

    public void OpenCredits()
    {
        AudioManager.Instance.PlaySFX(SFXID.UI_Click_Generic);
        mainMenuPanel.SetActive(false);
        creditsPanel.SetActive(true);
        Debug.Log("credits button clicked!");
    }

    public void ExitGame()
    {
        Application.Quit();
        Debug.Log("Exit Game clicked!");
    }

    public void BackToMainMenu()
    {
        AudioManager.Instance.PlaySFX(SFXID.UI_Click_Back);
        optionsPanel.SetActive(false);
        creditsPanel.SetActive(false);
        howToPlayPanel.SetActive(false);
        mainMenuPanel.SetActive(true);
        Debug.Log("back button clicked!");
    }

    public void PauseGame()
    {
        pauseMenuPanel.SetActive(true);
        optionsPanel.SetActive(false);
        Time.timeScale = 0f;
    }

    public void ResumeGame()
    {
        AudioManager.Instance.PlaySFX(SFXID.UI_Click_Generic);
        hudPauseButton.SetActive(true);
        pauseMenuPanel.SetActive(false);
        optionsPanel.SetActive(false);
        Time.timeScale = 1f;
    }

    public void OpenPauseOptions()
    {
        AudioManager.Instance.PlaySFX(SFXID.UI_Click_Generic);

        pauseMenuPanel.SetActive(false);
        optionsPanel.SetActive(true);
    }

    public void BackToPauseMenu()
    {
        AudioManager.Instance.PlaySFX(SFXID.UI_Click_Back);

        optionsPanel.SetActive(false);
        pauseMenuPanel.SetActive(true);
    }

    public void ExitToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenuScene");
    }

    public void ToggleColorblindFilter()
    {   
        
        if (isColorblindOn == false)
        {
            isColorblindOn = true;
            colorblindText.text = "ON";
            colorblindOverlay.SetActive(true);
            PlayerPrefs.SetInt("ColorblindFilter", 1);
            Debug.Log("Colorblind ON button clicked!");
        }
        else
        {
            isColorblindOn = false;
            colorblindText.text = "OFF";
            colorblindOverlay.SetActive(false);
            PlayerPrefs.SetInt("ColorblindFilter", 0);
            Debug.Log("Colorblind OFF button clicked!");
        }
    }

    public void SetSoundVolume(float volume)
    {
        AudioListener.volume = volume;
        PlayerPrefs.SetFloat("SoundVolume", volume);
        Debug.Log("Sound Volume: " + volume);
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
}

