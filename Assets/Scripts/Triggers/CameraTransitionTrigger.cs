using UnityEngine;
using Unity.Cinemachine;

public class CameraTransitionTrigger : MonoBehaviour
{
    public CinemachineCamera cameraToTurnOn;
    public CinemachineCamera cameraToTurnOff;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            cameraToTurnOn.Priority = 2;
            cameraToTurnOff.Priority = 1;
        }
    }
}