using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public PlayerInputSystem playerInputSystem;
    private StairController stairController;
    public PlayerMode currentMode;
    public Vector2 movementSpeed = new Vector2(15f, 5f);
    private float targetX; // Η θεση που θελουμε να παει ο παικτης στο x με βαση το lane που βρισκεται


    private void Awake()
    {   
        //currentMode = PlayerMode.Stair;
        playerInputSystem = new PlayerInputSystem();
    }

    public void SetStairController(StairController activeStair)
    {
        stairController = activeStair; // Αποθηκεύει το StairController που είναι ενεργό (σε περιπτωση που εχουμε πολλα σετ σκαλων)
    }

    private void OnEnable()
    {
        playerInputSystem.Enable(); // Ενεργοποιεί το δικό μας action map για την κίνηση
    }

    private void OnDisable()
    {
        playerInputSystem.Disable(); // Απενεργοποιεί το δικό μας action map για την κίνηση
    }

    public void ChangeMode(PlayerMode newMode)
    {
        currentMode = newMode;

        if (currentMode == PlayerMode.Stair)
            targetX = transform.position.x; // Αρχικοποιεί την targetX με την τρέχουσα θέση του παίκτη στο X
    }    

    private void Update()
    {
        Move();
    }

    // Ελέγχει το τρέχον mode του παίκτη και καλεί την αντίστοιχη μέθοδο κίνησης
    public void Move()
    {
        switch (currentMode)
        {
            case PlayerMode.Stair:
                HandleStairMovement();
                break;
            case PlayerMode.Transition:
            case PlayerMode.Puzzle:
                HandlePuzzleLevelMovement();
                break;
        }
    }

    // Κινηση του παίκτη στο Puzzle Level
    private void HandlePuzzleLevelMovement()
    {
        Vector2 moveInput = playerInputSystem.RoomPlayerInputSystem.Move.ReadValue<Vector2>();
        Vector3 movement = new Vector3(moveInput.x, 0f, moveInput.y);

        transform.Translate(movement * movementSpeed.x * Time.deltaTime);       
    }
    
    // Κινηση του παίκτη στις σκάλες
    private void HandleStairMovement()
    {
        MoveUp();
        MoveToLeftLadder();
        MoveToRightLadder();
        ChangeLane();
    }

    private void MoveUp()
    {
        if (playerInputSystem.StairsPlayerInputSystem.MoveUp.IsPressed())
            transform.Translate(new Vector3(0f, movementSpeed.y * Time.deltaTime, 0f));
    }

    private void MoveToLeftLadder()
    {   
        if (playerInputSystem.StairsPlayerInputSystem.MoveToLeftLadder.WasPressedThisFrame())
        {
            targetX = stairController.CanMoveLeft();
        }
    }

    private void MoveToRightLadder()
    {   
        if (playerInputSystem.StairsPlayerInputSystem.MoveToRightLadder.WasPressedThisFrame())
        {
            targetX = stairController.CanMoveRight();
        }
    }

    public void ChangeLane()
    {
        Vector3 targetPosition = new Vector3(targetX, transform.position.y, transform.position.z);
        transform.position = Vector3.Lerp(transform.position, targetPosition, movementSpeed.x * Time.deltaTime);
    }

    // -----

    public void Interact()
    {
        // implement interaction logic here
    }

}
