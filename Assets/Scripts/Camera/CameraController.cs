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

    [Header("Optional Intro Zoom")]
    [SerializeField] private CinemachineCamera introZoomCamera;
    [SerializeField] private float introZoomDuration = 2f;
    [SerializeField] private float introStartSize = 20f;
    [SerializeField] private float introEndSize = 10f;

    private CinemachineBrain cinemachineBrain;
    private Coroutine stairCameraRoutine;
    private Coroutine introZoomRoutine;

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

        if (introZoomCamera != null)
        {
            LensSettings lens = introZoomCamera.Lens;
            lens.OrthographicSize = introStartSize;
            introZoomCamera.Lens = lens;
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

    public void PlayIntroZoom()
    {
        if (introZoomCamera == null)
        {
            Debug.LogError("Intro zoom camera is not assigned", this);
            return;
        }

        if (introZoomRoutine != null)
        {
            StopCoroutine(introZoomRoutine);
        }

        introZoomRoutine = StartCoroutine(IntroZoomCoroutine());
    }

    private IEnumerator IntroZoomCoroutine()
    {
        float duration = Mathf.Max(0.01f, introZoomDuration);
        float elapsed = 0f;

        LensSettings lens = introZoomCamera.Lens;

        float currentSize = lens.OrthographicSize;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progres = Mathf.Clamp01(elapsed / duration);
            float smoothprogress = Mathf.SmoothStep(0f, 1f, progres);

            lens = introZoomCamera.Lens;
            lens.OrthographicSize = Mathf.Lerp(currentSize, introEndSize, smoothprogress);
            introZoomCamera.Lens = lens;
            yield return null;
        }

        lens = introZoomCamera.Lens;
        lens.OrthographicSize = introEndSize;
        introZoomCamera.Lens = lens;

        introZoomRoutine = null;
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
