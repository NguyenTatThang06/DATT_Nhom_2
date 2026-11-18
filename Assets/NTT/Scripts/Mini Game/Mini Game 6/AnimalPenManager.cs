using System;
using System.Collections.Generic;
using UnityEngine;

public class AnimalPenManager : MonoBehaviour
{
    [Header("Định danh chuồng")]
    public string penID = "ChuongBo_01";

    [Header("Dữ liệu và bầy đàn")]
    public AnimalData data;
    public List<Animal> herd;

    [Header("UI")]
    public GameObject centralStressIcon;

    [Header("Trạng thái (Debug)")]
    public AnimalState currentState = AnimalState.Normal;
    public float currentTimer = 0f;
    public bool hasRolledStress = false;
    public bool isStressed = false;

    private const float StressStartRatio = 0.30f;
    private const float StressEndRatio = 0.70f;

    private void Awake()
    {
        if (centralStressIcon != null)
            centralStressIcon.SetActive(false);
    }

    private void Update()
    {
        // Chờ dữ liệu PlayFab về trước khi cho chuồng tiếp tục đếm.
        if (AnimalManager.Instance != null && !AnimalManager.Instance.IsReady) return;
        if (data == null || data.baseProductionTime <= 0f || herd == null || herd.Count == 0) return;

        currentTimer += Time.deltaTime;
        float baseTime = data.baseProductionTime;

        // Chỉ tung Stress một lần / chu kỳ, tại 30% chu kỳ gốc.
        if (!hasRolledStress && currentState == AnimalState.Normal &&
            currentTimer >= baseTime * StressStartRatio)
        {
            hasRolledStress = true;
            RollForStress();
            SavePenState();
        }

        // Chưa giải cứu đến 70% chu kỳ gốc: tự Debuff.
        if (isStressed && currentTimer >= baseTime * StressEndRatio)
        {
            ApplyAutomaticDebuff();
        }

        // 80% Buff / 100% Normal / 120% Debuff tính trên thời gian gốc.
        if (!isStressed && currentTimer >= GetCurrentProductionTime())
            Produce();
    }

    public bool CanStartMinigame()
    {
        return data != null && isStressed && currentState == AnimalState.Stressed &&
               currentTimer < data.baseProductionTime * StressEndRatio &&
               (AnimalManager.Instance == null || AnimalManager.Instance.IsReady);
    }

    private void RollForStress()
    {
        if (UnityEngine.Random.Range(0f, 100f) < data.stressChance)
        {
            currentState = AnimalState.Stressed;
            isStressed = true;
            SyncStressIcon();
            Debug.Log($"[Chuồng {penID}] Stress ở 30% chu kỳ; cứu trước 70%.");
        }
    }

    private float GetCurrentProductionTime()
    {
        if (currentState == AnimalState.Buffed)
            return data.baseProductionTime * data.buffTimeMultiplier;
        if (currentState == AnimalState.Debuffed)
            return data.baseProductionTime * data.debuffTimeMultiplier;
        return data.baseProductionTime;
    }

    private void ApplyAutomaticDebuff()
    {
        isStressed = false;
        currentState = AnimalState.Debuffed;
        SyncStressIcon();
        Debug.Log($"[Chuồng {penID}] Hết hạn cứu ở 70%, tự nhận Debuff.");
        SavePenState();
        // KHÔNG Produce tại đây. Đợi tới 120% chu kỳ gốc.
    }

    public void RestoreFromSave(AnimalSaveData saved)
    {
        if (saved == null) return;
        if (Enum.TryParse(saved.animalState, out AnimalState state))
            currentState = state;
        else
            currentState = AnimalState.Normal;

        currentTimer = Mathf.Max(0f, saved.currentTimer);
        hasRolledStress = saved.hasRolledStress;
        isStressed = currentState == AnimalState.Stressed;
        SyncStressIcon();
    }

    private void SyncStressIcon()
    {
        if (centralStressIcon != null)
            centralStressIcon.SetActive(isStressed);
    }

    // Giữ phương thức này để tương thích với công cụ kiểm thử cũ.
    private void CheckMinigameResult()
    {
        ConsumePendingMinigameResult();
    }

    public bool ConsumePendingMinigameResult()
    {
        if (!Minigame6Bridge.isReturningFromGame6 ||
            Minigame6Bridge.targetAnimalID != penID)
            return false;

        // Giữ nguyên thời điểm người chơi bấm icon. Không cộng thời gian
        // khi Scene Minigame 6 đang hoạt động.
        if (Minigame6Bridge.hasPenSnapshot)
        {
            currentTimer = Minigame6Bridge.snapshotTimer;
            hasRolledStress = Minigame6Bridge.snapshotRolledStress;
        }

        isStressed = false;
        currentState = Minigame6Bridge.lastGame6Result
            ? AnimalState.Buffed : AnimalState.Debuffed;
        hasRolledStress = true;
        SyncStressIcon();

        float baseTimeForLog = data != null ? data.baseProductionTime : 0f;
        Debug.Log($"[Chuồng {penID}] Trở về: {currentState}, " +
                  $"t = {currentTimer:0.0}s / {baseTimeForLog:0.0}s.");
        Minigame6Bridge.ClearAfterDelivery();
        return true;
    }

    // Thu hoạch cả đàn. Luôn hoàn thành sau khi AddItem thành công.
    public void Produce()
    {
        if (data == null || data.productItem == null || herd == null ||
            herd.Count == 0 || InventoryManager.Instance == null)
        {
            Debug.LogWarning($"[Chuồng {penID}] Thiếu ItemData, herd hoặc InventoryManager.");
            return;
        }

        int baseTotalYield = data.baseYield * herd.Count;
        float multiplier = currentState == AnimalState.Buffed
            ? data.buffYieldMultiplier
            : currentState == AnimalState.Debuffed ? data.debuffYieldMultiplier : 1f;

        // Sản lượng .5 làm tròn xuống; chỉ > .5 mới làm tròn lên.
        // Round rate trước để tránh sai số biểu diễn float tại đúng .5.
        decimal rate = Math.Round((decimal)multiplier, 4);
        decimal exact = (decimal)baseTotalYield * rate;
        int totalYield = (int)Math.Ceiling(exact - 0.5m);
        totalYield = Mathf.Max(0, totalYield);

        if (totalYield > 0)
        {
            var inventory = InventoryManager.Instance;
            ItemData item = data.productItem;

            // AddItem hiện tại có thể chỉ thêm một phần nếu vượt maxStackSize.
            // Chặn trước để không nhận thiếu mà vẫn kết thúc chu kỳ.
            if (item.itemType != ItemType.CD)
            {
                long owned = 0;
                bool hasEmptySlot = false;
                if (inventory.slots == null) return;
                foreach (var slot in inventory.slots)
                {
                    if (slot == null || slot.IsEmpty)
                    {
                        hasEmptySlot = true;
                        continue;
                    }
                    if (slot.itemData.itemId == item.itemId)
                        owned += slot.quantity;
                }
                if (owned + totalYield > item.maxStackSize ||
                    (owned == 0 && !hasEmptySlot))
                {
                    Debug.LogWarning($"[Chuồng {penID}] Kho không đủ chỗ, giữ sản phẩm chờ nhận.");
                    return;
                }
            }

            if (!inventory.AddItem(item, totalYield))
            {
                Debug.LogWarning($"[Chuồng {penID}] AddItem thất bại; chưa reset chu kỳ.");
                return;
            }
        }

        Debug.Log($"[Chuồng {penID}] Sản xuất {totalYield} {data.productItem.itemName} " +
                  $"({currentState}).");

        currentTimer = 0f;
        hasRolledStress = false;
        isStressed = false;
        currentState = AnimalState.Normal;
        SyncStressIcon();
        SavePenState();
    }

    private void SavePenState()
    {
        if (AnimalManager.Instance != null)
            AnimalManager.Instance.SavePensToCloud();
    }
}
