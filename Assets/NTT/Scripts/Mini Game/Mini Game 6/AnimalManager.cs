using System.Collections.Generic;
using UnityEngine;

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
            Debug.LogError("[AnimalManager] Không tìm thấy FarmDataManager trong Farm.");
            return;
        }

        farm.OnFarmDataLoaded += HandleFarmDataLoaded;
        if (farm.IsLoaded) HandleFarmDataLoaded();
        else farm.LoadFarmData();
    }

    private void HandleFarmDataLoaded()
    {
        LoadPensFromCloud();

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
