using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Captures all Debug.Log/LogWarning/LogError output and writes it to console.log
/// inside the simulation run folder, alongside run_config.json.
/// </summary>
public class ConsoleLogger : IDisposable
{
    private StreamWriter _writer;

    public void Start(string runFolder)
    {
        // Close any previous writer before opening a new one
        Dispose();

        string logPath = Path.Combine(runFolder, "console.log");

        _writer = new StreamWriter(logPath, append: false) { AutoFlush = true };
        _writer.WriteLine($"=== Console Log Started: {DateTime.Now:yyyy-MM-dd HH:mm:ss} ===");

        Application.logMessageReceived += HandleLog;

        Debug.Log($"[ConsoleLogger] Writing console log to: {logPath}");
    }

    public void Dispose()
    {
        Application.logMessageReceived -= HandleLog;
        _writer?.Close();
        _writer = null;
    }

    private void HandleLog(string message, string stackTrace, LogType type)
    {
        if (_writer == null) return;

        string timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
        _writer.WriteLine($"[{timestamp}] [{type}] {message}");

        if (type == LogType.Error || type == LogType.Exception)
        {
            _writer.WriteLine(stackTrace);
        }
    }
}
