using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class EditableRoad : MonoBehaviour
{
    public List<Vector3> localPoints = new List<Vector3>();
    public float roadWidth = 7f;
    public float textureLength = 7f;
    public bool closedLoop = false;
    public bool updateWaypointsOnRebuild = true;

    public void RebuildMesh()
    {
        MeshFilter mf = GetComponent<MeshFilter>();
        if (mf == null)
            mf = gameObject.AddComponent<MeshFilter>();

        if (localPoints == null || localPoints.Count < 2 || roadWidth <= 0.01f || textureLength <= 0.01f)
            return;

        bool isLoop = closedLoop && localPoints.Count >= 3;
        int n = localPoints.Count;
        int vertRingCount = isLoop ? n + 1 : n;
        int segmentCount = isLoop ? n : n - 1;

        Mesh mesh = mf.sharedMesh;
        if (mesh == null)
        {
            mesh = new Mesh { name = gameObject.name + "_Mesh" };
            mf.sharedMesh = mesh;
        }
        else
        {
            mesh.Clear();
        }

        Vector3[] vertices = new Vector3[vertRingCount * 2];
        Vector2[] uv = new Vector2[vertRingCount * 2];
        int[] triangles = new int[segmentCount * 6];

        float distanceAlong = 0f;

        for (int i = 0; i < vertRingCount; i++)
        {
            int currIdx = i % n;
            int prevIdx = (currIdx - 1 + n) % n;
            int nextIdx = (currIdx + 1) % n;

            Vector3 prevDir;
            Vector3 nextDir;

            if (!isLoop && currIdx == 0)
            {
                nextDir = localPoints[1] - localPoints[0];
                prevDir = nextDir;
            }
            else if (!isLoop && currIdx == n - 1)
            {
                prevDir = localPoints[n - 1] - localPoints[n - 2];
                nextDir = prevDir;
            }
            else
            {
                prevDir = localPoints[currIdx] - localPoints[prevIdx];
                nextDir = localPoints[nextIdx] - localPoints[currIdx];
            }

            prevDir.y = 0f;
            nextDir.y = 0f;
            prevDir = prevDir.sqrMagnitude > 0.0001f ? prevDir.normalized : Vector3.forward;
            nextDir = nextDir.sqrMagnitude > 0.0001f ? nextDir.normalized : prevDir;

            Vector3 prevSide = new Vector3(-prevDir.z, 0f, prevDir.x);
            Vector3 nextSide = new Vector3(-nextDir.z, 0f, nextDir.x);

            Vector3 side = nextSide;
            float halfWidth = roadWidth * 0.5f;

            Vector3 miter = prevSide + nextSide;
            if (miter.sqrMagnitude > 0.0001f)
            {
                miter.Normalize();
                float denominator = Vector3.Dot(miter, nextSide);
                if (denominator > 0.05f)
                {
                    side = miter;
                    halfWidth = Mathf.Min(halfWidth / denominator, roadWidth * 1.5f);
                }
            }

            Vector3 center = localPoints[currIdx];
            vertices[i * 2] = center + side * halfWidth;
            vertices[i * 2 + 1] = center - side * halfWidth;

            if (i > 0)
            {
                Vector3 prevPos = localPoints[(i - 1) % n];
                distanceAlong += Vector3.Distance(prevPos, center);
            }

            float v = distanceAlong / textureLength;
            uv[i * 2] = new Vector2(0f, v);
            uv[i * 2 + 1] = new Vector2(1f, v);
        }

        for (int i = 0; i < segmentCount; i++)
        {
            int a = i * 2;
            int b = a + 1;
            int c = a + 2;
            int d = a + 3;

            int t = i * 6;
            triangles[t] = a;
            triangles[t + 1] = c;
            triangles[t + 2] = b;

            triangles[t + 3] = b;
            triangles[t + 4] = c;
            triangles[t + 5] = d;
        }

        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        MeshCollider mc = GetComponent<MeshCollider>();
        if (mc != null)
        {
            mc.sharedMesh = null;
            mc.sharedMesh = mesh;
        }

        if (updateWaypointsOnRebuild)
            SyncWaypoints();
    }

    public void SyncWaypoints()
    {
        if (localPoints == null) return;

        Transform wpParent = transform.Find("Waypoints");
        if (wpParent == null) return;

        while (wpParent.childCount > localPoints.Count)
        {
            Transform extra = wpParent.GetChild(wpParent.childCount - 1);
            if (Application.isPlaying) Destroy(extra.gameObject);
            else DestroyImmediate(extra.gameObject);
        }

        for (int i = 0; i < localPoints.Count; i++)
        {
            Transform wp;
            if (i < wpParent.childCount)
            {
                wp = wpParent.GetChild(i);
            }
            else
            {
                GameObject go = new GameObject();
                go.transform.SetParent(wpParent, false);
                wp = go.transform;
            }

            wp.name = $"WP_{i:00}";
            wp.localPosition = localPoints[i];
        }
    }
}