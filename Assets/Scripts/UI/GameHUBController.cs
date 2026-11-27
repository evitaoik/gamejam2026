using UnityEngine;

public class GameHUBController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject gameHUB;
    [SerializeField] private PauseManager pauseManager;
    [SerializeField] private SceneLoader sceneLoader;

    private void Awake()
    {
        if (gameHUB != null)
        {
            gameHUB.SetActive(false); // Αρχικά κρύβουμε το Game HUB
        }
    }

    private void OnEnable()
    {
        if (sceneLoader == null)
        {
            Debug.LogError("SceneLoader is not assigned in GameHUBController");
            return; 
        }

        if (pauseManager == null)
        {
            Debug.LogError("PauseManager is not assigned in GameHUBController");
            return;
        }

        sceneLoader.CurrentChapterChanged += HandleGameStarted;
        pauseManager.PauseStateChanged += HandlePauseStateChanged;

        RefreseVisibility();
        
    }

    private void OnDisable()
    {
        if (sceneLoader != null)
        {
            sceneLoader.CurrentChapterChanged -= HandleGameStarted;
        }

        if (pauseManager != null)
        {
            pauseManager.PauseStateChanged -= HandlePauseStateChanged;
        }
    }

    private void HandleGameStarted(Chapter chapter)
    {
        RefreseVisibility();
    }

    private void HandlePauseStateChanged(bool isPaused)
    {
        RefreseVisibility();
    }

    private void RefreseVisibility()
    {
        if (gameHUB == null || sceneLoader == null || pauseManager == null) return;

        bool shouldShow =  sceneLoader.GameHasStarted && !pauseManager.IsPaused;
        gameHUB.SetActive(shouldShow);
        
    }

}