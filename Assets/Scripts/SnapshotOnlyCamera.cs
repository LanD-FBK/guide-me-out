using UnityEngine;

/// <summary>
/// Disables a camera and its audio listener on awake.
/// Used for cameras that should only be used for programmatic rendering, not continuous display.
/// </summary>
public class SnapshotOnlyCamera : MonoBehaviour
{
    void Awake()
    {
        var audio = GetComponent<AudioListener>();
        if (audio) audio.enabled = false;

        GetComponent<Camera>().enabled = false;
    }
}
