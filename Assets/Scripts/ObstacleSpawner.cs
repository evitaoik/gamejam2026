using UnityEngine;

public class ObstacleSpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private FallingObstacle[] obstaclePrefabs;
    [SerializeField] private StairController stairController;
    [SerializeField] private Transform[] spawnPoints;


    [Header("Spawn Settings")]
    [SerializeField] private float minSpawnTime = 2f;
    [SerializeField] private float maxSpawnTime = 5f;

    private float timer;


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
        if (spawnPoints.Length == 0 || obstaclePrefabs.Length == 0) // Έλεγχος αν υπάρχουν σημεία spawn και prefabs FallingObstacle για να δημιουργηθούν
        {
            Debug.LogWarning("No spawn points or obstacle prefab assigned.");
            return;
        }

        int randomPointIndex = Random.Range(0, spawnPoints.Length); // Επιλογή τυχαίου σημείου spawn από τον πίνακα spawnPoints για την επιλογη της σκαλας που θα εμφανιστεί το αντικείμενο
        Transform randomSpawnPoint = spawnPoints[randomPointIndex]; 

        int randomPrefabIndex = Random.Range(0, obstaclePrefabs.Length); // Επιλογή τυχαίου prefab FallingObstacle από τον πίνακα obstaclePrefabs για την δημιουργία του αντικειμένου
        FallingObstacle selectedPrefab = obstaclePrefabs[randomPrefabIndex];

        FallingObstacle newObstacle = Instantiate(selectedPrefab, randomSpawnPoint.position, randomSpawnPoint.rotation); // Δημιουργία του αντικειμένου FallingObstacle στο τυχαίο σημείο spawn

        newObstacle.SetStairController(stairController); // Αναφορά στον StairController που δημιούργησε το αντικείμενο ωστε να μπορει να καλεσει την μεθοδο PlayerHit() οταν χτυπησει τον παικτη
    }
}
