using UnityEngine;

public class FallingObstacle : MonoBehaviour
{
    [Header("Falling Obstacle Settings")]
    [SerializeField] private float fallSpeed = 5f;
    [SerializeField] private float obstacleLifetime = 15f;
    private StairController myStairController;


    public void SetStairController(StairController stair)
    {
        myStairController = stair; // Αναφορά στον StairController που δημιούργησε το αντικείμενο ωστε να μπορει να καλεσει την μεθοδο PlayerHit() οταν χτυπησει τον παικτη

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
}
