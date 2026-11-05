using UnityEngine;
using System.Collections.Generic;

public class SeedMenuUI : MonoBehaviour
{
    [Header("== LIÊN KẾT HỆ THỐNG ==")]
    public FarmPlotManager farmManager;
    public GameObject seedPanel; // Cái Panel chứa danh sách
    
    [Header("== UI ĐỘNG ==")]
    public Transform slotContainer; // Kéo object Grid Layout Group vào đây (nơi chứa các nút)
    public GameObject seedSlotPrefab; // Kéo cái Prefab nút ở Bước 3 vào đây
    
    [Header("== DANH SÁCH TẤT CẢ HẠT GIỐNG TRONG GAME ==")]
    public List<CropData> allAvailableCrops; // Kéo thả hết Data 15 cây vào mảng này trên Editor

    void Start()
    {
        seedPanel.SetActive(false);
        if (ToolManager.Instance != null)
        {
            ToolManager.Instance.OnToolChanged += HandleToolChanged;
        }
    }

    private void HandleToolChanged(ToolType tool)
    {
        if (tool == ToolType.Seed)
        {
            seedPanel.SetActive(true);
            RefreshSeedMenu(); // Cập nhật lại số lượng mỗi khi mở lên
        }
        else
        {
            seedPanel.SetActive(false); 
        }
    }

    // Hàm này sẽ xóa nút cũ và đẻ ra nút mới dựa trên số lượng trong kho
    // public void RefreshSeedMenu()
    // {
    //     // 1. Xóa sạch các nút cũ trong bảng
    //     foreach (Transform child in slotContainer)
    //     {
    //         Destroy(child.gameObject);
    //     }

    //     // 2. Lặp qua tất cả các loại hạt giống có trong game
    //     foreach (CropData crop in allAvailableCrops)
    //     {
    //         // TÌM SỐ LƯỢNG TRONG KHO (bro cần sửa dòng này cho khớp với hàm check của InventoryManager team bro)
    //         // Ví dụ: int currentAmount = InventoryManager.Instance.GetItemAmount(crop.seedItemData);
    //         // Hiện tại tôi mock số giả là 5, bro nhớ gắn hàm kho vào nhé!
    //         int currentAmount = 5; 

    //         // Đẻ ra 1 nút mới
    //         GameObject newSlotObj = Instantiate(seedSlotPrefab, slotContainer);
    //         SeedSlotUI slotUI = newSlotObj.GetComponent<SeedSlotUI>();
            
    //         if (slotUI != null)
    //         {
    //             slotUI.SetupSlot(crop, currentAmount, this);
    //         }
    //     }
    // }

    public void RefreshSeedMenu()
    {
        foreach (Transform child in slotContainer) Destroy(child.gameObject);

        foreach (CropData crop in allAvailableCrops)
        {
            // BỎ QUA KIỂM TRA KHO, ÉP LUÔN CÓ 99 HẠT ĐỂ TEST UI VÀ GIEO TRỒNG
            int currentAmount = 99; 

            GameObject newSlotObj = Instantiate(seedSlotPrefab, slotContainer);
            SeedSlotUI slotUI = newSlotObj.GetComponent<SeedSlotUI>();
            if (slotUI != null) slotUI.SetupSlot(crop, currentAmount, this);
        }
    }

    public void OnSeedSelected(CropData chosenCrop)
    {
        if (farmManager != null)
        {
            farmManager.selectedCrop = chosenCrop;
            Debug.Log($"Đã chọn gieo hạt: {chosenCrop.name}");
        }
        seedPanel.SetActive(false);
    }

    void OnDestroy()
    {
        if (ToolManager.Instance != null)
            ToolManager.Instance.OnToolChanged -= HandleToolChanged;
    }
}