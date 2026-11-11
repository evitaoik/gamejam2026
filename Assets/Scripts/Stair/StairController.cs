using System;
using UnityEngine;

public class StairController : MonoBehaviour
{
    [SerializeField] private StairLane[] lanes; // Λίστα με όλα τα lanes που υπάρχουν στις σκάλες
    [SerializeField] private int startingLane = 1; // Προς το παρον by default 1

    private PlayerController player;
    private int currentLane;
    private bool isActive;

    public int CurrentLane => currentLane;
    public bool IsActive => isActive;

    public event Action StairCompleted;

    public void StartStair(PlayerController playerController)
    {
        if (playerController == null)
        {
            Debug.LogError("PlayerController is null");
            return;
        }

        if (lanes == null || lanes.Length == 0)
        {
            Debug.LogError("No lanes available");
            return;
        }

        player = playerController;
        currentLane = Mathf.Clamp(startingLane, 0, lanes.Length - 1);
        isActive = true;

        player.SetStairController(this); // Αποθηκεύει το StairController που είναι ενεργό (σε περιπτωση που εχουμε πολλα σετ σκαλων)
        player.EnterStairMode(GetCurrentLane());

        Debug.Log("Player started climbing the stairs on lane " + currentLane);
    }

    private void Awake()
    {
        //player = FindAnyObjectByType<PlayerController>();
        //lanes = GetComponentsInChildren<StairLane>(); // Παίρνει όλα τα lanes που είναι παιδιά του StairController
    }

    // Ελεγχος οτι υπαρχουν lanes δεξια-αριστερα για να μπορει ο παικτης να κινηθει και επιστρεφει την θεση x του lane που θα κινηθει ο παικτης
    // Δεν είναι έλεγχος, αλλάζει το currentLane
    public float MoveToLeftLane()
    {
        if (!isActive)
        {
            return GetCurrentLane();
        }
        if (currentLane > 0)
        {
            currentLane--;
        }
        
        return GetCurrentLane();
    }

    public float MoveToRightLane()
    {
        if (!isActive)
        {
            return GetCurrentLane();
        }
        if (currentLane < lanes.Length - 1)
        {
            currentLane++;
        }
        
        return GetCurrentLane();
    }

    private float GetCurrentLane()
    {
        if (player == null)
        {
            Debug.LogError("Player is null");
            return 0f; // Επιστρέφει 0 αν ο παίκτης είναι null
        }

        if (lanes == null || lanes.Length == 0)
        {
            Debug.LogError("No lanes available");
            return player.transform.position.x; // Επιστρέφει την τρέχουσα θέση του παίκτη αν δεν υπάρχουν lanes
        }
        
        // Έλεγχος ότι το currentLane είναι εντός των ορίων του πίνακα lanes
        currentLane = Mathf.Clamp(currentLane, 0, lanes.Length - 1);

        StairLane newLane = lanes[currentLane];
        // Έλεγχος ότι το currentLane είναι έγκυρο
        if (newLane == null)
        {
            Debug.LogError("Current lane is null");
            return player.transform.position.x; // Επιστρέφει την τρέχουσα θέση του παίκτη αν το lane είναι null
        }

        return newLane.transform.position.x; // Επιστρέφει την θέση x του τρέχοντος lane
    }


    public void ReachTop()
    {
        if (!isActive) return;  

        isActive = false;
        if (player != null)
        {
            player.ChangeMode(PlayerMode.Puzzle); // Or Puzzle mode?
        }

        StairCompleted?.Invoke();
    }

    public void PlayerHit()
    {
        if (!isActive) return;

        Debug.Log("Object hit player");

    }
}
