using UnityEngine;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

public class WaypointConnectionHelper : MonoBehaviour
{
    [Header("Auto-Connect Settings")]
    [Tooltip("Maximum distance to consider waypoints as adjacent")]
    public float connectionDistance = 5f;

    [ContextMenu("Auto-Connect Nearby Waypoints")]
    public void AutoConnectNearby()
    {
        Waypoint[] allWaypoints = GetComponentsInChildren<Waypoint>();
        int connectionsAdded = 0;

        #if UNITY_EDITOR
        // Record undo
        Undo.RegisterCompleteObjectUndo(allWaypoints, "Auto-Connect Waypoints");
        #endif

        foreach (var waypoint in allWaypoints)
        {
            // Clear existing connections
            waypoint.adjacentWaypoints.Clear();

            // Find nearby waypoints
            foreach (var other in allWaypoints)
            {
                if (other == waypoint) continue; // Skip self

                float distance = Vector3.Distance(waypoint.transform.position, other.transform.position);

                if (distance <= connectionDistance)
                {
                    waypoint.adjacentWaypoints.Add(other);
                    connectionsAdded++;
                }
            }

            #if UNITY_EDITOR
            // Mark each waypoint as dirty
            EditorUtility.SetDirty(waypoint);
            #endif
        }

        Debug.Log($"Auto-connected {connectionsAdded} waypoint connections");

        #if UNITY_EDITOR
        // Mark the entire scene as dirty and SAVE IT
        EditorSceneManager.MarkSceneDirty(gameObject.scene);
        EditorSceneManager.SaveScene(gameObject.scene);
        Debug.Log("Scene saved with waypoint connections!");
        #endif
    }

    [ContextMenu("Clear All Connections")]
    public void ClearAllConnections()
    {
        Waypoint[] allWaypoints = GetComponentsInChildren<Waypoint>();

        #if UNITY_EDITOR
        Undo.RegisterCompleteObjectUndo(allWaypoints, "Clear Waypoint Connections");
        #endif

        foreach (var waypoint in allWaypoints)
        {
            waypoint.adjacentWaypoints.Clear();

            #if UNITY_EDITOR
            EditorUtility.SetDirty(waypoint);
            #endif
        }

        Debug.Log("Cleared all waypoint connections");

        #if UNITY_EDITOR
        EditorSceneManager.MarkSceneDirty(gameObject.scene);
        EditorSceneManager.SaveScene(gameObject.scene);
        Debug.Log("Scene saved!");
        #endif
    }

    [ContextMenu("Debug - Show Connections")]
    public void DebugShowConnections()
    {
        Waypoint[] allWaypoints = GetComponentsInChildren<Waypoint>();

        foreach (var waypoint in allWaypoints)
        {
            string adjacent = waypoint.GetAdjacentWaypointNames();
            Debug.Log($"Waypoint '{waypoint.name}' → Adjacent: {adjacent}");
        }
    }
}