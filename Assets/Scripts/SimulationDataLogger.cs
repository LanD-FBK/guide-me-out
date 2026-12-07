using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Handles all CSV logging for simulation data.
/// Manages episode logs including civilian positions, threats, advice, prompts, and image paths.
/// </summary>
public class SimulationDataLogger
{
    private string episodeCsvPath;
    private OperatorBrainLLM operatorBrain;
    private Transform waypointsParent;
    private Transform threatsParent;
    private LogPathBuilder pathBuilder;
    private TurnManager turnManager;

    public SimulationDataLogger(
        OperatorBrainLLM operatorBrain,
        Transform waypointsParent,
        Transform threatsParent,
        LogPathBuilder pathBuilder)
    {
        this.operatorBrain = operatorBrain;
        this.waypointsParent = waypointsParent;
        this.threatsParent = threatsParent;
        this.pathBuilder = pathBuilder;
    }

    public void SetTurnManager(TurnManager turnManager)
    {
        this.turnManager = turnManager;
    }

    /// <summary>
    /// Initialize CSV logging for a new episode.
    /// Creates the CSV file with headers.
    /// </summary>
    public void InitializeEpisode(string episodeFolder)
    {
        episodeCsvPath = pathBuilder.GetEpisodeCsvPath(episodeFolder);

        try
        {
            File.WriteAllText(episodeCsvPath,
                "episode,turn,entity_type,entity_id,x,y,z,state,waypoint,mode,reasoning_system_prompt,reasoning_user_prompt,rationale,operator_system_prompt,operator_user_prompt,advice,civilian_system_prompt,civilian_user_prompt,command,pov_image_path,topdown_image_path,civilian_rationale\n");
        }
        catch (Exception e)
        {
            Debug.LogError($"[DataLogger] Failed to create CSV log: {e}");
        }
    }

    /// <summary>
    /// Log data for a single turn including all civilians, threats, and prompts.
    /// </summary>
    public void LogTurnData(
        int episodeCount,
        int turnCount,
        string episodeFolder,
        SimulationRules.CommunicationMode communicationMode,
        List<CivilianAgent> allCivilians,
        List<CivilianAgent> activeCivilians,
        string[] advices,
        OperatorResponse[] operatorResponses,
        CivilianResponse[] civilianResponses)
    {
        if (string.IsNullOrEmpty(episodeCsvPath))
            return;

        // Capture top-down snapshot (ground truth view of entire scene)
        string topdownSnapshot = pathBuilder.GetTopDownSnapshotPath(episodeFolder, turnCount);

        if (turnManager != null)
        {
            turnManager.CaptureGroundTruth(topdownSnapshot);
        }
        else
        {
            Debug.LogWarning("[DataLogger] TurnManager not assigned, skipping ground truth snapshot.");
        }

        try
        {
            using (var sw = new StreamWriter(episodeCsvPath, append: true))
            {
                // Write safe waypoints ONLY at turn 0 (first in CSV)
                if (turnCount == 0)
                {
                    LogSafeWaypoints(sw, episodeCount, turnCount, topdownSnapshot);
                }

                // Write civilian rows
                LogCivilians(sw, episodeCount, turnCount, episodeFolder, communicationMode,
                    allCivilians, activeCivilians, advices, operatorResponses, civilianResponses, topdownSnapshot);
                
                // Write threat rows
                LogThreats(sw, episodeCount, turnCount, topdownSnapshot);
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[DataLogger] Failed to append to CSV log: {e}");
        }
    }

    /// <summary>
    /// Log the final state of all civilians when the episode ends.
    /// </summary>
    public void LogFinalState(
        int episodeCount,
        string episodeFolder,
        SimulationRules.CommunicationMode communicationMode,
        List<CivilianAgent> civilians)
    {
        if (string.IsNullOrEmpty(episodeCsvPath))
            return;

        // Capture final top-down snapshot
        string topdownSnapshot = pathBuilder.GetFinalTopDownSnapshotPath(episodeFolder);

        if (turnManager != null)
        {
            turnManager.CaptureGroundTruth(topdownSnapshot);
        }

        try
        {
            using (var sw = new StreamWriter(episodeCsvPath, append: true))
            {
                // Write final civilian states
                foreach (var civ in civilians)
                {
                    Vector3 pos = civ.body.position;
                    
                    // Determine final state
                    string state;
                    string civWpName;

                    if (civ.reachedSafe)
                    {
                        state = "success";
                        civWpName = Utils.GetNearestWaypointName(pos, waypointsParent);
                        Debug.Log($"[CSV FINAL] Logging {civ.id} as SUCCESS at {civWpName}");
                    }
                    else
                    {
                        state = "fail";
                        civWpName = "";
                        Debug.Log($"[CSV FINAL] Logging {civ.id} as FAIL at position {pos}");
                    }
                    
                    string mode = GetModeString(communicationMode);

                    string line =
                        $"{episodeCount}," +
                        $"final_turn," +
                        $"civilian," +
                        $"{EscapeCsv(civ.id)}," +
                        $"{pos.x:F3}," +
                        $"{pos.y:F3}," +
                        $"{pos.z:F3}," +
                        $"{EscapeCsv(state)}," +
                        $"{EscapeCsv(civWpName)}," +
                        $"{EscapeCsv(mode)}," +
                        $",,,,,,,,,," +  // Empty: reasoning(sys,user,rationale), operator(sys,user,advice), civilian(sys,user,command), pov
                        $"{EscapeCsv(topdownSnapshot)},";  // + empty civilian_rationale
                    
                    sw.WriteLine(line);
                }
                
                // Write final threat positions
                if (threatsParent != null)
                {
                    foreach (Transform threat in threatsParent)
                    {
                        if (threat == null) continue;
                        
                        Vector3 pos = threat.position;
                        
                        string line =
                            $"{episodeCount}," +
                            $"final_turn," +
                            $"threat," +
                            $"{EscapeCsv(threat.name)}," +
                            $"{pos.x:F3}," +
                            $"{pos.y:F3}," +
                            $"{pos.z:F3}," +
                            $",,,,,,,,,,,,," +  // Empty: state, waypoint, mode, reasoning(sys,user,rationale), operator(sys,user,advice), civilian(sys,user,command), pov
                            $"{EscapeCsv(topdownSnapshot)},";  // + empty civilian_rationale
                        
                        sw.WriteLine(line);
                    }
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[DataLogger] Failed to log final state: {e}");
        }
    }

    // ========== Private Helper Methods ==========

    private void LogSafeWaypoints(StreamWriter sw, int episodeCount, int turnCount, string topdownSnapshot)
    {
        if (waypointsParent == null)
            return;

        foreach (Transform wp in waypointsParent)
        {
            if (wp == null) continue;
            
            var waypointComponent = wp.GetComponent<Waypoint>();
            if (waypointComponent != null && waypointComponent.isSafe)
            {
                Vector3 pos = wp.position;
                
                string line =
                    $"{episodeCount}," +
                    $"{turnCount}," +
                    $"safepoint," +
                    $"{EscapeCsv(wp.name)}," +
                    $"{pos.x:F3}," +
                    $"{pos.y:F3}," +
                    $"{pos.z:F3}," +
                    $",,,,,,,,,,,,," +  // Empty: state, waypoint, mode, reasoning(sys,user,rationale), operator(sys,user,advice), civilian(sys,user,command), pov
                    $"{EscapeCsv(topdownSnapshot)},";  // + empty civilian_rationale
                
                sw.WriteLine(line);
            }
        }
    }

    private void LogCivilians(
        StreamWriter sw,
        int episodeCount,
        int turnCount,
        string episodeFolder,
        SimulationRules.CommunicationMode communicationMode,
        List<CivilianAgent> allCivilians,
        List<CivilianAgent> activeCivilians,
        string[] advices,
        OperatorResponse[] operatorResponses,
        CivilianResponse[] civilianResponses,
        string topdownSnapshot)
    {
        for (int i = 0; i < allCivilians.Count; i++)
        {
            var civ = allCivilians[i];

            // Get advice and prompts only if this civilian is in activeCivs
            string advice = "";
            string rationale = "";
            string command = "";
            string operatorSysPrompt = "";
            string operatorUserPrompt = "";
            string reasoningSysPrompt = "";
            string reasoningUserPrompt = "";
            string civilianSysPrompt = "";
            string civilianUserPrompt = "";
            string civilianRationale = "";

            int activeIndex = activeCivilians.IndexOf(civ);
            if (activeIndex >= 0)
            {
                if (advices != null && activeIndex < advices.Length)
                {
                    advice = advices[activeIndex];
                }

                if (operatorResponses != null && activeIndex < operatorResponses.Length && operatorResponses[activeIndex] != null)
                {
                    operatorSysPrompt = operatorResponses[activeIndex].systemPrompt ?? "";
                    operatorUserPrompt = operatorResponses[activeIndex].userPrompt ?? "";
                    rationale = operatorResponses[activeIndex].rationale ?? "";
                    reasoningSysPrompt = operatorResponses[activeIndex].reasoningSystemPrompt ?? "";
                    reasoningUserPrompt = operatorResponses[activeIndex].reasoningUserPrompt ?? "";
                }

                // Get civilian prompts and command from civilianResponses
                if (civilianResponses != null && activeIndex < civilianResponses.Length && civilianResponses[activeIndex] != null)
                {
                    civilianSysPrompt = civilianResponses[activeIndex].systemPrompt ?? "";
                    civilianUserPrompt = civilianResponses[activeIndex].userPrompt ?? "";
                    civilianRationale = civilianResponses[activeIndex].rationale ?? "";

                    // Extract command from CivilianResponse
                    if (civilianResponses[activeIndex].command != null)
                    {
                        var cmd = civilianResponses[activeIndex].command;
                        command = string.IsNullOrEmpty(cmd.target)
                            ? cmd.command
                            : $"{cmd.command} {cmd.target}";
                    }
                }
            }

            Vector3 pos = civ.body.position;

            // Determine state and waypoint based on civilian status
            string state;
            string civWpName;

            if (!civ.finished)
            {
                state = "active";
                civWpName = Utils.GetNearestWaypointName(pos, waypointsParent);
            }
            else if (civ.reachedSafe)
            {
                state = "success";
                civWpName = Utils.GetNearestWaypointName(pos, waypointsParent);
            }
            else
            {
                state = "fail";
                civWpName = "";
            }

            string mode = GetModeString(communicationMode);

            // POV image path - use operator view for narrowcast modes, civilian view for broadcast
            string povImagePath;
            if (communicationMode == SimulationRules.CommunicationMode.RandomWalk)
            {
                povImagePath = ""; // No images captured in random walk mode
            }
            else if (communicationMode == SimulationRules.CommunicationMode.Broadcast)
            {
                povImagePath = pathBuilder.GetCivilianSnapshotPath(episodeFolder, civ.id, turnCount);
            }
            else
            {
                povImagePath = pathBuilder.GetOperatorViewSnapshotPath(episodeFolder, civ.id, turnCount);
            }

            // Write civilian row (ordered by phase: reasoning → operator → civilian)
            string line =
                $"{episodeCount}," +
                $"{turnCount}," +
                $"civilian," +
                $"{EscapeCsv(civ.id)}," +
                $"{pos.x:F3}," +
                $"{pos.y:F3}," +
                $"{pos.z:F3}," +
                $"{EscapeCsv(state)}," +
                $"{EscapeCsv(civWpName)}," +
                $"{EscapeCsv(mode)}," +
                $"{EscapeCsv(reasoningSysPrompt)}," +
                $"{EscapeCsv(reasoningUserPrompt)}," +
                $"{EscapeCsv(rationale)}," +
                $"{EscapeCsv(operatorSysPrompt)}," +
                $"{EscapeCsv(operatorUserPrompt)}," +
                $"{EscapeCsv(advice)}," +
                $"{EscapeCsv(civilianSysPrompt)}," +
                $"{EscapeCsv(civilianUserPrompt)}," +
                $"{EscapeCsv(command)}," +
                $"{EscapeCsv(povImagePath)}," +
                $"{EscapeCsv(topdownSnapshot)}," +
                $"{EscapeCsv(civilianRationale)}";

            sw.WriteLine(line);
        }
    }

    private string GetModeString(SimulationRules.CommunicationMode mode)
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

    private void LogThreats(StreamWriter sw, int episodeCount, int turnCount, string topdownSnapshot)
    {
        if (threatsParent == null)
            return;

        foreach (Transform threat in threatsParent)
        {
            if (threat == null) continue;
            
            Vector3 pos = threat.position;
            
            string line =
                $"{episodeCount}," +
                $"{turnCount}," +
                $"threat," +
                $"{EscapeCsv(threat.name)}," +
                $"{pos.x:F3}," +
                $"{pos.y:F3}," +
                $"{pos.z:F3}," +
                $",,,,,,,,,,,,," +  // Empty: state, waypoint, mode, reasoning(sys,user,rationale), operator(sys,user,advice), civilian(sys,user,command), pov
                $"{EscapeCsv(topdownSnapshot)},";  // + empty civilian_rationale
            
            sw.WriteLine(line);
        }
    }

    private string EscapeCsv(string s)
    {
        if (string.IsNullOrEmpty(s))
            return "\"\"";

        // replace newlines and double quotes
        s = s.Replace("\r", " ").Replace("\n", " ");
        s = s.Replace("\"", "\"\"");

        return $"\"{s}\"";
    }

}