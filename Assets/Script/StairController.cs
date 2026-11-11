using UnityEngine;

public class StairController : MonoBehaviour
{
    private PlayerController player;
    [SerializeField] private StairLane[] lanes; // Λίστα με όλα τα lanes που υπάρχουν στις σκάλες
    public int currentLane =1; // Προς το παρον by default 1


    private void Awake()
    {
        player = FindAnyObjectByType<PlayerController>();
        lanes = GetComponentsInChildren<StairLane>(); // Παίρνει όλα τα lanes που είναι παιδιά του StairController
    }

    // Ελεγχος οτι υπαρχουν lanes δεξια-αριστερα για να μπορει ο παικτης να κινηθει και επιστρεφει την θεση x του lane που θα κινηθει ο παικτης
    public float CanMoveLeft()
    {
        if (currentLane > 0)
            currentLane--;
        
        return lanes[currentLane].transform.position.x;
    }

    public float CanMoveRight()
    {
        if (currentLane < lanes.Length - 1)
            currentLane++;
        
        return lanes[currentLane].transform.position.x;
    }

    // ------

    public void StartStair()
    {
        player.SetStairController(this); // Αποθηκεύει το StairController που είναι ενεργό (σε περιπτωση που εχουμε πολλα σετ σκαλων)
        player.ChangeMode(PlayerMode.Stair);

        // implement any additional logic needed when the player starts climbing the stairs
    }

    public void ReachTop()
    {
        player.ChangeMode(PlayerMode.Transition); // Or Puzzle mode?

        // implement any additional logic needed when the player reaches the top of the stairs
    }

    public void PlayerHit()
    {
        // Handle player hit logic here
    }
}
