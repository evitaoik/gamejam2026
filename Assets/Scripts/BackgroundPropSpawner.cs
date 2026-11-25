using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Pool;

public class BackgroundPropSpawner : MonoBehaviour
{
    private class FallingProp
    {
        public Transform transform;
        public float fallSpeed;
        public Vector3 rotationAxis;
        public float rotationSpeed;
    }

    [Header("Prop Prefabs")]
    [SerializeField] private GameObject[] propPrefabs;


    [Header("Spawn Area")]
    [SerializeField] private Vector3 spawnAreaSize = new Vector3(30f, 30f, 15f);
    [SerializeField] private float spawnInterval = 2f;
    [SerializeField] private int initialSpawnCount = 15;

    [Header("Falling Prop Settings")]
    [SerializeField] private float minFallSpeed = 1.5f;
    [SerializeField] private float maxFallSpeed = 3.5f;
    [SerializeField] private float minRotationSpeed = 20f;
    [SerializeField] private float maxRotationSpeed = 90f;
    [SerializeField] private float minScaleMultiplier = 0.7f;
    [SerializeField] private float maxScaleMultiplier = 1.5f;

    private readonly List<FallingProp> activeProps = new List<FallingProp>();

    private float spawnTimer;

  
    private void Start()
    {
        for (int i = 0; i < initialSpawnCount; i++)
        {
            SpawnProp(true); // Αρχικό spawn με τυχαίο ύψος 
        }
    }

    private void Update()
    {
        HandleSpawning();
        UpdateActiveProps();
    }   

    private void HandleSpawning()
    {
        // Timer για spawn νεων prop στην οροφη του spawnAreaSize.y
        spawnTimer += Time.deltaTime;
        if (spawnTimer >= spawnInterval)
        {
            spawnTimer = 0f;
            SpawnProp(false); // Κανονικό spawn στο πάνω μέρος του spawnAreaSize.y
        }
    }

    private void UpdateActiveProps()
    {
        float bottomY = transform.position.y - spawnAreaSize.y * 0.5f; // Υπολογίζει το κάτω όριο του spawn area

        for (int i = activeProps.Count - 1; i >= 0; i--)
        {
            FallingProp prop = activeProps[i];
            
            if (prop.transform == null)
            {
                activeProps.RemoveAt(i); // Αφαιρεί το prop από τη λίστα αν έχει ηδη καταστραφεί
                continue;
            }

            prop.transform.Translate(Vector3.down * prop.fallSpeed * Time.deltaTime, Space.World); // Κίνηση του prop προς τα κάτω
            prop.transform.Rotate(prop.rotationAxis, prop.rotationSpeed * Time.deltaTime); // Περιστροφή του prop

            if (prop.transform.position.y < bottomY)
            {
                Destroy(prop.transform.gameObject); // Καταστρέφει το prop αν έχει πέσει κάτω από το spawn area
                activeProps.RemoveAt(i); // Αφαιρεί το prop από τη λίστα
            }
        }
    }  

        
    private void SpawnProp (bool randomHeight)
    {
        if (propPrefabs == null || propPrefabs.Length == 0) 
        {
            Debug.LogWarning("No prop prefabs assigned for spawning.");
            return;
        }

        GameObject chosenPrefab = propPrefabs[Random.Range(0, propPrefabs.Length)]; // Επιλέγει τυχαία ένα prefab από τον πίνακα prefabs

        if (chosenPrefab == null) 
        {
            Debug.LogWarning("Chosen prefab is null. Check the propPrefabs array.");
            return;
        }

        // Επιλέγει τυχαία x,z εντός του spawnAreaSize και y ανάλογα με το randomHeight (true: τυχαία εντός του spawnAreaSize.y, false: στο πάνω μέρος του spawnAreaSize.y)
        float x = transform.position.x + Random.Range(-spawnAreaSize.x * 0.5f, spawnAreaSize.x * 0.5f);
        float z = transform.position.z + Random.Range(-spawnAreaSize.z * 0.5f, spawnAreaSize.z * 0.5f);
        float y = randomHeight ? transform.position.y + Random.Range(-spawnAreaSize.y * 0.5f, spawnAreaSize.y * 0.5f) : transform.position.y + spawnAreaSize.y * 0.5f;
    
        GameObject clone = Instantiate(chosenPrefab, new Vector3(x, y, z), Random.rotation, transform); // Δημιουργεί το αντικείμενο με τυχαία περιστροφή και ως παιδί του BackgroundPropSpawner

        FallingObstacle obstacle = clone.GetComponent<FallingObstacle>();
        if (obstacle != null)
        {
            obstacle.enabled = false; // Απενεργοποιεί το FallingObstacle script για να μην επηρεάζει την κίνηση των prop
            Destroy(obstacle); // Καταστρέφει το FallingObstacle script για να μην επηρεάζει την κίνηση των prop
        }

        foreach (Collider col in clone.GetComponentsInChildren<Collider>())
        {
            Destroy(col); // Καταστρέφει όλα τα colliders για να μην επηρεάζουν την κίνηση των prop
        }

        float scaleMultiplier = Random.Range(minScaleMultiplier, maxScaleMultiplier);
        clone.transform.localScale *= scaleMultiplier; // Τυχαία κλίμακα για ποικιλία

        FallingProp newProp = new FallingProp();

        newProp.transform = clone.transform;
        newProp.fallSpeed = Random.Range(minFallSpeed, maxFallSpeed);
        newProp.rotationAxis = Random.onUnitSphere;
        newProp.rotationSpeed = Random.Range(minRotationSpeed, maxRotationSpeed);
        
        activeProps.Add(newProp);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(transform.position, spawnAreaSize); // Σχεδιάζει ένα κυκλικό πλαίσιο για το spawn area
    }


    
}
