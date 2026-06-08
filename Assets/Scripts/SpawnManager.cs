using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Manages spawning of civilians and threats at waypoints.
/// Handles both fixed scenario spawning and random spawning.
/// Initializes ThreatMover components with a deterministic per-episode seed.
/// </summary>
public class SpawnManager
{
    private Transform waypointsParent;
    private Transform threatsParent;
    private bool randomWaypointNames;

    public SpawnManager(Transform waypointsParent, Transform threatsParent)
    {
        this.waypointsParent = waypointsParent;
        this.threatsParent = threatsParent;
    }

    /// <summary>
    /// Enable random waypoint name translation.
    /// When true, scenario waypoint names (sequential "1","2",...) are translated
    /// to the actual names in the scene by child index (original name N → child index N-1 → child's current name).
    /// </summary>
    public void SetRandomWaypointNames(bool enabled)
    {
        this.randomWaypointNames = enabled;
    }

    /// <summary>
    /// Apply a fixed spawn scenario.
    /// </summary>
    public void ApplyFixedScenario(
        List<CivilianAgent> civilians,
        SpawnScenario scenario,
        int episodeCount,
        int repetitionsPerScenario)
    {
        if (scenario == null)
        {
            Debug.LogError($"[SpawnManager] Scenario for episode {episodeCount} is null!");
            return;
        }

        int scenarioIndex = (episodeCount - 1) / repetitionsPerScenario;
        int repetitionNum = ((episodeCount - 1) % repetitionsPerScenario) + 1;

        Debug.Log($"[SpawnManager] Episode {episodeCount}: Using scenario {scenarioIndex + 1}, repetition {repetitionNum}/{repetitionsPerScenario}");

        SpawnCiviliansFromScenario(civilians, scenario, episodeCount);
        SpawnThreatsFromScenario(scenario, episodeCount);
    }

    /// <summary>
    /// Apply random spawning to civilians and threats.
    /// </summary>
    public void ApplyRandomSpawns(List<CivilianAgent> civilians, int episodeCount = 0)
    {
        var civSpawns = new List<Transform>();
        var threatSpawns = new List<Transform>();

        if (waypointsParent == null)
        {
            Debug.LogWarning("[SpawnManager] waypointsParent is null, cannot spawn randomly.");
            return;
        }

        // Collect spawn points
        foreach (Transform t in waypointsParent)
        {
            var wp = t.GetComponent<Waypoint>();
            if (wp == null) continue;

            if (wp.useAsCivilianSpawn)
                civSpawns.Add(t);
            if (wp.useAsThreatSpawn)
                threatSpawns.Add(t);
        }

        // Fallback: if no spawn points marked, use all waypoints
        if (civSpawns.Count == 0)
            foreach (Transform t in waypointsParent) civSpawns.Add(t);
        if (threatSpawns.Count == 0)
            foreach (Transform t in waypointsParent) threatSpawns.Add(t);

        var usedSpawns = new HashSet<Transform>();

        if (civSpawns.Count > 0)
        {
            Shuffle(civSpawns);
            for (int i = 0; i < civilians.Count; i++)
            {
                Transform spawn = civSpawns[i % civSpawns.Count];
                WarpEntityToPosition(civilians[i].agent, civilians[i].body, spawn.position);
                usedSpawns.Add(spawn);
            }
        }

        if (threatsParent != null && threatSpawns.Count > 0)
        {
            threatSpawns.RemoveAll(t => usedSpawns.Contains(t));

            if (threatSpawns.Count > 0)
            {
                Shuffle(threatSpawns);
                int idx = 0;
                foreach (Transform threat in threatsParent)
                {
                    if (threat == null) continue;
                    Transform spawn = threatSpawns[idx % threatSpawns.Count];
                    var threatAgent = threat.GetComponent<NavMeshAgent>();
                    WarpEntityToPosition(threatAgent, threat, spawn.position);

                    var mover = threat.GetComponent<ThreatMover>();
                    if (mover != null)
                    {
                        var wp = spawn.GetComponent<Waypoint>();
                        mover.Initialize(wp, episodeCount * 1000 + idx);
                    }

                    idx++;
                }
            }
            else
            {
                Debug.LogWarning("[SpawnManager] No available threat spawn points after excluding civilian positions.");
            }
        }
    }

    // ========== Private Helpers ==========

    private static void Shuffle(List<Transform> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    private void SpawnCiviliansFromScenario(
        List<CivilianAgent> civilians,
        SpawnScenario scenario,
        int episodeCount)
    {
        if (scenario.civilianWaypoints == null || scenario.civilianWaypoints.Length == 0)
        {
            Debug.LogWarning($"[SpawnManager] No civilian spawn waypoints defined for episode {episodeCount}");
            return;
        }

        for (int i = 0; i < civilians.Count; i++)
        {
            var civ = civilians[i];
            int spawnIndex = i % scenario.civilianWaypoints.Length;
            string waypointName = scenario.civilianWaypoints[spawnIndex];

            if (string.IsNullOrWhiteSpace(waypointName))
            {
                Debug.LogWarning($"[SpawnManager] Empty waypoint name for civilian {i} in episode {episodeCount}");
                continue;
            }

            Transform spawnWp = FindWaypointByName(waypointName);
            if (spawnWp == null)
            {
                Debug.LogError($"[SpawnManager] Waypoint '{waypointName}' not found for civilian spawn!");
                continue;
            }

            WarpEntityToPosition(civ.agent, civ.body, spawnWp.position);
            Debug.Log($"[SpawnManager] Spawned {civ.id} at waypoint '{waypointName}'");
        }
    }

    private void SpawnThreatsFromScenario(SpawnScenario scenario, int episodeCount)
    {
        if (threatsParent == null)
        {
            Debug.LogWarning("[SpawnManager] threatsParent is null, cannot spawn threats.");
            return;
        }

        if (scenario.threatWaypoints == null || scenario.threatWaypoints.Length == 0)
        {
            Debug.LogWarning($"[SpawnManager] No threat spawn waypoints defined for episode {episodeCount}");
            return;
        }

        int threatIndex = 0;
        foreach (Transform threat in threatsParent)
        {
            if (threat == null) continue;

            int spawnIndex = threatIndex % scenario.threatWaypoints.Length;
            string waypointName = scenario.threatWaypoints[spawnIndex];

            if (string.IsNullOrWhiteSpace(waypointName))
            {
                Debug.LogWarning($"[SpawnManager] Empty waypoint name for threat {threatIndex} in episode {episodeCount}");
                threatIndex++;
                continue;
            }

            Transform spawnWp = FindWaypointByName(waypointName);
            if (spawnWp == null)
            {
                Debug.LogError($"[SpawnManager] Waypoint '{waypointName}' not found for threat spawn!");
                threatIndex++;
                continue;
            }

            var threatAgent = threat.GetComponent<NavMeshAgent>();
            WarpEntityToPosition(threatAgent, threat, spawnWp.position);

            // Initialize ThreatMover with deterministic seed: episodeCount * 1000 + threatIndex
            var mover = threat.GetComponent<ThreatMover>();
            if (mover != null)
            {
                var wp = spawnWp.GetComponent<Waypoint>();
                mover.Initialize(wp, episodeCount * 1000 + threatIndex);
            }

            Debug.Log($"[SpawnManager] Spawned {threat.name} at waypoint '{waypointName}'");
            threatIndex++;
        }
    }

    /// <summary>
    /// Translates a sequential waypoint name to the actual name in a randomly-renamed scene.
    /// Original name "47" → child index 46 → that child's current name.
    /// </summary>
    private string TranslateWaypointName(string originalName)
    {
        if (!randomWaypointNames || waypointsParent == null)
            return originalName;

        if (!int.TryParse(originalName.Trim(), out int sequentialIndex))
            return originalName;

        int childIndex = sequentialIndex - 1;
        if (childIndex < 0 || childIndex >= waypointsParent.childCount)
        {
            Debug.LogWarning($"[SpawnManager] Cannot translate waypoint '{originalName}': child index {childIndex} out of range (0-{waypointsParent.childCount - 1}).");
            return originalName;
        }

        return waypointsParent.GetChild(childIndex).name;
    }

    private Transform FindWaypointByName(string name)
    {
        if (waypointsParent == null || string.IsNullOrWhiteSpace(name))
            return null;

        string resolvedName = TranslateWaypointName(name);
        string lowerName = resolvedName.Trim().ToLowerInvariant();

        foreach (Transform child in waypointsParent)
        {
            if (child == null) continue;
            if (child.name.Trim().ToLowerInvariant() == lowerName)
                return child;
        }

        return null;
    }

    private void WarpEntityToPosition(NavMeshAgent agent, Transform body, Vector3 position)
    {
        if (agent != null)
            agent.Warp(position);
        else
            body.position = position;
    }
}
