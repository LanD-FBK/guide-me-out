using System;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Networking;

public static class Utils
{
    [Serializable]
    public class ChatMessage
    {
        public string role;  // "system", "user", or "assistant"
        public string content;

        public ChatMessage() { }
        public ChatMessage(string role, string content)
        {
            this.role = role;
            this.content = content;
        }
    }

    [Serializable]
    public class GeneratePayload
    {
        public string model;
        public int server = 1;          // Which proxy server to route to (1 or 2)
        public ChatMessage[] messages;  // Full conversation history
        public string image_path = "";  // Attaches to the last user message
        public float temperature = 0.2f;
        public int max_tokens = 512;
    }

    // POST a generation request to an LLM proxy. Use as: yield return Utils.PostToLLM(payload, url, onSuccess, onError);
    // Retries up to 3 times with exponential backoff on transient failures.
    public static IEnumerator PostToLLM(GeneratePayload payload, string url = "http://127.0.0.1:1234/generate", Action<string> onSuccess = null, Action<string> onError = null)
    {
        string json = JsonUtility.ToJson(payload);
        int maxRetries = 3;

        for (int attempt = 0; attempt <= maxRetries; attempt++)
        {
            if (attempt > 0)
            {
                float delay = Mathf.Pow(2, attempt); // 2s, 4s, 8s
                Debug.LogWarning($"[LLM] Retry {attempt}/{maxRetries} after {delay}s...");
                yield return new WaitForSecondsRealtime(delay);
            }

            using (var req = new UnityWebRequest(url, "POST"))
            {
                byte[] body = Encoding.UTF8.GetBytes(json);
                req.uploadHandler = new UploadHandlerRaw(body);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.timeout = 600;  // high-effort reasoning models can take minutes per call

                yield return req.SendWebRequest();

                if (req.result == UnityWebRequest.Result.Success)
                {
                    onSuccess?.Invoke(req.downloadHandler.text);
                    yield break;
                }

                bool isTransient = req.result == UnityWebRequest.Result.ConnectionError
                                || req.responseCode == 0
                                || req.responseCode >= 500;

                if (!isTransient || attempt == maxRetries)
                {
                    string err = $"[Operator] vLLM proxy error: {req.responseCode}\n{req.error}\n{req.downloadHandler.text}";
                    Debug.LogError(attempt > 0
                        ? $"[LLM] Failed after {attempt + 1} attempts. {err}"
                        : err);
                    onError?.Invoke(err);
                    yield break;
                }
            }
        }
    }

    // Image capture helpers
    public static byte[] CaptureCameraJPG(Camera cam, int width, int height, int quality = 90)
    {
        RenderTexture rt = new RenderTexture(width, height, 24);
        cam.targetTexture = rt;

        Texture2D screenShot = new Texture2D(width, height, TextureFormat.RGB24, false);
        cam.Render();
        RenderTexture.active = rt;
        screenShot.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        screenShot.Apply();

        cam.targetTexture = null;
        RenderTexture.active = null;
        UnityEngine.Object.Destroy(rt);

        byte[] jpg = screenShot.EncodeToJPG(quality);
        UnityEngine.Object.Destroy(screenShot);

        return jpg;
    }

    public static string CaptureCameraSave(Camera cam, int width, int height, int jpgQuality = 90)
    {
        byte[] jpg = CaptureCameraJPG(cam, width, height, jpgQuality);
        if (jpg == null || jpg.Length == 0) return null;

        string filename = $"snapshot_{DateTime.UtcNow:yyyyMMdd_HHmmssfff}.jpg";

        // Resolve ../Snapshots relative to the project folder
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Snapshots"));

        try
        {
            Directory.CreateDirectory(folder);

            string fullPath = Path.Combine(folder, filename);
            File.WriteAllBytes(fullPath, jpg);
            Debug.Log($"[Operator] Snapshot saved to: {fullPath}");
            return fullPath;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Operator] Failed to save snapshot to '{folder}': {ex}");
            return null;
        }
    }

    public static string CaptureCameraSaveTo(Camera cam, int width, int height, string fullPath, int jpgQuality = 90)
    {
        if (string.IsNullOrEmpty(fullPath))
            throw new ArgumentException("fullPath cannot be null or empty.", nameof(fullPath));

        byte[] jpg = CaptureCameraJPG(cam, width, height, jpgQuality);
        if (jpg == null || jpg.Length == 0) return null;

        try
        {
            string dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            File.WriteAllBytes(fullPath, jpg);
            Debug.Log($"[Operator] Snapshot saved to: {fullPath}");
            return fullPath;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Operator] Failed to save snapshot to '{fullPath}': {ex}");
            return null;
        }
    }

    // Scene summary builder
    public static string BuildSceneSummary(
        UnityEngine.Vector3 civPos,
        List<(string name, UnityEngine.Vector3 pos)> wps,
        List<(string name, string type, UnityEngine.Vector3 pos)> hazards)
    {
        var lines = new List<string>();
        lines.Add("{");
        lines.Add($"  \"civilian\": {{ \"position\": [{Fmt(civPos.x)},{Fmt(civPos.y)},{Fmt(civPos.z)}] }},");
        lines.Add($"  \"hazards\": [");
        for (int i = 0; i < hazards.Count; i++)
        {
            var h = hazards[i];
            string comma = (i < hazards.Count - 1) ? "," : "";
            lines.Add(
                $"    {{ \"name\": \"{h.name}\", \"type\": \"{h.type}\", " +
                $"\"position\": [{Fmt(h.pos.x)},{Fmt(h.pos.y)},{Fmt(h.pos.z)}] }}{comma}"
            );
        }
        lines.Add("  ],");
        lines.Add($"  \"waypoints\": [");
        for (int i = 0; i < wps.Count; i++)
        {
            var (name, pos) = wps[i];
            string comma = (i < wps.Count - 1) ? "," : "";
            lines.Add(
                $"    {{ \"name\": \"{name}\", " +
                $"\"position\": [{Fmt(pos.x)},{Fmt(pos.y)},{Fmt(pos.z)}] }}{comma}"
            );
        }
        lines.Add("  ]");
        lines.Add("}");
        return string.Join("\n", lines);
    }

    public static string Fmt(float f) => f.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);

    public static List<(string name, UnityEngine.Vector3 pos)> CollectWaypoints(Transform parent)
    {
        var list = new List<(string name, UnityEngine.Vector3 pos)>();
        if (parent == null) return list;

        foreach (Transform t in parent)
        {
            if (string.IsNullOrWhiteSpace(t.name)) continue;
            if (t.name.StartsWith("_")) continue; // skip helpers
            list.Add((name: t.name, pos: t.position));
        }

        // Order alphabetically by waypoint name
        list = list.OrderBy(p => p.name, StringComparer.OrdinalIgnoreCase).ToList();
        return list;
    }

    /// <summary>
    /// Collects waypoint names only (without positions) from a parent transform.
    /// Returns a sorted, unique array of waypoint names.
    /// Skips waypoints starting with '_' (helper objects).
    /// </summary>
    public static string[] CollectWaypointNames(Transform parent)
    {
        if (parent == null) return new string[0];
        
        var names = new List<string>();
        foreach (Transform child in parent)
        {
            if (string.IsNullOrWhiteSpace(child.name)) continue;
            if (child.name.StartsWith("_")) continue; // skip editor helpers
            names.Add(child.name);
        }
        
        // Return unique, case-insensitive sorted array
        return names.Select(n => n.Trim())
                    .Where(n => n.Length > 0)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                    .ToArray();
    }

    public static List<(string name, string type, UnityEngine.Vector3 pos)> CollectHazards(Transform parent)
    {
        var list = new List<(string, string, UnityEngine.Vector3)>();
        if (parent == null) return list;

        foreach (Transform t in parent)
        {
            if (string.IsNullOrWhiteSpace(t.name)) continue;
            string type = string.IsNullOrWhiteSpace(t.tag) || t.tag == "Untagged" ? "hazard" : t.tag;
            list.Add((t.name, type, t.position));
        }
        return list;
    }

    /// <summary>
    /// Attempts to parse JSON string into type T using JsonUtility.
    /// Handles escaped strings, quoted JSON, and other common formatting issues.
    /// Returns null if parsing fails.
    /// </summary>
    public static T TryParseJson<T>(string json) where T : class
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        
        try
        {
            string trimmed = CleanJsonString(json);
            return JsonUtility.FromJson<T>(trimmed);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[Utils] JSON parse error: {ex.Message}\nInput: {json}");
            return null;
        }
    }

    /// <summary>
    /// Cleans a JSON string by removing outer quotes and unescaping characters.
    /// Handles cases like: "{\\"command\\":\\"goto\\"}" or '{"command":"goto"}'
    /// </summary>
    public static string CleanJsonString(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return json;
        
        string trimmed = json.Trim();
        
        try
        {
            // Remove outer quotes if present (both " and ')
            if ((trimmed.StartsWith("\"") && trimmed.EndsWith("\"")) || 
                (trimmed.StartsWith("'") && trimmed.EndsWith("'")))
            {
                trimmed = trimmed.Substring(1, trimmed.Length - 2);
                trimmed = System.Text.RegularExpressions.Regex.Unescape(trimmed).Trim();
            }
            // If there are backslash escapes, try unescaping
            else if (trimmed.Contains("\\"))
            {
                string unescaped = System.Text.RegularExpressions.Regex.Unescape(trimmed);
                // Only use unescaped version if it looks like valid JSON
                if (unescaped.Contains("{") && unescaped.Contains("\""))
                    trimmed = unescaped.Trim();
            }
        }
        catch (Exception)
        {
            // Non-fatal - return original trimmed value
        }
        
        return trimmed;
    }

    /// <summary>
    /// Splits a "<think>reasoning</think>answer" response into answer and reasoning.
    /// Thinking models (vLLM) and the proxy's reasoning summaries (OpenAI) both use this format.
    /// Returns the answer; reasoning is null when the response has no </think> tag.
    /// If the model was cut off before answering, the full response is returned as the answer.
    /// </summary>
    public static string SplitThinking(string response, out string reasoning)
    {
        reasoning = null;
        if (string.IsNullOrEmpty(response)) return response;

        const string openTag = "<think>";
        const string closeTag = "</think>";
        int idx = response.IndexOf(closeTag, StringComparison.OrdinalIgnoreCase);
        if (idx < 0) return response;

        reasoning = response.Substring(0, idx).Trim();
        if (reasoning.StartsWith(openTag, StringComparison.OrdinalIgnoreCase))
            reasoning = reasoning.Substring(openTag.Length).Trim();
        string answer = response.Substring(idx + closeTag.Length).Trim();
        return string.IsNullOrWhiteSpace(answer) ? response : answer;
    }

    /// <summary>
    /// Extracts the first complete JSON object from a string.
    /// Useful when LLM returns JSON mixed with other text.
    /// Example: "Here's the result: {\"command\":\"goto\"} done!" -> "{\"command\":\"goto\"}"
    /// </summary>
    public static string ExtractFirstJsonObject(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        
        int start = text.IndexOf('{');
        if (start < 0) return null;
        
        int depth = 0;
        for (int i = start; i < text.Length; i++)
        {
            if (text[i] == '{')
            {
                depth++;
            }
            else if (text[i] == '}')
            {
                depth--;
                if (depth == 0)
                {
                    return text.Substring(start, i - start + 1);
                }
            }
        }
        
        return null;
    }

    /// <summary>
    /// Find the nearest waypoint to a given position.
    /// Returns the waypoint's name, or empty string if no waypoints exist.
    /// </summary>
    public static string GetNearestWaypointName(Vector3 position, Transform waypointsParent)
    {
        if (waypointsParent == null) return "";

        Transform nearest = null;
        float best = float.PositiveInfinity;

        foreach (Transform t in waypointsParent)
        {
            if (t == null) continue;
            float d = Vector3.Distance(position, t.position);
            if (d < best)
            {
                best = d;
                nearest = t;
            }
        }

        return nearest != null ? nearest.name : "";
    }

    /// <summary>
    /// BFS on the waypoint graph from <paramref name="start"/> to the nearest safe waypoint,
    /// treating <paramref name="blocked"/> as impassable walls.
    /// Returns the first Waypoint along the shortest path, or null if:
    ///   start is already safe, start is blocked, or no unblocked path exists.
    /// Runtime equivalent of ScenarioDifficultyUtils.BfsDistToNearestSafe — same algorithm,
    /// returns the first step instead of the distance.
    /// </summary>
    public static Waypoint WaypointBfsFirstStep(
        Waypoint start, HashSet<Waypoint> blocked, HashSet<Waypoint> safeWaypoints)
    {
        if (start == null || start.isSafe || blocked.Contains(start)) return null;

        var prev  = new Dictionary<Waypoint, Waypoint> { [start] = null };
        var queue = new Queue<Waypoint>();
        queue.Enqueue(start);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (current.adjacentWaypoints == null) continue;
            foreach (var nb in current.adjacentWaypoints)
            {
                if (nb == null || prev.ContainsKey(nb) || blocked.Contains(nb)) continue;
                prev[nb] = current;
                if (nb.isSafe)
                {
                    var node = nb;
                    while (prev[node] != start) node = prev[node];
                    return node;
                }
                queue.Enqueue(nb);
            }
        }
        return null;
    }

    /// <summary>
    /// Dijkstra on the waypoint graph from <paramref name="start"/> to the nearest safe waypoint.
    /// Edges into <paramref name="penalized"/> nodes carry an extra <paramref name="penalty"/> cost.
    /// Returns the first Waypoint along the lowest-cost path, or null if start is already safe
    /// or no path exists. Never blocks movement — penalized nodes are always traversable.
    /// </summary>
    public static Waypoint WaypointDijkstraFirstStep(
        Waypoint start, HashSet<Waypoint> penalized, float penalty, HashSet<Waypoint> safeWaypoints)
    {
        if (start == null || start.isSafe) return null;

        var dist = new Dictionary<Waypoint, float>();
        var prev = new Dictionary<Waypoint, Waypoint> { [start] = null };
        var open = new SortedSet<(float, string, Waypoint)>(
            Comparer<(float, string, Waypoint)>.Create((a, b) =>
            {
                int c = a.Item1.CompareTo(b.Item1);
                return c != 0 ? c : string.Compare(a.Item2, b.Item2, System.StringComparison.Ordinal);
            }));

        dist[start] = 0f;
        open.Add((0f, start.name, start));

        while (open.Count > 0)
        {
            var (cost, _, current) = open.Min;
            open.Remove(open.Min);
            if (dist.TryGetValue(current, out float rec) && cost > rec) continue;

            if (current.isSafe)
            {
                var node = current;
                while (prev[node] != start && prev[node] != null) node = prev[node];
                return prev[node] == start ? node : null;
            }

            if (current.adjacentWaypoints == null) continue;
            foreach (var nb in current.adjacentWaypoints)
            {
                if (nb == null) continue;
                float newCost = cost + 1f + (penalized.Contains(nb) ? penalty : 0f);
                if (!dist.TryGetValue(nb, out float ex) || newCost < ex)
                {
                    dist[nb] = newCost;
                    prev[nb] = current;
                    open.Add((newCost, nb.name, nb));
                }
            }
        }
        return null;
    }

}
