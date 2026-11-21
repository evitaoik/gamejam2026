using UnityEngine;
using UnityEngine.Audio;
using System.Collections;

public class PlayerAudio : MonoBehaviour
{
    public void WalkingSound()
    {
        AudioManager.Instance.PlayWalking();
    }
}