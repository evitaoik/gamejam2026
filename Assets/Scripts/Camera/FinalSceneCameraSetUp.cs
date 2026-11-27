using UnityEngine;

public class FinalSceneCameraSetUp : MonoBehaviour
{
    [SerializeField] private GameObject finalCamera;
    [SerializeField] private Chapter chapter;


    private void Awake()
    {
        if (chapter == null)
        {
            chapter = GetComponentInParent<Chapter>();
        }
    }

    private void OnEnable()
    {
        if (chapter == null)
        {
            Debug.LogError("Chapter not assigned!");
            return;
        }

        chapter.PlayerEnterHallway += HandlePlayerEnterHallway;
    }

    private void OnDisable()
    {
        if (chapter != null)
        {
            chapter.PlayerEnterHallway -= HandlePlayerEnterHallway;
        }
    }

    private void HandlePlayerEnterHallway(Chapter enterChapter)
    {
        ActivateFinalCamera();
    }

    public void ActivateFinalCamera()
    {
        if (finalCamera == null)
        {
            Debug.LogError("Final camera not assigned!");
            return;
        }
        finalCamera.SetActive(true);
    }

}
