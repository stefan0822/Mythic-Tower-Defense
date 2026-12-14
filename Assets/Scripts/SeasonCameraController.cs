using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public class SeasonCameraPreset
{
    public string seasonName = "Primavara";
    [Tooltip("Un GameObject gol pus in scena la pozitia si rotatia dorita a camerei pentru acest anotimp")]
    public Transform cameraAnchor;
    [Tooltip("Butonul din UI care muta camera aici")]
    public Button uiButton;
}

public class SeasonCameraController : MonoBehaviour
{
    [Header("Referinte")]
    public Transform targetCamera;
    public WaveSpawner waveSpawner;

    [Header("Pozitii fixe pe Anotimpuri (0=Primavara, 1=Vara, 2=Toamna, 3=Iarna)")]
    public List<SeasonCameraPreset> presets = new List<SeasonCameraPreset>();

    [Header("Setari Miscare & Deblocare")]
    public float transitionSpeed = 5f;
    [Tooltip("Daca este bifat, muta automat camera cand se deblocheaza un anotimp nou")]
    public bool autoFocusOnNewSeason = true;
    [Tooltip("Daca este bifat, butoanele pentru anotimpurile nedeblocate inca sunt dezactivate")]
    public bool lockFutureSeasons = true;
    [Tooltip("Permite schimbarea rapida si din tastele 1, 2, 3, 4")]
    public bool enableNumberHotkeys = true;

    private int activePresetIndex = 0;
    private int highestUnlockedIndex = 0;
    private bool isTransitioning = false;

    private void Start()
    {
        if (targetCamera == null && Camera.main != null)
        {
            targetCamera = Camera.main.transform;
        }
        if (waveSpawner == null)
        {
            waveSpawner = FindFirstObjectByType<WaveSpawner>();
        }

        for (int i = 0; i < presets.Count; i++)
        {
            int index = i;
            if (presets[i].uiButton != null)
            {
                presets[i].uiButton.onClick.RemoveAllListeners();
                presets[i].uiButton.onClick.AddListener(() => FocusSeason(index));
            }
        }

        if (waveSpawner != null)
        {
            waveSpawner.OnSeasonOpened += HandleSeasonOpened;
        }

        highestUnlockedIndex = 0;
        RefreshButtonsState();

        if (presets.Count > 0 && presets[0].cameraAnchor != null && targetCamera != null)
        {
            targetCamera.position = presets[0].cameraAnchor.position;
            targetCamera.rotation = presets[0].cameraAnchor.rotation;
        }
    }

    private void OnDestroy()
    {
        if (waveSpawner != null)
        {
            waveSpawner.OnSeasonOpened -= HandleSeasonOpened;
        }
    }

    private void Update()
    {
        if (enableNumberHotkeys)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) FocusSeason(0);
            if (Input.GetKeyDown(KeyCode.Alpha2)) FocusSeason(1);
            if (Input.GetKeyDown(KeyCode.Alpha3)) FocusSeason(2);
            if (Input.GetKeyDown(KeyCode.Alpha4)) FocusSeason(3);
        }

        if (isTransitioning && targetCamera != null && activePresetIndex < presets.Count)
        {
            Transform anchor = presets[activePresetIndex].cameraAnchor;
            if (anchor == null)
            {
                isTransitioning = false;
                return;
            }

            targetCamera.position = Vector3.Lerp(targetCamera.position, anchor.position, Time.unscaledDeltaTime * transitionSpeed);
            targetCamera.rotation = Quaternion.Slerp(targetCamera.rotation, anchor.rotation, Time.unscaledDeltaTime * transitionSpeed);

            if (Vector3.Distance(targetCamera.position, anchor.position) < 0.05f &&
                Quaternion.Angle(targetCamera.rotation, anchor.rotation) < 0.2f)
            {
                targetCamera.position = anchor.position;
                targetCamera.rotation = anchor.rotation;
                isTransitioning = false;
            }
        }
    }

    private void HandleSeasonOpened(string seasonName)
    {
        int foundIndex = presets.FindIndex(p =>
            string.Equals(p.seasonName.Trim(), seasonName.Trim(), System.StringComparison.OrdinalIgnoreCase));

        if (foundIndex >= 0)
        {
            if (foundIndex > highestUnlockedIndex)
            {
                highestUnlockedIndex = foundIndex;
            }
            RefreshButtonsState();

            if (autoFocusOnNewSeason)
            {
                FocusSeason(foundIndex);
            }
        }
    }

    public void FocusSeason(int index)
    {
        if (index < 0 || index >= presets.Count) return;
        if (lockFutureSeasons && index > highestUnlockedIndex) return;
        if (presets[index].cameraAnchor == null) return;

        activePresetIndex = index;
        isTransitioning = true;
    }

    private void RefreshButtonsState()
    {
        for (int i = 0; i < presets.Count; i++)
        {
            if (presets[i].uiButton == null) continue;
            bool unlocked = !lockFutureSeasons || i <= highestUnlockedIndex;
            presets[i].uiButton.interactable = unlocked;
        }
    }
}