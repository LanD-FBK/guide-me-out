using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

/// <summary>
/// Controls threat movement on the waypoint graph.
/// Each turn, the threat moves to a random adjacent waypoint with a configurable probability.
/// The RNG is seeded per episode and threat index, making movement fully reproducible.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class ThreatMover : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 2.5f;

    private NavMeshAgent agent;
    private Waypoint currentWaypoint;
    private System.Random rng;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.speed = moveSpeed;
    }

    /// <summary>
    /// Initialize for a new episode. Must be called after the threat is warped to its spawn waypoint.
    /// seed = episodeNumber * 1000 + threatIndex gives each threat a distinct reproducible sequence per episode.
    /// </summary>
    public void Initialize(Waypoint spawnWaypoint, int seed)
    {
        currentWaypoint = spawnWaypoint;
        rng = new System.Random(seed);
    }

    /// <summary>
    /// Attempt to move this turn. Called by SimulationRules at the start of each movement phase.
    /// Rolls the RNG: moves to a random adjacent waypoint with probability moveProbability, stays otherwise.
    /// </summary>
    public void TakeTurn(float moveProbability)
    {
        if (rng == null || currentWaypoint == null) return;
        if (rng.NextDouble() >= moveProbability) return;

        var adjacent = currentWaypoint.adjacentWaypoints;
        if (adjacent == null || adjacent.Count == 0) return;

        var valid = adjacent.FindAll(w => w != null);
        if (valid.Count == 0) return;

        var target = valid[rng.Next(valid.Count)];
        currentWaypoint = target;

        if (NavMesh.SamplePosition(target.transform.position, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            agent.SetDestination(hit.position);
    }

    void OnDrawGizmosSelected()
    {
        if (currentWaypoint != null)
        {
            Gizmos.color = new Color(1f, 0.3f, 0f, 0.8f);
            Gizmos.DrawWireSphere(currentWaypoint.transform.position, 0.7f);
        }
    }
}
