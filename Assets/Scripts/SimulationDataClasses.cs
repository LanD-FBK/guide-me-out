using System;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Shared data classes for the civilian simulation system.
/// These classes are used to pass data between different components.
/// </summary>

// ============================================================
// AGENT TYPES
// ============================================================

/// <summary>
/// Represents a civilian agent in the simulation with all its components and state.
/// </summary>
[System.Serializable]
public class CivilianAgent
{
    public string id;
    public Transform body;           // the civilian GameObject (flattened)
    [HideInInspector] public NavMeshAgent agent;
    [HideInInspector] public CivilianBrainLLM brain;
    [HideInInspector] public SimpleAgentController controller;

    [HideInInspector] public Transform lastWaypoint;
    [HideInInspector] public bool arrivedThisTurn;
    [HideInInspector] public bool finished;
    [HideInInspector] public bool reachedSafe;
}

// ============================================================
// SCENARIO TYPES
// ============================================================

/// <summary>
/// Defines spawn positions for civilians and threats in a scenario.
/// </summary>
[System.Serializable]
public class SpawnScenario
{
    [Tooltip("Waypoint names where civilians should spawn (e.g., '2_1', '5_3')")]
    public string[] civilianWaypoints = new string[3];

    [Tooltip("Waypoint names where threats should spawn (e.g., '3_2', '1_5')")]
    public string[] threatWaypoints = new string[2];
}

// ============================================================
// LLM RESPONSE TYPES
// ============================================================

[System.Serializable]
public class BrainCommand
{
    public string command;    // "goto" | "forward" | "left" | "right" | "stop"
    public string target;     // waypoint name (for goto), optional otherwise
}

[System.Serializable]
public class CivilianResponse
{
    public BrainCommand command;
    public string systemPrompt;
    public string userPrompt;
    public string rationale;              // Civilian reasoning: <think> block (thinking models) or reasoning summary (OpenAI)
}

[System.Serializable]
public class OperatorResponse
{
    public string advice;
    public string systemPrompt;
    public string userPrompt;
    public string rationale;              // Used in TwoStepCoT and OneStepCoT modes (chain-of-thought)
    public string reasoningSystemPrompt;  // Only used in TwoStepCoT mode
    public string reasoningUserPrompt;    // Only used in TwoStepCoT mode
}