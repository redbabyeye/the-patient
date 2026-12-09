using UnityEngine;

public class AttackBehaviour : StateMachineBehaviour
{
    private Transform player;
    private const float ExitRange = 4f;

    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        GameObject target = GameObject.FindGameObjectWithTag("Player");
        player = target != null ? target.transform : null;
    }

    public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (player == null || Vector3.Distance(animator.transform.position, player.position) > ExitRange)
            animator.SetBool("isAttacking", false);
    }
}
