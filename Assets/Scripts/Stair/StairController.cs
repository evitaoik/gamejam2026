using System;
using UnityEngine;

public class StairController : MonoBehaviour
{
    [SerializeField] private StairLane[] lanes; // Λίστα με όλα τα lanes που υπάρχουν στις σκάλες
    [SerializeField] private StairLaneSafety stairLaneSafety; // Αναφορά στο StairLaneSafety για έλεγχο ασφάλειας λωρίδων 
    [SerializeField] private int startingLane = 1; // Προς το παρον by default 1
    [SerializeField] private Transform[] ladderExitPoints; // Σημεία εξόδου από τη σκάλα
    [SerializeField] private Transform ladderEntryPoint; // Σημείο εισόδου στη σκάλα

    
    [SerializeField] private Transform[] hallwayEntryPoints; // Σημείο εισόδου στο Hallway μετά την ολοκλήρωση της σκάλας
    [SerializeField] private Transform firstHallwayCameraAnchor;
    [SerializeField] private CameraController cameraController; // Αναφορά στον CameraController για αλλαγή κάμερας

    [Header("Safety Wall Reference")]
    [SerializeField] private GameObject safetyWall; // Αναφορά στο Wall που εμφανίζεται ωστε ο παικτης να μην περπατησει απο τη σκαλα στο υπερπεραν

    [Header("Texts References")]
    [SerializeField] private TutorialTextController textToFadeInAtBottom; // Αναφορά στο TutorialTextController για το κείμενο της σκάλας
    [SerializeField] private TutorialTextController textToFadeInAtTop; // Αναφορά στο TutorialTextController για το κείμενο που θα εμφανιστεί μετά την έξοδο από τη σκάλα
    [SerializeField] private TutorialTextController textToFadeOut; // Αναφορά στο TutorialTextController για το κείμενο του διαδρόμου
    
  
    
    private PlayerController player;
    private int currentLaneIndex;
    private bool isActive;

    public bool IsActive => isActive;
    public StairLane CurrentLaneObject => lanes[currentLaneIndex];

    public event Action StairCompleted;


    private void Awake()
    {
        if (safetyWall != null)
        {
            safetyWall.SetActive(false); // Απενεργοποιεί το safety wall στην αρχή
        }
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

        if (cameraController != null)
        {
            cameraController.ShowStairCamera();
        } else
        {
            Debug.LogWarning("CameraController is not assigned");
        }

        if (ladderEntryPoint != null)
        {
            player.transform.SetPositionAndRotation(ladderEntryPoint.position, ladderEntryPoint.rotation); // Μετακινεί τον παίκτη στο σημείο εισόδου της σκάλας
        }

        player.SetStairController(this); // Αποθηκεύει το StairController που είναι ενεργό (σε περιπτωση που εχουμε πολλα σετ σκαλων)
        player.EnterStairMode(GetCurrentLaneXPosition());

        player.PlayerLadderIn();
        

        Debug.Log("Player started climbing the stairs on lane " + currentLaneIndex);

        if (textToFadeInAtBottom != null)
        {
            textToFadeInAtBottom.FadeIn();
        }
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
        player.PrepareLadderOut();

        
        player.transform.position = currentExitPoint.position;

        player.ChangeMode(PlayerMode.Transition); // Μεταβαίνει τον παίκτη σε Transition mode πριν την έξοδο από τη σκάλα   

        player.PlayerLadderOut(); // Παίζει το animation εξόδου από τη σκάλα

        if (cameraController != null)
        {
            cameraController.ShowHallwayCamera(firstHallwayCameraAnchor); // Εμφανίζει την κάμερα του διαδρόμου μετά την έξοδο από τη σκάλα
        } else
        {
            Debug.LogWarning("Camera controller is not assigned");
        }

        if (textToFadeInAtTop != null)
        {
            textToFadeInAtTop.FadeIn();
        }

        if (textToFadeOut != null)
        {
            textToFadeOut.FadeOut();
        }
        
       
    }

    public void CompleteStair()
    {
        Debug.LogWarning(
            $"StairController.CompleteStair CALLED | " +
            $"Player position before teleport: {player.transform.position}",
            this);
        if (player == null)
        {
            Debug.LogError("Player is null");
            return;
        }

        Transform hallwayEntryPoint = GetHallwayEntryPoint();
        

        if (hallwayEntryPoint == null)
        {
            Debug.LogError("Hallway entry point is not assigned");
            return;
        }
        
        player.transform.position = hallwayEntryPoint.position;

        Chapter currentChapter = GetComponentInParent<Chapter>();
        if (currentChapter != null)
        {
            currentChapter.PlayerEnterHallwaySection();
        }

        player.EnterHallwayMode(); // Αλλάζει τον παίκτη σε Hallway mode μετά την ολοκλήρωση της σκάλας
        Debug.Log("Player completed the stair");

        Debug.LogWarning(
            $"Player entered Hallway | " +
            $"Position: {player.transform.position}",
            this);
        StairCompleted?.Invoke();

        if (safetyWall != null)
        {
            safetyWall.SetActive(true); // Ενεργοποιεί το safety wall μετά την ολοκλήρωση της σκάλας
        }
        
    }

    public void PlayerHit()
    {
        if (!isActive) return;

        Debug.Log("Object hit player");
        player.WhenPlayerIsHit(); // Καλεί τη μέθοδο του PlayerController για να χειριστεί το χτύπημα από το αντικείμενο

    }

    public bool IsPlayerBlocked(float playerY)
    {
        if (stairLaneSafety == null) return false;
        return stairLaneSafety.IsLaneBlockedByNPC(CurrentLaneObject, playerY);
    }


    public bool TryGetSafeObstacleSpawnLane(out StairLane selectedLane)
    {
        selectedLane = null;

        if (!isActive || player == null) return false;
        if (lanes == null || lanes.Length == 0) return false;
        if (stairLaneSafety == null) return false;

        return stairLaneSafety.TryGetSafeObstacleSpawnLane(lanes, currentLaneIndex, player.transform.position.y, out selectedLane);
        
    }

    public bool TryToMovePlayerToSafeLane(float playerY, out float targetX)
    {
        targetX = GetCurrentLaneXPosition();
        if (!isActive || player == null) return false;
        if (stairLaneSafety == null) return false;

        if (!stairLaneSafety.TryGetSafeLaneNearby(lanes, currentLaneIndex, playerY, out int salectedLaneIndex)) return false;

        currentLaneIndex = salectedLaneIndex;
        targetX = lanes[currentLaneIndex].transform.position.x;
        return true;
        
    }

    public Vector3 GetCurrentPlayerPosition()
    {
        if (player == null) return Vector3.zero;
        return player.transform.position;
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
    private Transform GetHallwayEntryPoint()
    {
        Debug.Log(
            $"LaneIndex={currentLaneIndex} | " +
            $"HallwayPointsLength={hallwayEntryPoints?.Length}");

        if (hallwayEntryPoints == null || currentLaneIndex < 0 || currentLaneIndex >= hallwayEntryPoints.Length)
        {
            Debug.LogError("Invalid hallway entry point");
            return null;
        }

        return hallwayEntryPoints[currentLaneIndex];
    }

    public StairLane GetRandomLane()
    {
        int randomIndex = UnityEngine.Random.Range(0, lanes.Length);
        return lanes[randomIndex];
    }

}
