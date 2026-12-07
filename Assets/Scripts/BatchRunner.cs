using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Configuration for batch modalities to test.
/// </summary>
[System.Serializable]
public class BatchModalityConfig
{
    [Header("Communication Modalities")]
    public bool narrowcastConcise = true;
    public bool narrowcastDetailed = false;

    public bool broadcast1 = false;
    public bool broadcast3 = false;
    public bool broadcast5 = false;

    [Tooltip("LLM-free baseline: no operator, civilians move to a random adjacent waypoint each turn.")]
    public bool randomWalk = false;

    public List<(SimulationRules.CommunicationMode mode, int interval)> GetSelectedModes()
    {
        var modes = new List<(SimulationRules.CommunicationMode, int)>();

        if (narrowcastConcise)
            modes.Add((SimulationRules.CommunicationMode.NarrowcastConcise, 1));
        if (narrowcastDetailed)
            modes.Add((SimulationRules.CommunicationMode.NarrowcastDetailed, 1));
        if (broadcast1)
            modes.Add((SimulationRules.CommunicationMode.Broadcast, 1));
        if (broadcast3)
            modes.Add((SimulationRules.CommunicationMode.Broadcast, 3));
        if (broadcast5)
            modes.Add((SimulationRules.CommunicationMode.Broadcast, 5));
        if (randomWalk)
            modes.Add((SimulationRules.CommunicationMode.RandomWalk, 1));

        return modes;
    }
}

/// <summary>
/// Configuration for batch operator temperature values to test.
/// </summary>
[System.Serializable]
public class BatchTemperatureConfig
{
    public bool t02 = false;
    public bool t07 = true;
    public bool t10 = false;

    public List<float> GetSelectedTemperatures()
    {
        var temps = new List<float>();

        if (t02) temps.Add(0.2f);
        if (t07) temps.Add(0.7f);
        if (t10) temps.Add(1.0f);

        if (temps.Count == 0)
            temps.Add(0.7f);

        return temps;
    }
}

/// <summary>
/// Configuration for batch chat history modes to test.
/// </summary>
[System.Serializable]
public class BatchHistoryConfig
{
    [Header("Operator")]
    public bool operatorWithoutHistory = false;
    public bool operatorWithHistory = true;

    [Header("Civilian")]
    public bool civilianWithoutHistory = false;
    public bool civilianWithHistory = true;

    public List<(bool operatorHistory, bool civilianHistory)> GetSelectedModes()
    {
        var modes = new List<(bool, bool)>();

        var operatorModes = new List<bool>();
        if (operatorWithoutHistory) operatorModes.Add(false);
        if (operatorWithHistory) operatorModes.Add(true);
        if (operatorModes.Count == 0) operatorModes.Add(false);

        var civilianModes = new List<bool>();
        if (civilianWithoutHistory) civilianModes.Add(false);
        if (civilianWithHistory) civilianModes.Add(true);
        if (civilianModes.Count == 0) civilianModes.Add(false);

        foreach (var opHist in operatorModes)
        {
            foreach (var civHist in civilianModes)
            {
                modes.Add((opHist, civHist));
            }
        }

        return modes;
    }
}

/// <summary>
/// Configuration for batch image input modes to test.
/// Controls whether operator/civilian receive images independently of communication mode.
/// </summary>
[System.Serializable]
public class BatchImageConfig
{
    [Header("Operator Image Input")]
    public bool operatorNoImage = false;
    public bool operatorWithImage = true;

    [Header("Civilian Image Input")]
    public bool civilianNoImage = false;
    public bool civilianWithImage = true;

    public List<(bool operatorImage, bool civilianImage)> GetSelectedModes()
    {
        var modes = new List<(bool, bool)>();

        var opModes = new List<bool>();
        if (operatorNoImage) opModes.Add(false);
        if (operatorWithImage) opModes.Add(true);
        if (opModes.Count == 0) opModes.Add(true); // default: operator with image

        var civModes = new List<bool>();
        if (civilianNoImage) civModes.Add(false);
        if (civilianWithImage) civModes.Add(true);
        if (civModes.Count == 0) civModes.Add(false); // default: civilian without image

        foreach (var op in opModes)
        {
            foreach (var civ in civModes)
            {
                modes.Add((op, civ));
            }
        }

        return modes;
    }
}

/// <summary>
/// Configuration for batch operator text input modes to test.
/// </summary>
[System.Serializable]
public class BatchTextConfig
{
    [Header("Operator Text Input")]
    public bool operatorWithText = true;
    public bool operatorWithGraph = false;

    public List<SimulationRules.OperatorTextMode> GetSelectedModes()
    {
        var modes = new List<SimulationRules.OperatorTextMode>();
        if (operatorWithText)  modes.Add(SimulationRules.OperatorTextMode.Standard);
        if (operatorWithGraph) modes.Add(SimulationRules.OperatorTextMode.Graph);
        if (modes.Count == 0)  modes.Add(SimulationRules.OperatorTextMode.Standard);
        return modes;
    }
}

/// <summary>
/// Represents a single batch configuration combination.
/// </summary>
public class BatchCombination
{
    public SimulationRules.CommunicationMode Mode;
    public int BroadcastInterval;
    public float Temperature;
    public bool OperatorHistory;
    public bool CivilianHistory;
    public bool OperatorImage;
    public bool CivilianImage;
    public SimulationRules.OperatorTextMode OperatorText;

    public override string ToString()
    {
        string modeName = Mode == SimulationRules.CommunicationMode.Broadcast
            ? $"Broadcast-{BroadcastInterval}"
            : Mode.ToString();

        string opHist = OperatorHistory ? "OpHist" : "NoOpHist";
        string civHist = CivilianHistory ? "CivHist" : "NoCivHist";
        string opImg = OperatorImage ? "OpImg" : "NoOpImg";
        string civImg = CivilianImage ? "CivImg" : "NoCivImg";
        string opTxt = OperatorText == SimulationRules.OperatorTextMode.Graph ? "Graph" : "Std";

        return $"{modeName} + T{Temperature:0.#} + {opHist} + {civHist} + {opImg} + {civImg} + {opTxt}";
    }
}

/// <summary>
/// Handles batch running of multiple simulation configurations.
/// Generates all combinations from selected modalities, visibility, temperatures, and history modes.
/// </summary>
public class BatchRunner
{
    public bool IsRunning { get; private set; }
    public int CurrentIndex { get; private set; }
    public int TotalConfigurations { get; private set; }
    public BatchCombination CurrentCombination { get; private set; }

    private readonly MonoBehaviour _coroutineHost;

    public BatchRunner(MonoBehaviour coroutineHost)
    {
        _coroutineHost = coroutineHost;
    }

    /// <summary>
    /// Callbacks for batch runner to interact with SimulationRules.
    /// </summary>
    public class BatchCallbacks
    {
        public Action<BatchCombination> OnConfigureCombination;
        public Action OnStartSimulation;
        public Func<bool> IsEpisodeComplete;
        public Func<int> GetEpisodeCount;
        public Func<int> GetMaxEpisodes;
        /// <summary>
        /// Returns the number of already-completed episodes for the current combination's run.
        /// The last incomplete episode (if any) is deleted before returning.
        /// </summary>
        public Func<int> GetCompletedEpisodeCount;
        /// <summary>Sets the episode number to resume from (resets the startFromEpisode flag).</summary>
        public Action<int> SetResumeEpisode;
    }

    /// <summary>
    /// Generate all combinations from the config sections.
    /// </summary>
    public static List<BatchCombination> GenerateCombinations(
        BatchModalityConfig modalities,
        BatchTemperatureConfig temperatures,
        BatchHistoryConfig history,
        BatchImageConfig imageConfig,
        BatchTextConfig textConfig)
    {
        var combinations = new List<BatchCombination>();

        var modes = modalities.GetSelectedModes();
        var temps = temperatures.GetSelectedTemperatures();
        var historyModes = history.GetSelectedModes();
        var imageModes = imageConfig.GetSelectedModes();
        var textModes = textConfig.GetSelectedModes();

        foreach (var (mode, interval) in modes)
        {
            foreach (var temp in temps)
            {
                foreach (var (opHist, civHist) in historyModes)
                {
                    foreach (var (opImg, civImg) in imageModes)
                    {
                        foreach (var opTxt in textModes)
                        {
                            combinations.Add(new BatchCombination
                            {
                                Mode = mode,
                                BroadcastInterval = interval,
                                Temperature = temp,
                                OperatorHistory = opHist,
                                CivilianHistory = civHist,
                                OperatorImage = opImg,
                                CivilianImage = civImg,
                                OperatorText = opTxt,
                            });
                        }
                    }
                }
            }
        }

        return combinations;
    }

    public void StartBatch(
        BatchModalityConfig modalities,
        BatchTemperatureConfig temperatures,
        BatchHistoryConfig history,
        BatchImageConfig imageConfig,
        BatchTextConfig textConfig,
        BatchCallbacks callbacks)
    {
        if (IsRunning)
        {
            Debug.LogWarning("[BatchRunner] Batch already running.");
            return;
        }

        var combinations = GenerateCombinations(modalities, temperatures, history, imageConfig, textConfig);

        if (combinations.Count == 0)
        {
            Debug.LogWarning("[BatchRunner] No combinations selected for batch run.");
            return;
        }

        _coroutineHost.StartCoroutine(BatchCoroutine(combinations, callbacks));
    }

    private IEnumerator BatchCoroutine(List<BatchCombination> combinations, BatchCallbacks callbacks)
    {
        IsRunning = true;
        TotalConfigurations = combinations.Count;

        Debug.Log($"[BatchRunner] Starting batch run with {TotalConfigurations} combinations:");
        for (int i = 0; i < combinations.Count; i++)
        {
            Debug.Log($"  {i + 1}. {combinations[i]}");
        }

        for (int i = 0; i < combinations.Count; i++)
        {
            CurrentIndex = i + 1;
            CurrentCombination = combinations[i];

            Debug.Log($"[BatchRunner] === Batch {CurrentIndex}/{TotalConfigurations}: {CurrentCombination} ===");

            // Configure this combination
            callbacks.OnConfigureCombination?.Invoke(CurrentCombination);

            // Check if this run can be skipped or resumed
            if (callbacks.GetCompletedEpisodeCount != null)
            {
                int completedEpisodes = callbacks.GetCompletedEpisodeCount.Invoke();
                int maxEpisodes = callbacks.GetMaxEpisodes();

                if (completedEpisodes >= maxEpisodes)
                {
                    Debug.Log($"[BatchRunner] Skipping {CurrentIndex}/{TotalConfigurations} — already fully completed ({completedEpisodes}/{maxEpisodes} episodes): {CurrentCombination}");
                    continue;
                }

                if (completedEpisodes > 0)
                {
                    Debug.Log($"[BatchRunner] Resuming {CurrentIndex}/{TotalConfigurations} from episode {completedEpisodes + 1} ({completedEpisodes}/{maxEpisodes} done): {CurrentCombination}");
                    callbacks.SetResumeEpisode?.Invoke(completedEpisodes + 1);
                }
            }

            // Start this run
            callbacks.OnStartSimulation?.Invoke();

            // Wait until this run is complete (all episodes done)
            while (callbacks.GetEpisodeCount() < callbacks.GetMaxEpisodes() || !callbacks.IsEpisodeComplete())
            {
                yield return new WaitForSeconds(0.5f);
            }

            // Small delay between runs
            yield return new WaitForSeconds(1f);
        }

        IsRunning = false;
        CurrentCombination = null;
        Debug.Log($"[BatchRunner] Batch run complete! Ran {TotalConfigurations} configurations.");
    }
}
