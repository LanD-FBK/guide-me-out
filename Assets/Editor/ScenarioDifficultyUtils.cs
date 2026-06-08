using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Shared difficulty classification types and algorithms for scenario evaluation.
/// Used by both ScenarioCuratorWindow and ScenarioDifficultyWindow.
/// </summary>

public enum DifficultyLevel { Easy, Medium, Hard }

public struct DifficultyMetrics
{
    public float avgCivDist;
    public float maxDetourRatio;
    public float minThreatToExit;
    public float minThreatToCiv;
    public int   minExitApproachCount; // unblocked neighbors of the most-guarded safe exit
    public float compositeScore;
    public DifficultyLevel level;
    public bool  isGraphSolvable;      // false if any civilian has no BFS path to safety
}

public static class ScenarioDifficultyUtils
{
    /// <summary>
    /// Estimates the graph diameter by running BFS from each safe waypoint
    /// and tracking the maximum distance reached.
    /// </summary>
    public static int ComputeMapDiameter(Waypoint[] allWaypoints, HashSet<Waypoint> safeWaypoints)
    {
        if (allWaypoints == null || allWaypoints.Length == 0) return 1;

        IEnumerable<Waypoint> sources = safeWaypoints.Count > 0
            ? (IEnumerable<Waypoint>)safeWaypoints
            : System.Linq.Enumerable.Take(allWaypoints, 8);

        int diameter = 1;
        foreach (var source in sources)
        {
            var queue = new Queue<(Waypoint wp, int dist)>();
            var visited = new HashSet<Waypoint> { source };
            queue.Enqueue((source, 0));

            while (queue.Count > 0)
            {
                var (current, dist) = queue.Dequeue();
                if (dist > diameter) diameter = dist;
                if (current.adjacentWaypoints == null) continue;

                foreach (var adj in current.adjacentWaypoints)
                {
                    if (adj == null || visited.Contains(adj)) continue;
                    visited.Add(adj);
                    queue.Enqueue((adj, dist + 1));
                }
            }
        }
        return Mathf.Max(1, diameter);
    }

    /// <summary>BFS distance from start to the nearest waypoint in targets (no blocked set).</summary>
    public static int BfsDistToNearest(Waypoint start, HashSet<Waypoint> targets)
    {
        if (targets.Contains(start)) return 0;

        var queue = new Queue<(Waypoint wp, int dist)>();
        var visited = new HashSet<Waypoint> { start };
        queue.Enqueue((start, 0));

        while (queue.Count > 0)
        {
            var (current, dist) = queue.Dequeue();
            if (current.adjacentWaypoints == null) continue;

            foreach (var adj in current.adjacentWaypoints)
            {
                if (adj == null || visited.Contains(adj)) continue;
                if (targets.Contains(adj)) return dist + 1;
                visited.Add(adj);
                queue.Enqueue((adj, dist + 1));
            }
        }
        return int.MaxValue;
    }

    /// <summary>BFS distance from start to the nearest safe waypoint, treating blocked as walls.
    /// The runtime oracle uses Utils.WaypointBfsFirstStep — same algorithm, returns the first step
    /// instead of the distance, ensuring consistency between scenario evaluation and inference.</summary>
    public static int BfsDistToNearestSafe(Waypoint start, HashSet<Waypoint> blocked, HashSet<Waypoint> safeWaypoints)
    {
        if (blocked.Contains(start)) return int.MaxValue;
        if (safeWaypoints.Contains(start)) return 0;

        var queue = new Queue<(Waypoint wp, int dist)>();
        var visited = new HashSet<Waypoint> { start };
        queue.Enqueue((start, 0));

        while (queue.Count > 0)
        {
            var (current, dist) = queue.Dequeue();
            if (current.adjacentWaypoints == null) continue;

            foreach (var adj in current.adjacentWaypoints)
            {
                if (adj == null || visited.Contains(adj) || blocked.Contains(adj)) continue;
                if (safeWaypoints.Contains(adj)) return dist + 1;
                visited.Add(adj);
                queue.Enqueue((adj, dist + 1));
            }
        }
        return int.MaxValue;
    }

    /// <summary>
    /// Computes all 4 difficulty signals, normalizes them, and returns a composite score + label.
    /// </summary>
    /// <param name="civilians">Civilian spawn waypoints.</param>
    /// <param name="threats">Threat spawn waypoints.</param>
    /// <param name="safeWaypoints">Set of safe exit waypoints.</param>
    /// <param name="mapDiameter">Pre-computed map diameter (used for distance normalization).</param>
    /// <param name="minDistCap">Floor on the avgCivDist normalization denominator.
    /// Prevents small-diameter maps from being over-amplified.
    /// Effective denominator = max(diameter, minDistCap). Default 10.</param>
    /// <param name="w1">Weight: avg civilian distance.</param>
    /// <param name="w2">Weight: max detour ratio.</param>
    /// <param name="w3">Weight: min threat-to-exit (inverted). Default 0 — misleading when multiple exits exist.</param>
    /// <param name="w4">Weight: min threat-to-civilian (inverted). Default 0 — near-constant signal.</param>
    /// <param name="easyThreshold">Score below this → Easy.</param>
    /// <param name="hardThreshold">Score at or above this → Hard.</param>
    public static DifficultyMetrics ComputeMetrics(
        List<Waypoint> civilians, List<Waypoint> threats,
        HashSet<Waypoint> safeWaypoints, int mapDiameter, float minDistCap,
        float w1, float w2, float w3, float w4,
        float easyThreshold, float hardThreshold)
    {
        var threatSet = new HashSet<Waypoint>(threats);
        var civSet    = new HashSet<Waypoint>(civilians);

        // 1. Avg civ distance (threats blocking) + 2. Max detour ratio
        float totalDist = 0f;
        float maxDetour = 1f;
        bool  isGraphSolvable = true;
        foreach (var civ in civilians)
        {
            int distWith    = BfsDistToNearestSafe(civ, threatSet, safeWaypoints);
            int distWithout = BfsDistToNearest(civ, safeWaypoints);

            if (distWith == int.MaxValue) { isGraphSolvable = false; distWith = mapDiameter * 2; }

            totalDist += distWith;

            if (distWithout > 0)
            {
                float ratio = distWith < int.MaxValue
                    ? (float)distWith / distWithout
                    : 5f; // treat fully-blocked path as max detour cap
                if (ratio > maxDetour) maxDetour = ratio;
            }
        }
        float avgCivDist = civilians.Count > 0 ? totalDist / civilians.Count : 0f;

        // 3. Min threat-to-exit distance
        int minThreatToExit = mapDiameter;
        foreach (var threat in threats)
        {
            int d = BfsDistToNearest(threat, safeWaypoints);
            if (d < minThreatToExit) minThreatToExit = d;
        }

        // 4. Min threat-to-civilian distance
        int minThreatToCiv = mapDiameter;
        if (threats.Count > 0)
        {
            foreach (var threat in threats)
            {
                int d = BfsDistToNearest(threat, civSet);
                if (d < minThreatToCiv) minThreatToCiv = d;
            }
        }

        // Normalize
        float diam        = Mathf.Max(1, mapDiameter);
        float normAvgCiv  = Mathf.Clamp01(avgCivDist / Mathf.Max(diam, minDistCap)); // max(diameter, minDistCap)
        float normDetour  = Mathf.Clamp01((maxDetour - 1f) / 4f);                  // 1x→0, 5x→1
        float normThrExit = Mathf.Clamp01((float)minThreatToExit / diam);
        float normThrCiv  = Mathf.Clamp01((float)minThreatToCiv  / diam);

        float wSum = w1 + w2 + w3 + w4;
        float score = wSum > 0f
            ? (w1 * normAvgCiv + w2 * normDetour + w3 * (1f - normThrExit) + w4 * (1f - normThrCiv)) / wSum
            : 0f;
        score = Mathf.Clamp01(score);

        DifficultyLevel level = score < easyThreshold ? DifficultyLevel.Easy
                              : score < hardThreshold  ? DifficultyLevel.Medium
                              : DifficultyLevel.Hard;

        // 5. Exit approach count — unblocked non-safe neighbors of the most-guarded safe exit
        int minExitApproach = int.MaxValue;
        foreach (var safeWp in safeWaypoints)
        {
            if (safeWp.adjacentWaypoints == null) continue;
            int unblocked = 0;
            foreach (var adj in safeWp.adjacentWaypoints)
            {
                if (adj != null && !threatSet.Contains(adj) && !safeWaypoints.Contains(adj))
                    unblocked++;
            }
            if (unblocked < minExitApproach) minExitApproach = unblocked;
        }
        if (minExitApproach == int.MaxValue) minExitApproach = 0;

        return new DifficultyMetrics
        {
            avgCivDist           = avgCivDist,
            maxDetourRatio       = maxDetour,
            minThreatToExit      = minThreatToExit,
            minThreatToCiv       = minThreatToCiv,
            minExitApproachCount = minExitApproach,
            compositeScore       = score,
            level                = level,
            isGraphSolvable      = isGraphSolvable,
        };
    }

    // ── Shared GUI helpers ───────────────────────────────────────

    public static Color DifficultyColor(DifficultyLevel level) => level switch
    {
        DifficultyLevel.Easy   => new Color(0.3f, 0.75f, 0.3f),
        DifficultyLevel.Medium => new Color(0.85f, 0.75f, 0.1f),
        DifficultyLevel.Hard   => new Color(0.85f, 0.25f, 0.25f),
        _                      => Color.grey,
    };

    public static string DifficultyBadge(DifficultyLevel level) => level switch
    {
        DifficultyLevel.Easy   => "EASY",
        DifficultyLevel.Medium => "MED",
        DifficultyLevel.Hard   => "HARD",
        _                      => "—",
    };
}
