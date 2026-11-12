using UnityEngine;

public class LadderOutStateBehaviour : StateMachineBehaviour
{
    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        PlayerController player = animator.GetComponentInParent<PlayerController>();

        if (player == null)
        {
            Debug.LogError("PlayerController not found in parent hierarchy");
            return;
        }

        player.CompleteLadderOut();
    }
   
        

}
