using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class MasterGameBalancer
{
    [MenuItem("Tools/MASTER BALANCE (Towers + Upgrades + Enemies + Waves)")]
    public static void BalanceEntireGame()
    {
        // =====================================================================
        // 1. ECHILIBRARE INAMICI (VITEZE CALIBRATE LA TRASEU + 10-35g KILL)
        // =====================================================================
        GameObject reptila = ConfigureEnemyPrefab("Reptila", 132f, 0.00f, 8.0f, 12, 1, false, 3.3f); // Standard echilibrat
        GameObject liliac = ConfigureEnemyPrefab("Liliac", 94f, 0.00f, 11.8f, 13, 1, true, 3.2f);   // Zburator rapid
        GameObject spider = ConfigureEnemyPrefab("Spider", 78f, 0.00f, 10.8f, 10, 1, false, 3.0f);   // Swarm rapid
        GameObject tree = ConfigureEnemyPrefab("Tree", 280f, 0.14f, 7.8f, 20, 2, false, 3.8f);       // Pastrat in prefab, scos din wave-uri
        GameObject hollow = ConfigureEnemyPrefab("Hollow", 490f, 0.20f, 6.0f, 35, 3, false, 4.0f);   // Tank / Boss

        if (reptila == null)
        {
            Debug.LogError("[EROARE] Nu am gasit Reptila.prefab in Assets/Enemies!");
            return;
        }
        if (liliac == null) liliac = reptila;
        if (spider == null) spider = reptila;
        if (tree == null) tree = reptila;
        if (hollow == null) hollow = tree;

        // =====================================================================
        // 2. PIEDESTALE: TURNURI MARI (3.2x) + +2% DAMAGE + COSTURI 55/70/85g
        // =====================================================================
        TowerPedestal[] pedestals = Object.FindObjectsByType<TowerPedestal>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        Dictionary<GameObject, GameObject> lvl2ToLvl1 = new Dictionary<GameObject, GameObject>();
        Dictionary<GameObject, GameObject> lvl3ToLvl1 = new Dictionary<GameObject, GameObject>();

        foreach (TowerPedestal ped in pedestals)
        {
            Undo.RecordObject(ped, "Master Balance Pedestal");
            ped.ringRadius = 115f;
            ped.cardSizePx = 108f;
            ped.nodeSize = 108f;
            ped.cardSize = new Vector2(108f, 108f);
            ped.autoCloseRadius = 250f;
            ped.sellRefundPercent = 0.75f;
            ped.towerScaleMultiplier = 3.2f;
            ped.damageMultiplier = 1.035f;

            if (ped.towerOptions != null)
            {
                foreach (TowerOption opt in ped.towerOptions)
                {
                    if (opt == null || opt.level1Prefab == null) continue;

                    if (opt.level2Prefab != null) lvl2ToLvl1[opt.level2Prefab] = opt.level1Prefab;
                    if (opt.level3Prefab != null) lvl3ToLvl1[opt.level3Prefab] = opt.level1Prefab;

                    TowerBase tb = opt.level1Prefab.GetComponentInChildren<TowerBase>(true);
                    if (tb is LaserTower)
                    {
                        opt.buildCost = 85;
                        opt.level2Cost = 125;
                        opt.level3Cost = 175;
                    }
                    else if (tb is AreaPulseTower)
                    {
                        opt.buildCost = 70;
                        opt.level2Cost = 105;
                        opt.level3Cost = 145;
                    }
                    else
                    {
                        opt.buildCost = 55;
                        opt.level2Cost = 85;
                        opt.level3Cost = 120;
                    }
                }
            }

            EditorUtility.SetDirty(ped);
        }

        // =====================================================================
        // 3. CALIBRARE TURNURI INTRE ELE (Archer 20 dmg / 1.55 rate)
        // =====================================================================
        string[] allPrefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });

        foreach (string guid in allPrefabGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith(".prefab", System.StringComparison.OrdinalIgnoreCase)) continue;

            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) continue;
            if (DetectTowerLevel(asset, path, lvl2ToLvl1, lvl3ToLvl1) != 1) continue;

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            bool modified = false;

            LaserTower laser = root.GetComponentInChildren<LaserTower>(true);
            AreaPulseTower pulse = root.GetComponentInChildren<AreaPulseTower>(true);
            TowerBase tb = root.GetComponentInChildren<TowerBase>(true);

            if (laser != null)
            {
                SerializedObject so = new SerializedObject(laser);
                so.FindProperty("damage").intValue = 33;
                so.FindProperty("fireRate").floatValue = 1.24f;

                SetIntIfExists(so, "maxTargets", 2);
                SetFloatIfExists(so, "bounceRange", 8.0f);
                SetFloatIfExists(so, "bounceDamageMultiplier", 0.84f);

                so.ApplyModifiedProperties();
                modified = true;
            }
            else if (pulse != null)
            {
                SerializedObject so = new SerializedObject(pulse);
                so.FindProperty("damage").intValue = 15;
                so.FindProperty("fireRate").floatValue = 0.82f;
                SetFloatIfExists(so, "slowPercent", 0.44f);
                SetFloatIfExists(so, "slowDuration", 2.8f);

                so.ApplyModifiedProperties();
                modified = true;
            }
            else if (tb != null)
            {
                SerializedObject so = new SerializedObject(tb);
                so.FindProperty("damage").intValue = 20;
                so.FindProperty("fireRate").floatValue = 1.55f;
                so.ApplyModifiedProperties();
                modified = true;
            }

            if (modified)
                PrefabUtility.SaveAsPrefabAsset(root, path);

            PrefabUtility.UnloadPrefabContents(root);
        }

        foreach (var kvp in lvl2ToLvl1)
        {
            ApplyUniformUpgrade(kvp.Value, kvp.Key, 1.32f, 1.12f, 3, 0.50f);
        }
        foreach (var kvp in lvl3ToLvl1)
        {
            ApplyUniformUpgrade(kvp.Value, kvp.Key, 1.68f, 1.20f, 4, 0.58f);
        }

        // =====================================================================
        // 4. ECONOMIE & WAVE-URI (START CURAT + PROGRESIE ECHILIBRATA)
        // =====================================================================
        CurrencyManager currency = Object.FindFirstObjectByType<CurrencyManager>();
        if (currency != null)
        {
            SerializedObject soCurr = new SerializedObject(currency);
            SerializedProperty startGold = soCurr.FindProperty("startingGold");
            if (startGold != null) startGold.intValue = 210;
            SerializedProperty currGold = soCurr.FindProperty("currentGold");
            if (currGold != null) currGold.intValue = 210;
            soCurr.ApplyModifiedProperties();
            EditorUtility.SetDirty(currency);
        }

        WaveSpawner spawner = Object.FindFirstObjectByType<WaveSpawner>();
        if (spawner != null)
        {
            Undo.RecordObject(spawner, "Master Balance Waves");
            spawner.timeBetweenWaves = 7.0f;
            spawner.earlyStartGoldPerSecond = 3;
            spawner.laneSpacing = 1.35f;
            spawner.accumulateUnlockedPaths = false;
            spawner.accumulatePreviousWaves = false;
            spawner.resetEconomyEachSeason = true;

            int[] waveCountsPerSeason = { 5, 10, 15, 20 };
            int[] startGoldPerSeason = { 210, 260, 315, 375 };
            float[] goldMultPerSeason = { 1.00f, 1.00f, 1.02f, 1.08f };
            float[] seasonHpScale = { 0.88f, 1.06f, 1.18f, 1.32f };

            for (int s = 0; s < spawner.seasons.Count; s++)
            {
                SeasonWaveConfig season = spawner.seasons[s];
                int targetWaves = s < waveCountsPerSeason.Length ? waveCountsPerSeason[s] : 20;
                float hpMult = s < seasonHpScale.Length ? seasonHpScale[s] : 1f + s * 0.12f;

                season.startingGold = s < startGoldPerSeason.Length ? startGoldPerSeason[s] : 375;
                season.goldRewardMultiplier = s < goldMultPerSeason.Length ? goldMultPerSeason[s] : 1.00f;
                season.seasonClearBonus = 140;
                season.prepTimeBeforeSeason = (s == 0) ? 9.0f : 8.0f;
                season.waves = BuildWavesForSeason(targetWaves, hpMult, reptila, liliac, hollow, spider);
            }

            EditorUtility.SetDirty(spawner);
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("[MASTER BALANCE COMPLET] Viteze calibrate, start 210g, Wave 1-2 aerisite pe toate sezoanele!");
    }

    private static void ApplyUniformUpgrade(
        GameObject lvl1Prefab, GameObject targetPrefab,
        float dmgMult, float rateMult, int laserTargets, float pulseSlow)
    {
        string targetPath = AssetDatabase.GetAssetPath(targetPrefab);
        if (string.IsNullOrEmpty(targetPath)) return;

        TowerBase baseTower = lvl1Prefab.GetComponentInChildren<TowerBase>(true);
        if (baseTower == null) return;

        SerializedObject soBase = new SerializedObject(baseTower);
        int baseDamage = soBase.FindProperty("damage").intValue;
        float baseFireRate = soBase.FindProperty("fireRate").floatValue;

        GameObject root = PrefabUtility.LoadPrefabContents(targetPath);
        TowerBase targetTower = root.GetComponentInChildren<TowerBase>(true);

        if (targetTower != null)
        {
            SerializedObject soTarget = new SerializedObject(targetTower);
            int newDamage = Mathf.Max(1, Mathf.RoundToInt(baseDamage * dmgMult));
            float newRate = Mathf.Round(baseFireRate * rateMult * 100f) / 100f;

            soTarget.FindProperty("damage").intValue = newDamage;
            soTarget.FindProperty("fireRate").floatValue = newRate;

            if (targetTower is LaserTower)
            {
                SetIntIfExists(soTarget, "maxTargets", laserTargets);
                SetFloatIfExists(soTarget, "bounceRange", 8.0f);
                SetFloatIfExists(soTarget, "bounceDamageMultiplier", 0.84f);
            }
            else if (targetTower is AreaPulseTower)
            {
                SetFloatIfExists(soTarget, "slowPercent", pulseSlow);
                SetFloatIfExists(soTarget, "slowDuration", 2.9f);
            }

            soTarget.ApplyModifiedProperties();
            PrefabUtility.SaveAsPrefabAsset(root, targetPath);
        }

        PrefabUtility.UnloadPrefabContents(root);
    }

    private static int DetectTowerLevel(
        GameObject asset, string path,
        Dictionary<GameObject, GameObject> lvl2Map, Dictionary<GameObject, GameObject> lvl3Map)
    {
        if (lvl2Map.ContainsKey(asset)) return 2;
        if (lvl3Map.ContainsKey(asset)) return 3;

        string lower = path.ToLower();
        if (lower.Contains("lvl2") || lower.Contains("lvl 2") || lower.Contains("level2") || lower.Contains("level 2") || lower.Contains("level_2") || lower.Contains("_2.") || lower.Contains("tier2")) return 2;
        if (lower.Contains("lvl3") || lower.Contains("lvl 3") || lower.Contains("level3") || lower.Contains("level 3") || lower.Contains("level_3") || lower.Contains("_3.") || lower.Contains("tier3")) return 3;

        TowerBase tb = asset.GetComponentInChildren<TowerBase>(true);
        if (tb != null)
        {
            SerializedObject so = new SerializedObject(tb);
            SerializedProperty lvlProp = so.FindProperty("level");
            if (lvlProp != null && lvlProp.intValue >= 2) return lvlProp.intValue;
        }
        return 1;
    }

    private static void SetIntIfExists(SerializedObject so, string propName, int val)
    {
        SerializedProperty p = so.FindProperty(propName);
        if (p != null && p.propertyType == SerializedPropertyType.Integer) p.intValue = val;
    }

    private static void SetFloatIfExists(SerializedObject so, string propName, float val)
    {
        SerializedProperty p = so.FindProperty(propName);
        if (p != null && p.propertyType == SerializedPropertyType.Float) p.floatValue = val;
    }

    private static GameObject ConfigureEnemyPrefab(
        string exactName, float hp, float armor, float speed, int gold, int baseDmg, bool flying, float scale)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Enemies")) return null;

        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Enemies" });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith(".prefab", System.StringComparison.OrdinalIgnoreCase)) continue;

            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null || !asset.name.Equals(exactName, System.StringComparison.OrdinalIgnoreCase))
                continue;

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(root);

            root.tag = "Enemy";
            root.layer = 0;
            root.transform.localScale = Vector3.one * scale;

            CapsuleCollider col = root.GetComponent<CapsuleCollider>();
            if (col == null) col = root.AddComponent<CapsuleCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 1.0f, 0f);
            col.radius = 0.6f;
            col.height = 2.0f;

            Rigidbody rb = root.GetComponent<Rigidbody>();
            if (rb == null) rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            Enemy enemy = root.GetComponent<Enemy>();
            if (enemy == null) enemy = root.AddComponent<Enemy>();

            enemy.maxHealth = hp;
            enemy.armorPercent = armor;
            enemy.moveSpeed = speed;
            enemy.goldReward = gold;
            enemy.damageToBase = baseDmg;
            enemy.isFlying = flying;
            enemy.flyHeight = flying ? 4.5f : 0f;

            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            return asset;
        }
        return null;
    }

    private static List<WaveConfig> BuildWavesForSeason(
        int waveCount, float hpMult, GameObject reptila, GameObject liliac, GameObject hollow, GameObject spider)
    {
        if (waveCount == 5) return BuildSpring5Waves(hpMult, reptila, liliac, hollow, spider);
        if (waveCount == 10) return BuildSummer10Waves(hpMult, reptila, liliac, hollow, spider);
        if (waveCount == 15) return BuildAutumn15Waves(hpMult, reptila, liliac, hollow, spider);
        return BuildWinter20Waves(hpMult, reptila, liliac, hollow, spider);
    }

    // ==================== NIVEL 1 - PRIMAVARA (5 WAVE-URI) ====================
    private static List<WaveConfig> BuildSpring5Waves(
        float hpMult, GameObject reptila, GameObject liliac, GameObject hollow, GameObject spider)
    {
        return new List<WaveConfig>
        {
            new WaveConfig
            {
                waveName = "Wave 1 - Avangarda Padurii",
                mixAllRows = false,
                delayBetweenRows = 1.2f,
                waveClearBonus = 50,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Reptile Cercetasi", enemyPrefab = reptila, count = 8, spawnInterval = 1.05f, healthMultiplier = hpMult, lanesCount = 1 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 2 - Cercetasi & Paianjeni",
                mixAllRows = false,
                delayBetweenRows = 1.0f,
                waveClearBonus = 60,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Reptile 2 Randuri", enemyPrefab = reptila, count = 8, spawnInterval = 0.85f, healthMultiplier = hpMult, lanesCount = 2 },
                    new EnemyGroup { groupName = "Paianjeni Rapizi", enemyPrefab = spider, count = 10, spawnInterval = 0.65f, healthMultiplier = hpMult, lanesCount = 2 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 3 - Sol si Cer",
                mixAllRows = true,
                waveClearBonus = 72,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Reptile Avangarda", enemyPrefab = reptila, count = 10, spawnInterval = 0.75f, healthMultiplier = hpMult, lanesCount = 2 },
                    new EnemyGroup { groupName = "Lilieci Deasupra", enemyPrefab = liliac, count = 11, spawnInterval = 0.60f, healthMultiplier = hpMult, lanesCount = 2 },
                    new EnemyGroup { groupName = "Paianjeni Flanc", enemyPrefab = spider, count = 9, spawnInterval = 0.55f, healthMultiplier = hpMult, lanesCount = 2 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 4 - Garda Mixta de Padure",
                mixAllRows = false,
                delayBetweenRows = 0.90f,
                waveClearBonus = 90,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Reptile 2 Randuri", enemyPrefab = reptila, count = 12, spawnInterval = 0.65f, healthMultiplier = hpMult, lanesCount = 2 },
                    new EnemyGroup { groupName = "Paianjeni 3 Randuri", enemyPrefab = spider, count = 16, spawnInterval = 0.45f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Lilieci Val 2", enemyPrefab = liliac, count = 11, spawnInterval = 0.55f, healthMultiplier = hpMult, lanesCount = 2 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 5 - BOSS DE PRIMAVARA",
                mixAllRows = false,
                delayBetweenRows = 0.85f,
                waveClearBonus = 125,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Avangarda Reptile", enemyPrefab = reptila, count = 11, spawnInterval = 0.58f, healthMultiplier = hpMult, lanesCount = 2 },
                    new EnemyGroup { groupName = "BOSS HOLLOW", enemyPrefab = hollow, count = 1, spawnInterval = 1.5f, healthMultiplier = hpMult * 1.85f, lanesCount = 1 },
                    new EnemyGroup { groupName = "Escorta Reptile", enemyPrefab = reptila, count = 9, spawnInterval = 0.65f, healthMultiplier = hpMult, lanesCount = 2 },
                    new EnemyGroup { groupName = "Escorta Lilieci", enemyPrefab = liliac, count = 13, spawnInterval = 0.50f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            }
        };
    }

    // ==================== NIVEL 2 - VARA (10 WAVE-URI) ====================
    private static List<WaveConfig> BuildSummer10Waves(
        float hpMult, GameObject reptila, GameObject liliac, GameObject hollow, GameObject spider)
    {
        return new List<WaveConfig>
        {
            new WaveConfig
            {
                waveName = "Wave 1 - Patrule de Vara",
                mixAllRows = false,
                delayBetweenRows = 1.1f,
                waveClearBonus = 45,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Reptile Cercetasi", enemyPrefab = reptila, count = 10, spawnInterval = 0.85f, healthMultiplier = hpMult, lanesCount = 2 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 2 - Paianjeni si Reptile",
                mixAllRows = false,
                delayBetweenRows = 0.9f,
                waveClearBonus = 50,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Reptile Scut", enemyPrefab = reptila, count = 9, spawnInterval = 0.75f, healthMultiplier = hpMult, lanesCount = 2 },
                    new EnemyGroup { groupName = "Paianjeni 2 Randuri", enemyPrefab = spider, count = 15, spawnInterval = 0.50f, healthMultiplier = hpMult, lanesCount = 2 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 3 - Cerul si Pamantul",
                mixAllRows = true,
                waveClearBonus = 55,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Lilieci 2 Randuri", enemyPrefab = liliac, count = 15, spawnInterval = 0.52f, healthMultiplier = hpMult, lanesCount = 2 },
                    new EnemyGroup { groupName = "Reptile 2 Randuri", enemyPrefab = reptila, count = 11, spawnInterval = 0.65f, healthMultiplier = hpMult, lanesCount = 2 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 4 - Cleste Triplu",
                mixAllRows = true,
                waveClearBonus = 60,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Paianjeni 3 Randuri", enemyPrefab = spider, count = 18, spawnInterval = 0.44f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Lilieci 3 Randuri", enemyPrefab = liliac, count = 14, spawnInterval = 0.50f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Reptile Flanc", enemyPrefab = reptila, count = 8, spawnInterval = 0.72f, healthMultiplier = hpMult, lanesCount = 2 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 5 - Escorta Aeriana & Tanc",
                mixAllRows = false,
                delayBetweenRows = 0.85f,
                waveClearBonus = 68,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Hollow Avangarda", enemyPrefab = hollow, count = 1, spawnInterval = 1.6f, healthMultiplier = hpMult, lanesCount = 1 },
                    new EnemyGroup { groupName = "Reptile 2 Randuri", enemyPrefab = reptila, count = 12, spawnInterval = 0.62f, healthMultiplier = hpMult, lanesCount = 2 },
                    new EnemyGroup { groupName = "Lilieci Deasupra", enemyPrefab = liliac, count = 16, spawnInterval = 0.46f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 6 - Furtuna de Paianjeni si Reptile",
                mixAllRows = true,
                waveClearBonus = 74,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Paianjeni 3 Randuri", enemyPrefab = spider, count = 24, spawnInterval = 0.38f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Reptile 3 Randuri", enemyPrefab = reptila, count = 14, spawnInterval = 0.55f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Lilieci Spate", enemyPrefab = liliac, count = 11, spawnInterval = 0.52f, healthMultiplier = hpMult, lanesCount = 2 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 7 - Armada Aeriana si Terestra",
                mixAllRows = true,
                waveClearBonus = 80,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Lilieci 3 Randuri", enemyPrefab = liliac, count = 20, spawnInterval = 0.44f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Reptile 3 Randuri", enemyPrefab = reptila, count = 14, spawnInterval = 0.55f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Hollow Sprijin", enemyPrefab = hollow, count = 2, spawnInterval = 1.6f, healthMultiplier = hpMult, lanesCount = 2 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 8 - Falanga Hollow & Swarm",
                mixAllRows = true,
                waveClearBonus = 86,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Hollow Tancuri", enemyPrefab = hollow, count = 3, spawnInterval = 1.4f, healthMultiplier = hpMult, lanesCount = 2 },
                    new EnemyGroup { groupName = "Paianjeni Escorta", enemyPrefab = spider, count = 20, spawnInterval = 0.40f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Lilieci 3 Randuri", enemyPrefab = liliac, count = 15, spawnInterval = 0.46f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 9 - Asalt Total de Vara",
                mixAllRows = true,
                waveClearBonus = 95,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Paianjeni 3 Randuri", enemyPrefab = spider, count = 22, spawnInterval = 0.38f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Lilieci 3 Randuri", enemyPrefab = liliac, count = 19, spawnInterval = 0.42f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Reptile 3 Randuri", enemyPrefab = reptila, count = 18, spawnInterval = 0.48f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 10 - BOSS DE VARA",
                mixAllRows = false,
                delayBetweenRows = 0.85f,
                waveClearBonus = 135,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Avangarda Lilieci", enemyPrefab = liliac, count = 17, spawnInterval = 0.44f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "BOSS HOLLOW", enemyPrefab = hollow, count = 1, spawnInterval = 1.5f, healthMultiplier = hpMult * 2.25f, lanesCount = 1 },
                    new EnemyGroup { groupName = "Garda Reptile", enemyPrefab = reptila, count = 13, spawnInterval = 0.54f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Roi Paianjeni", enemyPrefab = spider, count = 20, spawnInterval = 0.38f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            }
        };
    }

    // ==================== NIVEL 3 - TOAMNA (15 WAVE-URI) ====================
    private static List<WaveConfig> BuildAutumn15Waves(
        float hpMult, GameObject reptila, GameObject liliac, GameObject hollow, GameObject spider)
    {
        return new List<WaveConfig>
        {
            new WaveConfig
            {
                waveName = "Wave 1 - Patrulele de Toamna",
                mixAllRows = false,
                delayBetweenRows = 1.0f,
                waveClearBonus = 40,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Reptile 2 Randuri", enemyPrefab = reptila, count = 10, spawnInterval = 0.80f, healthMultiplier = hpMult, lanesCount = 2 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 2 - Reptile si Paianjeni",
                mixAllRows = false,
                delayBetweenRows = 0.9f,
                waveClearBonus = 45,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Reptile 2 Randuri", enemyPrefab = reptila, count = 11, spawnInterval = 0.70f, healthMultiplier = hpMult, lanesCount = 2 },
                    new EnemyGroup { groupName = "Paianjeni 2 Randuri", enemyPrefab = spider, count = 14, spawnInterval = 0.52f, healthMultiplier = hpMult, lanesCount = 2 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 3 - Escorta de Padure",
                mixAllRows = true,
                waveClearBonus = 50,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Lilieci 2 Randuri", enemyPrefab = liliac, count = 13, spawnInterval = 0.55f, healthMultiplier = hpMult, lanesCount = 2 },
                    new EnemyGroup { groupName = "Reptile 2 Randuri", enemyPrefab = reptila, count = 14, spawnInterval = 0.58f, healthMultiplier = hpMult, lanesCount = 2 },
                    new EnemyGroup { groupName = "Paianjeni Flanc", enemyPrefab = spider, count = 12, spawnInterval = 0.50f, healthMultiplier = hpMult, lanesCount = 2 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 4 - Umbre in Aer si Sol",
                mixAllRows = true,
                waveClearBonus = 54,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Reptile 3 Randuri", enemyPrefab = reptila, count = 16, spawnInterval = 0.56f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Lilieci 3 Randuri", enemyPrefab = liliac, count = 16, spawnInterval = 0.48f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 5 - Tanc Hollow si Roi",
                mixAllRows = true,
                waveClearBonus = 58,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Hollow Tanc", enemyPrefab = hollow, count = 2, spawnInterval = 1.6f, healthMultiplier = hpMult, lanesCount = 2 },
                    new EnemyGroup { groupName = "Paianjeni 3 Randuri", enemyPrefab = spider, count = 20, spawnInterval = 0.42f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Lilieci Escorta", enemyPrefab = liliac, count = 11, spawnInterval = 0.52f, healthMultiplier = hpMult, lanesCount = 2 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 6 - Valul de Reptile si Lilieci",
                mixAllRows = false,
                delayBetweenRows = 0.8f,
                waveClearBonus = 62,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Lilieci 3 Randuri", enemyPrefab = liliac, count = 18, spawnInterval = 0.46f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Reptile Val 2", enemyPrefab = reptila, count = 17, spawnInterval = 0.48f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 7 - Hoarda Mixta Completa",
                mixAllRows = true,
                waveClearBonus = 66,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Reptile 3 Randuri", enemyPrefab = reptila, count = 22, spawnInterval = 0.48f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Lilieci 3 Randuri", enemyPrefab = liliac, count = 15, spawnInterval = 0.46f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Paianjeni 3 Randuri", enemyPrefab = spider, count = 16, spawnInterval = 0.42f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 8 - MINI-BOSS HOLLOW",
                mixAllRows = false,
                delayBetweenRows = 0.8f,
                waveClearBonus = 76,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Reptile Escorta", enemyPrefab = reptila, count = 14, spawnInterval = 0.52f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Mini-Boss Hollow", enemyPrefab = hollow, count = 1, spawnInterval = 1.2f, healthMultiplier = hpMult * 1.85f, lanesCount = 1 },
                    new EnemyGroup { groupName = "Lilieci Deasupra", enemyPrefab = liliac, count = 16, spawnInterval = 0.44f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Paianjeni Spate", enemyPrefab = spider, count = 18, spawnInterval = 0.40f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 9 - Valul de Paianjeni si Lilieci",
                mixAllRows = true,
                waveClearBonus = 72,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Paianjeni 3 Randuri", enemyPrefab = spider, count = 26, spawnInterval = 0.36f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Lilieci 3 Randuri", enemyPrefab = liliac, count = 16, spawnInterval = 0.46f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Hollow Sprijin", enemyPrefab = hollow, count = 2, spawnInterval = 1.5f, healthMultiplier = hpMult, lanesCount = 2 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 10 - Coloana de Hollow & Aer",
                mixAllRows = true,
                waveClearBonus = 76,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Hollow 2 Randuri", enemyPrefab = hollow, count = 3, spawnInterval = 1.3f, healthMultiplier = hpMult, lanesCount = 2 },
                    new EnemyGroup { groupName = "Reptile 3 Randuri", enemyPrefab = reptila, count = 16, spawnInterval = 0.48f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Lilieci 3 Randuri", enemyPrefab = liliac, count = 15, spawnInterval = 0.45f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 11 - Cer, Sol si Roi",
                mixAllRows = true,
                waveClearBonus = 80,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Reptile 3 Randuri", enemyPrefab = reptila, count = 19, spawnInterval = 0.46f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Lilieci 3 Randuri", enemyPrefab = liliac, count = 18, spawnInterval = 0.42f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Paianjeni 3 Randuri", enemyPrefab = spider, count = 20, spawnInterval = 0.38f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 12 - Garda Grelelor",
                mixAllRows = true,
                waveClearBonus = 85,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Hollow 3 Randuri", enemyPrefab = hollow, count = 4, spawnInterval = 1.25f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Lilieci 3 Randuri", enemyPrefab = liliac, count = 18, spawnInterval = 0.44f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Reptile 3 Randuri", enemyPrefab = reptila, count = 15, spawnInterval = 0.46f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 13 - Furtuna de Toamna",
                mixAllRows = true,
                waveClearBonus = 90,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Paianjeni 3 Randuri", enemyPrefab = spider, count = 28, spawnInterval = 0.34f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Lilieci 3 Randuri", enemyPrefab = liliac, count = 19, spawnInterval = 0.40f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Reptile Escorta", enemyPrefab = reptila, count = 14, spawnInterval = 0.50f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 14 - Falanga Completa",
                mixAllRows = true,
                waveClearBonus = 96,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Hollow 3 Randuri", enemyPrefab = hollow, count = 5, spawnInterval = 1.15f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Reptile Avangarda", enemyPrefab = reptila, count = 24, spawnInterval = 0.44f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Lilieci 3 Randuri", enemyPrefab = liliac, count = 19, spawnInterval = 0.40f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 15 - BOSS DE TOAMNA",
                mixAllRows = false,
                delayBetweenRows = 0.85f,
                waveClearBonus = 140,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Garda Reptile 3 Randuri", enemyPrefab = reptila, count = 18, spawnInterval = 0.44f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "BOSS HOLLOW", enemyPrefab = hollow, count = 1, spawnInterval = 1.5f, healthMultiplier = hpMult * 2.5f, lanesCount = 1 },
                    new EnemyGroup { groupName = "Escorta Aeriana Lilieci", enemyPrefab = liliac, count = 18, spawnInterval = 0.40f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Roi Final Paianjeni", enemyPrefab = spider, count = 24, spawnInterval = 0.35f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            }
        };
    }

    // ==================== NIVEL 4 - IARNA (20 WAVE-URI) ====================
    private static List<WaveConfig> BuildWinter20Waves(
        float hpMult, GameObject reptila, GameObject liliac, GameObject hollow, GameObject spider)
    {
        return new List<WaveConfig>
        {
            new WaveConfig
            {
                waveName = "Wave 1 - Avangarda Iernii",
                mixAllRows = false,
                delayBetweenRows = 1.0f,
                waveClearBonus = 40,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Reptile 2 Randuri", enemyPrefab = reptila, count = 11, spawnInterval = 0.78f, healthMultiplier = hpMult, lanesCount = 2 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 2 - Roiul Inghetat & Aer",
                mixAllRows = false,
                delayBetweenRows = 0.9f,
                waveClearBonus = 45,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Reptile 2 Randuri", enemyPrefab = reptila, count = 12, spawnInterval = 0.65f, healthMultiplier = hpMult, lanesCount = 2 },
                    new EnemyGroup { groupName = "Paianjeni 2 Randuri", enemyPrefab = spider, count = 16, spawnInterval = 0.48f, healthMultiplier = hpMult, lanesCount = 2 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 3 - Atac din Viscol",
                mixAllRows = true,
                waveClearBonus = 50,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Reptile 3 Randuri", enemyPrefab = reptila, count = 18, spawnInterval = 0.56f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Lilieci 2 Randuri", enemyPrefab = liliac, count = 14, spawnInterval = 0.48f, healthMultiplier = hpMult, lanesCount = 2 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 4 - Viscolul de Gheata",
                mixAllRows = true,
                waveClearBonus = 54,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Lilieci 3 Randuri", enemyPrefab = liliac, count = 17, spawnInterval = 0.48f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Paianjeni 3 Randuri", enemyPrefab = spider, count = 20, spawnInterval = 0.42f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 5 - Cerul Intunecat & Hollow",
                mixAllRows = true,
                waveClearBonus = 58,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Hollow Avangarda", enemyPrefab = hollow, count = 2, spawnInterval = 1.5f, healthMultiplier = hpMult, lanesCount = 2 },
                    new EnemyGroup { groupName = "Lilieci 3 Randuri", enemyPrefab = liliac, count = 20, spawnInterval = 0.44f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 6 - Hoarda Mixta",
                mixAllRows = true,
                waveClearBonus = 62,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Reptile 3 Randuri", enemyPrefab = reptila, count = 24, spawnInterval = 0.46f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Lilieci 3 Randuri", enemyPrefab = liliac, count = 16, spawnInterval = 0.44f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Paianjeni Flanc", enemyPrefab = spider, count = 16, spawnInterval = 0.42f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 7 - Tancuri Hollow & Escorta",
                mixAllRows = true,
                waveClearBonus = 66,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Hollow Tancuri", enemyPrefab = hollow, count = 4, spawnInterval = 1.3f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Reptile 3 Randuri", enemyPrefab = reptila, count = 18, spawnInterval = 0.46f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Lilieci 3 Randuri", enemyPrefab = liliac, count = 14, spawnInterval = 0.45f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 8 - Furtuna de Paianjeni si Reptile",
                mixAllRows = true,
                waveClearBonus = 70,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Paianjeni 3 Randuri", enemyPrefab = spider, count = 28, spawnInterval = 0.35f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Lilieci 3 Randuri", enemyPrefab = liliac, count = 17, spawnInterval = 0.44f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Reptile Scut", enemyPrefab = reptila, count = 15, spawnInterval = 0.48f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 9 - Zidul Inghetat",
                mixAllRows = true,
                waveClearBonus = 75,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Lilieci 3 Randuri", enemyPrefab = liliac, count = 20, spawnInterval = 0.42f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Hollow 2 Randuri", enemyPrefab = hollow, count = 3, spawnInterval = 1.35f, healthMultiplier = hpMult, lanesCount = 2 },
                    new EnemyGroup { groupName = "Paianjeni 3 Randuri", enemyPrefab = spider, count = 20, spawnInterval = 0.38f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 10 - MINI-BOSS DE JUMATATE",
                mixAllRows = false,
                delayBetweenRows = 0.85f,
                waveClearBonus = 90,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Reptile 3 Randuri", enemyPrefab = reptila, count = 17, spawnInterval = 0.46f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Mini-Boss Hollow", enemyPrefab = hollow, count = 1, spawnInterval = 1.2f, healthMultiplier = hpMult * 1.9f, lanesCount = 1 },
                    new EnemyGroup { groupName = "Lilieci 3 Randuri", enemyPrefab = liliac, count = 18, spawnInterval = 0.42f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Paianjeni Spate", enemyPrefab = spider, count = 20, spawnInterval = 0.36f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 11 - Marsul Reptilelor si Liliecilor",
                mixAllRows = true,
                waveClearBonus = 80,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Reptile 3 Randuri", enemyPrefab = reptila, count = 28, spawnInterval = 0.42f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Lilieci 3 Randuri", enemyPrefab = liliac, count = 17, spawnInterval = 0.42f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 12 - Viscol Aerian & Tancuri",
                mixAllRows = true,
                waveClearBonus = 85,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Lilieci 3 Randuri", enemyPrefab = liliac, count = 22, spawnInterval = 0.38f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Paianjeni 3 Randuri", enemyPrefab = spider, count = 24, spawnInterval = 0.34f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Hollow Sprijin", enemyPrefab = hollow, count = 3, spawnInterval = 1.3f, healthMultiplier = hpMult, lanesCount = 2 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 13 - Garda Regala Hollow",
                mixAllRows = true,
                waveClearBonus = 90,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Hollow 3 Randuri", enemyPrefab = hollow, count = 5, spawnInterval = 1.15f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Lilieci Escorta", enemyPrefab = liliac, count = 20, spawnInterval = 0.40f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Reptile Escorta", enemyPrefab = reptila, count = 15, spawnInterval = 0.48f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 14 - Asaltul Cvadruplu",
                mixAllRows = true,
                waveClearBonus = 95,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Reptile 3 Randuri", enemyPrefab = reptila, count = 20, spawnInterval = 0.42f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Lilieci 3 Randuri", enemyPrefab = liliac, count = 26, spawnInterval = 0.38f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Paianjeni 3 Randuri", enemyPrefab = spider, count = 24, spawnInterval = 0.34f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 15 - MINI-BOSS DUBLU",
                mixAllRows = false,
                delayBetweenRows = 0.85f,
                waveClearBonus = 105,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Dublu Hollow Elite", enemyPrefab = hollow, count = 2, spawnInterval = 1.8f, healthMultiplier = hpMult * 1.75f, lanesCount = 2 },
                    new EnemyGroup { groupName = "Reptile Garda", enemyPrefab = reptila, count = 15, spawnInterval = 0.46f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Lilieci 3 Randuri", enemyPrefab = liliac, count = 20, spawnInterval = 0.38f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 16 - Roiul Fara Sfarsit",
                mixAllRows = true,
                waveClearBonus = 100,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Paianjeni 3 Randuri", enemyPrefab = spider, count = 34, spawnInterval = 0.30f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Reptile 3 Randuri", enemyPrefab = reptila, count = 18, spawnInterval = 0.42f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Lilieci 3 Randuri", enemyPrefab = liliac, count = 18, spawnInterval = 0.40f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 17 - Zidul de Reptile si Hollow",
                mixAllRows = true,
                waveClearBonus = 108,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Hollow 3 Randuri", enemyPrefab = hollow, count = 6, spawnInterval = 1.05f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Reptile 3 Randuri", enemyPrefab = reptila, count = 20, spawnInterval = 0.42f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Paianjeni Printre Ei", enemyPrefab = spider, count = 22, spawnInterval = 0.35f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 18 - Furtuna Absoluta",
                mixAllRows = true,
                waveClearBonus = 115,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Lilieci 3 Randuri", enemyPrefab = liliac, count = 24, spawnInterval = 0.36f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Paianjeni 3 Randuri", enemyPrefab = spider, count = 30, spawnInterval = 0.30f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Reptile 3 Randuri", enemyPrefab = reptila, count = 18, spawnInterval = 0.42f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Hollow Grei", enemyPrefab = hollow, count = 4, spawnInterval = 1.15f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 19 - Avangarda Finala",
                mixAllRows = true,
                waveClearBonus = 125,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Reptile 3 Randuri", enemyPrefab = reptila, count = 22, spawnInterval = 0.38f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Lilieci 3 Randuri", enemyPrefab = liliac, count = 32, spawnInterval = 0.36f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Hollow Tancuri", enemyPrefab = hollow, count = 5, spawnInterval = 1.0f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            },
            new WaveConfig
            {
                waveName = "Wave 20 - MARELE BOSS AL IERNII",
                mixAllRows = false,
                delayBetweenRows = 0.85f,
                waveClearBonus = 165,
                rows = new List<EnemyGroup>
                {
                    new EnemyGroup { groupName = "Garda Reptile 3 Randuri", enemyPrefab = reptila, count = 20, spawnInterval = 0.40f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "MARELE BOSS HOLLOW", enemyPrefab = hollow, count = 1, spawnInterval = 1.5f, healthMultiplier = hpMult * 2.75f, lanesCount = 1 },
                    new EnemyGroup { groupName = "Escorta Aeriana Lilieci", enemyPrefab = liliac, count = 22, spawnInterval = 0.36f, healthMultiplier = hpMult, lanesCount = 3 },
                    new EnemyGroup { groupName = "Roi Final Paianjeni", enemyPrefab = spider, count = 26, spawnInterval = 0.32f, healthMultiplier = hpMult, lanesCount = 3 }
                }
            }
        };
    }
}