using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CoinManager : MonoBehaviour
{
    [SerializeField, Min(0)] private int startingBalance;
    [SerializeField] private TMP_Text balanceText;
    [SerializeField] private TMP_Text gemBalanceText;
    [SerializeField] private Image experienceFill;
    [SerializeField] private TMP_Text experienceText;
    [SerializeField, Min(1)] private int experiencePerLevel = 1000;

    private static int balance;
    private static int gemBalance;
    private static int experienceBalance;
    private static bool hasInitializedBalance;

    public static CoinManager Instance { get; private set; }
    public int Balance => balance;
    public int GemBalance => gemBalance;
    public int ExperienceBalance => experienceBalance;

    public event Action<int> BalanceChanged;
    public event Action<int> GemBalanceChanged;
    public event Action<int> ExperienceBalanceChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        balance = 0;
        gemBalance = 0;
        experienceBalance = 0;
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
            gemBalance = 0;
            experienceBalance = 0;
            hasInitializedBalance = true;
        }

        UpdateBalanceDisplays();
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
        UpdateBalanceDisplays();
        BalanceChanged?.Invoke(balance);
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
        UpdateBalanceDisplays();
        BalanceChanged?.Invoke(balance);
        return true;
    }

    public void AddGems(int amount)
    {
        if (amount <= 0)
        {
            Debug.LogWarning("Gem amount to add must be greater than zero.", this);
            return;
        }

        gemBalance = (int)Math.Min((long)gemBalance + amount, int.MaxValue);
        UpdateGemBalanceText();
        GemBalanceChanged?.Invoke(gemBalance);
    }

    public void SetCurrencyBalances(int coinAmount, int gemAmount)
    {
        balance = Mathf.Max(0, coinAmount);
        gemBalance = Mathf.Max(0, gemAmount);
        UpdateBalanceText();
        UpdateGemBalanceText();
        BalanceChanged?.Invoke(balance);
        GemBalanceChanged?.Invoke(gemBalance);
    }

    public bool TrySpendGems(int amount)
    {
        if (amount <= 0)
        {
            Debug.LogWarning("Gem amount to spend must be greater than zero.", this);
            return false;
        }

        if (gemBalance < amount)
        {
            return false;
        }

        gemBalance -= amount;
        UpdateGemBalanceText();
        GemBalanceChanged?.Invoke(gemBalance);
        return true;
    }

    public void AddExperience(int amount)
    {
        if (amount <= 0)
        {
            Debug.LogWarning("Experience amount to add must be greater than zero.", this);
            return;
        }

        experienceBalance = (int)Math.Min((long)experienceBalance + amount, int.MaxValue);
        UpdateExperienceDisplay();
        ExperienceBalanceChanged?.Invoke(experienceBalance);
    }

    private void UpdateBalanceDisplays()
    {
        UpdateBalanceText();
        UpdateGemBalanceText();
        UpdateExperienceDisplay();
    }

    private void UpdateBalanceText()
    {
        if (balanceText == null)
        {
            Debug.LogWarning("Assign the coin balance TMP text on the CoinManager component.", this);
            return;
        }

        balanceText.text = $"{balance}";
    }

    private void UpdateGemBalanceText()
    {
        if (gemBalanceText == null)
        {
            Debug.LogWarning("Assign the gem balance TMP text on the CoinManager component.", this);
            return;
        }

        gemBalanceText.text = $"{gemBalance}";
    }

    private void UpdateExperienceDisplay()
    {
        int requiredExperience = Mathf.Max(1, experiencePerLevel);
        int currentLevelExperience = experienceBalance % requiredExperience;
        int level = (int)Math.Min((long)experienceBalance / requiredExperience + 1, int.MaxValue);

        if (experienceFill != null)
        {
            RectTransform fillRect = experienceFill.rectTransform;
            RectTransform backgroundRect = fillRect.parent as RectTransform;
            if (backgroundRect == null)
            {
                Debug.LogError("The experience fill Image must be a child of its background RectTransform.", this);
            }
            else
            {
                fillRect.anchorMin = new Vector2(0f, 0f);
                fillRect.anchorMax = new Vector2(0f, 1f);
                fillRect.pivot = new Vector2(0f, 0.5f);
                fillRect.anchoredPosition = Vector2.zero;
                fillRect.sizeDelta = new Vector2(
                    backgroundRect.rect.width * currentLevelExperience / requiredExperience,
                    0f);
            }
        }
        else
        {
            Debug.LogWarning("Assign the experience fill Image on the CoinManager component.", this);
        }

        if (experienceText == null)
        {
            Debug.LogWarning("Assign the experience TMP text on the CoinManager component.", this);
            return;
        }

        experienceText.text = $"{level}  "; //EXP: {currentLevelExperience}/{requiredExperience}
    }
}
