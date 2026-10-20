using UnityEngine;

public enum QuestObjectiveType
{
    CatchFish,
    HarvestItem,
    SellItem
}

[CreateAssetMenu(fileName = "QuestData", menuName = "MelodyFarm/Quest Data")]
public class QuestData : ScriptableObject
{
    [SerializeField] private string questName = "Quest";
    [SerializeField] private QuestObjectiveType objectiveType;
    [SerializeField] private string targetItemId;
    [SerializeField, Min(1)] private int minimumCount = 1;
    [SerializeField, Min(1)] private int maximumCount = 1;
    [SerializeField, Min(0)] private int coinReward;

    [Header("Fish count by rarity")]
    [SerializeField] private Vector2Int commonFishCountRange = new Vector2Int(2, 4);
    [SerializeField] private Vector2Int rareFishCountRange = new Vector2Int(2, 3);
    [SerializeField] private Vector2Int epicFishCountRange = new Vector2Int(1, 2);
    [SerializeField] private Vector2Int legendFishCountRange = new Vector2Int(1, 1);

    public string QuestName => questName;
    public QuestObjectiveType ObjectiveType => objectiveType;
    public string TargetItemId => targetItemId;
    public int CoinReward => coinReward;

    public Vector2Int GetRequiredCountRange(FishingPuddle.Rarity rarity)
    {
        if (objectiveType != QuestObjectiveType.CatchFish)
        {
            return new Vector2Int(minimumCount, maximumCount);
        }

        switch (rarity)
        {
            case FishingPuddle.Rarity.Rare:
                return rareFishCountRange;
            case FishingPuddle.Rarity.Epic:
                return epicFishCountRange;
            case FishingPuddle.Rarity.Legend:
                return legendFishCountRange;
            default:
                return commonFishCountRange;
        }
    }
}
