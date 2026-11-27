using UnityEngine;
using UnityEngine.Audio;
using System.Collections;


public class PlayerAudio : MonoBehaviour
{
    private void Start()
    {
        AudioManager.Instance.PlayAmbience(AmbienceID.Wind_Soft);
   
    }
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

    public void GettingHit()
    {
        AudioManager.Instance.PlayVoiceGettingHit();
    }

    private IEnumerator PlayDialogueAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        AudioManager.Instance.PlayDialogue(DialogueID.StartingLine);
    }
}

