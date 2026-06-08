using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;
using System.Text;

/// <summary>
/// Standalone editor window for evaluating the difficulty of predefined spawn scenarios.
/// Loads scenarios from PredefinedScenarios for the current map scene,
/// runs the 4-signal difficulty model on each, and displays a sortable table.
/// Click any row to highlight the civilian and threat waypoints in the Scene view.
///
/// Open via: Tools > Scenario Difficulty Evaluator
/// </summary>
public class ScenarioDifficultyWindow : EditorWindow
{
    // ── Scene data ───────────────────────────────────────────────
    private SimulationRules _simRules;
    private Waypoint[] _allWaypoints;
    private HashSet<Waypoint> _safeWaypoints = new HashSet<Waypoint>();
    private int _mapDiameter = 1;
    private Dictionary<string, Waypoint> _wpDict = new Dictionary<string, Waypoint>();

    // ── Results ──────────────────────────────────────────────────
    private struct EvaluatedScenario
    {
        public int index;
        public string[] civilians;
        public string[] threats;
        public DifficultyMetrics metrics;
        public bool hasWarning;
        public string warning;
    }
    private List<EvaluatedScenario> _results = new List<EvaluatedScenario>();

    // ── Selection / scene overlay ────────────────────────────────
    private int _selectedIdx = -1;
    private List<Waypoint> _selCivWps  = new List<Waypoint>();
    private List<Waypoint> _selThrWps  = new List<Waypoint>();

    // ── Difficulty settings ──────────────────────────────────────
    private float _w1 = 0.60f, _w2 = 0.40f, _w3 = 0.00f, _w4 = 0.00f;
    private float _minDistCap = 10f;
    private float _easyThreshold = 0.35f;
    private float _hardThreshold = 0.65f;
    private bool _settingsFoldout = false;

    // ── Sort ─────────────────────────────────────────────────────
    private enum SortColumn { Index, Difficulty, Score, AvgDist, Detour, ThrToExit, ThrToCiv, ExitApproach }
    private SortColumn _sortCol = SortColumn.Index;
    private bool _sortAsc = true;

    // ── UI ───────────────────────────────────────────────────────
    private Vector2 _scrollPos;
    private string _statusMessage = "Open a map scene and click 'Load & Evaluate'.";

    // ─────────────────────────────────────────────────────────────

    [MenuItem("Tools/Scenario Difficulty Evaluator")]
    public static void ShowWindow()
    {
        var win = GetWindow<ScenarioDifficultyWindow>("Difficulty Evaluator");
        win.minSize = new Vector2(680, 400);
    }

    private void OnEnable()
    {
        TryLoadScene();
        SceneView.duringSceneGui += OnSceneGUI;
    }

    private void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
        SceneView.RepaintAll();
    }

    // ── Scene loading ────────────────────────────────────────────

    private void TryLoadScene()
    {
        _simRules     = Object.FindFirstObjectByType<SimulationRules>();
        _allWaypoints = Object.FindObjectsByType<Waypoint>(FindObjectsSortMode.None);
        _safeWaypoints = new HashSet<Waypoint>(_allWaypoints.Where(w => w.isSafe));
        _mapDiameter  = ScenarioDifficultyUtils.ComputeMapDiameter(_allWaypoints, _safeWaypoints);

        _wpDict.Clear();
        foreach (var wp in _allWaypoints)
            if (wp != null && !_wpDict.ContainsKey(wp.name))
                _wpDict[wp.name] = wp;

        // Clear selection when scene changes
        _selectedIdx = -1;
        _selCivWps.Clear();
        _selThrWps.Clear();

        if (_simRules == null)
            _statusMessage = "No SimulationRules found. Open a map scene first.";
        else
            _statusMessage = $"Scene loaded: {_simRules.mapType}  " +
                             $"{_allWaypoints.Length} waypoints, {_safeWaypoints.Count} safe, diameter={_mapDiameter}";
    }

    private void EvaluateScenarios()
    {
        if (_simRules == null) { _statusMessage = "No SimulationRules in scene."; return; }
        if (_allWaypoints == null || _allWaypoints.Length == 0)
        {
            _statusMessage = "No waypoints found. Click 'Reload Scene' first.";
            return;
        }

        var scenarios = PredefinedScenarios.GetScenariosForMap(_simRules.mapType);
        _results.Clear();
        _selectedIdx = -1;
        _selCivWps.Clear();
        _selThrWps.Clear();

        for (int i = 0; i < scenarios.Length; i++)
        {
            var s = scenarios[i];
            if (s == null || (s.civilianWaypoints == null && s.threatWaypoints == null)) continue;

            var missing = new List<string>();

            var civWps = new List<Waypoint>();
            foreach (var name in s.civilianWaypoints ?? new string[0])
            {
                if (_wpDict.TryGetValue(name, out var wp)) civWps.Add(wp);
                else missing.Add(name);
            }

            var thrWps = new List<Waypoint>();
            foreach (var name in s.threatWaypoints ?? new string[0])
            {
                if (_wpDict.TryGetValue(name, out var wp)) thrWps.Add(wp);
                else missing.Add(name);
            }

            DifficultyMetrics m = default;
            if (civWps.Count > 0)
                m = ScenarioDifficultyUtils.ComputeMetrics(
                    civWps, thrWps, _safeWaypoints, _mapDiameter, _minDistCap,
                    _w1, _w2, _w3, _w4, _easyThreshold, _hardThreshold);

            _results.Add(new EvaluatedScenario
            {
                index     = i + 1,
                civilians = s.civilianWaypoints ?? new string[0],
                threats   = s.threatWaypoints   ?? new string[0],
                metrics   = m,
                hasWarning = missing.Count > 0,
                warning   = missing.Count > 0 ? $"Missing: {string.Join(", ", missing)}" : "",
            });
        }

        ApplySort();
        _statusMessage = $"Evaluated {_results.Count} scenarios for {_simRules.mapType}.";
        Repaint();
    }

    // ── Sorting ──────────────────────────────────────────────────

    private void ApplySort()
    {
        _results.Sort((a, b) =>
        {
            int cmp = _sortCol switch
            {
                SortColumn.Index      => a.index.CompareTo(b.index),
                SortColumn.Difficulty => a.metrics.level.CompareTo(b.metrics.level),
                SortColumn.Score      => a.metrics.compositeScore.CompareTo(b.metrics.compositeScore),
                SortColumn.AvgDist    => a.metrics.avgCivDist.CompareTo(b.metrics.avgCivDist),
                SortColumn.Detour     => a.metrics.maxDetourRatio.CompareTo(b.metrics.maxDetourRatio),
                SortColumn.ThrToExit    => a.metrics.minThreatToExit.CompareTo(b.metrics.minThreatToExit),
                SortColumn.ThrToCiv     => a.metrics.minThreatToCiv.CompareTo(b.metrics.minThreatToCiv),
                SortColumn.ExitApproach => a.metrics.minExitApproachCount.CompareTo(b.metrics.minExitApproachCount),
                _                     => 0,
            };
            return _sortAsc ? cmp : -cmp;
        });
    }

    private void SetSort(SortColumn col)
    {
        if (_sortCol == col) _sortAsc = !_sortAsc;
        else { _sortCol = col; _sortAsc = true; }
        ApplySort();
    }

    // ── Console export ───────────────────────────────────────────

    private void LogCsv()
    {
        if (_results.Count == 0) return;
        var sb = new StringBuilder();

        var solvable = _results.Where(r => r.metrics.isGraphSolvable).ToList();
        int nEasy   = solvable.Count(r => r.metrics.level == DifficultyLevel.Easy);
        int nMedium = solvable.Count(r => r.metrics.level == DifficultyLevel.Medium);
        int nHard   = solvable.Count(r => r.metrics.level == DifficultyLevel.Hard);
        int nErr    = _results.Count(r => !r.metrics.isGraphSolvable);
        float mean  = solvable.Count > 0 ? solvable.Average(r => r.metrics.compositeScore) : 0f;
        float meanDist   = solvable.Count > 0 ? solvable.Average(r => r.metrics.avgCivDist)      : 0f;
        float meanDetour = solvable.Count > 0 ? solvable.Average(r => r.metrics.maxDetourRatio)   : 0f;

        sb.AppendLine($"[DifficultyEvaluator] {_simRules?.mapType}  Diameter={_mapDiameter}");
        sb.AppendLine($"Summary: Easy={nEasy}  Medium={nMedium}  Hard={nHard}  GraphError={nErr}  " +
                      $"MeanScore={mean:F3}  MeanAvgDist={meanDist:F2}  MeanDetour={meanDetour:F2}x");
        sb.AppendLine("idx,solvable,difficulty,score,avgCivDist,detourRatio,thrToExit,thrToCiv,exitApproach,civilians,threats");
        foreach (var e in _results)
        {
            var m = e.metrics;
            string diff  = m.isGraphSolvable ? m.level.ToString() : "GRAPH_ERROR";
            string score = m.isGraphSolvable ? $"{m.compositeScore:F3}" : "N/A";
            sb.AppendLine(
                $"{e.index},{(m.isGraphSolvable ? 1 : 0)},{diff},{score}," +
                $"{m.avgCivDist:F2},{m.maxDetourRatio:F2}," +
                $"{m.minThreatToExit:F0},{m.minThreatToCiv:F0},{m.minExitApproachCount}," +
                $"\"{string.Join("|", e.civilians)}\",\"{string.Join("|", e.threats)}\"");
        }
        Debug.Log(sb.ToString());
    }

    // ── Scenario selection / scene overlay ───────────────────────

    private void SelectScenario(EvaluatedScenario e)
    {
        _selectedIdx = e.index;
        _selCivWps.Clear();
        _selThrWps.Clear();

        foreach (var name in e.civilians)
            if (_wpDict.TryGetValue(name, out var wp)) _selCivWps.Add(wp);
        foreach (var name in e.threats)
            if (_wpDict.TryGetValue(name, out var wp)) _selThrWps.Add(wp);

        // Select all waypoint GameObjects so the Inspector shows them
        var gos = new List<UnityEngine.Object>();
        foreach (var wp in _selCivWps) gos.Add(wp.gameObject);
        foreach (var wp in _selThrWps) gos.Add(wp.gameObject);
        Selection.objects = gos.ToArray();

        SceneView.RepaintAll();
    }

    private static readonly Color _civColor  = new Color(0.20f, 0.80f, 1.00f, 0.85f);  // cyan
    private static readonly Color _thrColor  = new Color(1.00f, 0.20f, 0.20f, 0.85f);  // red
    private static readonly Color _civOutline = new Color(0.00f, 0.50f, 0.80f, 1.00f);
    private static readonly Color _thrOutline = new Color(0.70f, 0.00f, 0.00f, 1.00f);

    private void OnSceneGUI(SceneView sv)
    {
        if (_selectedIdx < 0) return;

        const float radius = 1.2f;

        foreach (var wp in _selCivWps)
        {
            if (wp == null) continue;
            Vector3 pos = wp.transform.position;
            Handles.color = _civColor;
            Handles.DrawSolidDisc(pos, Vector3.up, radius);
            Handles.color = _civOutline;
            Handles.DrawWireDisc(pos, Vector3.up, radius);
            Handles.Label(pos + Vector3.up * 1.5f, $"C:{wp.name}",
                new GUIStyle(EditorStyles.boldLabel) { normal = { textColor = _civOutline } });
        }

        foreach (var wp in _selThrWps)
        {
            if (wp == null) continue;
            Vector3 pos = wp.transform.position;
            Handles.color = _thrColor;
            Handles.DrawSolidDisc(pos, Vector3.up, radius);
            Handles.color = _thrOutline;
            Handles.DrawWireDisc(pos, Vector3.up, radius);
            Handles.Label(pos + Vector3.up * 1.5f, $"T:{wp.name}",
                new GUIStyle(EditorStyles.boldLabel) { normal = { textColor = _thrOutline } });
        }
    }

    // ── GUI ───────────────────────────────────────────────────────

    private void OnGUI()
    {
        GUILayout.Label("Scenario Difficulty Evaluator", EditorStyles.boldLabel);
        GUILayout.Space(4);

        // ── Top bar ──
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Reload Scene", GUILayout.Width(110)))
        {
            TryLoadScene();
            _results.Clear();
        }

        EditorGUI.BeginDisabledGroup(_simRules == null);
        if (GUILayout.Button("Evaluate", GUILayout.Width(80))) EvaluateScenarios();
        EditorGUI.EndDisabledGroup();

        EditorGUI.BeginDisabledGroup(_results.Count == 0);
        if (GUILayout.Button("Re-evaluate with current weights", GUILayout.Width(210))) EvaluateScenarios();
        if (GUILayout.Button("Log CSV", GUILayout.Width(70))) LogCsv();
        EditorGUI.EndDisabledGroup();
        EditorGUILayout.EndHorizontal();

        // ── Scene info ──
        if (_simRules == null)
        {
            EditorGUILayout.HelpBox("No SimulationRules found. Open a map scene and click 'Reload Scene'.", MessageType.Warning);
        }
        else
        {
            EditorGUILayout.LabelField(
                $"Map: {_simRules.mapType}   Waypoints: {_allWaypoints?.Length ?? 0}   Safe: {_safeWaypoints.Count}   Diameter: {_mapDiameter}",
                EditorStyles.miniLabel);
        }

        GUILayout.Space(6);

        // ── Settings foldout ──
        DrawSettings();
        GUILayout.Space(6);

        // ── Results ──
        if (_results.Count == 0)
        {
            EditorGUILayout.HelpBox("No results yet. Load a scene and click Evaluate.", MessageType.Info);
        }
        else
        {
            DrawSummary();
            GUILayout.Space(4);
            DrawTable();
        }

        // ── Status ──
        GUILayout.Space(6);
        EditorGUILayout.HelpBox(_statusMessage, MessageType.None);
    }

    private void DrawSettings()
    {
        _settingsFoldout = EditorGUILayout.Foldout(_settingsFoldout, "Difficulty Settings", true);
        if (!_settingsFoldout) return;

        EditorGUI.indentLevel++;

        EditorGUILayout.LabelField("Metric Weights", EditorStyles.miniBoldLabel);
        _w1 = EditorGUILayout.Slider("w1  Avg civ distance",        _w1, 0f, 1f);
        _w2 = EditorGUILayout.Slider("w2  Max detour ratio",        _w2, 0f, 1f);
        _w3 = EditorGUILayout.Slider("w3  Threat → exit (inv)",     _w3, 0f, 1f);
        _w4 = EditorGUILayout.Slider("w4  Threat → civilian (inv)", _w4, 0f, 1f);

        GUILayout.Space(4);
        EditorGUILayout.LabelField("Normalization", EditorStyles.miniBoldLabel);
        _minDistCap = EditorGUILayout.Slider("Min dist cap (floor)", _minDistCap, 1f, 20f);
        EditorGUILayout.LabelField("  Denom = max(diameter, cap)  |  Detour cap fixed at 5×", EditorStyles.miniLabel);

        GUILayout.Space(4);
        EditorGUILayout.LabelField("Thresholds", EditorStyles.miniBoldLabel);
        _easyThreshold = EditorGUILayout.Slider("Easy  < X",    _easyThreshold, 0f, 1f);
        _hardThreshold = EditorGUILayout.Slider("Hard >= X",    _hardThreshold, 0f, 1f);
        if (_easyThreshold > _hardThreshold) _hardThreshold = _easyThreshold;

        EditorGUILayout.HelpBox(
            "After changing weights/thresholds, click 'Re-evaluate with current weights' to update the table.",
            MessageType.Info);

        EditorGUI.indentLevel--;
    }

    private void DrawSummary()
    {
        var solvable = _results.Where(r => r.metrics.isGraphSolvable).ToList();
        int nEasy    = solvable.Count(r => r.metrics.level == DifficultyLevel.Easy);
        int nMedium  = solvable.Count(r => r.metrics.level == DifficultyLevel.Medium);
        int nHard    = solvable.Count(r => r.metrics.level == DifficultyLevel.Hard);
        int nUnsolvable = _results.Count(r => !r.metrics.isGraphSolvable);

        EditorGUILayout.BeginHorizontal();
        var prevBg = GUI.backgroundColor;

        GUI.backgroundColor = ScenarioDifficultyUtils.DifficultyColor(DifficultyLevel.Easy);
        GUILayout.Button($"Easy: {nEasy}", EditorStyles.miniButton, GUILayout.Width(76));

        GUI.backgroundColor = ScenarioDifficultyUtils.DifficultyColor(DifficultyLevel.Medium);
        GUILayout.Button($"Medium: {nMedium}", EditorStyles.miniButton, GUILayout.Width(86));

        GUI.backgroundColor = ScenarioDifficultyUtils.DifficultyColor(DifficultyLevel.Hard);
        GUILayout.Button($"Hard: {nHard}", EditorStyles.miniButton, GUILayout.Width(76));

        if (nUnsolvable > 0)
        {
            GUI.backgroundColor = new Color(0.9f, 0.5f, 0.1f);
            GUILayout.Button($"Graph error: {nUnsolvable}", EditorStyles.miniButton, GUILayout.Width(110));
        }

        GUI.backgroundColor = prevBg;

        if (solvable.Count > 0)
        {
            float mean = solvable.Average(r => r.metrics.compositeScore);
            float minS = solvable.Min(r => r.metrics.compositeScore);
            float maxS = solvable.Max(r => r.metrics.compositeScore);
            GUILayout.FlexibleSpace();
            EditorGUILayout.LabelField(
                $"Score — mean: {mean:F2}   min: {minS:F2}   max: {maxS:F2}",
                EditorStyles.miniLabel);
        }
        EditorGUILayout.EndHorizontal();
    }

    private void DrawTable()
    {
        // ── Column header row ──
        string Arrow(SortColumn col) => _sortCol == col ? (_sortAsc ? " ▲" : " ▼") : "";

        var hdr = new GUIStyle(EditorStyles.miniButton) { fontStyle = FontStyle.Bold };

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button($"#{Arrow(SortColumn.Index)}",              hdr, GUILayout.Width(30)))  SetSort(SortColumn.Index);
        if (GUILayout.Button($"Diff{Arrow(SortColumn.Difficulty)}",      hdr, GUILayout.Width(80)))  SetSort(SortColumn.Difficulty);
        if (GUILayout.Button($"Score{Arrow(SortColumn.Score)}",          hdr, GUILayout.Width(50)))  SetSort(SortColumn.Score);
        if (GUILayout.Button($"AvgDist{Arrow(SortColumn.AvgDist)}",      hdr, GUILayout.Width(60)))  SetSort(SortColumn.AvgDist);
        if (GUILayout.Button($"Detour{Arrow(SortColumn.Detour)}",        hdr, GUILayout.Width(56)))  SetSort(SortColumn.Detour);
        if (GUILayout.Button($"T→Exit{Arrow(SortColumn.ThrToExit)}",     hdr, GUILayout.Width(54)))  SetSort(SortColumn.ThrToExit);
        if (GUILayout.Button($"T→Civ{Arrow(SortColumn.ThrToCiv)}",       hdr, GUILayout.Width(50)))  SetSort(SortColumn.ThrToCiv);
        if (GUILayout.Button($"ExAppr{Arrow(SortColumn.ExitApproach)}",  hdr, GUILayout.Width(56)))  SetSort(SortColumn.ExitApproach);
        GUILayout.Label("Civilians  /  Threats", hdr);
        EditorGUILayout.EndHorizontal();

        // ── Data rows ──
        var rowSelected = new GUIStyle { normal = { background = MakeTex(1, 1, new Color(0.27f, 0.40f, 0.58f, 0.55f)) } };
        var rowNormal   = new GUIStyle { normal = { background = null } };

        _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);
        foreach (var e in _results)
        {
            var m        = e.metrics;
            bool isSelected = _selectedIdx == e.index;
            string thr2exit = m.minThreatToExit >= _mapDiameter ? "—" : $"{m.minThreatToExit:F0}";
            string thr2civ  = m.minThreatToCiv  >= _mapDiameter ? "—" : $"{m.minThreatToCiv:F0}";

            EditorGUILayout.BeginHorizontal(isSelected ? rowSelected : rowNormal);
            GUILayout.Label($"{e.index}", EditorStyles.miniLabel, GUILayout.Width(30));

            var prevBg = GUI.backgroundColor;
            if (!m.isGraphSolvable)
            {
                GUI.backgroundColor = new Color(0.9f, 0.5f, 0.1f);
                GUILayout.Button("GRAPH ERR", EditorStyles.miniButton, GUILayout.Width(80));
            }
            else
            {
                GUI.backgroundColor = ScenarioDifficultyUtils.DifficultyColor(m.level);
                GUILayout.Button(ScenarioDifficultyUtils.DifficultyBadge(m.level),
                    EditorStyles.miniButton, GUILayout.Width(80));
            }
            GUI.backgroundColor = prevBg;

            string scoreStr = m.isGraphSolvable ? $"{m.compositeScore:F2}" : "N/A";
            GUILayout.Label(scoreStr,               EditorStyles.miniLabel, GUILayout.Width(50));
            GUILayout.Label($"{m.avgCivDist:F1}",   EditorStyles.miniLabel, GUILayout.Width(60));
            GUILayout.Label($"{m.maxDetourRatio:F2}x", EditorStyles.miniLabel, GUILayout.Width(56));
            GUILayout.Label(thr2exit,               EditorStyles.miniLabel, GUILayout.Width(54));
            GUILayout.Label(thr2civ,                EditorStyles.miniLabel, GUILayout.Width(50));
            GUILayout.Label($"{m.minExitApproachCount}", EditorStyles.miniLabel, GUILayout.Width(56));
            GUILayout.Label(
                $"C:[{string.Join(", ", e.civilians)}]  T:[{string.Join(", ", e.threats)}]",
                EditorStyles.miniLabel);
            EditorGUILayout.EndHorizontal();

            // Click detection — capture must be done after EndHorizontal
            var rowRect = GUILayoutUtility.GetLastRect();
            if (Event.current.type == EventType.MouseDown && rowRect.Contains(Event.current.mousePosition))
            {
                SelectScenario(e);
                Event.current.Use();
                Repaint();
            }

            if (e.hasWarning)
                EditorGUILayout.HelpBox(e.warning, MessageType.Warning);
            if (!m.isGraphSolvable)
                EditorGUILayout.HelpBox(
                    "BFS found no path to safety for at least one civilian. " +
                    "Check adjacentWaypoints edges near the exit, or this scenario may be truly blocked on the graph.",
                    MessageType.Warning);
        }
        EditorGUILayout.EndScrollView();
    }

    // ── Helpers ──────────────────────────────────────────────────

    private static Texture2D MakeTex(int w, int h, Color col)
    {
        var tex = new Texture2D(w, h);
        var pixels = new Color[w * h];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = col;
        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }
}
