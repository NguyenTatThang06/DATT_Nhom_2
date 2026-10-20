using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class QuestEvent : MonoBehaviour
{
    [SerializeField] private TMP_Text[] questObjectiveTexts;
    [SerializeField] private QuestData[] questData;

    private readonly List<QuestProgress> activeQuests = new List<QuestProgress>();
    private FishingPuddleSpawnArea spawnArea;

    private sealed class QuestProgress
    {
        public QuestData Data;
        public FishingPuddle.Rarity FishRarity;
        public int RequiredCount;
        public int CurrentCount;
    }

    private void Awake()
    {
        if (questObjectiveTexts == null || questObjectiveTexts.Length == 0)
        {
            Debug.LogError("Assign one quest objective text per QuestData on the QuestEvent component.", this);
            return;
        }

        spawnArea = FindFirstObjectByType<FishingPuddleSpawnArea>();

        if (questData == null || questData.Length == 0)
        {
            Debug.LogError("Assign at least one QuestData asset on the QuestEvent component.", this);
            return;
        }

        foreach (QuestData data in questData)
        {
            if (data == null)
            {
                Debug.LogError("QuestEvent has an unassigned QuestData entry.", this);
                continue;
            }

            if (data.ObjectiveType == QuestObjectiveType.CatchFish && spawnArea == null)
            {
                Debug.LogError("A fish quest requires a FishingPuddleSpawnArea in the scene.", this);
                continue;
            }

            activeQuests.Add(CreateQuestProgress(data));
        }

        if (questObjectiveTexts.Length < activeQuests.Count)
        {
            Debug.LogError(
                $"QuestEvent has {activeQuests.Count} active quests but only {questObjectiveTexts.Length} objective texts.",
                this);
        }

        ShowCurrentQuests();
    }

    public void RegisterSuccessfulCatch(FishingPuddle.Rarity rarity)
    {
        RegisterProgress(QuestObjectiveType.CatchFish, null, 1, rarity);
    }

    public void RegisterSuccessfulHarvest(string itemId, int amount = 1)
    {
        RegisterProgress(QuestObjectiveType.HarvestItem, itemId, amount, FishingPuddle.Rarity.Common);
    }

    public void RegisterSuccessfulRiceHarvest(int amount = 1)
    {
        RegisterSuccessfulHarvest("wheat", amount);
    }

    public void RegisterSuccessfulSale(string itemId, int amount = 1)
    {
        RegisterProgress(QuestObjectiveType.SellItem, itemId, amount, FishingPuddle.Rarity.Common);
    }

    private void RegisterProgress(
        QuestObjectiveType objectiveType,
        string itemId,
        int amount,
        FishingPuddle.Rarity rarity)
    {
        if (amount <= 0)
        {
            return;
        }

        bool progressChanged = false;
        foreach (QuestProgress quest in activeQuests)
        {
            if (quest.Data.ObjectiveType != objectiveType)
            {
                continue;
            }

            if (objectiveType == QuestObjectiveType.CatchFish && quest.FishRarity != rarity)
            {
                continue;
            }

            if (objectiveType != QuestObjectiveType.CatchFish &&
                (string.IsNullOrEmpty(itemId) || quest.Data.TargetItemId != itemId))
            {
                continue;
            }

            quest.CurrentCount = Mathf.Min(quest.CurrentCount + amount, quest.RequiredCount);
            progressChanged = true;

            if (quest.CurrentCount >= quest.RequiredCount)
            {
                RequestCoinReward(quest.Data.CoinReward);
                ResetQuest(quest);
            }
        }

        if (progressChanged)
        {
            ShowCurrentQuests();
        }
    }

    private QuestProgress CreateQuestProgress(QuestData data)
    {
        QuestProgress quest = new QuestProgress
        {
            Data = data
        };
        ResetQuest(quest);
        return quest;
    }

    private void ResetQuest(QuestProgress quest)
    {
        if (quest.Data.ObjectiveType == QuestObjectiveType.CatchFish)
        {
            quest.FishRarity = spawnArea.GetRandomRarity();
        }

        Vector2Int range = quest.Data.GetRequiredCountRange(quest.FishRarity);
        int minimum = Mathf.Max(1, Mathf.Min(range.x, range.y));
        int maximum = Mathf.Max(minimum, Mathf.Max(range.x, range.y));
        quest.RequiredCount = Random.Range(minimum, maximum + 1);
        quest.CurrentCount = 0;
    }

    private void RequestCoinReward(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        if (CoinManager.Instance == null)
        {
            Debug.LogError("Quest reward could not be added because no CoinManager exists in the scene.", this);
            return;
        }

        CoinManager.Instance.AddCoins(amount);
    }

    private void ShowCurrentQuests()
    {
        if (questObjectiveTexts == null)
        {
            return;
        }

        for (int i = 0; i < questObjectiveTexts.Length; i++)
        {
            TMP_Text objectiveText = questObjectiveTexts[i];
            if (objectiveText == null)
            {
                continue;
            }

            if (i >= activeQuests.Count)
            {
                objectiveText.gameObject.SetActive(false);
                continue;
            }

            QuestProgress quest = activeQuests[i];
            string objective = quest.Data.QuestName;
            if (quest.Data.ObjectiveType == QuestObjectiveType.CatchFish)
            {
                objective += $" ({GetRarityName(quest.FishRarity)})";
            }

            objectiveText.text = $"{objective}: {quest.CurrentCount}/{quest.RequiredCount}";
            objectiveText.gameObject.SetActive(true);
        }
    }

    private string GetRarityName(FishingPuddle.Rarity rarity)
    {
        switch (rarity)
        {
            case FishingPuddle.Rarity.Rare:
                return "Hiếm";
            case FishingPuddle.Rarity.Epic:
                return "Sử thi";
            case FishingPuddle.Rarity.Legend:
                return "Huyền thoại";
            default:
                return "Thường";
        }
    }
}
