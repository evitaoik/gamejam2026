using UnityEngine;

public class PlayerHallwayMovement : MonoBehaviour
{
    [SerializeField] private float hallwayWalkSpeed = 2f; // Ταχύτητα κίνησης στο Hallway
    [SerializeField] private float hallwayRunSpeed = 4f; // Ταχύτητα τρεξίματος στο Hallway
    [SerializeField] private float hallwayRotationSpeed = 5f; // Ταχύτητα περιστροφής στο Hallway
    private CharacterController characterController;


    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
    }

    public void Move(Vector2 input, bool isRunning)
    {   
        if (characterController == null) return;
        
        Vector3 movement = new Vector3(input.x, 0f, input.y);
        movement = Vector3.ClampMagnitude(movement, 1f); // Περιορισμός της κίνησης σε μέγιστο μήκος 1

        float currentSpeed = isRunning ? hallwayRunSpeed : hallwayWalkSpeed;
        
        characterController.Move(movement * currentSpeed * Time.deltaTime); // Κίνηση του χαρακτήρα στο Hallway

        if (movement.sqrMagnitude > 0.001f) // Έλεγχος αν υπάρχει κίνηση πριν την περιστροφή
        {
            Quaternion targetRotation = Quaternion.LookRotation(movement); 
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, hallwayRotationSpeed * Time.deltaTime); // Περιστροφή του χαρακτήρα προς την κατεύθυνση της κίνησης
        }
    }
}
