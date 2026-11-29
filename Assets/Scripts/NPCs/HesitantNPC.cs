using UnityEngine;


public class HesitantNPC : StairNPC
{
    [SerializeField] private Animator animator;
    private static readonly int HitHash = Animator.StringToHash("Hit");
    protected override bool DestroyWhenOutOfView => false;



    public override bool BlocksPlayer(float palyerY, float blockDistance)
    {
        float distanceToNPC = transform.position.y - palyerY;

        return distanceToNPC > 0f && distanceToNPC < blockDistance;
    }


    private void OnTriggerEnter(Collider other)
    {
        PlayerController player = other.GetComponent<PlayerController>();
        if (player == null)
        {
           return;
        }

        player.WhenPlayerIsHit();
        PlayHitAnimation();

        Debug.Log("Player hit by HesitantNPC.");
    }

    private void PlayHitAnimation()
    {
        if (animator == null)
        {
            Debug.LogWarning("Animator is not assigned.");
            return;
        }
        animator.ResetTrigger(HitHash);
        animator.SetTrigger(HitHash);
 
    
    }
}
