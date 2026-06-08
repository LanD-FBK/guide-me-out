using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Checks end conditions for the simulation.
/// Determines if civilians have reached safety, hit threats, or arrived at waypoints.
/// </summary>
public class EndConditionChecker
{
    private Transform waypointsParent;
    private Transform threatsParent;
    private float arriveRadius;
    private float threatRadius;

    public EndConditionChecker(
        Transform waypointsParent,
        Transform threatsParent,
        float arriveRadius,
        float threatRadius)
    {
        this.waypointsParent = waypointsParent;
        this.threatsParent = threatsParent;
        this.arriveRadius = arriveRadius;
        this.threatRadius = threatRadius;
    }

    /// <summary>
    /// Update radii if they change at runtime
    /// </summary>
    public void UpdateRadii(float newArriveRadius, float newThreatRadius)
    {
        this.arriveRadius = newArriveRadius;
        this.threatRadius = newThreatRadius;
    }

    /// <summary>
    /// Make a civilian transparent and stop their movement.
    /// Used when civilian finishes (success or fail) to show their last position.
    /// </summary>
    private void MakeCivilianTransparent(CivilianAgent civ, float alpha = 0.3f)
    {
        if (civ.body == null) return;

        // Stop the NavMeshAgent
        if (civ.agent != null)
        {
            civ.agent.isStopped = true;
            civ.agent.enabled = false;
        }

        // Make all renderers transparent
        var renderers = civ.body.GetComponentsInChildren<Renderer>();
        foreach (var renderer in renderers)
        {
            foreach (var mat in renderer.materials)
            {
                // Enable transparency
                mat.SetFloat("_Mode", 3); // Transparent mode
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = 3000;

                // Set alpha
                Color color = mat.color;
                color.a = alpha;
                mat.color = color;
            }
        }
    }

    /// <summary>
    /// Check if a civilian is near any threat.
    /// Returns true if the civilian should fail due to threat proximity.
    /// </summary>
    public bool IsNearAnyThreat(CivilianAgent civ)
    {
        if (threatsParent == null) return false;

        foreach (Transform t in threatsParent)
        {
            if (t == null) continue;
            if (Vector3.Distance(civ.body.position, t.position) <= threatRadius)
                return true;
        }
        return false;
    }

    /// <summary>
    /// Check if a civilian has arrived at a waypoint.
    /// Returns the waypoint Transform if arrived, null otherwise.
    /// </summary>
    public Transform GetArrivedWaypoint(CivilianAgent civ)
    {
        if (waypointsParent == null) return null;

        Transform nearest = null;
        float best = float.PositiveInfinity;

        foreach (Transform t in waypointsParent)
        {
            float d = Vector3.Distance(civ.body.position, t.position);
            if (d <= arriveRadius && d < best)
            {
                nearest = t;
                best = d;
            }
        }

        if (nearest == null) return null;
        return HasAgentArrived(civ, arriveRadius) ? nearest : null;
    }

    /// <summary>
    /// Check if the NavMeshAgent has actually stopped moving.
    /// </summary>
    private bool HasAgentArrived(CivilianAgent civ, float radiusGate)
    {
        if (civ.agent == null) return true;
        
        // Agent has arrived if: not pathfinding, within radius, and stopped moving
        return !civ.agent.pathPending
               && civ.agent.remainingDistance <= Mathf.Max(civ.agent.stoppingDistance, radiusGate * 0.5f)
               && civ.agent.velocity.sqrMagnitude < 0.0001f;
    }

    /// <summary>
    /// Process all civilians and update their states based on proximity to threats and waypoints.
    /// Returns the number of finished civilians.
    /// </summary>
    public int ProcessCivilianStates(List<CivilianAgent> civilians)
    {
        int finishedCount = 0;

        foreach (var civ in civilians)
        {
            // Skip already finished civilians
            if (civ.finished)
            {
                finishedCount++;
                continue;
            }

            // Check threat proximity
            if (IsNearAnyThreat(civ))
            {
                civ.finished = true;
                civ.reachedSafe = false;
                finishedCount++;
                Debug.Log($"[EndConditionChecker] Civilian '{civ.id}' FAILED (threat).");

                // Make civilian disappear
                if (civ.body != null)
                    civ.body.gameObject.SetActive(false);

                continue;
            }

            // Check waypoint arrival
            Transform arrived = GetArrivedWaypoint(civ);
            if (arrived == null)
                continue;

            var wp = arrived.GetComponent<Waypoint>();

            // Safe waypoint - civilian succeeded
            if (wp != null && wp.isSafe)
            {
                civ.finished = true;
                civ.reachedSafe = true;
                finishedCount++;
                Debug.Log($"[EndConditionChecker] Civilian '{civ.id}' reached SAFE waypoint '{arrived.name}'.");

                // Make civilian disappear
                if (civ.body != null)
                    civ.body.gameObject.SetActive(false);

                continue;
            }

            // Normal waypoint - mark as arrived this turn
            if (arrived != civ.lastWaypoint)
            {
                civ.lastWaypoint = arrived;
                civ.arrivedThisTurn = true;
            }
        }

        return finishedCount;
    }

    /// <summary>
    /// Check if all active (non-finished) civilians have arrived at waypoints this turn.
    /// </summary>
    public bool HaveAllActiveCiviliansArrived(List<CivilianAgent> civilians)
    {
        foreach (var civ in civilians)
        {
            if (civ.finished) continue; // Ignore finished civilians
            
            if (!civ.arrivedThisTurn)
                return false; // Found an active civilian that hasn't arrived
        }

        return true;
    }

    /// <summary>
    /// Check if all civilians reached safety.
    /// </summary>
    public bool DidAllCiviliansReachSafety(List<CivilianAgent> civilians)
    {
        foreach (var civ in civilians)
        {
            if (!civ.reachedSafe)
                return false;
        }
        return true;
    }
}