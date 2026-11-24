using UnityEngine;
using System.Collections.Generic;
using System.Collections;

public class RunnerNPCSpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RunnerNPC runnerNPCPrefab;
    [SerializeField] private StairController stairController;
    [SerializeField] private CameraController cameraController;

    [Header("Spawn Time Settings")]
    [SerializeField] private float minSpawnTime = 3f;
    [SerializeField] private float maxSpawnTime = 7f;

    [Header("Spawn Position Settings")]
    [SerializeField] private float spawnDistanceBehindPlayer = 5f;
    [SerializeField] private float spawnZOffset = 0.5f;
    [SerializeField] private float minimumDistanceFromOtherNPCs = 2f;

    [Header("Spawn Limit Settings")]
    [SerializeField] private int maxActiveRunners = 2;
    [SerializeField] private int maxRunners = 3;

    private readonly List<RunnerNPC> activeRunners = new();
    private int totalSpawnedRunners = 0;

    private void OnEnable()
    {
        if (stairController != null)
        {
            stairController.StairCompleted += HandleStairCompleted;
        }
        StartCoroutine(SpawnRunnersRoutine());
    }

    private void OnDisable()
    {
        if (stairController != null)
        {
            stairController.StairCompleted -= HandleStairCompleted;
        }
        StopCoroutine(SpawnRunnersRoutine());
    }

    private bool TryGetSpawnPosition(out StairLane selectedLane, out Vector3 spawnPosition)
    {
        selectedLane = null;
        spawnPosition = Vector3.zero;

        if (stairController == null)
        {
            Debug.LogError("StairController is not assigned");
            return false;
        }

        selectedLane = stairController.GetRandomLane();
        if (selectedLane == null)
        {
            Debug.LogError("Failed to get a random lane");
            return false;
        }
        
        if (selectedLane.BottomSpawnPoint == null)
        {
            Debug.LogError("Selected lane does not have a bottom spawn point");
            return false;
        }

        if (selectedLane.TopSpawnPoint == null)
        {
            Debug.LogError("Selected lane does not have a top spawn point");
            return false;
        }
        
        Vector3 playerPosition = stairController.GetCurrentPlayerPosition();

        float spawnY = playerPosition.y - spawnDistanceBehindPlayer;
        float minimumSpawnY = selectedLane.BottomSpawnPoint.position.y;
        float maximumSpawnY = selectedLane.TopSpawnPoint.position.y;

        // Αν η θέση πίσω από τον Player είναι κάτω από το επιτρεπτό όριο, το spawn ακυρώνεται.
        if (spawnY < minimumSpawnY)
        {
            Debug.LogWarning("Spawn position is below the minimum allowed Y");
            return false;
        }
        if (spawnY > maximumSpawnY)
        {
            Debug.LogWarning("Spawn position is above the maximum allowed Y");
            return false;
        }

        spawnPosition = new Vector3(selectedLane.transform.position.x, spawnY, selectedLane.transform.position.z - spawnZOffset);  

        foreach (StairNPC stairNPC in StairNPC.ActiveStairNPCs)
        {
            if (stairNPC == null) continue;

            float distY = Mathf.Abs(spawnPosition.y - stairNPC.transform.position.y);

            if (distY < minimumDistanceFromOtherNPCs)
            {
                Debug.LogWarning("Spawn position is too close to another NPC");
                return false;
            }
        }

        return true;
    }

    private bool TrySpawnRunnerNPC()
    {
        RemoveDestroyedRunners();
        if (totalSpawnedRunners >= maxRunners) return false;
        if (activeRunners.Count >= maxActiveRunners) return false;
        if (runnerNPCPrefab == null) return false;
        if (cameraController == null) return false;

        if (!TryGetSpawnPosition(out StairLane selectedLane, out Vector3 spawnPosition)) return false;

        RunnerNPC newRunner = Instantiate(runnerNPCPrefab, spawnPosition, Quaternion.identity);

        newRunner.SetAssignedLane(selectedLane);
        newRunner.SetCameraController(cameraController);
        

        activeRunners.Add(newRunner);
        totalSpawnedRunners++;

        return true;
    }

    private void RemoveDestroyedRunners()
    {
        activeRunners.RemoveAll(runner => runner == null);
    }

    private IEnumerator SpawnRunnersRoutine()
    {
        while (true)
        {
            float waitTime = Random.Range(minSpawnTime, maxSpawnTime);
            yield return new WaitForSeconds(waitTime);

            if (stairController == null) continue;
            if (!stairController.IsActive) continue;

            TrySpawnRunnerNPC();
        }
    }

    private void HandleStairCompleted()
    {
        StopAllCoroutines();
        RemoveDestroyedRunners();

        foreach (RunnerNPC runner in activeRunners)
        {
            if (runner != null)
            {
                Destroy(runner.gameObject);
            }
        }
        activeRunners.Clear();
        Debug.Log("Stair completed, all runners destroyed.");
    }
    
}
