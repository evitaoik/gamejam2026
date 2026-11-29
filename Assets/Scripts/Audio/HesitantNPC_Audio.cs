using UnityEngine;
using UnityEngine.Audio;
using System.Collections;


public class HesitantNPC_Audio : MonoBehaviour
{

    public void AttackSound()
    {
        AudioManager.Instance.PlaySFX(SFXID.HesitantAttack);
        AudioManager.Instance.PlaySFX(SFXID.HesitantAttackSuccess);
    }

    public void GruntSound()
    {
        AudioManager.Instance.PlaySFX(SFXID.MaleGrunt);
    }
}
