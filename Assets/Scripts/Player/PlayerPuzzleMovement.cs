
using UnityEngine;

public class PlayerPuzzleMovement : MonoBehaviour
{
    [SerializeField] private float puzzleMoveSpeed = 15f; // Ταχύτητα κίνησης στο Puzzle Level

    public void Move(Vector2 input)
    {
        Vector3 movement = new Vector3(input.x, 0f, input.y);
        transform.Translate(movement * puzzleMoveSpeed * Time.deltaTime);
    }
}
