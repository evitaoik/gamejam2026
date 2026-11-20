using UnityEngine;

public class FallingObstacle : MonoBehaviour
{
    [Header("Falling Obstacle Settings")]
    [SerializeField] private float fallSpeed = 5f;
    [SerializeField] private float obstacleLifetime = 15f;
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

    
    private void Update()
    {
        transform.Translate(Vector3.down * fallSpeed * Time.deltaTime); // Κίνηση του αντικειμένου προς τα κάτω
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
