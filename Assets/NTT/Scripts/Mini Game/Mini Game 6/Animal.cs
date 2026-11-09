using System.Collections;
using UnityEngine;

public enum AnimalState
{
    Normal,
    Stressed,
    Buffed,
    Debuffed
}

public class Animal : MonoBehaviour
{
    [Header("Định danh (Dùng để lưu PlayFab sau này)")]
    public string animalID; // Bắt buộc phải là ID duy nhất (VD: "Cow_01")

    [Header("Dữ Liệu")]
    public AnimalData data;
    
    [Header("UI & Component")]
    public GameObject stressIconPrefab; // Kéo Prefab Icon Stress (Mặt buồn/Dấu chấm than) vào đây
    private GameObject currentStressIcon;

    [Header("Trạng Thái Hiện Tại (Debug)")]
    public AnimalState currentState = AnimalState.Normal;
    public float currentTimer = 0f;
    public bool hasRolledStress = false;

    private void Start()
    {
        // 1. Nếu sinh ra chưa có ID thì tự tạo (Sau này load từ PlayFab sẽ gán ID cũ vào)
        if (string.IsNullOrEmpty(animalID)) 
        {
            animalID = "Animal_" + System.Guid.NewGuid().ToString().Substring(0, 5);
        }

        // 2. Ẩn Icon Stress lúc mới vào
        if (currentStressIcon == null && stressIconPrefab != null)
        {
            currentStressIcon = Instantiate(stressIconPrefab, transform);
            currentStressIcon.transform.localPosition = new Vector3(0, 1.5f, 0); // Trôi trên đầu 1.5m
            currentStressIcon.SetActive(false);
        }

        // 3. Kiểm tra xem có phải vừa đi Minigame về không?
        CheckMinigameResult();
    }

    private void Update()
    {
        // Nếu đang bị Stress, DỪNG THỜI GIAN LẠI chờ người chơi bấm vào giải cứu
        if (currentState == AnimalState.Stressed) return;

        // Bắt đầu đếm thời gian sinh sản
        float targetTime = GetCurrentProductionTime();
        
        if (currentTimer < targetTime)
        {
            currentTimer += Time.deltaTime;
            
            // Khi thời gian chạy được 50%, Tung xúc xắc xem có bị Stress không (Chỉ roll 1 lần)
            if (currentTimer >= (targetTime / 2f) && !hasRolledStress && currentState != AnimalState.Buffed)
            {
                hasRolledStress = true;
                RollForStress();
            }
        }
        else
        {
            // Hết thời gian -> Thu hoạch tự động hoặc chờ người chơi bấm (Tùy logic game bro)
            Produce();
        }
    }

    private void RollForStress()
    {
        float roll = Random.Range(0f, 100f);
        if (roll <= data.stressChance)
        {
            Debug.Log($"[Animal] {animalID} đang bị Stress!");
            currentState = AnimalState.Stressed;
            
            if (currentStressIcon != null) 
            {
                currentStressIcon.SetActive(true);
            }
        }
    }

    // Hàm tính thời gian đếm ngược dựa theo Trạng thái Buff/Debuff
    private float GetCurrentProductionTime()
    {
        if (currentState == AnimalState.Buffed) return data.baseProductionTime * data.buffTimeMultiplier;
        if (currentState == AnimalState.Debuffed) return data.baseProductionTime * data.debuffTimeMultiplier;
        return data.baseProductionTime;
    }

    // Hàm sinh ra sản phẩm
    public void Produce()
    {
        Debug.Log($"[Animal] {animalID} đã cho ra sản phẩm!");
        
        // Gọi hệ thống Inventory hiện tại của bro để thêm vật phẩm
        if (InventoryManager.Instance != null && data.productItem != null)
        {
            InventoryManager.Instance.AddItem(data.productItem, data.baseYield);
        }

        // Sau khi sinh sản xong, reset lại vòng đời mới
        currentTimer = 0f;
        hasRolledStress = false;
        currentState = AnimalState.Normal; // Xóa sạch Buff/Debuff sau 1 lứa
    }

    // Đón kết quả khi quay lại từ Scene Minigame 6
    private void CheckMinigameResult()
    {
        if (Minigame6Bridge.isReturningFromGame6 && Minigame6Bridge.targetAnimalID == this.animalID)
        {
            Minigame6Bridge.isReturningFromGame6 = false; 
            if (currentStressIcon != null) currentStressIcon.SetActive(false);

            if (Minigame6Bridge.lastGame6Result == true)
            {
                currentState = AnimalState.Buffed; // Thắng
            }
            else
            {
                currentState = AnimalState.Debuffed; // Thua
            }

            // GỌI LƯU CLOUD NGAY KHI VỪA CẬP NHẬT BUFF/DEBUFF!
            if (AnimalManager.Instance != null)
            {
                AnimalManager.Instance.SaveAnimalsToCloud();
            }
        }
    }

    public void RestoreStressVisuals()
    {
        if (currentState == AnimalState.Stressed && currentStressIcon != null)
        {
            currentStressIcon.SetActive(true);
        }
    }
}