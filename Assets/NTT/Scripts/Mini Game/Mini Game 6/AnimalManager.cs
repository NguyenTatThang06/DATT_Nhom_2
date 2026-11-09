using System.Collections.Generic;
using UnityEngine;

public class AnimalManager : MonoBehaviour
{
    public static AnimalManager Instance;
    
    [Header("Danh sách Chuồng")]
    // QUẢN LÝ THEO CHUỒNG THAY VÌ TỪNG CON
    public List<AnimalPenManager> allPens = new List<AnimalPenManager>(); 

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        // Tự động tìm tất cả các Chuồng trong Scene
        if (allPens.Count == 0)
        {
            allPens = new List<AnimalPenManager>(FindObjectsByType<AnimalPenManager>(FindObjectsSortMode.None));
        }

        LoadPensFromCloud();
    }

    // =====================================
    // LƯU TOÀN BỘ CHUỒNG LÊN PLAYFAB
    // =====================================
    public void SavePensToCloud()
    {
        if (FarmDataManager.Instance == null) return;
        FarmDataManager.Instance.Data.animals.Clear(); 

        foreach (var pen in allPens)
        {
            AnimalSaveData saveData = new AnimalSaveData
            {
                animalID = pen.penID, // Lấy ID của Chuồng để lưu
                animalState = pen.currentState.ToString(),
                currentTimer = pen.currentTimer,
                hasRolledStress = pen.hasRolledStress
            };
            
            FarmDataManager.Instance.Data.animals.Add(saveData);
        }

        FarmDataManager.Instance.SaveFarmData();
        Debug.Log("[AnimalManager] Đã lưu trạng thái các Chuồng lên PlayFab!");
    }

    // =====================================
    // TẢI TỪ PLAYFAB VỀ
    // =====================================
    public void LoadPensFromCloud()
    {
        if (FarmDataManager.Instance == null || FarmDataManager.Instance.Data.animals == null) return;

        foreach (var saveData in FarmDataManager.Instance.Data.animals)
        {
            // Tìm Chuồng khớp ID
            AnimalPenManager targetPen = allPens.Find(p => p.penID == saveData.animalID);
            
            if (targetPen != null)
            {
                if (System.Enum.TryParse(saveData.animalState, out AnimalState parsedState))
                {
                    targetPen.currentState = parsedState;
                }
                
                targetPen.currentTimer = saveData.currentTimer;
                targetPen.hasRolledStress = saveData.hasRolledStress;
                
                // Kích hoạt lại stress nếu lúc thoát game đang bị stress
                if (targetPen.currentState == AnimalState.Stressed)
                {
                    targetPen.isStressed = true;
                    if (targetPen.centralStressIcon != null) targetPen.centralStressIcon.SetActive(true);
                }
            }
        }
    }
}