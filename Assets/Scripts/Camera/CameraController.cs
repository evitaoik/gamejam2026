using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("Chapter Cameras")]
    [SerializeField] private GameObject stairCamera;
    [SerializeField] private GameObject puzzleCamera;

    public void ShowStairCamera()
    {
        if (!ValidateCameras())
        {
            Debug.LogError("Cameras are not properly assigned");
            return;
        }

        stairCamera.SetActive(true);
        puzzleCamera.SetActive(false);

        Debug.Log("Stair camera is now active");
    }

    public void ShowPuzzleCamera()
    {
        if (!ValidateCameras())
        {
            Debug.LogError("Cameras are not properly assigned");
            return;
        }

        stairCamera.SetActive(false);
        puzzleCamera.SetActive(true);

        Debug.Log(
            $"CM_Puzzle active: {puzzleCamera.activeSelf}, " +
            $"CM_Stair active: {stairCamera.activeSelf}",
            this
        );
    }

    private bool ValidateCameras()
    {
        if (stairCamera == null)
        {
            Debug.LogError("Stair camera is not assigned");
            return false;
        }
        if (puzzleCamera == null)
        {
            Debug.LogError("Puzzle camera is not assigned");
            return false;
        }
        return true;
        
    }
}
