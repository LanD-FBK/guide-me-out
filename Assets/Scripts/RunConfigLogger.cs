using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Saves all simulation settings to a JSON file at the start of each run.
/// Captures model settings, simulation parameters, and spawn scenarios.
/// </summary>
public static class RunConfigLogger
{
    [Serializable]
    private class RunConfig
    {
        // Meta
        public string timestamp;
        public string runName;
        public string sceneName;
        public string unityVersion;

        // Communication Mode
        public string communicationMode;
        public int broadcastInterval;

        // Image Input Settings
        public bool operatorReceivesImage;
        public bool civilianReceivesImage;

        // Text Input Settings
        public string operatorTextMode;

        // Operator Settings
        public string operatorModel;
        public float operatorTemperature;
        public int operatorMaxAdviceChars;
        public bool operatorChatHistoryEnabled;
        public int snapshotWidth;
        public int snapshotHeight;

        // Civilian Settings
        public string civilianModel;
        public float civilianTemperature;
        public bool civilianChatHistoryEnabled;
        public int civilianCount;

        // Civilian Visibility Settings
        public string visibilityMode = "radius-with-occlusion";
        public float visibilityRadius;

        // Threat Settings
        public string threatMovementMode;
        public float threatMoveProbability;

        // Simulation Settings
        public bool useFixedScenarios;
        public int repetitionsPerScenario;
        public int maxEpisodes;
        public int maxTurnsPerEpisode;
        public float arriveRadius;
        public float threatRadius;
        public float simulationSpeed;
        public string mapType;
        public bool randomWaypointNames;
        public int historyTrimSize;

        // Spawn Scenarios
        public List<ScenarioConfig> scenarios;
    }

    [Serializable]
    private class ScenarioConfig
    {
        public int scenarioIndex;
        public string[] civilianWaypoints;
        public string[] threatWaypoints;
    }

    /// <summary>
    /// Save all settings to a JSON file in the run folder.
    /// Call this at the start of a simulation run.
    /// </summary>
    public static void SaveConfig(
        string runFolder,
        SimulationRules rules,
        OperatorBrainLLM operatorBrain,
        List<CivilianAgent> civilians)
    {
        if (string.IsNullOrEmpty(runFolder))
        {
            Debug.LogWarning("[RunConfigLogger] Run folder not specified, skipping config save.");
            return;
        }

        var config = new RunConfig
        {
            // Meta
            timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            runName = rules.customRunName,
            sceneName = SceneManager.GetActiveScene().name,
            unityVersion = Application.unityVersion,

            // Communication Mode
            communicationMode = GetCommunicationModeString(rules.communicationMode),
            broadcastInterval = rules.broadcastInterval,

            // Image Input Settings
            operatorReceivesImage = rules.operatorReceivesImage,
            civilianReceivesImage = rules.civilianReceivesImage,

            // Text Input Settings
            operatorTextMode = rules.operatorTextMode.ToString(),

            // Operator Settings
            operatorModel = operatorBrain != null ? operatorBrain.modelName : "unknown",
            operatorTemperature = operatorBrain != null ? operatorBrain.temperature : 0f,
            operatorMaxAdviceChars = operatorBrain != null ? operatorBrain.maxAdviceChars : 0,
            operatorChatHistoryEnabled = operatorBrain != null && operatorBrain.enableChatHistory,
            snapshotWidth = operatorBrain != null ? operatorBrain.snapWidth : 0,
            snapshotHeight = operatorBrain != null ? operatorBrain.snapHeight : 0,

            // Civilian Settings (from first civilian, assuming all use same settings)
            civilianModel = GetCivilianModel(civilians),
            civilianTemperature = GetCivilianTemperature(civilians),
            civilianChatHistoryEnabled = GetCivilianChatHistoryEnabled(civilians),
            civilianCount = civilians?.Count ?? 0,

            // Civilian Visibility Settings
            visibilityRadius = rules.visibilityRadius,

            // Threat Settings
            threatMovementMode = GetThreatMovementModeString(rules.threatMovementMode),
            threatMoveProbability = rules.threatMoveProbability,

            // Simulation Settings
            useFixedScenarios = rules.useFixedScenarios,
            repetitionsPerScenario = rules.repetitionsPerScenario,
            maxEpisodes = rules.maxEpisodes,
            maxTurnsPerEpisode = rules.maxTurns,
            arriveRadius = rules.arriveRadius,
            threatRadius = rules.threatRadius,
            simulationSpeed = rules.simulationSpeed,
            mapType = rules.mapType.ToString(),
            randomWaypointNames = rules.randomWaypointNames,
            historyTrimSize = rules.maxHistoryTurns,

            // Spawn Scenarios
            scenarios = GetScenarios(rules)
        };

        string json = JsonUtility.ToJson(config, true);
        string configPath = Path.Combine(runFolder, "run_config.json");

        try
        {
            File.WriteAllText(configPath, json);
            Debug.Log($"[RunConfigLogger] Saved config to: {configPath}");
        }
        catch (Exception e)
        {
            Debug.LogError($"[RunConfigLogger] Failed to save config: {e.Message}");
        }
    }

    private static string GetCivilianModel(List<CivilianAgent> civilians)
    {
        if (civilians == null || civilians.Count == 0)
            return "unknown";

        var firstBrain = civilians[0]?.brain;
        if (firstBrain == null)
            return "unknown";

        return firstBrain.modelName;
    }

    private static float GetCivilianTemperature(List<CivilianAgent> civilians)
    {
        if (civilians == null || civilians.Count == 0)
            return 0f;

        var firstBrain = civilians[0]?.brain;
        return firstBrain?.temperature ?? 0f;
    }

    private static bool GetCivilianChatHistoryEnabled(List<CivilianAgent> civilians)
    {
        if (civilians == null || civilians.Count == 0)
            return false;

        var firstBrain = civilians[0]?.brain;
        return firstBrain?.enableChatHistory ?? false;
    }

    private static List<ScenarioConfig> GetScenarios(SimulationRules rules)
    {
        var list = new List<ScenarioConfig>();

        if (rules.scenarios == null)
            return list;

        for (int i = 0; i < rules.scenarios.Length; i++)
        {
            var scenario = rules.scenarios[i];
            if (scenario == null)
                continue;

            list.Add(new ScenarioConfig
            {
                scenarioIndex = i,
                civilianWaypoints = scenario.civilianWaypoints ?? new string[0],
                threatWaypoints = scenario.threatWaypoints ?? new string[0],
            });
        }

        return list;
    }

    private static string GetCommunicationModeString(SimulationRules.CommunicationMode mode)
    {
        switch (mode)
        {
            case SimulationRules.CommunicationMode.Broadcast:
                return "broadcast";
            case SimulationRules.CommunicationMode.NarrowcastDetailed:
                return "nc-d";
            case SimulationRules.CommunicationMode.RandomWalk:
                return "randomwalk";
            case SimulationRules.CommunicationMode.NarrowcastConcise:
            default:
                return "nc-c";
        }
    }

    private static string GetThreatMovementModeString(SimulationRules.ThreatMovementMode mode)
    {
        switch (mode)
        {
            case SimulationRules.ThreatMovementMode.Moving:
                return "moving";
            case SimulationRules.ThreatMovementMode.Static:
            default:
                return "static";
        }
    }
}
