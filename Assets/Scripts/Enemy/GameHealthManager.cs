using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameHealthManager : MonoBehaviour
{
    public static GameHealthManager Instance { get; private set; }

    [Header("Vietile Castelului")]
    public int startingLives = 20;
    public int CurrentLives { get; private set; }
    public bool IsGameOver { get; private set; }

    [Header("Optional: Panou Game Over din Canvas")]
    public GameObject gameOverPanel;

    public event Action<int> OnLivesChanged;
    public event Action OnGameOver;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        CurrentLives = startingLives;
        IsGameOver = false;
        Time.timeScale = 1f;
    }

    private void Start()
    {
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }
        OnLivesChanged?.Invoke(CurrentLives);
    }

    public void LoseLives(int amount = 1)
    {
        if (IsGameOver || amount <= 0) return;

        CurrentLives = Mathf.Max(0, CurrentLives - amount);
        OnLivesChanged?.Invoke(CurrentLives);
        Debug.Log($"Un inamic a intrat in castel! Vieti ramase: {CurrentLives}");

        if (CurrentLives <= 0)
        {
            TriggerGameOver();
        }
    }

    private void TriggerGameOver()
    {
        IsGameOver = true;
        Debug.Log("GAME OVER! Castelul a fost cucerit!");

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }

        OnGameOver?.Invoke();
        Time.timeScale = 0f; // ingheata jocul la Game Over
    }

    // Apelat de butonul "Retry / Joaca din nou" din panoul Game Over
    public void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}