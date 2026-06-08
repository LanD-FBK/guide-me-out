using UnityEngine;
using System.IO;

/// <summary>
/// Captures and saves screenshots from a camera to disk.
/// Used for saving manual snapshots of the scene for debugging or documentation.
/// </summary>
public class CameraSnapshot : MonoBehaviour
{
    [Header("Camera Settings")]
    public Camera sourceCamera;    // Drag your TopDownCamera here
    public int width = 1024;        // Image width
    public int height = 1024;       // Image height
    public string fileName = "snapshot.png";

    [ContextMenu("Take Snapshot")]
    public void TakeSnapshot()
    {
        if (!sourceCamera)
        {
            Debug.LogError("No camera assigned to CameraSnapshot!");
            return;
        }

        // Build the save path inside your project root: "<ProjectRoot>/Snapshots/snapshot.png"
        string projectRoot = Path.Combine(Application.dataPath, "..");
        string snapshotDir = Path.Combine(projectRoot, "Snapshots");
        string path = Path.Combine(snapshotDir, fileName);

        // Ensure the directory exists
        if (!Directory.Exists(snapshotDir))
            Directory.CreateDirectory(snapshotDir);

        // Create a temporary RenderTexture to capture the camera view
        RenderTexture rt = new RenderTexture(width, height, 24);
        RenderTexture prevTarget = sourceCamera.targetTexture;
        RenderTexture prevActive = RenderTexture.active;

        try
        {
            // Render the camera into the RenderTexture
            sourceCamera.targetTexture = rt;
            sourceCamera.Render();

            // Copy pixels into a Texture2D
            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            // Save the texture to a PNG file
            byte[] bytes = tex.EncodeToPNG();
            File.WriteAllBytes(path, bytes);

            Debug.Log($"[CameraSnapshot] Saved snapshot to: {path}");

#if UNITY_EDITOR
            DestroyImmediate(tex);
#else
            Destroy(tex);
#endif
        }
        finally
        {
            // Restore previous render state
            sourceCamera.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            rt.Release();
            Destroy(rt);
        }
    }
}
