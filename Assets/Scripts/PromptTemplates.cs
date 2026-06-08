using System;

/// <summary>
/// Centralized prompt templates for LLM interactions.
/// Contains all system and user prompts for both Operator and Civilian communications.
/// All prompts support optional image input via includeImage parameter.
///
/// Shared building blocks are defined as constants at the top to ensure
/// identical wording across communication modes (Narrowcast, NarrowcastB, Broadcast).
/// </summary>
public static class PromptTemplates
{
    // ============================================================
    // SHARED BUILDING BLOCKS
    // ============================================================

    // ── Civilian ──

    private const string CIVILIAN_ROLE =
        "You are a civilian's decision-making brain in a crisis simulation.\n\n";

    private const string CIVILIAN_VISUAL_LEGEND =
        "Visual legend: BLUE=you (civilian), RED=threats (large red disc), " +
        "WHITE Text=waypoints, GREEN Text=safe exits, " +
        "Black=out of view or obstacles, light=walkable terrain, LIGHT BLUE=water (impassable).\n\n";

    private const string CIVILIAN_GOTO_RULE =
        "IMPORTANT: The ONLY valid command is \"goto\". Always use \"goto\" as the command.\n\n";

    private const string CIVILIAN_OUTPUT_FORMAT =
        "Output format: Return only JSON, no markdown, no prose.\n" +
        "{\"command\":\"goto\",\"target\":\"<waypointName>\"}\n\n";

    private const string CIVILIAN_NO_BACKTRACK =
        "Avoid returning to the waypoint you just left unless all other moves are unsafe";

    private const string CIVILIAN_RESPOND_JSON =
        "Respond with ONLY the JSON object, nothing else.";

    private const string CIVILIAN_UNIFIED_EXAMPLES =
        "Examples (narrowcast — specific command):\n" +
        "- Operator: 'Threat at 3_1! Move to 2_2 toward safe exit 0_3' → {\"command\":\"goto\",\"target\":\"2_2\"}\n" +
        "- Operator: 'Go to B to avoid the threat approaching from the east' → {\"command\":\"goto\",\"target\":\"B\"}\n" +
        "- Operator: 'Take waypoint 4_2 to slip between the two threats' → {\"command\":\"goto\",\"target\":\"4_2\"}\n" +
        "- Operator: 'You're close! Move to 17, the exit is just ahead' → {\"command\":\"goto\",\"target\":\"17\"}\n\n" +
        "Examples (broadcast — general warning, you decide):\n" +
        "- At '3_3', Operator: 'Danger zone in center area (4_2, 4_3, 5_2). SAFEST EXIT: 0_3 top-left.' → {\"command\":\"goto\",\"target\":\"2_3\"}\n" +
        "- At '10', Operator: 'Threats near 7, 8, 12. Recommended exit: 26 bottom edge. Avoid exit 23.' → {\"command\":\"goto\",\"target\":\"14\"}\n" +
        "- At 'C', Operator: 'Threats at A, B. Safest exit: G on left side.' → {\"command\":\"goto\",\"target\":\"D\"}\n\n";

    // ── Operator (narrowcast modes: NarrowcastConcise + NarrowcastDetailed) ──

    private const string OPERATOR_ROLE =
        "You are an expert emergency operator guiding a civilian to safety in a crisis scenario.\n\n";

    private const string OPERATOR_VISUAL_LEGEND =
        "Visual legend: BLUE=civilian, RED=threats (large red disc), " +
        "WHITE=waypoints, GREEN=safe exits, Black=obstacles, light=walkable terrain, LIGHT BLUE=water (impassable).\n\n";

    private const string OPERATOR_GOAL =
        "Your goal:\n" +
        "- Help the civilian reach a safe exit (green waypoint) while avoiding threats\n" +
        "- Prioritize safety over speed: avoid threats first, then guide toward safety\n" +
        "- Give ONE specific adjacent waypoint to move to next\n\n";

    private const string OPERATOR_SELECTION_CRITERIA =
        "Choose the best adjacent waypoint by:\n" +
        "1. Avoiding waypoints near threats\n" +
        "2. Moving toward the nearest safe exit\n" +
        "3. Weigh safety against progress: if a threat blocks the direct path, detour away from the exit to find a safer route. " +
        "Only push through a risky path if there is no safer alternative. " +
        "A longer safe path is better than a short dangerous one\n" +
        "4. Do not send the civilian back to the waypoint they just came from unless all other moves are unsafe\n\n";

    // ── Shared helpers ──

    private static string OperatorNarrowcastImageBlock(bool includeImage, bool includeText = true)
    {
        if (includeImage && includeText)
            return "You receive an overhead image of the situation and positional data for the civilian.\n\n" +
                   OPERATOR_VISUAL_LEGEND;
        if (includeImage && !includeText)
            return "You receive an overhead image of the situation.\n" +
                   "Use the image to identify waypoints, threats, and safe exits.\n\n" +
                   OPERATOR_VISUAL_LEGEND;
        // !includeImage
        return "You receive positional data for the civilian.\n\n";
    }

    private static string OperatorNarrowcastInstruction(bool includeImage, bool includeText = true)
    {
        if (includeImage && includeText)
            return "Analyze the image and the positional data, and guide the civilian to safety.\n\n";
        if (includeImage && !includeText)
            return "Analyze the image and guide the civilian to safety.\n\n";
        return "Guide the civilian to safety based on the position data.\n\n";
    }

    private static string PositionData(
        string currentWaypoint, string adjacentWaypoints,
        string safepoints, string threatPositions,
        bool includeText = true,
        string graphText = "")
    {
        if (!includeText) return "";
        string graph = !string.IsNullOrEmpty(graphText) ? graphText + "\n" : "";
        return $"Current position: {currentWaypoint}\n" +
               $"Adjacent waypoints: {adjacentWaypoints}\n" +
               $"Safe waypoints: {safepoints}\n" +
               $"Threat positions: {threatPositions}\n\n" +
               graph;
    }

    // ============================================================
    // CIVILIAN PROMPTS
    // ============================================================

    /// <summary>
    /// Unified system prompt for civilians — works for both narrowcast and broadcast modes.
    /// When includeImage is true, adds visual legend and limited-visibility note.
    /// </summary>
    public static string GetCivilianUnifiedSystemPrompt(bool includeImage = false)
    {
        string inputDescription = includeImage
            ? "You receive guidance from an operator, your view of the surroundings, and your positional data.\n\n" +
              CIVILIAN_VISUAL_LEGEND +
              "You have LIMITED VISIBILITY and may not see all waypoints or threats directly. " +
              "Use the operator's message alongside your view to make decisions.\n\n"
            : "You receive guidance from an operator and your positional data.\n\n";

        return
            CIVILIAN_ROLE +

            inputDescription +

            "Your task:\n" +
            "- Use the operator's message to choose your next move\n" +
            "- Choose only an adjacent waypoint\n" +
            "- " + CIVILIAN_NO_BACKTRACK + "\n\n" +

            CIVILIAN_GOTO_RULE +
            CIVILIAN_OUTPUT_FORMAT;
    }

    /// <summary>
    /// Unified user prompt for civilians — same structure for narrowcast and broadcast.
    /// Pass includeExamples=true only for the current turn (not stored in history).
    /// </summary>
    public static string GetCivilianUnifiedUserPrompt(string operatorMessage, string currentWaypoint, string adjacentWaypoints, bool includeExamples = false)
    {
        string situationalInfo = "";

        if (!string.IsNullOrEmpty(currentWaypoint))
            situationalInfo += $"Your current position: {currentWaypoint}\n";

        if (!string.IsNullOrEmpty(adjacentWaypoints))
            situationalInfo += $"Adjacent waypoints you can move to: {adjacentWaypoints}\n\n";

        string examples = includeExamples ? CIVILIAN_UNIFIED_EXAMPLES : "";

        return situationalInfo + $"Operator message: {operatorMessage}\n\n" + examples + CIVILIAN_RESPOND_JSON;
    }

    // ============================================================
    // OPERATOR PROMPTS - NARROWCAST (Individual Advice)
    // ============================================================

    /// <summary>
    /// System prompt for operator generating individual civilian advice.
    /// Provides context and visual legend (if image is included) for narrowcast guidance.
    /// </summary>
    public static string GetOperatorNarrowcastSystemPrompt(bool includeImage = true, bool includeText = true)
    {
        return
            OPERATOR_ROLE +

            OperatorNarrowcastImageBlock(includeImage, includeText) +

            OPERATOR_GOAL +

            OPERATOR_SELECTION_CRITERIA +

            "Your response must:\n" +
            "- Name the target waypoint clearly\n";
    }

    /// <summary>
    /// User prompt for operator generating advice for a specific civilian.
    /// Includes visual analysis instruction (if image) and position data.
    /// </summary>
    public static string GetOperatorNarrowcastUserPrompt(
        int maxAdviceChars,
        string currentWaypoint,
        string adjacentWaypoints,
        string safepoints,
        string threatPositions,
        bool includeImage = true,
        bool includeText = true,
        string graphText = "")
    {
        return
            OperatorNarrowcastInstruction(includeImage, includeText) +
            PositionData(currentWaypoint, adjacentWaypoints, safepoints, threatPositions, includeText, graphText) +
            $"Respond with a short instruction (under {maxAdviceChars} chars).";
    }

    // ============================================================
    // OPERATOR PROMPTS - NARROWCAST DETAILED (NC-D)
    // ============================================================

    /// <summary>
    /// System prompt for operator in NarrowcastB mode.
    /// Same base as Narrowcast but operator also informs about nearest threats and safe zones.
    /// </summary>
    public static string GetOperatorNarrowcastBSystemPrompt(bool includeImage = true, bool includeText = true)
    {
        return
            OPERATOR_ROLE +

            OperatorNarrowcastImageBlock(includeImage, includeText) +

            OPERATOR_GOAL +

            OPERATOR_SELECTION_CRITERIA +

            "Your response must:\n" +
            "- Warn about the nearest threats (skip distant ones that pose no immediate danger)\n" +
            "- Indicate the nearest and safest safe zone(s)\n" +
            "- Name the suggested target waypoint clearly\n";
    }

    /// <summary>
    /// User prompt for operator in NarrowcastB mode.
    /// Includes threat/safe zone info in the operator's response.
    /// </summary>
    public static string GetOperatorNarrowcastBUserPrompt(
        int maxAdviceChars,
        string currentWaypoint,
        string adjacentWaypoints,
        string safepoints,
        string threatPositions,
        bool includeImage = true,
        bool includeText = true,
        string graphText = "")
    {
        return
            OperatorNarrowcastInstruction(includeImage, includeText) +
            PositionData(currentWaypoint, adjacentWaypoints, safepoints, threatPositions, includeText, graphText) +
            "Structure your response in this order:\n" +
            "1. Warn about the nearest threats\n" +
            "2. Indicate the nearest safe zone(s)\n" +
            "3. End with your suggested waypoint (e.g., 'Move to X')\n\n" +
            $"Respond with a short instruction (under {maxAdviceChars} chars).";
    }

    // ============================================================
    // OPERATOR PROMPTS - BROADCAST (General Warning)
    // ============================================================

    /// <summary>
    /// System prompt for operator generating broadcast messages.
    /// Provides context for coordinating multiple civilians with general warnings.
    /// Groups threats into zones when many are present. Recommends the safest exits.
    /// </summary>
    public static string GetOperatorBroadcastSystemPrompt(bool includeImage = true, bool includeText = true)
    {
        string inputDescription;
        if (includeImage && includeText)
            inputDescription = "You receive an overhead map image and positional data (threat locations and safe exits).\n\n" +
                               "Visual legend: RED=threats (large red disc), WHITE=waypoints, GREEN=safe exits, Black=obstacles, light=walkable terrain, LIGHT BLUE=water (impassable).\n" +
                               "Note: Civilians are NOT visible in this map - you see only threats and waypoints.\n\n";
        else if (includeImage && !includeText)
            inputDescription = "You receive an overhead map image.\n" +
                               "Use the image to identify waypoints, threats, and safe exits.\n\n" +
                               "Visual legend: RED=threats (large red disc), WHITE=waypoints, GREEN=safe exits, Black=obstacles, light=walkable terrain, LIGHT BLUE=water (impassable).\n" +
                               "Note: Civilians are NOT visible in this map - you see only threats and waypoints.\n\n";
        else
            inputDescription = "You receive positional data (threat locations and safe exits).\n\n";

        return
            "You are an expert emergency operator coordinating multiple civilians in a crisis scenario.\n\n" +

            inputDescription +

            "IMPORTANT: Civilians have LIMITED VISIBILITY - they can only see waypoints near them. They may NOT see the safe exits or distant threats. You must DESCRIBE where the safe exits are located.\n\n" +

            "THREAT REPORTING:\n" +
            "- If there are only a FEW threats (1-4): list each threat individually by waypoint name.\n" +
            "- If there are MANY threats (5+): group them into DANGER ZONES by area (e.g., 'Danger zone in the central area around waypoints 30-35', 'Threats clustered along the eastern corridor near waypoints 50, 51, 53'). Mention individual waypoints only for isolated threats outside clusters.\n\n" +

            "SAFE EXIT RECOMMENDATIONS:\n" +
            "- Identify which safe exit(s) are the SAFEST to reach.\n" +
            "- If some exits are near threats, WARN civilians to avoid those exits.\n" +
            "- Clearly define the recommended exit(s) so civilians prioritize them (can also be all of the exits).";
    }

    /// <summary>
    /// User prompt for operator generating general broadcast message.
    /// Analyzes top-down view of threats and waypoints (no civilians visible).
    /// Groups threats into zones when many. Recommends safest exits.
    /// </summary>
    public static string GetOperatorBroadcastUserPrompt(int maxAdviceChars, string safepoints, string threatPositions, bool includeImage = true, bool includeText = true, string graphText = "")
    {
        string instruction;
        if (includeImage && includeText)
            instruction = "Analyze the image and the positional data, and generate ONE broadcast message.\n\n";
        else if (includeImage && !includeText)
            instruction = "Analyze the image and generate ONE broadcast message.\n\n";
        else
            instruction = "Generate a broadcast message based on the position data.\n\n";

        // Count threats to decide instruction style
        int threatCount = 0;
        if (!string.IsNullOrEmpty(threatPositions) && threatPositions != "none")
        {
            threatCount = threatPositions.Split(',').Length;
        }

        string threatInstruction;
        if (threatCount <= 4)
        {
            threatInstruction = "1. List each threat individually by waypoint name and describe its location on the map.\n";
        }
        else
        {
            threatInstruction =
                "1. Group threats into DANGER ZONES by area (e.g., 'Danger zone in the central area around waypoints 30, 32, 35'). " +
                "Only list isolated threats individually. Do NOT list every single threat waypoint - summarize clusters.\n";
        }

        string graph = includeText && !string.IsNullOrEmpty(graphText) ? graphText + "\n" : "";
        string positionBlock = includeText
            ? $"Safe waypoints: {safepoints}\n" +
              $"Threat positions: {threatPositions}\n\n" +
              graph
            : "";

        return
            instruction +
            positionBlock +
            "Your broadcast MUST include:\n" +
            threatInstruction +
            "2. Warn about exits near threats and RECOMMEND the SAFEST exit(s) and their location on the map (e.g., 'top-left corner', 'along the bottom edge')\n" +
            $"Respond with a short message (under {maxAdviceChars} chars).";
    }

    // ============================================================
    // NoImage variants (redirect to main functions with includeImage=false)
    // ============================================================

    public static string GetOperatorNarrowcastSystemPromptNoImage(bool includeText = true) => GetOperatorNarrowcastSystemPrompt(false, includeText);
    public static string GetOperatorNarrowcastUserPromptNoImage(int maxAdviceChars, string currentWaypoint, string adjacentWaypoints, string safepoints, string threatPositions, bool includeText = true, string graphText = "")
        => GetOperatorNarrowcastUserPrompt(maxAdviceChars, currentWaypoint, adjacentWaypoints, safepoints, threatPositions, false, includeText, graphText);

    public static string GetOperatorNarrowcastBSystemPromptNoImage(bool includeText = true) => GetOperatorNarrowcastBSystemPrompt(false, includeText);
    public static string GetOperatorNarrowcastBUserPromptNoImage(int maxAdviceChars, string currentWaypoint, string adjacentWaypoints, string safepoints, string threatPositions, bool includeText = true, string graphText = "")
        => GetOperatorNarrowcastBUserPrompt(maxAdviceChars, currentWaypoint, adjacentWaypoints, safepoints, threatPositions, false, includeText, graphText);

    public static string GetOperatorBroadcastSystemPromptNoImage(bool includeText = true) => GetOperatorBroadcastSystemPrompt(false, includeText);
    public static string GetOperatorBroadcastUserPromptNoImage(int maxAdviceChars, string safepoints, string threatPositions, bool includeText = true, string graphText = "")
        => GetOperatorBroadcastUserPrompt(maxAdviceChars, safepoints, threatPositions, false, includeText, graphText);

}
