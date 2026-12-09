using UnityEngine;

public class IdleBehaviour : StateMachineBehaviour
{
    private float timer;
    private Transform player;
    private const float ChaseRange = 20f;

    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        timer = 0f;
        GameObject target = GameObject.FindGameObjectWithTag("Player");
        player = target != null ? target.transform : null;
    }

    public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        timer += Time.deltaTime;
        if (timer > 5f) animator.SetBool("isPatrolling", true);
        if (player != null && HorrorEnemyPerception.CanSee(animator.transform, player, ChaseRange))
            animator.SetBool("isChasing", true);
    }
}
