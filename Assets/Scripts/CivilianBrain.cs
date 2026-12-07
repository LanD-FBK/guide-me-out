using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using UnityEngine;
using TMPro;

/// <summary>
/// LLM-powered decision-making brain for civilian agents.
/// Converts operator messages (broadcast or narrowcast) into structured movement commands.
/// Supports both image-based broadcast mode and text-based narrowcast mode.
/// </summary>
public class CivilianBrainLLM : LLMModelConfig
{
    [Header("Hook these up")]
    public SimpleAgentController agentController;   // your existing movement controller
    public Transform waypointsParent;               // parent object that holds waypoint children

    [Header("LLM Behavior")]
    [Tooltip("Temperature 0 = deterministic, higher = more creative.")]
    [Range(0f, 2f)]
    public float temperature = 0.2f;

    [Header("Chat History")]
    [Tooltip("When enabled, the civilian remembers all previous turns and decisions.")]
    public bool enableChatHistory = true;
    [HideInInspector] public int maxHistoryTurns = 0;  // Set by SimulationRules

    // Chat history for this civilian
    private List<Utils.ChatMessage> chatHistory = new List<Utils.ChatMessage>();

    /// <summary>
    /// Asks the LLM to turn the operator's natural language message
    /// into a structured BrainCommand. Returns null on error.
    /// </summary>
    public Task<CivilianResponse> GenerateCommandAsync(string operatorMessage, string imagePath = null, string currentWaypoint = null)
    {
        var tcs = new TaskCompletionSource<CivilianResponse>();

        if (string.IsNullOrWhiteSpace(operatorMessage))
        {
            Debug.LogWarning("[CivilianBrain] Empty operator message.");
            tcs.SetResult(null);
            return tcs.Task;
        }

        StartCoroutine(HandleOperatorText(operatorMessage, imagePath, currentWaypoint, tcs));
        return tcs.Task;
    }

    IEnumerator HandleOperatorText(string userText, string imagePath, string currentWaypoint, TaskCompletionSource<CivilianResponse> tcs = null)
    {
        // Get adjacent waypoints for current position
        string adjacentWaypoints = null;
        if (!string.IsNullOrEmpty(currentWaypoint) && waypointsParent != null)
        {
            // Find the current waypoint Transform
            foreach (Transform child in waypointsParent)
            {
                if (child.name.Equals(currentWaypoint, System.StringComparison.OrdinalIgnoreCase))
                {
                    var wp = child.GetComponent<Waypoint>();
                    if (wp != null)
                    {
                        adjacentWaypoints = wp.GetAdjacentWaypointNames();
                    }
                    break;
                }
            }
        }

        bool hasImage = !string.IsNullOrEmpty(imagePath);

        string systemPrompt = PromptTemplates.GetCivilianUnifiedSystemPrompt(hasImage);
        string userPrompt = PromptTemplates.GetCivilianUnifiedUserPrompt(userText, currentWaypoint, adjacentWaypoints, includeExamples: true);
        string userPromptForHistory = PromptTemplates.GetCivilianUnifiedUserPrompt(userText, currentWaypoint, adjacentWaypoints, includeExamples: false);

        Utils.ChatMessage[] messages;

        if (enableChatHistory)
        {
            // Add system message if history is empty
            if (chatHistory.Count == 0)
            {
                chatHistory.Add(new Utils.ChatMessage("system", systemPrompt));
            }

            // Store history-friendly version (no examples)
            chatHistory.Add(new Utils.ChatMessage("user", userPromptForHistory));

            Debug.Log($"[CivilianBrain] History: {chatHistory.Count} messages");

            // Inject examples only into the last (current) user message
            messages = WithExamplesInLastMessage(TrimHistory(chatHistory), userPrompt);
        }
        else
        {
            // No history - single turn always includes examples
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
            image_path = imagePath ?? "",  // Include image if provided
            temperature = temperature,
            max_tokens = 128
        };

        // Store prompts before making the call
        string finalSystemPrompt = systemPrompt;
        string finalUserPrompt = userPrompt;

        yield return Utils.PostToLLM(payload, onSuccess: (resp) =>
        {
            Debug.Log("[CivilianBrain] Raw LLM response: " + resp);
            // Split off any <think>reasoning</think> block: only the JSON is parsed and kept in history,
            // the reasoning is logged in the civilian_rationale column
            string jsonFromModel = Utils.SplitThinking(resp, out string rationale);
            if (string.IsNullOrWhiteSpace(jsonFromModel))
            {
                Debug.LogError("[Brain] Empty response from proxy.");
                tcs?.SetResult(null);
                return;
            }

            BrainCommand cmd = Utils.TryParseJson<BrainCommand>(jsonFromModel);
            Debug.Log("[CivilianBrain] Parsed command: " + (cmd));

            if (cmd == null)
            {
                string salvaged = Utils.ExtractFirstJsonObject(jsonFromModel);
                if (!string.IsNullOrEmpty(salvaged))
                    cmd = Utils.TryParseJson<BrainCommand>(salvaged);
            }

            if (cmd == null)
            {
                Debug.LogError("[Brain] Failed to parse command JSON: " + jsonFromModel);
                tcs?.SetResult(null);
                return;
            }

            // Add assistant response to history
            if (enableChatHistory)
            {
                chatHistory.Add(new Utils.ChatMessage("assistant", jsonFromModel));
            }

            if (tcs != null)
            {
                // Return command with prompts
                var civilianResponse = new CivilianResponse
                {
                    command = cmd,
                    systemPrompt = finalSystemPrompt,
                    userPrompt = finalUserPrompt,
                    rationale = rationale
                };
                tcs.SetResult(civilianResponse);
            }
            else
            {
                // Old behavior: still directly move the agent if used from UI.
                ExecuteBrainCommand(cmd);
            }
        },
        onError: (err) =>
        {
            Debug.LogError("[CivilianBrain] LLM error: " + err);
            tcs?.SetResult(null);
        });
    }


    // ---------- Execution ----------

    void ExecuteBrainCommand(BrainCommand cmd)
    {
        if (cmd.command == null)
        {
            Debug.LogWarning("[Brain] Missing 'command' field.");
            return;
        }

        string c = cmd.command.Trim().ToLowerInvariant();

        switch (c)
        {
            case "goto":
                if (string.IsNullOrWhiteSpace(cmd.target))
                {
                    Debug.LogWarning("[Brain] 'goto' requires 'target'.");
                    return;
                }
                // Let your controller handle matching/prefix logic
                agentController.ExecuteCommand("goto " + cmd.target.Trim().ToLowerInvariant());
                break;

            case "forward":
            case "left":
            case "right":
            case "stop":
                agentController.ExecuteCommand(c);
                break;

            default:
                Debug.LogWarning("[Brain] Unknown command: " + c);
                break;
        }
    }

    // ---------- Helpers ----------

    /// <summary>
    /// Returns a copy of messages with the last user message replaced by userPromptWithExamples.
    /// Examples are injected only into the current turn, not stored in history.
    /// </summary>
    private static Utils.ChatMessage[] WithExamplesInLastMessage(Utils.ChatMessage[] messages, string userPromptWithExamples)
    {
        var result = new Utils.ChatMessage[messages.Length];
        System.Array.Copy(messages, result, messages.Length);
        for (int i = result.Length - 1; i >= 0; i--)
        {
            if (result[i].role == "user")
            {
                result[i] = new Utils.ChatMessage("user", userPromptWithExamples);
                break;
            }
        }
        return result;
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
    /// Clears the chat history. Call this at the start of each episode.
    /// </summary>
    public void ClearHistory()
    {
        chatHistory.Clear();
    }

    public void SendOperatorMessage(string msg)
    {
        if (string.IsNullOrWhiteSpace(msg)) return;
        StartCoroutine(HandleOperatorText(msg, null, null, null));
    }
}
