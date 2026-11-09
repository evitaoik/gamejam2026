using UnityEngine;

public class PlayerController : MonoBehaviour
{
   
    public PlayerMode currentMode;
    public Vector2 movementSpeed = new Vector2(15f, 5f);
    public PlayerInputSystem playerInputSystem;


    private void Awake()
    {   
        //currentMode = PlayerMode.Stair;
        playerInputSystem = new PlayerInputSystem();
    }

    private void OnEnable()
    {
        playerInputSystem.Enable(); // Enable the action map for stairs movement
    }

    private void OnDisable()
    {
        playerInputSystem.Disable(); // Disable the action map for stairs movement
    }

    public void ChangeMode(PlayerMode newMode)
    {
        currentMode = newMode;
    }    

    private void Update()
    {
        Move();
    }

    public void Move()
    {
        switch (currentMode)
        {
            case PlayerMode.Stair:
                break;
            case PlayerMode.Transition:
            case PlayerMode.Puzzle:
                HandlePuzzleLevelMovement();
                break;
        }
    }

    // Idk if this is the best way to handle movement in the puzzle level or if it stays here, but it works for now.
    private void HandlePuzzleLevelMovement()
    {
        Vector2 moveInput = playerInputSystem.RoomPlayerInputSystem.Move.ReadValue<Vector2>();
        Vector3 movement = new Vector3(moveInput.x, 0f, moveInput.y) * movementSpeed.x * Time.deltaTime;

        transform.Translate(movement * movementSpeed.x * Time.deltaTime);       
    }
    // -----
}
