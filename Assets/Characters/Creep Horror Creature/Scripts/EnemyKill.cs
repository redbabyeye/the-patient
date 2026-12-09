using UnityEngine;
using UnityEngine.AI;

public class EnemyKill : MonoBehaviour
{
    private NavMeshAgent agent;
    private bool killedPlayer;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (killedPlayer) return;
        PlayerDeathHandler player = other.GetComponentInParent<PlayerDeathHandler>();
        if (player == null || !player.CompareTag("Player")) return;

        killedPlayer = true;
        player.Die();

        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }
    }
}
