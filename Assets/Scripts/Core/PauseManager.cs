using UnityEngine;
using UnityEngine.InputSystem;

public class PauseManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SceneLoader sceneLoader; // Αναφορά στον SceneLoader για έλεγχο της κατάστασης του παιχνιδιού.
    [SerializeField] private GameObject pauseMenuPanel; // Αναφορά στο UI του pause menu.

    private PlayerInputSystem playerInputSystem; // Αναφορά στο σύστημα εισόδου του παίκτη.
    private bool isPaused; // Καταγράφει αν το παιχνίδι είναι σε κατάσταση παύσης.

    public bool IsPaused => isPaused; // Καταγράφει αν το παιχνίδι είναι σε κατάσταση παύσης.

    private void Awake()
    {
        playerInputSystem = new PlayerInputSystem();

        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(false);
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
        if (isPaused) return;
        isPaused = true;
        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(true);
        }
        Time.timeScale = 0f; // Παύση του χρόνου του παιχνιδιού.
    }

    public void Resume()
    {
        if (!isPaused) return;
        isPaused = false;
        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(false);
        }
        Time.timeScale = 1f; // Επαναφορά του χρόνου του παιχνιδιού.
    }


    private void OnDestroy()
    {
        Time.timeScale = 1f; // Επαναφορά του χρόνου του παιχνιδιού.

        if (playerInputSystem != null)
        {
            playerInputSystem.Dispose();
        }
    }
}
