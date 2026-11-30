using UnityEngine;
using UnityEngine.Audio;
using System.Collections;


public class PlayerAudio : MonoBehaviour
{
    private void Start()
    {
        AudioManager.Instance.PlayAmbience(AmbienceID.Wind_Soft);
        AudioManager.Instance.FadeInMusic(MusicID.Tutorial);
   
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

    public void JumpSound()
    {
        AudioManager.Instance.PlaySFX(
            SFXID.JumpLadder,
            Random.Range(0.9f, 1.1f));
    }

    public void GettingHit()
    {
        AudioManager.Instance.PlayVoiceGettingHit();
    }

    private void GettingHitGeneral()
    {
        AudioManager.Instance.PlaySFX(SFXID.GeneralHit);
        AudioManager.Instance.PlaySFX(
            SFXID.HesitantAttackSuccess,
            Random.Range(0.9f, 1.1f)
        );
    }

}

