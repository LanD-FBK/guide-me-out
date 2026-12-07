using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using System.IO;

/// <summary>
/// Core simulation manager that orchestrates the civilian evacuation scenario.
/// Manages episodes, turns, spawn scenarios, end conditions, and data logging.
/// Coordinates between operator AI, civilian AI, and the physical simulation.
/// Supports both broadcast and narrowcast communication modes.
/// </summary>
public class SimulationRules : MonoBehaviour
{
    public enum MapType { easy_1, easy_2, easy_3, medium_1, medium_2, medium_3, hard_1, hard_2, hard_3 }
    // RandomWalk is appended last to keep the serialized values of the other modes stable.
    public enum CommunicationMode { NarrowcastConcise, NarrowcastDetailed, Broadcast, RandomWalk }
    public enum ThreatMovementMode { Static, Moving }
    public enum OperatorTextMode { Standard, Graph }
    // Full: every predefined scenario of the map. Subsample10: 10 of them per map
    // (2 Easy + 6 Medium + 2 Hard), see PredefinedScenariosSubsample.cs.
    public enum ScenarioSet { Full, Subsample10 }

    [Header("References")]
    public Transform civiliansParent;
    public Transform waypointsParent;
    public Transform threatsParent;
    public OperatorBrainLLM operatorBrain;
    public Camera sceneCamera;

    [Header("Batch - Communication Modalities")]
    public bool NarrowcastConcise = true;
    public bool NarrowcastDetailed = false;

    public bool Broadcast1 = false;
    public bool Broadcast3 = false;
    public bool Broadcast5 = false;

    [Tooltip("LLM-free baseline: no operator, civilians move to a random adjacent waypoint each turn.")]
    public bool RandomWalk = false;

    [Header("Batch - Operator Image Input")]
    public bool OperatorNoImage = false;
    public bool OperatorWithImage = true;

    [Header("Batch - Operator Text Input")]
    [Tooltip("Standard: position data only (current/adjacent/safe/threat waypoints).")]
    public bool OperatorWithText = true;
    [Tooltip("Graph: the same position data plus the full waypoint graph.")]
    public bool OperatorWithGraph = false;

    [Header("Batch - Civilian Image Input")]
    public bool CivilianNoImage = false;
    public bool CivilianWithImage = true;

    [Header("Batch - Operator Temperature")]
    public bool Temp02 = false;
    public bool Temp07 = true;
    public bool Temp10 = false;

    [Header("Batch - Operator History")]
    public bool OperatorNoHistory = false;
    public bool OperatorWithHistory = true;

    [Header("Batch - Civilian History")]
    public bool CivilianNoHistory = false;
    public bool CivilianWithHistory = true;

    [Header("History Trim")]
    [Tooltip("Max turns to keep in history for both operator and civilians (0 = unlimited).")]
    public int maxHistoryTurns = 0;

    [Header("Run Name")]
    [Tooltip("If true, generates run name automatically based on settings.")]
    public bool autoGenerateRunName = true;
    [Tooltip("Map type for auto-generated run name.")]
    public MapType mapType = MapType.easy_1;
    [Tooltip("If true, appends '_rand' to the map name in the run name (for randomized waypoint naming).")]
    public bool randomWaypointNames = false;
    [Tooltip("Custom name for this simulation run. Used only if autoGenerateRunName is false.")]
    public string customRunName = "";

    [Header("Spawn Scenarios")]
    [Tooltip("If true, uses predefined spawn scenarios instead of random positions")]
    public bool useFixedScenarios = true;
    [Tooltip("Which predefined scenarios to load: all of them, or the 10-scenario subsample.")]
    public ScenarioSet scenarioSet = ScenarioSet.Full;
    [Tooltip("Array of predefined spawn scenarios")]
    public SpawnScenario[] scenarios = new SpawnScenario[20];
    [Tooltip("Number of times to repeat each scenario")]
    public int repetitionsPerScenario = 3;

    [Header("Threat Behavior")]
    [Tooltip("Static: threats don't move. Moving: threats move to a random adjacent waypoint each turn with probability threatMoveProbability.")]
    public ThreatMovementMode threatMovementMode = ThreatMovementMode.Static;
    [Range(0f, 1f), Tooltip("Probability that each threat moves on a given turn (Moving mode only).")]
    public float threatMoveProbability = 0.5f;

    [Header("Simulation Speed")]
    [Tooltip("Speed multiplier for simulation. 1 = normal speed, 2 = 2x speed, etc.")]
    [Range(0.1f, 10f)]
    public float simulationSpeed = 1f;

    [Header("Episodes")]
    public bool autoRestart = true;
    public float restartDelay = 2f;
    public int maxEpisodes = 10;
    [Tooltip("Episode number to start from (1 = normal start). Use to resume a failed run from a specific episode.")]
    public int startFromEpisode = 1;
    private int _episodeCount = 0;
    private bool _startFromApplied = false;

    [Header("Turns")]
    public bool limitTurns = true;
    public int maxTurns = 20;
    private int _turnCount = 0;

    [Header("Radii")]
    public float visibilityRadius = 60f;
    public float threatRadius = 5.0f;

    // Set by batch runner at runtime
    [HideInInspector] public CommunicationMode communicationMode = CommunicationMode.NarrowcastConcise;
    [HideInInspector] public int broadcastInterval = 3;
    [HideInInspector] public VisibilityMask visibilityMask;
    [HideInInspector] public float arriveRadius = 1.0f;
    [HideInInspector] public UnityEvent onSimulationEnded;
    [HideInInspector] public UnityEvent onSimulationFailed;
    [HideInInspector] public bool operatorReceivesImage = true;
    [HideInInspector] public bool civilianReceivesImage = false;
    [HideInInspector] public OperatorTextMode operatorTextMode = OperatorTextMode.Standard;

    private LogPathBuilder _pathBuilder = new LogPathBuilder();
    private SpawnManager _spawnManager;
    private SimulationDataLogger _dataLogger;
    private EndConditionChecker _endConditionChecker;
    private TurnManager _turnManager;
    private BatchRunner _batchRunner;
    private ConsoleLogger _consoleLogger;

    private bool _ended;
    private bool _waitingForTurnDecisions;

    // All civilians in this episode
    private readonly List<CivilianAgent> _civilians = new List<CivilianAgent>();

    // All threat movers (populated once in SetupThreats)
    private readonly List<ThreatMover> _threatMovers = new List<ThreatMover>();

    // Folders for saving data
    private string runFolder;
    private string episodeFolder;

    // ---------- Setup ----------
    public static SimulationRules Instance { get; private set; }
    public IReadOnlyList<CivilianAgent> Civilians => _civilians;
    public int EpisodeCount => _episodeCount;
    public bool IsEnded => _ended;

    void Awake()
    {
        Instance = this;

        Application.runInBackground = true;

        Time.timeScale = simulationSpeed;

        // Initialize spawn manager
        _spawnManager = new SpawnManager(waypointsParent, threatsParent);

        // Initialize data logger
        _dataLogger = new SimulationDataLogger(
            operatorBrain,
            waypointsParent,
            threatsParent,
            _pathBuilder);

        // Initialize end condition checker
        _endConditionChecker = new EndConditionChecker(
            waypointsParent,
            threatsParent,
            arriveRadius,
            threatRadius);

        // Auto-create visibility mask if none assigned
        if (visibilityMask == null)
        {
            var maskObj = new GameObject("VisibilityMaskManager");
            visibilityMask = maskObj.AddComponent<VisibilityMask>();
            visibilityMask.visibilityRadius = visibilityRadius;
            Debug.Log("[SIM] Auto-created VisibilityMask for partial observability.");
        }

        // Initialize turn manager
        _turnManager = new TurnManager(
            operatorBrain,
            waypointsParent,
            _pathBuilder,
            communicationMode,
            sceneCamera,
            broadcastInterval,
            true,
            visibilityMask);

        // Wire up turn manager for ground truth captures in logger
        _dataLogger.SetTurnManager(_turnManager);

        // Initialize batch runner
        _batchRunner = new BatchRunner(this);

        BuildCiviliansFromParent();
        SetupThreats();
        ApplyHistoryTrim();
    }

    void Update()
    {
        // Apply speed changes in real-time
        if (Time.timeScale != simulationSpeed)
            Time.timeScale = simulationSpeed;

        // Update radii if they change in Inspector
        _endConditionChecker.UpdateRadii(arriveRadius, threatRadius);

        // Update communication settings if they change in Inspector
        _turnManager.UpdateCommunicationSettings(communicationMode, broadcastInterval, operatorReceivesImage, civilianReceivesImage, operatorTextMode);

        // Update partial observability settings if they change in Inspector
        _turnManager.UpdatePartialObservabilitySettings(true, visibilityMask);
        if (visibilityMask != null)
        {
            visibilityMask.SetRadius(visibilityRadius);
        }

        if (_episodeCount > 0)
            CheckEndCondition();
    }

    void OnGUI()
    {
        // Display in top-left corner
        GUI.color = Color.white;
        GUI.skin.label.fontSize = 24;
        GUI.Label(new Rect(10, 10, 400, 30), $"Episode: {_episodeCount} / {maxEpisodes}");
        GUI.Label(new Rect(10, 40, 400, 30), $"Turn: {_turnCount} / {maxTurns}");
        GUI.Label(new Rect(10, 70, 400, 30), $"Mode: {communicationMode}");

        // Show model name
        if (operatorBrain != null)
        {
            GUI.Label(new Rect(10, 100, 400, 30), $"Model: {operatorBrain.generationModel}");
        }

        // Show batch status
        if (_batchRunner != null && _batchRunner.IsRunning)
        {
            GUI.color = Color.yellow;
            GUI.Label(new Rect(10, 130, 600, 30), $"BATCH: {_batchRunner.CurrentIndex} / {_batchRunner.TotalConfigurations}");
            if (_batchRunner.CurrentCombination != null)
            {
                GUI.Label(new Rect(10, 160, 600, 30), $"Config: {_batchRunner.CurrentCombination}");
            }
        }
    }

    void BuildCiviliansFromParent()
    {
        _civilians.Clear();

        if (civiliansParent == null)
        {
            Debug.LogError("[SIM] civiliansParent not assigned.");
            return;
        }

        foreach (Transform child in civiliansParent)
        {
            if (child == null) continue;

            var agent      = child.GetComponent<NavMeshAgent>();
            var brain      = child.GetComponent<CivilianBrainLLM>();
            var controller = child.GetComponent<SimpleAgentController>();

            if (agent == null || brain == null || controller == null)
            {
                Debug.LogWarning(
                    $"[SIM] Skipping civilian '{child.name}' (missing NavMeshAgent / CivilianBrainLLM / SimpleAgentController).");
                continue;
            }

            agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
            agent.radius = 0.1f;

            var civ = new CivilianAgent
            {
                id = child.name,
                body = child,
                agent = agent,
                brain = brain,
                controller = controller,
                lastWaypoint = null,
                arrivedThisTurn = false,
                finished = false,
                reachedSafe = false
            };

            _civilians.Add(civ);
        }

        Debug.Log($"[SIM] Registered {_civilians.Count} civilians.");
    }

    void SetupThreats()
    {
        _threatMovers.Clear();

        if (threatsParent == null) return;

        foreach (Transform threat in threatsParent)
        {
            if (threat == null) continue;

            var agent = threat.GetComponent<NavMeshAgent>();
            if (agent != null)
            {
                agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
                agent.radius = 0.1f;
            }

            var mover = threat.GetComponent<ThreatMover>();
            if (mover != null)
                _threatMovers.Add(mover);
        }

        Debug.Log($"[SIM] Configured {threatsParent.childCount} threats ({_threatMovers.Count} with ThreatMover).");
    }

    void TriggerThreats()
    {
        if (threatMovementMode != ThreatMovementMode.Moving) return;

        foreach (var mover in _threatMovers)
        {
            if (mover != null)
                mover.TakeTurn(threatMoveProbability);
        }
    }

    // ---------- Episodes ----------

    public void StartSimulation()
    {
        _ended = false;

        // Apply startFromEpisode offset on the first call
        if (!_startFromApplied && startFromEpisode > 1)
        {
            _episodeCount = startFromEpisode - 1;
            _startFromApplied = true;
            Debug.Log($"[SIM] Resuming from episode {startFromEpisode}.");
        }

        _episodeCount++;

        if (_episodeCount > maxEpisodes)
        {
            Debug.Log("[SIM] Max episodes reached. Stopping.");
            _ended = true;
            return;
        }

        // Make run folder on first episode
        if (runFolder == null || !Directory.Exists(runFolder))
        {
            CivilianBrainLLM civilianBrain = _civilians.Count > 0 ? _civilians[0].brain : null;

            string runName = autoGenerateRunName
                ? RunNameGenerator.Generate(communicationMode, broadcastInterval, mapType, useFixedScenarios, operatorBrain, civilianBrain, operatorReceivesImage, civilianReceivesImage, operatorTextMode, randomWaypointNames, maxHistoryTurns, threatMovementMode, threatMoveProbability, scenarioSet == ScenarioSet.Subsample10)
                : customRunName;
            _pathBuilder.InitializeRun(runName, communicationMode == CommunicationMode.Broadcast);
            runFolder = _pathBuilder.RunFolder;

            // Save run configuration to JSON
            RunConfigLogger.SaveConfig(runFolder, this, operatorBrain, _civilians);

            // Start console logging to run folder
            _consoleLogger = new ConsoleLogger();
            _consoleLogger.Start(runFolder);
        }

        if (_civilians.Count == 0)
        {
            Debug.LogWarning("[SIM] No civilians registered.");
            _ended = true;
            return;
        }

        _turnCount = 0;

        StartPositions();

        // Make episode folder
        episodeFolder = _pathBuilder.GetEpisodeFolder(_episodeCount);

        // Make per-civilian folders
        foreach (var civ in _civilians)
        {
            _pathBuilder.GetCivilianFolder(episodeFolder, civ.id);
        }

        // Create top-down folder
        _pathBuilder.GetTopDownFolder(episodeFolder);

        // Initialize CSV logging for this episode
        _dataLogger.InitializeEpisode(episodeFolder);

        // reset per-civilian state
        foreach (var civ in _civilians)
        {
            civ.lastWaypoint = null;
            civ.arrivedThisTurn = false;
            civ.finished = false;
            civ.reachedSafe = false;

            // Re-enable civilian GameObject for new episode
            if (civ.body != null && !civ.body.gameObject.activeSelf)
                civ.body.gameObject.SetActive(true);
        }

        // Clear chat histories for the new episode
        if (operatorBrain != null)
        {
            operatorBrain.ClearAllCivilianHistories();
        }

        // Clear civilian chat histories
        foreach (var civ in _civilians)
        {
            if (civ.brain != null)
            {
                civ.brain.ClearHistory();
            }
        }

        Debug.Log($"[SIM] Starting episode #{_episodeCount}.");

        // First turn: ask suggestions for all active civilians
        if (operatorBrain != null)
        {
            _waitingForTurnDecisions = true;
            BeginTurnForAllActiveCivilians();
        }
    }

    void StartPositions()
    {
        if (waypointsParent == null) return;

        // Update spawn manager with current settings
        _spawnManager.SetRandomWaypointNames(randomWaypointNames);

        // Use fixed scenarios if enabled
        if (useFixedScenarios)
        {
            // Calculate which scenario to use
            int scenarioIndex = (_episodeCount - 1) / repetitionsPerScenario;

            if (scenarioIndex < 0 || scenarioIndex >= scenarios.Length)
            {
                Debug.LogError($"[SIM] Episode {_episodeCount} out of range. Only {scenarios.Length} scenarios defined.");
                return;
            }

            _spawnManager.ApplyFixedScenario(_civilians, scenarios[scenarioIndex], _episodeCount, repetitionsPerScenario);
        }
        else
        {
            // Use random spawning
            _spawnManager.ApplyRandomSpawns(_civilians, _episodeCount);
        }
    }

    // ---------- Core logic ----------

    public void CheckEndCondition()
    {
        if (_ended) return;
        if (_civilians.Count == 0) return;
        if (_waitingForTurnDecisions) return;

        // 1) Process all civilian states (threats, arrivals, etc.)
        int finishedCount = _endConditionChecker.ProcessCivilianStates(_civilians);

        // 2) If every civilian is finished, end the episode
        if (finishedCount == _civilians.Count)
        {
            // Log final state before ending episode
            _dataLogger.LogFinalState(_episodeCount, episodeFolder, communicationMode, _civilians);

            bool allSafe = _endConditionChecker.DidAllCiviliansReachSafety(_civilians);

            if (allSafe)
                EndSuccess();
            else
                EndFail();

            return;
        }

        // 3) Check if all active civilians have arrived this turn
        bool allActiveArrived = _endConditionChecker.HaveAllActiveCiviliansArrived(_civilians);

        // If not all active arrived, wait for more movement
        if (!allActiveArrived)
            return;

        // 4) All active civilians have arrived => advance turn
        _turnCount++;

        if (limitTurns && _turnCount > maxTurns)
        {
            Debug.Log("[SIM] Max turns reached — FAIL.");
            EndFail();
            return;
        }

        Debug.Log($"[SIM] All active civilians arrived. Advancing to turn #{_turnCount}.");

        // Reset per-turn arrival flags now that the turn is over
        foreach (var civ in _civilians)
            civ.arrivedThisTurn = false;

        // Ask suggestions for all active civilians in parallel
        if (operatorBrain != null)
        {
            _waitingForTurnDecisions = true;
            BeginTurnForAllActiveCivilians();
        }
    }

    /// <summary>
    /// One "turn": for all non-finished civilians,
    /// 1) ask the operator for advice (in parallel),
    /// 2) ask each civilian brain to convert advice to a BrainCommand (in parallel),
    /// 3) apply all commands to their controllers.
    /// </summary>
    private async void BeginTurnForAllActiveCivilians()
    {
        if (_ended)
        {
            _waitingForTurnDecisions = false;
            return;
        }

        // Collect all active civilians
        var activeCivs = new List<CivilianAgent>();
        foreach (var civ in _civilians)
        {
            if (!civ.finished)
                activeCivs.Add(civ);
        }

        if (activeCivs.Count == 0)
        {
            _waitingForTurnDecisions = false;
            return;
        }

        // Execute the turn (advice → commands → apply)
        var turnResult = await _turnManager.ExecuteTurnAsync(
            _episodeCount,
            _turnCount,
            episodeFolder,
            _civilians,
            activeCivs);

        if (!turnResult.success)
        {
            Debug.LogWarning("[SIM] Turn execution failed.");
            _waitingForTurnDecisions = false;
            return;
        }

        // Log this turn's data
        _dataLogger.LogTurnData(
            _episodeCount,
            _turnCount,
            episodeFolder,
            communicationMode,
            _civilians,
            activeCivs,
            turnResult.advices,
            turnResult.operatorResponses,
            turnResult.civilianResponses);

        // Trigger threat movement concurrently with civilian movement
        TriggerThreats();

        _waitingForTurnDecisions = false;
    }

    // ---------- Episode end ----------

    void EndSuccess()
    {
        if (_ended) return;
        _ended = true;
        onSimulationEnded?.Invoke();

        Debug.Log("[SIM] Episode ended with SUCCESS (all civilians safe).");

        if (autoRestart)
            Invoke(nameof(StartSimulation), restartDelay);
    }

    void EndFail()
    {
        if (_ended) return;
        _ended = true;
        onSimulationFailed?.Invoke();

        Debug.Log("[SIM] Episode ended (at least one civilian failed).");

        if (autoRestart)
            Invoke(nameof(StartSimulation), restartDelay);
    }

    private void ApplyHistoryTrim()
    {
        if (operatorBrain != null)
        {
            operatorBrain.maxHistoryTurns = maxHistoryTurns;
        }

        foreach (var civ in _civilians)
        {
            if (civ.brain != null)
                civ.brain.maxHistoryTurns = maxHistoryTurns;
        }
    }

    // ---------- Batch Resume ----------

    /// <summary>
    /// Counts how many episodes are already fully present for the current combination's run folder.
    /// If the run is incomplete, deletes the last episode folder (likely crashed mid-episode)
    /// so it will be re-run cleanly.
    /// Returns the number of clean completed episodes remaining after cleanup.
    /// </summary>
    private int CountCompletedEpisodes()
    {
        if (!autoGenerateRunName) return 0;

        CivilianBrainLLM civilianBrain = _civilians.Count > 0 ? _civilians[0].brain : null;
        string runName = RunNameGenerator.Generate(
            communicationMode, broadcastInterval, mapType, useFixedScenarios,
            operatorBrain, civilianBrain,
            operatorReceivesImage, civilianReceivesImage, operatorTextMode,
            randomWaypointNames, maxHistoryTurns, threatMovementMode, threatMoveProbability, scenarioSet == ScenarioSet.Subsample10);

        string baseFolder = _pathBuilder.GetLogsBasePath();
        string expectedRunFolder = Path.Combine(baseFolder, runName);

        if (!Directory.Exists(expectedRunFolder)) return 0;

        // Count consecutive episode folders
        int count = 0;
        for (int ep = 1; ep <= maxEpisodes; ep++)
        {
            string epFolder = Path.Combine(expectedRunFolder, $"Episode_{ep:00}");
            if (Directory.Exists(epFolder))
                count = ep;
            else
                break;
        }

        if (count == 0) return 0;

        // If run is fully complete, skip it entirely
        if (count >= maxEpisodes)
        {
            Debug.Log($"[SIM] Run '{runName}' already complete ({count}/{maxEpisodes} episodes).");
            return count;
        }

        // Run is partial — delete the last episode folder (likely crashed mid-run)
        string lastEpisodeFolder = Path.Combine(expectedRunFolder, $"Episode_{count:00}");
        try
        {
            Directory.Delete(lastEpisodeFolder, recursive: true);
            Debug.Log($"[SIM] Run '{runName}': deleted incomplete episode {count} (folder: {lastEpisodeFolder}). Will resume from episode {count}.");
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[SIM] Could not delete episode folder '{lastEpisodeFolder}': {e.Message}. Resuming from episode {count} anyway.");
        }

        return count - 1; // episode `count` was deleted, so clean episodes are 1..(count-1)
    }

    /// <summary>Sets which episode to start from on the next StartSimulation call.</summary>
    public void SetResumeFromEpisode(int episode)
    {
        startFromEpisode = episode;
        _startFromApplied = false;
        Debug.Log($"[SIM] Will resume from episode {episode}.");
    }

    // ---------- Batch Run ----------

    public void StartBatchRun()
    {
        // Build config objects from inspector fields
        var modalities = new BatchModalityConfig
        {
            narrowcastConcise = NarrowcastConcise,
            narrowcastDetailed = NarrowcastDetailed,
            broadcast1 = Broadcast1,
            broadcast3 = Broadcast3,
            broadcast5 = Broadcast5,
            randomWalk = RandomWalk,
        };

        var temperatures = new BatchTemperatureConfig
        {
            t02 = Temp02,
            t07 = Temp07,
            t10 = Temp10
        };

        var history = new BatchHistoryConfig
        {
            operatorWithoutHistory = OperatorNoHistory,
            operatorWithHistory = OperatorWithHistory,
            civilianWithoutHistory = CivilianNoHistory,
            civilianWithHistory = CivilianWithHistory
        };

        var imageConfig = new BatchImageConfig
        {
            operatorWithImage = OperatorWithImage,
            operatorNoImage = OperatorNoImage,
            civilianWithImage = CivilianWithImage,
            civilianNoImage = CivilianNoImage
        };

        var textConfig = new BatchTextConfig
        {
            operatorWithText = OperatorWithText,
            operatorWithGraph = OperatorWithGraph
        };

        var callbacks = new BatchRunner.BatchCallbacks
        {
            OnConfigureCombination = ConfigureBatchCombination,
            OnStartSimulation = StartSimulation,
            IsEpisodeComplete = () => _ended,
            GetEpisodeCount = () => _episodeCount,
            GetMaxEpisodes = () => maxEpisodes,
            GetCompletedEpisodeCount = CountCompletedEpisodes,
            SetResumeEpisode = SetResumeFromEpisode
        };

        _batchRunner.StartBatch(modalities, temperatures, history, imageConfig, textConfig, callbacks);
    }

    private void ConfigureBatchCombination(BatchCombination combination)
    {
        communicationMode = combination.Mode;
        broadcastInterval = combination.BroadcastInterval;
        operatorReceivesImage = combination.OperatorImage;
        civilianReceivesImage = combination.CivilianImage;
        operatorTextMode = combination.OperatorText;

        // Set temperature and history on operator brain
        if (operatorBrain != null)
        {
            operatorBrain.temperature = combination.Temperature;
            operatorBrain.enableChatHistory = combination.OperatorHistory;
        }

        // Set history on civilian brains
        foreach (var civ in _civilians)
        {
            if (civ.brain != null)
            {
                civ.brain.enableChatHistory = combination.CivilianHistory;
            }
        }

        // Reset for new run
        _episodeCount = 0;
        runFolder = null;
        startFromEpisode = 1;
        _startFromApplied = false;

        // Update TurnManager
        _turnManager.UpdateCommunicationSettings(communicationMode, broadcastInterval, operatorReceivesImage, civilianReceivesImage, operatorTextMode);
        _turnManager.UpdatePartialObservabilitySettings(true, visibilityMask);

        // Rebuild civilians for new configuration
        BuildCiviliansFromParent();
        SetupThreats();

        // Re-apply history to rebuilt civilians
        foreach (var civ in _civilians)
        {
            if (civ.brain != null)
            {
                civ.brain.enableChatHistory = combination.CivilianHistory;
            }
        }

        ApplyHistoryTrim();
    }

    // ---------- Scenario Snapshot Utility ----------

    /// <summary>
    /// Captures a top-down snapshot of every scenario's starting positions.
    /// Saves images to: Scenarios' starting positions/{mapType}/scenario_XX.jpg
    /// Call from a UI button or ContextMenu. Requires Play mode.
    /// </summary>
    [ContextMenu("Capture Scenario Starting Positions")]
    public void CaptureScenarioStartingPositions()
    {
        StartCoroutine(CaptureAllScenariosCoroutine());
    }

    private System.Collections.IEnumerator CaptureAllScenariosCoroutine()
    {
        if (scenarios == null || scenarios.Length == 0)
        {
            Debug.LogError("[SIM] No scenarios loaded.");
            yield break;
        }

        string outputFolder = Path.Combine(Application.dataPath, "..",
            "Scenarios' starting positions", mapType.ToString());
        Directory.CreateDirectory(outputFolder);

        int snapWidth = operatorBrain != null ? operatorBrain.snapWidth : 768;
        int snapHeight = operatorBrain != null ? operatorBrain.snapHeight : 768;

        for (int i = 0; i < scenarios.Length; i++)
        {
            // Spawn entities at scenario positions
            _spawnManager.ApplyFixedScenario(_civilians, scenarios[i], i + 1, 1);

            // Wait two frames so the scene renders with new positions
            yield return null;
            yield return null;

            // Capture top-down snapshot
            string path = Path.Combine(outputFolder, $"scenario_{i:D2}.jpg");
            Utils.CaptureCameraSaveTo(sceneCamera, snapWidth, snapHeight, path);

            Debug.Log($"[SIM] Captured scenario {i:D2} → {path}");
        }

        Debug.Log($"[SIM] Done: {scenarios.Length} scenario snapshots saved to {outputFolder}");
    }

    // ---------- Predefined Scenarios ----------

    private MapType _lastMapType = (MapType)(-1);
    private ScenarioSet _lastScenarioSet;

    void OnValidate()
    {
        if (_lastMapType != mapType || _lastScenarioSet != scenarioSet)
        {
            _lastMapType = mapType;
            _lastScenarioSet = scenarioSet;
            LoadPredefinedScenarios();
        }
    }

    [ContextMenu("Reload Predefined Scenarios")]
    public void LoadPredefinedScenarios()
    {
        scenarios = scenarioSet == ScenarioSet.Subsample10
            ? PredefinedScenariosSubsample.GetScenariosForMap(mapType)
            : PredefinedScenarios.GetScenariosForMap(mapType);
        Debug.Log($"[SIM] Loaded {scenarios.Length} predefined scenarios for {mapType} map (set: {scenarioSet}).");
    }

    /// <summary>
    /// Whether a batch run is currently in progress. Used by MultiSceneLauncher.
    /// </summary>
    public bool IsBatchRunning => _batchRunner != null && _batchRunner.IsRunning;

    void OnDestroy()
    {
        _consoleLogger?.Dispose();
    }
}
