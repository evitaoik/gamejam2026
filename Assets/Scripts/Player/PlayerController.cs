using UnityEngine;
using UnityEngine.UI;
using System;

public class PlayerController : MonoBehaviour
{ 
    [SerializeField] private PlayerMode currentMode = PlayerMode.Transition;
    public PlayerMode CurrentMode => currentMode;
    public event Action<PlayerMode> ModeChanged;

    private enum LaneJumpDirection
    {
        Left,
        Right
    }

    [Header("General Movement Settings")]
    [SerializeField] private PlayerStairMovement stairMovement;
    [SerializeField] private PlayerHallwayMovement hallwayMovement;
    [SerializeField] private PlayerInputReader playerInputReader;

    [Header("Ladder Animation Settings")]
    [SerializeField] private PlayerAnimationController playerAnimationController;
    [SerializeField] private PlayerHealth playerHealth;


    private void OnEnable()
    {
        playerHealth.PlayerDied += RestartStairLevel;
        stairMovement.ClimbCycleStarted += HandleClimbCycleStarted;
        stairMovement.ClimbCycleCompleted += HandleClimbCycleCompleted;
    }

    private void OnDisable()
    {
        playerHealth.PlayerDied -= RestartStairLevel; 
        stairMovement.ClimbCycleStarted -= HandleClimbCycleStarted;
        stairMovement.ClimbCycleCompleted -= HandleClimbCycleCompleted;
    }

    private void Update()
    {
        HandleMovementByMode();
    }


    public void SetStairController(StairController activeStair)
    {
        stairMovement.SetStairController(activeStair);
    }

    public void EnterStairMode(float startingTargetX) 
    {
        SetMode(PlayerMode.Stair);
        stairMovement.EnterStairMode(startingTargetX);
        playerHealth.ResetLives(); // Αρχικοποιεί τις ζωές του παίκτη στις σκάλες
        playerAnimationController.SetAnimationSpeed(stairMovement.ClimbAnimationSpeed);
        
    }    

    public void EnterHallwayMode()
    {
        SetMode(PlayerMode.Hallway);
        stairMovement.StopMovement(); // Σταματά την κίνηση στις σκάλες όταν μπαίνει στο Hallway mode

        if (playerAnimationController != null)
        {
            playerAnimationController.ResetMovementAnimations(); // Επαναφέρει τις καταστάσεις animation του παίκτη
        }

    }

    public void ChangeMode(PlayerMode newMode)
    {
        SetMode(newMode);

        if (playerAnimationController != null)
        {
            playerAnimationController.ResetMovementAnimations(); // Επαναφέρει τις καταστάσεις animation του παίκτη
        }
        
    }

    private void HandleMovementByMode()  // Ελέγχει το τρέχον mode του παίκτη και καλεί την αντίστοιχη μέθοδο κίνησης
    {
        switch (currentMode)
        {
            case PlayerMode.Stair:
                HandleStairMovement();
                break;
            case PlayerMode.Hallway:
                HandleHallwayMovement();
                break;
            case PlayerMode.Puzzle:
                break;
            case PlayerMode.Transition:
                break;
        }
    }

    // ΚΙΝΗΣΗ ΤΟΥ ΠΑΙΚΤΗ ΣΤΟ HALLWAY --
    private void HandleHallwayMovement()
    {   
           
        Vector2 input = playerInputReader.HallwayMovementWalk;
        bool isWalking = input.sqrMagnitude > 0.001f; // Έλεγχος αν ο παίκτης περπατάει
        bool isRunning = isWalking && playerInputReader.HallwayMovementRun; // Έλεγχος αν ο παίκτης τρέχει
        
        hallwayMovement.Move(input, isRunning);

        if (playerAnimationController != null)
        {
            playerAnimationController.SetWalking(isWalking);
            playerAnimationController.SetRunning(isRunning);
        }
    }

    // ΚΙΝΗΣΗ ΤΟΥ ΠΑΙΚΤΗ ΣΤΟ PUZZLE LEVEL --
    private void HandlePuzzleLevelMovement() 
    {
        //puzzleMovement.Move(playerInputReader.PuzzleMovement);

        // To παλιό puzzle movemnt δεν χρησιμοποιείται πλέον
        return; 
    }
  
    // ΚΙΝΗΣΗ ΤΟΥ ΠΑΙΚΤΗ ΣΤΙΣ ΣΚΑΛΕΣ --
    private void HandleStairMovement()
    {
        if (!stairMovement.HasActiveStairController) 
        {
            Debug.LogError("StairController is null");
            return;
        }

        MoveUp();
        MoveToLeftLadder();
        MoveToRightLadder();
        stairMovement.MoveToTargetLane();
    }
    
    private void MoveUp()
    {        
        if (!playerInputReader.MoveUpPressed) return;

        stairMovement.TryStartClimbCycle();
    }

    private void MoveToLeftLadder()
    {   
        if (!playerInputReader.MoveToLeftLadderPressed) return;

        if (stairMovement.TryMoveToLeftLane())
        {
            PlayerLadderJump(LaneJumpDirection.Left);
        }
    }

    private void MoveToRightLadder()
    {   
        if (!playerInputReader.MoveToRightLadderPressed) return;

        if (stairMovement.TryMoveToRightLane())
        {
            PlayerLadderJump(LaneJumpDirection.Right);
        }
    }
    private void HandleClimbCycleStarted()
    {
        if (playerAnimationController == null) return;
        playerAnimationController.SetClimbing(true);
    }

    private void HandleClimbCycleCompleted()
    {
        if (playerAnimationController == null) return;
        
        if (!playerInputReader.MoveUpPressed)
        {
            playerAnimationController.SetClimbing(false);
        }
    }

    // ΜΕΘΟΔΟΙ ΓΙΑ ΤΟ ANIMATION ΤΟΥ ΠΑΙΚΤΗ ΣΤΗ ΣΚΑΛΑ ---
    public void PlayerLadderIn()
    {
        if (playerAnimationController == null)
        {
            Debug.LogError("PlayerAnimationController is null");
            return;
        }

        playerAnimationController.PlayerLadderIn();
    }

    private void PlayerLadderJump(LaneJumpDirection direction)
    {
        if (playerAnimationController == null)
        {
            Debug.LogError("PlayerAnimationController is null");
            return;
        }

        switch (direction)
        {
            case LaneJumpDirection.Left:
                playerAnimationController.PlayerLadderJumpLeft();
                break;
            case LaneJumpDirection.Right:
                playerAnimationController.PlayerLadderJumpRight();
                break;
        }

    }

    public void PlayerLadderOut() 
    {
        if (playerAnimationController == null)
        {
            Debug.LogError("PlayerAnimationController is null");
            return;
        }

        stairMovement.StartLadderOutMovement();
        playerAnimationController.PlayerLadderOut();
    }

    public void PrepareLadderOut()
    {
        stairMovement.StopMovement();
        if (playerAnimationController != null)
        {
            playerAnimationController.SetClimbing(false);
        }
    }

    public void CompleteLadderOut()
    {
        
        stairMovement.StopLadderOutMovement();
        stairMovement.CompleteStair();
        
    }
    // -----


    // ΛΟΓΙΚΗ ΓΙΑ ΟΤΑΝ Ο ΠΑΙΚΤΗΣ ΧΤΥΠΗΘΕΙ ΑΠΟ ΑΝΤΙΚΕΙΜΕΝΟ Η stairNPC---
    public void WhenPlayerIsHit()
    {
        if (!playerHealth.TryTakeHit()) return; // Αν ο παίκτης δεν μπορεί να πάρει χτύπημα, δεν συνεχίζει

        if (playerAnimationController == null)
        {
            Debug.LogError("PlayerAnimationController is null");
            return;
        }

        playerAnimationController.PlayerHit();
    } 

    public void WhenPlayerIsHitByStairNPC()
    {
        if (!playerHealth.TryTakeHit()) return; // Αν ο παίκτης δεν μπορεί να πάρει χτύπημα, δεν συνεχίζει

        if (playerAnimationController == null)
        {
            Debug.LogError("PlayerAnimationController is null");
            return;
        }

        playerAnimationController.PlayerHit();

        bool movedToSafeLane = stairMovement.TryMoveToSafeLaneNearby();

        if (!movedToSafeLane)
        {
            Debug.Log("NPC hit the Player, Button no safe lane available");
        }
    }
    private void RestartStairLevel()
    {

        if (playerAnimationController != null)
        {
            playerAnimationController.SetClimbing(false); // Επαναφέρει τις καταστάσεις animation του παίκτη
        }

        stairMovement.ResetToInitialStairsPosition();
        playerHealth.ResetLives(); // Επαναφέρει τις ζωές του παίκτη
         
        Debug.Log("Ο παίκτης επαναφέρθηκε στην αρχική θέση με " + playerHealth.CurrentLives + " ζωές.");
    }

    private void SetMode(PlayerMode newMode)
    {
        if (currentMode == newMode) return;
        currentMode = newMode;
        ModeChanged?.Invoke(newMode);
        Debug.Log("Player mode changed to: " + newMode);
    }



}
