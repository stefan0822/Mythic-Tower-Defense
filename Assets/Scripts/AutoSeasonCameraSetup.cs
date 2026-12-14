using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class AutoSeasonCameraSetup : EditorWindow
{
    [MenuItem("Tools/Build Season Camera UI")]
    public static void BuildSeasonCameraUI()
    {
        Camera mainCam = Camera.main;
        if (mainCam == null)
        {
            EditorUtility.DisplayDialog("Eroare", "Nu am gasit Main Camera in scena!", "OK");
            return;
        }

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("Eroare", "Nu am gasit Canvas in scena!", "OK");
            return;
        }

        // 1. Cream grupul CameraAnchors cu 4 ancore
        GameObject anchorsRoot = GameObject.Find("CameraAnchors");
        if (anchorsRoot == null)
        {
            anchorsRoot = new GameObject("CameraAnchors");
            anchorsRoot.transform.position = Vector3.zero;
        }

        string[] seasonNames = { "Primavara", "Vara", "Toamna", "Iarna" };
        Color[] buttonColors =
        {
            new Color(0.20f, 0.58f, 0.28f, 0.95f), // Primavara (verde)
            new Color(0.80f, 0.58f, 0.16f, 0.95f), // Vara (auriu)
            new Color(0.75f, 0.34f, 0.14f, 0.95f), // Toamna (portocaliu)
            new Color(0.22f, 0.52f, 0.78f, 0.95f)  // Iarna (albastru)
        };

        // 2. Cream bara de butoane jos-stanga in Canvas
        Transform oldBar = canvas.transform.Find("SeasonCameraBar");
        if (oldBar != null) DestroyImmediate(oldBar.gameObject);

        GameObject barObj = new GameObject("SeasonCameraBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        barObj.transform.SetParent(canvas.transform, false);

        RectTransform barRect = barObj.GetComponent<RectTransform>();
        barRect.anchorMin = new Vector2(0f, 0f);
        barRect.anchorMax = new Vector2(0f, 0f);
        barRect.pivot = new Vector2(0f, 0f);
        barRect.anchoredPosition = new Vector2(18f, 18f);
        barRect.sizeDelta = new Vector2(470f, 44f);

        HorizontalLayoutGroup layout = barObj.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 8f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;

        SeasonCameraController controller = mainCam.GetComponent<SeasonCameraController>();
        if (controller == null)
        {
            controller = mainCam.gameObject.AddComponent<SeasonCameraController>();
        }
        controller.targetCamera = mainCam.transform;
        controller.waveSpawner = FindFirstObjectByType<WaveSpawner>();
        controller.presets.Clear();

        for (int i = 0; i < seasonNames.Length; i++)
        {
            string sName = seasonNames[i];
            string anchorName = "Cam_" + sName;

            Transform existingAnchor = anchorsRoot.transform.Find(anchorName);
            GameObject anchorObj;
            if (existingAnchor != null)
            {
                anchorObj = existingAnchor.gameObject;
            }
            else
            {
                anchorObj = new GameObject(anchorName);
                anchorObj.transform.SetParent(anchorsRoot.transform, false);
                anchorObj.transform.position = mainCam.transform.position;
                anchorObj.transform.rotation = mainCam.transform.rotation;
            }

            GameObject btnObj = new GameObject("Btn_" + sName, typeof(RectTransform), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(barObj.transform, false);

            Image img = btnObj.GetComponent<Image>();
            img.color = buttonColors[i];

            Button btn = btnObj.GetComponent<Button>();

            GameObject txtObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtObj.transform.SetParent(btnObj.transform, false);

            RectTransform txtRect = txtObj.GetComponent<RectTransform>();
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.offsetMin = Vector2.zero;
            txtRect.offsetMax = Vector2.zero;

            TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
            tmp.text = $"{i + 1}. {sName}";
            tmp.fontSize = 15f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;

            controller.presets.Add(new SeasonCameraPreset
            {
                seasonName = sName,
                cameraAnchor = anchorObj.transform,
                uiButton = btn
            });
        }

        EditorUtility.SetDirty(controller);
        Debug.Log("Season Camera UI & CameraAnchors au fost create! Pozitioneaza Cam_Vara, Cam_Toamna, Cam_Iarna cu Ctrl+Shift+F.");
    }
}