using System.Collections.Generic;

/// <summary>
/// Generates run names based on simulation settings.
/// Format: modality-map-{opModel}-t{opTemp}+{civModel}-t{civTemp}-{opHist}-{civHist}-{opImg}-{civImg}[-graph]
/// Example: nc-c-easy_1_rand-qwen3_30b_fp8-t0.7+gemma3_27b-t0.2-ophist-civhist-opimg-nocivimg-graph
/// Broadcast example: bc-3-easy_1_rand-qwen3_30b_fp8-t0.7+gemma3_27b-t0.2-ophist-civhist-opimg-nocivimg
/// Optional trailing segments: -trm{N}, -threats{pct}, -sub10 (ScenarioSet.Subsample10)
/// RandomWalk uses a simplified name (no models): randomwalk-{map}[-random][-threats{pct}][-sub10]
/// </summary>
public static class RunNameGenerator
{
    public static string Generate(
        SimulationRules.CommunicationMode communicationMode,
        int broadcastInterval,
        SimulationRules.MapType mapType,
        bool useFixedScenarios,
        OperatorBrainLLM operatorBrain,
        CivilianBrainLLM civilianBrain,
        bool operatorReceivesImage = true,
        bool civilianReceivesImage = false,
        SimulationRules.OperatorTextMode operatorTextMode = SimulationRules.OperatorTextMode.Standard,
        bool randomWaypointNames = false,
        int maxHistoryTurns = 0,
        SimulationRules.ThreatMovementMode threatMovementMode = SimulationRules.ThreatMovementMode.Static,
        float threatMoveProbability = 0.5f,
        bool subsample10 = false)
    {
        var parts = new List<string>();

        // Modality
        switch (communicationMode)
        {
            case SimulationRules.CommunicationMode.RandomWalk:
            {
                // Simplified name — no operator or civilian model is involved
                string rwMap = mapType.ToString();
                if (randomWaypointNames)
                    rwMap += "_rand";
                string rwRandom = useFixedScenarios ? "" : "-random";
                string rwThreats = threatMovementMode == SimulationRules.ThreatMovementMode.Moving
                    ? $"-threats{(int)(threatMoveProbability * 100)}"
                    : "";
                string rwSubsample = subsample10 ? "-sub10" : "";
                return $"randomwalk-{rwMap}{rwRandom}{rwThreats}{rwSubsample}";
            }
            case SimulationRules.CommunicationMode.Broadcast:
                parts.Add($"bc-{broadcastInterval}");
                break;
            case SimulationRules.CommunicationMode.NarrowcastDetailed:
                parts.Add("nc-d");
                break;
            case SimulationRules.CommunicationMode.NarrowcastConcise:
            default:
                parts.Add("nc-c");
                break;
        }

        // Map type (add -random if not using fixed scenarios, _rand if waypoint names are non-sequential)
        string mapName = mapType.ToString();
        if (randomWaypointNames)
            mapName += "_rand";
        if (useFixedScenarios)
            parts.Add(mapName);
        else
            parts.Add($"{mapName}-random");

        // Operator model + temp and civilian model + temp joined by '+'
        string opSegment  = operatorBrain  != null ? $"{operatorBrain.modelName}-t{operatorBrain.temperature:0.#}"   : "unknown-t0";
        string civSegment = civilianBrain  != null ? $"{civilianBrain.modelName}-t{civilianBrain.temperature:0.#}"   : "unknown-t0";
        parts.Add($"{opSegment}+{civSegment}");

        // Operator History
        if (operatorBrain != null)
            parts.Add(operatorBrain.enableChatHistory ? "ophist" : "noophist");

        // Civilian History
        parts.Add(civilianBrain != null ? (civilianBrain.enableChatHistory ? "civhist" : "nocivhist") : "nocivhist");

        // Operator image input
        parts.Add(operatorReceivesImage ? "opimg" : "noopimg");

        // Civilian image input
        parts.Add(civilianReceivesImage ? "civimg" : "nocivimg");

        // Operator graph input (only flag when full graph; standard is default)
        if (operatorTextMode == SimulationRules.OperatorTextMode.Graph)
            parts.Add("graph");

        // History trim (only added when trim is active)
        if (maxHistoryTurns > 0)
            parts.Add($"trm{maxHistoryTurns}");

        // Threat movement (only flag when active)
        if (threatMovementMode == SimulationRules.ThreatMovementMode.Moving)
            parts.Add($"threats{(int)(threatMoveProbability * 100)}");

        // Scenario subsample (only flag when active)
        if (subsample10)
            parts.Add("sub10");

        return string.Join("-", parts);
    }

}
