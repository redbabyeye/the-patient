using UnityEngine;
using UnityEngine.AI;

public class ChaseBehaviour : StateMachineBehaviour
{
    private Transform player;
    private NavMeshAgent agent;
    private float lostSightTimer;
    private Vector3 lastKnownPosition;
    private const float AttackRange = 3f;
    private const float ChaseRange = 24f;
    private const float SearchDuration = 5f;

    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        agent = animator.GetComponent<NavMeshAgent>();
        GameObject target = GameObject.FindGameObjectWithTag("Player");
        player = target != null ? target.transform : null;
        lostSightTimer = 0f;
        lastKnownPosition = player != null ? player.position : animator.transform.position;
        animator.SetBool("isAttacking", false);
    }

    public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (player == null || agent == null || !agent.isOnNavMesh)
        {
            animator.SetBool("isChasing", false);
            return;
        }

        float distance = Vector3.Distance(animator.transform.position, player.position);
        bool detected = HorrorEnemyPerception.CanSee(animator.transform, player, ChaseRange);
        if (detected)
        {
            lostSightTimer = 0f;
            lastKnownPosition = player.position;
        }
        else lostSightTimer += Time.deltaTime;

        agent.SetDestination(lastKnownPosition);
        if (detected && distance < AttackRange)
            animator.SetBool("isAttacking", true);

        if (lostSightTimer >= SearchDuration)
        {
            animator.SetBool("isAttacking", false);
            animator.SetBool("isChasing", false);
        }
    }

    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (agent != null && agent.isOnNavMesh) agent.ResetPath();
    }
}
