using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class RenameChildren : MonoBehaviour
{
    public string prefix = "Element";

    public void Rename()
    {
        for (int i = 0; i < transform.childCount; i++)
            transform.GetChild(i).name = $"{prefix}_{i + 1}";
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(RenameChildren))]
public class RenameChildrenEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        if (GUILayout.Button("Rename Children"))
        {
            var script = (RenameChildren)target;
            Undo.RecordObject(script.transform, "Rename Children");
            foreach (Transform child in script.transform)
                Undo.RecordObject(child.gameObject, "Rename Children");
            script.Rename();
        }
    }
}
#endif
