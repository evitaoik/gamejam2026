using System.Collections;
using UnityEngine;

public class PlayerController : MonoBehaviour
{ 
    [SerializeField] private PlayerMode currentMode = PlayerMode.Stair;
    private PlayerInputSystem playerInputSystem;
    private StairController stairController;
    public PlayerMode CurrentMode => currentMode;


    [Header("General Movement Settings")]
    [SerializeField] private float puzzleMoveSpeed = 15f; // Ταχύτητα κίνησης στο Puzzle Level
    [SerializeField] private float stairMoveSpeed = 5f; // Ταχύτητα κίνησης στις σκάλες
    [SerializeField] private float laneChangeSpeed = 15f; // Ταχύτητα αλλαγής lane στις σκάλες
    private float targetX; // Η θεση που θελουμε να παει ο παικτης στο x με βαση το lane που βρισκεται


    [Header("Ladder Animation Settings")]
    [SerializeField] private PlayerAnimationController playerAnimationController;
    [SerializeField] float ladderOutMoveSpeed = 1f;
    [SerializeField] float ladderOutForwardSpeed = 1f;
    [SerializeField] private float jumpAnimationDuration = 0.5f; // Διάρκεια του animation του jump στις σκάλες
    private bool isJumping; // Flag για να ελέγχει αν ο παίκτης είναι σε jump animation
    private bool isPlayLadderOut;
    
    [Header("Climb Cycle Settings")]
    [SerializeField] private float climbCycleDuration = 1.333f; // Διάρκεια ενός κύκλου αναρρίχησης στις σκάλες
    [SerializeField] private float climbDistancePerCycle = 0.812f; // Απόσταση που διανύει ο παίκτης ανά κύκλο αναρρίχησης στις σκάλες
    private bool isClimbingCycle; // Flag για να ελέγχει αν ο παίκτης είναι σε κύκλο αναρρίχησης στις σκάλες
    [SerializeField] private float climbAnimationSpeed = 1f; // Ταχύτητα του κύκλου αναρρίχησης στις σκάλες
    

    [Header("Player Lives Settings")]
    [SerializeField] private int maxLives = 3;
    private int currentLives;
    private Vector3 initialStairsPosition; // Αρχική θέση του παίκτη για επαναφορά μετά από χτύπημα


    [Header("When Player is Hit Settings")]
    [SerializeField] private Renderer[] playerRenderers;
    [SerializeField] private int numberOfFlashes = 5;
    [SerializeField] private float flashDuration = 0.5f;
    [SerializeField] private float slowMoveSpeed = 2f; // Ταχύτητα κίνησης όταν ο παίκτης είναι χτυπημένος
    private bool isFlashing;


    private void Awake()
    {   
        playerInputSystem = new PlayerInputSystem();
    }
    private void OnEnable()
    {
        playerInputSystem.Enable(); // Ενεργοποιεί το δικό μας action map για την κίνηση
    }

    private void OnDisable()
    {
        playerInputSystem.Disable(); // Απενεργοποιεί το δικό μας action map για την κίνηση
    }

    private void Update()
    {
        Move();

        if (isPlayLadderOut) // Αν ο παικτης ειναι στο animation του ladder out, τοτε τον μετακιναμε προς τα πανω και μπροστα
        {
            MoveDuringLadderOut();
        }
    }

    public void SetStairController(StairController activeStair)
    {
        stairController = activeStair; // Αποθηκεύει το StairController που είναι ενεργό (σε περιπτωση που εχουμε πολλα σετ σκαλων)
    }


    public void EnterStairMode(float startingTargetX) 
    {
        currentMode = PlayerMode.Stair;
        targetX = startingTargetX; // Αρχικοποιεί την targetX με την τρέχουσα θέση του παίκτη στο X

        initialStairsPosition = transform.position; // Αποθηκεύει την αρχική θέση του παίκτη στις σκάλες για επαναφορά μετά από χτύπημα
        currentLives = maxLives; // Αρχικοποιεί τις ζωές του παίκτη στις σκάλες
        playerAnimationController.SetAnimationSpeed(climbAnimationSpeed);
        
        Debug.Log("Player mode changed to: " + currentMode);
    }    

    public void ChangeMode(PlayerMode newMode)
    {
        currentMode = newMode;
        Debug.Log("Player mode changed to: " + currentMode);
    }

    private void Move()  // Ελέγχει το τρέχον mode του παίκτη και καλεί την αντίστοιχη μέθοδο κίνησης
    {
        switch (currentMode)
        {
            case PlayerMode.Stair:
                HandleStairMovement();
                break;
            case PlayerMode.Puzzle:
                HandlePuzzleLevelMovement();
                break;
            case PlayerMode.Transition:
                break;
        }
    }

    // ΚΙΝΗΣΗ ΤΟΥ ΠΑΙΚΤΗ ΣΤΟ PUZZLE LEVEL --
    private void HandlePuzzleLevelMovement() 
    {
        Vector2 moveInput = playerInputSystem.RoomPlayerInputSystem.Move.ReadValue<Vector2>();
        Vector3 movement = new Vector3(moveInput.x, 0f, moveInput.y);

        transform.Translate(movement * puzzleMoveSpeed * Time.deltaTime);       
    }
    // ------
    
    // ΚΙΝΗΣΗ ΤΟΥ ΠΑΙΚΤΗ ΣΤΙΣ ΣΚΑΛΕΣ --
    private void HandleStairMovement()
    {
        if (stairController == null) 
        {
            Debug.LogError("StairController is null");
            return;
        }

        MoveUp();
        MoveToLeftLadder();
        MoveToRightLadder();
        ChangeLane();
    }
    
    private void MoveUp()
    {
        if (isJumping) return; // Αν ο παικτης ειναι σε jump animation, δεν τον μετακιναμε προς τα πανω
        
        bool moveUpPressed = playerInputSystem.StairsPlayerInputSystem.MoveUp.IsPressed(); 

        if (playerAnimationController != null)
        {
            playerAnimationController.SetClimbing(moveUpPressed);
        }

        if (!moveUpPressed) return;

        if (stairController.IsPlayerBlocked(transform.position.y)) return;

        float currentSpeed = stairMoveSpeed;

        if (isFlashing) // Αν ο παικτης ειναι χτυπημενος, μειωνουμε την ταχυτητα του
        {
            currentSpeed = slowMoveSpeed;
        }
        
        //transform.Translate(new Vector3(0f, currentSpeed * Time.deltaTime, 0f));
        if (!isClimbingCycle)
        {
            
            StartCoroutine(ClimbCycleCoroutine());
        }
    }

    private IEnumerator ClimbCycleCoroutine()
    {
        isClimbingCycle = true;

        float startY = transform.position.y;
        float targetY = startY + climbDistancePerCycle;

        float elapsedTime = 0f;

        float adjustedDuration = climbCycleDuration / climbAnimationSpeed;

        while (elapsedTime < adjustedDuration)
        {
            elapsedTime += Time.deltaTime;

            float t = elapsedTime / adjustedDuration;

            Vector3 pos = transform.position;
            pos.y = Mathf.Lerp(startY, targetY, t);
            transform.position = pos;
            yield return null;
        }
        isClimbingCycle = false;
    }

    private void MoveToLeftLadder()
    {   
        if (isJumping) return;

        if (!Mathf.Approximately(transform.position.x, targetX)) return; // Μπλοκαρει την αλλαγη lane οσο ο παικτης ειναι στον αερα μεταξυ των lanes

        bool moveToLeftPressed = playerInputSystem.StairsPlayerInputSystem.MoveToLeftLadder.WasPressedThisFrame();

        if (!moveToLeftPressed) return;

        float previousTargetX = targetX;
        targetX = stairController.MoveToLeftLane();

        if (!Mathf.Approximately(previousTargetX, targetX)) // Παίζει το ανιμεσιον μόνο όταν αλλάζει η λωρίδα όντως
        {
            PlayerLadderJumpLeft();
        }
    }

    private void MoveToRightLadder()
    {   
        if (isJumping) return;

        if (!Mathf.Approximately(transform.position.x, targetX)) return; // Μπλοκαρει την αλλαγη lane οσο ο παικτης ειναι στον αερα μεταξυ των lanes
        
        bool moveToRightPressed = playerInputSystem.StairsPlayerInputSystem.MoveToRightLadder.WasPressedThisFrame();

        if (!moveToRightPressed) return;

        float previousTargetX = targetX;
        targetX = stairController.MoveToRightLane();

        if (!Mathf.Approximately(previousTargetX, targetX)) // Παίζει το ανιμεσιον μόνο όταν αλλάζει η λωρίδα όντως
        {
            PlayerLadderJumpRight();
        }
    }


    public void ChangeLane()
    {
        Vector3 targetPosition = new Vector3(targetX, transform.position.y, transform.position.z);
        transform.position = Vector3.MoveTowards(transform.position, targetPosition, laneChangeSpeed * Time.deltaTime);
    }
    // -----

    public void Interact()
    {
        // implement interaction logic here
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

    public void PlayerLadderJumpRight()
    {
        if (playerAnimationController == null)
        {
            Debug.LogError("PlayerAnimationController is null");
            return;
        }

        playerAnimationController.PlayerLadderJumpRight();

        StartCoroutine(JumpAnimationCoroutine()); // Ξεκινάει την Coroutine για να μπλοκάρει την αλλαγή lane όσο διαρκεί το animation
    }

    public void PlayerLadderJumpLeft()
    {
        if (playerAnimationController == null)
        {
            Debug.LogError("PlayerAnimationController is null");
            return;
        }

        playerAnimationController.PlayerLadderJumpLeft();

        StartCoroutine(JumpAnimationCoroutine()); // Ξεκινάει την Coroutine για να μπλοκάρει την αλλαγή lane όσο διαρκεί το animation
    }

    private IEnumerator JumpAnimationCoroutine()
    {
        isJumping = true;
        yield return new WaitForSeconds(jumpAnimationDuration);
        isJumping = false;
    }

    public void PlayerLadderOut() 
    {
        if (playerAnimationController == null)
        {
            Debug.LogError("PlayerAnimationController is null");
            return;
        }

        isPlayLadderOut = true;
        playerAnimationController.PlayerLadderOut();
    }

    public void MoveDuringLadderOut()
    {
        Vector3 movement = Vector3.up * ladderOutMoveSpeed + Vector3.forward * ladderOutForwardSpeed;
        transform.position += movement * Time.deltaTime;
    }

    public void CompleteLadderOut()
    {
        isPlayLadderOut = false;
        
        if (stairController == null)
        {
            Debug.LogError("StairController is null");
            return;
        }

        stairController.CompleteStair();
        Debug.Log("Player completed ladder out");
    }
    // -----


    // ΛΟΓΙΚΗ ΓΙΑ ΟΤΑΝ Ο ΠΑΙΚΤΗΣ ΧΤΥΠΗΘΕΙ ΑΠΟ ΑΝΤΙΚΕΙΜΕΝΟ ---
    public void WhenPlayerIsHit()
    {
        if (isFlashing)
            return; // Αν η Coroutine είναι ήδη σε εξέλιξη, δεν ξεκινάει ξανά

        if (playerAnimationController == null)
        {
           Debug.LogError("PlayerAnimationController is null");
           return;
        }

        playerAnimationController.PlayerHit(); // Παίζει το animation του χτυπήματος
        
        currentLives--;
        Debug.Log("Χτύπημα! Απομένουν " + currentLives + " ζωές.");

        StartCoroutine(FlashPlayerCo());

        if (currentLives <= 0)
        {
            RestartStairLevel();
            Debug.Log("Ο παίκτης έχασε όλες τις ζωές του. Επαναφορά του επιπέδου.");
        }
        
        
    }

    private IEnumerator FlashPlayerCo()
    {
        isFlashing = true;

        for (int i = 0; i < numberOfFlashes; i++)
        {
            foreach (Renderer renderer in playerRenderers)
            {
                renderer.enabled = false; // Κάνει τον παίκτη αόρατο
            }
            yield return new WaitForSeconds(flashDuration);

            foreach (Renderer renderer in playerRenderers)
            {
                renderer.enabled = true; // Κάνει τον παίκτη ορατό
            }
            yield return new WaitForSeconds(flashDuration);
        }

        foreach (Renderer renderer in playerRenderers)
        {
            renderer.enabled = true; // Βεβαιώνεται ότι ο παίκτης είναι ορατός στο τέλος
        }

        isFlashing = false;
    }

    private void RestartStairLevel()
    {
        Vector3 resetPosition = new Vector3(targetX, initialStairsPosition.y, initialStairsPosition.z); // Επαναφέρει τον παίκτη στην αρχική θέση του στις σκάλες

        CharacterController characterController = GetComponent<CharacterController>(); // Παίρνει το CharacterController του παίκτη για να απενεργοποιηθεί προσωρινά κατά την επαναφορά της θέσης

        if (characterController != null)
        {
            characterController.enabled = false; 
        }

        transform.position = resetPosition; 

        if (characterController != null)
        {
            characterController.enabled = true; 
        }

        currentLives = maxLives; // Επαναφέρει τις ζωές του παίκτη
        
        
        Debug.Log("Ο παίκτης επαναφέρθηκε στην αρχική θέση με πλήρεις ζωές.");
    }
    // -----

}
