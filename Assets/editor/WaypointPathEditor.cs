using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(WaypointPath))]
public class WaypointPathEditor : Editor
{
    private bool isEditing = false;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        WaypointPath path = (WaypointPath)target;
        GUILayout.Space(10);

        GUI.backgroundColor = isEditing ? Color.cyan : Color.green;
        if (GUILayout.Button(isEditing ? "Editing Waypoints (Shift + Click on Road)" : "Enable Click-to-Place Waypoints", GUILayout.Height(32)))
        {
            isEditing = !isEditing;
            SceneView.RepaintAll();
        }
        GUI.backgroundColor = Color.white;

        if (isEditing)
        {
            EditorGUILayout.HelpBox(
                "• Shift + Left Click pe drum: Adaugă punct nou\n" +
                "• Trage de orice sferă cu mouse-ul: Mută punctul\n" +
                "• Ctrl + Click pe o sferă: Șterge punctul",
                MessageType.Info);
        }

        if (GUILayout.Button("Clear All Waypoints"))
        {
            for (int i = path.transform.childCount - 1; i >= 0; i--)
            {
                Undo.DestroyObjectImmediate(path.transform.GetChild(i).gameObject);
            }
            path.RefreshWaypoints();
        }
    }

    private void OnSceneGUI()
    {
        if (!isEditing) return;

        WaypointPath path = (WaypointPath)target;
        Event e = Event.current;

        // 1. Mutare / Stergere puncte existente
        for (int i = 0; i < path.transform.childCount; i++)
        {
            Transform wp = path.transform.GetChild(i);
            float size = HandleUtility.GetHandleSize(wp.position) * 0.18f;

            // Ctrl + Click -> sterge punctul
            if (e.control && e.type == EventType.MouseDown && e.button == 0)
            {
                float dist = HandleUtility.DistanceToCircle(wp.position, size * 1.4f);
                if (dist < 12f)
                {
                    Undo.DestroyObjectImmediate(wp.gameObject);
                    path.RefreshWaypoints();
                    e.Use();
                    return;
                }
            }

            // Trage de punct cu mouse-ul
            Handles.color = (i == 0) ? Color.green : (i == path.transform.childCount - 1 ? Color.red : Color.yellow);
            EditorGUI.BeginChangeCheck();
            var fmh_72_66_639009088802964222 = Quaternion.identity; Vector3 newPos = Handles.FreeMoveHandle(wp.position, size, Vector3.zero, Handles.SphereHandleCap);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(wp, "Move Waypoint");
                wp.position = newPos;
            }
        }

        // 2. Shift + Click pe drum -> adauga punct nou
        if (e.shift && e.type == EventType.MouseDown && e.button == 0)
        {
            Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                GameObject wpObj = new GameObject($"WP_{path.transform.childCount:D2}");
                Undo.RegisterCreatedObjectUndo(wpObj, "Add Waypoint");
                wpObj.transform.SetParent(path.transform);
                wpObj.transform.position = hit.point + Vector3.up * 0.1f;

                path.RefreshWaypoints();
                e.Use();
            }
        }
    }
}