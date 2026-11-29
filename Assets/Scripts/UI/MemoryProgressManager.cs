using UnityEngine;
using System;
using System.Collections.Generic;

public class MemoryProgressManager : MonoBehaviour
{
    [Header("Reference")]
    [SerializeField] private SceneLoader sceneLoader;

    [Header("Settings")]
    [SerializeField] private int totalMemories = 7;

    private readonly HashSet<string> collectedMemoriesIds = new();

    private ChapterPuzzleBridge currentBridge;

    // Η μνήμη που συλλέχθηκε στην τρέχουσα προσπάθεια.
    // Αν γίνει restart πριν ολοκληρωθεί το puzzle, αφαιρείται.
    private string currentAttemptMemoryId;

    public int CollectedMemoriesCount => collectedMemoriesIds.Count;
    public int TotalMemories => totalMemories;

    public event Action<int, int> MemoryProgressChanged;
    public event Action<int, int> MemoryCollected;

    private void OnEnable()
    {
        if (sceneLoader == null)
        {
            Debug.LogError("SceneLoader is not assigned in MemoryProgressManager.",this);
            return;
        }

        sceneLoader.CurrentChapterChanged += HandleCurrentChapterChanged;
        NotifyProgressChanged();
    }

    private void OnDisable()
    {
        if (sceneLoader != null)
        {
            sceneLoader.CurrentChapterChanged -= HandleCurrentChapterChanged;
        }

        UnsubscribeFromCurrentBridge();
    }

    private void HandleCurrentChapterChanged(Chapter newChapter)
    {
        /*
         * Αν αλλάζει ή ξαναφορτώνεται το chapter ενώ υπάρχει
         * προσωρινή μνήμη, σημαίνει ότι η προηγούμενη προσπάθεια
         * δεν ολοκληρώθηκε. Επομένως αφαιρούμε τη μνήμη.
         */
        RemoveCurrentAttemptMemory();

        UnsubscribeFromCurrentBridge();

        if (newChapter == null)
        {
            Debug.LogWarning("New chapter is null in MemoryProgressManager.",this);
            return;
        }

        currentBridge =
            newChapter.GetComponentInChildren<ChapterPuzzleBridge>(true);

        if (currentBridge == null)
        {
            Debug.LogWarning("ChapterPuzzleBridge not found in the new chapter.",this);
            return;
        }

        // Ενημέρωση ακριβώς τη στιγμή που συλλέγεται η μνήμη.
        currentBridge.MemoryFound += HandleMemoryFound;

        // [Αλλαγή Χάρη 29/11] Η μνήμη χάνεται ξανά με undo ή restart πριν
        // λυθεί το puzzle. Χωρίς αυτό ο μετρητής έμενε π.χ. 1/7 αντί για 0/7.
        currentBridge.MemoryLost += HandleMemoryLost;

        // Επιβεβαίωση της μνήμης όταν ολοκληρώνεται το puzzle.
        currentBridge.PuzzleSolved += HandlePuzzleSolved;
    }

    private void HandleMemoryFound(string levelId)
    {
        if (string.IsNullOrWhiteSpace(levelId))
        {
            Debug.LogWarning("Level ID is null or empty in MemoryProgressManager.", this);
            return;
        }

        bool wasAdded = collectedMemoriesIds.Add(levelId);

        if (!wasAdded)
        {
            return;
        }

        // Η μνήμη είναι προσωρινή μέχρι να ολοκληρωθεί το puzzle.
        currentAttemptMemoryId = levelId;

        NotifyProgressChanged();
        MemoryCollected?.Invoke(CollectedMemoriesCount, TotalMemories);

        Debug.Log(
            $"Memory found: {levelId} | " +
            $"{CollectedMemoriesCount}/{TotalMemories}",
            this);
    }

    // [Αλλαγή Χάρη 29/11] Νέα μέθοδος, καλείται από το MemoryLost του ChapterPuzzleBridge.
    private void HandleMemoryLost(string levelId)
    {
        // Αφαιρείται μόνο η προσωρινή μνήμη της τρέχουσας προσπάθειας.
        // Μια μνήμη που επιβεβαιώθηκε με λυμένο puzzle μένει.
        if (string.IsNullOrWhiteSpace(levelId) || levelId != currentAttemptMemoryId)
        {
            return;
        }

        RemoveCurrentAttemptMemory();
    }

    private void HandlePuzzleSolved(string levelId, bool memoryFound)
    {
        if (!memoryFound)
        {
            // Το puzzle ολοκληρώθηκε χωρίς να βρεθεί μνήμη.
            currentAttemptMemoryId = null;
            return;
        }

        if (string.IsNullOrWhiteSpace(levelId))
        {
            Debug.LogWarning("Level ID is null or empty in MemoryProgressManager.", this);

            return;
        }

        /*
         * Κανονικά η μνήμη έχει ήδη προστεθεί από το MemoryFound.
         * Αυτό είναι fallback σε περίπτωση που για κάποιον λόγο
         * δεν προηγήθηκε το συγκεκριμένο event.
         */
        bool wasAdded = collectedMemoriesIds.Add(levelId);

        // Το puzzle ολοκληρώθηκε, άρα η μνήμη δεν είναι πλέον προσωρινή.
        currentAttemptMemoryId = null;

        if (wasAdded)
        {
            NotifyProgressChanged();
        }

        Debug.Log(
            $"Memory confirmed: {levelId} | " +
            $"{CollectedMemoriesCount}/{TotalMemories}",
            this);
    }

    private void RemoveCurrentAttemptMemory()
    {
        if (string.IsNullOrWhiteSpace(currentAttemptMemoryId))
        {
            return;
        }

        bool wasRemoved = collectedMemoriesIds.Remove(currentAttemptMemoryId);

        Debug.Log(
            $"Temporary memory removed: {currentAttemptMemoryId}",
            this);

        currentAttemptMemoryId = null;

        if (wasRemoved)
        {
            NotifyProgressChanged();
        }
    }

    private void NotifyProgressChanged()
    {
        MemoryProgressChanged?.Invoke(
            CollectedMemoriesCount,
            TotalMemories);
    }

    private void UnsubscribeFromCurrentBridge()
    {
        if (currentBridge == null)
        {
            return;
        }

        currentBridge.MemoryFound -= HandleMemoryFound;
        currentBridge.MemoryLost -= HandleMemoryLost; // [Αλλαγή Χάρη 29/11]
        currentBridge.PuzzleSolved -= HandlePuzzleSolved;

        currentBridge = null;
    }

    public void HandleChapterRestart()
    {
        RemoveCurrentAttemptMemory();
    }
}