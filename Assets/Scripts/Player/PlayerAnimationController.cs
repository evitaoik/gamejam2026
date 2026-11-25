using UnityEngine;

public class PlayerAnimationController : MonoBehaviour
{
    [SerializeField] private Animator animator;
    private static readonly int IsClimbingHash = Animator.StringToHash("IsClimbing");
    private static readonly int EnterLadderHash = Animator.StringToHash("EnterLadder");
    private static readonly int ExitLadderHash = Animator.StringToHash("ExitLadder");
    private static readonly int JumpRightHash = Animator.StringToHash("JumpRight");
    private static readonly int JumpLeftHash = Animator.StringToHash("JumpLeft");
    private static readonly int HitHash = Animator.StringToHash("Hit");
    private static readonly int IsWalkingHash = Animator.StringToHash("IsWalking");
    private static readonly int IsRunningHash = Animator.StringToHash("IsRunning");

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
        if (animator == null)
        {
            Debug.LogError("Animator is missing on " + this);
        }
    }

    public void SetClimbing(bool isClimbing)
    {
        if (animator == null) return;
        animator.SetBool(IsClimbingHash, isClimbing);
    }

    public void PlayerLadderIn()
    {
        if (animator == null) return;

        animator.SetBool(IsClimbingHash, false); // Απενεργοποίηση του climbing state πριν την είσοδο στη σκάλα για σίγουρα
        animator.ResetTrigger(EnterLadderHash); // Απενεργοποίηση του trigger πριν την ενεργοποίηση για σίγουρα
        animator.SetTrigger(EnterLadderHash); // Ενεργοποίηση του trigger για την είσοδο στη σκάλα
        Debug.Log("Player entered ladder animation play");
    }
    
    public void PlayerLadderOut()
    {
        if (animator == null) return;

        animator.SetBool(IsClimbingHash, false);
        animator.ResetTrigger(ExitLadderHash);
        animator.SetTrigger(ExitLadderHash);
        Debug.Log("Player exited ladder animation play");
    }

    public void PlayerLadderJumpRight()
    {
        if (animator == null) return;
        animator.SetBool(IsClimbingHash, false);
        animator.ResetTrigger(JumpRightHash);
        animator.SetTrigger(JumpRightHash);
        Debug.Log("Player jumped right animation play");
    
    }
    
    public void PlayerLadderJumpLeft()
    {
        if (animator == null) return;
        animator.SetBool(IsClimbingHash, false);
        animator.ResetTrigger(JumpLeftHash);
        animator.SetTrigger(JumpLeftHash);
        Debug.Log("Player jumped left animation play");
    }

    public void PlayerHit()
    {
        if (animator == null) return;
        animator.SetBool(IsClimbingHash, false);
        animator.ResetTrigger(HitHash);
        animator.SetTrigger(HitHash);
        Debug.Log("Player hit animation play");
    }

    public void SetAnimationSpeed(float speed)
    {
        if (animator == null) return;
        animator.speed = speed;
    }

    public void SetWalking(bool isWalking)
    {
        if (animator == null) return;
        animator.SetBool(IsWalkingHash, isWalking);
    }

    public void SetRunning(bool isRunning)
    {
        if (animator == null) return;
        animator.SetBool(IsRunningHash, isRunning);
    }

    public void ResetMovementAnimations()
    {
        if (animator == null) return;
        animator.SetBool(IsWalkingHash, false);
        animator.SetBool(IsRunningHash, false);
        animator.SetBool(IsClimbingHash, false);
        animator.speed = 1f; // Επαναφορά της ταχύτητας του Animator στο κανονικό
    }
}
