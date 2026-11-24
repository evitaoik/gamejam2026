using UnityEngine;

public class RunnerNPC : StairNPC
{
    [Header("Runner Movement Settings")]
    [SerializeField] private float climbSpeed = 1f;

    protected override void Update()
    {
        base.Update();

        MoveUp();
        if (HasReachedTop())
        {
            Destroy(gameObject);
        }
    }

    private void MoveUp()
    {
        transform.Translate(Vector3.up * climbSpeed * Time.deltaTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        player.WhenPlayerIsHitByStairNPC();
        Debug.Log("RunnerNPC hit the player");
    }

    private bool HasReachedTop()
    {
        if (AssignedLane == null) return false;
        if (AssignedLane.TopSpawnPoint == null) return false;

        return transform.position.y >= AssignedLane.TopSpawnPoint.position.y;
    }
}
