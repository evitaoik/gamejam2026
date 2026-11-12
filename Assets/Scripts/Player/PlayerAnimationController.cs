using UnityEngine;

public class PlayerAnimationController : MonoBehaviour
{
    [SerializeField] private Animator animator;
    private static readonly int IsClimbingHash = Animator.StringToHash("IsClimbing");
    private static readonly int EnterLadderHash = Animator.StringToHash("EnterLadder");
    private static readonly int ExitLadderHash = Animator.StringToHash("ExitLadder");
    private static readonly int JumpRightHash = Animator.StringToHash("JumpRight");
    private static readonly int JumpLeftHash = Animator.StringToHash("JumpLeft");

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

        animator.SetBool(IsClimbingHash, false);
        animator.ResetTrigger(EnterLadderHash);
        animator.SetTrigger(EnterLadderHash);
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
}
