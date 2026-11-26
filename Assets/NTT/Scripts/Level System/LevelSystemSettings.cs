using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public enum LevelExpActivity
{
    CropHarvest,
    AnimalProduct,
    Minigame6Win
}

public enum LevelRewardType
{
    InventoryItem,
    Apple,
    Coin,
    Gem
}

[Serializable]
public sealed class LevelRewardEntry
{
    [Min(2)] public int level = 2;
    public LevelRewardType type;
    [Min(1)] public int amount = 1;
    public ItemData item;
}

[Serializable]
public struct LevelRequirement
{
    [SerializeField, Min(1)] private int requiredLevel;

    public LevelRequirement(int requiredLevel) => this.requiredLevel = requiredLevel;
    public bool IsMet => PlayerDataManager.Instance?.HasRequiredLevel(requiredLevel) == true;
}

[CreateAssetMenu(menuName = "Melody Farm/Level System Settings")]
public sealed class LevelSystemSettings : ScriptableObject
{
    [Serializable]
    private struct MinigameXP
    {
        public string id;
        [Min(0)] public int winExp;
    }

    [Header("Trial EXP values — pending balance approval")]
    [SerializeField] private bool useTrialExp;
    [SerializeField, Min(0)] private int cropHarvestExp;
    [SerializeField, Min(0)] private int animalProductExp;
    [SerializeField] private MinigameXP[] minigames = Array.Empty<MinigameXP>();

    [Header("Level rewards — draft only")]
    [Tooltip("No rewards are granted until there is durable, idempotent inventory and currency delivery.")]
    [SerializeField] private LevelRewardEntry[] rewardDraft = Array.Empty<LevelRewardEntry>();

    [Header("Level-up popup")]
    [Tooltip("Scene asset paths where displaying the popup is safe.")]
    [SerializeField] private string[] safeScenes = Array.Empty<string>();
    [SerializeField] private TMP_FontAsset popupFont;
    [SerializeField] private Sprite popupPanel;
    [SerializeField] private Sprite continueButton;

    public static LevelSystemSettings Current => Resources.Load<LevelSystemSettings>("LevelSystemTrial");
    public IReadOnlyList<LevelRewardEntry> RewardDraft => rewardDraft;
    public TMP_FontAsset PopupFont => popupFont;
    public Sprite PopupPanel => popupPanel;
    public Sprite ContinueButton => continueButton;

    public bool AllowsPopup(string scenePath) => Array.IndexOf(safeScenes, scenePath) >= 0;

    public static void Award(LevelExpActivity activity)
    {
        var config = Current;
        if (config == null || !config.useTrialExp) return;
        int amount = activity switch
        {
            LevelExpActivity.CropHarvest => config.cropHarvestExp,
            LevelExpActivity.AnimalProduct => config.animalProductExp,
            LevelExpActivity.Minigame6Win => config.GetWinExp("Minigame6"),
            _ => 0
        };
        AwardConfiguredExp(amount);
    }

    // [LEVEL SYSTEM - BUG FIX - 26/11/2026]
    // Tra giá trị đã cấu hình để giữ EXP thắng trong lúc Level chưa tải.
    internal static int Minigame6WinExp
    {
        get
        {
            var config = Current;
            return config != null && config.useTrialExp ? config.GetWinExp("Minigame6") : 0;
        }
    }

    public static void AwardMinigameWin(string id)
    {
        var config = Current;
        if (config != null && config.useTrialExp) AwardConfiguredExp(config.GetWinExp(id));
    }

    private int GetWinExp(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return 0;
        foreach (var minigame in minigames)
        {
            if (string.Equals(minigame.id, id, StringComparison.Ordinal)) return minigame.winExp;
        }
        return 0;
    }

    private static void AwardConfiguredExp(int amount)
    {
        var manager = PlayerDataManager.Instance;
        if (amount > 0 && manager != null && manager.IsLoaded) manager.AddExp(amount);
    }
}
