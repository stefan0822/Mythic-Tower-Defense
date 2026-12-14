using System.Collections.Generic;
using UnityEngine;

public class WaypointPath : MonoBehaviour
{
    public Transform[] waypoints;
    public Color pathColor = Color.cyan;
    public float pointSize = 2.5f;

    [Header("Auto-Generate from Roads (Optional)")]
    [Tooltip("Trage aici bucățile de drum (EditableRoad) în ordinea în care merg inamicii")]
    public List<EditableRoad> roadSegments = new List<EditableRoad>();

    private void Awake()
    {
        RefreshWaypoints();
    }

    public void RefreshWaypoints()
    {
        waypoints = new Transform[transform.childCount];
        for (int i = 0; i < transform.childCount; i++)
        {
            waypoints[i] = transform.GetChild(i);
        }
    }

    [ContextMenu("Generate Waypoints From Road Segments")]
    public void GenerateFromRoads()
    {
        // Șterge copiii vechi
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(transform.GetChild(i).gameObject);
        }

        int index = 0;
        Vector3 lastAddedPos = Vector3.positiveInfinity;

        foreach (EditableRoad road in roadSegments)
        {
            if (road == null || road.localPoints == null) continue;

            for (int i = 0; i < road.localPoints.Count; i++)
            {
                Vector3 worldPos = road.transform.TransformPoint(road.localPoints[i]);

                // Evită dublarea punctului de îmbinare dintre două segmente de drum
                if (Vector3.Distance(worldPos, lastAddedPos) < 1.5f)
                    continue;

                GameObject wp = new GameObject($"WP_{index:D2}");
                wp.transform.SetParent(transform);
                wp.transform.position = worldPos;
                lastAddedPos = worldPos;
                index++;
            }
        }

        RefreshWaypoints();
    }

    private void OnDrawGizmos()
    {
        int count = transform.childCount;
        if (count == 0) return;

        for (int i = 0; i < count; i++)
        {
            Transform current = transform.GetChild(i);
            if (current == null) continue;

            // Primul punct (poarta) e verde, ultimul (centrul) e rosu, restul cyan
            if (i == 0) Gizmos.color = Color.green;
            else if (i == count - 1) Gizmos.color = Color.red;
            else Gizmos.color = pathColor;

            Gizmos.DrawSphere(current.position, pointSize);

            if (i < count - 1)
            {
                Transform next = transform.GetChild(i + 1);
                if (next != null)
                {
                    Gizmos.color = pathColor;
                    Gizmos.DrawLine(current.position, next.position);
                }
            }
        }
    }
}