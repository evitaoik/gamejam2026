using UnityEngine;
using UnityEngine.UI;

public class LivesUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Image[] lifeImages;
    [SerializeField] private PlayerHealth playerHealth;

    private void OnEnable()
    {
        if (playerHealth == null)
        {
            Debug.LogError("PlayerHealth reference is missing in LivesUI.");
        }

        Debug.Log(
            $"LivesUI enabled | " +
            $"Current Lives: {playerHealth.CurrentLives} | " +
            $"Life Images: {lifeImages.Length}",
            this);


        playerHealth.PlayerLivesChanged += UpdateLivesUI;

        // ενημερώνει το UI με τις τρέχουσες ζωές του παίκτη
        UpdateLivesUI(playerHealth.CurrentLives);
    }

    private void OnDisable()
    {
        if (playerHealth != null)
        {
            playerHealth.PlayerLivesChanged -= UpdateLivesUI;
        }
    }

    private void UpdateLivesUI(int currentLives)
    {
        for (int i = 0; i < lifeImages.Length; i++)
        {   
            Debug.Log($"Updating lives UI: {currentLives}", this);
            if (lifeImages[i] == null) continue;
            lifeImages[i].enabled = i < currentLives;
        }
    }
}
