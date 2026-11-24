using System.Collections.Generic;
using UnityEngine;

public class StairNPC : NPC
{
    private StairLane assignedLane;
    private Camera gamePlayCamera;
    private Renderer[] npcRenderers;
    private CameraController cameraController;
    private bool hasBeenVisible;
    private static readonly List<StairNPC> activeStairNPCs = new();

    public static IReadOnlyList<StairNPC> ActiveStairNPCs => activeStairNPCs;
    public StairLane AssignedLane => assignedLane;

    protected virtual bool DestroyWhenOutOfView => true;

    private void Awake()
    {
        gamePlayCamera = Camera.main;
        npcRenderers = GetComponentsInChildren<Renderer>();
    }

    private void OnEnable()
    {
        activeStairNPCs.Add(this);
    }

    
    private void OnDisable()
    {
        activeStairNPCs.Remove(this);
    }

    protected virtual void Update()
    {   
        HandleCameraVisibility();
    }

    private void HandleCameraVisibility()
    {
        if (cameraController == null) return;
        if (!cameraController.IsStairCameraReady) return;
        if (gamePlayCamera == null) return;

        if (!hasBeenVisible && !cameraController.IsStairCameraReady) return;

        bool isVisible = IsVisibleFromGamePlayCamera();
        
        if (isVisible)
        {
            if (cameraController.IsStairCameraReady)
            {
                hasBeenVisible = true;
            } 
            return;
        }

        if (hasBeenVisible && DestroyWhenOutOfView)
        {
            Debug.Log(
                $"{name}: left the camera view and will be destroyed.",
                this);
            Destroy(gameObject);
        }
    }

    public void SetCameraController(CameraController controller)
    {
        cameraController = controller;

    }

    public void SetAssignedLane(StairLane lane)
    {
        assignedLane = lane;
    }

    public virtual bool BlocksPlayer(float palyerY, float blockDistance)
    {
        return false;
    }

    private bool IsVisibleFromGamePlayCamera()
    {
        Plane[] planes = GeometryUtility.CalculateFrustumPlanes(gamePlayCamera);

        foreach (Renderer npcRenderer in npcRenderers)
        {
            if (npcRenderer == null || !npcRenderer.enabled) continue;

            if (GeometryUtility.TestPlanesAABB(planes, npcRenderer.bounds))
            {
                return true;
            }
        }
        return false;
    }
}
