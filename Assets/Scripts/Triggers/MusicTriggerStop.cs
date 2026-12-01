using UnityEngine;

public class MusicResetTrigger : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.ResetMusicImmediately();
        }
    }
}