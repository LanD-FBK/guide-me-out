using UnityEngine;

/// <summary>
/// Generates a grid of cube obstacles on a plane for creating urban environments.
/// Supports configurable grid layout, cube sizes, and random height variation.
/// </summary>
public class GridCubePlacer : MonoBehaviour
{
    [Header("Base (Unity Plane)")]
    public Transform plane;             // The ground plane
    [Tooltip("Margin around the grid on all sides (meters)")]
    public float edgePadding = 0f;
    [Tooltip("Override automatic plane size detection with manual values")]
    public bool useManualPlaneSize = false;
    [Tooltip("Manual plane size in world units (X = width, Y = depth)")]
    public Vector2 manualPlaneSize = new Vector2(100f, 100f);

    [Header("Grid Layout")]
    public int rows = 6;
    public int cols = 6;

    [Header("Cube Size")]
    [Tooltip("If true, cubes automatically fit their cells (ignores fixed size).")]
    public bool fitToCell = true;
    public Vector2 fixedCubeSize = new Vector2(5f, 5f);   // width (x) and depth (z)
    public float height = 6f;
    public bool randomizeHeight = false;
    public Vector2 randomHeightRange = new Vector2(4f, 20f);

    [Header("Visuals")]
    public Material cubeMaterial;
    public bool markStatic = true;
    public int seed = 12345;

    const string ROOT_NAME = "_Cubes";

    [ContextMenu("Generate Cubes")]
    public void Generate()
    {
        if (!plane)
        {
            Debug.LogError("GridCubePlacer: Assign the Plane transform first.");
            return;
        }

        ClearRootChildren();

        if (rows < 1 || cols < 1)
        {
            Debug.LogError("GridCubePlacer: rows and cols must be >= 1.");
            return;
        }

        // Get plane world size
        GetPlaneSize(plane, out float sizeX, out float sizeZ);

        // Usable area inside uniform padding
        float usableX = Mathf.Max(0f, sizeX - 2f * edgePadding);
        float usableZ = Mathf.Max(0f, sizeZ - 2f * edgePadding);

        if (usableX <= 0f || usableZ <= 0f)
        {
            Debug.LogError("GridCubePlacer: edgePadding too large for plane size.");
            return;
        }

        float cellW = usableX / cols;
        float cellD = usableZ / rows;

        // Create parent
        var root = new GameObject(ROOT_NAME);
        root.transform.SetParent(transform, false);

        // Orientation vectors (so rotation of plane works)
        Vector3 right = plane.right;
        Vector3 forward = plane.forward;
        Vector3 up = plane.up;

        // Bottom-left *inner* corner of the usable area (after padding)
        Vector3 center = plane.position;
        Vector3 start = center
            - right * (sizeX * 0.5f - edgePadding)
            - forward * (sizeZ * 0.5f - edgePadding);

        if (randomizeHeight) Random.InitState(seed);

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                float offX = (c + 0.5f) * cellW;
                float offZ = (r + 0.5f) * cellD;
                Vector3 cellCenter = start + right * offX + forward * offZ;

                float w = fitToCell ? cellW : fixedCubeSize.x;
                float d = fitToCell ? cellD : fixedCubeSize.y;
                float h = randomizeHeight
                    ? Random.Range(randomHeightRange.x, randomHeightRange.y)
                    : height;

                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = $"Cube_{r}_{c}";
                cube.transform.SetParent(root.transform, true);
                cube.transform.position = cellCenter + up * (h * 0.5f);
                cube.transform.rotation = Quaternion.LookRotation(forward, up);
                cube.transform.localScale = new Vector3(w, h, d);

                if (cubeMaterial)
                    cube.GetComponent<Renderer>().sharedMaterial = cubeMaterial;

                if (markStatic) cube.isStatic = true;
            }
        }

        Debug.Log($"GridCubePlacer: Generated {rows * cols} cubes on plane {plane.name} (size: {sizeX}x{sizeZ}, usable: {usableX}x{usableZ}).");
    }

    [ContextMenu("Clear Cubes")]
    public void ClearCubes() => ClearRootChildren();

    void ClearRootChildren()
    {
        var child = transform.Find(ROOT_NAME);
        if (!child) return;
#if UNITY_EDITOR
        if (!Application.isPlaying) DestroyImmediate(child.gameObject);
        else Destroy(child.gameObject);
#else
        Destroy(child.gameObject);
#endif
    }

    void GetPlaneSize(Transform t, out float x, out float z)
    {
        // Use manual size if enabled
        if (useManualPlaneSize)
        {
            x = manualPlaneSize.x;
            z = manualPlaneSize.y;
            return;
        }

        var mf = t.GetComponent<MeshFilter>();
        if (mf && mf.sharedMesh && mf.sharedMesh.name.Contains("Plane"))
        {
            Vector3 s = t.lossyScale;
            x = 10f * Mathf.Abs(s.x);
            z = 10f * Mathf.Abs(s.z);
            return;
        }

        var rend = t.GetComponent<Renderer>();
        if (rend)
        {
            Vector3 size = rend.bounds.size;
            x = Vector3.Project(size, t.right).magnitude;
            z = Vector3.Project(size, t.forward).magnitude;
            return;
        }

        x = z = 10f;
        Debug.LogWarning("GridCubePlacer: Could not find MeshFilter/Renderer on plane; assuming 10x10.");
    }
}
