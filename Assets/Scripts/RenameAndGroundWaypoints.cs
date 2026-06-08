using UnityEngine;
using TMPro;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Helper script for setting up waypoints in organic maps.
/// Handles renaming and ground snapping while preserving prefab connections.
/// </summary>
public class WaypointMapHelper : MonoBehaviour
{
    [Header("Ground Snapping")]
    public float maxDistance = 10f;
    public LayerMask groundMask = ~0;
    
    [ContextMenu("1. Snap All To Ground")]
    public void SnapToGround()
    {
        int snapped = 0;
        
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            Vector3 rayStart = child.position + Vector3.up * maxDistance;
            
            if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, maxDistance * 2, groundMask))
            {
                #if UNITY_EDITOR
                Undo.RecordObject(child, "Snap To Ground");
                #endif
                
                child.position = hit.point;
                
                #if UNITY_EDITOR
                // Record prefab modification (keeps prefab link!)
                PrefabUtility.RecordPrefabInstancePropertyModifications(child);
                #endif
                
                snapped++;
            }
        }
        
        Debug.Log($"Snapped {snapped} waypoints to ground");
        
        #if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(gameObject);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        #endif
    }
    
    [ContextMenu("2. Rename Waypoints")]
    public void RenameWaypoints()
    {
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            string newName = (i + 1).ToString();
            
            #if UNITY_EDITOR
            Undo.RecordObject(child.gameObject, "Rename Waypoint");
            #endif
            
            // Rename GameObject
            child.gameObject.name = newName;
            
            // Update TextMeshPro text
            var tmp = child.GetComponentInChildren<TextMeshPro>(true);
            if (tmp != null)
            {
                #if UNITY_EDITOR
                Undo.RecordObject(tmp, "Update TMP Text");
                #endif
                
                tmp.text = newName;
                
                #if UNITY_EDITOR
                // Record prefab modification (keeps prefab link!)
                PrefabUtility.RecordPrefabInstancePropertyModifications(tmp);
                #endif
            }
            
            #if UNITY_EDITOR
            // Record prefab modification for GameObject name
            PrefabUtility.RecordPrefabInstancePropertyModifications(child.gameObject);
            #endif
        }

        Debug.Log($"Renamed {transform.childCount} waypoints");
        
        #if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(gameObject);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        #endif
    }
    
    [ContextMenu("2b. Rename Waypoints Randomly")]
    public void RenameWaypointsRandomly()
    {
        int count = transform.childCount;

        // Create a shuffled list of numbers 1..count
        List<int> numbers = new List<int>(count);
        for (int i = 1; i <= count; i++)
            numbers.Add(i);

        // Fisher-Yates shuffle
        for (int i = numbers.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (numbers[i], numbers[j]) = (numbers[j], numbers[i]);
        }

        for (int i = 0; i < count; i++)
        {
            Transform child = transform.GetChild(i);
            string newName = numbers[i].ToString();

            #if UNITY_EDITOR
            Undo.RecordObject(child.gameObject, "Rename Waypoint Randomly");
            #endif

            child.gameObject.name = newName;

            var tmp = child.GetComponentInChildren<TextMeshPro>(true);
            if (tmp != null)
            {
                #if UNITY_EDITOR
                Undo.RecordObject(tmp, "Update TMP Text");
                #endif

                tmp.text = newName;

                #if UNITY_EDITOR
                PrefabUtility.RecordPrefabInstancePropertyModifications(tmp);
                #endif
            }

            #if UNITY_EDITOR
            PrefabUtility.RecordPrefabInstancePropertyModifications(child.gameObject);
            #endif
        }

        Debug.Log($"Randomly renamed {count} waypoints");

        #if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(gameObject);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        #endif
    }

    [ContextMenu("2c. Rename Waypoints with Two-Letter Names")]
    public void RenameWaypointsWithLetterNames()
    {
        int count = transform.childCount;

        // Generate all two-letter combinations AA..ZZ (676 total)
        var letterNames = new List<string>();
        for (char a = 'A'; a <= 'Z'; a++)
            for (char b = 'A'; b <= 'Z'; b++)
                letterNames.Add($"{a}{b}");

        // Fisher-Yates shuffle so assignment order is fully random
        for (int i = letterNames.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (letterNames[i], letterNames[j]) = (letterNames[j], letterNames[i]);
        }

        for (int i = 0; i < count; i++)
        {
            Transform child = transform.GetChild(i);
            string newName = letterNames[i];

            #if UNITY_EDITOR
            Undo.RecordObject(child.gameObject, "Rename Waypoint With Letters");
            #endif

            child.gameObject.name = newName;

            var tmp = child.GetComponentInChildren<TextMeshPro>(true);
            if (tmp != null)
            {
                #if UNITY_EDITOR
                Undo.RecordObject(tmp, "Update TMP Text");
                #endif

                tmp.text = newName;

                #if UNITY_EDITOR
                PrefabUtility.RecordPrefabInstancePropertyModifications(tmp);
                #endif
            }

            #if UNITY_EDITOR
            PrefabUtility.RecordPrefabInstancePropertyModifications(child.gameObject);
            #endif
        }

        Debug.Log($"Renamed {count} waypoints with two-letter names");

        #if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(gameObject);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        #endif
    }

    [ContextMenu("3. Do Both (Snap + Rename)")]
    public void SnapAndRename()
    {
        SnapToGround();
        RenameWaypoints();
    }
}