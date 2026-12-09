using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class PatrolBehaviour : StateMachineBehaviour
{
    private float timer;
    private readonly List<Transform> patrolPoints = new List<Transform>();
    private NavMeshAgent agent;
    private Transform player;
    private const float ChaseRange = 20f;

    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        timer = 0f;
        patrolPoints.Clear();
        GameObject points = GameObject.FindGameObjectWithTag("Points");
        if (points != null)
        {
            foreach (Transform point in points.transform)
                if (point != null) patrolPoints.Add(point);
        }
        agent = animator.GetComponent<NavMeshAgent>();
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        player = playerObject != null ? playerObject.transform : null;
        if (agent != null && agent.isOnNavMesh && patrolPoints.Count > 0)
            agent.SetDestination(patrolPoints[0].position);
    }

    public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (agent != null && agent.isOnNavMesh && patrolPoints.Count > 0
            && !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
            agent.SetDestination(patrolPoints[Random.Range(0, patrolPoints.Count)].position);

        timer += Time.deltaTime;
        if (timer > 60f) animator.SetBool("isPatrolling", false);

        if (player != null && Vector3.Distance(animator.transform.position, player.position) < ChaseRange
            && HorrorEnemyPerception.CanSee(animator.transform, player, ChaseRange))
            animator.SetBool("isChasing", true);
    }

    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (agent != null && agent.isOnNavMesh) agent.ResetPath();
    }
}
