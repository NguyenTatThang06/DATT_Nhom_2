using System.Collections.Generic;
using UnityEngine;

public class AnimalPenManager : MonoBehaviour
{
    [Header("Định danh Chuồng (Để lưu PlayFab)")]
    public string penID = "ChuongBo_01"; 

    [Header("Dữ liệu & Bầy đàn")]
    public AnimalData data; // Kéo Data con bò vào đây
    public List<Animal> herd; // Kéo 7 con bò vào danh sách này

    [Header("UI Component")]
    public GameObject centralStressIcon; // Kéo CỤC ICON DUY NHẤT của chuồng vào đây

    [Header("Trạng Thái Hiện Tại (Debug)")]
    public AnimalState currentState = AnimalState.Normal;
    public float currentTimer = 0f;
    public bool hasRolledStress = false;
    public bool isStressed = false; // Cờ đánh dấu cả đàn đang stress

    private void Start()
    {
        if (centralStressIcon != null) centralStressIcon.SetActive(false);
        CheckMinigameResult();
    }

    private void Update()
    {
        float targetTime = GetCurrentProductionTime();
        
        // Luôn luôn đếm thời gian (Ngay cả khi bị Stress)
        currentTimer += Time.deltaTime;

        // 1. Tới nửa thời gian -> Tung xúc xắc tỷ lệ Stress
        if (currentTimer >= (targetTime / 2f) && !hasRolledStress && currentState != AnimalState.Buffed)
        {
            hasRolledStress = true;
            RollForStress();
        }

        // 2. KHI TỚI GIỜ THU HOẠCH (Hết Timer)
        if (currentTimer >= targetTime)
        {
            if (isStressed)
            {
                // CƠ CHẾ MỚI: Tới giờ mà vẫn đang Stress (Không bấm Icon) -> TỰ DÍNH DEBUFF
                Debug.Log($"[Chuồng {penID}] Bỏ lỡ giải cứu! Cả đàn bị Debuff.");
                ApplyDebuffAndProduce();
            }
            else
            {
                // Bình thường (Hoặc đã có Buff)
                Produce();
            }
        }
    }

    private void RollForStress()
    {
        float roll = Random.Range(0f, 100f);
        if (roll <= data.stressChance)
        {
            Debug.Log($"[Chuồng {penID}] Cả đàn bò đang bị Stress!");
            isStressed = true;
            
            if (centralStressIcon != null) 
            {
                centralStressIcon.SetActive(true); // Bật 1 icon duy nhất
            }
        }
    }

    private float GetCurrentProductionTime()
    {
        if (currentState == AnimalState.Buffed) return data.baseProductionTime * data.buffTimeMultiplier;
        if (currentState == AnimalState.Debuffed) return data.baseProductionTime * data.debuffTimeMultiplier;
        return data.baseProductionTime;
    }

    // Xử lý khi Quá giờ không cứu
    private void ApplyDebuffAndProduce()
    {
        isStressed = false;
        currentState = AnimalState.Debuffed;
        if (centralStressIcon != null) centralStressIcon.SetActive(false);
        
        Produce();
    }

    // Thu hoạch cho CẢ ĐÀN
    public void Produce()
    {
        // Số lượng vật phẩm = Sản lượng cơ bản * Số lượng bò trong chuồng (7 con)
        int totalYield = data.baseYield * herd.Count;
        
        Debug.Log($"[Chuồng {penID}] Đã thu hoạch {totalYield} {data.productItem.name} từ cả đàn!");
        
        if (InventoryManager.Instance != null && data.productItem != null)
        {
            InventoryManager.Instance.AddItem(data.productItem, totalYield);
        }

        // Reset chu kỳ mới
        currentTimer = 0f;
        hasRolledStress = false;
        isStressed = false;
        currentState = AnimalState.Normal; // Thu hoạch xong thì reset trạng thái
    }

    // Nhận kết quả từ Minigame 6
    private void CheckMinigameResult()
    {
        if (Minigame6Bridge.isReturningFromGame6 && Minigame6Bridge.targetAnimalID == this.penID)
        {
            Minigame6Bridge.isReturningFromGame6 = false; 
            isStressed = false; // Xóa trạng thái stress
            if (centralStressIcon != null) centralStressIcon.SetActive(false);

            if (Minigame6Bridge.lastGame6Result == true)
            {
                currentState = AnimalState.Buffed; 
                Debug.Log($"[Chuồng {penID}] Giải cứu thành công! Cả đàn nhận BUFF!");
            }
            else
            {
                currentState = AnimalState.Debuffed; 
                Debug.Log($"[Chuồng {penID}] Minigame thất bại! Cả đàn dính DEBUFF!");
            }

            // Gọi lưu PlayFab (Bro tự điều chỉnh hàm Save tùy theo hệ thống của bro)
            // FarmDataManager.Instance.SaveFarmData();
        }
    }
}