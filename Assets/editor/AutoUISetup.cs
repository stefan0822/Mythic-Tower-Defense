using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class AutoUISetup : EditorWindow
{
    [MenuItem("Tools/Build Game HUD Automatically")]
    public static void BuildHUD()
    {
        // 1. Gaseste sau creeaza Canvas-ul
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("Canvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasObj.AddComponent<GraphicRaycaster>();
        }
        else
        {
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
        }

        // 2. Asigura EventSystem
        if (Object.FindFirstObjectByType<EventSystem>() == null)
        {
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<StandaloneInputModule>();
        }

        // Curata un eventual HUD vechi generat anterior
        Transform oldHud = canvas.transform.Find("GameHUD_Root");
        if (oldHud != null)
        {
            Undo.DestroyObjectImmediate(oldHud.gameObject);
        }

        GameObject hudRoot = new GameObject("GameHUD_Root", typeof(RectTransform));
        hudRoot.transform.SetParent(canvas.transform, false);
        RectTransform rootRect = hudRoot.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;
        Undo.RegisterCreatedObjectUndo(hudRoot, "Build Game HUD");

        // 3. Bara de sus (Gold, Vieti, Season & Wave)
        GameObject topBar = CreatePanel(hudRoot.transform, "TopBar", new Vector2(0, 1), new Vector2(1, 1),
            new Vector2(0.5f, 1), new Vector2(0, 0), new Vector2(0, 75), new Color(0.08f, 0.08f, 0.1f, 0.82f));

        TextMeshProUGUI goldText = CreateTMP(topBar.transform, "GoldText", "Gold: 150", 30,
            new Vector2(0, 0), new Vector2(0.3f, 1), new Color(1f, 0.85f, 0.2f), TextAlignmentOptions.Left, new Vector2(30, 0), Vector2.zero);

        TextMeshProUGUI seasonWaveText = CreateTMP(topBar.transform, "SeasonWaveText", "Primavara — Wave 1/4", 30,
            new Vector2(0.3f, 0), new Vector2(0.7f, 1), Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero);

        TextMeshProUGUI livesText = CreateTMP(topBar.transform, "LivesText", "Vieti: 20", 30,
            new Vector2(0.7f, 0), new Vector2(1, 1), new Color(1f, 0.35f, 0.35f), TextAlignmentOptions.Right, Vector2.zero, new Vector2(-30, 0));

        // 4. Buton Start Wave Now (+Xg) jos-dreapta
        Button startWaveBtn = CreateButton(hudRoot.transform, "StartWaveButton", "Start Wave (8s) +16g",
            new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-30, 30), new Vector2(320, 65),
            new Color(0.18f, 0.65f, 0.25f, 1f), out TextMeshProUGUI startWaveBtnText);

        // 5. Banner Anotimp Nou (centru-sus)
        GameObject bannerPanel = CreatePanel(hudRoot.transform, "SeasonBannerPanel", new Vector2(0.5f, 1), new Vector2(0.5f, 1),
            new Vector2(0.5f, 1), new Vector2(0, -100), new Vector2(650, 80), new Color(0.12f, 0.12f, 0.16f, 0.9f));

        TextMeshProUGUI bannerText = CreateTMP(bannerPanel.transform, "SeasonBannerText", "Anotimp nou: VARA!", 34,
            Vector2.zero, Vector2.one, new Color(1f, 0.85f, 0.25f), TextAlignmentOptions.Center, Vector2.zero, Vector2.zero);
        bannerPanel.SetActive(false);

        // 6. Panou Game Over
        GameObject gameOverPanel = CreatePanel(hudRoot.transform, "GameOverPanel", Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.85f));

        CreateTMP(gameOverPanel.transform, "GameOverTitle", "GAME OVER\nCastelul a fost cucerit!", 54,
            new Vector2(0.1f, 0.52f), new Vector2(0.9f, 0.8f), new Color(1f, 0.3f, 0.3f), TextAlignmentOptions.Center, Vector2.zero, Vector2.zero);

        Button retryBtn = CreateButton(gameOverPanel.transform, "RetryButton", "Joaca din nou",
            new Vector2(0.5f, 0.38f), new Vector2(0.5f, 0.38f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(280, 70),
            new Color(0.85f, 0.25f, 0.25f, 1f), out _);
        gameOverPanel.SetActive(false);

        // 7. Panou Victorie
        GameObject victoryPanel = CreatePanel(hudRoot.transform, "VictoryPanel", Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.85f));

        CreateTMP(victoryPanel.transform, "VictoryTitle", "VICTORIE!\nAi aparat toate anotimpurile!", 54,
            new Vector2(0.1f, 0.52f), new Vector2(0.9f, 0.8f), new Color(0.35f, 1f, 0.45f), TextAlignmentOptions.Center, Vector2.zero, Vector2.zero);

        Button victoryRetryBtn = CreateButton(victoryPanel.transform, "VictoryRestartButton", "Joaca din nou",
            new Vector2(0.5f, 0.38f), new Vector2(0.5f, 0.38f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(280, 70),
            new Color(0.2f, 0.7f, 0.3f, 1f), out _);
        victoryPanel.SetActive(false);

        // 8. Leaga automat totul la GameHUD
        GameHUD hud = Object.FindFirstObjectByType<GameHUD>();
        if (hud != null)
        {
            Undo.RecordObject(hud, "Assign HUD References");
            hud.goldText = goldText;
            hud.livesText = livesText;
            hud.seasonWaveText = seasonWaveText;
            hud.startWaveButton = startWaveBtn;
            hud.startWaveButtonText = startWaveBtnText;
            hud.seasonBannerPanel = bannerPanel;
            hud.seasonBannerText = bannerText;
            hud.gameOverPanel = gameOverPanel;
            hud.retryButton = retryBtn;
            hud.victoryPanel = victoryPanel;
            hud.victoryRestartButton = victoryRetryBtn;
            EditorUtility.SetDirty(hud);
        }

        // Leaga si GameOverPanel la GameHealthManager
        GameHealthManager healthMgr = Object.FindFirstObjectByType<GameHealthManager>();
        if (healthMgr != null)
        {
            Undo.RecordObject(healthMgr, "Assign GameOver Panel");
            healthMgr.gameOverPanel = gameOverPanel;
            EditorUtility.SetDirty(healthMgr);
        }

        Selection.activeGameObject = hudRoot;
        Debug.Log("Game HUD creat si legat automat cu succes!");
    }

    private static GameObject CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta, Color bgColor)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = sizeDelta;
        panel.GetComponent<Image>().color = bgColor;
        return panel;
    }

    private static TextMeshProUGUI CreateTMP(Transform parent, string name, string content, float fontSize,
        Vector2 anchorMin, Vector2 anchorMax, Color color, TextAlignmentOptions align, Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject txtObj = new GameObject(name, typeof(RectTransform));
        txtObj.transform.SetParent(parent, false);
        RectTransform rect = txtObj.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;

        TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
        tmp.alignment = align;
        return tmp;
    }

    private static Button CreateButton(Transform parent, string name, string label, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta, Color btnColor, out TextMeshProUGUI labelTMP)
    {
        GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(parent, false);
        RectTransform rect = btnObj.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = sizeDelta;
        btnObj.GetComponent<Image>().color = btnColor;

        Button btn = btnObj.GetComponent<Button>();
        labelTMP = CreateTMP(btnObj.transform, "Text", label, 26, Vector2.zero, Vector2.one,
            Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero);
        return btn;
    }
}