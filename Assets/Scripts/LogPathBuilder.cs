using System.IO;
using UnityEngine;

/// <summary>
/// Centralized management of log file paths for simulation data.
/// Handles creation of run folders, episode folders, and snapshot paths.
/// </summary>
public class LogPathBuilder
{
    public string RunFolder { get; private set; }
    
    /// <summary>
    /// Initialize the run folder structure.
    /// Call this once at the start of the first episode.
    /// </summary>
    /// <param name="customName">Custom run name (optional). If empty, uses timestamp.</param>
    /// <param name="isBroadcast">Whether this is a broadcast or narrowcast run.</param>
    public void InitializeRun(string customName, bool isBroadcast)
    {
        string baseFolder = GetLogsBasePath();
        Directory.CreateDirectory(baseFolder);
        Debug.Log($"[LogPathBuilder] Logs base path: {baseFolder}");
        
        string modePrefix = isBroadcast ? "BROADCAST" : "NARROWCAST";

        if (!string.IsNullOrWhiteSpace(customName))
            RunFolder = Path.Combine(baseFolder, customName);
        else
            RunFolder = Path.Combine(baseFolder, $"Run_{modePrefix}_{System.DateTime.UtcNow:yyyyMMdd_HHmmss}");
            
        Directory.CreateDirectory(RunFolder);
        Debug.Log($"[LogPathBuilder] Created run folder ({modePrefix}): {RunFolder}");
    }
    
    /// <summary>
    /// Get the folder path for a specific episode.
    /// Creates the folder if it doesn't exist.
    /// </summary>
    public string GetEpisodeFolder(int episodeNum)
    {
        string folder = Path.Combine(RunFolder, $"Episode_{episodeNum:00}");
        Directory.CreateDirectory(folder);
        return folder;
    }
    
    /// <summary>
    /// Get the folder path for a civilian's own POV within an episode.
    /// This is the civilian's actual view (no threats visible).
    /// Used in NarrowcastB mode for civilian's decision-making view.
    /// Creates the folder if it doesn't exist.
    /// </summary>
    public string GetCivilianFolder(string episodeFolder, string civilianId)
    {
        string folder = Path.Combine(episodeFolder, $"{civilianId}_pov");
        Directory.CreateDirectory(folder);
        return folder;
    }
    
    /// <summary>
    /// Get the top-down camera folder path.
    /// Creates the folder if it doesn't exist.
    /// </summary>
    public string GetTopDownFolder(string episodeFolder)
    {
        string folder = Path.Combine(episodeFolder, "topdown");
        Directory.CreateDirectory(folder);
        return folder;
    }
    
    /// <summary>
    /// Get the broadcast camera folder path (operator's broadcast view).
    /// Creates the folder if it doesn't exist.
    /// </summary>
    public string GetBroadcastFolder(string episodeFolder)
    {
        string folder = Path.Combine(episodeFolder, "broadcast_operator_view");
        Directory.CreateDirectory(folder);
        return folder;
    }
    
    /// <summary>
    /// Get the path for a civilian's POV snapshot at a specific turn.
    /// </summary>
    public string GetCivilianSnapshotPath(string episodeFolder, string civilianId, int turn)
    {
        string civFolder = GetCivilianFolder(episodeFolder, civilianId);
        return Path.Combine(civFolder, $"turn_{turn:000}.jpg");
    }

    /// <summary>
    /// Get the folder path for operator views of a specific civilian.
    /// Used in NarrowcastB mode where operator and civilian see different views.
    /// Creates the folder if it doesn't exist.
    /// </summary>
    public string GetOperatorViewFolder(string episodeFolder, string civilianId)
    {
        string folder = Path.Combine(episodeFolder, $"{civilianId}_operator_view");
        Directory.CreateDirectory(folder);
        return folder;
    }

    /// <summary>
    /// Get the path for an operator's view of a civilian at a specific turn.
    /// This view includes threats, while the civilian's view does not.
    /// </summary>
    public string GetOperatorViewSnapshotPath(string episodeFolder, string civilianId, int turn)
    {
        string opFolder = GetOperatorViewFolder(episodeFolder, civilianId);
        return Path.Combine(opFolder, $"turn_{turn:000}.jpg");
    }
    
    /// <summary>
    /// Get the path for a top-down snapshot at a specific turn.
    /// </summary>
    public string GetTopDownSnapshotPath(string episodeFolder, int turn)
    {
        string topdownFolder = GetTopDownFolder(episodeFolder);
        return Path.Combine(topdownFolder, $"turn_{turn:000}.jpg");
    }
    
    /// <summary>
    /// Get the path for a broadcast camera snapshot at a specific turn.
    /// </summary>
    public string GetBroadcastSnapshotPath(string episodeFolder, int turn)
    {
        string broadcastFolder = GetBroadcastFolder(episodeFolder);
        return Path.Combine(broadcastFolder, $"turn_{turn:000}.jpg");
    }
    
    /// <summary>
    /// Get the path for the final top-down snapshot.
    /// </summary>
    public string GetFinalTopDownSnapshotPath(string episodeFolder)
    {
        string topdownFolder = GetTopDownFolder(episodeFolder);
        return Path.Combine(topdownFolder, "turn_final.jpg");
    }
    
    /// <summary>
    /// Get the CSV log file path for an episode.
    /// </summary>
    public string GetEpisodeCsvPath(string episodeFolder)
    {
        return Path.Combine(episodeFolder, "episode_log.csv");
    }

    /// <summary>
    /// Get the base path for logs, handling Editor vs Build differences.
    /// In Editor: project_folder/Logs
    /// In Build: same_folder_as_build/Logs (logs are saved next to the executable)
    /// </summary>
    public string GetLogsBasePath()
    {
#if UNITY_EDITOR
        // In Editor: use project folder
        return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs"));
#else
        // In Build: use the folder containing the executable/app
        string executableFolder = GetExecutableFolder();
        return Path.GetFullPath(Path.Combine(executableFolder, "Logs"));
#endif
    }

#if !UNITY_EDITOR
    /// <summary>
    /// Get the folder containing the executable.
    /// Handles macOS .app bundles and Windows .exe differently.
    /// </summary>
    private string GetExecutableFolder()
    {
        string dataPath = Application.dataPath;

        // macOS: dataPath is .../MyApp.app/Contents/Resources/Data
        // We need to get to .../MyApp.app's parent folder
        if (dataPath.Contains(".app"))
        {
            // Find the .app and get its parent directory
            int appIndex = dataPath.IndexOf(".app");
            string appPath = dataPath.Substring(0, appIndex + 4); // Include ".app"
            return Path.GetDirectoryName(appPath); // Folder containing the .app
        }

        // Windows: dataPath is .../MyApp_Data
        // Parent folder contains the .exe
        return Path.GetDirectoryName(dataPath);
    }
#endif
}