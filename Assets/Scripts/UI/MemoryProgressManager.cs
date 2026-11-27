using UnityEngine;
using System;
using System.Collections.Generic;

public class MemoryProgressManager : MonoBehaviour
{
    [Header("Reference")]
    [SerializeField] private SceneLoader sceneLoader;

    private readonly HashSet<string> collectedMemoriesIds = new();

    private ChapterPuzzleBridge currentBridge;

    public int CollectedMemoriesCount => collectedMemoriesIds.Count;
    public int TotalMemories => 7;

    public event Action<int, int> MemoryProgressChanged;

    private void OnEnable()
    {
        if (sceneLoader == null)
        {
            Debug.LogError("SceneLoader is not assigned in MemoryProgressManager");
            return;
        }

        sceneLoader.CurrentChapterChanged += HandleCurrentChapterChanged;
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
        UnsubscribeFromCurrentBridge();

        if (newChapter == null)
        {
            Debug.LogWarning("New chapter is null in MemoryProgressManager");
            return;
        }

        currentBridge = newChapter.GetComponentInChildren<ChapterPuzzleBridge>(true);

        if (currentBridge == null)
        {
            Debug.LogWarning("ChapterPuzzleBridge not found in the new chapter");
            return;
        }

        currentBridge.PuzzleSolved += HandlePuzzleSolved;
    }

    private void HandlePuzzleSolved(string levelId, bool memoryFound)
    {
        if (!memoryFound) return;

        if (string.IsNullOrWhiteSpace(levelId))
        {
            Debug.LogWarning("Level ID is null or empty in MemoryProgressManager");
            return;
        }

        bool wasAdded = collectedMemoriesIds.Add(levelId);
        if (!wasAdded) return;

        MemoryProgressChanged?.Invoke(CollectedMemoriesCount, TotalMemories);
        Debug.Log($"Memory collected: {levelId} |" + $"{CollectedMemoriesCount}/{TotalMemories}", this);
    }

    private void UnsubscribeFromCurrentBridge()
    {
        if (currentBridge == null) return;
        currentBridge.PuzzleSolved -= HandlePuzzleSolved;
        currentBridge = null;
    }
    
}
