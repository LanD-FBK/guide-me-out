using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

/// <summary>
/// Standalone orchestrator that chains batch runs across multiple map scenes.
/// Lives in a dedicated launcher scene. Each map scene has its own SimulationRules
/// with its own Inspector settings — the launcher just loads them in sequence
/// and calls StartBatchRun().
///
/// Setup:
/// 1. Create a new empty scene (e.g. "Launcher")
/// 2. Add a GameObject with this script
/// 3. Drag your map scene assets into the scenesToRun list in the Inspector
/// 4. Press Play on the Launcher scene
/// </summary>
public class MultiSceneLauncher : MonoBehaviour
{
    [Header("Scenes to Run")]
    public bool runEasy1 = false;
    public bool runEasy2 = false;
    public bool runEasy3 = false;
    public bool runMedium1 = false;
    public bool runMedium2 = false;
    public bool runMedium3 = false;
    public bool runHard1 = false;
    public bool runHard2 = false;
    public bool runHard3 = false;

    [Header("Model Override")]
    [Tooltip("If true, the launcher overrides the model and server settings in every loaded scene.")]
    public bool overrideModelSettings = false;

    [Tooltip("Model to use for the operator brain.")]
    public LLMModelConfig.ModelType operatorModel = LLMModelConfig.ModelType.qwen3_vl_30b_instruct_fp8;
    [Tooltip("Server to route operator requests to.")]
    public LLMModelConfig.ServerTarget operatorServer = LLMModelConfig.ServerTarget.Server1;

    [Tooltip("Model to use for civilian brains.")]
    public LLMModelConfig.ModelType civilianModel = LLMModelConfig.ModelType.gemma3_27b;
    [Tooltip("Server to route civilian requests to.")]
    public LLMModelConfig.ServerTarget civilianServer = LLMModelConfig.ServerTarget.Server1;

    [Header("Threat Movement Override")]
    [Tooltip("If true, the launcher overrides threat movement settings in every loaded scene.")]
    public bool overrideThreatSettings = false;
    [Tooltip("Static: threats don't move. Moving: threats move on the waypoint graph.")]
    public SimulationRules.ThreatMovementMode threatMovementMode = SimulationRules.ThreatMovementMode.Static;
    [Range(0f, 1f), Tooltip("Probability that each threat moves on a given turn (Moving mode only).")]
    public float threatMoveProbability = 0.5f;

    [Header("History Trim Override")]
    [Tooltip("If true, the launcher overrides maxHistoryTurns in every loaded scene.")]
    public bool overrideHistoryTrim = false;
    [Tooltip("Max turns to keep in history for both operator and civilians (0 = unlimited).")]
    public int maxHistoryTurns = 5;

    [Header("Scenario Set Override")]
    [Tooltip("If true, the launcher sets the scenario set, repetitions and episode count in every loaded scene and reloads its scenarios.")]
    public bool overrideScenarioSet = false;
    [Tooltip("Subsample10 = 10 scenarios per map (2 Easy + 6 Medium + 2 Hard).")]
    public SimulationRules.ScenarioSet scenarioSet = SimulationRules.ScenarioSet.Subsample10;
    public int repetitionsPerScenario = 1;
    public int maxEpisodes = 10;

    [Header("Batch Config Override")]
    [Tooltip("If true, the launcher replaces the batch configuration (modalities, image, text, history, temperature) in every loaded scene.")]
    public bool overrideBatchConfig = false;

    [Tooltip("Communication modalities to run.")]
    public BatchModalityConfig batchModalities = new BatchModalityConfig();

    [Tooltip("Operator/civilian image input options.")]
    public BatchImageConfig batchImage = new BatchImageConfig();

    [Tooltip("Operator text/graph input options.")]
    public BatchTextConfig batchText = new BatchTextConfig();

    [Tooltip("Operator and civilian chat history options.")]
    public BatchHistoryConfig batchHistory = new BatchHistoryConfig();

    [Tooltip("Temperature values to sweep.")]
    public BatchTemperatureConfig batchTemperature = new BatchTemperatureConfig();

    [Header("Settings")]
    [Tooltip("Seconds to wait after loading a scene before starting the batch (lets Awake/Start finish).")]
    public float startDelay = 2f;

    private static readonly (string path, string label)[] AllScenes = new[]
    {
        ("Assets/Scenes/Easy_1_rand.unity",       "Easy 1 (rand)"),
        ("Assets/Scenes/Easy_2_rand.unity",       "Easy 2 (rand)"),
        ("Assets/Scenes/Easy_3_rand.unity",       "Easy 3 (rand)"),
        ("Assets/Scenes/Medium_1_rand.unity",     "Medium 1 (rand)"),
        ("Assets/Scenes/Medium_2_rand.unity",     "Medium 2 (rand)"),
        ("Assets/Scenes/Medium_3_rand.unity",     "Medium 3 (rand)"),
        ("Assets/Scenes/Hard_1_rand.unity",       "Hard 1 (rand)"),
        ("Assets/Scenes/Hard_2_rand.unity",       "Hard 2 (rand)"),
        ("Assets/Scenes/Hard_3_rand.unity",       "Hard 3 (rand)"),
    };

    private List<string> GetSelectedScenePaths()
    {
        bool[] flags =   // same order as AllScenes
        {
            runEasy1, runEasy2, runEasy3,
            runMedium1, runMedium2, runMedium3,
            runHard1, runHard2, runHard3,
        };
        var paths = new List<string>();
        for (int i = 0; i < flags.Length; i++)
        {
            if (flags[i])
                paths.Add(AllScenes[i].path);
        }
        return paths;
    }

    private void ApplyModelOverrides()
    {
        if (!overrideModelSettings) return;

        var sim = SimulationRules.Instance;
        if (sim == null) return;

        // Override operator brain
        if (sim.operatorBrain != null)
            sim.operatorBrain.SetModel(operatorModel, operatorServer);

        // Override all civilian brains
        foreach (var brain in FindObjectsByType<CivilianBrainLLM>(FindObjectsSortMode.None))
            brain.SetModel(civilianModel, civilianServer);

        Debug.Log($"[Launcher] Overrode models — operator: {operatorModel} (server {(int)operatorServer}), civilian: {civilianModel} (server {(int)civilianServer})");
    }

    private void ApplyThreatOverride()
    {
        if (!overrideThreatSettings) return;

        var sim = SimulationRules.Instance;
        if (sim == null) return;

        sim.threatMovementMode = threatMovementMode;
        sim.threatMoveProbability = threatMoveProbability;
        Debug.Log($"[Launcher] Overrode threat settings — mode: {threatMovementMode}, probability: {threatMoveProbability}");
    }

    private void ApplyHistoryTrimOverride()
    {
        if (!overrideHistoryTrim) return;

        var sim = SimulationRules.Instance;
        if (sim == null) return;

        sim.maxHistoryTurns = maxHistoryTurns;
        Debug.Log($"[Launcher] Overrode maxHistoryTurns = {maxHistoryTurns}");
    }

    private void ApplyScenarioSetOverride()
    {
        if (!overrideScenarioSet) return;

        var sim = SimulationRules.Instance;
        if (sim == null) return;

        sim.scenarioSet = scenarioSet;
        sim.repetitionsPerScenario = repetitionsPerScenario;
        sim.maxEpisodes = maxEpisodes;
        sim.LoadPredefinedScenarios();  // scenarios are serialized in the scene; reload for the new set
        Debug.Log($"[Launcher] Overrode scenarios — set: {scenarioSet}, repetitions: {repetitionsPerScenario}, episodes: {maxEpisodes}");
    }

    private void ApplyBatchConfigOverride()
    {
        if (!overrideBatchConfig) return;

        var sim = SimulationRules.Instance;
        if (sim == null) return;

        // ── Modalities ──
        sim.NarrowcastConcise  = batchModalities.narrowcastConcise;
        sim.NarrowcastDetailed = batchModalities.narrowcastDetailed;
        sim.Broadcast1         = batchModalities.broadcast1;
        sim.Broadcast3         = batchModalities.broadcast3;
        sim.Broadcast5         = batchModalities.broadcast5;
        sim.RandomWalk         = batchModalities.randomWalk;

        // ── Image input ──
        sim.OperatorNoImage   = batchImage.operatorNoImage;
        sim.OperatorWithImage = batchImage.operatorWithImage;
        sim.CivilianNoImage   = batchImage.civilianNoImage;
        sim.CivilianWithImage = batchImage.civilianWithImage;

        // ── Text / graph input ──
        sim.OperatorWithText  = batchText.operatorWithText;
        sim.OperatorWithGraph = batchText.operatorWithGraph;

        // ── History ──
        sim.OperatorNoHistory   = batchHistory.operatorWithoutHistory;
        sim.OperatorWithHistory = batchHistory.operatorWithHistory;
        sim.CivilianNoHistory   = batchHistory.civilianWithoutHistory;
        sim.CivilianWithHistory = batchHistory.civilianWithHistory;

        // ── Temperature ──
        sim.Temp02 = batchTemperature.t02;
        sim.Temp07 = batchTemperature.t07;
        sim.Temp10 = batchTemperature.t10;

        Debug.Log("[Launcher] Overrode batch config (modalities, image, history, temperature).");
    }

    private void Awake()
    {
        var scenePaths = GetSelectedScenePaths();

        if (scenePaths.Count == 0)
        {
            Debug.LogError("[Launcher] No scenes selected. Check at least one scene toggle.");
            return;
        }

        DontDestroyOnLoad(gameObject);
        StartCoroutine(RunAllScenes(scenePaths));
    }

    private IEnumerator RunAllScenes(List<string> scenePaths)
    {
        Debug.Log($"[Launcher] Starting multi-scene batch: {scenePaths.Count} scene(s) queued.");

        for (int i = 0; i < scenePaths.Count; i++)
        {
            string scenePath = scenePaths[i];

            Debug.Log($"[Launcher] === Loading scene {i + 1}/{scenePaths.Count}: {scenePath} ===");

            // Load the scene
            yield return LoadScene(scenePath);

            // Wait for SimulationRules to initialize
            yield return new WaitForSeconds(startDelay);

            var sim = SimulationRules.Instance;
            if (sim == null)
            {
                Debug.LogError($"[Launcher] No SimulationRules found in scene '{scenePath}'. Skipping.");
                continue;
            }

            // Apply overrides before starting (if enabled)
            ApplyModelOverrides();
            ApplyThreatOverride();
            ApplyHistoryTrimOverride();
            ApplyScenarioSetOverride();
            ApplyBatchConfigOverride();

            // Start the batch run with that scene's own settings
            Debug.Log($"[Launcher] Starting batch run on '{scenePath}'...");
            sim.StartBatchRun();

            // Wait for the batch to finish
            yield return WaitForBatchComplete(sim);

            Debug.Log($"[Launcher] Batch complete on '{scenePath}'.");
            yield return new WaitForSeconds(1f);
        }

        Debug.Log("[Launcher] All scenes complete!");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private IEnumerator LoadScene(string scenePath)
    {
#if UNITY_EDITOR
        // In Editor, load by asset path — no need to add scenes to Build Settings
        var parameters = new LoadSceneParameters(LoadSceneMode.Single);
        EditorSceneManager.LoadSceneInPlayMode(scenePath, parameters);
        // Wait one frame for scene to finish loading
        yield return null;
#else
        // In builds, scenes must be in Build Settings — load by name
        string sceneName = System.IO.Path.GetFileNameWithoutExtension(scenePath);
        SceneManager.LoadScene(sceneName);
        yield return null;
#endif
    }

    private IEnumerator WaitForBatchComplete(SimulationRules sim)
    {
        // Wait for batch to actually start (it may take a frame)
        yield return new WaitForSeconds(1f);

        // Poll until batch is no longer running
        while (sim != null && sim.IsBatchRunning)
        {
            yield return new WaitForSeconds(1f);
        }
    }
}
