using System;
using UnityEngine;

public class StairController : MonoBehaviour
{
    [SerializeField] private StairLane[] lanes; // Λίστα με όλα τα lanes που υπάρχουν στις σκάλες
    [SerializeField] private int startingLane = 1; // Προς το παρον by default 1
    [SerializeField] private Transform[] ladderExitPoints; // Σημεία εξόδου από τη σκάλα
    [SerializeField] private Transform puzzleEntryPoint; // Σημείο εισόδου στο puzzle
    [SerializeField] private CameraController cameraController; // Αναφορά στον CameraController για αλλαγή κάμερας
    [SerializeField] private float npcBlockDistance = 2f; // Ελάχιστη απόσταση για να θεωρηθεί ότι η λωρίδα είναι μπλοκαρισμένη από NPC

    private PlayerController player;
    private StairNPCSpawner stairNPCSpawner;
    private int currentLane;
    private bool isActive;

    public int CurrentLane => currentLane;
    public bool IsActive => isActive;
    public StairLane[] Lanes => lanes;
    public StairNPCSpawner StairNPCSpawner => stairNPCSpawner;

    public event Action StairCompleted;

    private void Awake()
    {
        stairNPCSpawner = GetComponent<StairNPCSpawner>();
    }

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

    public void PlayerHit()
    {
        if (!isActive) return;

        Debug.Log("Object hit player");
        player.WhenPlayerIsHit(); // Καλεί τη μέθοδο του PlayerController για να χειριστεί το χτύπημα από το αντικείμενο

    }

    public bool IsLaneBlocked(int laneIndex, float playerY)
    {
        HesitantNPC[] npcs = GetActiveNPCs();

        foreach (HesitantNPC npc in npcs)
        {
            if (npc.LaneIndex != laneIndex) continue;

            float distanceToNPC = npc.transform.position.y - playerY;

            Debug.Log("Distance to NPC" + distanceToNPC);

            if (distanceToNPC > 0f && distanceToNPC < npcBlockDistance)
            {
                return true; // Η λωρίδα είναι μπλοκαρισμένη από NPC
            }
        }

        return false; // Η λωρίδα δεν είναι μπλοκαρισμένη
    }

    // Βοηθητικές μέθοδοι
    private Transform GetLadderExitPoint()
    {
        if (ladderExitPoints == null || currentLane < 0 || currentLane >= ladderExitPoints.Length)
        {
            Debug.LogError("Invalid ladder exit point");
            return null;
        }

        return ladderExitPoints[currentLane];
    }

    public HesitantNPC[] GetActiveNPCs()
    {
        if (stairNPCSpawner == null)
        {
            return System.Array.Empty<HesitantNPC>();
        }
        return stairNPCSpawner.ActiveNPCs;
    }
}
