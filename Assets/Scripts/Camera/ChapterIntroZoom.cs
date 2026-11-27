using UnityEngine;

public class ChapterIntroZoom : MonoBehaviour
{
    [SerializeField] private Chapter chapter;
    [SerializeField] private CameraController cameraController;

    private void OnEnable()
    {
        if (chapter == null)
        {
            Debug.LogError("Chapter reference is missing.", this);
        }
        
        chapter.PlayerEnterPuzzle += HandlePlayerEnterPuzzle;
    }

    private void OnDisable()
    {
        if (chapter != null)
        {
            chapter.PlayerEnterPuzzle -= HandlePlayerEnterPuzzle;
        }
    }

    private void HandlePlayerEnterPuzzle(Chapter enteredChapter)
    {
        if (enteredChapter != chapter) return; 
        
        if (cameraController == null)
        {
            Debug.LogError("CameraController reference is missing.", this);
            return;
        }

        cameraController.PlayIntroZoom();
    }
}
