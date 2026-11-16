using UnityEngine;
using System.Collections.Generic;
public class StairNPCSpawner : MonoBehaviour
{
    [SerializeField] private HesitantNPC hesitantNPCPrefab;
    [SerializeField] private StairController stairController;
    [SerializeField] private int npcCount = 1;
    [SerializeField] private float minDistanceBetweenNPCs = 2f;

    private readonly List<HesitantNPC> spawnedNPCs = new();
    public HesitantNPC[] ActiveNPCs => spawnedNPCs.ToArray();

    private void Start()
    {
        for (int i = 0; i < npcCount; i++)
        {
            int randomLaneIndex = Random.Range(0, stairController.Lanes.Length);
            StairLane selectedLane = stairController.Lanes[randomLaneIndex];
            
            float randomY = Random.Range(selectedLane.BottomSpawnPoint.position.y, selectedLane.TopSpawnPoint.position.y);
            
            Vector3 spawnPosition = new Vector3(selectedLane.transform.position.x, randomY, selectedLane.transform.position.z);

            // Έλεγχος αν η θέση spawn είναι πολύ κοντά σε άλλο NPC
            if (IsCloseToOtherNPC(spawnPosition))
            {
                continue;
            }

            HesitantNPC npc = Instantiate(hesitantNPCPrefab, spawnPosition, Quaternion.identity);

            npc.SetLaneIndex(randomLaneIndex);

            Debug.Log("NPC lane: " + npc.LaneIndex);
            spawnedNPCs.Add(npc);
        }
    
    }


    private bool IsCloseToOtherNPC(Vector3 spawnPosition)
    {
        foreach (HesitantNPC npc in spawnedNPCs)
        {
            float distance = Vector3.Distance(spawnPosition, npc.transform.position);
            if (distance < minDistanceBetweenNPCs)
            {
                return true; // Υπάρχει NPC κοντά στη θέση spawn
            }
        }
        return false; // Δεν υπάρχει NPC κοντά στη θέση spawn
    }
}
