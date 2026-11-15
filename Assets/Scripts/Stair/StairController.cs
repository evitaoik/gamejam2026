using System;
using UnityEngine;

public class StairController : MonoBehaviour
{
    [SerializeField] private StairLane[] lanes; // Λίστα με όλα τα lanes που υπάρχουν στις σκάλες
    [SerializeField] private int startingLane = 1; // Προς το παρον by default 1
    [SerializeField] private Transform[] ladderExitPoints; // Σημεία εξόδου από τη σκάλα
    [SerializeField] private Transform puzzleEntryPoint; // Σημείο εισόδου στο puzzle
    [SerializeField] private CameraController cameraController; // Αναφορά στον CameraController για αλλαγή κάμερας


    private PlayerController player;
    private int currentLane;
    private bool isActive;

    public int CurrentLane => currentLane;
    public bool IsActive => isActive;

    public event Action StairCompleted;

    private void Update()
    {
        
        if (!isActive || player == null) return;
        Transform currentExitPoint = GetLadderExitPoint();

        if (currentExitPoint == null) return;

        if (player.transform.position.y >= currentExitPoint.position.y)
        {
            ReachTop();
        }
    }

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

        player.PlayerLadderIn();
        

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
        if (!isActive || player == null) return;
        
        Transform currentExitPoint = GetLadderExitPoint();
        if (currentExitPoint == null) return;

        isActive = false; // Απενεργοποιεί τη σκάλα μετά την επίτευξη της κορυφής

        
        player.transform.position = currentExitPoint.position;

        player.ChangeMode(PlayerMode.Transition); // Μεταβαίνει τον παίκτη σε Transition mode πριν την έξοδο από τη σκάλα   

        player.PlayerLadderOut(); // Παίζει το animation εξόδου από τη σκάλα
        
        if (cameraController != null)
        {
            cameraController.ShowPuzzleCamera(); // Εμφανίζει την κάμερα του puzzle
        } else
        {
            Debug.LogWarning("Camera controller is not assigned");
        }
    }

    public void CompleteStair()
    {
        if (player == null)
        {
            Debug.LogError("Player is null");
            return;
        }

        if (puzzleEntryPoint == null)
        {
            Debug.LogError("Puzzle entry point is not assigned");
            return;
        }
        

        player.transform.position = puzzleEntryPoint.position;


        player.ChangeMode(PlayerMode.Puzzle); // Αλλάζει τον παίκτη σε Puzzle mode μετά την ολοκλήρωση της σκάλας
        Debug.Log("Player completed the stair");
        StairCompleted?.Invoke();
        
    }


    // Βοηθητικές μέθοδοι για τη διαχείριση των σημείων εξόδου από τη σκάλα
    private Transform GetLadderExitPoint()
    {
        if (ladderExitPoints == null || currentLane < 0 || currentLane >= ladderExitPoints.Length)
        {
            Debug.LogError("Invalid ladder exit point");
            return null;
        }

        return ladderExitPoints[currentLane];
    }
    public void PlayerHit()
    {
        if (!isActive) return;

        Debug.Log("Object hit player");
        player.WhenPlayerIsHit(); // Καλεί τη μέθοδο του PlayerController για να χειριστεί το χτύπημα από το αντικείμενο

    }
}
