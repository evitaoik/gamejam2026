using UnityEngine;

public class LivesUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject livesContainer;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private LifeIconAnimator[] lifeIcons;

    private int previousLives;
    private bool hasInitialized;

    private void OnEnable()
    {
        if (playerController == null)
        {
            Debug.LogError(
                "PlayerController reference is missing in LivesUI.",
                this);
        }

        if (playerHealth == null)
        {
            Debug.LogError(
                "PlayerHealth reference is missing in LivesUI.",
                this);
        }

        if (playerController == null || playerHealth == null)
        {
            return;
        }

        playerController.ModeChanged += OnPlayerModeChanged;
        playerHealth.PlayerLivesChanged += UpdateLivesUI;

        previousLives = Mathf.Clamp(
            playerHealth.CurrentLives,
            0,
            lifeIcons.Length);

        hasInitialized = true;

        OnPlayerModeChanged(playerController.CurrentMode);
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

        hasInitialized = false;
    }

    private void OnPlayerModeChanged(PlayerMode newMode)
    {
        if (livesContainer == null)
        {
            Debug.LogError(
                "LivesContainer reference is missing in LivesUI.",
                this);

            return;
        }

        bool shouldShow = newMode == PlayerMode.Stair;

        livesContainer.SetActive(shouldShow);

        if (shouldShow && playerHealth != null)
        {
            RefreshAllLifeIcons(playerHealth.CurrentLives);
        }
    }

    private void RefreshAllLifeIcons(int currentLives)
    {
        currentLives = Mathf.Clamp(
            currentLives,
            0,
            lifeIcons.Length);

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
                lifeIcons[i].HideImmediately();
            }
        }
    }

    private void UpdateLivesUI(int currentLives)
    {
        currentLives = Mathf.Clamp(
            currentLives,
            0,
            lifeIcons.Length);

        if (!hasInitialized)
        {
            previousLives = currentLives;
            hasInitialized = true;
            RefreshAllLifeIcons(currentLives);
            return;
        }

        Debug.Log(
            $"Lives changed: {previousLives} -> {currentLives}",
            this);

        if (currentLives < previousLives)
        {
            // Παίζει hit στις ζωές που χάθηκαν.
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
            // Εμφανίζει ξανά τις ζωές που επανήλθαν.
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