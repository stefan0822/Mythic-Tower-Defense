using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class NewRoadGeneratorEditor : EditorWindow
{
    private enum RoadShape
    {
        Custom,
        Circle,
        Rectangle,
        Trapezoid,
        RegularPolygon
    }

    private readonly List<Vector3> points = new();

    private RoadShape selectedShape = RoadShape.Custom;
    private Material roadMaterial;
    private float groundY = 3.1f;
    private float zFightOffset = 0.02f;
    private float roadWidth = 7f;
    private float textureLength = 7f;
    private bool closedLoop = false;
    private bool generateWaypoints = true;

    private Vector3 shapeCenter = Vector3.zero;
    private float shapeRotationY = 0f;

    // Circle
    private float circleRadius = 20f;
    private int circleSegments = 36;
    private float circleArcAngle = 360f;

    // Rectangle / Square
    private float rectWidth = 30f;
    private float rectLength = 30f;
    private float cornerRadius = 3f;
    private int cornerSegments = 6;

    // Trapezoid
    private float trapBottomWidth = 40f;
    private float trapTopWidth = 22f;
    private float trapHeight = 30f;

    // Regular Polygon
    private int polygonSides = 8;
    private float polygonRadius = 25f;

    private bool drawing = false;
    private Vector2 scrollPos;

    [MenuItem("Tools/New Road Generator")]
    public static void Open()
    {
        GetWindow<NewRoadGeneratorEditor>("New Road Generator");
    }

    private void OnEnable()
    {
        SceneView.duringSceneGui += OnSceneGUI;
        Selection.selectionChanged += Repaint;
        RebuildShapePoints();
    }

    private void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
        Selection.selectionChanged -= Repaint;
    }

    private void OnGUI()
    {
        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

        GUILayout.Label("Tower Defense - Road Generator", EditorStyles.boldLabel);

        // --- CONVERT OLD ROADS SECTION ---
        GameObject sel = Selection.activeGameObject;
        if (sel != null)
        {
            MeshFilter selMf = sel.GetComponent<MeshFilter>();
            EditableRoad selEditable = sel.GetComponent<EditableRoad>();

            if (selMf != null && selMf.sharedMesh != null && selEditable == null)
            {
                EditorGUILayout.BeginVertical("box");
                GUILayout.Label($"Selected Legacy Mesh: {sel.name}", EditorStyles.boldLabel);
                GUI.backgroundColor = new Color(1f, 0.85f, 0.3f);
                if (GUILayout.Button("Convert Selected Road to Editable", GUILayout.Height(26)))
                {
                    ConvertLegacyMeshToEditable(sel);
                }
                GUI.backgroundColor = Color.white;
                EditorGUILayout.EndVertical();
                GUILayout.Space(6);
            }
        }

        EditorGUI.BeginChangeCheck();

        selectedShape = (RoadShape)EditorGUILayout.EnumPopup("Road Shape", selectedShape);

        GUILayout.Space(5);
        GUILayout.Label("Dimensions & Material", EditorStyles.boldLabel);

        groundY = EditorGUILayout.FloatField("Base Ground Y", groundY);
        zFightOffset = EditorGUILayout.Slider("Anti Z-Fight Offset", zFightOffset, 0f, 0.2f);
        roadWidth = EditorGUILayout.FloatField("Road Width", roadWidth);
        textureLength = EditorGUILayout.FloatField("Texture Length", textureLength);
        roadMaterial = (Material)EditorGUILayout.ObjectField("Road Material", roadMaterial, typeof(Material), false);
        generateWaypoints = EditorGUILayout.Toggle("Generate Waypoint Objects", generateWaypoints);

        GUILayout.Space(8);

        if (selectedShape == RoadShape.Custom)
        {
            closedLoop = EditorGUILayout.Toggle("Closed Loop", closedLoop);

            GUILayout.Space(5);
            drawing = GUILayout.Toggle(drawing, drawing ? "Drawing Active (Shift + Click)" : "Enable Shift + Click", "Button");

            EditorGUILayout.HelpBox(
                "• Shift + Left Click: Add point\n" +
                "• Drag any cyan sphere: Move point\n" +
                "• Click green square on segment: Insert point\n" +
                "• Ctrl + Click sphere: Delete point",
                MessageType.Info);

            GUILayout.Label("Points: " + points.Count);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Undo Last Point"))
            {
                if (points.Count > 0)
                    points.RemoveAt(points.Count - 1);
                SceneView.RepaintAll();
            }

            if (GUILayout.Button("Clear Points"))
            {
                points.Clear();
                SceneView.RepaintAll();
            }
            EditorGUILayout.EndHorizontal();
        }
        else
        {
            drawing = false;

            GUILayout.Label("Shape Placement", EditorStyles.boldLabel);
            Vector2 centerXZ = EditorGUILayout.Vector2Field("Center (X, Z)", new Vector2(shapeCenter.x, shapeCenter.z));
            shapeCenter = new Vector3(centerXZ.x, groundY + zFightOffset, centerXZ.y);
            shapeRotationY = EditorGUILayout.Slider("Rotation Y (deg)", shapeRotationY, 0f, 360f);

            if (GUILayout.Button("Center on Scene View Camera"))
            {
                if (SceneView.lastActiveSceneView != null)
                {
                    Vector3 pivot = SceneView.lastActiveSceneView.pivot;
                    shapeCenter = new Vector3(pivot.x, groundY + zFightOffset, pivot.z);
                    RebuildShapePoints();
                }
            }

            GUILayout.Space(8);
            GUILayout.Label($"{selectedShape} Parameters", EditorStyles.boldLabel);

            switch (selectedShape)
            {
                case RoadShape.Circle:
                    circleRadius = Mathf.Max(1f, EditorGUILayout.FloatField("Radius", circleRadius));
                    circleSegments = EditorGUILayout.IntSlider("Segments", circleSegments, 8, 128);
                    circleArcAngle = EditorGUILayout.Slider("Arc Angle (deg)", circleArcAngle, 30f, 360f);
                    closedLoop = Mathf.Approximately(circleArcAngle, 360f);
                    break;

                case RoadShape.Rectangle:
                    rectWidth = Mathf.Max(2f, EditorGUILayout.FloatField("Width (X)", rectWidth));
                    rectLength = Mathf.Max(2f, EditorGUILayout.FloatField("Length (Z)", rectLength));
                    float maxCorner = Mathf.Min(rectWidth, rectLength) * 0.45f;
                    cornerRadius = EditorGUILayout.Slider("Corner Radius", cornerRadius, 0f, maxCorner);
                    if (cornerRadius > 0.01f)
                        cornerSegments = EditorGUILayout.IntSlider("Corner Smoothness", cornerSegments, 2, 16);
                    closedLoop = EditorGUILayout.Toggle("Closed Loop", closedLoop);
                    break;

                case RoadShape.Trapezoid:
                    trapBottomWidth = Mathf.Max(2f, EditorGUILayout.FloatField("Bottom Width", trapBottomWidth));
                    trapTopWidth = Mathf.Max(2f, EditorGUILayout.FloatField("Top Width", trapTopWidth));
                    trapHeight = Mathf.Max(2f, EditorGUILayout.FloatField("Height (Z)", trapHeight));
                    float maxTrapCorner = Mathf.Min(Mathf.Min(trapBottomWidth, trapTopWidth), trapHeight) * 0.4f;
                    cornerRadius = EditorGUILayout.Slider("Corner Radius", cornerRadius, 0f, maxTrapCorner);
                    if (cornerRadius > 0.01f)
                        cornerSegments = EditorGUILayout.IntSlider("Corner Smoothness", cornerSegments, 2, 16);
                    closedLoop = EditorGUILayout.Toggle("Closed Loop", closedLoop);
                    break;

                case RoadShape.RegularPolygon:
                    polygonSides = EditorGUILayout.IntSlider("Sides", polygonSides, 3, 16);
                    polygonRadius = Mathf.Max(1f, EditorGUILayout.FloatField("Radius", polygonRadius));
                    closedLoop = EditorGUILayout.Toggle("Closed Loop", closedLoop);
                    break;
            }
        }

        if (EditorGUI.EndChangeCheck() && selectedShape != RoadShape.Custom)
        {
            RebuildShapePoints();
            SceneView.RepaintAll();
        }

        GUILayout.Space(12);

        GUI.backgroundColor = new Color(0.4f, 0.9f, 0.5f);
        if (GUILayout.Button("Generate Road", GUILayout.Height(32)))
        {
            GenerateRoad();
        }
        GUI.backgroundColor = Color.white;

        EditorGUILayout.EndScrollView();
    }

    private void ConvertLegacyMeshToEditable(GameObject roadObj)
    {
        MeshFilter mf = roadObj.GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) return;

        Vector3[] verts = mf.sharedMesh.vertices;
        if (verts == null || verts.Length < 4 || verts.Length % 2 != 0)
        {
            EditorUtility.DisplayDialog("Cannot Convert", "This mesh doesn't match the paired-vertex strip format of generated roads.", "OK");
            return;
        }

        Undo.RecordObject(roadObj, "Convert Legacy Road");

        int ringCount = verts.Length / 2;
        List<Vector3> extractedLocalPoints = new List<Vector3>(ringCount);
        for (int i = 0; i < ringCount; i++)
        {
            Vector3 centerLocal = (verts[i * 2] + verts[i * 2 + 1]) * 0.5f;
            extractedLocalPoints.Add(centerLocal);
        }

        float detectedWidth = Vector3.Distance(verts[0], verts[1]);

        // Give it a fresh editable mesh instance so we don't overwrite shared assets unintentionally
        Mesh instanceMesh = Instantiate(mf.sharedMesh);
        instanceMesh.name = roadObj.name + "_EditableMesh";
        mf.sharedMesh = instanceMesh;

        EditableRoad editable = Undo.AddComponent<EditableRoad>(roadObj);
        editable.localPoints = extractedLocalPoints;
        editable.roadWidth = detectedWidth > 0.1f ? detectedWidth : roadWidth;
        editable.textureLength = textureLength;
        editable.closedLoop = false;
        editable.updateWaypointsOnRebuild = generateWaypoints;

        if (generateWaypoints && roadObj.transform.Find("Waypoints") == null)
        {
            GameObject wpParent = new GameObject("Waypoints");
            wpParent.transform.SetParent(roadObj.transform, false);
        }

        editable.RebuildMesh();
        EditorUtility.SetDirty(roadObj);
        SceneView.RepaintAll();
        Debug.Log($"Converted '{roadObj.name}' ({ringCount} control points) to EditableRoad!");
    }

    private void RebuildShapePoints()
    {
        if (selectedShape == RoadShape.Custom)
            return;

        points.Clear();
        float finalY = groundY + zFightOffset;
        shapeCenter.y = finalY;

        List<Vector3> localPoints = new();

        switch (selectedShape)
        {
            case RoadShape.Circle:
                {
                    bool isFull = Mathf.Approximately(circleArcAngle, 360f);
                    int count = isFull ? circleSegments : circleSegments + 1;
                    float radTotal = circleArcAngle * Mathf.Deg2Rad;

                    for (int i = 0; i < count; i++)
                    {
                        float t = (float)i / circleSegments;
                        float angle = t * radTotal;
                        localPoints.Add(new Vector3(Mathf.Cos(angle) * circleRadius, 0f, Mathf.Sin(angle) * circleRadius));
                    }
                    break;
                }

            case RoadShape.Rectangle:
                {
                    float hw = rectWidth * 0.5f;
                    float hl = rectLength * 0.5f;
                    Vector3[] corners =
                    {
                    new Vector3(-hw, 0f, -hl),
                    new Vector3(-hw, 0f,  hl),
                    new Vector3( hw, 0f,  hl),
                    new Vector3( hw, 0f, -hl)
                };
                    localPoints.AddRange(BuildRoundedPolygon(corners, cornerRadius, cornerSegments));
                    break;
                }

            case RoadShape.Trapezoid:
                {
                    float hBottom = trapBottomWidth * 0.5f;
                    float hTop = trapTopWidth * 0.5f;
                    float hh = trapHeight * 0.5f;
                    Vector3[] corners =
                    {
                    new Vector3(-hBottom, 0f, -hh),
                    new Vector3(-hTop,    0f,  hh),
                    new Vector3( hTop,    0f,  hh),
                    new Vector3( hBottom, 0f, -hh)
                };
                    localPoints.AddRange(BuildRoundedPolygon(corners, cornerRadius, cornerSegments));
                    break;
                }

            case RoadShape.RegularPolygon:
                {
                    for (int i = 0; i < polygonSides; i++)
                    {
                        float angle = (i / (float)polygonSides) * Mathf.PI * 2f;
                        localPoints.Add(new Vector3(Mathf.Cos(angle) * polygonRadius, 0f, Mathf.Sin(angle) * polygonRadius));
                    }
                    break;
                }
        }

        Quaternion rot = Quaternion.Euler(0f, shapeRotationY, 0f);
        foreach (Vector3 lp in localPoints)
        {
            Vector3 worldPos = shapeCenter + rot * lp;
            worldPos.y = finalY;
            points.Add(worldPos);
        }
    }

    private List<Vector3> BuildRoundedPolygon(Vector3[] corners, float radius, int segmentsPerCorner)
    {
        List<Vector3> result = new();
        int count = corners.Length;

        if (radius <= 0.01f)
        {
            result.AddRange(corners);
            return result;
        }

        for (int i = 0; i < count; i++)
        {
            Vector3 prev = corners[(i - 1 + count) % count];
            Vector3 curr = corners[i];
            Vector3 next = corners[(i + 1) % count];

            Vector3 dirToPrev = (prev - curr).normalized;
            Vector3 dirToNext = (next - curr).normalized;

            float maxAllowedRadius = Mathf.Min(
                Vector3.Distance(curr, prev) * 0.45f,
                Vector3.Distance(curr, next) * 0.45f
            );
            float r = Mathf.Min(radius, maxAllowedRadius);

            float angle = Vector3.Angle(dirToPrev, dirToNext) * Mathf.Deg2Rad;
            float distAlongEdge = r / Mathf.Tan(angle * 0.5f);

            Vector3 pStart = curr + dirToPrev * distAlongEdge;
            Vector3 pEnd = curr + dirToNext * distAlongEdge;

            for (int s = 0; s <= segmentsPerCorner; s++)
            {
                float t = s / (float)segmentsPerCorner;
                Vector3 pt = Mathf.Pow(1f - t, 2f) * pStart +
                             2f * (1f - t) * t * curr +
                             Mathf.Pow(t, 2f) * pEnd;
                result.Add(pt);
            }
        }

        return result;
    }

    private void OnSceneGUI(SceneView sceneView)
    {
        Event e = Event.current;
        if (e == null) return;

        float finalY = groundY + zFightOffset;

        if (selectedShape != RoadShape.Custom)
        {
            EditorGUI.BeginChangeCheck();
            shapeCenter.y = finalY;
            Vector3 newCenter = Handles.PositionHandle(shapeCenter, Quaternion.Euler(0f, shapeRotationY, 0f));
            if (EditorGUI.EndChangeCheck())
            {
                shapeCenter = new Vector3(newCenter.x, finalY, newCenter.z);
                RebuildShapePoints();
                Repaint();
            }
        }

        for (int i = 0; i < points.Count; i++)
        {
            Vector3 pt = points[i];
            pt.y = finalY;
            points[i] = pt;

            float handleSize = HandleUtility.GetHandleSize(pt) * (selectedShape == RoadShape.Custom ? 0.14f : 0.08f);

            if (selectedShape == RoadShape.Custom && e.control)
            {
                Handles.color = Color.red;
                if (Handles.Button(pt, Quaternion.identity, handleSize * 1.2f, handleSize * 1.2f, Handles.SphereHandleCap))
                {
                    points.RemoveAt(i);
                    Repaint();
                    sceneView.Repaint();
                    break;
                }
            }
            else
            {
                Handles.color = Color.cyan;
                EditorGUI.BeginChangeCheck();
                Vector3 moved = Handles.FreeMoveHandle(pt, handleSize, Vector3.zero, Handles.SphereHandleCap);
                if (EditorGUI.EndChangeCheck())
                {
                    if (selectedShape != RoadShape.Custom)
                        selectedShape = RoadShape.Custom;

                    points[i] = new Vector3(moved.x, finalY, moved.z);
                    Repaint();
                }
            }

            if (i > 0)
            {
                Handles.color = Color.cyan;
                Handles.DrawLine(points[i - 1], points[i]);
            }
        }

        if (selectedShape == RoadShape.Custom && points.Count >= 2 && !e.control)
        {
            int segCount = closedLoop ? points.Count : points.Count - 1;
            for (int i = 0; i < segCount; i++)
            {
                Vector3 a = points[i];
                Vector3 b = points[(i + 1) % points.Count];
                Vector3 mid = (a + b) * 0.5f;
                float midSize = HandleUtility.GetHandleSize(mid) * 0.09f;

                Handles.color = Color.green;
                if (Handles.Button(mid, Quaternion.identity, midSize, midSize, Handles.DotHandleCap))
                {
                    points.Insert(i + 1, mid);
                    Repaint();
                    sceneView.Repaint();
                    break;
                }
            }
        }

        if (closedLoop && points.Count > 2)
        {
            Handles.color = Color.green;
            Handles.DrawLine(points[points.Count - 1], points[0]);
        }

        if (points.Count >= 2)
        {
            Handles.color = new Color(1f, 0.8f, 0f, 0.45f);
            float hw = roadWidth * 0.5f;
            for (int i = 0; i < points.Count; i++)
            {
                if (!closedLoop && i == points.Count - 1) break;
                Vector3 a = points[i];
                Vector3 b = points[(i + 1) % points.Count];
                Vector3 dir = (b - a).normalized;
                Vector3 side = new Vector3(-dir.z, 0f, dir.x) * hw;
                Handles.DrawLine(a + side, b + side);
                Handles.DrawLine(a - side, b - side);
            }
        }

        if (!drawing || selectedShape != RoadShape.Custom)
            return;

        if (e.shift && !e.alt && e.type == EventType.Layout)
        {
            HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
        }

        if (e.type == EventType.MouseDown && e.button == 0 && e.shift && !e.alt)
        {
            Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
            Plane plane = new Plane(Vector3.up, new Vector3(0, finalY, 0));

            if (plane.Raycast(ray, out float distance))
            {
                Vector3 p = ray.GetPoint(distance);
                p.y = finalY;

                if (points.Count == 0 || Vector3.Distance(points[points.Count - 1], p) > 0.1f)
                {
                    points.Add(p);
                }

                Repaint();
                sceneView.Repaint();
            }

            e.Use();
        }
    }

    private void GenerateRoad()
    {
        if (points.Count < 2 || roadWidth <= 0.01f || textureLength <= 0.01f)
        {
            EditorUtility.DisplayDialog(
                "Invalid Road",
                "Add at least 2 points and use positive dimensions.",
                "OK");
            return;
        }

        GameObject road = new GameObject($"Road_{selectedShape}");
        Undo.RegisterCreatedObjectUndo(road, "Generate Road");

        Vector3 avgCenter = Vector3.zero;
        foreach (var p in points) avgCenter += p;
        avgCenter /= points.Count;
        road.transform.position = avgCenter;

        MeshFilter filter = road.AddComponent<MeshFilter>();
        MeshRenderer renderer = road.AddComponent<MeshRenderer>();

        if (roadMaterial != null)
        {
            renderer.sharedMaterial = roadMaterial;
        }
        else
        {
            Shader fallbackShader = Shader.Find("Universal Render Pipeline/Lit");
            if (fallbackShader == null)
                fallbackShader = Shader.Find("Standard");

            if (fallbackShader != null)
                renderer.sharedMaterial = new Material(fallbackShader);
        }

        road.AddComponent<MeshCollider>();

        EditableRoad editable = road.AddComponent<EditableRoad>();
        editable.roadWidth = roadWidth;
        editable.textureLength = textureLength;
        editable.closedLoop = closedLoop && points.Count >= 3;
        editable.updateWaypointsOnRebuild = generateWaypoints;

        foreach (var p in points)
            editable.localPoints.Add(road.transform.InverseTransformPoint(p));

        if (generateWaypoints)
        {
            GameObject wpParent = new GameObject("Waypoints");
            wpParent.transform.SetParent(road.transform, false);
        }

        editable.RebuildMesh();

        if (filter.sharedMesh == null)
        {
            Debug.LogError("Road mesh could not be generated. Check points and dimensions.");
            DestroyImmediate(road);
            return;
        }

        const string folder = "Assets/GeneratedRoadMeshes";
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets", "GeneratedRoadMeshes");

        string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/RoadMesh_{selectedShape}.asset");
        AssetDatabase.CreateAsset(filter.sharedMesh, path);
        AssetDatabase.SaveAssets();

        Selection.activeGameObject = road;

        if (selectedShape == RoadShape.Custom)
        {
            drawing = false;
            points.Clear();
        }

        SceneView.RepaintAll();
        Repaint();
        Debug.Log($"Road ({selectedShape}) generated successfully at {path}!");
    }

    [CustomEditor(typeof(EditableRoad))]
    public class EditableRoadInspector : Editor
    {
        private bool editMode = true;

        public override void OnInspectorGUI()
        {
            EditableRoad road = (EditableRoad)target;
            if (road == null) return;

            GUILayout.Space(5);
            editMode = GUILayout.Toggle(editMode, editMode ? "Editing Road Points in Scene (Active)" : "Edit Road Points in Scene", "Button", GUILayout.Height(28));

            EditorGUILayout.HelpBox(
                "In Scene View:\n" +
                "• Drag cyan spheres with Left Mouse to reshape road live\n" +
                "• Click green squares on segments to insert a new point\n" +
                "• Hold Ctrl + Click a sphere to delete that point\n" +
                "• Hold Shift + Click on ground to append a point at the end",
                MessageType.Info);

            EditorGUI.BeginChangeCheck();
            DrawDefaultInspector();
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(road, "Modify Road Settings");
                road.RebuildMesh();
                EditorUtility.SetDirty(road);
            }

            GUILayout.Space(6);
            if (GUILayout.Button("Force Rebuild Mesh & Waypoints"))
            {
                Undo.RecordObject(road, "Rebuild Road");
                road.RebuildMesh();
                EditorUtility.SetDirty(road);
            }
        }

        private void OnSceneGUI()
        {
            if (!editMode) return;

            EditableRoad road = (EditableRoad)target;
            if (road == null || road.localPoints == null || road.localPoints.Count == 0) return;

            Event e = Event.current;
            if (e == null) return;

            Transform tr = road.transform;

            for (int i = 0; i < road.localPoints.Count; i++)
            {
                Vector3 worldPt = tr.TransformPoint(road.localPoints[i]);
                float size = HandleUtility.GetHandleSize(worldPt) * 0.14f;

                if (e.control && road.localPoints.Count > 2)
                {
                    Handles.color = Color.red;
                    if (Handles.Button(worldPt, Quaternion.identity, size * 1.2f, size * 1.2f, Handles.SphereHandleCap))
                    {
                        Undo.RecordObject(road, "Delete Road Point");
                        road.localPoints.RemoveAt(i);
                        road.RebuildMesh();
                        EditorUtility.SetDirty(road);
                        break;
                    }
                }
                else
                {
                    Handles.color = Color.cyan;
                    EditorGUI.BeginChangeCheck();
                    Vector3 newWorldPt = Handles.FreeMoveHandle(worldPt, size, Vector3.zero, Handles.SphereHandleCap);
                    if (EditorGUI.EndChangeCheck())
                    {
                        Undo.RecordObject(road, "Move Road Point");
                        Vector3 newLocal = tr.InverseTransformPoint(newWorldPt);
                        newLocal.y = road.localPoints[i].y;
                        road.localPoints[i] = newLocal;
                        road.RebuildMesh();
                        EditorUtility.SetDirty(road);
                    }
                }

                Handles.Label(worldPt + Vector3.up * 0.4f, $"P{i}");
            }

            if (!e.control && road.localPoints.Count >= 2)
            {
                int segCount = road.closedLoop ? road.localPoints.Count : road.localPoints.Count - 1;
                for (int i = 0; i < segCount; i++)
                {
                    Vector3 a = tr.TransformPoint(road.localPoints[i]);
                    Vector3 b = tr.TransformPoint(road.localPoints[(i + 1) % road.localPoints.Count]);

                    Handles.color = Color.cyan;
                    Handles.DrawLine(a, b);

                    Vector3 mid = (a + b) * 0.5f;
                    float midSize = HandleUtility.GetHandleSize(mid) * 0.09f;

                    Handles.color = Color.green;
                    if (Handles.Button(mid, Quaternion.identity, midSize, midSize, Handles.DotHandleCap))
                    {
                        Undo.RecordObject(road, "Insert Road Point");
                        Vector3 midLocal = tr.InverseTransformPoint(mid);
                        road.localPoints.Insert(i + 1, midLocal);
                        road.RebuildMesh();
                        EditorUtility.SetDirty(road);
                        break;
                    }
                }
            }

            if (!road.closedLoop && e.shift && !e.alt)
            {
                if (e.type == EventType.Layout)
                    HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));

                if (e.type == EventType.MouseDown && e.button == 0)
                {
                    float worldY = tr.TransformPoint(road.localPoints[road.localPoints.Count - 1]).y;
                    Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
                    Plane plane = new Plane(Vector3.up, new Vector3(0f, worldY, 0f));

                    if (plane.Raycast(ray, out float dist))
                    {
                        Undo.RecordObject(road, "Append Road Point");
                        Vector3 hit = ray.GetPoint(dist);
                        Vector3 localHit = tr.InverseTransformPoint(hit);
                        localHit.y = road.localPoints[road.localPoints.Count - 1].y;
                        road.localPoints.Add(localHit);
                        road.RebuildMesh();
                        EditorUtility.SetDirty(road);
                        e.Use();
                    }
                }
            }
        }
    }
}