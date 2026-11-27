using System.Collections.Generic;
using UnityEngine;

// Restore the farm inventory before InventoryManager.Start can seed an empty inventory.
[DefaultExecutionOrder(-1)]
public class AnimalManager : MonoBehaviour
{
    public static AnimalManager Instance;

    [Header("Danh sách chuồng")]
    public List<AnimalPenManager> allPens = new List<AnimalPenManager>();

    [Header("Lưu tiến độ chuồng định kỳ (giây)")]
    [Min(5f)] public float autoSaveInterval = 30f;

    public bool IsReady { get; private set; }
    private float saveTimer;
    private FarmDataManager farm;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (allPens == null || allPens.Count == 0)
            allPens = new List<AnimalPenManager>(
                FindObjectsByType<AnimalPenManager>(FindObjectsSortMode.None));

        farm = FarmDataManager.Instance;
        if (farm == null)
        {
            Debug.LogWarning("[AnimalManager] Không có FarmDataManager trong phiên này. Chuồng chỉ lưu tiến độ trong RAM khi chơi Minigame 6.");
            HandleFarmDataLoaded();
            return;
        }

        farm.OnFarmDataLoaded += HandleFarmDataLoaded;
        if (farm.IsLoaded)
        {
            // Login may have loaded FarmData before the farm inventory existed.
            if (!Minigame6Bridge.isReturningFromGame6 && InventoryManager.Instance != null)
                InventoryManager.Instance.LoadFromCloud();
            HandleFarmDataLoaded();
        }
        else
        {
            farm.LoadFarmData();
        }
    }

    private void HandleFarmDataLoaded()
    {
        // [LEVEL SYSTEM - BUG FIX - 26/11/2026]
        // Mỗi Farm chỉ khôi phục cloud một lần, tránh ghi lại trạng thái cũ trên PA2 đã xử lý.
        if (IsReady) return;
        LoadPensFromCloud();


Debug.Log(
    $"[PA2 CHECK] Return={Minigame6Bridge.isReturningFromGame6}, " +
    $"Win={Minigame6Bridge.lastGame6Result}, " +
    $"PenID={Minigame6Bridge.targetAnimalID}, " +
    $"Snapshot={Minigame6Bridge.hasPenSnapshot}, " +
    $"Timer={Minigame6Bridge.snapshotTimer}, " +
    $"Pens={allPens.Count}"
);


        bool consumedResult = false;
        if (Minigame6Bridge.isReturningFromGame6)
        {
            AnimalPenManager pen = allPens.Find(p => p != null &&
                p.penID == Minigame6Bridge.targetAnimalID);

            if (pen != null)
                consumedResult = pen.ConsumePendingMinigameResult();
            else
                Debug.LogWarning("[AnimalManager] Không tìm được chuồng nhận kết quả Minigame 6: " +
                                 Minigame6Bridge.targetAnimalID);
        }

        IsReady = true;
        saveTimer = 0f;

        // Ghi Buff/Debuff sau khi dữ liệu trên mây đã tải hoàn tất.
        if (consumedResult) SavePensToCloud();
        // [LEVEL SYSTEM - BUG FIX - 26/11/2026]
        // Chỉ flush sau khi PA2 đã áp dụng và bridge đã được dọn; nếu Level chưa tải, giữ EXP chờ.
        if (consumedResult) PlayerDataManager.Instance?.FlushPendingMinigame6Exp();
    }

    private void Update()
    {
        if (!IsReady) return;
        saveTimer += Time.unscaledDeltaTime;
        if (saveTimer >= autoSaveInterval)
        {
            saveTimer = 0f;
            SavePensToCloud();
        }
    }

    public void SavePensToCloud()
    {
        if (!IsReady || farm == null || farm.Data == null) return;
        if (farm.Data.animals == null)
            farm.Data.animals = new List<AnimalSaveData>();

        farm.Data.animals.Clear();
        foreach (var pen in allPens)
        {
            if (pen == null) continue;
            farm.Data.animals.Add(new AnimalSaveData
            {
                animalID = pen.penID,
                animalState = pen.currentState.ToString(),
                currentTimer = pen.currentTimer,
                hasRolledStress = pen.hasRolledStress
            });
        }

        farm.SaveFarmData();
    }

    public void LoadPensFromCloud()
    {
        if (farm == null || farm.Data == null || farm.Data.animals == null) return;

        foreach (var saved in farm.Data.animals)
        {
            if (saved == null) continue;
            var pen = allPens.Find(p => p != null && p.penID == saved.animalID);
            if (pen != null) pen.RestoreFromSave(saved);
        }
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused && IsReady) SavePensToCloud();
    }

    private void OnApplicationQuit()
    {
        if (IsReady) SavePensToCloud();
    }

    private void OnDestroy()
    {
        if (farm != null) farm.OnFarmDataLoaded -= HandleFarmDataLoaded;
        if (Instance == this) Instance = null;
    }
}
