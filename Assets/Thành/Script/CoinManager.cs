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
    // [LEVEL SYSTEM - MODIFIED - 26/11/2026]
    // Giữ trường cũ cho prefab đã serialize; PlayerDataManager quyết định ngưỡng EXP.
#pragma warning disable CS0414
    [SerializeField, HideInInspector, Min(1)] private int experiencePerLevel = 1000;
#pragma warning restore CS0414

    private static int balance;
    private static int gemBalance;
    // [LEVEL SYSTEM - MODIFIED - 26/11/2026]
    // Trạng thái EXP thuộc PlayerDataManager; giữ lại API của Quest và HUD.
    private PlayerDataManager levelManager;
    private static bool hasInitializedBalance;

    public static CoinManager Instance { get; private set; }
    public int Balance => balance;
    public int GemBalance => gemBalance;
    // [LEVEL SYSTEM - MODIFIED - 26/11/2026]
    // Giữ API tổng EXP cũ, suy ra từ Level hiện tại thay vì lưu bộ đếm thứ hai.
    public int ExperienceBalance => levelManager != null && levelManager.IsLoaded
        ? (int)Math.Min((long)(levelManager.Level - 1) * levelManager.ExpToNextLevel + levelManager.EXP, int.MaxValue) : 0;

    public event Action<int> BalanceChanged;
    public event Action<int> GemBalanceChanged;
    public event Action<int> ExperienceBalanceChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        balance = 0;
        gemBalance = 0;
        // [LEVEL SYSTEM - MODIFIED - 26/11/2026]
        // EXP được khởi tạo và tải bởi PlayerDataManager.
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
            // [LEVEL SYSTEM - MODIFIED - 26/11/2026]
            // Không khởi tạo lại tiến độ Level khi tạo CoinManager.
            hasInitializedBalance = true;
        }

        UpdateBalanceDisplays();
    }

    // [LEVEL SYSTEM - ADDED - 26/11/2026]
    // Đồng bộ HUD theo event dữ liệu đã tải và EXP thay đổi.
    private void OnEnable()
    {
        if (Instance != this) return;
        PlayerDataManager.InstanceChanged += BindLevelData;
        BindLevelData();
    }

    private void OnDisable()
    {
        PlayerDataManager.InstanceChanged -= BindLevelData;
        if (levelManager != null) levelManager.OnPlayerDataChanged -= SyncLevelHud;
        levelManager = null;
    }

    private void BindLevelData()
    {
        if (levelManager != null) levelManager.OnPlayerDataChanged -= SyncLevelHud;
        levelManager = PlayerDataManager.Instance;
        if (levelManager != null) levelManager.OnPlayerDataChanged += SyncLevelHud;
        SyncLevelHud();
    }

    private void SyncLevelHud()
    {
        UpdateExperienceDisplay();
        ExperienceBalanceChanged?.Invoke(ExperienceBalance);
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

        // [LEVEL SYSTEM - MODIFIED - 26/11/2026]
        // Chuyển EXP đã cấu hình của Quest vào tiến độ được lưu PlayFab.
        PlayerDataManager.Instance?.AddExp(amount);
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

    // [LEVEL SYSTEM - MODIFIED - 26/11/2026]
    // Dùng cùng Level, ngưỡng 100 và trạng thái tải với Profile.
    private void UpdateExperienceDisplay()
    {
        bool ready = levelManager != null && levelManager.IsLoaded;
        if (experienceFill != null)
        {
            if (experienceFill.type != Image.Type.Filled)
            {
                experienceFill.type = Image.Type.Filled;
                experienceFill.fillMethod = Image.FillMethod.Horizontal;
                experienceFill.fillOrigin = 0;
            }
            experienceFill.fillAmount = ready ? levelManager.ExpProgress : 0f;
        }

        if (experienceText != null)
            experienceText.text = ready ? $"{levelManager.Level}  " : "--"; //EXP: {currentLevelExperience}/{requiredExperience}
    }
}
