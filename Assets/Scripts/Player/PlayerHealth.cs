using UnityEngine;
using System.Collections;
using System;

public class PlayerHealth : MonoBehaviour
{
    [Header("Player Health Settings")]
    [SerializeField] private int maxLives = 3;
    [SerializeField] private float damageCooldown = 2f;

    [Header("Hit Flash Settings")]
    [SerializeField] private bool enableFlashing = true;
    [SerializeField] private Renderer[] playerRenderers;
    [SerializeField] private int numberOfFlashes = 5;
    [SerializeField] private float flashDuration = 0.5f;

    private int currentLives;
    private bool isDamaged;

    public int CurrentLives => currentLives;

    public event Action PlayerDied; 
    public event Action<int> PlayerLivesChanged;

    public void Awake()
    {
        currentLives = maxLives;
    }

    public void ResetLives()
    {
        StopAllCoroutines();
        currentLives = maxLives;
        PlayerLivesChanged?.Invoke(currentLives);
        isDamaged = false;
        SetRendersVisible(true);
    }


    private void SetRendersVisible(bool visible)
    {
        foreach (Renderer renderer in playerRenderers)
        {
            renderer.enabled = visible;
        }
    }

    public bool TryTakeHit()
    {
        if (isDamaged) return false; // Αν ο παίκτης είναι ήδη σε κατάσταση ζημιάς, δεν παίρνει άλλο χτύπημα
       
        currentLives--;
        PlayerLivesChanged?.Invoke(currentLives);
        Debug.Log("Player took a hit. Current lives: " + currentLives);
        // AudioManager.Instance.PlayDialogue(DialogueID.Hit); // Παίζει τον ήχο του χτυπήματος
        

        StartCoroutine(DamageCooldownCoroutine());

        if (enableFlashing)
        {
            StartCoroutine(FlashPlayerCoroutine());
        }
        if (currentLives <= 0)
        {
            PlayerDied?.Invoke();
            AudioManager.Instance.PlaySFX(SFXID.Fail);
        }
        return true;
    }
    private IEnumerator FlashPlayerCoroutine()
    {

        for (int i = 0; i < numberOfFlashes; i++)
        {
            SetRendersVisible(false);
            yield return new WaitForSeconds(flashDuration);
            SetRendersVisible(true);
            yield return new WaitForSeconds(flashDuration);
        }

        SetRendersVisible(true);
    }
    private IEnumerator DamageCooldownCoroutine()
    {
        isDamaged = true;
        yield return new WaitForSeconds(damageCooldown);
        isDamaged = false;
    }
}
