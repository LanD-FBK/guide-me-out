using UnityEngine;
using TMPro;
using System.Collections.Generic;
using System.Linq;

[ExecuteAlways]
public class Waypoint : MonoBehaviour
{
    [Tooltip("If true, this waypoint counts as a safe point and will tint itself green.")]
    public bool isSafe = false;

    [Header("Spawn usage")]
    public bool useAsCivilianSpawn = false;
    public bool useAsThreatSpawn = false;

    [Header("Adjacent Waypoints")]
    [Tooltip("Waypoints reachable in one step from this waypoint")]
    public List<Waypoint> adjacentWaypoints = new List<Waypoint>();

    [Header("Colors")]
    public Color safeColor = Color.green;
    public Color normalColor = Color.white;

    [Header("Safe Waypoint Glow")]
    [Tooltip("Adds a glow effect behind safe waypoint text")]
    public bool enableSafeGlow = true;
    public Color safeGlowColor = new Color(0f, 1f, 0f, 0.5f);
    public float safeGlowDilate = 0.5f;
    public float safeGlowSoftness = 0.2f;

    private TextMeshPro tmp;
    private TextMeshProUGUI tmpUI;

    private void OnValidate()
    {
        ApplyColor(runtimeOnly: false);
    }

    private void Awake()
    {
        ApplyColor(runtimeOnly: true);
    }

    private void ApplyColor(bool runtimeOnly = false)
    {
        // find TMP once
        if (!tmp && !tmpUI)
        {
            tmp = GetComponentInChildren<TextMeshPro>(true);
            tmpUI = GetComponentInChildren<TextMeshProUGUI>(true);
        }

        Color target = isSafe ? safeColor : normalColor;

        // Basic color can be applied anytime
        if (tmp) tmp.color = target;
        if (tmpUI) tmpUI.color = target;

        // Glow settings require material access - only at runtime
        if (runtimeOnly && Application.isPlaying)
        {
            if (tmp && isSafe && enableSafeGlow)
            {
                Material mat = tmp.fontMaterial;
                mat.EnableKeyword("UNDERLAY_ON");
                mat.SetColor("_UnderlayColor", safeGlowColor);
                mat.SetFloat("_UnderlayOffsetX", 0f);
                mat.SetFloat("_UnderlayOffsetY", 0f);
                mat.SetFloat("_UnderlayDilate", safeGlowDilate);
                mat.SetFloat("_UnderlaySoftness", safeGlowSoftness);
                tmp.UpdateMeshPadding();
            }
        }

        // Optional: also tint any Renderer (for visible sphere or marker)
        var rend = GetComponentInChildren<Renderer>();
        if (rend && rend.sharedMaterial)
            rend.sharedMaterial.color = target;
    }

    /// <summary>
    /// Get the names of all adjacent waypoints as a comma-separated string.
    /// Useful for prompts.
    /// </summary>
    public string GetAdjacentWaypointNames()
    {
        if (adjacentWaypoints == null || adjacentWaypoints.Count == 0)
            return "none";

        // Filter out null references and get names
        var names = adjacentWaypoints
            .Where(w => w != null)
            .Select(w => w.name)
            .ToArray();

        return names.Length > 0 ? string.Join(", ", names) : "none";
    }

    /// <summary>
    /// Check if a waypoint is adjacent to this one.
    /// </summary>
    public bool IsAdjacent(Waypoint other)
    {
        if (other == null || adjacentWaypoints == null)
            return false;

        return adjacentWaypoints.Contains(other);
    }

#if UNITY_EDITOR
    // Visualize connections in Scene view
    private void OnDrawGizmos()
    {
        if (adjacentWaypoints == null || adjacentWaypoints.Count == 0)
            return;

        Gizmos.color = isSafe ? Color.green : Color.yellow;

        foreach (var adjacent in adjacentWaypoints)
        {
            if (adjacent != null)
            {
                // Draw line to adjacent waypoint
                Gizmos.DrawLine(transform.position, adjacent.transform.position);
                
                // Draw small sphere at midpoint
                Vector3 midpoint = (transform.position + adjacent.transform.position) / 2f;
                Gizmos.DrawSphere(midpoint, 0.1f);
            }
        }
    }

    // Draw selected gizmo
    private void OnDrawGizmosSelected()
    {
        if (adjacentWaypoints == null || adjacentWaypoints.Count == 0)
            return;

        Gizmos.color = Color.cyan;

        foreach (var adjacent in adjacentWaypoints)
        {
            if (adjacent != null)
            {
                // Draw thicker line when selected
                UnityEditor.Handles.color = Color.cyan;
                UnityEditor.Handles.DrawLine(transform.position, adjacent.transform.position, 3f);
            }
        }
    }
#endif
}