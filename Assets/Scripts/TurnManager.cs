using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Manages turn-based decision making for civilians.
/// Coordinates operator advice generation and civilian command execution.
/// </summary>
public class TurnManager
{
    private OperatorBrainLLM operatorBrain;
    private Transform waypointsParent;
    private LogPathBuilder pathBuilder;

    // Communication mode settings
    private SimulationRules.CommunicationMode communicationMode;
    private Camera sceneCamera;
    private int broadcastInterval;
    private string currentBroadcastMessage = "";

    // Image input settings
    private bool operatorReceivesImage = true;
    private bool civilianReceivesImage = false;

    // Text input settings
    private SimulationRules.OperatorTextMode operatorTextMode = SimulationRules.OperatorTextMode.Standard;

    // Partial observability settings
    private bool usePartialObservability;
    private VisibilityMask visibilityMask;

    public TurnManager(
        OperatorBrainLLM operatorBrain,
        Transform waypointsParent,
        LogPathBuilder pathBuilder,
        SimulationRules.CommunicationMode communicationMode,
        Camera sceneCamera,
        int broadcastInterval,
        bool usePartialObservability = false,
        VisibilityMask visibilityMask = null)
    {
        this.operatorBrain = operatorBrain;
        this.waypointsParent = waypointsParent;
        this.pathBuilder = pathBuilder;
        this.communicationMode = communicationMode;
        this.sceneCamera = sceneCamera;
        this.broadcastInterval = broadcastInterval;
        this.usePartialObservability = usePartialObservability;
        this.visibilityMask = visibilityMask;
    }

    /// <summary>
    /// Update communication settings if they change at runtime
    /// </summary>
    public void UpdateCommunicationSettings(SimulationRules.CommunicationMode mode, int interval, bool opReceivesImage = true, bool civReceivesImage = false, SimulationRules.OperatorTextMode opTextMode = SimulationRules.OperatorTextMode.Standard)
    {
        this.communicationMode = mode;
        this.broadcastInterval = interval;
        this.operatorReceivesImage = opReceivesImage;
        this.civilianReceivesImage = civReceivesImage;
        this.operatorTextMode = opTextMode;
    }

    /// <summary>
    /// Update partial observability settings at runtime
    /// </summary>
    public void UpdatePartialObservabilitySettings(bool enabled, VisibilityMask mask)
    {
        this.usePartialObservability = enabled;
        this.visibilityMask = mask;
    }

    /// <summary>
    /// Execute one complete turn for all active civilians.
    /// Returns arrays of advice and responses for logging.
    /// </summary>
    public async Task<TurnResult> ExecuteTurnAsync(
        int episodeCount,
        int turnCount,
        string episodeFolder,
        List<CivilianAgent> allCivilians,
        List<CivilianAgent> activeCivilians)
    {
        if (activeCivilians.Count == 0)
        {
            return new TurnResult
            {
                success = false,
                advices = new string[0],
                operatorResponses = new OperatorResponse[0],
                civilianResponses = new CivilianResponse[0]
            };
        }

        // Phase 1: Generate advice (broadcast or narrowcast)
        var adviceResult = await GenerateAdviceAsync(episodeCount, turnCount, episodeFolder, activeCivilians);
        
        if (!adviceResult.success)
            return new TurnResult { success = false };

        // Phase 2: Convert advice to commands
        var commandResult = await GenerateCommandsAsync(episodeCount, turnCount, episodeFolder, activeCivilians, adviceResult.advices);
        
        if (!commandResult.success)
            return new TurnResult { success = false };

        // Phase 3: Apply commands to civilians
        ApplyCommands(activeCivilians, commandResult.civilianResponses);

        // Return all data for logging
        return new TurnResult
        {
            success = true,
            advices = adviceResult.advices,
            operatorResponses = adviceResult.operatorResponses,
            civilianResponses = commandResult.civilianResponses
        };
    }

    // ========== Snapshot Helper Methods ==========

    // Bitmask of all per-civilian layers (Civ_1 … Civ_10)
    private static int AllCivilianLayersMask
    {
        get
        {
            int mask = 0;
            for (int i = 1; i <= 10; i++)
            {
                int l = LayerMask.NameToLayer("Civ_" + i);
                if (l >= 0) mask |= (1 << l);
            }
            return mask;
        }
    }

    /// <summary>
    /// Operator narrowcast: hide other civilians, keep threats + target civilian.
    /// </summary>
    private string CaptureOperatorNarrowcast(int civLayer, string savePath)
    {
        int originalMask = sceneCamera.cullingMask;

        sceneCamera.cullingMask = (originalMask & ~AllCivilianLayersMask) | (1 << civLayer);

        string result = Utils.CaptureCameraSaveTo(sceneCamera,
            operatorBrain.snapWidth, operatorBrain.snapHeight, savePath);

        sceneCamera.cullingMask = originalMask;
        return result;
    }

    /// <summary>
    /// Operator broadcast: hide all civilians, keep threats.
    /// </summary>
    private string CaptureOperatorBroadcast(string savePath)
    {
        int originalMask = sceneCamera.cullingMask;

        sceneCamera.cullingMask = originalMask & ~AllCivilianLayersMask;

        string result = Utils.CaptureCameraSaveTo(sceneCamera,
            operatorBrain.snapWidth, operatorBrain.snapHeight, savePath);

        sceneCamera.cullingMask = originalMask;
        return result;
    }

    /// <summary>
    /// Civilian view: hide other civilians, keep threats + this civilian.
    /// </summary>
    private string CaptureCivilianView(int civLayer, Vector3 civilianPos, string savePath)
    {
        int originalMask = sceneCamera.cullingMask;

        sceneCamera.cullingMask = (originalMask & ~AllCivilianLayersMask) | (1 << civLayer);

        if (usePartialObservability && visibilityMask != null)
        {
            visibilityMask.ActivateFor(civilianPos);
            visibilityMask.PrepareWaypointText(civilianPos, waypointsParent);
        }

        string result = Utils.CaptureCameraSaveTo(sceneCamera,
            operatorBrain.snapWidth, operatorBrain.snapHeight, savePath);

        if (usePartialObservability && visibilityMask != null)
        {
            visibilityMask.RestoreWaypointText();
            visibilityMask.Deactivate();
        }

        sceneCamera.cullingMask = originalMask;
        return result;
    }

    /// <summary>
    /// Ground truth: capture as-is (camera sees everything by default).
    /// </summary>
    public string CaptureGroundTruth(string savePath)
    {
        return Utils.CaptureCameraSaveTo(sceneCamera,
            operatorBrain.snapWidth, operatorBrain.snapHeight, savePath);
    }

    private async Task<AdviceResult> GenerateAdviceAsync(
        int episodeCount,
        int turnCount,
        string episodeFolder,
        List<CivilianAgent> activeCivilians)
    {
        // Set text mode on operator brain
        operatorBrain.textMode = operatorTextMode;

        string[] advices;
        OperatorResponse[] operatorResponses;

        switch (communicationMode)
        {
            case SimulationRules.CommunicationMode.Broadcast:
            {
                // === BROADCAST MODE ===
                var result = await GenerateBroadcastAdviceAsync(episodeCount, turnCount, episodeFolder, activeCivilians);
                advices = result.advices;
                operatorResponses = result.operatorResponses;
                break;
            }
            case SimulationRules.CommunicationMode.RandomWalk:
            {
                // === RANDOM WALK MODE — no operator LLM ===
                advices = new string[activeCivilians.Count];
                operatorResponses = new OperatorResponse[activeCivilians.Count];
                for (int i = 0; i < activeCivilians.Count; i++)
                    advices[i] = "[random]";
                break;
            }
            case SimulationRules.CommunicationMode.NarrowcastDetailed:
            {
                // === NARROWCAST DETAILED MODE ===
                var result = await GenerateNarrowcastDetailedAdviceAsync(episodeCount, turnCount, episodeFolder, activeCivilians);

                if (!result.success)
                    return new AdviceResult { success = false };

                advices = result.advices;
                operatorResponses = result.operatorResponses;
                break;
            }
            case SimulationRules.CommunicationMode.NarrowcastConcise:
            default:
            {
                // === NARROWCAST CONCISE MODE ===
                var result = await GenerateNarrowcastAdviceAsync(episodeCount, turnCount, episodeFolder, activeCivilians);

                if (!result.success)
                    return new AdviceResult { success = false };

                advices = result.advices;
                operatorResponses = result.operatorResponses;
                break;
            }
        }

        return new AdviceResult
        {
            success = true,
            advices = advices,
            operatorResponses = operatorResponses
        };
    }

    private async Task<BroadcastAdviceResult> GenerateBroadcastAdviceAsync(
        int episodeCount,
        int turnCount,
        string episodeFolder,
        List<CivilianAgent> activeCivilians)
    {
        OperatorResponse broadcastResponse = null;

        // Check if we need to update the broadcast message
        if (turnCount % broadcastInterval == 0)
        {
            Debug.Log($"[TurnManager] Generating broadcast message at turn {turnCount} (operatorReceivesImage={operatorReceivesImage})");

            // Capture broadcast view if operator receives image
            string imagePath = null;
            if (operatorReceivesImage)
            {
                string broadcastSnapshot = pathBuilder.GetBroadcastSnapshotPath(episodeFolder, turnCount);
                imagePath = CaptureOperatorBroadcast(broadcastSnapshot);
            }

            broadcastResponse = await operatorBrain.GenerateBroadcastAsync(imagePath);

            currentBroadcastMessage = broadcastResponse?.advice ?? "";
            Debug.Log($"[TurnManager] Broadcast message result: '{currentBroadcastMessage}'");
        }
        else
        {
            Debug.Log($"[TurnManager] Reusing broadcast message from previous turn: '{currentBroadcastMessage}'");
            // Create response with reused message
            broadcastResponse = new OperatorResponse
            {
                advice = currentBroadcastMessage,
                systemPrompt = "",
                userPrompt = $"REUSED FROM TURN {(turnCount - (turnCount % broadcastInterval))}"
            };
        }

        // Capture each civilian's local view (only if civilian receives image)
        var adviceList = new List<string>();
        var responseList = new List<OperatorResponse>();

        foreach (var civ in activeCivilians)
        {
            // Only capture civilian view if civilian receives image
            if (civilianReceivesImage)
            {
                string snapshotPath = pathBuilder.GetCivilianSnapshotPath(episodeFolder, civ.id, turnCount);
                CaptureCivilianView(civ.body.gameObject.layer, civ.body.position, snapshotPath);
            }

            // Each civilian gets the same broadcast message and prompts
            adviceList.Add(broadcastResponse.advice);
            responseList.Add(broadcastResponse);
        }

        return new BroadcastAdviceResult
        {
            success = true,
            advices = adviceList.ToArray(),
            operatorResponses = responseList.ToArray()
        };
    }

    private async Task<NarrowcastAdviceResult> GenerateNarrowcastAdviceAsync(
        int episodeCount,
        int turnCount,
        string episodeFolder,
        List<CivilianAgent> activeCivilians)
    {
        var adviceTasks = new List<Task<OperatorResponse>>();

        foreach (var civ in activeCivilians)
        {
            // Capture operator view (with threats) if operator receives image
            string imagePath = null;
            if (operatorReceivesImage)
            {
                string operatorSnapshotPath = pathBuilder.GetOperatorViewSnapshotPath(episodeFolder, civ.id, turnCount);
                imagePath = CaptureOperatorNarrowcast(civ.body.gameObject.layer, operatorSnapshotPath);
            }

            // Capture civilian view (without threats) if civilian receives image
            if (civilianReceivesImage)
            {
                string civilianSnapshotPath = pathBuilder.GetCivilianSnapshotPath(episodeFolder, civ.id, turnCount);
                CaptureCivilianView(civ.body.gameObject.layer, civ.body.position, civilianSnapshotPath);
            }

            adviceTasks.Add(operatorBrain.GenerateAdviceAsync(civ.body, civ.id, imagePath));
        }

        OperatorResponse[] operatorResponses;
        try
        {
            operatorResponses = await Task.WhenAll(adviceTasks);

            // Extract just the advice strings
            string[] advices = new string[operatorResponses.Length];
            for (int i = 0; i < operatorResponses.Length; i++)
            {
                advices[i] = operatorResponses[i]?.advice ?? "";
            }

            return new NarrowcastAdviceResult
            {
                success = true,
                advices = advices,
                operatorResponses = operatorResponses
            };
        }
        catch
        {
            Debug.LogWarning("[TurnManager] Error while waiting for operator advices.");
            return new NarrowcastAdviceResult { success = false };
        }
    }

    private async Task<NarrowcastAdviceResult> GenerateNarrowcastDetailedAdviceAsync(
        int episodeCount,
        int turnCount,
        string episodeFolder,
        List<CivilianAgent> activeCivilians)
    {
        var adviceTasks = new List<Task<OperatorResponse>>();

        foreach (var civ in activeCivilians)
        {
            // Capture operator view (with threats) if operator receives image
            string imagePath = null;
            if (operatorReceivesImage)
            {
                string operatorSnapshotPath = pathBuilder.GetOperatorViewSnapshotPath(episodeFolder, civ.id, turnCount);
                imagePath = CaptureOperatorNarrowcast(civ.body.gameObject.layer, operatorSnapshotPath);
            }

            // Capture civilian view (without threats) if civilian receives image
            if (civilianReceivesImage)
            {
                string civilianSnapshotPath = pathBuilder.GetCivilianSnapshotPath(episodeFolder, civ.id, turnCount);
                CaptureCivilianView(civ.body.gameObject.layer, civ.body.position, civilianSnapshotPath);
            }

            adviceTasks.Add(operatorBrain.GenerateSuggestionAsync(civ.body, civ.id, imagePath));
        }

        OperatorResponse[] operatorResponses;
        try
        {
            operatorResponses = await Task.WhenAll(adviceTasks);

            // Extract just the advice strings
            string[] advices = new string[operatorResponses.Length];
            for (int i = 0; i < operatorResponses.Length; i++)
            {
                advices[i] = operatorResponses[i]?.advice ?? "";
            }

            return new NarrowcastAdviceResult
            {
                success = true,
                advices = advices,
                operatorResponses = operatorResponses
            };
        }
        catch
        {
            Debug.LogWarning("[TurnManager] Error while waiting for operator NarrowcastDetailed advices.");
            return new NarrowcastAdviceResult { success = false };
        }
    }

    private async Task<CommandResult> GenerateCommandsAsync(
        int episodeCount,
        int turnCount,
        string episodeFolder,
        List<CivilianAgent> activeCivilians,
        string[] advices)
    {
        var commandTasks = new List<Task<CivilianResponse>>();

        for (int i = 0; i < activeCivilians.Count; i++)
        {
            var civ = activeCivilians[i];
            string advice = advices[i];

            if (string.IsNullOrWhiteSpace(advice))
            {
                Debug.LogWarning($"[TurnManager] Empty advice for civilian '{civ.id}'.");
                commandTasks.Add(Task.FromResult<CivilianResponse>(null));
            }
            else
            {
                // Build image path for this civilian (only if civilian receives image)
                string imagePath = civilianReceivesImage
                    ? pathBuilder.GetCivilianSnapshotPath(episodeFolder, civ.id, turnCount)
                    : null;

                // Determine civilian mode based on communication mode
                string currentWaypoint = Utils.GetNearestWaypointName(civ.body.position, waypointsParent);

                if (communicationMode == SimulationRules.CommunicationMode.RandomWalk)
                    commandTasks.Add(Task.FromResult(GenerateRandomCommand(civ)));
                else
                    commandTasks.Add(civ.brain.GenerateCommandAsync(advice, imagePath, currentWaypoint));
            }
        }

        CivilianResponse[] civilianResponses;
        try
        {
            civilianResponses = await Task.WhenAll(commandTasks);
            
            return new CommandResult
            {
                success = true,
                civilianResponses = civilianResponses
            };
        }
        catch
        {
            Debug.LogWarning("[TurnManager] Error while waiting for civilian commands.");
            return new CommandResult { success = false };
        }
    }

    /// <summary>
    /// RandomWalk baseline: pick a uniformly random adjacent waypoint (no LLM call).
    /// </summary>
    private CivilianResponse GenerateRandomCommand(CivilianAgent civ)
    {
        string currentWaypointName = Utils.GetNearestWaypointName(civ.body.position, waypointsParent);
        Transform wpTransform = waypointsParent.Find(currentWaypointName);
        Waypoint wp = wpTransform?.GetComponent<Waypoint>();

        BrainCommand cmd;
        if (wp != null && wp.adjacentWaypoints != null && wp.adjacentWaypoints.Count > 0)
        {
            var valid = wp.adjacentWaypoints.FindAll(w => w != null);
            if (valid.Count > 0)
            {
                var target = valid[UnityEngine.Random.Range(0, valid.Count)];
                cmd = new BrainCommand { command = "goto", target = target.name };
            }
            else
                cmd = new BrainCommand { command = "stop", target = "" };
        }
        else
            cmd = new BrainCommand { command = "stop", target = "" };

        return new CivilianResponse
        {
            command = cmd,
            systemPrompt = "[RandomWalk]",
            userPrompt = "[RandomWalk]"
        };
    }

    private void ApplyCommands(List<CivilianAgent> activeCivilians, CivilianResponse[] civilianResponses)
    {
        for (int i = 0; i < activeCivilians.Count; i++)
        {
            var civ = activeCivilians[i];
            var civilianResp = civilianResponses[i];
            var cmd = civilianResp?.command;

            if (cmd == null)
            {
                Debug.LogWarning($"[TurnManager] No valid command for civilian '{civ.id}'.");
                continue;
            }

            ApplyCommandToCivilian(civ, cmd);
        }
    }

    private void ApplyCommandToCivilian(CivilianAgent civ, BrainCommand cmd)
    {
        if (civ.controller == null || cmd == null)
            return;

        string command = (cmd.command ?? "").Trim().ToLowerInvariant();
        string target = (cmd.target ?? "").Trim();

        string finalCommand = null;

        if (command == "goto")
        {
            if (string.IsNullOrEmpty(target))
            {
                Debug.LogWarning($"[TurnManager] Goto command for '{civ.id}' missing target.");
                return;
            }
            finalCommand = "goto " + target;
        }
        else if (command == "forward" || command == "left" || command == "right" || command == "stop")
        {
            finalCommand = command;
        }
        else
        {
            Debug.LogWarning($"[TurnManager] Unknown command '{command}' for civilian '{civ.id}'.");
            return;
        }

        // Check if target is current waypoint - mark as arrived immediately
        string currentWp = Utils.GetNearestWaypointName(civ.body.position, waypointsParent);
        if (currentWp.Equals(target, System.StringComparison.OrdinalIgnoreCase))
        {
            Debug.Log($"[TurnManager] Civilian '{civ.id}' commanded to stay at current waypoint '{currentWp}'.");
            civ.arrivedThisTurn = true;  // Mark as arrived
            return;  // Don't execute the movement command
        }

        civ.controller.ExecuteCommand(finalCommand);
    }

    // ========== Result Classes ==========

    public class TurnResult
    {
        public bool success;
        public string[] advices;
        public OperatorResponse[] operatorResponses;
        public CivilianResponse[] civilianResponses;
    }

    private class AdviceResult
    {
        public bool success;
        public string[] advices;
        public OperatorResponse[] operatorResponses;
    }

    private class BroadcastAdviceResult
    {
        public bool success;
        public string[] advices;
        public OperatorResponse[] operatorResponses;
    }

    private class NarrowcastAdviceResult
    {
        public bool success;
        public string[] advices;
        public OperatorResponse[] operatorResponses;
    }

    private class CommandResult
    {
        public bool success;
        public CivilianResponse[] civilianResponses;
    }
}