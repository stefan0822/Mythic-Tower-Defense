using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class EnemyGroup
{
    public string groupName = "Rand 1";
    public GameObject enemyPrefab;
    public int count = 5;
    public float spawnInterval = 0.8f;
    public float healthMultiplier = 1f;

    [Range(1, 3)]
    [Tooltip("Pe cate randuri paralele sa mearga acest grup (1 = centru, 2 = doua benzi, 3 = toata latimea drumului)")]
    public int lanesCount = 1;

    [Tooltip("Optional: trage un traseu fix aici. Daca e gol, foloseste traseul predefinit dupa index.")]
    public WaypointPath specificPath;

    [Tooltip("Index predefinit din traseele nivelului curent (-1 = distribuire automata ciclica 0, 1, 2... fara random)")]
    public int predefinedPathIndex = -1;
}

[System.Serializable]
public class WaveConfig
{
    public string waveName = "Wave 1";

    [Tooltip("Daca este bifat, randurile acestui wave vin intercalate determinist (ex: sol + lilieci deasupra simultan)")]
    public bool mixAllRows = false;

    [Tooltip("Pauza (in secunde) intre randuri, cand Mix All Rows este debifat")]
    public float delayBetweenRows = 2.0f;

    [Tooltip("Banuti primiti la finalul acestui wave")]
    public int waveClearBonus = 30;

    [Tooltip("Trasee suplimentare ale acestui wave")]
    public WaypointPath[] defaultPaths;

    [Header("Randurile de mobi din acest Wave")]
    public List<EnemyGroup> rows = new List<EnemyGroup>();
}

[System.Serializable]
public class SeasonWaveConfig
{
    public string seasonName = "Primavara";

    [Header("Economie & Scalare Nivel")]
    [Tooltip("Gold-ul cu care incepe jucatorul cand intra in acest nivel")]
    public int startingGold = 210;

    [Tooltip("Multiplicator de gold pentru mobi si bonusuri in acest nivel (+30% per nivel)")]
    public float goldRewardMultiplier = 1.0f;

    [Header("Traseele active DOAR in acest nivel")]
    [Tooltip("Trage aici toate rutele din folderul acestui nivel")]
    public WaypointPath[] seasonPaths;

    [Header("Poarta & Efect Daramare")]
    public GameObject intactGateToHide;
    public GameObject gateFragmentsToActivate;
    public GameObject gateExplosionObject;

    [Header("Recompense & Timp Pregatire")]
    public int seasonClearBonus = 100;
    public float prepTimeBeforeSeason = 10f;

    public List<WaveConfig> waves = new List<WaveConfig>();
}

public class WaveSpawner : MonoBehaviour
{
    [Header("Seasons & Custom Waves")]
    public List<SeasonWaveConfig> seasons = new List<SeasonWaveConfig>();
    public float timeBetweenWaves = 7.5f;
    public int earlyStartGoldPerSecond = 2;
    public bool autoStartNextWave = true;
    public float laneSpacing = 1.35f;

    [Header("Izolare Nivel & Reset Economie")]
    [Tooltip("Debifat: nivelul anterior se opreste complet si merg DOAR traseele nivelului curent")]
    public bool accumulateUnlockedPaths = false;

    [Tooltip("Debifat: fiecare nivel are propriile sale wave-uri distincte")]
    public bool accumulatePreviousWaves = false;

    [Tooltip("Bifat: reseteaza Gold-ul la valoarea Starting Gold a fiecarui nivel nou")]
    public bool resetEconomyEachSeason = true;

    private int currentSeasonIndex = 0;
    private int currentWaveIndex = -1;
    private int aliveEnemies = 0;
    private bool isSpawning = false;
    private bool isWaitingForNextWave = false;
    private float countdown = 5f;
    private bool levelCompleted = false;

    private readonly List<WaypointPath> activeLevelPaths = new List<WaypointPath>();
    private readonly List<WaveConfig> activeSeasonWaveQueue = new List<WaveConfig>();
    private int deterministicPathCursor = 0;

    public int CurrentWave => currentWaveIndex + 1;
    public int TotalWavesInCurrentSeason => activeSeasonWaveQueue.Count;
    public string CurrentSeasonName => (seasons != null && currentSeasonIndex < seasons.Count)
        ? seasons[currentSeasonIndex].seasonName : "";
    public bool IsWaitingForNextWave => isWaitingForNextWave;
    public float RemainingCountdown => Mathf.Max(0f, countdown);
    public int CurrentEarlyStartBonus => Mathf.CeilToInt(RemainingCountdown) * earlyStartGoldPerSecond;

    public event Action<string> OnSeasonOpened;
    public event Action<int, int> OnWaveStarted;
    public event Action OnAllSeasonsCompleted;

    private struct SpawnInstruction
    {
        public GameObject prefab;
        public float hpMultiplier;
        public float delayAfter;
        public WaypointPath path;
        public float laneOffset;
    }

    private void Start()
    {
        activeLevelPaths.Clear();
        deterministicPathCursor = 0;
        if (seasons != null && seasons.Count > 0)
        {
            PrepareSeason(0);
        }
    }

    private void PrepareSeason(int seasonIdx)
    {
        currentSeasonIndex = seasonIdx;
        currentWaveIndex = -1;
        deterministicPathCursor = 0;
        SeasonWaveConfig season = seasons[seasonIdx];

        if (resetEconomyEachSeason && CurrencyManager.Instance != null)
        {
            ResetCurrencyTo(season.startingGold);
        }

        OpenSeasonGate(season);

        if (!accumulateUnlockedPaths)
        {
            activeLevelPaths.Clear();
        }

        if (season.seasonPaths != null)
        {
            foreach (WaypointPath p in season.seasonPaths)
            {
                if (p != null && !activeLevelPaths.Contains(p))
                {
                    activeLevelPaths.Add(p);
                }
            }
        }

        activeSeasonWaveQueue.Clear();
        if (accumulatePreviousWaves)
        {
            for (int s = 0; s <= seasonIdx; s++)
            {
                if (seasons[s].waves != null)
                {
                    activeSeasonWaveQueue.AddRange(seasons[s].waves);
                }
            }
        }
        else if (season.waves != null)
        {
            activeSeasonWaveQueue.AddRange(season.waves);
        }

        countdown = season.prepTimeBeforeSeason;
        isWaitingForNextWave = true;
    }

    private void ResetCurrencyTo(int targetGold)
    {
        CurrencyManager cm = CurrencyManager.Instance;
        if (cm == null) return;

        var type = cm.GetType();
        var currentGoldProp = type.GetProperty("CurrentGold");
        if (currentGoldProp != null && currentGoldProp.CanRead)
        {
            int current = (int)currentGoldProp.GetValue(cm);
            int diff = targetGold - current;
            if (diff > 0) cm.AddGold(diff);
            else if (diff < 0)
            {
                var spendMethod = type.GetMethod("SpendGold");
                if (spendMethod != null) spendMethod.Invoke(cm, new object[] { -diff });
            }
            return;
        }

        var goldField = type.GetField("currentGold", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
        if (goldField != null)
        {
            int current = (int)goldField.GetValue(cm);
            cm.AddGold(targetGold - current);
        }
    }

    private void Update()
    {
        if (GameHealthManager.Instance != null && GameHealthManager.Instance.IsGameOver) return;
        if (levelCompleted || seasons == null || seasons.Count == 0) return;
        if (isSpawning || aliveEnemies > 0) return;

        SeasonWaveConfig activeSeason = seasons[currentSeasonIndex];
        float goldMult = Mathf.Max(0.1f, activeSeason.goldRewardMultiplier);

        if (!isWaitingForNextWave)
        {
            if (currentWaveIndex >= 0 && currentWaveIndex < activeSeasonWaveQueue.Count)
            {
                int bonus = Mathf.RoundToInt(activeSeasonWaveQueue[currentWaveIndex].waveClearBonus * goldMult);
                if (CurrencyManager.Instance != null)
                {
                    CurrencyManager.Instance.AddGold(bonus);
                }
            }

            if (currentWaveIndex >= activeSeasonWaveQueue.Count - 1)
            {
                if (CurrencyManager.Instance != null)
                {
                    int seasonBonus = Mathf.RoundToInt(activeSeason.seasonClearBonus * goldMult);
                    CurrencyManager.Instance.AddGold(seasonBonus);
                }

                if (currentSeasonIndex < seasons.Count - 1)
                {
                    PrepareSeason(currentSeasonIndex + 1);
                    Debug.Log($"Nivelul {seasons[currentSeasonIndex].seasonName} a inceput! Gold start: {seasons[currentSeasonIndex].startingGold}g | Gold mult: {seasons[currentSeasonIndex].goldRewardMultiplier:F2}x");
                }
                else
                {
                    levelCompleted = true;
                    OnAllSeasonsCompleted?.Invoke();
                    Debug.Log("VICTORIE! Toate cele 4 nivele au fost completate!");
                }
                return;
            }

            countdown = timeBetweenWaves;
            isWaitingForNextWave = true;
        }

        if (autoStartNextWave && isWaitingForNextWave)
        {
            countdown -= Time.deltaTime;
            if (countdown <= 0f)
            {
                StartNextWave(false);
            }
        }
    }

    public void StartNextWaveFromButton()
    {
        StartNextWave(true);
    }

    public void StartNextWave(bool giveEarlyBonus = true)
    {
        if (isSpawning || levelCompleted || !isWaitingForNextWave) return;

        if (giveEarlyBonus && countdown > 0f && CurrencyManager.Instance != null)
        {
            CurrencyManager.Instance.AddGold(CurrentEarlyStartBonus);
        }

        isWaitingForNextWave = false;
        currentWaveIndex++;

        if (currentWaveIndex < activeSeasonWaveQueue.Count)
        {
            OnWaveStarted?.Invoke(currentWaveIndex + 1, activeSeasonWaveQueue.Count);
            StartCoroutine(SpawnWaveRoutine(activeSeasonWaveQueue[currentWaveIndex]));
        }
    }

    private void OpenSeasonGate(SeasonWaveConfig season)
    {
        if (season.intactGateToHide != null)
        {
            season.intactGateToHide.SetActive(false);
        }

        if (season.gateFragmentsToActivate != null)
        {
            season.gateFragmentsToActivate.SetActive(true);
        }

        if (season.gateExplosionObject != null)
        {
            season.gateExplosionObject.SetActive(true);
            DistrugerePoarta dp = season.gateExplosionObject.GetComponent<DistrugerePoarta>();
            if (dp != null)
            {
                dp.Distruge();
            }

            foreach (ParticleSystem ps in season.gateExplosionObject.GetComponentsInChildren<ParticleSystem>())
            {
                ps.Play();
            }
            AudioSource sfx = season.gateExplosionObject.GetComponentInChildren<AudioSource>();
            if (sfx != null)
            {
                sfx.Play();
            }
        }

        OnSeasonOpened?.Invoke(season.seasonName);
    }

    private float GetLaneOffset(int indexInGroup, int lanesCount)
    {
        if (lanesCount <= 1) return 0f;
        if (lanesCount == 2)
            return (indexInGroup % 2 == 0) ? -laneSpacing * 0.7f : laneSpacing * 0.7f;

        int mod = indexInGroup % 3;
        if (mod == 0) return -laneSpacing;
        if (mod == 1) return 0f;
        return laneSpacing;
    }

    private IEnumerator SpawnWaveRoutine(WaveConfig wave)
    {
        isSpawning = true;

        if (wave.defaultPaths != null)
        {
            foreach (WaypointPath p in wave.defaultPaths)
            {
                if (p != null && !activeLevelPaths.Contains(p))
                {
                    activeLevelPaths.Add(p);
                }
            }
        }

        if (!wave.mixAllRows)
        {
            for (int r = 0; r < wave.rows.Count; r++)
            {
                EnemyGroup row = wave.rows[r];
                if (row.enemyPrefab == null || row.count <= 0) continue;

                WaypointPath groupPath = PickDeterministicPath(row.specificPath, row.predefinedPathIndex, wave.defaultPaths, r);

                for (int i = 0; i < row.count; i++)
                {
                    float offset = GetLaneOffset(i, row.lanesCount);
                    SpawnSingleEnemy(row.enemyPrefab, groupPath, row.healthMultiplier, offset);
                    yield return new WaitForSeconds(row.spawnInterval);
                }

                if (r < wave.rows.Count - 1 && wave.delayBetweenRows > 0f)
                {
                    yield return new WaitForSeconds(wave.delayBetweenRows);
                }
            }
        }
        else
        {
            List<SpawnInstruction> pool = new List<SpawnInstruction>();
            int maxCount = 0;
            WaypointPath[] rowAssignedPaths = new WaypointPath[wave.rows.Count];

            for (int r = 0; r < wave.rows.Count; r++)
            {
                EnemyGroup row = wave.rows[r];
                if (row.enemyPrefab == null || row.count <= 0) continue;
                if (row.count > maxCount) maxCount = row.count;
                rowAssignedPaths[r] = PickDeterministicPath(row.specificPath, row.predefinedPathIndex, wave.defaultPaths, r);
            }

            for (int i = 0; i < maxCount; i++)
            {
                for (int r = 0; r < wave.rows.Count; r++)
                {
                    EnemyGroup row = wave.rows[r];
                    if (row.enemyPrefab == null || i >= row.count) continue;

                    pool.Add(new SpawnInstruction
                    {
                        prefab = row.enemyPrefab,
                        hpMultiplier = row.healthMultiplier,
                        delayAfter = row.spawnInterval * 0.55f,
                        path = rowAssignedPaths[r],
                        laneOffset = GetLaneOffset(i, row.lanesCount)
                    });
                }
            }

            foreach (SpawnInstruction item in pool)
            {
                SpawnSingleEnemy(item.prefab, item.path, item.hpMultiplier, item.laneOffset);
                yield return new WaitForSeconds(item.delayAfter);
            }
        }

        isSpawning = false;
    }

    private WaypointPath PickDeterministicPath(WaypointPath specific, int predefinedIndex, WaypointPath[] waveDefaults, int rowIndex)
    {
        if (specific != null) return specific;

        List<WaypointPath> candidates = new List<WaypointPath>();
        if (activeLevelPaths.Count > 0)
        {
            candidates.AddRange(activeLevelPaths);
        }

        if (waveDefaults != null)
        {
            foreach (WaypointPath p in waveDefaults)
            {
                if (p != null && !candidates.Contains(p))
                {
                    candidates.Add(p);
                }
            }
        }

        if (candidates.Count == 0) return null;

        if (predefinedIndex >= 0)
        {
            return candidates[predefinedIndex % candidates.Count];
        }

        int chosenIdx = (deterministicPathCursor + rowIndex) % candidates.Count;
        deterministicPathCursor = (deterministicPathCursor + 1) % candidates.Count;
        return candidates[chosenIdx];
    }

    private void SpawnSingleEnemy(GameObject prefab, WaypointPath chosenPath, float hpMultiplier, float laneOffset = 0f)
    {
        if (prefab == null || chosenPath == null) return;

        Vector3 spawnPos = (chosenPath.waypoints != null && chosenPath.waypoints.Length > 0)
            ? chosenPath.waypoints[0].position
            : chosenPath.transform.position;

        GameObject obj = Instantiate(prefab, spawnPos, Quaternion.identity);
        Enemy enemy = obj.GetComponent<Enemy>();
        if (enemy != null)
        {
            float goldMult = (seasons != null && currentSeasonIndex < seasons.Count)
                ? Mathf.Max(0.1f, seasons[currentSeasonIndex].goldRewardMultiplier)
                : 1f;

            enemy.maxHealth *= hpMultiplier;
            enemy.goldReward = Mathf.RoundToInt(enemy.goldReward * goldMult);
            enemy.SetPath(chosenPath, laneOffset);
            aliveEnemies++;
            StartCoroutine(TrackEnemyDeath(obj));
        }
    }

    private IEnumerator TrackEnemyDeath(GameObject enemyObj)
    {
        while (enemyObj != null)
        {
            yield return null;
        }
        aliveEnemies = Mathf.Max(0, aliveEnemies - 1);
    }
}