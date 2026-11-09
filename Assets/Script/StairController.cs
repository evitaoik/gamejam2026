using UnityEngine;

public class StairController : MonoBehaviour
{
    private PlayerController player;

    public int currentLane = 1; // 0 = left, 1 = middle, 2 = right
    public float[] lanesPosition = {-2f, 0f, 2f}; // X positions for each lane

    private void Awake()
    {
        player = GetComponent<PlayerController>();
    }

    private void Update()
    {   
        if (player != null && player.currentMode == PlayerMode.Stair) // Controll the movement of the player only when in Stair mode
            HandleInputAndMovement();
    }

    private void HandleInputAndMovement()
    {
        MoveUp();
        MoveToLeftLadder();
        MoveToRightLadder();
        ChangeLane();
    }

    private void MoveUp()
    {
        if (player.playerInputSystem.StairsPlayerInputSystem.MoveUp.IsPressed())
            player.transform.Translate(new Vector3(0f, player.movementSpeed.y * Time.deltaTime, 0f));
    }

    private void MoveToLeftLadder()
    {   
        if (player.playerInputSystem.StairsPlayerInputSystem.MoveToLeftLadder.WasPressedThisFrame())
        {
            if (currentLane > 0)
                currentLane--;
        }
    }

    private void MoveToRightLadder()
    {   
        if (player.playerInputSystem.StairsPlayerInputSystem.MoveToRightLadder.WasPressedThisFrame())
        {
            if (currentLane < lanesPosition.Length - 1)
                currentLane++;
        }
    }

    public void ChangeLane()
    {
        float targetX = lanesPosition[currentLane];

        Vector3 targetPosition = new Vector3(targetX, player.transform.position.y, player.transform.position.z);
        player.transform.position = Vector3.Lerp(player.transform.position, targetPosition, player.movementSpeed.x * Time.deltaTime);
    }

    public void StartStair()
    {
        player.ChangeMode(PlayerMode.Stair);

        // implement any additional logic needed when the player starts climbing the stairs
    }

    public void ReachTop()
    {
        player.ChangeMode(PlayerMode.Transition); // Or Puzzle mode?

        // implement any additional logic needed when the player reaches the top of the stairs
    }

    public void PlayerHit()
    {
        // Handle player hit logic here
    }
}
