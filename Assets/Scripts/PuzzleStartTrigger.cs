using UnityEngine;

public class PuzzleStartTrigger : MonoBehaviour
{
    private bool hasTriggered;

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered) return;
        
        PlayerController player = other.GetComponent<PlayerController>();
        if (player == null) return;
        

        hasTriggered = true;
        player.ChangeMode(PlayerMode.Puzzle); // Αλλάζει τον παίκτη σε Puzzle mode όταν εισέρχεται στο puzzle
    }
}
