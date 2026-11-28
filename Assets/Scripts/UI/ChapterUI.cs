using UnityEngine;
using TMPro;
public class ChapterUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TextMeshProUGUI chapterText;
    [SerializeField] private SceneLoader sceneLoader;

    private void OnEnable()
    {
        if (sceneLoader == null)
        {
            Debug.LogError("SceneLoader reference is missing in ChapterUI.");
            return;
        }
        sceneLoader.CurrentChapterChanged += UpdateChapterUI;
        if (sceneLoader.CurrentChapter != null)
        {
            UpdateChapterUI(sceneLoader.CurrentChapter);
        }
    }

    private void OnDisable()
    {
        if (sceneLoader != null)
        {
            sceneLoader.CurrentChapterChanged -= UpdateChapterUI;
        }
    }

    private void UpdateChapterUI(Chapter newChapter)
    {
        if (chapterText == null || newChapter == null)
        {
            return;
        }
        chapterText.text = $"CHAPTER_0{newChapter.ChapterIndex}: {newChapter.ChapterTitle}";
    }
}
