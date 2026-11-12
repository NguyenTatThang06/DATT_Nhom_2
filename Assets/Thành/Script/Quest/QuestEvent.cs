using System.Collections;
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
    public Image icon;
    public TMP_Text amountText;
}

[System.Serializable]
public class QuestRewardRow
{
    public QuestRewardSlot coin;
    public QuestRewardSlot gem;
    public QuestRewardSlot experience;
}

[System.Serializable]
public class QuestSummarySlot
{
    public GameObject root;
    public Image icon;
    public TMP_Text questName;
    public TMP_Text description;
    public Slider progressSlider;
    public TMP_Text progressText;
    public Button detailsButton;
}

public class QuestEvent : MonoBehaviour
{
    [SerializeField] private TMP_Text[] questObjectiveTexts;
    [SerializeField] private QuestData[] questData;
    [SerializeField] private Button[] questDeleteButtons;
    [SerializeField] private QuestRewardRow[] questRewardSlots;
    [SerializeField] private Sprite[] rewardIcons;
    public float rewardStartX = 198f;
    public float rewardSpacing = 43f;
    public QuestRewardLayout[] rewardLayouts;
    [Header("Quest UI slots - assign existing UI objects in the Inspector")]
    [Tooltip("One summary slot per quest, ordered to match questData.")]
    [SerializeField] private QuestSummarySlot[] summarySlots;
    [Tooltip("Root panel of the existing quest details UI.")]
    [SerializeField] private GameObject detailsPanel;
    [Tooltip("Optional icon shown in the details panel.")]
    [SerializeField] private Image detailsIcon;
    [SerializeField] private TMP_Text detailsQuestName;
    [SerializeField] private TMP_Text detailsDescription;
    [Tooltip("Text that displays the required objective amount.")]
    [SerializeField] private TMP_Text detailsQuantity;
    [SerializeField] private Slider detailsProgressSlider;
    [SerializeField] private TMP_Text detailsProgressText;
    [Tooltip("Existing reward icons and amount texts shown in the details panel.")]
    [SerializeField] private QuestRewardRow detailsRewardSlots;
    [SerializeField] private Button claimButton;
    [SerializeField] private Button cancelButton;
    [SerializeField] private Button closeDetailsButton;
    [Header("Quest rotation")]
    [Tooltip("Optional TMP text that shows the time until a new quest appears.")]
    [SerializeField] private TMP_Text spawnCountdownText;
    [SerializeField, Min(1)] private int maxActiveQuests = 3;
    [SerializeField, Min(1f)] private float questSpawnInterval = 60f;

    private readonly List<QuestProgress> activeQuests = new List<QuestProgress>();
    private FishingPuddleSpawnArea spawnArea;
    private QuestProgress selectedQuest;
    private QuestData lastRemovedQuestData;
    private UnityAction[] summaryButtonHandlers;
    private UnityAction[] deleteButtonHandlers;
    private UnityAction claimButtonHandler;
    private UnityAction cancelButtonHandler;
    private UnityAction closeDetailsButtonHandler;
    private Coroutine spawnCoroutine;
    private bool detailsPanelOpen;
    private bool spawnCountdownActive;
    private float nextQuestSpawnTime;
    private int displayedCountdownSeconds = -1;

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

    private void Awake()
    {
        spawnArea = FindFirstObjectByType<FishingPuddleSpawnArea>();
        if (questData == null || questData.Length == 0)
        {
            Debug.LogError("Assign at least one QuestData asset on the QuestEvent component.", this);
            enabled = false;
            return;
        }

        foreach (QuestData data in questData)
        {
            if (data == null)
            {
                Debug.LogError("QuestEvent has an unassigned QuestData entry.", this);
                continue;
            }

            if (activeQuests.Count >= GetQuestCapacity())
            {
                break;
            }

            if (IsQuestDataUsable(data))
            {
                activeQuests.Add(CreateQuestProgress(data));
            }
        }

        if (activeQuests.Count == 0)
        {
            Debug.LogError("QuestEvent has no usable QuestData entries for this scene.", this);
            enabled = false;
            return;
        }

        ValidateUiSlots();
        RegisterButtonHandlers();
        selectedQuest = activeQuests[0];
        detailsPanelOpen = detailsPanel != null && detailsPanel.activeSelf;
        UpdateQuestUi();
        StartSpawnTimerIfNeeded();
    }

    private void Update()
    {
        UpdateSpawnCountdownText();
    }

    private int GetQuestCapacity()
    {
        int capacity = Mathf.Max(1, maxActiveQuests);
        if (summarySlots != null && summarySlots.Length > 0)
        {
            capacity = Mathf.Min(capacity, summarySlots.Length);
        }
        else if (questObjectiveTexts != null && questObjectiveTexts.Length > 0)
        {
            capacity = Mathf.Min(capacity, questObjectiveTexts.Length);
        }

        return capacity;
    }

    private bool IsQuestDataUsable(QuestData data)
    {
        if (data.ObjectiveType == QuestObjectiveType.CatchFish && spawnArea == null)
        {
            Debug.LogError(
                $"Quest '{data.QuestName}' requires a FishingPuddleSpawnArea in the scene.",
                this);
            return false;
        }

        return true;
    }

    private void ValidateUiSlots()
    {
        if (summarySlots == null || summarySlots.Length == 0)
        {
            Debug.LogWarning(
                "No quest summary slots are assigned. Assign summarySlots or legacy questObjectiveTexts in the Inspector.",
                this);
        }

        if (detailsPanel == null)
        {
            Debug.LogWarning("Quest details panel is not assigned.", this);
        }

        if (claimButton == null)
        {
            Debug.LogWarning("Quest claim button is not assigned.", this);
        }

        if (cancelButton == null)
        {
            Debug.LogWarning("Quest cancel button is not assigned.", this);
        }
    }

    private void RegisterButtonHandlers()
    {
        if (summarySlots != null)
        {
            summaryButtonHandlers = new UnityAction[summarySlots.Length];
            for (int i = 0; i < summarySlots.Length; i++)
            {
                QuestSummarySlot slot = summarySlots[i];
                if (slot == null || slot.detailsButton == null)
                {
                    continue;
                }

                int questIndex = i;
                summaryButtonHandlers[i] = () => OpenDetails(questIndex);
                slot.detailsButton.onClick.AddListener(summaryButtonHandlers[i]);
            }
        }

        if (questDeleteButtons != null)
        {
            deleteButtonHandlers = new UnityAction[questDeleteButtons.Length];
            for (int i = 0; i < questDeleteButtons.Length; i++)
            {
                if (questDeleteButtons[i] == null)
                {
                    continue;
                }

                int questIndex = i;
                deleteButtonHandlers[i] = () => RemoveQuestAt(questIndex);
                questDeleteButtons[i].onClick.AddListener(deleteButtonHandlers[i]);
            }
        }

        if (claimButton != null)
        {
            claimButtonHandler = ClaimSelectedQuest;
            claimButton.onClick.AddListener(claimButtonHandler);
        }

        if (cancelButton != null)
        {
            cancelButtonHandler = CancelSelectedQuest;
            cancelButton.onClick.AddListener(cancelButtonHandler);
        }

        if (closeDetailsButton != null)
        {
            closeDetailsButtonHandler = CloseDetails;
            closeDetailsButton.onClick.AddListener(closeDetailsButtonHandler);
        }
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
            if (quest.CurrentCount >= quest.RequiredCount || quest.Data.ObjectiveType != objectiveType)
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
        }

        if (progressChanged)
        {
            UpdateQuestUi();
        }
    }

    private QuestProgress CreateQuestProgress(QuestData data)
    {
        QuestProgress quest = new QuestProgress { Data = data };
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

    private void UpdateQuestUi()
    {
        if (summarySlots != null && summarySlots.Length > 0)
        {
            for (int i = 0; i < summarySlots.Length; i++)
            {
                QuestSummarySlot slot = summarySlots[i];
                if (slot == null)
                {
                    continue;
                }

                bool hasQuest = i < activeQuests.Count;
                if (slot.root != null)
                {
                    slot.root.SetActive(hasQuest);
                }

                if (slot.detailsButton != null)
                {
                    slot.detailsButton.interactable = hasQuest;
                }

                if (!hasQuest)
                {
                    continue;
                }

                UpdateSummarySlot(slot, activeQuests[i]);
            }
        }
        else
        {
            UpdateLegacyObjectiveTexts();
        }

        UpdateLegacyRewardSlots();
        UpdateDetailsPanel();
    }

    private void UpdateSummarySlot(QuestSummarySlot slot, QuestProgress quest)
    {
        if (slot.icon != null)
        {
            slot.icon.sprite = quest.Data.Icon;
            slot.icon.enabled = quest.Data.Icon != null;
        }

        if (slot.questName != null)
        {
            slot.questName.text = GetQuestDisplayName(quest);
        }

        if (slot.description != null)
        {
            slot.description.text = GetQuestDescription(quest);
        }

        if (slot.progressSlider != null)
        {
            slot.progressSlider.minValue = 0f;
            slot.progressSlider.maxValue = 1f;
            slot.progressSlider.value = (float)quest.CurrentCount / quest.RequiredCount;
        }

        if (slot.progressText != null)
        {
            slot.progressText.text = $"{quest.CurrentCount}/{quest.RequiredCount}";
        }
    }

    private void UpdateLegacyObjectiveTexts()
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

            bool hasQuest = i < activeQuests.Count;
            objectiveText.gameObject.SetActive(hasQuest);
            if (hasQuest)
            {
                QuestProgress quest = activeQuests[i];
                objectiveText.text = $"{GetQuestDisplayName(quest)}: {quest.CurrentCount}/{quest.RequiredCount}";
            }
        }
    }

    private void UpdateLegacyRewardSlots()
    {
        if (questRewardSlots == null)
        {
            return;
        }

        for (int i = 0; i < questRewardSlots.Length; i++)
        {
            QuestRewardRow row = questRewardSlots[i];
            if (row == null)
            {
                continue;
            }

            bool hasQuest = i < activeQuests.Count;
            SetRewardRowActive(row, hasQuest);
            if (hasQuest)
            {
                UpdateRewardRow(row, activeQuests[i]);
            }
        }
    }

    private void UpdateDetailsPanel()
    {
        if (detailsPanel == null)
        {
            return;
        }

        bool hasSelectedQuest = selectedQuest != null && activeQuests.Contains(selectedQuest);
        detailsPanel.SetActive(detailsPanelOpen && hasSelectedQuest);
        if (!hasSelectedQuest)
        {
            if (claimButton != null)
            {
                claimButton.interactable = false;
            }

            return;
        }

        if (detailsIcon != null)
        {
            detailsIcon.sprite = selectedQuest.Data.Icon;
            detailsIcon.enabled = selectedQuest.Data.Icon != null;
        }

        if (detailsQuestName != null)
        {
            detailsQuestName.text = GetQuestDisplayName(selectedQuest);
        }

        if (detailsDescription != null)
        {
            detailsDescription.text = GetQuestDescription(selectedQuest);
        }

        if (detailsQuantity != null)
        {
            detailsQuantity.text = $"Cần: {selectedQuest.RequiredCount}";
        }

        if (detailsProgressSlider != null)
        {
            detailsProgressSlider.minValue = 0f;
            detailsProgressSlider.maxValue = 1f;
            detailsProgressSlider.value = (float)selectedQuest.CurrentCount / selectedQuest.RequiredCount;
        }

        if (detailsProgressText != null)
        {
            detailsProgressText.text = $"{selectedQuest.CurrentCount}/{selectedQuest.RequiredCount}";
        }

        UpdateRewardRow(detailsRewardSlots, selectedQuest);
        if (claimButton != null)
        {
            claimButton.interactable = selectedQuest.CurrentCount >= selectedQuest.RequiredCount;
        }
    }

    private void UpdateRewardRow(QuestRewardRow row, QuestProgress quest)
    {
        if (row == null)
        {
            return;
        }

        UpdateRewardSlot(row.coin, quest.CoinReward, 0);
        UpdateRewardSlot(row.gem, quest.GemReward, 1);
        UpdateRewardSlot(row.experience, quest.ExperienceReward, 2);
    }

    private void UpdateRewardSlot(QuestRewardSlot slot, int amount, int iconIndex)
    {
        if (slot == null)
        {
            return;
        }

        if (slot.icon != null && slot.icon.sprite == null &&
            rewardIcons != null && iconIndex < rewardIcons.Length)
        {
            slot.icon.sprite = rewardIcons[iconIndex];
        }

        if (slot.amountText != null)
        {
            slot.amountText.text = amount.ToString();
        }
    }

    private static void SetRewardRowActive(QuestRewardRow row, bool isActive)
    {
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

    private string GetQuestDisplayName(QuestProgress quest)
    {
        string displayName = quest.Data.QuestName;
        if (quest.Data.ObjectiveType == QuestObjectiveType.CatchFish)
        {
            displayName += $" ({GetRarityName(quest.FishRarity)})";
        }

        return displayName;
    }

    private string GetQuestDescription(QuestProgress quest)
    {
        if (!string.IsNullOrWhiteSpace(quest.Data.Description))
        {
            return quest.Data.Description;
        }

        switch (quest.Data.ObjectiveType)
        {
            case QuestObjectiveType.CatchFish:
                return $"Câu đủ cá phẩm {GetRarityName(quest.FishRarity)}.";
            case QuestObjectiveType.HarvestItem:
                return $"Thu hoạch {quest.Data.TargetItemId}.";
            case QuestObjectiveType.SellItem:
                return $"Bán {quest.Data.TargetItemId}.";
            default:
                return "Hoàn thành mục tiêu nhiệm vụ.";
        }
    }

    private void OpenDetails(int questIndex)
    {
        if (questIndex < 0 || questIndex >= activeQuests.Count)
        {
            return;
        }

        selectedQuest = activeQuests[questIndex];
        detailsPanelOpen = true;
        UpdateDetailsPanel();
    }

    private void CloseDetails()
    {
        detailsPanelOpen = false;
        UpdateDetailsPanel();
    }

    private void ClaimSelectedQuest()
    {
        if (selectedQuest == null || selectedQuest.CurrentCount < selectedQuest.RequiredCount)
        {
            return;
        }

        if (CoinManager.Instance == null)
        {
            Debug.LogError("Quest reward could not be added because no CoinManager exists in the scene.", this);
            return;
        }

        CoinManager.Instance.AddCoins(selectedQuest.CoinReward);
        CoinManager.Instance.AddGems(selectedQuest.GemReward);
        CoinManager.Instance.AddExperience(selectedQuest.ExperienceReward);
        RemoveQuest(selectedQuest);
    }

    private void CancelSelectedQuest()
    {
        if (selectedQuest != null)
        {
            RemoveQuest(selectedQuest);
        }
    }

    private void RemoveQuestAt(int questIndex)
    {
        if (questIndex >= 0 && questIndex < activeQuests.Count)
        {
            RemoveQuest(activeQuests[questIndex]);
        }
    }

    private void RemoveQuest(QuestProgress quest)
    {
        int removedIndex = activeQuests.IndexOf(quest);
        if (removedIndex < 0)
        {
            Debug.LogError("Cannot remove a quest that is not active.", this);
            return;
        }

        activeQuests.RemoveAt(removedIndex);
        lastRemovedQuestData = quest.Data;
        selectedQuest = activeQuests.Count == 0
            ? null
            : activeQuests[Mathf.Min(removedIndex, activeQuests.Count - 1)];
        detailsPanelOpen = selectedQuest != null;
        UpdateQuestUi();
        StartSpawnTimerIfNeeded();
    }

    private void StartSpawnTimerIfNeeded()
    {
        if (activeQuests.Count >= GetQuestCapacity())
        {
            spawnCountdownActive = false;
            UpdateSpawnCountdownText();
            return;
        }

        if (spawnCoroutine != null)
        {
            StopCoroutine(spawnCoroutine);
        }

        spawnCountdownActive = true;
        nextQuestSpawnTime = Time.realtimeSinceStartup + Mathf.Max(1f, questSpawnInterval);
        displayedCountdownSeconds = -1;
        UpdateSpawnCountdownText();
        spawnCoroutine = StartCoroutine(SpawnQuestAfterDelay());
    }

    private void UpdateSpawnCountdownText()
    {
        if (spawnCountdownText == null)
        {
            return;
        }

        bool showCountdown = spawnCountdownActive && activeQuests.Count < GetQuestCapacity();
        if (spawnCountdownText.gameObject.activeSelf != showCountdown)
        {
            spawnCountdownText.gameObject.SetActive(showCountdown);
        }

        if (!showCountdown)
        {
            displayedCountdownSeconds = -1;
            return;
        }

        int remainingSeconds = Mathf.Max(
            0,
            Mathf.CeilToInt(nextQuestSpawnTime - Time.realtimeSinceStartup));
        if (remainingSeconds == displayedCountdownSeconds)
        {
            return;
        }

        displayedCountdownSeconds = remainingSeconds;
        spawnCountdownText.text =
            $"Nhiệm vụ mới sau: {remainingSeconds / 60:00}:{remainingSeconds % 60:00}";
    }

    private IEnumerator SpawnQuestAfterDelay()
    {
        yield return new WaitForSecondsRealtime(Mathf.Max(1f, questSpawnInterval));
        spawnCoroutine = null;
        spawnCountdownActive = false;
        UpdateSpawnCountdownText();
        if (activeQuests.Count >= GetQuestCapacity())
        {
            yield break;
        }

        QuestData data = GetReplacementQuestData();
        if (data == null)
        {
            Debug.LogWarning("No usable QuestData is available to spawn a new quest.", this);
            StartSpawnTimerIfNeeded();
            yield break;
        }

        QuestProgress newQuest = CreateQuestProgress(data);
        activeQuests.Add(newQuest);
        lastRemovedQuestData = null;
        if (selectedQuest == null)
        {
            selectedQuest = newQuest;
        }

        UpdateQuestUi();
        StartSpawnTimerIfNeeded();
    }

    private QuestData GetReplacementQuestData()
    {
        List<QuestData> available = new List<QuestData>();
        List<QuestData> notActive = new List<QuestData>();
        List<QuestData> notRecentlyRemoved = new List<QuestData>();
        foreach (QuestData data in questData)
        {
            if (data == null || !IsQuestDataUsable(data))
            {
                continue;
            }

            available.Add(data);
            if (!IsQuestDataActive(data))
            {
                notActive.Add(data);
                if (data != lastRemovedQuestData)
                {
                    notRecentlyRemoved.Add(data);
                }
            }
        }

        List<QuestData> candidates = notRecentlyRemoved.Count > 0
            ? notRecentlyRemoved
            : notActive.Count > 0
                ? notActive
                : available;
        if (candidates.Count == 0)
        {
            return null;
        }

        return candidates[Random.Range(0, candidates.Count)];
    }

    private bool IsQuestDataActive(QuestData data)
    {
        foreach (QuestProgress quest in activeQuests)
        {
            if (quest.Data == data)
            {
                return true;
            }
        }

        return false;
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
        if (spawnCoroutine != null)
        {
            StopCoroutine(spawnCoroutine);
        }

        if (summarySlots != null && summaryButtonHandlers != null)
        {
            for (int i = 0; i < summarySlots.Length && i < summaryButtonHandlers.Length; i++)
            {
                if (summarySlots[i] != null && summarySlots[i].detailsButton != null &&
                    summaryButtonHandlers[i] != null)
                {
                    summarySlots[i].detailsButton.onClick.RemoveListener(summaryButtonHandlers[i]);
                }
            }
        }

        RemoveButtonHandlers(questDeleteButtons, deleteButtonHandlers);
        if (claimButton != null && claimButtonHandler != null)
        {
            claimButton.onClick.RemoveListener(claimButtonHandler);
        }

        if (cancelButton != null && cancelButtonHandler != null)
        {
            cancelButton.onClick.RemoveListener(cancelButtonHandler);
        }

        if (closeDetailsButton != null && closeDetailsButtonHandler != null)
        {
            closeDetailsButton.onClick.RemoveListener(closeDetailsButtonHandler);
        }
    }

    private static void RemoveButtonHandlers(Button[] buttons, UnityAction[] handlers)
    {
        if (buttons == null || handlers == null)
        {
            return;
        }

        for (int i = 0; i < buttons.Length && i < handlers.Length; i++)
        {
            if (buttons[i] != null && handlers[i] != null)
            {
                buttons[i].onClick.RemoveListener(handlers[i]);
            }
        }
    }
}
