using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

[System.Serializable]
public struct QuestRewardLayout
{
    public Vector2 iconSize;
    public Vector2 iconOffset;
    public Vector2 amountSize;
    public Vector2 amountOffset;
}

[System.Serializable]
public class QuestRewardSlot
{
    [Tooltip("Icon Image for this reward type.")]
    public Image icon;

    [Tooltip("TMP text that displays this reward amount.")]
    public TMP_Text amountText;
}

[System.Serializable]
public class QuestRewardRow
{
    public QuestRewardSlot coin;
    public QuestRewardSlot gem;
    public QuestRewardSlot experience;
}

public class QuestEvent : MonoBehaviour
{
    [SerializeField] private TMP_Text[] questObjectiveTexts;
    [SerializeField] private QuestData[] questData;
    [SerializeField] private Button[] questDeleteButtons;
    [Tooltip("Add one row per quest. Assign the Coin, Gem, and Experience icon and amount text in each row.")]
    [SerializeField] private QuestRewardRow[] questRewardSlots;
    [Header("Fallback layout used when no complete reward slot rows are assigned")]
    [SerializeField] private Sprite[] rewardIcons;
    [SerializeField] private float rewardStartX = 198f;
    [SerializeField] private float rewardSpacing = 43f;
    [SerializeField] private QuestRewardLayout[] rewardLayouts =
    {
        new QuestRewardLayout
        {
            iconSize = new Vector2(18f, 18f),
            iconOffset = new Vector2(-11f, 0f),
            amountSize = new Vector2(34f, 24f),
            amountOffset = new Vector2(13f, 0f)
        },
        new QuestRewardLayout
        {
            iconSize = new Vector2(18f, 18f),
            iconOffset = new Vector2(-11f, 0f),
            amountSize = new Vector2(34f, 24f),
            amountOffset = new Vector2(13f, 0f)
        },
        new QuestRewardLayout
        {
            iconSize = new Vector2(18f, 18f),
            iconOffset = new Vector2(-11f, 0f),
            amountSize = new Vector2(34f, 24f),
            amountOffset = new Vector2(13f, 0f)
        }
    };

    private readonly List<QuestProgress> activeQuests = new List<QuestProgress>();
    private QuestRewardDisplay[] rewardDisplays;
    private UnityAction[] deleteButtonHandlers;
    private FishingPuddleSpawnArea spawnArea;

    private sealed class QuestProgress
    {
        public QuestData Data;
        public FishingPuddle.Rarity FishRarity;
        public int RequiredCount;
        public int CurrentCount;
        public int CoinReward;
        public int GemReward;
        public int ExperienceReward;
    }

    private sealed class QuestRewardDisplay
    {
        public TMP_Text[] AmountTexts;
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

        CreateRewardDisplays();
        RegisterDeleteButtonHandlers();
        ShowCurrentQuests();
    }

    private void RegisterDeleteButtonHandlers()
    {
        if (questDeleteButtons == null || questDeleteButtons.Length == 0)
        {
            return;
        }

        deleteButtonHandlers = new UnityAction[questDeleteButtons.Length];
        for (int i = 0; i < questDeleteButtons.Length; i++)
        {
            Button deleteButton = questDeleteButtons[i];
            if (deleteButton == null)
            {
                Debug.LogWarning($"Quest delete button at index {i} is not assigned.", this);
                continue;
            }

            if (i >= activeQuests.Count)
            {
                Debug.LogWarning(
                    $"Quest delete button at index {i} has no matching active quest.",
                    this);
                continue;
            }

            int questIndex = i;
            deleteButtonHandlers[i] = () => ReplaceQuest(questIndex);
            deleteButton.onClick.AddListener(deleteButtonHandlers[i]);
        }
    }

    private void ReplaceQuest(int questIndex)
    {
        if (questIndex < 0 || questIndex >= activeQuests.Count)
        {
            Debug.LogError($"Cannot replace quest at invalid index {questIndex}.", this);
            return;
        }

        QuestData replacementData = GetReplacementQuestData(questIndex);
        if (replacementData == null)
        {
            return;
        }

        activeQuests[questIndex] = CreateQuestProgress(replacementData);
        ShowCurrentQuests();
    }

    private QuestData GetReplacementQuestData(int questIndex)
    {
        List<QuestData> availableQuests = new List<QuestData>();
        QuestObjectiveType currentObjectiveType = activeQuests[questIndex].Data.ObjectiveType;
        foreach (QuestData data in questData)
        {
            if (data == null || data.ObjectiveType == currentObjectiveType ||
                (data.ObjectiveType == QuestObjectiveType.CatchFish && spawnArea == null))
            {
                continue;
            }

            availableQuests.Add(data);
        }

        if (availableQuests.Count == 0)
        {
            Debug.LogWarning(
                $"No quest with a different objective type is available to replace quest {questIndex + 1}. " +
                "Add QuestData assets of other objective types to the QuestEvent component.",
                this);
            return null;
        }

        return availableQuests[Random.Range(0, availableQuests.Count)];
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
                RequestReward(quest);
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
        quest.CoinReward = RollReward(quest.Data.CoinRewardRange);
        quest.GemReward = RollReward(quest.Data.GemRewardRange);
        quest.ExperienceReward = RollReward(quest.Data.ExperienceRewardRange);
    }

    private static int RollReward(Vector2Int range)
    {
        int minimum = Mathf.Max(0, Mathf.Min(range.x, range.y));
        int maximum = Mathf.Max(minimum, Mathf.Max(range.x, range.y));
        return Random.Range(minimum, maximum + 1);
    }

    private void RequestReward(QuestProgress quest)
    {
        if (CoinManager.Instance == null)
        {
            Debug.LogError("Quest reward could not be added because no CoinManager exists in the scene.", this);
            return;
        }

        CoinManager.Instance.AddCoins(quest.CoinReward);
        CoinManager.Instance.AddGems(quest.GemReward);
        CoinManager.Instance.AddExperience(quest.ExperienceReward);
    }

    private void CreateRewardDisplays()
    {
        if (questRewardSlots != null && questRewardSlots.Length > 0)
        {
            rewardDisplays = new QuestRewardDisplay[activeQuests.Count];
            for (int i = 0; i < activeQuests.Count; i++)
            {
                if (i >= questRewardSlots.Length)
                {
                    Debug.LogError(
                        $"Quest {i + 1} has no reward slot row. Add one row per active quest.",
                        this);
                    continue;
                }

                QuestRewardRow row = questRewardSlots[i];
                if (row == null)
                {
                    Debug.LogError($"Reward slot row {i + 1} is not assigned.", this);
                    continue;
                }

                ValidateRewardSlot(row.coin, "Coin", i);
                ValidateRewardSlot(row.gem, "Gem", i);
                ValidateRewardSlot(row.experience, "Experience", i);

                rewardDisplays[i] = new QuestRewardDisplay
                {
                    AmountTexts = GetRewardAmountTexts(row)
                };

                SetRewardRowActive(row, i < activeQuests.Count);
            }

            for (int i = activeQuests.Count; i < questRewardSlots.Length; i++)
            {
                SetRewardRowActive(questRewardSlots[i], false);
            }

            return;
        }

        rewardDisplays = new QuestRewardDisplay[activeQuests.Count];
        for (int i = 0; i < activeQuests.Count && i < questObjectiveTexts.Length; i++)
        {
            TMP_Text objectiveText = questObjectiveTexts[i];
            if (objectiveText == null)
            {
                Debug.LogError($"Quest objective text at index {i} is not assigned.", this);
                continue;
            }

            QuestRewardDisplay display = new QuestRewardDisplay
            {
                AmountTexts = new TMP_Text[3]
            };
            rewardDisplays[i] = display;

            for (int rewardIndex = 0; rewardIndex < display.AmountTexts.Length; rewardIndex++)
            {
                display.AmountTexts[rewardIndex] = CreateRewardAmount(
                    objectiveText.transform.parent,
                    objectiveText,
                    i,
                    rewardIndex);
            }
        }
    }

    private static TMP_Text[] GetRewardAmountTexts(QuestRewardRow row)
    {
        return new[]
        {
            row.coin != null ? row.coin.amountText : null,
            row.gem != null ? row.gem.amountText : null,
            row.experience != null ? row.experience.amountText : null
        };
    }

    private void ValidateRewardSlot(QuestRewardSlot slot, string rewardName, int questIndex)
    {
        if (slot == null || slot.icon == null || slot.amountText == null)
        {
            Debug.LogWarning(
                $"Quest {questIndex + 1} {rewardName} slot is incomplete. Assign both its icon Image and amount TMP text.",
                this);
        }
    }

    private static void SetRewardRowActive(QuestRewardRow row, bool isActive)
    {
        if (row == null)
        {
            return;
        }

        SetRewardSlotActive(row.coin, isActive);
        SetRewardSlotActive(row.gem, isActive);
        SetRewardSlotActive(row.experience, isActive);
    }

    private static void SetRewardSlotActive(QuestRewardSlot slot, bool isActive)
    {
        if (slot == null)
        {
            return;
        }

        if (slot.icon != null)
        {
            slot.icon.gameObject.SetActive(isActive);
        }

        if (slot.amountText != null)
        {
            slot.amountText.gameObject.SetActive(isActive);
        }
    }

    private TMP_Text CreateRewardAmount(Transform parent, TMP_Text objectiveText, int questIndex, int rewardIndex)
    {
        string[] rewardNames = { "Coin", "Gem", "Experience" };
        string rewardName = rewardNames[rewardIndex];
        float cellX = rewardStartX + rewardIndex * rewardSpacing;
        QuestRewardLayout layout = rewardLayouts != null && rewardIndex < rewardLayouts.Length
            ? rewardLayouts[rewardIndex]
            : new QuestRewardLayout
            {
                iconSize = new Vector2(18f, 18f),
                iconOffset = new Vector2(-11f, 0f),
                amountSize = new Vector2(34f, 24f),
                amountOffset = new Vector2(13f, 0f)
            };
        Vector2 cellPosition = new Vector2(cellX, objectiveText.rectTransform.anchoredPosition.y);

        GameObject iconObject = new GameObject(
            $"Quest_{questIndex + 1}_{rewardName}Icon",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.SetParent(parent, false);
        SetRect(iconRect, cellPosition + layout.iconOffset, layout.iconSize);

        Image icon = iconObject.GetComponent<Image>();
        icon.sprite = rewardIcons != null && rewardIndex < rewardIcons.Length ? rewardIcons[rewardIndex] : null;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        if (icon.sprite == null)
        {
            Debug.LogError($"Assign the {rewardName} reward icon on the QuestEvent component.", this);
        }

        GameObject amountObject = new GameObject(
            $"Quest_{questIndex + 1}_{rewardName}Amount",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        RectTransform amountRect = amountObject.GetComponent<RectTransform>();
        amountRect.SetParent(parent, false);
        SetRect(amountRect, cellPosition + layout.amountOffset, layout.amountSize);

        TMP_Text amountText = amountObject.GetComponent<TMP_Text>();
        amountText.font = objectiveText.font;
        amountText.fontSize = Mathf.Min(objectiveText.fontSize, 16f);
        amountText.color = objectiveText.color;
        amountText.alignment = TextAlignmentOptions.MidlineLeft;
        amountText.raycastTarget = false;
        return amountText;
    }

    private static void SetRect(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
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
                if (questRewardSlots != null && i < questRewardSlots.Length)
                {
                    SetRewardRowActive(questRewardSlots[i], false);
                }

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

            if (rewardDisplays != null && i < rewardDisplays.Length && rewardDisplays[i] != null)
            {
                TMP_Text[] amounts = rewardDisplays[i].AmountTexts;
                if (amounts[0] != null)
                {
                    amounts[0].text = quest.CoinReward.ToString();
                }

                if (amounts[1] != null)
                {
                    amounts[1].text = quest.GemReward.ToString();
                }

                if (amounts[2] != null)
                {
                    amounts[2].text = quest.ExperienceReward.ToString();
                }
            }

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

    private void OnDestroy()
    {
        if (questDeleteButtons == null || deleteButtonHandlers == null)
        {
            return;
        }

        for (int i = 0; i < questDeleteButtons.Length && i < deleteButtonHandlers.Length; i++)
        {
            if (questDeleteButtons[i] != null && deleteButtonHandlers[i] != null)
            {
                questDeleteButtons[i].onClick.RemoveListener(deleteButtonHandlers[i]);
            }
        }
    }
}
