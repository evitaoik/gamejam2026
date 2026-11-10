using UnityEngine;

public class StairCameraTarget : MonoBehaviour
{
    private Transform playerTarget;

    private float fixedX;
    private float fixedZ;

    private void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj == null)
        {
            Debug.LogError("Player not found!");
            return;
        }

        playerTarget = playerObj.transform;
        fixedX = playerTarget.position.x;
        fixedZ = playerTarget.position.z;
    }

    private void Update()
    {
        if (playerTarget == null) return;

        transform.position = new Vector3(fixedX, playerTarget.position.y, fixedZ);
    }
}
