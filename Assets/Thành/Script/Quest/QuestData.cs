using UnityEngine;

public enum QuestObjectiveType
{
    CatchFish,
    HarvestItem,
    SellItem
}

public enum QuestDifficulty
{
    Easy,
    Normal,
    Hard
}

[CreateAssetMenu(fileName = "QuestData", menuName = "MelodyFarm/Quest Data")]
public class QuestData : ScriptableObject
{
    [SerializeField] private string questName = "Quest";
    [SerializeField, TextArea] private string description;
    [SerializeField] private Sprite icon;
    [SerializeField] private QuestObjectiveType objectiveType;
    [SerializeField] private QuestDifficulty difficulty = QuestDifficulty.Easy;
    [SerializeField] private string targetItemId;
    [SerializeField, Min(1)] private int minimumCount = 1;
    [SerializeField, Min(1)] private int maximumCount = 1;
    [SerializeField] private Vector2Int coinRewardRange = new Vector2Int(10, 30);
    [SerializeField] private Vector2Int gemRewardRange = new Vector2Int(1, 2);
    [SerializeField] private Vector2Int experienceRewardRange = new Vector2Int(100, 300);

    [Header("Fish count by rarity")]
    [SerializeField] private Vector2Int commonFishCountRange = new Vector2Int(2, 4);
    [SerializeField] private Vector2Int rareFishCountRange = new Vector2Int(2, 3);
    [SerializeField] private Vector2Int epicFishCountRange = new Vector2Int(1, 2);
    [SerializeField] private Vector2Int legendFishCountRange = new Vector2Int(1, 1);

    public string QuestName => questName;
    public string Description => description;
    public Sprite Icon => icon;
    public QuestObjectiveType ObjectiveType => objectiveType;
    public QuestDifficulty Difficulty => difficulty;
    public string TargetItemId => targetItemId;
    public Vector2Int CoinRewardRange => coinRewardRange;
    public Vector2Int GemRewardRange => gemRewardRange;
    public Vector2Int ExperienceRewardRange => experienceRewardRange;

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
