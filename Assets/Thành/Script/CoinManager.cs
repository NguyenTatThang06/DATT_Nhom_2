using System;
using TMPro;
using UnityEngine;

public class CoinManager : MonoBehaviour
{
    [SerializeField, Min(0)] private int startingBalance;
    [SerializeField] private TMP_Text balanceText;

    private static int balance;
    private static bool hasInitializedBalance;

    public static CoinManager Instance { get; private set; }
    public int Balance => balance;

    public event Action<int> BalanceChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        balance = 0;
        hasInitializedBalance = false;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("Only one CoinManager may be active at a time.", this);
            enabled = false;
            return;
        }

        Instance = this;

        if (!hasInitializedBalance)
        {
            balance = Mathf.Max(0, startingBalance);
            hasInitializedBalance = true;
        }

        UpdateBalanceText();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void AddCoins(int amount)
    {
        if (amount <= 0)
        {
            Debug.LogWarning("Coin amount to add must be greater than zero.", this);
            return;
        }

        balance = (int)Math.Min((long)balance + amount, int.MaxValue);
        NotifyBalanceChanged();
    }

    public bool TrySpendCoins(int amount)
    {
        if (amount <= 0)
        {
            Debug.LogWarning("Coin amount to spend must be greater than zero.", this);
            return false;
        }

        if (balance < amount)
        {
            return false;
        }

        balance -= amount;
        NotifyBalanceChanged();
        return true;
    }

    private void NotifyBalanceChanged()
    {
        UpdateBalanceText();
        BalanceChanged?.Invoke(balance);
    }

    private void UpdateBalanceText()
    {
        if (balanceText == null)
        {
            Debug.LogWarning("Assign the coin balance TMP text on the CoinManager component.", this);
            return;
        }

        balanceText.text = $"Coin: {balance}";
    }
}
