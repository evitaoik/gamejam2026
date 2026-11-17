using UnityEngine;
using System.Collections.Generic;
public class StairNPCSpawner : MonoBehaviour
{
    [SerializeField] private StairNPC stairNPCPrefab;
    [SerializeField] private StairController stairController;
    [SerializeField] private int npcCount = 1;
    [SerializeField] private float minDistanceBetweenNPCs = 2f;
    [SerializeField] private float minVerticalDistanceBetweenNPCs = 3f;

    private readonly List<StairNPC> spawnedNPCs = new();
    public StairNPC[] ActiveNPCs => spawnedNPCs.ToArray();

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
        StairLane selectedLane = stairController.GetRandomLane();
        Vector3 spawnPosition = selectedLane.GetRandomSpawnPosition();

        // Έλεγχος αν η θέση spawn είναι πολύ κοντά σε άλλο NPC
        if (!IsSpawnPositionValid(spawnPosition))
        {
            return false; // Αν υπάρχει NPC κοντά, δεν spawnάρουμε νέο NPC
        }

        StairNPC npc = Instantiate(stairNPCPrefab, spawnPosition, Quaternion.identity);

        npc.SetAssignedLane(selectedLane);

        spawnedNPCs.Add(npc);
        return true;
    }


    private bool IsSpawnPositionValid(Vector3 spawnPosition)
    {
        foreach (StairNPC npc in spawnedNPCs)
        {
            float distance = Vector3.Distance(spawnPosition, npc.transform.position);
            if (distance < minDistanceBetweenNPCs)
            {
                return false; 
            }
        }

        foreach (StairNPC npc in spawnedNPCs)
        {
            float yDistance = Mathf.Abs(spawnPosition.y - npc.transform.position.y);
            if (yDistance < minVerticalDistanceBetweenNPCs)
            {
                return false;
            }
        }
        return true; 
    }
}
