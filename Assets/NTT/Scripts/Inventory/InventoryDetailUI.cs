using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class InventoryDetailUI : MonoBehaviour
{
    public static InventoryDetailUI Instance { get; private set; }

    [Header("UI Components (Panel Chi Tiết Bên Phải)")]
    public Image itemIconImage;            // Ô vuông trắng chứa ảnh icon
    public TextMeshProUGUI itemNameText;        // Text 1 (Tên item)
    public TextMeshProUGUI itemDescriptionText; // Text 2 (Mô tả)
    public Button actionButton;                 // Nút bấm bên dưới
    public TextMeshProUGUI actionButtonText;    // Chữ trên nút bấm

    private ItemData currentSelectedItem;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    // Hàm nhận thông tin và hiển thị lên Panel bên phải
    public void ShowDetail(ItemData item)
    {
        if (item == null) return;
        currentSelectedItem = item;

        // 1. Hiển thị Icon
        if (itemIconImage != null && item.itemIcon != null)
        {
            itemIconImage.sprite = item.itemIcon;
            itemIconImage.gameObject.SetActive(true);
        }

        // 2. Hiển thị Tên & Mô tả
        if (itemNameText != null) itemNameText.text = item.itemName;
        if (itemDescriptionText != null) 
            itemDescriptionText.text = string.IsNullOrEmpty(item.description) ? "Không có mô tả." : item.description;

        // 3. Đổi chữ và gán sự kiện cho Nút bấm dựa theo loại Item
        if (actionButton != null)
        {
            actionButton.gameObject.SetActive(true);
            actionButton.onClick.RemoveAllListeners();

            if (item.itemType == ItemType.Seed)
            {
                if (actionButtonText != null) actionButtonText.text = "Trồng Cây";
                actionButton.onClick.AddListener(OnPlantButtonClicked);
            }
            else
            {
                if (actionButtonText != null) actionButtonText.text = "Sử Dụng";
                actionButton.onClick.AddListener(OnUseButtonClicked);
            }
        }
    }

    private void OnPlantButtonClicked()
    {
        if (currentSelectedItem == null) return;
        Debug.Log($"[Detail] Chuẩn bị gieo hạt: {currentSelectedItem.itemName}");
        // Chuyển tool sang gieo hạt hoặc đóng kho để gieo
    }

    private void OnUseButtonClicked()
    {
        if (currentSelectedItem == null) return;
        Debug.Log($"[Detail] Sử dụng item: {currentSelectedItem.itemName}");
    }
}