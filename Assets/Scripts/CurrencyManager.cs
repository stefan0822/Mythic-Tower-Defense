using System;
using UnityEngine;

public class CurrencyManager : MonoBehaviour
{
    public static CurrencyManager Instance { get; private set; }

    [Header("Economie")]
    public int startingGold = 150;
    public int CurrentGold { get; private set; }

    public event Action<int> OnGoldChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        CurrentGold = startingGold;
    }

    private void Start()
    {
        OnGoldChanged?.Invoke(CurrentGold);
    }

    public void AddGold(int amount)
    {
        if (amount <= 0) return;
        CurrentGold += amount;
        OnGoldChanged?.Invoke(CurrentGold);
    }

    public bool CanAfford(int cost)
    {
        return CurrentGold >= cost;
    }

    public bool SpendGold(int cost)
    {
        if (!CanAfford(cost)) return false;
        CurrentGold -= cost;
        OnGoldChanged?.Invoke(CurrentGold);
        return true;
    }
}