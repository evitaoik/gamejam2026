using System.Collections;
using TMPro;
using UnityEngine;

public class MemoriesUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MemoryProgressManager memoryProgressManager;

    
    [SerializeField] private GameObject memoriesPanel;

    [SerializeField] private TextMeshProUGUI memoriesText;

    [Header("Display Settings")]
    [SerializeField] private float displayDuration = 3f;

    private Coroutine hideCoroutine;

    private void OnEnable()
    {
        if (memoryProgressManager == null)
        {
            Debug.LogError("MemoryProgressManager is not assigned in MemoriesUI.",this);
            return;
        }

        memoryProgressManager.MemoryCollected += ShowMemoriesUI;
        HideImmediately();
    }

    private void OnDisable()
    {
        if (memoryProgressManager != null)
        {
            memoryProgressManager.MemoryCollected -= ShowMemoriesUI;
        }

        if (hideCoroutine != null)
        {
            StopCoroutine(hideCoroutine);
            hideCoroutine = null;
        }
    }

    private void ShowMemoriesUI(
        int collectedMemories,
        int totalMemories)
    {
        if (memoriesText != null)
        {
            memoriesText.text =$"MEMORIES {collectedMemories} / {totalMemories}";
        }

        if (memoriesPanel != null)
        {
            memoriesPanel.SetActive(true);
        }

        if (hideCoroutine != null)
        {
            StopCoroutine(hideCoroutine);
        }

        hideCoroutine = StartCoroutine(HideAfterDelay());
    }

    private IEnumerator HideAfterDelay()
    {
        yield return new WaitForSeconds(displayDuration);

        if (memoriesPanel != null)
        {
            memoriesPanel.SetActive(false);
        }

        hideCoroutine = null;
    }

    private void HideImmediately()
    {
        if (memoriesPanel != null)
        {
            memoriesPanel.SetActive(false);
        }
    }
}