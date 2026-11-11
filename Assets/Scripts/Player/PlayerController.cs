using UnityEngine;

public class PlayerController : MonoBehaviour
{
    
    [SerializeField] private PlayerMode currentMode = PlayerMode.Stair;

    [SerializeField] private float puzzleMoveSpeed = 15f; // Ταχύτητα κίνησης στο Puzzle Level
    [SerializeField] private float stairMoveSpeed = 5f; // Ταχύτητα κίνησης στις σκάλες
    [SerializeField] private float laneChangeSpeed = 15f; // Ταχύτητα αλλαγής lane στις σκάλες
    private PlayerInputSystem playerInputSystem;
    private StairController stairController;
    private float targetX; // Η θεση που θελουμε να παει ο παικτης στο x με βαση το lane που βρισκεται

    public PlayerMode CurrentMode => currentMode;

    private void Awake()
    {   
        //currentMode = PlayerMode.Stair;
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
    }

    public void SetStairController(StairController activeStair)
    {
        stairController = activeStair; // Αποθηκεύει το StairController που είναι ενεργό (σε περιπτωση που εχουμε πολλα σετ σκαλων)
    }


    public void EnterStairMode(float startingTargetX)
    {
        currentMode = PlayerMode.Stair;
        targetX = startingTargetX; // Αρχικοποιεί την targetX με την τρέχουσα θέση του παίκτη στο X
        Debug.Log("Player mode changed to: " + currentMode);
    }    

    public void ChangeMode(PlayerMode newMode)
    {
        currentMode = newMode;
        Debug.Log("Player mode changed to: " + currentMode);
    }



    // Ελέγχει το τρέχον mode του παίκτη και καλεί την αντίστοιχη μέθοδο κίνησης
    private void Move()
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

    // Κινηση του παίκτη στο Puzzle Level
    private void HandlePuzzleLevelMovement()
    {
        Vector2 moveInput = playerInputSystem.RoomPlayerInputSystem.Move.ReadValue<Vector2>();
        Vector3 movement = new Vector3(moveInput.x, 0f, moveInput.y);

        transform.Translate(movement * puzzleMoveSpeed * Time.deltaTime);       
    }
    
    // Κινηση του παίκτη στις σκάλες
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
        if (playerInputSystem.StairsPlayerInputSystem.MoveUp.IsPressed())
            transform.Translate(new Vector3(0f, stairMoveSpeed * Time.deltaTime, 0f));
    }

    private void MoveToLeftLadder()
    {   
        if (playerInputSystem.StairsPlayerInputSystem.MoveToLeftLadder.WasPressedThisFrame())
        {
            targetX = stairController.MoveToLeftLane();
        }
    }

    private void MoveToRightLadder()
    {   
        if (playerInputSystem.StairsPlayerInputSystem.MoveToRightLadder.WasPressedThisFrame())
        {
            targetX = stairController.MoveToRightLane();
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

}
