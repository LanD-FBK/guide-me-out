using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;
using System.Text;

/// <summary>
/// Unity EditorWindow that computes topology-only difficulty metrics for the
/// currently open map scene — no spawn scenario needed.
///
/// Composite = (normDist + funnelUniversality) / 2
///   normDist           = avgDistToExit / globalMaxDist
///   funnelUniversality = max fraction of non-exit nodes sharing a relay on shortest path to exit
///
/// Open via: Tools > Map Topology Analyzer
/// </summary>
public class MapTopologyWindow : EditorWindow
{
    // ── Scene data ────────────────────────────────────────────────
    private Waypoint[]        _allWaypoints;
    private HashSet<Waypoint> _safeWaypoints = new HashSet<Waypoint>();

    // ── Results ───────────────────────────────────────────────────
    private TopologyMetrics _metrics;
    private bool            _hasResults = false;

    // ── Settings ──────────────────────────────────────────────────
    private float _easyThreshold  = 0.40f;
    private float _hardThreshold  = 0.55f;
    private float _globalMaxDist  = 10f;
    private bool  _settingsFoldout = false;

    // ── Status ────────────────────────────────────────────────────
    private string _statusMessage = "Open a map scene and click 'Analyze'.";

    // ─────────────────────────────────────────────────────────────

    [MenuItem("Tools/Map Topology Analyzer")]
    public static void ShowWindow()
    {
        var win = GetWindow<MapTopologyWindow>("Map Topology");
        win.minSize = new Vector2(440, 380);
    }

    private void OnEnable()  => TryLoadScene();
    private void OnDisable() { }

    // ── Scene loading ─────────────────────────────────────────────

    private void TryLoadScene()
    {
        _allWaypoints  = Object.FindObjectsByType<Waypoint>(FindObjectsSortMode.None);
        _safeWaypoints = new HashSet<Waypoint>(_allWaypoints.Where(w => w.isSafe));
        _hasResults    = false;
        _statusMessage = $"Scene loaded: {_allWaypoints.Length} waypoints, {_safeWaypoints.Count} exits. " +
                         "Click 'Analyze' to compute topology metrics.";
        Repaint();
    }

    private void Analyze()
    {
        if (_allWaypoints == null || _allWaypoints.Length == 0)
        {
            _statusMessage = "No waypoints found in scene. Click 'Reload Scene' first.";
            return;
        }
        if (_safeWaypoints.Count == 0)
        {
            _statusMessage = "No safe exits found. Make sure some waypoints have 'isSafe' checked.";
            return;
        }

        _metrics    = MapTopologyUtils.Compute(_allWaypoints, _safeWaypoints, _easyThreshold, _hardThreshold, _globalMaxDist);
        _hasResults = true;

        _statusMessage = $"Analysis complete. " +
                         $"normDist={_metrics.normDist:F2}  funnelUniv={_metrics.funnelUniversality:P0}  " +
                         $"composite={_metrics.compositeScore:F2}  ({_metrics.level})";
        Repaint();
    }

    // ── GUI ───────────────────────────────────────────────────────

    private void OnGUI()
    {
        GUILayout.Label("Map Topology Analyzer", EditorStyles.boldLabel);
        GUILayout.Space(4);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Reload Scene", GUILayout.Width(110))) { TryLoadScene(); }
        if (GUILayout.Button("Analyze",      GUILayout.Width(80)))  { Analyze(); }
        EditorGUI.BeginDisabledGroup(!_hasResults);
        if (GUILayout.Button("Log CSV",      GUILayout.Width(70)))  { LogCsv(); }
        EditorGUI.EndDisabledGroup();
        EditorGUILayout.EndHorizontal();

        GUILayout.Space(6);
        DrawSettings();
        GUILayout.Space(6);

        if (_hasResults)
            DrawResults();

        GUILayout.Space(6);
        EditorGUILayout.HelpBox(_statusMessage, MessageType.None);
    }

    private void DrawSettings()
    {
        _settingsFoldout = EditorGUILayout.Foldout(_settingsFoldout, "Settings", true);
        if (!_settingsFoldout) return;

        EditorGUI.indentLevel++;
        _easyThreshold = EditorGUILayout.Slider("Easy < X",           _easyThreshold, 0f, 1f);
        _hardThreshold = EditorGUILayout.Slider("Hard >= X",          _hardThreshold, 0f, 1f);
        if (_easyThreshold > _hardThreshold) _hardThreshold = _easyThreshold;
        _globalMaxDist = EditorGUILayout.FloatField("Global max dist (steps)", _globalMaxDist);
        EditorGUILayout.HelpBox(
            "Composite = 0.425·normDist + 0.425·funnelUniversality + 0.15·exitTerm\n" +
            "  normDist           = avgDistToExit / globalMaxDist\n" +
            "  funnelUniversality = max fraction of non-exit nodes sharing\n" +
            "                       a relay node on their shortest path to exit\n" +
            "  exitTerm           = 1 / numExits\n\n" +
            "Global max dist: fixed normalizer for avgDistToExit.\n" +
            "Set to the max avgDistToExit observed across your map dataset (default 10).",
            MessageType.Info);
        EditorGUI.indentLevel--;
    }

    private void DrawResults()
    {
        var m = _metrics;

        // ── Difficulty badge ──
        var prevBg = GUI.backgroundColor;
        GUI.backgroundColor = ScenarioDifficultyUtils.DifficultyColor(m.level);
        GUILayout.Button(
            $"  TOPOLOGY DIFFICULTY: {ScenarioDifficultyUtils.DifficultyBadge(m.level)}" +
            $"   (score {m.compositeScore:F2})",
            EditorStyles.miniButton, GUILayout.Height(26));
        GUI.backgroundColor = prevBg;

        GUILayout.Space(10);

        // ── Graph stats ──
        EditorGUILayout.LabelField("Graph", EditorStyles.miniBoldLabel);
        DrawRow("Total waypoints",    $"{m.nodeCount}");
        DrawRow("Exit waypoints",     $"{m.exitCount}");
        DrawRow("Non-exit waypoints", $"{m.nodeCount - m.exitCount}");
        DrawRow("Diameter",           $"{m.diameter}  (diagnostic)");

        GUILayout.Space(8);

        // ── normDist ──
        EditorGUILayout.LabelField("Distance component", EditorStyles.miniBoldLabel);
        DrawRow("Avg dist to exit",   $"{m.avgDistToExit:F2} steps");
        DrawRow("Max dist to exit",   $"{m.maxDistToExit:F0} steps  (diagnostic)");

        var normDistColor = m.normDist >= 0.65f ? new Color(0.85f, 0.20f, 0.20f)
                          : m.normDist >= 0.35f ? new Color(0.85f, 0.55f, 0.10f)
                          :                       new Color(0.30f, 0.75f, 0.30f);
        var normDistStyle = new GUIStyle(EditorStyles.boldLabel) { normal = { textColor = normDistColor } };
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("normDist", GUILayout.Width(170));
        EditorGUILayout.LabelField($"{m.normDist:F3}  (avg / {_globalMaxDist})", normDistStyle);
        EditorGUILayout.EndHorizontal();

        GUILayout.Space(8);

        // ── Funnel universality ──
        EditorGUILayout.LabelField("Funnel component", EditorStyles.miniBoldLabel);

        var funnelColor = m.funnelUniversality >= 0.80f ? new Color(0.85f, 0.20f, 0.20f)
                        : m.funnelUniversality >= 0.50f ? new Color(0.85f, 0.55f, 0.10f)
                        : m.funnelUniversality >= 0.25f ? new Color(0.85f, 0.75f, 0.10f)
                        :                                  new Color(0.30f, 0.75f, 0.30f);
        var funnelStyle = new GUIStyle(EditorStyles.boldLabel) { normal = { textColor = funnelColor } };

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Funnel universality", GUILayout.Width(170));
        EditorGUILayout.LabelField($"{m.funnelUniversality:P0}", funnelStyle);
        EditorGUILayout.EndHorizontal();

        DrawRow("Relay node", string.IsNullOrEmpty(m.funnelNode) ? "—" : m.funnelNode);

        GUILayout.Space(8);

        // ── Exit term ──
        EditorGUILayout.LabelField("Exit term", EditorStyles.miniBoldLabel);

        var exitColor = m.exitTerm >= 0.65f ? new Color(0.85f, 0.20f, 0.20f)
                      : m.exitTerm >= 0.35f ? new Color(0.85f, 0.55f, 0.10f)
                      :                       new Color(0.30f, 0.75f, 0.30f);
        var exitStyle = new GUIStyle(EditorStyles.boldLabel) { normal = { textColor = exitColor } };
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("exitTerm  (1 / numExits)", GUILayout.Width(170));
        EditorGUILayout.LabelField($"{m.exitTerm:F3}  ({m.exitCount} exits)", exitStyle);
        EditorGUILayout.EndHorizontal();

        GUILayout.Space(4);
        EditorGUILayout.HelpBox(
            "normDist: avg dist to exit / globalMaxDist.\n\n" +
            "Funnel universality: fraction of non-exit nodes whose shortest path to any exit\n" +
            "passes through the single most-shared relay node.\n" +
            "  ~100% = all civilians must cross the same chokepoint\n" +
            "  ~25%  = paths diverge, different civilians use different routes\n\n" +
            "exitTerm: 1 / numExits — fewer exits = harder.\n\n" +
            "Composite = 0.425·normDist + 0.425·funnelUniversality + 0.15·exitTerm",
            MessageType.None);
    }

    private static void DrawRow(string label, string value)
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField(label, GUILayout.Width(170));
        EditorGUILayout.LabelField(value, EditorStyles.boldLabel);
        EditorGUILayout.EndHorizontal();
    }

    // ── CSV + TXT export ──────────────────────────────────────────

    private void LogCsv()
    {
        var m  = _metrics;
        var sb = new StringBuilder();
        sb.AppendLine("nodes,exits,diameter,avg_dist_to_exit,max_dist_to_exit," +
                      "norm_dist,funnel_universality,funnel_node,exit_term," +
                      "topology_score,topology_level");
        sb.AppendLine(
            $"{m.nodeCount},{m.exitCount},{m.diameter}," +
            $"{m.avgDistToExit:F2},{m.maxDistToExit:F0}," +
            $"{m.normDist:F3},{m.funnelUniversality:F3},{m.funnelNode},{m.exitTerm:F3}," +
            $"{m.compositeScore:F3},{m.level}");

        Debug.Log(sb.ToString());

        string projectRoot = System.IO.Path.GetDirectoryName(Application.dataPath);
        string dir = System.IO.Path.Combine(projectRoot, "topology-analysis");
        System.IO.Directory.CreateDirectory(dir);

        string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;

        string csvPath = System.IO.Path.Combine(dir, $"{sceneName}_topology.csv");
        System.IO.File.WriteAllText(csvPath, sb.ToString());

        // Human-readable txt
        var txt = new StringBuilder();
        txt.AppendLine($"Map Topology Analysis — {sceneName}");
        txt.AppendLine(new string('─', 44));
        txt.AppendLine($"Difficulty          {m.level}  (score {m.compositeScore:F2})");
        txt.AppendLine();
        txt.AppendLine("Graph");
        txt.AppendLine($"  Total waypoints   : {m.nodeCount}");
        txt.AppendLine($"  Exit waypoints    : {m.exitCount}");
        txt.AppendLine($"  Diameter          : {m.diameter}  (diagnostic)");
        txt.AppendLine();
        txt.AppendLine("Distance component");
        txt.AppendLine($"  Avg dist to exit  : {m.avgDistToExit:F2} steps");
        txt.AppendLine($"  Max dist to exit  : {m.maxDistToExit:F0} steps  (diagnostic)");
        txt.AppendLine($"  normDist          : {m.normDist:F3}  (avg / {_globalMaxDist})");
        txt.AppendLine();
        txt.AppendLine("Funnel component");
        txt.AppendLine($"  Funnel univ.      : {m.funnelUniversality:P0}");
        txt.AppendLine($"  Relay node        : {(string.IsNullOrEmpty(m.funnelNode) ? "none" : m.funnelNode)}");
        txt.AppendLine();
        txt.AppendLine("Exit term");
        txt.AppendLine($"  exitTerm          : {m.exitTerm:F3}  (1 / {m.exitCount} exits)");
        txt.AppendLine();
        txt.AppendLine("Composite");
        txt.AppendLine($"  0.425·normDist + 0.425·funnelUniversality + 0.15·exitTerm = {m.compositeScore:F3}");

        string txtPath = System.IO.Path.Combine(dir, $"{sceneName}_topology.txt");
        System.IO.File.WriteAllText(txtPath, txt.ToString());

        // Per-waypoint distances CSV
        var distMap = MapTopologyUtils.MultiSourceBfs(_allWaypoints, _safeWaypoints);
        var sb2 = new StringBuilder();
        sb2.AppendLine("waypoint,dist_to_nearest_exit,is_exit");
        foreach (var wp in _allWaypoints)
        {
            bool isExit = _safeWaypoints.Contains(wp);
            int dist = isExit ? 0 : (distMap.TryGetValue(wp, out int d) ? d : 9999);
            sb2.AppendLine($"{wp.name},{dist},{(isExit ? "true" : "false")}");
        }
        string distPath = System.IO.Path.Combine(dir, $"{sceneName}_distances.csv");
        System.IO.File.WriteAllText(distPath, sb2.ToString());

        // Raw graph export for external (Python) analysis
        var sb3 = new StringBuilder();
        sb3.AppendLine("node,is_exit,neighbors");
        foreach (var wp in _allWaypoints)
        {
            bool isExit = _safeWaypoints.Contains(wp);
            var neighbors = wp.adjacentWaypoints != null
                ? string.Join(";", wp.adjacentWaypoints.Where(n => n != null).Select(n => n.name))
                : "";
            sb3.AppendLine($"{wp.name},{(isExit ? "true" : "false")},{neighbors}");
        }
        string graphPath = System.IO.Path.Combine(dir, $"{sceneName}_graph.csv");
        System.IO.File.WriteAllText(graphPath, sb3.ToString());

        _statusMessage = $"Saved to topology-analysis/{sceneName}_topology.csv + .txt + _distances.csv + _graph.csv";
        Repaint();
    }
}
