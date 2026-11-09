using System.Collections.Generic;
using UnityEngine;

public class AnimalManager : MonoBehaviour
{
    public static AnimalManager Instance;
    
    // Nơi chứa tất cả script Animal của các con vật trên Scene
    public List<Animal> allAnimals = new List<Animal>(); 

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        // Tự động tìm tất cả động vật trong Scene nếu chưa kéo vào list
        if (allAnimals.Count == 0)
        {
            allAnimals = new List<Animal>(FindObjectsByType<Animal>(FindObjectsSortMode.None));
        }

        // Tải dữ liệu từ PlayFab
        LoadAnimalsFromCloud();
    }

    // =====================================
    // LƯU LÊN PLAYFAB
    // =====================================
    public void SaveAnimalsToCloud()
    {
        if (FarmDataManager.Instance == null) return;

        FarmDataManager.Instance.Data.animals.Clear(); // Xóa list cũ để ghi list mới

        foreach (var animal in allAnimals)
        {
            AnimalSaveData saveData = new AnimalSaveData
            {
                animalID = animal.animalID,
                animalState = animal.currentState.ToString(),
                currentTimer = animal.currentTimer,
                hasRolledStress = animal.hasRolledStress
            };
            
            FarmDataManager.Instance.Data.animals.Add(saveData);
        }

        // Gọi hàm lưu của FarmDataManager (PlayFab)
        FarmDataManager.Instance.SaveFarmData();
        Debug.Log("[AnimalManager] Đã lưu toàn bộ động vật lên PlayFab!");
    }

    // =====================================
    // TẢI TỪ PLAYFAB VỀ
    // =====================================
    public void LoadAnimalsFromCloud()
    {
        if (FarmDataManager.Instance == null || FarmDataManager.Instance.Data.animals == null) return;

        foreach (var saveData in FarmDataManager.Instance.Data.animals)
        {
            // Tìm con vật khớp ID
            Animal targetAnimal = allAnimals.Find(a => a.animalID == saveData.animalID);
            
            if (targetAnimal != null)
            {
                // Ép kiểu chuỗi state về dạng Enum AnimalState
                if (System.Enum.TryParse(saveData.animalState, out AnimalState parsedState))
                {
                    targetAnimal.currentState = parsedState;
                }
                
                targetAnimal.currentTimer = saveData.currentTimer;
                targetAnimal.hasRolledStress = saveData.hasRolledStress;
                
                // Nếu load lên thấy đang bị stress thì bật icon lên
                targetAnimal.RestoreStressVisuals(); 
            }
        }
    }
}