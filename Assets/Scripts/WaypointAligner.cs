using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif
using TMPro; // ⬅ important

/// <summary>
/// Editor tool for generating a grid of waypoints aligned to a plane.
/// Creates waypoint prefabs at grid intersections with automatic labeling and positioning.
/// Supports custom grid dimensions, edge padding, and ground snapping.
/// </summary>
[ExecuteAlways]
public class WaypointGridCreator : MonoBehaviour
{
    [Header("References")]
    public Transform plane;
    public GameObject waypointPrefab;

    [Header("Grid Settings")]
    public int rows = 6;
    public int cols = 6;
    public float edgePadding = 0f;

    [Header("Placement Options")]
    public bool snapToGround = true;
    public LayerMask groundMask = ~0;
    public float groundYOffset = 0.0f;
    public bool alignRotationToPlane = false;

    [Header("Labeling")]
    public LabelMode labelMode = LabelMode.Sequential;  // 1,2,3...
    public int startIndex = 1;                          // first number
    public string prefix = "";                          // e.g., "A-"
    public string suffix = "";                          // e.g., ""
    public int zeroPadWidth = 0;                        // e.g., 3 -> 001, 002
    public bool useRowMajorOrder = true;                // row-by-row vs column-by-column

    public enum LabelMode { Sequential, GridCoords }    // GridCoords -> "x,y"

    // ---------- Utility ----------
    void GetPlaneSize(Transform t, out float sizeX, out float sizeZ)
    {
        var mf = t.GetComponent<MeshFilter>();
        if (mf && mf.sharedMesh && mf.sharedMesh.name.Contains("Plane"))
        {
            Vector3 s = t.lossyScale;
            sizeX = 10f * Mathf.Abs(s.x);
            sizeZ = 10f * Mathf.Abs(s.z);
            return;
        }
        var rend = t.GetComponent<Renderer>();
        if (rend)
        {
            Vector3 b = rend.bounds.size;
            sizeX = Vector3.Project(b, t.right).magnitude;
            sizeZ = Vector3.Project(b, t.forward).magnitude;
            return;
        }
        sizeX = sizeZ = 10f;
        Debug.LogWarning("WaypointGridCreator: Could not infer plane size; assuming 10x10.");
    }

    Vector3 GetIntersectionPosition(int xIndex, int yIndex)
    {
        GetPlaneSize(plane, out float sizeX, out float sizeZ);

        Vector3 center = plane.position;
        Vector3 right = plane.right;
        Vector3 fwd = plane.forward;
        Vector3 up = plane.up;

        float usableX = Mathf.Max(0f, sizeX - 2f * edgePadding);
        float usableZ = Mathf.Max(0f, sizeZ - 2f * edgePadding);
        float cellW = usableX / Mathf.Max(1, cols);
        float cellD = usableZ / Mathf.Max(1, rows);

        Vector3 start = center
            - right * (sizeX * 0.5f - edgePadding)
            - fwd   * (sizeZ * 0.5f - edgePadding);

        float offX = cellW * xIndex;
        float offZ = cellD * yIndex;

        Vector3 pos = start + right * offX + fwd * offZ;

        if (snapToGround)
        {
            Vector3 rayStart = pos + up * 1000f;
            if (Physics.Raycast(rayStart, -up, out RaycastHit hit, 5000f, groundMask, QueryTriggerInteraction.Ignore))
                pos = hit.point + up * groundYOffset;
        }

        return pos;
    }

#if UNITY_EDITOR
    [ContextMenu("Generate Waypoints")]
    public void Generate()
    {
        if (!plane || !waypointPrefab)
        {
            Debug.LogError("WaypointGridCreator: Assign both 'plane' and 'waypointPrefab'.");
            return;
        }

        ClearWaypoints();

        Quaternion rot = alignRotationToPlane
            ? Quaternion.LookRotation(plane.forward, plane.up)
            : Quaternion.identity;

        int total = 0;
        int index = startIndex;

        // Note: intersections are 0..cols by 0..rows  => (cols+1)*(rows+1)
        for (int y = 0; y <= rows; y++)
        {
            for (int x = 0; x <= cols; x++)
            {
                int lx = useRowMajorOrder ? x : y;
                int ly = useRowMajorOrder ? y : x;

                Vector3 pos = GetIntersectionPosition(x, y);

                GameObject wp = PrefabUtility.InstantiatePrefab(waypointPrefab, transform) as GameObject;

                // name = "x_y"
                string label = $"{x}_{y}";
                wp.name = label;

                // position/rotation as you already do...
                wp.transform.position = pos;
                wp.transform.rotation = rot;

                // set TMP child text to match the name
                var tmp = wp.GetComponentInChildren<TMPro.TextMeshPro>(true);
                if (tmp) tmp.text = label;
                else
                {
                    var tmpu = wp.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
                    if (tmpu) tmpu.text = label;
                }

                if (labelMode == LabelMode.Sequential) index++;
                total++;
            }
        }

        Debug.Log($"WaypointGridCreator: Generated + labeled {total} waypoints under '{transform.name}'.");
    }

    string ComposeLabelText(int seqIndex, int gridX, int gridY, int orderX, int orderY)
    {
        switch (labelMode)
        {
            case LabelMode.GridCoords:
                return $"{prefix}{gridX},{gridY}{suffix}";
            case LabelMode.Sequential:
            default:
                string n = zeroPadWidth > 0
                    ? seqIndex.ToString(new string('0', zeroPadWidth))
                    : seqIndex.ToString();
                return $"{prefix}{n}{suffix}";
        }
    }

    [ContextMenu("Clear Waypoints")]
    public void ClearWaypoints()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var child = transform.GetChild(i).gameObject;
#if UNITY_EDITOR
            if (!Application.isPlaying) DestroyImmediate(child);
            else Destroy(child);
#else
            Destroy(child);
#endif
        }
    }

    [CustomEditor(typeof(WaypointGridCreator))]
    public class WaypointGridCreatorEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            GUILayout.Space(10);
            if (GUILayout.Button("Generate Waypoints"))
            {
                ((WaypointGridCreator)target).Generate();
            }
            if (GUILayout.Button("Clear Waypoints"))
            {
                ((WaypointGridCreator)target).ClearWaypoints();
            }
        }
    }
#endif
}
