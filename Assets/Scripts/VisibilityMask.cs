using UnityEngine;
using System.Collections.Generic;
using TMPro;

/// <summary>
/// Manages a visibility mask for partial observability in civilian POV captures.
/// Uses circular visibility + wall blocking (raycast-based).
/// </summary>
public class VisibilityMask : MonoBehaviour
{
    [Header("Mask Settings")]
    [Tooltip("Radius of the visibility hole (in world units). Civilians can only see within this radius.")]
    public float visibilityRadius = 30f;

    [Tooltip("Size of the occlusion outer ring (should be larger than the map).")]
    public float planeSize = 500f;

    [Tooltip("Height offset above ground for the mask.")]
    public float heightOffset = 12f;

    [Header("Occlusion Settings")]
    [Tooltip("Number of rays to cast for visibility polygon (more = smoother but slower).")]
    [Range(36, 360)]
    public int rayCount = 72;

    [Tooltip("Height at which to cast rays (should be between ground and camera).")]
    public float raycastHeight = 1f;

    [Header("Visual Settings")]
    public Color maskColor = Color.black;

    // Occlusion mask references
    private GameObject occlusionMaskObject;
    private MeshFilter occlusionMeshFilter;
    private MeshRenderer occlusionMeshRenderer;
    private Mesh occlusionMesh;
    private Material occlusionMaterial;

    void Awake()
    {
        CreateOcclusionMaskObject();
        // Start disabled
        SetEnabled(false);
    }

    /// <summary>
    /// Creates the occlusion mask object (procedural mesh for visibility polygon).
    /// </summary>
    private void CreateOcclusionMaskObject()
    {
        occlusionMaskObject = new GameObject("OcclusionMask");
        occlusionMaskObject.transform.SetParent(transform);
        occlusionMaskObject.transform.localPosition = Vector3.zero;
        occlusionMaskObject.transform.localRotation = Quaternion.identity;

        occlusionMeshFilter = occlusionMaskObject.AddComponent<MeshFilter>();
        occlusionMeshRenderer = occlusionMaskObject.AddComponent<MeshRenderer>();

        // Create a simple unlit material for the occlusion mesh
        Shader unlitShader = Shader.Find("Unlit/Color");
        occlusionMaterial = new Material(unlitShader);
        occlusionMaterial.color = maskColor;
        occlusionMeshRenderer.material = occlusionMaterial;

        occlusionMesh = new Mesh();
        occlusionMesh.name = "OcclusionMesh";
        occlusionMeshFilter.mesh = occlusionMesh;

        occlusionMaskObject.SetActive(false);
    }


    /// <summary>
    /// Positions the mask at a civilian's location for capture.
    /// </summary>
    public void PositionAt(Vector3 civilianPosition)
    {
        transform.position = new Vector3(civilianPosition.x, heightOffset, civilianPosition.z);
        GenerateOcclusionMesh(civilianPosition);
    }

    /// <summary>
    /// Generates the occlusion mesh based on raycasting from civilian position.
    /// Creates an inverted visibility polygon (shows what's blocked, not what's visible).
    /// </summary>
    private void GenerateOcclusionMesh(Vector3 civilianPosition)
    {
        Vector3 rayOrigin = new Vector3(civilianPosition.x, raycastHeight, civilianPosition.z);

        // Get the Obstacles layer mask
        int obstacleLayerMask = LayerMask.GetMask("Obstacles");

        // Cast rays in all directions to find visibility polygon vertices
        List<Vector3> visibilityPoints = new List<Vector3>();
        float angleStep = 360f / rayCount;

        for (int i = 0; i < rayCount; i++)
        {
            float angle = i * angleStep * Mathf.Deg2Rad;
            Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

            RaycastHit hit;
            float distance = visibilityRadius;

            // Cast ray to find obstacle
            if (Physics.Raycast(rayOrigin, direction, out hit, visibilityRadius, obstacleLayerMask))
            {
                distance = hit.distance;
            }

            // Calculate point at the edge of visibility
            Vector3 point = rayOrigin + direction * distance;
            visibilityPoints.Add(point);
        }

        // Build the inverted mask mesh (everything outside visibility polygon)
        BuildInvertedMesh(civilianPosition, visibilityPoints);
    }

    /// <summary>
    /// Builds a mesh that covers everything EXCEPT the visibility polygon.
    /// Uses a large outer square with the visibility polygon cut out.
    /// </summary>
    private void BuildInvertedMesh(Vector3 center, List<Vector3> visibilityPoints)
    {
        if (visibilityPoints.Count < 3)
        {
            Debug.LogWarning("[VisibilityMask] Not enough visibility points to build mesh.");
            return;
        }

        // We'll create a mesh with:
        // - Outer square (4 corners) covering the whole map
        // - Inner polygon (visibility points) that will be "cut out"
        // The triangles connect outer to inner, creating a frame

        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();

        float halfSize = planeSize / 2f;
        float y = heightOffset;

        // Outer square corners (in local space relative to center)
        Vector3[] outerCorners = new Vector3[]
        {
            new Vector3(center.x - halfSize, y, center.z - halfSize),
            new Vector3(center.x + halfSize, y, center.z - halfSize),
            new Vector3(center.x + halfSize, y, center.z + halfSize),
            new Vector3(center.x - halfSize, y, center.z + halfSize)
        };

        // Add outer corners as first 4 vertices
        for (int i = 0; i < 4; i++)
        {
            vertices.Add(outerCorners[i]);
        }

        // Add visibility polygon points (inner boundary)
        int innerStartIndex = 4;
        foreach (var point in visibilityPoints)
        {
            vertices.Add(new Vector3(point.x, y, point.z));
        }

        int innerCount = visibilityPoints.Count;

        // Create triangles from each outer edge to the inner polygon
        // This is complex, so we'll use a simpler approach:
        // Create triangles fanning from outer corners to inner polygon segments

        // For each segment of the outer square, connect to corresponding inner segments
        for (int corner = 0; corner < 4; corner++)
        {
            int nextCorner = (corner + 1) % 4;

            // Find the range of inner points that correspond to this outer edge
            float cornerAngle = corner * 90f;
            float nextCornerAngle = (corner + 1) * 90f;
            if (nextCornerAngle == 360f) nextCornerAngle = 360f;

            // Get inner points in this quadrant
            List<int> quadrantIndices = new List<int>();
            for (int i = 0; i < innerCount; i++)
            {
                float angle = i * (360f / innerCount);
                // Adjust angle mapping to match corners (corner 0 = bottom-left = 225 degrees)
                float adjustedAngle = (angle + 225f) % 360f;

                if (corner == 3)
                {
                    // Last quadrant wraps around
                    if (adjustedAngle >= cornerAngle || adjustedAngle < nextCornerAngle)
                        quadrantIndices.Add(innerStartIndex + i);
                }
                else
                {
                    if (adjustedAngle >= cornerAngle && adjustedAngle < nextCornerAngle)
                        quadrantIndices.Add(innerStartIndex + i);
                }
            }

            // Create triangles for this quadrant
            if (quadrantIndices.Count > 0)
            {
                // First triangle: corner -> first inner point -> next corner (if needed)
                // Fan triangles from corner to inner points
                for (int i = 0; i < quadrantIndices.Count; i++)
                {
                    int currInner = quadrantIndices[i];
                    int nextInner = quadrantIndices[(i + 1) % quadrantIndices.Count];

                    if (i < quadrantIndices.Count - 1)
                    {
                        // Triangle from corner to two adjacent inner points
                        triangles.Add(corner);
                        triangles.Add(currInner);
                        triangles.Add(nextInner);
                    }
                }

                // Connect corner to first inner point
                triangles.Add(corner);
                triangles.Add(nextCorner);
                triangles.Add(quadrantIndices[0]);

                // Connect next corner to last inner point
                if (quadrantIndices.Count > 0)
                {
                    triangles.Add(nextCorner);
                    triangles.Add(quadrantIndices[quadrantIndices.Count - 1]);
                    triangles.Add(quadrantIndices[0]);
                }
            }
        }

        // Simpler approach: just create triangles from center to outer,
        // but skip the visible polygon area
        // Actually, let's use an even simpler approach...

        // Clear and rebuild with simpler algorithm
        vertices.Clear();
        triangles.Clear();

        // Create a ring mesh: outer boundary and inner visibility polygon
        // Outer ring (large circle approximation with same vertex count as inner)
        for (int i = 0; i < innerCount; i++)
        {
            float angle = i * (360f / innerCount) * Mathf.Deg2Rad;
            Vector3 outerPoint = new Vector3(
                center.x + Mathf.Cos(angle) * halfSize * 1.5f,
                y,
                center.z + Mathf.Sin(angle) * halfSize * 1.5f
            );
            vertices.Add(outerPoint);
        }

        // Inner ring (visibility polygon)
        foreach (var point in visibilityPoints)
        {
            vertices.Add(new Vector3(point.x, y, point.z));
        }

        // Create triangles connecting outer to inner (ring/tube)
        for (int i = 0; i < innerCount; i++)
        {
            int outerCurr = i;
            int outerNext = (i + 1) % innerCount;
            int innerCurr = innerCount + i;
            int innerNext = innerCount + ((i + 1) % innerCount);

            // Two triangles per quad
            triangles.Add(outerCurr);
            triangles.Add(innerCurr);
            triangles.Add(outerNext);

            triangles.Add(outerNext);
            triangles.Add(innerCurr);
            triangles.Add(innerNext);
        }

        // Apply to mesh
        occlusionMesh.Clear();
        occlusionMesh.vertices = vertices.ToArray();
        occlusionMesh.triangles = triangles.ToArray();
        occlusionMesh.RecalculateNormals();
        occlusionMesh.RecalculateBounds();

        // Position the mesh object
        occlusionMaskObject.transform.position = Vector3.zero;
    }

    /// <summary>
    /// Enables or disables the visibility mask.
    /// </summary>
    public void SetEnabled(bool enabled)
    {
        if (occlusionMaskObject != null)
            occlusionMaskObject.SetActive(enabled);
    }

    /// <summary>
    /// Updates the visibility radius at runtime.
    /// </summary>
    public void SetRadius(float radius)
    {
        visibilityRadius = radius;
    }

    /// <summary>
    /// Convenience method: position at civilian and enable the mask.
    /// </summary>
    public void ActivateFor(Vector3 civilianPosition)
    {
        PositionAt(civilianPosition);
        SetEnabled(true);
    }

    /// <summary>
    /// Convenience method: disable the mask after capture.
    /// </summary>
    public void Deactivate()
    {
        SetEnabled(false);
    }

    void OnValidate()
    {
        if (occlusionMaterial != null)
        {
            occlusionMaterial.color = maskColor;
        }
    }

    // --- Waypoint text visibility helpers ---
    private List<TextMeshPro> hiddenTexts = new List<TextMeshPro>();
    private Dictionary<TextMeshPro, float> raisedTexts = new Dictionary<TextMeshPro, float>();

    /// <summary>
    /// Before a civilian POV capture: hides text on occluded waypoints and raises
    /// visible waypoint text above the mask so it is never partially clipped.
    /// Reachable (adjacent) waypoints are always kept visible regardless of occlusion.
    /// </summary>
    public void PrepareWaypointText(Vector3 civilianPosition, Transform waypointsParent)
    {
        hiddenTexts.Clear();
        raisedTexts.Clear();

        int obstacleLayerMask = LayerMask.GetMask("Obstacles");
        Vector3 rayOrigin = new Vector3(civilianPosition.x, raycastHeight, civilianPosition.z);

        // Build set of reachable waypoint names (current + adjacent) so they stay visible
        HashSet<string> reachableNames = new HashSet<string>();
        string nearestName = Utils.GetNearestWaypointName(civilianPosition, waypointsParent);
        if (!string.IsNullOrEmpty(nearestName))
        {
            reachableNames.Add(nearestName);
            Transform nearestTransform = waypointsParent.Find(nearestName);
            if (nearestTransform != null)
            {
                var wp = nearestTransform.GetComponent<Waypoint>();
                if (wp != null)
                {
                    foreach (var adj in wp.adjacentWaypoints)
                    {
                        if (adj != null)
                            reachableNames.Add(adj.name);
                    }
                }
            }
        }

        foreach (Transform child in waypointsParent)
        {
            var tmp = child.GetComponentInChildren<TextMeshPro>();
            if (tmp == null) continue;

            // Reachable waypoints are always visible
            bool reachable = reachableNames.Contains(child.name);

            Vector3 wpPos = new Vector3(child.position.x, raycastHeight, child.position.z);
            Vector3 toWaypoint = wpPos - rayOrigin;
            float dist = toWaypoint.magnitude;

            bool visible = reachable || dist <= visibilityRadius;
            if (visible && !reachable)
            {
                // Check line-of-sight through obstacles
                if (Physics.Raycast(rayOrigin, toWaypoint.normalized, dist, obstacleLayerMask))
                    visible = false;
            }

            if (!visible)
            {
                tmp.enabled = false;
                hiddenTexts.Add(tmp);
            }
            else
            {
                // Raise text above the mask plane so it can't be clipped
                float originalY = tmp.transform.position.y;
                raisedTexts[tmp] = originalY;
                Vector3 pos = tmp.transform.position;
                pos.y = heightOffset + 1f;
                tmp.transform.position = pos;
            }
        }
    }

    /// <summary>
    /// After a civilian POV capture: restores all text to its original state.
    /// </summary>
    public void RestoreWaypointText()
    {
        foreach (var tmp in hiddenTexts)
        {
            if (tmp != null) tmp.enabled = true;
        }
        foreach (var kvp in raisedTexts)
        {
            if (kvp.Key != null)
            {
                Vector3 pos = kvp.Key.transform.position;
                pos.y = kvp.Value;
                kvp.Key.transform.position = pos;
            }
        }
        hiddenTexts.Clear();
        raisedTexts.Clear();
    }

    void OnDestroy()
    {
        // Use DestroyImmediate in editor, Destroy at runtime
        if (occlusionMaterial != null)
        {
            if (Application.isPlaying)
                Destroy(occlusionMaterial);
            else
                DestroyImmediate(occlusionMaterial);
        }
        if (occlusionMesh != null)
        {
            if (Application.isPlaying)
                Destroy(occlusionMesh);
            else
                DestroyImmediate(occlusionMesh);
        }
    }
}
