using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Topology-only difficulty metrics for a map — no spawn scenario required.
///
/// Composite score (2 equal components):
///   normDist           = avgDistToExit / GLOBAL_MAX_DIST
///   funnelUniversality = max fraction of non-exit nodes sharing a single relay node
///                        on their shortest path to any exit
///
/// composite = (normDist + funnelUniversality) / 2
///
/// Diagnostic fields (not in composite): diameter, maxDistToExit.
/// </summary>
public struct TopologyMetrics
{
    public int   nodeCount;
    public int   exitCount;
    public int   diameter;           // diagnostic only
    public float avgDistToExit;
    public float maxDistToExit;      // diagnostic only
    public float normDist;           // avgDistToExit / globalMaxDist
    public float funnelUniversality; // max fraction of non-exit nodes sharing a relay node
    public string funnelNode;        // name of the node with highest universality
    public float exitTerm;           // 1 / numExits
    public float compositeScore;     // 0 = easy, 1 = hard
    public DifficultyLevel level;
}

public static class MapTopologyUtils
{
    // ── Public entry point ────────────────────────────────────────

    public static TopologyMetrics Compute(
        Waypoint[]        allWaypoints,
        HashSet<Waypoint> safeWaypoints,
        float             easyThreshold = 0.35f,
        float             hardThreshold = 0.65f,
        float             globalMaxDist = 10f)
    {
        int N         = allWaypoints.Length;
        int exitCount = safeWaypoints.Count;
        int diameter  = ScenarioDifficultyUtils.ComputeMapDiameter(allWaypoints, safeWaypoints);

        var (avgDist, maxDist) = ComputeExitDistances(allWaypoints, safeWaypoints);

        float normDist = Mathf.Clamp01(avgDist / Mathf.Max(globalMaxDist, 1f));

        var (funnelUniversality, funnelNode) = ComputeFunnelUniversality(allWaypoints, safeWaypoints);

        float exitTerm = exitCount > 0 ? Mathf.Clamp01(1f / exitCount) : 1f;

        float composite = Mathf.Clamp01(0.425f * normDist + 0.425f * funnelUniversality + 0.15f * exitTerm);

        DifficultyLevel level = composite < easyThreshold ? DifficultyLevel.Easy
                              : composite < hardThreshold  ? DifficultyLevel.Medium
                              : DifficultyLevel.Hard;

        return new TopologyMetrics
        {
            nodeCount          = N,
            exitCount          = exitCount,
            diameter           = diameter,
            avgDistToExit      = avgDist,
            maxDistToExit      = maxDist,
            normDist           = normDist,
            funnelUniversality = funnelUniversality,
            funnelNode         = funnelNode,
            exitTerm           = exitTerm,
            compositeScore     = composite,
            level              = level,
        };
    }

    // ── Average / max distance to nearest exit ────────────────────

    public static (float avg, float max) ComputeExitDistances(
        Waypoint[] allWaypoints, HashSet<Waypoint> safeWaypoints)
    {
        float total = 0f;
        float maxD  = 0f;
        int   count = 0;

        foreach (var wp in allWaypoints)
        {
            if (safeWaypoints.Contains(wp)) continue;
            int d = ScenarioDifficultyUtils.BfsDistToNearest(wp, safeWaypoints);
            if (d == int.MaxValue) d = 9999;
            total += d;
            if (d > maxD) maxD = d;
            count++;
        }

        return count > 0 ? (total / count, maxD) : (0f, 0f);
    }

    // ── Funnel universality ───────────────────────────────────────
    //
    // For every non-exit node b, compute the fraction of non-exit nodes u
    // whose shortest path to any exit passes through b:
    //   dist(u, b) + dist(b, nearest_exit) == dist(u, nearest_exit)
    //
    // Returns the maximum such fraction and the name of the winning node.
    //
    // Interpretation:
    //   ~1.0 → all civilians must pass through the same relay (river crossing)
    //   ~0.x → paths diverge, different civilians use different corridors

    public static (float universality, string nodeName) ComputeFunnelUniversality(
        Waypoint[]        allWaypoints,
        HashSet<Waypoint> safeWaypoints)
    {
        int nonExitCount = 0;
        foreach (var wp in allWaypoints)
            if (!safeWaypoints.Contains(wp)) nonExitCount++;
        if (nonExitCount == 0) return (0f, "");

        // Multi-source BFS from all exits → shortest dist from every node to nearest exit
        var distToExit = MultiSourceBfs(allWaypoints, safeWaypoints);

        float  maxReach   = 0f;
        string maxNode    = "";

        foreach (var candidate in allWaypoints)
        {
            if (safeWaypoints.Contains(candidate)) continue;
            if (!distToExit.TryGetValue(candidate, out int candToExit) || candToExit == int.MaxValue)
                continue;

            var distFromCandidate = BfsFromNode(candidate);

            int covered = 0;
            foreach (var wp in allWaypoints)
            {
                if (safeWaypoints.Contains(wp)) continue;
                if (!distToExit.TryGetValue(wp, out int dExit)         || dExit == int.MaxValue) continue;
                if (!distFromCandidate.TryGetValue(wp, out int dCand)  || dCand == int.MaxValue) continue;

                // wp routes through candidate on a shortest path iff
                // dist(wp, candidate) + dist(candidate, exit) == dist(wp, exit)
                if (dCand + candToExit == dExit)
                    covered++;
            }

            float reach = (float)covered / nonExitCount;
            if (reach > maxReach)
            {
                maxReach = reach;
                maxNode  = candidate.name;
            }
        }

        return (maxReach, maxNode);
    }

    // ── BFS helpers ───────────────────────────────────────────────

    // Multi-source BFS from a set of source waypoints.
    // Returns shortest distance from every reachable waypoint to the nearest source.
    public static Dictionary<Waypoint, int> MultiSourceBfs(
        Waypoint[]        allWaypoints,
        HashSet<Waypoint> sources)
    {
        var dist  = new Dictionary<Waypoint, int>(allWaypoints.Length);
        var queue = new Queue<Waypoint>();

        foreach (var src in sources)
        {
            dist[src] = 0;
            queue.Enqueue(src);
        }

        while (queue.Count > 0)
        {
            var wp = queue.Dequeue();
            int d  = dist[wp];

            if (wp.adjacentWaypoints == null) continue;
            foreach (var nb in wp.adjacentWaypoints)
            {
                if (nb == null || dist.ContainsKey(nb)) continue;
                dist[nb] = d + 1;
                queue.Enqueue(nb);
            }
        }

        return dist;
    }

    // Single-source BFS from a start waypoint.
    private static Dictionary<Waypoint, int> BfsFromNode(Waypoint start)
    {
        var dist  = new Dictionary<Waypoint, int>();
        var queue = new Queue<Waypoint>();

        dist[start] = 0;
        queue.Enqueue(start);

        while (queue.Count > 0)
        {
            var wp = queue.Dequeue();
            int d  = dist[wp];

            if (wp.adjacentWaypoints == null) continue;
            foreach (var nb in wp.adjacentWaypoints)
            {
                if (nb == null || dist.ContainsKey(nb)) continue;
                dist[nb] = d + 1;
                queue.Enqueue(nb);
            }
        }

        return dist;
    }
}
