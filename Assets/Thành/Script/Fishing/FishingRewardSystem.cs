using UnityEngine;

public class FishingRewardSystem : MonoBehaviour
{
    private FishingMinigameUI minigameUI;
    private Sprite rewardItemIcon;
    private Sprite rareRewardItemIcon;
    private Sprite epicRewardItemIcon;
    private Sprite legendRewardItemIcon;
    private Vector2 fillDurationRange;
    private Vector2 nextTargetDelayRange;
    private Vector2Int requiredAttemptsRange;
    private float rareScoreThreshold;
    private float epicScoreThreshold;
    private float legendScoreThreshold;
    private float revealDuration;
    private float revealElapsed;

    public void Initialize(
        FishingMinigameUI ui,
        Sprite itemIcon,
        Sprite rareItemIcon,
        Sprite epicItemIcon,
        Sprite legendItemIcon,
        Vector2 targetDurationRange,
        Vector2 spawnDelayRange,
        Vector2Int attemptRange,
        float rareThreshold,
        float epicThreshold,
        float legendThreshold,
        float rewardDuration)
    {
        minigameUI = ui;
        rewardItemIcon = itemIcon;
        rareRewardItemIcon = rareItemIcon;
        epicRewardItemIcon = epicItemIcon;
        legendRewardItemIcon = legendItemIcon;
        fillDurationRange = targetDurationRange;
        nextTargetDelayRange = spawnDelayRange;
        requiredAttemptsRange = attemptRange;
        rareScoreThreshold = rareThreshold;
        epicScoreThreshold = epicThreshold;
        legendScoreThreshold = legendThreshold;
        revealDuration = rewardDuration;
    }

    public void ShowReward(
        int attempts,
        int goodCount,
        int perfectCount,
        int targetCount,
        float totalTargetDuration,
        float totalSpawnDelay,
        int requiredAttempts,
        string guaranteedRarity = null)
    {
        float qualityScore = attempts == 0
            ? 0f
            : (goodCount * 0.55f + perfectCount) / attempts;
        float averageTargetDuration = targetCount == 0 ? 0f : totalTargetDuration / targetCount;
        float averageSpawnDelay = targetCount == 0 ? 0f : totalSpawnDelay / targetCount;
        float targetSpeedScore = InverseRangeScore(averageTargetDuration, fillDurationRange);
        float spawnSpeedScore = InverseRangeScore(averageSpawnDelay, nextTargetDelayRange);
        float speedScore = targetSpeedScore * 0.7f + spawnSpeedScore * 0.3f;
        int minAttempts = Mathf.Max(1, Mathf.Min(requiredAttemptsRange.x, requiredAttemptsRange.y));
        int maxAttempts = Mathf.Max(minAttempts, Mathf.Max(requiredAttemptsRange.x, requiredAttemptsRange.y));
        float effortScore = Mathf.InverseLerp(minAttempts, maxAttempts, requiredAttempts);
        float finalScore = (qualityScore * 0.5f + speedScore * 0.3f + effortScore * 0.2f) * 100f;

        string rarity = finalScore >= legendScoreThreshold
            ? "LEGEND"
            : finalScore >= epicScoreThreshold
                ? "EPIC"
                : finalScore >= rareScoreThreshold
                    ? "RARE"
                    : "COMMON";
        if (!string.IsNullOrEmpty(guaranteedRarity))
        {
            rarity = guaranteedRarity;
        }

        minigameUI.ShowReward("BẠN ĐÃ CÂU ĐƯỢC!", GetRewardItemIcon(rarity), rarity, GetRarityColor(rarity));
        revealElapsed = 0f;
    }

    private Sprite GetRewardItemIcon(string rarity)
    {
        Sprite rarityIcon;
        switch (rarity)
        {
            case "RARE":
                rarityIcon = rareRewardItemIcon;
                break;
            case "EPIC":
                rarityIcon = epicRewardItemIcon;
                break;
            case "LEGEND":
                rarityIcon = legendRewardItemIcon;
                break;
            default:
                rarityIcon = rewardItemIcon;
                break;
        }

        return rarityIcon != null ? rarityIcon : rewardItemIcon;
    }

    public void UpdateReveal(float deltaTime)
    {
        revealElapsed += deltaTime;
        minigameUI.UpdateRewardReveal(revealElapsed, revealDuration);
    }

    public void HideReward()
    {
        minigameUI.HideReward();
    }

    private float InverseRangeScore(float value, Vector2 range)
    {
        float minimum = Mathf.Min(range.x, range.y);
        float maximum = Mathf.Max(range.x, range.y);
        if (maximum - minimum < 0.001f)
        {
            return 0.5f;
        }

        return 1f - Mathf.InverseLerp(minimum, maximum, value);
    }

    private Color GetRarityColor(string rarity)
    {
        switch (rarity)
        {
            case "RARE":
                return new Color(0.3f, 0.75f, 1f);
            case "EPIC":
                return new Color(0.8f, 0.4f, 1f);
            case "LEGEND":
                return new Color(1f, 0.72f, 0.15f);
            default:
                return new Color(0.9f, 0.92f, 0.98f);
        }
    }
}
