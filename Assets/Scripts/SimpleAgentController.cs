using UnityEngine;
using UnityEngine.AI;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// Navigation controller for civilian agents using NavMesh.
/// Executes movement commands to waypoints and handles basic navigation.
/// Supports both waypoint-based navigation and low-level movement commands.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class SimpleAgentController : MonoBehaviour
{

    [Header("Low-level Movement (kept)")]
    public float moveDistance = 2f;      // forward step
    public float turnDegrees = 90f;      // left/right turn
    public float navMeshSampleRadius = 4.0f;

    [Header("Waypoints")]
    [Tooltip("Optional parent containing waypoint Transforms. If null, we scan the whole scene.")]
    public Transform waypointsParent;

    private NavMeshAgent agent;
    private readonly Dictionary<string, Transform> waypointByName = new Dictionary<string, Transform>();

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        BuildWaypointIndex();
    }

    public void ExecuteCommand(string rawCommand)
    {
        if (string.IsNullOrWhiteSpace(rawCommand)) return;
        string command = rawCommand.Trim().ToLowerInvariant();

        // ---- Waypoint commands ----
        if (command == "list waypoints")
        {
            Debug.Log($"Waypoints: {string.Join(", ", waypointByName.Keys)}");
            return;
        }

        if (command.StartsWith("goto "))
        {
            string name = command.Substring(5).Trim().ToLowerInvariant();
            Transform targetWp = null;
            
            if (TryGetWaypoint(name, out targetWp))
            {
                // Found exact match
            }
            else
            {
                // Try closest name by prefix if exact not found
                targetWp = TryFindByPrefix(name);
                if (targetWp != null)
                {
                    Debug.Log($"No exact match for '{name}'. Using '{targetWp.name}'.");
                }
                else
                {
                    Debug.LogWarning($"Unknown waypoint: '{name}'. Type 'list waypoints' to see options.");
                    return;
                }
            }
            
            // Check if already at or very close to target waypoint
            float distanceToTarget = Vector3.Distance(transform.position, targetWp.position);
            if (distanceToTarget < 0.5f)  // Already there
            {
                Debug.Log($"[Agent] Already at waypoint '{targetWp.name}', no movement needed.");
                agent.ResetPath();  // Make sure agent is stopped
                return;
            }
            
            MoveTo(targetWp.position);
            return;
        }

        // ---- Low-level commands (kept minimal) ----
        switch (command)
        {
            case "forward":
                MoveForward();
                break;

            case "left":
                Turn(-turnDegrees);
                break;

            case "right":
                Turn(turnDegrees);
                break;

            case "stop":
                agent.ResetPath();
                break;

        }
    }

    // ---------- Waypoints ----------
    void BuildWaypointIndex()
    {
        waypointByName.Clear();

        if (waypointsParent != null)
        {
            foreach (Transform child in waypointsParent)
            {
                AddWaypoint(child);
            }
        }
        else
        {
            // Scan whole scene (only root objects for speed; add children if you want)
            var roots = gameObject.scene.GetRootGameObjects();
            foreach (var root in roots)
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    if (t != transform) AddWaypoint(t);
            }
        }
    }

    void AddWaypoint(Transform t)
    {
        // Convention: treat objects whose names start with '_' as non-waypoints
        if (string.IsNullOrWhiteSpace(t.name) || t == transform) return;
        string key = t.name.ToLowerInvariant();

        // Skip common non-waypoint things by tag/layer if you want (optional)
        // e.g., if (t.CompareTag("Untagged") == false) ...

        if (!waypointByName.ContainsKey(key))
            waypointByName.Add(key, t);
    }

    bool TryGetWaypoint(string lowerName, out Transform wp) =>
        waypointByName.TryGetValue(lowerName, out wp);

    Transform TryFindByPrefix(string lowerPrefix)
    {
        foreach (var kv in waypointByName)
            if (kv.Key.StartsWith(lowerPrefix)) return kv.Value;
        return null;
    }

    void MoveTo(Vector3 desired)
    {
        if (NavMesh.SamplePosition(desired, out NavMeshHit hit, navMeshSampleRadius, NavMesh.AllAreas))
            agent.SetDestination(hit.position);
        else
            Debug.LogWarning("Waypoint is not on the NavMesh (or too far from it).");
    }

    // ---------- Low-level helpers ----------
    private void MoveForward()
    {
        Vector3 target = transform.position + transform.forward * moveDistance;
        if (NavMesh.SamplePosition(target, out NavMeshHit hit, navMeshSampleRadius, NavMesh.AllAreas))
            agent.SetDestination(hit.position);
        else
            Debug.LogWarning("No valid NavMesh position ahead!");
    }

    private void Turn(float degrees)
    {
        transform.Rotate(0f, degrees, 0f, Space.World);
        agent.ResetPath();
    }
}
