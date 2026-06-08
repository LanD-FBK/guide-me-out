using UnityEngine;

/// <summary>
/// Attach to threat or civilian GameObjects to add a visible marker disc.
/// - Threat markers: placed on "Threats" layer (hidden when threats are hidden)
/// - Civilian markers: inherit parent's layer
/// Does not interfere with NavMesh (no colliders).
/// </summary>
public class EntityMarker : MonoBehaviour
{
    public enum EntityType { Threat, Civilian }

    [Header("Entity Type")]
    public EntityType entityType = EntityType.Threat;

    [Header("Marker Settings")]
    public float markerSize = 3f;
    public float heightOffset = 0.1f;

    [Header("Material (required for builds)")]
    [Tooltip("Assign a material with Unlit/Color shader. If null, creates one at runtime (may fail in builds).")]
    public Material markerMaterial;

    void Start()
    {
        CreateMarker();
    }

    private void CreateMarker()
    {
        // Color based on entity type
        Color color = entityType == EntityType.Threat ? Color.red : Color.blue;

        // Use assigned material or create fallback
        Material mat;
        if (markerMaterial != null)
        {
            mat = new Material(markerMaterial);
            mat.color = color;
        }
        else
        {
            // Fallback: try to create material at runtime (may not work in builds)
            var shader = Shader.Find("Unlit/Color");
            if (shader == null)
            {
                Debug.LogError("[EntityMarker] No material assigned and Unlit/Color shader not found. Marker won't be visible.");
                return;
            }
            mat = new Material(shader);
            mat.color = color;
        }

        // Determine layer based on entity type:
        // - Threat markers: "Threats" layer (hidden when threats are hidden from civilian view)
        // - Civilian markers: same layer as parent (inherits visibility)
        int markerLayer;
        if (entityType == EntityType.Threat)
        {
            markerLayer = LayerMask.NameToLayer("Threats");
            if (markerLayer == -1)
            {
                Debug.LogWarning("[EntityMarker] 'Threats' layer not found. Using default layer.");
                markerLayer = 0;
            }
        }
        else
        {
            // Use parent's layer
            markerLayer = gameObject.layer;
        }

        // Create disc
        string discName = entityType == EntityType.Threat ? "ThreatMarker_Disc" : "CivilianMarker_Disc";
        var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = discName;
        disc.layer = markerLayer;
        disc.transform.SetParent(transform);
        disc.transform.localPosition = Vector3.up * heightOffset;
        disc.transform.localScale = new Vector3(markerSize, 0.05f, markerSize);
        disc.GetComponent<Renderer>().material = mat;
        disc.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Destroy(disc.GetComponent<Collider>());
    }
}
