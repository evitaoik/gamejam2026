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
        memoryProgressManager.MemoryProgressChanged += RefreshText; // [Αλλαγή Χάρη 29/11]

        // [Αλλαγή Χάρη 29/11] Το πλαίσιο του κειμένου χωράει ίσα ίσα το "1 / 7".
        // Ψηφία πιο φαρδιά από το 1 (0, 2, 3...) έσπαγαν τον αριθμό σε δύο
        // γραμμές. Χωρίς αναδίπλωση μένει πάντα σε μία γραμμή.
        if (memoriesText != null) memoriesText.textWrappingMode = TextWrappingModes.NoWrap;

        // [Αλλαγή Χάρη 29/11] Το "MEMORIES:" είναι ζωγραφισμένο μέσα στην εικόνα
        // memories.png και δεν μετακινείται. Ο αριθμός μπαίνει αριστερά
        // στοιχισμένος ακριβώς μετά από αυτό, στο ύψος του, ώστε το σύνολο
        // "MEMORIES: 1 / 7" να κάθεται στη μέση του πλαισίου όποια ψηφία κι αν έχει.
        // Το μέγεθος 22 κάνει τα ψηφία ίδιου ύψους με τα γράμματα της εικόνας·
        // στο 30 ήταν πιο μεγάλα και ακουμπούσαν τη δεξιά άκρη του πλαισίου.
        // Κάθετα το κέντρο των ψηφίων (Geometry: το ίδιο το σχήμα τους, όχι η
        // γραμμή της γραμματοσειράς) μπαίνει στο κέντρο των γραμμάτων της
        // εικόνας, που είναι και το κέντρο της μωβ λωρίδας.
        // Τα νούμερα είναι pixels της εικόνας (258 x 84), μετρημένα από το κέντρο της.
        // if (memoriesText != null)
        // {
        //     memoriesText.horizontalAlignment = HorizontalAlignmentOptions.Left;
        //     memoriesText.verticalAlignment = VerticalAlignmentOptions.Geometry;
        //     memoriesText.enableAutoSizing = false;
        //     memoriesText.fontSize = 22f;
        //     RectTransform box = memoriesText.rectTransform;
        //     box.pivot = new Vector2(0f, 0.5f);
        //     box.anchoredPosition = new Vector2(39f, -28f);
        //     box.sizeDelta = new Vector2(100f, box.sizeDelta.y);
        // }

        HideImmediately();
    }

    private void OnDisable()
    {
        if (memoryProgressManager != null)
        {
            memoryProgressManager.MemoryCollected -= ShowMemoriesUI;
            memoryProgressManager.MemoryProgressChanged -= RefreshText; // [Αλλαγή Χάρη 29/11]
        }

        if (hideCoroutine != null)
        {
            StopCoroutine(hideCoroutine);
            hideCoroutine = null;
        }
    }

    private void ShowMemoriesUI(int collectedMemories, int totalMemories)
    {
        if (memoriesText != null)
        {
            memoriesText.text =$" {collectedMemories} / {totalMemories}";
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

    // [Αλλαγή Χάρη 29/11] Όταν ο μετρητής κατεβαίνει (undo ή restart μετά από
    // μνήμη) και το panel φαίνεται ακόμα, ο αριθμός διορθώνεται αμέσως.
    // Δεν ανοίγει το panel, μόνο ενημερώνει το κείμενο.
    private void RefreshText(int collectedMemories, int totalMemories)
    {
        if (memoriesText != null)
        {
            memoriesText.text = $" {collectedMemories} / {totalMemories}";
        }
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