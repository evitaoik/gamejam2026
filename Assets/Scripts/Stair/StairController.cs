using System;
using UnityEngine;

public class StairController : MonoBehaviour
{
    [SerializeField] private StairLane[] lanes; // Λίστα με όλα τα lanes που υπάρχουν στις σκάλες
    [SerializeField] private int startingLane = 1; // Προς το παρον by default 1
    [SerializeField] private Transform[] ladderExitPoints; // Σημεία εξόδου από τη σκάλα
    [SerializeField] private Transform ladderEntryPoint; // Σημείο εισόδου στη σκάλα
    [SerializeField] private Transform hallwayEntryPoint; // Σημείο εισόδου στο Hallway μετά την ολοκλήρωση της σκάλας
    [SerializeField] private CameraController cameraController; // Αναφορά στον CameraController για αλλαγή κάμερας
    [SerializeField] private float npcBlockDistance = 2f; // Ελάχιστη απόσταση για να θεωρηθεί ότι η λωρίδα είναι μπλοκαρισμένη από NPC
    private PlayerController player;
    private StairNPCSpawner stairNPCSpawner;
    private int currentLaneIndex;
    private bool isActive;

    public bool IsActive => isActive;
    public StairLane CurrentLaneObject => lanes[currentLaneIndex];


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
        currentLaneIndex = Mathf.Clamp(startingLane, 0, lanes.Length - 1);
        isActive = true;

        if (ladderEntryPoint != null)
        {
            player.transform.position = ladderEntryPoint.position; // Μετακινεί τον παίκτη στο σημείο εισόδου της σκάλας
        }

        player.SetStairController(this); // Αποθηκεύει το StairController που είναι ενεργό (σε περιπτωση που εχουμε πολλα σετ σκαλων)
        player.EnterStairMode(GetCurrentLaneXPosition());

        player.PlayerLadderIn();
        

        Debug.Log("Player started climbing the stairs on lane " + currentLaneIndex);
    }


    // Ελεγχος οτι υπαρχουν lanes δεξια-αριστερα για να μπορει ο παικτης να κινηθει και επιστρεφει την θεση x του lane που θα κινηθει ο παικτης
    // Δεν είναι έλεγχος, αλλάζει το currentLane
    public float MoveToLeftLane()
    {
        if (!isActive)
        {
        return GetCurrentLaneXPosition();
        }
        if (currentLaneIndex > 0)
        {
            currentLaneIndex--;
        }
        
        return GetCurrentLaneXPosition();
    }

    public float MoveToRightLane()
    {
        if (!isActive)
        {
            return GetCurrentLaneXPosition();
        }
        if (currentLaneIndex < lanes.Length - 1)
        {
            currentLaneIndex++;
        }
        
        return GetCurrentLaneXPosition();
    }

    private float GetCurrentLaneXPosition()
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
        currentLaneIndex = Mathf.Clamp(currentLaneIndex, 0, lanes.Length - 1);

        StairLane currentLane = CurrentLaneObject;
        // Έλεγχος ότι το currentLane είναι έγκυρο
        if (currentLane == null)
        {
            Debug.LogError("Current lane is null");
            return player.transform.position.x; // Επιστρέφει την τρέχουσα θέση του παίκτη αν το lane είναι null
        }

        return currentLane.transform.position.x; // Επιστρέφει την θέση x του τρέχοντος lane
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

        if (hallwayEntryPoint == null)
        {
            Debug.LogError("Hallway entry point is not assigned");
            return;
        }
        

        player.transform.position = hallwayEntryPoint.position;


        player.ChangeMode(PlayerMode.Hallway); // Αλλάζει τον παίκτη σε Hallway mode μετά την ολοκλήρωση της σκάλας
        Debug.Log("Player completed the stair");
        StairCompleted?.Invoke();
        
    }

    public void PlayerHit()
    {
        if (!isActive) return;

        Debug.Log("Object hit player");
        player.WhenPlayerIsHit(); // Καλεί τη μέθοδο του PlayerController για να χειριστεί το χτύπημα από το αντικείμενο

    }

    private bool IsLaneBlocked(StairLane lane, float playerY)
    {
        StairNPC[] npcs = GetActiveNPCs();

        foreach (StairNPC npc in npcs)
        {
            if (npc.AssignedLane != lane) continue;

            if (npc.BlocksPlayer(playerY, npcBlockDistance))
            {
                return true; // Η λωρίδα είναι μπλοκαρισμένη από NPC
            }
        }

        return false; // Η λωρίδα δεν είναι μπλοκαρισμένη
    }

    public bool IsPlayerBlocked(float playerY)
    {
        return IsLaneBlocked(CurrentLaneObject, playerY);
    }

    // Βοηθητικές μέθοδοι
    private Transform GetLadderExitPoint()
    {
        if (ladderExitPoints == null || currentLaneIndex < 0 || currentLaneIndex >= ladderExitPoints.Length)
        {
            Debug.LogError("Invalid ladder exit point");
            return null;
        }

        return ladderExitPoints[currentLaneIndex];
    }

    private StairNPC[] GetActiveNPCs()
    {
        if (stairNPCSpawner == null)
        {
            return System.Array.Empty<StairNPC>();
        }
        return stairNPCSpawner.ActiveNPCs;
    }

    public StairLane GetRandomLane()
    {
        int randomIndex = UnityEngine.Random.Range(0, lanes.Length);
        return lanes[randomIndex];
    }
}
