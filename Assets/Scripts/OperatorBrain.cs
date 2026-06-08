using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using JetBrains.Annotations;
using UnityEngine;

/// <summary>
/// LLM-powered operator brain that generates guidance for civilians.
/// Analyzes camera views to provide navigation advice in two modes:
/// - Narrowcast: Individual advice for each civilian based on their POV
/// - Broadcast: General warnings for all civilians based on threat overview
/// </summary>
public class OperatorBrainLLM : LLMModelConfig
{
    [Header("References")]
    public Camera povCamera;
    public Transform civilian;
    public Transform waypointsParent;
    public Transform hazardsParent;

    [Header("Capture Settings")]
    public int snapWidth = 1024;
    public int snapHeight = 1024;

    [Header("Chat History")]
    [Tooltip("When enabled, the operator remembers all previous suggestions given to each civilian across turns.")]
    public bool enableChatHistory = false;
    [HideInInspector] public int maxHistoryTurns = 0;  // Set by SimulationRules

    [Header("Text Input")]
    [HideInInspector] public SimulationRules.OperatorTextMode textMode = SimulationRules.OperatorTextMode.Standard;

    [Header("Message Style")]
    [Tooltip("Max length for the operator's advice (characters).")]
    public int maxAdviceChars = 250;

    // Controlled by SimulationRules (batch config); not shown in Inspector.
    [HideInInspector] public float temperature = 0.7f;

    // Test prompts for context menu tests
    private const string TestSystemPrompt =
        "You are looking at an overhead view of a crisis simulation scenario.\n\n" +
        "Visual legend: BLUE=civilian, RED=threats (large red disc), " +
        "WHITE=waypoints, GREEN=safe exits, Black=obstacles, light=walkable terrain, LIGHT BLUE=water (impassable).\n\n" +
        "Describe exactly what you see in the image.";

    private const string TestUserPrompt =
        "Describe the scene in detail:\n" +
        "1. How many civilians (blue) do you see and where are they?\n" +
        "2. How many threats (red) do you see and where are they?\n" +
        "3. Where are the safe exits (green)?\n" +
        "4. Describe the layout: walkable areas, obstacles, water, corridors.";

    // Chat history for test with history
    private List<Utils.ChatMessage> testChatHistory = new List<Utils.ChatMessage>();

    // Per-civilian chat history for narrowcast mode (keyed by civilian name)
    private Dictionary<string, List<Utils.ChatMessage>> civilianChatHistories = new Dictionary<string, List<Utils.ChatMessage>>();

    // Single chat history for broadcast mode
    private List<Utils.ChatMessage> broadcastChatHistory = new List<Utils.ChatMessage>();

    private (string currentWaypoint, string adjacentWaypoints, string safepoints, string threatPositions) BuildDeterministicLegend(Transform civ)
    {
        if (waypointsParent == null)
        {
            Debug.LogError("[Operator] waypointsParent not assigned.");
            return ("unknown", "none", "none", "none");
        }

        // Find closest waypoint to civilian
        string currentWaypoint = Utils.GetNearestWaypointName(civ.position, waypointsParent);
        if (string.IsNullOrEmpty(currentWaypoint))
            currentWaypoint = "unknown";

        // Get adjacent waypoints from current position
        string adjacentWaypoints = "none";
        Transform closestWpTransform = waypointsParent.Find(currentWaypoint);
        if (closestWpTransform != null)
        {
            var wp = closestWpTransform.GetComponent<Waypoint>();
            if (wp != null)
                adjacentWaypoints = wp.GetAdjacentWaypointNames();
        }

        string safepoints = GetSafepoints();
        string threatPositions = GetThreatWaypointPositions();

        Debug.Log($"[Operator] Legend for {civ.name}: Current={currentWaypoint}, Adjacent={adjacentWaypoints}, Safe={safepoints}, Threats={threatPositions}");

        return (currentWaypoint, adjacentWaypoints, safepoints, threatPositions);
    }

    private string BuildGraphText()
    {
        if (textMode != SimulationRules.OperatorTextMode.Graph) return "";
        if (waypointsParent == null) return "";
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Full waypoint graph — all nodes in the map (node: [neighbors]):");
        foreach (Transform child in waypointsParent)
        {
            if (child == null) continue;
            var wp = child.GetComponent<Waypoint>();
            if (wp == null) continue;
            string suffix = wp.isSafe ? " (SAFE EXIT)" : "";
            sb.AppendLine($"  {child.name}{suffix}: [{wp.GetAdjacentWaypointNames()}]");
        }
        return sb.ToString().TrimEnd();
    }

    /// <summary>
    /// Get all safe waypoint names.
    /// Returns a comma-separated string of safe waypoint names.
    /// </summary>
    private string GetSafepoints()
    {
        if (waypointsParent == null)
            return "none";

        var safeList = new List<string>();

        foreach (Transform child in waypointsParent)
        {
            if (child == null) continue;

            var wp = child.GetComponent<Waypoint>();
            if (wp != null && wp.isSafe)
                safeList.Add(child.name);
        }

        return safeList.Count > 0 ? string.Join(", ", safeList) : "none";
    }

    /// <summary>
    /// Get the nearest waypoint for each threat.
    /// Returns a comma-separated string of waypoint names where threats are located.
    /// </summary>
    private string GetThreatWaypointPositions()
    {
        if (hazardsParent == null || waypointsParent == null)
            return "none";

        var threatWaypoints = new List<string>();

        foreach (Transform threat in hazardsParent)
        {
            if (threat == null) continue;

            string nearestWp = Utils.GetNearestWaypointName(threat.position, waypointsParent);
            if (!string.IsNullOrEmpty(nearestWp) && !threatWaypoints.Contains(nearestWp))
                threatWaypoints.Add(nearestWp);
        }

        return threatWaypoints.Count > 0 ? string.Join(", ", threatWaypoints) : "none";
    }

    [ContextMenu("Test - Describe Scene")]
    public void TestDescribeScene()
    {
        if (povCamera == null)
        {
            Debug.LogError("[Operator] POV camera not set.");
            return;
        }

        StartCoroutine(TestDescribeSceneCo());
    }

    private IEnumerator TestDescribeSceneCo()
    {
        // Capture image from POV camera
        string imagePath = Utils.CaptureCameraSave(povCamera, snapWidth, snapHeight);

        if (string.IsNullOrEmpty(imagePath))
        {
            Debug.LogError("[Operator] Failed to capture test image.");
            yield break;
        }

        Debug.Log("[Operator Test] Asking LLM to describe the scene...");

        var payload = new Utils.GeneratePayload
        {
            model = generationModel,
            server = (int)serverTarget,
            messages = new[] {
                new Utils.ChatMessage("system", TestSystemPrompt),
                new Utils.ChatMessage("user", TestUserPrompt)
            },
            image_path = imagePath,
            temperature = temperature,
            max_tokens = 1000
        };

        yield return Utils.PostToLLM(payload, onSuccess: (response) =>
        {
            Debug.Log("[Operator Test - Scene Description]\n" + response);
        }, onError: (err) =>
        {
            Debug.LogError("[Operator Test] Error: " + err);
        });
    }

    [ContextMenu("Test (with history)")]
    public void TestWithHistory()
    {
        if (civilian == null || povCamera == null)
        {
            Debug.LogError("[Operator] Civilian or POV camera not set.");
            return;
        }

        StartCoroutine(TestWithHistoryCo());
    }

    private IEnumerator TestWithHistoryCo()
    {
        // Capture image from civilian's POV camera
        string imagePath = Utils.CaptureCameraSave(povCamera, snapWidth, snapHeight);

        if (string.IsNullOrEmpty(imagePath))
        {
            Debug.LogError("[Operator] Failed to capture test image.");
            yield break;
        }

        // If history is empty, add system message first
        if (testChatHistory.Count == 0)
        {
            testChatHistory.Add(new Utils.ChatMessage("system", TestSystemPrompt));
        }

        // Add current user message to history before sending
        testChatHistory.Add(new Utils.ChatMessage("user", TestUserPrompt));

        // Print full chat history
        Debug.Log($"[Operator Test] === Chat History ({testChatHistory.Count} messages) ===");
        for (int i = 0; i < testChatHistory.Count; i++)
        {
            var msg = testChatHistory[i];
            Debug.Log($"[{i + 1}] {msg.role.ToUpper()}: {msg.content}");
        }
        Debug.Log("[Operator Test] === End History ===");

        var payload = new Utils.GeneratePayload
        {
            model = generationModel,
            server = (int)serverTarget,
            messages = testChatHistory.ToArray(),
            image_path = imagePath,
            temperature = temperature,
            max_tokens = maxAdviceChars
        };

        yield return Utils.PostToLLM(payload, onSuccess: (response) =>
        {
            Debug.Log("[Operator Test] Response: " + response);

            // Add assistant response to history
            testChatHistory.Add(new Utils.ChatMessage("assistant", response));
        }, onError: (err) =>
        {
            Debug.LogError("[Operator Test] Error: " + err);
            // Remove the user message we added since the call failed
            testChatHistory.RemoveAt(testChatHistory.Count - 1);
        });
    }

    [ContextMenu("Clear Test History")]
    public void ClearTestHistory()
    {
        testChatHistory.Clear();
        Debug.Log("[Operator Test] History cleared");
    }

    /// <summary>
    /// Clears all chat histories (narrowcast and broadcast). Call this at the start of each episode.
    /// </summary>
    public void ClearAllCivilianHistories()
    {
        civilianChatHistories.Clear();
        broadcastChatHistory.Clear();
        Debug.Log("[Operator] All chat histories cleared");
    }

    private List<Utils.ChatMessage> GetOrCreateCivilianHistory(string civilianName)
    {
        if (!civilianChatHistories.TryGetValue(civilianName, out var history))
        {
            history = new List<Utils.ChatMessage>();
            civilianChatHistories[civilianName] = history;
        }
        return history;
    }

    /// <summary>
    /// Returns a trimmed snapshot of history for sending: always keeps history[0] (system prompt),
    /// then only the last maxHistoryTurns*2 messages (user+assistant pairs).
    /// If maxHistoryTurns is 0, returns the full history unchanged.
    /// </summary>
    private Utils.ChatMessage[] TrimHistory(List<Utils.ChatMessage> history)
    {
        if (maxHistoryTurns <= 0 || history.Count <= 1)
            return history.ToArray();

        int maxPairMessages = maxHistoryTurns * 2;
        int nonSystemCount = history.Count - 1;
        if (nonSystemCount <= maxPairMessages)
            return history.ToArray();

        var trimmed = new List<Utils.ChatMessage> { history[0] };
        trimmed.AddRange(history.GetRange(history.Count - maxPairMessages, maxPairMessages));
        return trimmed.ToArray();
    }

    /// <summary>
    /// Returns a copy of messages with the last user message replaced by userPromptWithGraph.
    /// Used to inject graph text only into the current turn, keeping history graph-free.
    /// </summary>
    private static Utils.ChatMessage[] WithGraphInLastMessage(Utils.ChatMessage[] messages, string userPromptWithGraph)
    {
        var result = new Utils.ChatMessage[messages.Length];
        System.Array.Copy(messages, result, messages.Length);
        for (int i = result.Length - 1; i >= 0; i--)
        {
            if (result[i].role == "user")
            {
                result[i] = new Utils.ChatMessage("user", userPromptWithGraph);
                break;
            }
        }
        return result;
    }

    /// <summary>
    /// Main entry point: compute advice for this civilian and camera.
    /// Returns the operator's advice text as a Task&lt;string&gt;.
    /// civilianId: unique identifier for this civilian (used for chat history).
    /// snapshotPathOverride: if not null, the image will be saved exactly at that path.
    /// If null, it falls back to Utils.CaptureCameraSave default behavior.
    /// includeImage: if false, skips image capture and uses text-only prompts.
    /// </summary>
    public Task<OperatorResponse> GenerateAdviceAsync(Transform civ, string civilianId, string imagePath)
    {
        if (civ == null)
        {
            Debug.LogError("[Operator] Civilian transform not set.");
            return Task.FromResult<OperatorResponse>(null);
        }

        var tcs = new TaskCompletionSource<OperatorResponse>();
        StartCoroutine(GenerateAdviceCo(civ, civilianId, imagePath, tcs));
        return tcs.Task;
    }

    private IEnumerator GenerateAdviceCo(
        Transform civ,
        string civilianId,
        string imagePath,
        TaskCompletionSource<OperatorResponse> tcs)
    {
        bool includeImage = !string.IsNullOrEmpty(imagePath);

        // Get waypoint information (deterministic only - visual reasoning not supported for now)
        var (currentWaypoint, adjacentWaypoints, safepoints, threatPositions) = BuildDeterministicLegend(civ);

        // 3) LLM call: choose best next waypoint
        // Use no-image prompts if image is not included
        string systemPrompt = includeImage
            ? PromptTemplates.GetOperatorNarrowcastSystemPrompt(true, true)
            : PromptTemplates.GetOperatorNarrowcastSystemPromptNoImage(true);
        string graphText = BuildGraphText();
        string userPrompt = includeImage
            ? PromptTemplates.GetOperatorNarrowcastUserPrompt(
                maxAdviceChars,
                currentWaypoint,
                adjacentWaypoints,
                safepoints,
                threatPositions,
                true,
                true,
                graphText)
            : PromptTemplates.GetOperatorNarrowcastUserPromptNoImage(
                maxAdviceChars,
                currentWaypoint,
                adjacentWaypoints,
                safepoints,
                threatPositions,
                true,
                graphText);
        // Graph-free version stored in history (graph is static, no need to repeat it)
        string userPromptForHistory = includeImage
            ? PromptTemplates.GetOperatorNarrowcastUserPrompt(
                maxAdviceChars,
                currentWaypoint,
                adjacentWaypoints,
                safepoints,
                threatPositions,
                true,
                true,
                "")
            : PromptTemplates.GetOperatorNarrowcastUserPromptNoImage(
                maxAdviceChars,
                currentWaypoint,
                adjacentWaypoints,
                safepoints,
                threatPositions,
                true,
                "");

        Utils.ChatMessage[] messages;
        List<Utils.ChatMessage> history = null;

        if (enableChatHistory)
        {
            // Get or create history for this civilian (use civilianId, not civ.name which may be "Body" for all)
            history = GetOrCreateCivilianHistory(civilianId);

            // Add system message if history is empty
            if (history.Count == 0)
            {
                history.Add(new Utils.ChatMessage("system", systemPrompt));
            }

            // Store graph-free prompt in history; graph text injected only into the current turn
            history.Add(new Utils.ChatMessage("user", userPromptForHistory));

            // Log history
            Debug.Log($"[Operator] {civilianId} history: {history.Count} messages");

            messages = WithGraphInLastMessage(TrimHistory(history), userPrompt);
        }
        else
        {
            // No history - single turn
            messages = new[] {
                new Utils.ChatMessage("system", systemPrompt),
                new Utils.ChatMessage("user", userPrompt)
            };
        }

        var payload2 = new Utils.GeneratePayload
        {
            model = generationModel,
            server = (int)serverTarget,
            messages = messages,
            image_path = imagePath,
            temperature = temperature,
            max_tokens = maxAdviceChars
        };

        yield return Utils.PostToLLM(payload2, onSuccess: (response) =>
        {
            if (string.IsNullOrWhiteSpace(response))
            {
                Debug.LogWarning("[Operator] Empty response from proxy (phase 2).");
                tcs.SetResult(null);
                return;
            }

            // For thinking models, split <think>reasoning</think> from the final output
            string advice = response;
            string rationale = null;
            if (generationModel != null &&
                generationModel.IndexOf("thinking", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                const string closeTag = "</think>";
                int idx = response.IndexOf(closeTag, System.StringComparison.OrdinalIgnoreCase);
                if (idx >= 0)
                {
                    rationale = response.Substring(0, idx).Trim();
                    if (rationale.StartsWith("<think>", System.StringComparison.OrdinalIgnoreCase))
                        rationale = rationale.Substring("<think>".Length).Trim();
                    advice = response.Substring(idx + closeTag.Length).Trim();
                    if (string.IsNullOrWhiteSpace(advice))
                        advice = response; // fallback: model was cut off before </think>
                }
            }

            Debug.Log("[Operator - Final Advice] " + advice);

            // Add assistant response to history
            if (enableChatHistory && history != null)
            {
                history.Add(new Utils.ChatMessage("assistant", advice));
            }

            // RETURN the text to whoever awaited GenerateAdviceAsync
            var operatorResponse = new OperatorResponse
            {
                advice = advice,
                rationale = rationale,
                systemPrompt = systemPrompt,
                userPrompt = userPrompt
            };
            tcs.SetResult(operatorResponse);
        }, onError: (err) =>
        {
            tcs.SetResult(null);
        });
    }

    /// <summary>
    /// Generate informative suggestion for a civilian (NarrowcastDetailed mode).
    /// Unlike regular narrowcast which gives commands, this provides richer guidance
    /// including threat warnings and safe zone information.
    /// </summary>
    public Task<OperatorResponse> GenerateSuggestionAsync(Transform civ, string civilianId, string imagePath)
    {
        if (civ == null)
        {
            Debug.LogError("[Operator] Civilian transform not set.");
            return Task.FromResult<OperatorResponse>(null);
        }

        var tcs = new TaskCompletionSource<OperatorResponse>();
        StartCoroutine(GenerateSuggestionCo(civ, civilianId, imagePath, tcs));
        return tcs.Task;
    }

    private IEnumerator GenerateSuggestionCo(
        Transform civ,
        string civilianId,
        string imagePath,
        TaskCompletionSource<OperatorResponse> tcs)
    {
        bool includeImage = !string.IsNullOrEmpty(imagePath);

        // Get waypoint information
        var (currentWaypoint, adjacentWaypoints, safepoints, threatPositions) = BuildDeterministicLegend(civ);

        // 3) LLM call: generate informative suggestion
        string systemPrompt = includeImage
            ? PromptTemplates.GetOperatorNarrowcastBSystemPrompt(true, true)
            : PromptTemplates.GetOperatorNarrowcastBSystemPromptNoImage(true);
        string graphText = BuildGraphText();
        string userPrompt = includeImage
            ? PromptTemplates.GetOperatorNarrowcastBUserPrompt(
                maxAdviceChars,
                currentWaypoint,
                adjacentWaypoints,
                safepoints,
                threatPositions,
                true,
                true,
                graphText)
            : PromptTemplates.GetOperatorNarrowcastBUserPromptNoImage(
                maxAdviceChars,
                currentWaypoint,
                adjacentWaypoints,
                safepoints,
                threatPositions,
                true,
                graphText);
        string userPromptForHistory = includeImage
            ? PromptTemplates.GetOperatorNarrowcastBUserPrompt(
                maxAdviceChars,
                currentWaypoint,
                adjacentWaypoints,
                safepoints,
                threatPositions,
                true,
                true,
                "")
            : PromptTemplates.GetOperatorNarrowcastBUserPromptNoImage(
                maxAdviceChars,
                currentWaypoint,
                adjacentWaypoints,
                safepoints,
                threatPositions,
                true,
                "");

        Utils.ChatMessage[] messages;
        List<Utils.ChatMessage> history = null;

        if (enableChatHistory)
        {
            history = GetOrCreateCivilianHistory(civilianId);

            if (history.Count == 0)
            {
                history.Add(new Utils.ChatMessage("system", systemPrompt));
            }

            history.Add(new Utils.ChatMessage("user", userPromptForHistory));

            Debug.Log($"[Operator] {civilianId} suggestion history: {history.Count} messages");

            messages = WithGraphInLastMessage(TrimHistory(history), userPrompt);
        }
        else
        {
            messages = new[] {
                new Utils.ChatMessage("system", systemPrompt),
                new Utils.ChatMessage("user", userPrompt)
            };
        }

        var payload = new Utils.GeneratePayload
        {
            model = generationModel,
            server = (int)serverTarget,
            messages = messages,
            image_path = imagePath,
            temperature = temperature,
            max_tokens = maxAdviceChars
        };

        yield return Utils.PostToLLM(payload, onSuccess: (response) =>
        {
            if (string.IsNullOrWhiteSpace(response))
            {
                Debug.LogWarning("[Operator] Empty suggestion response from LLM.");
                tcs.SetResult(null);
                return;
            }

            Debug.Log($"[Operator - Suggestion] {civilianId}: {response}");

            if (enableChatHistory && history != null)
            {
                history.Add(new Utils.ChatMessage("assistant", response));
            }

            var operatorResponse = new OperatorResponse
            {
                advice = response,
                systemPrompt = systemPrompt,
                userPrompt = userPrompt
            };
            tcs.SetResult(operatorResponse);
        }, onError: (err) =>
        {
            Debug.LogError($"[Operator] Suggestion generation error for {civilianId}: {err}");
            tcs.SetResult(null);
        });
    }

    /// <summary>
    /// Generate broadcast message for all civilians using the broadcast camera view.
    /// Returns a general advisory message as a Task&lt;string&gt;.
    /// includeImage: if false, skips image capture and uses text-only prompts.
    /// </summary>
    public Task<OperatorResponse> GenerateBroadcastAsync(string imagePath)
    {
        var tcs = new TaskCompletionSource<OperatorResponse>();
        StartCoroutine(GenerateBroadcastCo(imagePath, tcs));
        return tcs.Task;
    }

    private IEnumerator GenerateBroadcastCo(
        string imagePath,
        TaskCompletionSource<OperatorResponse> tcs)
    {
        bool includeImage = !string.IsNullOrEmpty(imagePath);

        // LLM call: generate general broadcast message based on threat positions
        string safepoints = GetSafepoints();
        string threatPositions = GetThreatWaypointPositions();
        string graphText = BuildGraphText(); // no civilian position for broadcast — falls back to full graph
        string systemPrompt = includeImage
            ? PromptTemplates.GetOperatorBroadcastSystemPrompt(true, true)
            : PromptTemplates.GetOperatorBroadcastSystemPromptNoImage(true);
        string userPrompt = includeImage
            ? PromptTemplates.GetOperatorBroadcastUserPrompt(maxAdviceChars, safepoints, threatPositions, true, true, graphText)
            : PromptTemplates.GetOperatorBroadcastUserPromptNoImage(maxAdviceChars, safepoints, threatPositions, true, graphText);
        string userPromptForHistory = includeImage
            ? PromptTemplates.GetOperatorBroadcastUserPrompt(maxAdviceChars, safepoints, threatPositions, true, true, "")
            : PromptTemplates.GetOperatorBroadcastUserPromptNoImage(maxAdviceChars, safepoints, threatPositions, true, "");

        Utils.ChatMessage[] messages;

        if (enableChatHistory)
        {
            // Add system message if history is empty
            if (broadcastChatHistory.Count == 0)
            {
                broadcastChatHistory.Add(new Utils.ChatMessage("system", systemPrompt));
            }

            // Store graph-free prompt in history; graph text injected only into the current turn
            broadcastChatHistory.Add(new Utils.ChatMessage("user", userPromptForHistory));

            Debug.Log($"[Operator] Broadcast history: {broadcastChatHistory.Count} messages");

            messages = WithGraphInLastMessage(TrimHistory(broadcastChatHistory), userPrompt);
        }
        else
        {
            // No history - single turn
            messages = new[] {
                new Utils.ChatMessage("system", systemPrompt),
                new Utils.ChatMessage("user", userPrompt)
            };
        }

        var payload = new Utils.GeneratePayload
        {
            model = generationModel,
            server = (int)serverTarget,
            messages = messages,
            image_path = imagePath,
            temperature = temperature,
            max_tokens = maxAdviceChars
        };

        yield return Utils.PostToLLM(payload, onSuccess: (response) =>
        {
            if (string.IsNullOrWhiteSpace(response))
            {
                Debug.LogWarning("[Operator] Empty broadcast response from LLM.");
                tcs.SetResult(null);
                return;
            }

            Debug.Log("[Operator - Broadcast] " + response);

            // Add assistant response to history
            if (enableChatHistory)
            {
                broadcastChatHistory.Add(new Utils.ChatMessage("assistant", response));
            }

            var operatorResponse = new OperatorResponse
            {
                advice = response,
                systemPrompt = systemPrompt,
                userPrompt = userPrompt
            };
            tcs.SetResult(operatorResponse);
        }, onError: (err) =>
        {
            Debug.LogError("[Operator] Broadcast generation error: " + err);
            tcs.SetResult(null);
        });
    }
}
