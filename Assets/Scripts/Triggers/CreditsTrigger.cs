using System;
using UnityEngine;

public class CreditsTrigger : MonoBehaviour
{
    public event Action Triggered;

    private bool hasTriggered;

    private void OnEnable()
    {
        hasTriggered = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered)
        {
            return;
        }

        PlayerController player = other.GetComponentInParent<PlayerController>();

        if (player == null)
        {
            return;
        }

        hasTriggered = true;
        Triggered?.Invoke();
    }
}