using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameHUD : MonoBehaviour
{
    [Header("Referinte Manageri (se gasesc automat daca raman goale)")]
    public WaveSpawner waveSpawner;
    public CurrencyManager currencyManager;
    public GameHealthManager healthManager;

    [Header("HUD Sus - Resurse & Progres")]
    public TextMeshProUGUI goldText;
    public TextMeshProUGUI livesText;
    public TextMeshProUGUI seasonWaveText;

    [Header("Buton Start Wave Now (Early Bonus)")]
    public Button startWaveButton;
    public TextMeshProUGUI startWaveButtonText;

    [Header("Banner Anotimp Nou (Optional)")]
    public GameObject seasonBannerPanel;
    public TextMeshProUGUI seasonBannerText;
    public float bannerDuration = 3f;

    [Header("Panouri Final (Game Over & Victorie)")]
    public GameObject gameOverPanel;
    public Button retryButton;

    public GameObject victoryPanel;
    public Button victoryRestartButton;

    private float bannerTimer = 0f;

    private void Start()
    {
        if (waveSpawner == null) waveSpawner = FindFirstObjectByType<WaveSpawner>();
        if (currencyManager == null) currencyManager = CurrencyManager.Instance;
        if (healthManager == null) healthManager = GameHealthManager.Instance;

        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (seasonBannerPanel != null) seasonBannerPanel.SetActive(false);

        if (currencyManager != null)
        {
            currencyManager.OnGoldChanged += UpdateGoldUI;
            UpdateGoldUI(currencyManager.CurrentGold);
        }

        if (healthManager != null)
        {
            healthManager.OnLivesChanged += UpdateLivesUI;
            healthManager.OnGameOver += ShowGameOver;
            UpdateLivesUI(healthManager.CurrentLives);
        }

        if (waveSpawner != null)
        {
            waveSpawner.OnWaveStarted += HandleWaveStarted;
            waveSpawner.OnSeasonOpened += HandleSeasonOpened;
            waveSpawner.OnAllSeasonsCompleted += ShowVictory;
        }

        if (startWaveButton != null && waveSpawner != null)
        {
            startWaveButton.onClick.RemoveAllListeners();
            startWaveButton.onClick.AddListener(waveSpawner.StartNextWaveFromButton);
        }

        if (retryButton != null && healthManager != null)
        {
            retryButton.onClick.RemoveAllListeners();
            retryButton.onClick.AddListener(healthManager.RestartLevel);
        }

        if (victoryRestartButton != null && healthManager != null)
        {
            victoryRestartButton.onClick.RemoveAllListeners();
            victoryRestartButton.onClick.AddListener(healthManager.RestartLevel);
        }

        UpdateSeasonWaveText();
    }

    private void OnDestroy()
    {
        if (currencyManager != null) currencyManager.OnGoldChanged -= UpdateGoldUI;
        if (healthManager != null)
        {
            healthManager.OnLivesChanged -= UpdateLivesUI;
            healthManager.OnGameOver -= ShowGameOver;
        }
        if (waveSpawner != null)
        {
            waveSpawner.OnWaveStarted -= HandleWaveStarted;
            waveSpawner.OnSeasonOpened -= HandleSeasonOpened;
            waveSpawner.OnAllSeasonsCompleted -= ShowVictory;
        }
    }

    private void Update()
    {
        if (waveSpawner != null && startWaveButton != null)
        {
            bool waiting = waveSpawner.IsWaitingForNextWave;
            startWaveButton.gameObject.SetActive(waiting);

            if (waiting && startWaveButtonText != null)
            {
                int secs = Mathf.CeilToInt(waveSpawner.RemainingCountdown);
                int bonus = waveSpawner.CurrentEarlyStartBonus;
                startWaveButtonText.text = $"Start Wave ({secs}s) +{bonus}g";
            }
        }

        if (bannerTimer > 0f)
        {
            bannerTimer -= Time.deltaTime;
            if (bannerTimer <= 0f && seasonBannerPanel != null)
            {
                seasonBannerPanel.SetActive(false);
            }
        }
    }

    private void UpdateGoldUI(int gold)
    {
        if (goldText != null)
        {
            goldText.text = gold.ToString();
        }
    }

    private void UpdateLivesUI(int lives)
    {
        if (livesText != null)
        {
            livesText.text = $"Vieti: {lives}";
        }
    }

    private void HandleWaveStarted(int waveNum, int totalWaves)
    {
        UpdateSeasonWaveText();
    }

    private void HandleSeasonOpened(string seasonName)
    {
        UpdateSeasonWaveText();

        if (seasonBannerPanel != null && seasonBannerText != null)
        {
            seasonBannerText.text = $"Anotimp nou: {seasonName.ToUpper()}!";
            seasonBannerPanel.SetActive(true);
            bannerTimer = bannerDuration;
        }
    }

    private void UpdateSeasonWaveText()
    {
        if (seasonWaveText == null || waveSpawner == null) return;

        int waveDisplay = Mathf.Max(1, waveSpawner.CurrentWave);
        seasonWaveText.text = $"{waveSpawner.CurrentSeasonName} — Wave {waveDisplay}/{waveSpawner.TotalWavesInCurrentSeason}";
    }

    private void ShowGameOver()
    {
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }
    }

    private void ShowVictory()
    {
        if (victoryPanel != null)
        {
            victoryPanel.SetActive(true);
        }
    }
}