using UnityEditor;
using UnityEngine;

public class PreviewTowerRanges
{
    private const string ContainerName = "_PreviewTowers";

    [MenuItem("Tools/Preview: Pune Turnuri pe Toate Piedestalurile")]
    public static void SpawnPreviewTowers()
    {
        ClearPreviewTowers();

        GameObject container = new GameObject(ContainerName);
        Undo.RegisterCreatedObjectUndo(container, "Spawn Preview Towers");

        TowerPedestal[] pedestals = Object.FindObjectsByType<TowerPedestal>(FindObjectsInactive.Include);
        int count = 0;

        foreach (TowerPedestal p in pedestals)
        {
            if (p == null || p.towerOptions == null || p.towerOptions.Count == 0) continue;
            GameObject prefab = p.towerOptions[0].level1Prefab;
            if (prefab == null) continue;

            GameObject tower = (GameObject)PrefabUtility.InstantiatePrefab(prefab, container.transform);
            Vector3 spawnPos = p.spawnPoint != null ? p.spawnPoint.position : p.transform.position + Vector3.up * 1.1f;
            tower.transform.position = spawnPos;
            count++;
        }

        // Selecteaza automat toate turnurile ca sa se vada toate sferele cyan deodata!
        Object[] selection = new Object[container.transform.childCount];
        for (int i = 0; i < selection.Length; i++)
        {
            selection[i] = container.transform.GetChild(i).gameObject;
        }
        Selection.objects = selection;

        Debug.Log($"[PREVIEW] Am pus {count} turnuri de test. Toate razele sunt selectate!");
    }

    [MenuItem("Tools/Preview: Sterge Turnurile de Test")]
    public static void ClearPreviewTowers()
    {
        GameObject existing = GameObject.Find(ContainerName);
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing);
            Debug.Log("[PREVIEW] Am sters turnurile de test.");
        }
    }
}