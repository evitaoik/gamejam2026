using UnityEngine;

public class FallingObstacle : MonoBehaviour
{
    [Header("Falling Obstacle Settings")]
    [SerializeField] private float minFallSpeed = 2f;
    [SerializeField] private float maxFallSpeed = 5f;
    [SerializeField] private float obstacleLifetime = 15f;
    [SerializeField] private float minRotationSpeed = 50f;
    [SerializeField] private float maxRotationSpeed = 180f;
    private float currentFallSpeed;
    private float currentRotationSpeed;
    private Vector3 rotationAxis;
    private StairController myStairController;
    private StairLane stairLaneAssigned;

    public StairLane StairLaneAssigned => stairLaneAssigned;


    public void Initialize(StairController stair, StairLane lane)
    {
        if (stair == null || lane == null)
        {
            Debug.LogError("FallingObstacle initialization failed: StairController or StairLane is null");
            return;
        }
        myStairController = stair;
        stairLaneAssigned = lane;

        Destroy(gameObject, obstacleLifetime); // Καταστρέφει το αντικείμενο μετά από obstacleLifetime δευτερόλεπτα σε περιπτωση που δεν χτυπήσει τον παίκτη
    }

    private void Start()
    {
        rotationAxis = Random.onUnitSphere; // Επιλέγει έναν τυχαίο άξονα περιστροφής
        currentRotationSpeed = Random.Range(minRotationSpeed, maxRotationSpeed); // Επιλέγει μια τυχαία ταχύτητα περιστροφής
        currentFallSpeed = Random.Range(minFallSpeed, maxFallSpeed); // Επιλέγει μια τυχαία ταχύτητα πτώσης 
    }

    
    private void Update()
    {
        transform.Translate(Vector3.down * currentFallSpeed * Time.deltaTime, Space.World); // Κίνηση του αντικειμένου προς τα κάτω
        transform.Rotate(rotationAxis, currentRotationSpeed * Time.deltaTime); // Περιστροφή του αντικειμένου
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (myStairController != null)
            {
                myStairController.PlayerHit();
            }

            Debug.Log("The object has hit the player!");
            Destroy(gameObject); // Καταστρέφει το αντικείμενο όταν χτυπήσει τον παίκτη
        }
    }  

    public bool IsDangerousForPlayer(float playerY, float dangerDistance)
    {
        float verticalDistance = transform.position.y - playerY;

        return verticalDistance > 0f && verticalDistance <= dangerDistance;
    }  
}
