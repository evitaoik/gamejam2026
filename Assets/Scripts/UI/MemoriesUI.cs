using TMPro;
using UnityEngine;

public class MemoriesUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MemoryProgressManager memoryProgressManager;
    [SerializeField] private TextMeshProUGUI memoriesText;

    private void OnEnable()
    {
        if (memoryProgressManager == null)
        {
            Debug.LogError("MemoryProgressManager is not assigned in MemoriesUI.",this);
            return;
        }

        memoryProgressManager.MemoryProgressChanged +=UpdateMemoriesUI;

        UpdateMemoriesUI(memoryProgressManager.CollectedMemoriesCount, memoryProgressManager.TotalMemories);
    }

    private void OnDisable()
    {
        if (memoryProgressManager != null)
        {
            memoryProgressManager.MemoryProgressChanged -=UpdateMemoriesUI;
        }
    }

    private void UpdateMemoriesUI(
        int collectedMemories,
        int totalMemories)
    {
        if (memoriesText == null)
        {
            return;
        }

        memoriesText.text = $"MEMORIES {collectedMemories} / {totalMemories}";
    }
}