using UnityEngine;
using System.Collections.Generic;
public class HesitantNPCSpawner : MonoBehaviour
{
    [SerializeField] private HesitantNPC hesitantNPCPrefab;
    [SerializeField] private StairController stairController;
    [SerializeField] private CameraController cameraController;
    [SerializeField] private int npcCount = 1;
    [SerializeField] private float minDistanceBetweenNPCs = 2f;
    [SerializeField] private float minVerticalDistanceBetweenNPCs = 3f;

    private readonly List<HesitantNPC> spawnedNPCs = new();
    public HesitantNPC[] ActiveNPCs {
        get
        {
            RemoveDestroyedNPCs();
            return spawnedNPCs.ToArray();
        }
    }

    private void OnEnable()
    {
        if (stairController != null)
        {
            stairController.StairCompleted += HandleStairCompleted;
        }
    }

    private void OnDisable()
    {
        if (stairController != null)
        {
            stairController.StairCompleted -= HandleStairCompleted;
        }
    }

    private void HandleStairCompleted()
    {
        RemoveDestroyedNPCs();
        foreach (HesitantNPC npc in spawnedNPCs)
        {
            if (npc != null)
            {
                Destroy(npc.gameObject);
            }
        }
        spawnedNPCs.Clear();
        Debug.Log("Stair completed, all hesitant NPCs destroyed.");
    }

    private void RemoveDestroyedNPCs()
    {
        spawnedNPCs.RemoveAll(npc => npc == null);
    }

    private void Start()
    {
        int spawnedCount = 0;
        int attemps = 0;

        while (spawnedCount < npcCount && attemps < npcCount * 10)
        {
            if (TrySpawnNPC())
            {
                spawnedCount++;
            }
            attemps++;
        }
    
    }

    private bool TrySpawnNPC()
    {
        if (cameraController == null)
        {
            Debug.LogError("CameraController is not assigned");
            return false;
        }
        
        StairLane selectedLane = stairController.GetRandomLane();
        Vector3 spawnPosition = selectedLane.GetRandomSpawnPosition();

        // Έλεγχος αν η θέση spawn είναι πολύ κοντά σε άλλο NPC
        if (!IsSpawnPositionValid(spawnPosition))
        {
            return false; // Αν υπάρχει NPC κοντά, δεν spawnάρουμε νέο NPC
        }

        HesitantNPC npc = Instantiate(hesitantNPCPrefab, spawnPosition, Quaternion.identity);

        npc.SetAssignedLane(selectedLane);
        npc.SetCameraController(cameraController);

        spawnedNPCs.Add(npc);
        return true;
    }


    private bool IsSpawnPositionValid(Vector3 spawnPosition)
    {
        RemoveDestroyedNPCs();
        foreach (StairNPC stairNPC in StairNPC.ActiveStairNPCs)
        {
            if (stairNPC == null) continue;
            float distance = Vector3.Distance(spawnPosition, stairNPC.transform.position);
            if (distance < minDistanceBetweenNPCs)
            {
                Debug.LogWarning("Spawn position is too close to another NPC");
                return false; 
            }
        }

        foreach (HesitantNPC npc in spawnedNPCs)
        {
            float yDistance = Mathf.Abs(spawnPosition.y - npc.transform.position.y);
            if (yDistance < minVerticalDistanceBetweenNPCs)
            {
                Debug.LogWarning("Spawn position is too close vertically to another NPC");
                return false;
            }
        }
        return true; 
    }
}
