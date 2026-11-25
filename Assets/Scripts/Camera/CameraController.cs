using UnityEngine;
using System.Collections;
using Unity.Cinemachine;

public class CameraController : MonoBehaviour
{
    [Header("Chapter Cameras")]
    [SerializeField] private GameObject stairCamera;
    [SerializeField] private GameObject puzzleCamera;
    [SerializeField] private GameObject hallwayCamera;
    [SerializeField] private HallwayCameraTarget hallwayCameraTarget;

    private CinemachineBrain cinemachineBrain;
    private Coroutine stairCameraRoutine;

    public bool IsStairCameraReady {get; private set;}

    private void Awake()
    {
        Camera mainCamera = Camera.main;
        if (mainCamera == null)
        {
            Debug.LogError("Main camera not found", this);
            return;

        }
        cinemachineBrain = mainCamera.GetComponent<CinemachineBrain>();
        if (cinemachineBrain == null)
        {
            Debug.LogError("CinemachineBrain not found on main camera", this);
        }
    }
    public void ShowStairCamera()
    {
        if (!ValidateCameras())
        {
            Debug.LogError("Cameras are not properly assigned");
            return;
        }
        
        IsStairCameraReady = false;
        if (hallwayCameraTarget != null)
        {
            hallwayCameraTarget.StopFollowingPlayer();
        }
        else
        {
            Debug.LogWarning("Hallway camera target is not assigned", this);
        }
        stairCamera.SetActive(true);
        puzzleCamera.SetActive(false);
        hallwayCamera.SetActive(false);

        if (stairCameraRoutine != null)
        {
            StopCoroutine(stairCameraRoutine);
        }

        stairCameraRoutine = StartCoroutine(WaitUntilStairCameraReady());

        Debug.Log("Stair camera activation started", this);
    }

    public void ShowPuzzleCamera()
    {
        if (!ValidateCameras())
        {
            Debug.LogError("Cameras are not properly assigned");
            return;
        }

        if (stairCameraRoutine != null)
        {
            StopCoroutine(stairCameraRoutine);
            stairCameraRoutine = null;
        }

        IsStairCameraReady = false;

        stairCamera.SetActive(false);
        hallwayCamera.SetActive(false);
        if (hallwayCameraTarget != null)
        {
            hallwayCameraTarget.StopFollowingPlayer();
        }
        else
        {
            Debug.LogWarning("Hallway camera target is not assigned", this);
        }
        puzzleCamera.SetActive(true);

        Debug.Log("Puzzle camera activated", this);
    }
    

    public void ShowHallwayCamera(Transform hallwayCameraAnchor)
    {
        if (!ValidateCameras())
        {
            Debug.LogError("Cameras are not properly assigned");
            return;
        }

        if (hallwayCameraAnchor == null)
        {
            Debug.LogWarning("Hallway camera anchor is not assigned", this);
            return;
        }

        if (stairCameraRoutine != null)
        {
            StopCoroutine(stairCameraRoutine);
            stairCameraRoutine = null;
        }

        stairCamera.SetActive(false);
        puzzleCamera.SetActive(false);
        hallwayCamera.SetActive(true);
        if (hallwayCameraTarget != null)
        {
            hallwayCameraTarget.StartFollowingPlayer(hallwayCameraAnchor);
        } else
        {
            Debug.LogWarning("Hallway camera target is not assigned", this);
        }


        Debug.Log("Hallway camera activated", this);
    }

    private IEnumerator WaitUntilStairCameraReady()
    {
        yield return null;

        if (cinemachineBrain == null)
        {
            Debug.LogError("Cannot wait for stair camera, CinemachineBrain is not assigned", this);
            stairCameraRoutine = null;
            yield break;
        }

        while (cinemachineBrain.IsBlending)
        {
            if (stairCamera == null || !stairCamera.activeInHierarchy)
            {
                stairCameraRoutine = null;
                yield break;
            }
            yield return null;
        }

        if (stairCamera == null || !stairCamera.activeInHierarchy)
        {
            stairCameraRoutine = null;
            yield break;
        }

        IsStairCameraReady = true;
        stairCameraRoutine = null;

        Debug.Log("Stair camera is ready", this);
        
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
        if (hallwayCamera == null)
        {
            Debug.LogError("Hallway camera is not assigned");
            return false;
        }
        return true;
        
    }

   
  
}
