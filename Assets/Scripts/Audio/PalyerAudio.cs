using UnityEngine;
using UnityEngine.Audio;
using System.Collections;

public class PlayerAudio : MonoBehaviour
{
    public void WalkingSound()
    {
        AudioManager.Instance.PlayWalking();
    }
    public void RunningSound()
    {
        AudioManager.Instance.PlayRunning();
    }
    public void ClimbingSound()
    {
        AudioManager.Instance.PlayClimbing();
    }
}

