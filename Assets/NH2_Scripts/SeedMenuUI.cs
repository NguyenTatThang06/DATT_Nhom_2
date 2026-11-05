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

    public void RefreshSeedMenu()
    {
        foreach (Transform child in slotContainer) Destroy(child.gameObject);

        foreach (CropData crop in allAvailableCrops)
        {
            int currentAmount = 0;

            // Đọc số lượng thực tế từ InventoryManager
            if (InventoryManager.Instance != null)
            {
                // Tìm trong kho xem có hạt giống tương ứng với tên cây này không
                foreach (var slot in InventoryManager.Instance.slots)
                {
                    if (!slot.IsEmpty && slot.itemData.itemType == ItemType.Seed && slot.itemData.itemName.Contains(crop.cropName))
                    {
                        currentAmount += slot.quantity;
                    }
                }
            }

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