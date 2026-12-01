using UnityEngine;

public class LivesUI : MonoBehaviour
{
    private const string HiddenLivesScene = "Chapter_06";

    [Header("References")]
    [SerializeField] private GameObject livesContainer;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private SceneLoader sceneLoader;
    [SerializeField] private LifeIconAnimator[] lifeIcons;

    private int previousLives;
    private bool hasInitialized;

    private void OnEnable()
    {
        if (playerController == null)
        {
            Debug.LogError("PlayerController reference is missing in LivesUI.", this);
        }

        if (playerHealth == null)
        {
            Debug.LogError("PlayerHealth reference is missing in LivesUI.", this);
        }

        if (sceneLoader == null)
        {
            Debug.LogError("SceneLoader reference is missing in LivesUI.", this);
        }

        if (playerController == null || playerHealth == null)
        {
            return;
        }

        playerController.ModeChanged += OnPlayerModeChanged;
        playerHealth.PlayerLivesChanged += UpdateLivesUI;

        if (sceneLoader != null)
        {
            sceneLoader.CurrentChapterChanged += OnCurrentChapterChanged;
        }

        previousLives = Mathf.Clamp(playerHealth.CurrentLives, 0, lifeIcons.Length);

        hasInitialized = true;

        RefreshLivesVisibility();
    }

    private void OnDisable()
    {
        if (playerController != null)
        {
            playerController.ModeChanged -= OnPlayerModeChanged;
        }

        if (playerHealth != null)
        {
            playerHealth.PlayerLivesChanged -= UpdateLivesUI;
        }

        if (sceneLoader != null)
        {
            sceneLoader.CurrentChapterChanged -= OnCurrentChapterChanged;
        }

        hasInitialized = false;
    }

    private void OnPlayerModeChanged(PlayerMode newMode)
    {
        RefreshLivesVisibility();
    }

    private void OnCurrentChapterChanged(Chapter chapter)
    {
        RefreshLivesVisibility();
    }

    private void RefreshLivesVisibility()
    {
        if (livesContainer == null)
        {
            Debug.LogError("LivesContainer reference is missing in LivesUI.", this);
            return;
        }

        bool isStairMode = playerController != null &&playerController.CurrentMode == PlayerMode.Stair;
        bool isHiddenChapter = false;

        if (sceneLoader != null && sceneLoader.CurrentChapter != null)
        {
            string currentSceneName = sceneLoader.CurrentChapter.gameObject.scene.name;
            isHiddenChapter = currentSceneName == HiddenLivesScene;
        }

        bool shouldShow = isStairMode & !isHiddenChapter;

        livesContainer.SetActive(shouldShow);

        if (shouldShow && playerHealth != null)
        {
            RefreshAllLifeIcons(playerHealth.CurrentLives);
        }
    }

    private void RefreshAllLifeIcons(int currentLives)
    {
        currentLives = Mathf.Clamp(currentLives, 0, lifeIcons.Length);

        previousLives = currentLives;

        for (int i = 0; i < lifeIcons.Length; i++)
        {
            if (lifeIcons[i] == null)
            {
                continue;
            }

            if (i < currentLives)
            {
                lifeIcons[i].ShowAndPlayLoop();
            }
            else
            {
                lifeIcons[i].ShowLastHitFrame();
            }
        }
    }

    private void UpdateLivesUI(int currentLives)
    {
        currentLives = Mathf.Clamp(currentLives, 0, lifeIcons.Length);


        if (livesContainer == null || !livesContainer.activeSelf)
        {
            previousLives = currentLives;
            hasInitialized = true;
            return;
        }

        if (!hasInitialized)
        {
            hasInitialized = true;
            RefreshAllLifeIcons(currentLives);
            return;
        }

        Debug.Log($"Lives changed: {previousLives} -> {currentLives}", this);

        if (currentLives < previousLives)
        {
            for (int i = previousLives - 1; i >= currentLives; i--)
            {
                if (i < 0 || i >= lifeIcons.Length)
                {
                    continue;
                }

                if (lifeIcons[i] != null)
                {
                    lifeIcons[i].PlayHitAndHide();
                }
            }
        }
        else if (currentLives > previousLives)
        {
            for (int i = previousLives; i < currentLives; i++)
            {
                if (i < 0 || i >= lifeIcons.Length)
                {
                    continue;
                }

                if (lifeIcons[i] != null)
                {
                    lifeIcons[i].ShowAndPlayLoop();
                }
            }
        }

        previousLives = currentLives;
    }
}