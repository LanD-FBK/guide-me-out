using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using Random = UnityEngine.Random;

/// <summary>
/// Editor window for curating spawn scenarios.
/// Randomly places civilians and threats on the waypoint graph,
/// checks solvability (BFS with threats blocked), classifies difficulty
/// using ScenarioDifficultyUtils, and lets you Accept or Reject each scenario.
/// Saves approved scenarios to .txt.
/// </summary>
public class ScenarioCuratorWindow : EditorWindow
{
    // ── Scene data ──────────────────────────────────────────────
    private SimulationRules _simRules;
    private Waypoint[] _allWaypoints;
    private HashSet<Waypoint> _safeWaypoints = new HashSet<Waypoint>();
    private List<Waypoint> _civilianCandidates = new List<Waypoint>(); // non-safe, dist >= minDist
    private List<Waypoint> _threatCandidates = new List<Waypoint>();   // any non-safe
    private int _mapDiameter = 1;

    // ── Current scenario ────────────────────────────────────────
    private List<Waypoint> _currentCivilians = new List<Waypoint>();
    private List<Waypoint> _currentThreats = new List<Waypoint>();
    private bool _hasValidScenario = false;
    private DifficultyMetrics _currentMetrics;

    // ── Accepted list ───────────────────────────────────────────
    private List<(string[] civilians, string[] threats, DifficultyMetrics metrics)> _accepted =
        new List<(string[], string[], DifficultyMetrics)>();

    // ── Original positions (restored on window close) ────────────
    private Dictionary<Transform, Vector3> _originalPositions = new Dictionary<Transform, Vector3>();
    private bool _positionsStored = false;

    // ── Settings ─────────────────────────────────────────────────
    private int _minDistFromExit = 3;
    private int _prevMinDist = -1;
    private int _targetCount = 50;

    // ── Spawn tag state (set by RecomputeCandidates) ─────────────
    private bool _spawnTagsActive = false;
    private int  _taggedCivCount  = 0;
    private int  _taggedThrCount  = 0;

    // ── Difficulty settings ──────────────────────────────────────
    private float _w1 = 0.60f, _w2 = 0.40f, _w3 = 0.00f, _w4 = 0.00f;
    private float _minDistCap = 10f;
    private float _easyThreshold = 0.35f;
    private float _hardThreshold = 0.65f;
    private bool _filterEasy = true, _filterMedium = true, _filterHard = true;
    private bool _difficultyFoldout = false;

    // ── UI state ─────────────────────────────────────────────────
    private string _statusMessage = "Click 'Refresh Scene Data' to begin.";
    private Vector2 _scrollPos;

    // ─────────────────────────────────────────────────────────────

    [MenuItem("Tools/Scenario Curator")]
    public static void ShowWindow()
    {
        GetWindow<ScenarioCuratorWindow>("Scenario Curator");
    }

    private void OnEnable()
    {
        RefreshSceneData();
    }

    private void OnDisable()
    {
        RestorePositions();
    }

    // ── Scene data ───────────────────────────────────────────────

    private void RefreshSceneData()
    {
        _simRules = FindFirstObjectByType<SimulationRules>();
        _allWaypoints = FindObjectsByType<Waypoint>(FindObjectsSortMode.None);
        _safeWaypoints = new HashSet<Waypoint>(_allWaypoints.Where(w => w.isSafe));
        _mapDiameter = ScenarioDifficultyUtils.ComputeMapDiameter(_allWaypoints, _safeWaypoints);

        RecomputeCandidates();

        _hasValidScenario = false;
        _currentCivilians.Clear();
        _currentThreats.Clear();

        if (_simRules == null)
            _statusMessage = "No SimulationRules found in scene.";
        else
            _statusMessage = $"Ready. {_allWaypoints.Length} waypoints, {_safeWaypoints.Count} safe, " +
                             $"{_civilianCandidates.Count} civilian candidates. Diameter: {_mapDiameter}";
    }

    private void RecomputeCandidates()
    {
        _prevMinDist = _minDistFromExit;

        var taggedCiv  = _allWaypoints.Where(w => w.useAsCivilianSpawn).ToList();
        var taggedThr  = _allWaypoints.Where(w => w.useAsThreatSpawn).ToList();

        var civPool = taggedCiv.Count > 0 ? taggedCiv : _allWaypoints.Where(w => !w.isSafe).ToList();
        var thrPool = taggedThr.Count > 0 ? taggedThr : _allWaypoints.Where(w => !w.isSafe).ToList();

        _civilianCandidates = civPool
            .Where(w => !w.isSafe && ScenarioDifficultyUtils.BfsDistToNearest(w, _safeWaypoints) >= _minDistFromExit)
            .ToList();

        _threatCandidates = thrPool
            .Where(w => !w.isSafe)
            .ToList();

        _spawnTagsActive = taggedCiv.Count > 0 || taggedThr.Count > 0;
        _taggedCivCount  = taggedCiv.Count;
        _taggedThrCount  = taggedThr.Count;
    }

    // ── Position management ──────────────────────────────────────

    private void StoreOriginalPositions()
    {
        if (_positionsStored || _simRules == null) return;
        _originalPositions.Clear();

        if (_simRules.civiliansParent != null)
            foreach (Transform t in _simRules.civiliansParent)
                _originalPositions[t] = t.position;

        if (_simRules.threatsParent != null)
            foreach (Transform t in _simRules.threatsParent)
                _originalPositions[t] = t.position;

        _positionsStored = true;
    }

    private void RestorePositions()
    {
        if (!_positionsStored) return;
        foreach (var kvp in _originalPositions)
        {
            if (kvp.Key == null) continue;
            Undo.RecordObject(kvp.Key, "ScenarioCurator Restore");
            kvp.Key.position = kvp.Value;
        }
        _positionsStored = false;
        SceneView.RepaintAll();
    }

    private void ApplyToScene()
    {
        if (_simRules == null) return;

        var civilians = GetChildTransforms(_simRules.civiliansParent);
        var threats = GetChildTransforms(_simRules.threatsParent);

        for (int i = 0; i < civilians.Count && i < _currentCivilians.Count; i++)
        {
            Undo.RecordObject(civilians[i], "ScenarioCurator Place Civilian");
            civilians[i].position = _currentCivilians[i].transform.position;
        }

        for (int i = 0; i < threats.Count && i < _currentThreats.Count; i++)
        {
            Undo.RecordObject(threats[i], "ScenarioCurator Place Threat");
            threats[i].position = _currentThreats[i].transform.position;
        }

        SceneView.RepaintAll();
    }

    private static List<Transform> GetChildTransforms(Transform parent)
    {
        var result = new List<Transform>();
        if (parent == null) return result;
        foreach (Transform t in parent) result.Add(t);
        return result;
    }

    // ── Scenario generation ──────────────────────────────────────

    private void GenerateScenario()
    {
        if (_simRules == null) { _statusMessage = "No SimulationRules in scene."; return; }

        if (_minDistFromExit != _prevMinDist)
            RecomputeCandidates();

        int civCount = _simRules.civiliansParent != null ? _simRules.civiliansParent.childCount : 0;
        int thrCount = _simRules.threatsParent != null ? _simRules.threatsParent.childCount : 0;

        if (civCount == 0) { _statusMessage = "No civilians under civiliansParent."; return; }
        if (_civilianCandidates.Count < civCount)
        {
            _statusMessage = $"Only {_civilianCandidates.Count} civilian candidates for {civCount} civilians. " +
                             $"Try lowering 'Min distance from exit'.";
            return;
        }

        bool anyFilterEnabled = _filterEasy || _filterMedium || _filterHard;

        StoreOriginalPositions();

        for (int attempt = 0; attempt < 2000; attempt++)
        {
            var civs = PickRandom(_civilianCandidates, civCount);
            var civSet = new HashSet<Waypoint>(civs);

            var thrPool = _threatCandidates.Where(w => !civSet.Contains(w)).ToList();
            if (thrPool.Count < thrCount) continue;

            var thrs = PickRandom(thrPool, thrCount);

            if (!IsSolvable(civs, new HashSet<Waypoint>(thrs))) continue;

            var metrics = ScenarioDifficultyUtils.ComputeMetrics(
                civs, thrs, _safeWaypoints, _mapDiameter, _minDistCap,
                _w1, _w2, _w3, _w4, _easyThreshold, _hardThreshold);

            if (anyFilterEnabled && !IsDifficultyAllowed(metrics.level)) continue;

            _currentCivilians = civs;
            _currentThreats = thrs;
            _currentMetrics = metrics;
            _hasValidScenario = true;
            _statusMessage = $"Generated in {attempt + 1} attempt(s).  Accepted: {_accepted.Count}/{_targetCount}";
            ApplyToScene();
            Repaint();
            return;
        }

        _hasValidScenario = false;
        _statusMessage = "Could not find a valid scenario in 2000 attempts. " +
                         "Try lowering 'Min distance from exit', adjusting the map, or enabling more difficulty filters.";
        Repaint();
    }

    private bool IsDifficultyAllowed(DifficultyLevel level)
    {
        return level switch
        {
            DifficultyLevel.Easy   => _filterEasy,
            DifficultyLevel.Medium => _filterMedium,
            DifficultyLevel.Hard   => _filterHard,
            _                      => true,
        };
    }

    private void AcceptScenario()
    {
        if (!_hasValidScenario) return;
        _accepted.Add((
            _currentCivilians.Select(w => w.name).ToArray(),
            _currentThreats.Select(w => w.name).ToArray(),
            _currentMetrics
        ));
        _hasValidScenario = false;
        GenerateScenario();
    }

    private void RejectScenario()
    {
        GenerateScenario();
    }

    // ── Graph algorithms ─────────────────────────────────────────

    private static List<Waypoint> PickRandom(List<Waypoint> pool, int count)
    {
        var copy = new List<Waypoint>(pool);
        var result = new List<Waypoint>(count);
        for (int i = 0; i < count && copy.Count > 0; i++)
        {
            int idx = Random.Range(0, copy.Count);
            result.Add(copy[idx]);
            copy.RemoveAt(idx);
        }
        return result;
    }

    private static bool IsSolvable(List<Waypoint> civilians, HashSet<Waypoint> threats)
    {
        foreach (var civ in civilians)
            if (!CanReachSafety(civ, threats))
                return false;
        return true;
    }

    /// <summary>BFS from start to any isSafe waypoint, treating blocked as walls.</summary>
    private static bool CanReachSafety(Waypoint start, HashSet<Waypoint> blocked)
    {
        if (blocked.Contains(start)) return false;

        var queue = new Queue<Waypoint>();
        var visited = new HashSet<Waypoint> { start };
        queue.Enqueue(start);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (current.isSafe) return true;
            if (current.adjacentWaypoints == null) continue;

            foreach (var adj in current.adjacentWaypoints)
            {
                if (adj == null || visited.Contains(adj) || blocked.Contains(adj)) continue;
                visited.Add(adj);
                queue.Enqueue(adj);
            }
        }
        return false;
    }

    // ── Save ─────────────────────────────────────────────────────

    private void SaveToFile()
    {
        string mapName = _simRules != null ? _simRules.mapType.ToString() : "unknown";
        string fileName = $"{mapName}.txt";

        string defaultFolder = Path.Combine(
            Directory.GetParent(Application.dataPath).FullName, "SpawnScenarios");
        Directory.CreateDirectory(defaultFolder);

        string path = EditorUtility.SaveFilePanel(
            "Save Scenarios", defaultFolder, fileName, "txt");
        if (string.IsNullOrEmpty(path)) return;

        var sb = new StringBuilder();
        sb.AppendLine($"# Map: {mapName}");
        sb.AppendLine($"# Scenarios: {_accepted.Count}");
        sb.AppendLine($"# Generated: {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine($"# Min distance from exit: {_minDistFromExit}");

        int nEasy   = _accepted.Count(a => a.metrics.level == DifficultyLevel.Easy);
        int nMedium = _accepted.Count(a => a.metrics.level == DifficultyLevel.Medium);
        int nHard   = _accepted.Count(a => a.metrics.level == DifficultyLevel.Hard);
        sb.AppendLine($"# Difficulty: Easy={nEasy}  Medium={nMedium}  Hard={nHard}");
        sb.AppendLine();

        for (int i = 0; i < _accepted.Count; i++)
        {
            var (civs, thrs, m) = _accepted[i];
            sb.AppendLine($"Scenario {i + 1}");
            sb.AppendLine($"  Difficulty: {m.level.ToString().ToUpper()}  (score: {m.compositeScore:F2})");
            sb.AppendLine($"  Civilians: {string.Join(", ", civs)}");
            sb.AppendLine($"  Threats:   {string.Join(", ", thrs)}");
            sb.AppendLine();
        }

        File.WriteAllText(path, sb.ToString());
        EditorUtility.RevealInFinder(path);
        Debug.Log($"[ScenarioCurator] Saved {_accepted.Count} scenarios to {path}");
    }

    // ── GUI ───────────────────────────────────────────────────────

    private void OnGUI()
    {
        GUILayout.Label("Scenario Curator", EditorStyles.boldLabel);
        GUILayout.Space(4);

        // ── Scene info ──
        if (_simRules == null)
        {
            EditorGUILayout.HelpBox("No SimulationRules found in the active scene.", MessageType.Warning);
            if (GUILayout.Button("Refresh Scene Data")) RefreshSceneData();
            return;
        }

        int civCount = _simRules.civiliansParent != null ? _simRules.civiliansParent.childCount : 0;
        int thrCount = _simRules.threatsParent != null ? _simRules.threatsParent.childCount : 0;

        EditorGUILayout.LabelField($"Map: {_simRules.mapType}   Civilians: {civCount}   Threats: {thrCount}");
        EditorGUILayout.LabelField($"Waypoints: {_allWaypoints?.Length ?? 0}   Safe: {_safeWaypoints?.Count ?? 0}   " +
                                   $"Civilian candidates: {_civilianCandidates?.Count ?? 0}   Diameter: {_mapDiameter}");

        if (_spawnTagsActive)
        {
            string civSrc = _taggedCivCount > 0 ? $"tagged ({_taggedCivCount})" : "all non-safe (fallback)";
            string thrSrc = _taggedThrCount > 0 ? $"tagged ({_taggedThrCount})" : "all non-safe (fallback)";
            EditorGUILayout.HelpBox(
                $"Spawn tags active — Civ pool: {civSrc}   Threat pool: {thrSrc}",
                MessageType.Info);
        }
        GUILayout.Space(6);

        // ── Settings ──
        EditorGUI.BeginChangeCheck();
        _minDistFromExit = EditorGUILayout.IntSlider("Min distance from exit", _minDistFromExit, 1, 10);
        if (EditorGUI.EndChangeCheck())
            RecomputeCandidates();

        _targetCount = EditorGUILayout.IntField("Target count", _targetCount);
        GUILayout.Space(4);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Refresh Scene Data")) RefreshSceneData();
        if (GUILayout.Button("Open Difficulty Evaluator", GUILayout.Width(180)))
            ScenarioDifficultyWindow.ShowWindow();
        EditorGUILayout.EndHorizontal();
        GUILayout.Space(6);

        // ── Difficulty settings foldout ──
        DrawDifficultySettings();
        GUILayout.Space(6);

        // ── Current scenario ──
        if (_hasValidScenario)
        {
            EditorGUILayout.LabelField("Current Scenario", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"  Civilians : {string.Join(", ", _currentCivilians.Select(w => w.name))}");
            EditorGUILayout.LabelField($"  Threats   : {string.Join(", ", _currentThreats.Select(w => w.name))}");
            GUILayout.Space(4);

            DrawMetrics(_currentMetrics);
            GUILayout.Space(6);

            var prevColor = GUI.backgroundColor;

            GUI.backgroundColor = new Color(0.4f, 0.9f, 0.4f);
            if (GUILayout.Button("✓  Accept", GUILayout.Height(36))) AcceptScenario();

            GUI.backgroundColor = new Color(0.9f, 0.4f, 0.4f);
            if (GUILayout.Button("✗  Reject / New", GUILayout.Height(36))) RejectScenario();

            GUI.backgroundColor = prevColor;
        }
        else
        {
            if (GUILayout.Button("Generate Scenario", GUILayout.Height(36))) GenerateScenario();
        }

        GUILayout.Space(10);

        // ── Progress & save ──
        float progress = _targetCount > 0 ? (float)_accepted.Count / _targetCount : 1f;
        EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(false, 18), progress,
            $"{_accepted.Count} / {_targetCount}");
        GUILayout.Space(4);

        bool canSave = _accepted.Count > 0;
        EditorGUI.BeginDisabledGroup(!canSave);
        if (GUILayout.Button(_accepted.Count >= _targetCount
                ? $"Save {_accepted.Count} Scenarios"
                : $"Save {_accepted.Count} Scenarios (partial)"))
            SaveToFile();
        EditorGUI.EndDisabledGroup();

        // ── Accepted list ──
        if (_accepted.Count > 0)
        {
            GUILayout.Space(8);

            int nEasy   = _accepted.Count(a => a.metrics.level == DifficultyLevel.Easy);
            int nMedium = _accepted.Count(a => a.metrics.level == DifficultyLevel.Medium);
            int nHard   = _accepted.Count(a => a.metrics.level == DifficultyLevel.Hard);
            EditorGUILayout.LabelField(
                $"Accepted Scenarios:  Easy: {nEasy}  Medium: {nMedium}  Hard: {nHard}",
                EditorStyles.boldLabel);

            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos, GUILayout.MaxHeight(160));
            for (int i = 0; i < _accepted.Count; i++)
            {
                var (civs, thrs, m) = _accepted[i];
                string badge = m.level switch
                {
                    DifficultyLevel.Easy   => "[EASY]  ",
                    DifficultyLevel.Medium => "[MED]   ",
                    DifficultyLevel.Hard   => "[HARD]  ",
                    _                      => "        ",
                };
                EditorGUILayout.LabelField(
                    $"{i + 1,3}.  {badge}C: [{string.Join(", ", civs)}]" +
                    $"   T: [{string.Join(", ", thrs)}]",
                    EditorStyles.miniLabel);
            }
            EditorGUILayout.EndScrollView();
        }

        // ── Status ──
        GUILayout.Space(6);
        EditorGUILayout.HelpBox(_statusMessage, MessageType.None);
    }

    private void DrawDifficultySettings()
    {
        _difficultyFoldout = EditorGUILayout.Foldout(_difficultyFoldout, "Difficulty Settings", true);
        if (!_difficultyFoldout) return;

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
        _easyThreshold = EditorGUILayout.Slider("Easy < X",    _easyThreshold, 0f, 1f);
        _hardThreshold = EditorGUILayout.Slider("Hard >= X",   _hardThreshold, 0f, 1f);
        if (_easyThreshold > _hardThreshold) _hardThreshold = _easyThreshold;

        GUILayout.Space(4);
        EditorGUILayout.LabelField("Difficulty Filter (generation)", EditorStyles.miniBoldLabel);
        EditorGUILayout.BeginHorizontal();
        GUILayout.Space(EditorGUI.indentLevel * 15);
        _filterEasy   = GUILayout.Toggle(_filterEasy,   "Easy",   GUILayout.Width(60));
        _filterMedium = GUILayout.Toggle(_filterMedium, "Medium", GUILayout.Width(70));
        _filterHard   = GUILayout.Toggle(_filterHard,   "Hard",   GUILayout.Width(60));
        EditorGUILayout.EndHorizontal();

        if (!_filterEasy && !_filterMedium && !_filterHard)
            EditorGUILayout.HelpBox("All filters off — no difficulty filtering applied.", MessageType.Info);

        EditorGUI.indentLevel--;
    }

    private void DrawMetrics(DifficultyMetrics m)
    {
        // Row 1
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField($"Avg civ dist:  {m.avgCivDist:F1} steps", GUILayout.Width(200));
        EditorGUILayout.LabelField($"Detour ratio:  {m.maxDetourRatio:F2}x");
        EditorGUILayout.EndHorizontal();

        // Row 2
        EditorGUILayout.BeginHorizontal();
        string thr2exit = m.minThreatToExit >= _mapDiameter ? "—" : $"{m.minThreatToExit} steps";
        string thr2civ  = m.minThreatToCiv  >= _mapDiameter ? "—" : $"{m.minThreatToCiv} steps";
        EditorGUILayout.LabelField($"Threat → exit: {thr2exit}", GUILayout.Width(200));
        EditorGUILayout.LabelField($"Threat → civ:  {thr2civ}");
        EditorGUILayout.EndHorizontal();

        // Difficulty badge row
        EditorGUILayout.BeginHorizontal();
        var prevBg = GUI.backgroundColor;
        GUI.backgroundColor = ScenarioDifficultyUtils.DifficultyColor(m.level);
        GUILayout.Button($"  {m.level.ToString().ToUpper()}  ",
            EditorStyles.miniButton, GUILayout.Width(70), GUILayout.Height(20));
        GUI.backgroundColor = prevBg;
        EditorGUILayout.LabelField($"Score: {m.compositeScore:F2}", GUILayout.Width(90));
        EditorGUILayout.EndHorizontal();
    }
}
