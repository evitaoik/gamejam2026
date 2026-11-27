using UnityEngine;
using UnityEngine.UI;

public class LivesUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject livesContainer;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private Image[] lifeImages;
    [SerializeField] private PlayerHealth playerHealth;

    private void OnEnable()
    {
        if (playerController == null)
        {
            Debug.LogError("PlayerController reference is missing in LivesUI.");
        }

        if (playerHealth == null)
        {
            Debug.LogError("PlayerHealth reference is missing in LivesUI.");
        }

        Debug.Log(
            $"LivesUI enabled | " +
            $"Current Lives: {playerHealth.CurrentLives} | " +
            $"Life Images: {lifeImages.Length}",
            this);

        playerController.ModeChanged += OnPlayerModeChanged;
        playerHealth.PlayerLivesChanged += UpdateLivesUI;

        // ενημερώνει το UI με τις τρέχουσες ζωές του παίκτη
        OnPlayerModeChanged(playerController.CurrentMode);
        UpdateLivesUI(playerHealth.CurrentLives);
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
    }

    private void OnPlayerModeChanged(PlayerMode newMode)
    {
        if (livesContainer == null)
        {
            Debug.LogError("LivesContainer reference is missing in LivesUI.");
            return;
        }

        livesContainer.SetActive(newMode == PlayerMode.Stair);
    }

    private void UpdateLivesUI(int currentLives)
    {
        for (int i = 0; i < lifeImages.Length; i++)
        {   
            Debug.Log($"Updating lives UI: {currentLives}", this);
            if (lifeImages[i] == null) continue;
            lifeImages[i].gameObject.SetActive(i < currentLives);
        }
    }
}
