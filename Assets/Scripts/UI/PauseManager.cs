using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using System;

public class PauseManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SceneLoader sceneLoader; // Αναφορά στον SceneLoader για έλεγχο της κατάστασης του παιχνιδιού.
    [SerializeField] private GameObject pauseMenuPanel; // Αναφορά στο UI του pause menu.
    [SerializeField] private GameObject optionsPanel; // Αναφορά στο UI του options menu.
    [SerializeField] private GameObject howToPlayPanel; // Αναφορά στο UI του how to play menu.
    [SerializeField] private Volume pauseBlurVolume; // Αναφορά στο Volume για το blur effect κατά την παύση.

    private PlayerInputSystem playerInputSystem; // Αναφορά στο σύστημα εισόδου του παίκτη.
    private bool isPaused; // Καταγράφει αν το παιχνίδι είναι σε κατάσταση παύσης.

    public bool IsPaused => isPaused; // Καταγράφει αν το παιχνίδι είναι σε κατάσταση παύσης.
    public event Action<bool> PauseStateChanged; // Εκπέμπει γεγονός όταν αλλάζει η κατάσταση παύσης.

    private void Awake()
    {
        playerInputSystem = new PlayerInputSystem();

        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(false);
        }

        if (pauseBlurVolume != null)
        {
            pauseBlurVolume.weight = 0f;
        }
        if (optionsPanel != null)
        {
            optionsPanel.SetActive(false);
        }
        if (howToPlayPanel != null)
        {
            howToPlayPanel.SetActive(false);
        }
    }

    private void OnEnable()
    {
        playerInputSystem.SystemInputSystem.PauseGame.performed += HandlePauseInput;

        playerInputSystem.SystemInputSystem.Enable();
    }

    private void OnDisable()
    {
        playerInputSystem.SystemInputSystem.PauseGame.performed -= HandlePauseInput;
        playerInputSystem.SystemInputSystem.Disable();
    }

    private void HandlePauseInput(InputAction.CallbackContext context)
    {
        if (sceneLoader == null) return;
        if (!sceneLoader.GameHasStarted) return;

        TogglePause();
    }

    public void TogglePause()
    {
        if (isPaused) 
        {
            Resume();
        }
        else
        {
            PauseGame();
        }
       
    }

    public void PauseGame()
    {
        if (isPaused) return;
        isPaused = true;

        AudioManager.Instance?.PauseMusicAudio();
        AudioManager.Instance.PlaySFX(SFXID.UI_Click_Generic);

        if (pauseBlurVolume != null)
        {
            pauseBlurVolume.weight = 1f;
        }

        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(true);
        }
        Time.timeScale = 0f; // Παύση του χρόνου του παιχνιδιού.
        PauseStateChanged?.Invoke(isPaused);
    }

    public void Resume()
    {
        if (!isPaused) return;
        isPaused = false;

        AudioManager.Instance?.ResumeMusicAudio();
        AudioManager.Instance.PlaySFX(SFXID.UI_Click_Resume);

        if (pauseBlurVolume != null)
        {
            pauseBlurVolume.weight = 0f;
        }
        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(false);
        }
        if (optionsPanel != null)
        {
            optionsPanel.SetActive(false);
        }
        if (howToPlayPanel != null)
        {
            howToPlayPanel.SetActive(false);
        }
        Time.timeScale = 1f; // Επαναφορά του χρόνου του παιχνιδιού.
        PauseStateChanged?.Invoke(isPaused);
    }

    public void ExitGame()
    {
        Time.timeScale = 1f;
        if (pauseBlurVolume != null)
        {
            pauseBlurVolume.weight = 0f;
        }

        Application.Quit();
        Debug.Log("Exiting game.");
    }

    public void OpenOptions()
    {
        
        if (!isPaused) return;
        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(false);
        }
        if (optionsPanel != null)
        {
            AudioManager.Instance.PlaySFX(SFXID.UI_Hover);

            optionsPanel.SetActive(true);
        }
    }
    
    public void OpenHowToPlay()
    {
        if (!isPaused) return;
        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(false);
        }
        if (howToPlayPanel != null)
        {
            AudioManager.Instance.PlaySFX(SFXID.UI_Hover);

            howToPlayPanel.SetActive(true);
        }
    }

    public void CloseOptions()
    {
        if (!isPaused) return;
        if (optionsPanel != null)
        {
            optionsPanel.SetActive(false);
        }
        if (pauseMenuPanel != null)
        {
            AudioManager.Instance.PlaySFX(SFXID.UI_Click_Back);

            pauseMenuPanel.SetActive(true);
        }
    }
    
    public void CloseHowToPlay()
    {
        if (!isPaused) return;
        if (howToPlayPanel != null)
        {
            howToPlayPanel.SetActive(false);
        }
        if (pauseMenuPanel != null)
        {
            AudioManager.Instance.PlaySFX(SFXID.UI_Click_Back);

            pauseMenuPanel.SetActive(true);
        }
    }


    private void OnDestroy()
    {
        Time.timeScale = 1f; // Επαναφορά του χρόνου του παιχνιδιού.

        if (playerInputSystem != null)
        {
            playerInputSystem.Dispose();
        }
    }

    public void ButtonHover()
    {
        AudioManager.Instance.PlaySFX(SFXID.UI_Hover);
    }

}
