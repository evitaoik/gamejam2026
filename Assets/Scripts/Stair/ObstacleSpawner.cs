using UnityEngine;
using System.Collections.Generic;

public class ObstacleSpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private FallingObstacle[] obstaclePrefabs;
    [SerializeField] private StairController stairController;

    [Header("Spawn Settings")]
    [SerializeField] private float minSpawnTime = 2f;
    [SerializeField] private float maxSpawnTime = 5f;

    private float timer;

    private readonly List<FallingObstacle> activeObstacles = new();


    private void Start()
    {
        timer = Random.Range(minSpawnTime, maxSpawnTime); // Αρχικοποίηση του timer με τυχαία τιμή μεταξύ minSpawnTime και maxSpawnTime
    }

    private void Update()
    {
        if (stairController != null && !stairController.IsActive)
            return;

        timer -= Time.deltaTime;

        if (timer <= 0f)
        {
            SpawnObstacle(); //  Δημιουργία ενός νέου αντικειμένου FallingObstacle μετα απο τυχαίο χρονικό διάστημα
            timer = Random.Range(minSpawnTime, maxSpawnTime);
        }
    }

    private void SpawnObstacle()
    {
        if (stairController == null)
        {
            Debug.LogWarning("StairController is not assigned.");
            return;
        }

        if (obstaclePrefabs == null || obstaclePrefabs.Length == 0)
        {
            Debug.LogWarning("No obstacle prefabs assigned.");
            return;
        }

        if (!stairController.TryGetSafeObstacleSpawnLane(out StairLane selectedLane))
        {
            Debug.LogWarning("No safe lane available for obstacle spawn.");
            return;
        }


        if (selectedLane == null) // Έλεγχος αν υπάρχει επιλεγμένη σκάλα για να δημιουργηθεί το αντικείμενο
        {
            Debug.LogWarning("The selected lane is null.");
            return;
        }

        Transform spawnPoint = selectedLane.ObstacleSpawnPoint;

        if (spawnPoint == null)
        {
            Debug.LogWarning("The spawn point is null.");
            return;
        }


        int randomPrefabIndex = Random.Range(0, obstaclePrefabs.Length); // Επιλογή τυχαίου prefab FallingObstacle από τον πίνακα obstaclePrefabs για την δημιουργία του αντικειμένου
        FallingObstacle selectedPrefab = obstaclePrefabs[randomPrefabIndex];

        if (selectedPrefab == null)
        {
            Debug.LogWarning("Selected obstacle prefab is null.");
            return;
        }

        FallingObstacle newObstacle = Instantiate(selectedPrefab, spawnPoint.position, spawnPoint.rotation); // Δημιουργία του αντικειμένου FallingObstacle στο τυχαίο σημείο spawn

        newObstacle.Initialize(stairController, selectedLane); // Αναφορά στον StairController και την σκάλα που δημιούργησε το αντικείμενο ωστε να μπορει να καλεσει την μεθοδο PlayerHit() οταν χτυπησει τον παικτη
        activeObstacles.Add(newObstacle); // Προσθήκη του νέου αντικειμένου στη λίστα των ενεργών αντικειμένων
    }

    public bool IsLaneDangerous(StairLane lane, float playerY, float dangerDistance)
    {
        if (lane == null) return false;

        RemoveInactiveObstacles();

        foreach (FallingObstacle obstacle in activeObstacles)
        {
            if (obstacle.StairLaneAssigned != lane) continue;
            if (obstacle.IsDangerousForPlayer(playerY, dangerDistance)) return true;
        }

        return false;
    }

    private void RemoveInactiveObstacles()
    {
        activeObstacles.RemoveAll(obstacle => obstacle == null); // Αφαιρεί όλα τα αντικείμενα που έχουν καταστραφεί από τη λίστα των ενεργών αντικειμένων
    }
}
