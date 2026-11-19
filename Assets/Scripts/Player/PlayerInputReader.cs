using UnityEngine;

public class PlayerInputReader : MonoBehaviour
{
    private PlayerInputSystem playerInputSystem;

    public Vector2 HallwayMovement => playerInputSystem.RoomPlayerInputSystem.Move.ReadValue<Vector2>(); // Ισως χρειαστει αλλαγη 
    public Vector2 PuzzleMovement => playerInputSystem.RoomPlayerInputSystem.Move.ReadValue<Vector2>(); // Ισως χρειαστει αλλαγη
    public bool MoveUpPressed => playerInputSystem.StairsPlayerInputSystem.MoveUp.IsPressed();
    public bool MoveToLeftLadderPressed => playerInputSystem.StairsPlayerInputSystem.MoveToLeftLadder.WasPressedThisFrame();
    public bool MoveToRightLadderPressed => playerInputSystem.StairsPlayerInputSystem.MoveToRightLadder.WasPressedThisFrame();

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
}
