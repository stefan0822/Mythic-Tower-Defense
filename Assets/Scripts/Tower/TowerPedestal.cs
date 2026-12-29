using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[System.Serializable]
public class TowerOption
{
    public string towerName;
    public Sprite icon;
    public GameObject level1Prefab;
    public int buildCost = 50;
    public GameObject level2Prefab;
    public int level2Cost = 75;
    public GameObject level3Prefab;
    public int level3Cost = 105;
}

public class TowerPedestal : MonoBehaviour
{
    [Header("Tower Options & Balance")]
    public List<TowerOption> towerOptions = new List<TowerOption>();
    public Transform spawnPoint;
    [Range(0f, 1f)]
    public float sellRefundPercent = 0.8f;
    public float towerScaleMultiplier = 3.2f;
    public float damageMultiplier = 1.015f;

    [Header("Radial Menu (Text Only)")]
    public float ringRadius = 115f;
    public float cardSizePx = 108f;
    public float menuVerticalScreenOffset = 10f;

    [Header("Compatibilitate MasterGameBalancer")]
    public float nodeSize = 108f;
    public Vector2 cardSize = new Vector2(108f, 108f);
    public float menuWorldScale = 0.03f;
    public float autoCloseRadius = 250f;
    public float menuHeightOffset = 1.5f;

    [Header("Palette")]
    public Color ringBlueColor = new Color(0.13f, 0.31f, 0.56f, 0.96f);
    public Color cardFrameBlue = new Color(0.12f, 0.29f, 0.54f, 1.0f);
    public Color cardInnerSkyBlue = new Color(0.24f, 0.44f, 0.70f, 0.98f);
    public Color cardDisabledInner = new Color(0.24f, 0.26f, 0.30f, 0.94f);
    public Color cardDisabledFrame = new Color(0.15f, 0.16f, 0.19f, 0.96f);
    public Color upgradeInnerGreen = new Color(0.18f, 0.56f, 0.32f, 0.98f);
    public Color upgradeFrameGreen = new Color(0.09f, 0.36f, 0.19f, 1.0f);
    public Color sellInnerRed = new Color(0.68f, 0.20f, 0.22f, 0.98f);
    public Color sellFrameRed = new Color(0.45f, 0.10f, 0.12f, 1.0f);

    private static TowerPedestal currentlyOpenPedestal;
    private static Canvas sharedOverlayCanvas;
    private static Sprite cachedRingSprite;
    private static int lastClickHandledFrame = -1;

    private GameObject currentTowerInstance;
    private TowerOption selectedOption;
    private int currentLevel = 0;

    private RectTransform menuRoot;
    private LineRenderer rangeLineRenderer;
    private LineRenderer pedestalGlowRenderer;
    private Camera mainCam;
    private int openedOnFrame = -1;

    private void Awake()
    {
        if (spawnPoint == null)
            spawnPoint = transform;

        if (EventSystem.current == null && FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            esObj.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            esObj.AddComponent<StandaloneInputModule>();
#endif
        }

        BoxCollider box = GetComponent<BoxCollider>();
        if (box == null)
            box = gameObject.AddComponent<BoxCollider>();
        box.isTrigger = false;
        box.center = new Vector3(0f, 0.75f, 0f);
        box.size = new Vector3(3.6f, 2.2f, 3.6f);
    }

    private void Update()
    {
        mainCam = GetActiveCamera();

        if (lastClickHandledFrame != Time.frameCount)
        {
            if (IsRightClickDown())
            {
                lastClickHandledFrame = Time.frameCount;
                HandleRightClick();
            }
            else if (IsLeftClickDown())
            {
                lastClickHandledFrame = Time.frameCount;
                HandleLeftClick();
            }
        }

        if (currentlyOpenPedestal == this && menuRoot != null && mainCam != null)
        {
            Vector3 worldAnchor = spawnPoint.position + Vector3.up * 0.4f;
            Vector3 screenPos = mainCam.WorldToScreenPoint(worldAnchor);

            if (screenPos.z < 0f)
            {
                CloseMenu();
                return;
            }

            menuRoot.position = new Vector3(screenPos.x, screenPos.y + menuVerticalScreenOffset, 0f);
        }
    }

    private void OnDestroy()
    {
        if (currentlyOpenPedestal == this)
            CloseMenu();
    }

    private void HandleRightClick()
    {
        if (TryRaycastPedestal(out TowerPedestal hitPedestal))
        {
            if (currentlyOpenPedestal == hitPedestal)
                hitPedestal.CloseMenu();
            else
                hitPedestal.OpenMenu();
        }
        else if (currentlyOpenPedestal != null)
        {
            currentlyOpenPedestal.CloseMenu();
        }
    }

    private void HandleLeftClick()
    {
        if (IsPointerOverRadialCard())
            return;

        if (TryRaycastPedestal(out TowerPedestal hitPedestal))
        {
            if (currentlyOpenPedestal != hitPedestal)
                hitPedestal.OpenMenu();
            return;
        }

        if (currentlyOpenPedestal != null && Time.frameCount > currentlyOpenPedestal.openedOnFrame)
        {
            currentlyOpenPedestal.CloseMenu();
        }
    }

    private bool TryRaycastPedestal(out TowerPedestal hitPedestal)
    {
        hitPedestal = null;
        if (mainCam == null) return false;

        Ray ray = mainCam.ScreenPointToRay(GetMouseScreenPosition());
        RaycastHit[] hits = Physics.RaycastAll(ray, 1000f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        for (int i = 0; i < hits.Length; i++)
        {
            TowerPedestal ped = hits[i].collider.GetComponentInParent<TowerPedestal>();
            if (ped != null)
            {
                hitPedestal = ped;
                return true;
            }
        }
        return false;
    }

    private Camera GetActiveCamera()
    {
        if (Camera.main != null && Camera.main.isActiveAndEnabled)
            return Camera.main;

        Camera[] allCams = FindObjectsByType<Camera>(FindObjectsInactive.Exclude);
        for (int i = 0; i < allCams.Length; i++)
        {
            if (allCams[i].isActiveAndEnabled)
                return allCams[i];
        }
        return null;
    }

    private bool IsRightClickDown()
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
            return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetMouseButtonDown(1))
            return true;
#endif
        return false;
    }

    private bool IsLeftClickDown()
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetMouseButtonDown(0))
            return true;
#endif
        return false;
    }

    private Vector2 GetMouseScreenPosition()
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
            return Mouse.current.position.ReadValue();
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.mousePosition;
#else
        return Vector2.zero;
#endif
    }

    private bool IsPointerOverRadialCard()
    {
        if (EventSystem.current == null || currentlyOpenPedestal == null || currentlyOpenPedestal.menuRoot == null)
            return false;

        PointerEventData eventData = new PointerEventData(EventSystem.current)
        {
            position = GetMouseScreenPosition()
        };

        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);

        for (int i = 0; i < results.Count; i++)
        {
            if (results[i].gameObject != null &&
                results[i].gameObject.transform.IsChildOf(currentlyOpenPedestal.menuRoot))
            {
                return true;
            }
        }
        return false;
    }

    private static Canvas GetOrCreateSharedCanvas()
    {
        if (sharedOverlayCanvas != null)
            return sharedOverlayCanvas;

        GameObject canvasObj = new GameObject("PedestalRadialCanvas");
        sharedOverlayCanvas = canvasObj.AddComponent<Canvas>();
        sharedOverlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        sharedOverlayCanvas.sortingOrder = 500;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();
        return sharedOverlayCanvas;
    }

    private int GetMaxAllowedLevelForOption(TowerOption opt, out int unlockSeasonNumber)
    {
        unlockSeasonNumber = 1;
        if (opt == null || opt.level1Prefab == null) return 1;

        int currentSeasonNumber = 1;
        WaveSpawner spawner = FindAnyObjectByType<WaveSpawner>();
        if (spawner != null)
        {
            var field = typeof(WaveSpawner).GetField("currentSeasonIndex",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null && field.FieldType == typeof(int))
            {
                currentSeasonNumber = (int)field.GetValue(spawner) + 1;
            }
            else
            {
                var prop = typeof(WaveSpawner).GetProperty("CurrentSeasonIndex",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (prop != null && prop.PropertyType == typeof(int))
                {
                    currentSeasonNumber = (int)prop.GetValue(spawner) + 1;
                }
            }
        }

        TowerBase tb = opt.level1Prefab.GetComponentInChildren<TowerBase>(true);
        bool isArcher = (tb != null && !(tb is LaserTower) && !(tb is AreaPulseTower));

        if (currentSeasonNumber <= 1)
        {
            unlockSeasonNumber = isArcher ? 2 : 3;
            return 1;
        }
        if (currentSeasonNumber == 2)
        {
            if (isArcher)
            {
                unlockSeasonNumber = 4;
                return 2;
            }
            unlockSeasonNumber = 3;
            return 1;
        }
        if (currentSeasonNumber == 3)
        {
            unlockSeasonNumber = 4;
            return 2;
        }

        unlockSeasonNumber = 4;
        return 3;
    }

    public void OpenMenu()
    {
        if (currentlyOpenPedestal != null && currentlyOpenPedestal != this)
            currentlyOpenPedestal.CloseMenu();

        CloseMenu();
        currentlyOpenPedestal = this;
        openedOnFrame = Time.frameCount;

        if (mainCam == null)
            mainCam = GetActiveCamera();

        if (currentLevel == 0 && (towerOptions == null || towerOptions.Count == 0))
            return;

        Canvas canvas = GetOrCreateSharedCanvas();

        GameObject rootObj = new GameObject("JohnnyRadial_" + name);
        rootObj.transform.SetParent(canvas.transform, false);
        menuRoot = rootObj.AddComponent<RectTransform>();
        menuRoot.sizeDelta = new Vector2(360f, 360f);

        if (mainCam != null)
        {
            Vector3 screenPos = mainCam.WorldToScreenPoint(spawnPoint.position + Vector3.up * 0.4f);
            menuRoot.position = new Vector3(screenPos.x, screenPos.y + menuVerticalScreenOffset, 0f);
        }

        TowerMenuSkin skin = FindAnyObjectByType<TowerMenuSkin>();
        CreateBlueRing(menuRoot, skin);
        ShowPedestalGlow();

        int gold = CurrencyManager.Instance != null ? CurrencyManager.Instance.CurrentGold : 9999;

        if (currentLevel == 0)
        {
            float defaultRange = GetPrefabRange(towerOptions[0].level1Prefab);
            ShowRangeCircle(defaultRange, new Color(0.20f, 0.85f, 1.0f, 0.85f));

            Vector2[] customPositions = new Vector2[]
            {
                new Vector2(0f, ringRadius),
                new Vector2(ringRadius * 1.12f, -8f),
                new Vector2(-ringRadius * 1.12f, -8f)
            };
            float[] customTilts = new float[] { -1.5f, 2.5f, -2.5f };

            int count = towerOptions.Count;
            for (int i = 0; i < count; i++)
            {
                TowerOption opt = towerOptions[i];
                Vector2 pos;
                float tiltZ;

                if (count == 3)
                {
                    pos = customPositions[i];
                    tiltZ = customTilts[i];
                }
                else
                {
                    float angleDeg = 90f - (360f / count) * i;
                    float rad = angleDeg * Mathf.Deg2Rad;
                    pos = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * ringRadius;
                    tiltZ = (i % 2 == 0) ? -2f : 2f;
                }

                bool canAfford = gold >= opt.buildCost && opt.level1Prefab != null;
                int index = i;
                float optRange = GetPrefabRange(opt.level1Prefab);
                string displayName = string.IsNullOrEmpty(opt.towerName) ? $"TURN {i + 1}" : opt.towerName.ToUpper();

                CreateTextCard(
                    menuRoot,
                    pos,
                    tiltZ,
                    displayName,
                    $"{opt.buildCost}g",
                    canAfford ? cardInnerSkyBlue : cardDisabledInner,
                    canAfford ? cardFrameBlue : cardDisabledFrame,
                    canAfford,
                    () => BuildTower(index),
                    () => ShowRangeCircle(optRange, new Color(0.20f, 0.85f, 1.0f, 0.90f)),
                    GetBuildCardSprite(skin, opt, displayName),
                    skin != null ? skin.coinIcon : null
                );
            }
        }
        else
        {
            float currentRange = currentTowerInstance != null ? GetPrefabRange(currentTowerInstance) : 15f;
            ShowRangeCircle(currentRange, new Color(0.20f, 0.85f, 1.0f, 0.85f));

            bool hasNextPrefab = (currentLevel == 1 && selectedOption.level2Prefab != null) ||
                                 (currentLevel == 2 && selectedOption.level3Prefab != null);

            if (hasNextPrefab)
            {
                int maxAllowed = GetMaxAllowedLevelForOption(selectedOption, out int unlockSeason);
                bool unlockedInSeason = (currentLevel + 1) <= maxAllowed;
                int nextCost = (currentLevel == 1) ? selectedOption.level2Cost : selectedOption.level3Cost;
                GameObject nextPrefab = (currentLevel == 1) ? selectedOption.level2Prefab : selectedOption.level3Prefab;
                float nextRange = GetPrefabRange(nextPrefab);

                if (!unlockedInSeason)
                {
                    CreateTextCard(
                        menuRoot,
                        new Vector2(0f, ringRadius),
                        -1.5f,
                        "BLOCAT",
                        $"SEZ. {unlockSeason}",
                        cardDisabledInner,
                        cardDisabledFrame,
                        false,
                        null,
                        null,
                        skin != null ? skin.archerButton : null
                    );
                }
                else
                {
                    bool canAfford = gold >= nextCost;
                    CreateTextCard(
                        menuRoot,
                        new Vector2(0f, ringRadius),
                        -1.5f,
                        $"LVL {currentLevel + 1}",
                        $"{nextCost}g",
                        canAfford ? upgradeInnerGreen : cardDisabledInner,
                        canAfford ? upgradeFrameGreen : cardDisabledFrame,
                        canAfford,
                        UpgradeTower,
                        () => ShowRangeCircle(nextRange, new Color(0.25f, 1.0f, 0.45f, 0.92f)),
                        skin != null ? skin.archerButton : null,
                        skin != null ? skin.coinIcon : null
                    );
                }
            }
            else
            {
                CreateTextCard(
                    menuRoot,
                    new Vector2(0f, ringRadius),
                    0f,
                    "MAX",
                    "LVL 3",
                    cardDisabledInner,
                    new Color(0.85f, 0.65f, 0.15f, 1f),
                    false,
                    null,
                    null,
                    skin != null ? skin.archerButton : null
                );
            }

            int refund = CalculateRefund();
            CreateTextCard(
                menuRoot,
                new Vector2(0f, -ringRadius),
                2f,
                "VINDE",
                $"+{refund}g",
                sellInnerRed,
                sellFrameRed,
                true,
                SellTower,
                () => ShowRangeCircle(currentRange, new Color(0.20f, 0.85f, 1.0f, 0.85f)),
                skin != null ? skin.laserButton : null,
                skin != null ? skin.coinIcon : null
            );
        }
    }

    public void CloseMenu()
    {
        if (menuRoot != null)
        {
            Destroy(menuRoot.gameObject);
            menuRoot = null;
        }
        HideRangeCircle();
        HidePedestalGlow();
        if (currentlyOpenPedestal == this)
            currentlyOpenPedestal = null;
    }

    private float GetPrefabRange(GameObject obj)
    {
        if (obj == null) return 15f;
        TowerBase tb = obj.GetComponentInChildren<TowerBase>(true);
        if (tb != null)
        {
            var field = typeof(TowerBase).GetField("range",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null && field.FieldType == typeof(float))
                return (float)field.GetValue(tb);
        }
        return 15f;
    }

    private void ShowPedestalGlow()
    {
        if (pedestalGlowRenderer == null)
        {
            GameObject lrObj = new GameObject("PedestalGlowRing");
            lrObj.transform.SetParent(transform, false);
            pedestalGlowRenderer = lrObj.AddComponent<LineRenderer>();
            pedestalGlowRenderer.useWorldSpace = true;
            pedestalGlowRenderer.loop = true;
            pedestalGlowRenderer.startWidth = 0.35f;
            pedestalGlowRenderer.endWidth = 0.35f;
            pedestalGlowRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pedestalGlowRenderer.receiveShadows = false;
            pedestalGlowRenderer.material = new Material(Shader.Find("Sprites/Default"));
        }

        Color glowOrange = new Color(1.0f, 0.62f, 0.08f, 0.95f);
        pedestalGlowRenderer.startColor = glowOrange;
        pedestalGlowRenderer.endColor = glowOrange;

        int segments = 48;
        pedestalGlowRenderer.positionCount = segments;
        Vector3 center = spawnPoint.position + Vector3.up * 0.32f;
        float r = 2.05f;
        for (int i = 0; i < segments; i++)
        {
            float angle = (float)i / segments * Mathf.PI * 2f;
            pedestalGlowRenderer.SetPosition(i, center + new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r));
        }
    }

    private void HidePedestalGlow()
    {
        if (pedestalGlowRenderer != null)
        {
            Destroy(pedestalGlowRenderer.gameObject);
            pedestalGlowRenderer = null;
        }
    }

    private void ShowRangeCircle(float radius, Color color)
    {
        if (radius <= 0.1f) return;

        if (rangeLineRenderer == null)
        {
            GameObject lrObj = new GameObject("RangeIndicator");
            lrObj.transform.SetParent(transform, false);
            rangeLineRenderer = lrObj.AddComponent<LineRenderer>();
            rangeLineRenderer.useWorldSpace = true;
            rangeLineRenderer.loop = true;
            rangeLineRenderer.startWidth = 0.30f;
            rangeLineRenderer.endWidth = 0.30f;
            rangeLineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rangeLineRenderer.receiveShadows = false;
            rangeLineRenderer.material = new Material(Shader.Find("Sprites/Default"));
        }

        rangeLineRenderer.enabled = true;
        rangeLineRenderer.startColor = color;
        rangeLineRenderer.endColor = color;

        int segments = 72;
        rangeLineRenderer.positionCount = segments;
        Vector3 center = spawnPoint.position + Vector3.up * 0.28f;

        for (int i = 0; i < segments; i++)
        {
            float angle = (float)i / segments * Mathf.PI * 2f;
            Vector3 pos = center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            rangeLineRenderer.SetPosition(i, pos);
        }
    }

    private void HideRangeCircle()
    {
        if (rangeLineRenderer != null)
        {
            Destroy(rangeLineRenderer.gameObject);
            rangeLineRenderer = null;
        }
    }

    private void BuildTower(int optionIndex)
    {
        if (optionIndex < 0 || optionIndex >= towerOptions.Count) return;
        TowerOption opt = towerOptions[optionIndex];
        if (opt.level1Prefab == null) return;

        if (CurrencyManager.Instance != null && !CurrencyManager.Instance.SpendGold(opt.buildCost))
            return;

        selectedOption = opt;
        currentLevel = 1;
        SpawnPrefab(opt.level1Prefab);
        CloseMenu();
    }

    private void UpgradeTower()
    {
        if (selectedOption == null) return;

        int maxAllowed = GetMaxAllowedLevelForOption(selectedOption, out _);
        if (currentLevel + 1 > maxAllowed) return;

        GameObject nextPrefab = null;
        int cost = 0;

        if (currentLevel == 1 && selectedOption.level2Prefab != null)
        {
            nextPrefab = selectedOption.level2Prefab;
            cost = selectedOption.level2Cost;
        }
        else if (currentLevel == 2 && selectedOption.level3Prefab != null)
        {
            nextPrefab = selectedOption.level3Prefab;
            cost = selectedOption.level3Cost;
        }

        if (nextPrefab == null) return;
        if (CurrencyManager.Instance != null && !CurrencyManager.Instance.SpendGold(cost))
            return;

        currentLevel++;
        SpawnPrefab(nextPrefab);
        CloseMenu();
    }

    private void SellTower()
    {
        int refund = CalculateRefund();
        if (CurrencyManager.Instance != null && refund > 0)
            CurrencyManager.Instance.AddGold(refund);

        if (currentTowerInstance != null)
            Destroy(currentTowerInstance);

        currentTowerInstance = null;
        selectedOption = null;
        currentLevel = 0;
        CloseMenu();
    }

    private int CalculateRefund()
    {
        if (selectedOption == null || currentLevel == 0) return 0;
        int totalSpent = selectedOption.buildCost;
        if (currentLevel >= 2) totalSpent += selectedOption.level2Cost;
        if (currentLevel >= 3) totalSpent += selectedOption.level3Cost;
        return Mathf.RoundToInt(totalSpent * sellRefundPercent);
    }

    private void SpawnPrefab(GameObject prefab)
    {
        if (currentTowerInstance != null)
            Destroy(currentTowerInstance);

        currentTowerInstance = Instantiate(prefab, spawnPoint.position, spawnPoint.rotation, transform);

        // Forteaza o marime clara a turnurilor pe harta (nu in miniatura)
        float finalScale = Mathf.Max(towerScaleMultiplier, 3.0f);
        currentTowerInstance.transform.localScale = prefab.transform.localScale * finalScale;

        ApplyDamageBoost(currentTowerInstance, damageMultiplier);
    }

    private void ApplyDamageBoost(GameObject towerObj, float mult)
    {
        if (towerObj == null || Mathf.Approximately(mult, 1f)) return;

        TowerBase[] towers = towerObj.GetComponentsInChildren<TowerBase>(true);
        for (int i = 0; i < towers.Length; i++)
        {
            var flags = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var dmgField = typeof(TowerBase).GetField("damage", flags);
            if (dmgField != null)
            {
                if (dmgField.FieldType == typeof(float))
                {
                    float val = (float)dmgField.GetValue(towers[i]);
                    dmgField.SetValue(towers[i], val * mult);
                }
                else if (dmgField.FieldType == typeof(int))
                {
                    int val = (int)dmgField.GetValue(towers[i]);
                    dmgField.SetValue(towers[i], Mathf.CeilToInt(val * mult));
                }
            }
        }
    }

    private static Sprite GetBuildCardSprite(TowerMenuSkin skin, TowerOption option, string title)
    {
        if (skin == null) return null;
        if (title.IndexOf("ARCHER", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            title.IndexOf("ARCAS", System.StringComparison.OrdinalIgnoreCase) >= 0)
            return skin.archerButton;
        if (title.IndexOf("PULSE", System.StringComparison.OrdinalIgnoreCase) >= 0)
            return skin.pulseButton;
        if (title.IndexOf("LASER", System.StringComparison.OrdinalIgnoreCase) >= 0)
            return skin.laserButton;

        TowerBase tower = option.level1Prefab != null
            ? option.level1Prefab.GetComponentInChildren<TowerBase>(true)
            : null;
        if (tower is AreaPulseTower) return skin.pulseButton;
        if (tower is LaserTower) return skin.laserButton;
        return tower != null ? skin.archerButton : null;
    }

    private void CreateBlueRing(RectTransform parent, TowerMenuSkin skin)
    {
        GameObject ringObj = new GameObject("JohnnyBlueRing");
        ringObj.transform.SetParent(parent, false);
        RectTransform rt = ringObj.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(ringRadius * 2f, ringRadius * 2f);

        Image img = ringObj.AddComponent<Image>();
        img.sprite = GetThickRingSprite();
        img.color = skin != null ? skin.ringColor : ringBlueColor;
        img.raycastTarget = false;

        Shadow sh = ringObj.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.45f);
        sh.effectDistance = new Vector2(0f, -3f);
    }

    private void CreateTextCard(
        RectTransform parent, Vector2 anchoredPos, float tiltAngleZ,
        string towerTitle, string priceText,
        Color innerColor, Color frameColor, bool interactable,
        UnityEngine.Events.UnityAction onClick, UnityEngine.Events.UnityAction onHover,
        Sprite backgroundSprite = null, Sprite coinSprite = null)
    {
        GameObject frameObj = new GameObject("Card_" + towerTitle);
        frameObj.transform.SetParent(parent, false);
        RectTransform frameRt = frameObj.AddComponent<RectTransform>();
        frameRt.anchoredPosition = anchoredPos;
        frameRt.sizeDelta = new Vector2(cardSizePx, cardSizePx);
        frameRt.localRotation = Quaternion.Euler(0f, 0f, tiltAngleZ);

        Image frameImg = frameObj.AddComponent<Image>();
        bool hasCustomBackground = backgroundSprite != null;
        if (hasCustomBackground)
        {
            frameImg.sprite = backgroundSprite;
            frameImg.type = Image.Type.Simple;
            frameImg.color = Color.white;
        }
        else
        {
            frameImg.color = frameColor;
        }
        frameImg.raycastTarget = true;

        Shadow cardShadow = frameObj.AddComponent<Shadow>();
        cardShadow.effectColor = new Color(0f, 0f, 0f, 0.55f);
        cardShadow.effectDistance = new Vector2(3f, -4f);

        float borderThickness = 6f;
        GameObject innerObj = new GameObject("CardInner");
        innerObj.transform.SetParent(frameObj.transform, false);
        RectTransform innerRt = innerObj.AddComponent<RectTransform>();
        innerRt.sizeDelta = new Vector2(cardSizePx - borderThickness * 2f, cardSizePx - borderThickness * 2f);

        Image innerImg = innerObj.AddComponent<Image>();
        innerImg.color = hasCustomBackground ? Color.clear : innerColor;
        innerImg.raycastTarget = false;

        if (!hasCustomBackground)
        {
            Outline innerGloss = innerObj.AddComponent<Outline>();
            innerGloss.effectColor = new Color(1f, 1f, 1f, 0.40f);
            innerGloss.effectDistance = new Vector2(1.5f, -1.5f);
        }

        Button btn = frameObj.AddComponent<Button>();
        btn.targetGraphic = frameImg;
        if (hasCustomBackground)
        {
            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.97f, 0.85f, 1f);
            colors.pressedColor = new Color(0.82f, 0.78f, 0.66f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(0.48f, 0.48f, 0.48f, 1f);
            colors.colorMultiplier = 1f;
            btn.colors = colors;
        }
        btn.interactable = interactable;
        if (interactable && onClick != null)
            btn.onClick.AddListener(onClick);

        EventTrigger trigger = frameObj.AddComponent<EventTrigger>();

        EventTrigger.Entry enterEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enterEntry.callback.AddListener(_ =>
        {
            frameRt.localScale = Vector3.one * 1.12f;
            frameRt.SetAsLastSibling();
            onHover?.Invoke();
        });
        trigger.triggers.Add(enterEntry);

        EventTrigger.Entry exitEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exitEntry.callback.AddListener(_ =>
        {
            frameRt.localScale = Vector3.one;
        });
        trigger.triggers.Add(exitEntry);

        Font fnt = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        GameObject nameObj = new GameObject("TowerName");
        nameObj.transform.SetParent(innerObj.transform, false);
        RectTransform nameRt = nameObj.AddComponent<RectTransform>();
        nameRt.anchoredPosition = new Vector2(0f, 16f);
        nameRt.sizeDelta = new Vector2(cardSizePx - 14f, 36f);

        Text nameTxt = nameObj.AddComponent<Text>();
        nameTxt.text = towerTitle;
        nameTxt.font = fnt;
        nameTxt.fontSize = 18;
        nameTxt.fontStyle = FontStyle.Bold;
        nameTxt.alignment = TextAnchor.MiddleCenter;
        nameTxt.color = Color.white;
        nameTxt.raycastTarget = false;

        Outline nameOut = nameObj.AddComponent<Outline>();
        nameOut.effectColor = Color.black;
        nameOut.effectDistance = new Vector2(1.5f, -1.5f);

        bool showCoin = coinSprite != null && !string.IsNullOrEmpty(priceText) &&
                        priceText.EndsWith("g", System.StringComparison.Ordinal);

        Transform priceParent = innerObj.transform;
        if (showCoin)
        {
            GameObject rowObj = new GameObject("PriceRow");
            rowObj.transform.SetParent(innerObj.transform, false);
            RectTransform rowRt = rowObj.AddComponent<RectTransform>();
            rowRt.anchoredPosition = new Vector2(0f, -18f);
            rowRt.sizeDelta = new Vector2(cardSizePx - 14f, 34f);

            HorizontalLayoutGroup layout = rowObj.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 4f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            GameObject coinObj = new GameObject("CoinIcon");
            coinObj.transform.SetParent(rowObj.transform, false);
            coinObj.AddComponent<RectTransform>();
            Image coinImg = coinObj.AddComponent<Image>();
            coinImg.sprite = coinSprite;
            coinImg.preserveAspect = true;
            coinImg.raycastTarget = false;
            coinImg.color = interactable ? Color.white : new Color(0.65f, 0.65f, 0.65f, 1f);
            LayoutElement coinLayout = coinObj.AddComponent<LayoutElement>();
            coinLayout.preferredWidth = 22f;
            coinLayout.preferredHeight = 22f;
            coinLayout.flexibleWidth = 0f;
            coinLayout.flexibleHeight = 0f;
            priceParent = rowObj.transform;
        }

        GameObject priceObj = new GameObject("PriceText");
        priceObj.transform.SetParent(priceParent, false);
        RectTransform priceRt = priceObj.AddComponent<RectTransform>();
        priceRt.anchoredPosition = new Vector2(0f, showCoin ? 0f : -18f);
        priceRt.sizeDelta = new Vector2(cardSizePx - 14f, 34f);

        Text priceTxt = priceObj.AddComponent<Text>();
        priceTxt.text = showCoin ? priceText.Substring(0, priceText.Length - 1) : priceText;
        priceTxt.font = fnt;
        priceTxt.fontSize = 22;
        priceTxt.fontStyle = FontStyle.Bold;
        priceTxt.alignment = TextAnchor.MiddleCenter;
        priceTxt.color = interactable ? new Color(1f, 0.88f, 0.25f, 1f) : new Color(0.80f, 0.80f, 0.84f, 1f);
        priceTxt.raycastTarget = false;
        if (showCoin)
        {
            priceTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
            LayoutElement priceLayout = priceObj.AddComponent<LayoutElement>();
            priceLayout.preferredWidth = Mathf.Max(1f, Mathf.Ceil(priceTxt.preferredWidth) + 2f);
            priceLayout.preferredHeight = 30f;
            priceLayout.flexibleWidth = 0f;
            priceLayout.flexibleHeight = 0f;
        }

        Outline priceOut = priceObj.AddComponent<Outline>();
        priceOut.effectColor = Color.black;
        priceOut.effectDistance = new Vector2(1.8f, -1.8f);
    }

    private static Sprite GetThickRingSprite()
    {
        if (cachedRingSprite != null) return cachedRingSprite;

        int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float center = size * 0.5f;
        float outerR = center - 4f;
        float innerR = outerR - 14f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                float alpha = 0f;
                if (d <= outerR && d >= innerR)
                {
                    float edgeOuter = Mathf.Clamp01((outerR - d) * 1.5f);
                    float edgeInner = Mathf.Clamp01((d - innerR) * 1.5f);
                    alpha = Mathf.Min(edgeOuter, edgeInner);
                }
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        cachedRingSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        return cachedRingSprite;
    }
}